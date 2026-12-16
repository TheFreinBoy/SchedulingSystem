import { useEffect, useState } from 'react';
import { myScheduleApi } from '../api/myScheduleApi';

/** reloadKey змінюється при кожному переході на сторінку, зокрема зі сповіщення про новий графік. */
export function useMySchedule(reloadKey) {
    const [schedule, setSchedule] = useState(null);
    const [errorMsg, setErrorMsg] = useState('');

    useEffect(() => {
        let cancelled = false;

        myScheduleApi
            .get()
            .then((data) => {
                if (cancelled) return;
                setSchedule(data);
                setErrorMsg('');
            })
            .catch((error) => {
                if (!cancelled) setErrorMsg(error.message);
            });

        return () => {
            cancelled = true;
        };
    }, [reloadKey]);

    return { schedule, errorMsg };
}
