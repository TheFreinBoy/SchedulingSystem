import { Alert, Box, Typography } from '@mui/material';
import { formatDate, formatPeriod } from '../../../utils/dateUtils';
import { formatTimeDisplay } from '../../../utils/formatters';
import { useAbsenceImpact } from '../hooks/useAbsenceImpact';

const VISIBLE_ROWS = 5;

function ImpactList({ title, emptyText, rows }) {
    return (
        <Box>
            <Typography variant="body2" sx={{ fontWeight: 700 }}>
                {rows.length > 0 ? `${title}: ${rows.length}` : emptyText}
            </Typography>
            {rows.slice(0, VISIBLE_ROWS).map((row) => (
                <Typography key={row} variant="body2" color="text.secondary">
                    {row}
                </Typography>
            ))}
            {rows.length > VISIBLE_ROWS && (
                <Typography variant="body2" color="text.secondary">
                    і ще {rows.length - VISIBLE_ROWS}
                </Typography>
            )}
        </Box>
    );
}

/** Допомагає вирішити, чи можна відпустити працівника в ці дні. */
export default function AbsenceImpact({ id }) {
    const { impact, errorMsg } = useAbsenceImpact(id);

    if (errorMsg) {
        return (
            <Alert severity="error" sx={{ borderRadius: '10px' }}>
                {errorMsg}
            </Alert>
        );
    }

    return (
        <Box
            sx={{
                p: 2,
                borderRadius: '12px',
                bgcolor: '#1D1A1A',
                border: '1px solid rgba(255, 255, 255, 0.08)',
                display: 'flex',
                flexDirection: 'column',
                gap: 1.5,
            }}
        >
            {impact ? (
                <>
                    <ImpactList
                        title="Зміни, для яких знадобиться заміна"
                        emptyText="Змін у цей період немає"
                        rows={impact.shifts.map(
                            (s) =>
                                `${formatDate(s.date)}, ${formatTimeDisplay(s.startTime)}–${formatTimeDisplay(s.endTime)}`
                        )}
                    />
                    <ImpactList
                        title="Колеги з цієї посади, які теж відсутні"
                        emptyText="Колеги з цієї посади на місці"
                        rows={impact.absentColleagues.map(
                            (c) => `${c.fullName}, ${formatPeriod(c.startDate, c.endDate)}`
                        )}
                    />
                </>
            ) : (
                <Typography variant="body2" color="text.secondary">
                    Перевіряємо графік...
                </Typography>
            )}
        </Box>
    );
}
