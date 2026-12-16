import { useCallback, useEffect, useState } from 'react';
import { notificationsApi } from '../api/notificationsApi';

const POLL_INTERVAL_MS = 60_000;

/** Стрічка оновлюється раз на хвилину та щойно користувач повертається на вкладку. */
export function useNotifications() {
    const [feed, setFeed] = useState({ unreadCount: 0, items: [] });

    useEffect(() => {
        let cancelled = false;

        const refresh = () => {
            if (document.hidden) return;
            notificationsApi
                .getFeed()
                .then((data) => {
                    if (!cancelled) setFeed(data);
                })
                // Тимчасовий збій не заважає роботі: наступна спроба буде за хвилину.
                .catch((error) => console.error('Помилка завантаження сповіщень:', error));
        };

        refresh();
        const timer = setInterval(refresh, POLL_INTERVAL_MS);
        document.addEventListener('visibilitychange', refresh);
        return () => {
            cancelled = true;
            clearInterval(timer);
            document.removeEventListener('visibilitychange', refresh);
        };
    }, []);

    /** Завантажує свіжий список і позначає прочитаним рівно те, що в ньому показано. */
    const openFeed = useCallback(async () => {
        try {
            const data = await notificationsApi.getFeed();
            setFeed({ ...data, unreadCount: 0 });
            if (data.unreadCount > 0) await notificationsApi.markRead(data.items[0].id);
        } catch (error) {
            console.error('Помилка завантаження сповіщень:', error);
        }
    }, []);

    return { ...feed, openFeed };
}
