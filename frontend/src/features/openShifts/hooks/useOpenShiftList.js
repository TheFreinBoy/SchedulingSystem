import { useCallback, useEffect, useState } from 'react';

/**
 * Список, який змінюють одночасно кілька людей: після кожної дії він завантажується знову, навіть якщо дію відхилено,
 * бо причиною може бути саме застарілий список. reloadKey змінюється при кожному переході на сторінку.
 */
export function useOpenShiftList(load, reloadKey) {
    const [items, setItems] = useState(null);
    const [loadError, setLoadError] = useState('');
    const [saving, setSaving] = useState(false);

    useEffect(() => {
        let cancelled = false;

        load()
            .then((data) => {
                if (cancelled) return;
                setItems(data);
                setLoadError('');
            })
            .catch((error) => {
                if (!cancelled) setLoadError(error.message);
            });

        return () => {
            cancelled = true;
        };
    }, [load, reloadKey]);

    const runAction = useCallback(
        async (action) => {
            setSaving(true);
            try {
                return await action();
            } finally {
                await load()
                    .then(setItems)
                    .catch((error) => console.error('Помилка оновлення відкритих змін:', error));
                setSaving(false);
            }
        },
        [load]
    );

    return { items, loadError, saving, runAction };
}
