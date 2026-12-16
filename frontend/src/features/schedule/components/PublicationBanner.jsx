import { Alert } from '@mui/material';
import { formatPeriod } from '../../../utils/dateUtils';

/** Нагадує адміністратору, що працівники ще не бачать останніх змін. */
export default function PublicationBanner({ status }) {
    if (!status?.changedDaysCount) return null;

    const { changedDaysCount, firstChangedDate, lastChangedDate } = status;

    return (
        <Alert
            severity="info"
            sx={{
                mb: 2,
                bgcolor: 'var(--today)',
                color: 'var(--ink)',
                '& .MuiAlert-icon': { color: 'var(--warn)' },
            }}
        >
            Є неопубліковані зміни: днів {changedDaysCount} ({formatPeriod(firstChangedDate, lastChangedDate)}).
            Працівники бачать попередню версію графіка.
        </Alert>
    );
}
