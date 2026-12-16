import { Box, Paper, Typography } from '@mui/material';
import { formatDayLabel, formatPeriod } from '../../../utils/dateUtils';
import { formatTimeDisplay } from '../../../utils/formatters';

function ShiftRow({ shift, isToday }) {
    return (
        <Box
            sx={{
                display: 'flex',
                alignItems: 'center',
                gap: 2,
                px: 2.5,
                py: 1.4,
                borderTop: '1px solid rgba(255, 255, 255, 0.05)',
                opacity: shift.isFinished ? 0.5 : 1,
                boxShadow: isToday ? 'inset 3px 0 0 #B4F82C' : 'none',
            }}
        >
            <Typography sx={{ width: { xs: 120, sm: 170 }, fontWeight: 600, fontSize: '0.95rem' }}>
                {formatDayLabel(shift.date)}
            </Typography>
            <Typography sx={{ fontWeight: 700, fontSize: '0.95rem', whiteSpace: 'nowrap' }}>
                {formatTimeDisplay(shift.startTime)}–{formatTimeDisplay(shift.endTime)}
            </Typography>
            <Typography variant="body2" color="text.secondary" sx={{ flexGrow: 1 }}>
                {shift.shiftTypeName}
            </Typography>
            <Typography variant="body2" color="text.secondary" sx={{ whiteSpace: 'nowrap' }}>
                {shift.hours} год
            </Typography>
        </Box>
    );
}

export default function WeekShifts({ week, today, maxHours }) {
    const isCurrent = week.startDate <= today && today <= week.endDate;

    return (
        <Paper elevation={0} sx={{ borderRadius: '16px', overflow: 'hidden', mb: 2 }}>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', gap: 2, px: 2.5, py: 1.6 }}>
                <Typography sx={{ fontWeight: 700 }}>
                    {isCurrent ? 'Цей тиждень' : formatPeriod(week.startDate, week.endDate)}
                </Typography>
                <Typography
                    variant="body2"
                    sx={{ fontWeight: 700, color: week.hours > maxHours ? '#FBBF24' : '#B4F82C', whiteSpace: 'nowrap' }}
                >
                    {week.hours} із {maxHours} год
                </Typography>
            </Box>
            {week.shifts.map((shift) => (
                <ShiftRow key={shift.id} shift={shift} isToday={shift.date === today} />
            ))}
        </Paper>
    );
}
