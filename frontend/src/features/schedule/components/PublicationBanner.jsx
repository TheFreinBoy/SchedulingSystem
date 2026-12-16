import { Alert } from '@mui/material';

/** Нагадує адміністратору, що працівники ще не бачать останніх змін. */
export default function PublicationBanner({ status }) {
    if (!status?.changedDaysCount) return null;

    const { changedDaysCount, firstChangedDate, lastChangedDate } = status;
    const period =
        firstChangedDate === lastChangedDate ? firstChangedDate : `${firstChangedDate} – ${lastChangedDate}`;

    return (
        <Alert severity="info" variant="outlined" sx={{ mb: 2, borderRadius: '12px', color: '#F3F3F3' }}>
            Є неопубліковані зміни: днів {changedDaysCount} ({period}). Працівники бачать попередню версію графіка.
        </Alert>
    );
}
