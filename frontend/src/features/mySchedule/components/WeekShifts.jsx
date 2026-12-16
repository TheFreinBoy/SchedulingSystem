import { Box, Paper, Typography } from '@mui/material';
import DayTrack from '../../../components/ui/DayTrack';
import { formatDayLabel, formatPeriod } from '../../../utils/dateUtils';
import { condensedFont } from '../../../theme/uiStyles';
import { getDayHour } from '../../../utils/dayTime';
import { formatTimeDisplay } from '../../../utils/formatters';

const ROW_DELAY_MS = 60;

function ShiftRow({ shift, isToday, order }) {
    return (
        <Box
            sx={{
                display: 'grid',
                gridTemplateColumns: { xs: '1fr auto', md: '170px 110px minmax(120px, 1fr) minmax(110px, auto) 60px' },
                alignItems: 'center',
                columnGap: 2.5,
                rowGap: 0.8,
                px: 2.5,
                py: 1.5,
                borderTop: '1px solid var(--line)',
                bgcolor: isToday ? 'var(--today)' : 'transparent',
                opacity: shift.isFinished ? 0.6 : 1,
            }}
        >
            <Typography sx={{ fontWeight: 500 }}>{formatDayLabel(shift.date)}</Typography>
            <Typography sx={{ fontFamily: condensedFont, fontWeight: 600, fontSize: '1.3rem', whiteSpace: 'nowrap' }}>
                {formatTimeDisplay(shift.startTime)}–{formatTimeDisplay(shift.endTime)}
            </Typography>
            <Box sx={{ gridColumn: { xs: '1 / -1', md: 'auto' } }}>
                <DayTrack
                    startTime={shift.startTime}
                    endTime={shift.endTime}
                    nowHour={isToday ? getDayHour(new Date()) : null}
                    delay={order * ROW_DELAY_MS}
                />
            </Box>
            <Typography variant="body2" color="text.secondary">
                {shift.shiftTypeName}
            </Typography>
            <Typography variant="body2" color="text.secondary" sx={{ whiteSpace: 'nowrap', textAlign: 'right' }}>
                {shift.hours} год
            </Typography>
        </Box>
    );
}

export default function WeekShifts({ week, today, maxHours }) {
    const isCurrent = week.startDate <= today && today <= week.endDate;

    return (
        <Paper elevation={0} component="section" sx={{ overflow: 'hidden', mb: 2 }}>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline', gap: 2, px: 2.5, py: 1.6 }}>
                <Typography variant="h6" component="h2">
                    {isCurrent ? 'Цей тиждень' : formatPeriod(week.startDate, week.endDate)}
                </Typography>
                <Typography
                    sx={{ color: week.hours > maxHours ? 'var(--danger)' : 'var(--muted)', whiteSpace: 'nowrap' }}
                >
                    {week.hours} із {maxHours} год
                </Typography>
            </Box>
            {week.shifts.map((shift, index) => (
                <ShiftRow key={shift.id} shift={shift} isToday={shift.date === today} order={index} />
            ))}
        </Paper>
    );
}
