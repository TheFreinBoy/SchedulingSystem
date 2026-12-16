import { useEffect, useState } from 'react';
import { availabilitiesApi } from '../api/availabilitiesApi';

export function useAbsenceImpact(id) {
    const [impact, setImpact] = useState(null);
    const [errorMsg, setErrorMsg] = useState('');

    useEffect(() => {
        let cancelled = false;

        availabilitiesApi
            .getImpact(id)
            .then((data) => {
                if (!cancelled) setImpact(data);
            })
            .catch((error) => {
                if (!cancelled) setErrorMsg(error.message);
            });

        return () => {
            cancelled = true;
        };
    }, [id]);

    return { impact, errorMsg };
}
