import { Alert, Box, CircularProgress, Paper, Typography } from '@mui/material';
import { useLocation } from 'react-router-dom';
import PageHeader from '../../components/ui/PageHeader';
import { calculateInclusiveDays, formatDate, formatDayLabel } from '../../utils/dateUtils';
import { formatTimeDisplay } from '../../utils/formatters';
import { useMySchedule } from './hooks/useMySchedule';
import SummaryCard from './components/SummaryCard';
import WeekShifts from './components/WeekShifts';

function NextShiftCard({ shift, today }) {
    if (!shift) {
        return <SummaryCard label="Найближча зміна" value="Немає" hint="В опублікованому графіку змін попереду немає" />;
    }

    const day = shift.date === today ? 'Сьогодні' : formatDayLabel(shift.date);
    return (
        <SummaryCard
            label={shift.isInProgress ? 'Зараз триває' : 'Найближча зміна'}
            value={`${day}, ${formatTimeDisplay(shift.startTime)}–${formatTimeDisplay(shift.endTime)}`}
            hint={`${shift.shiftTypeName}, ${shift.hours} год`}
            accent="#B4F82C"
        />
    );
}

function DaysOffCard({ daysOff, today }) {
    if (!daysOff) {
        return <SummaryCard label="Найближчі вихідні" value="Невідомо" hint="Попереду немає опублікованих вихідних" />;
    }

    const { startDate, endDate } = daysOff;
    const start = startDate === today ? 'Сьогодні' : formatDayLabel(startDate);
    return (
        <SummaryCard
            label="Найближчі вихідні"
            value={startDate === endDate ? start : `${start} – ${formatDayLabel(endDate)}`}
            hint={`Днів поспіль: ${calculateInclusiveDays(startDate, endDate)}`}
        />
    );
}

export default function MySchedulePage() {
    const location = useLocation();
    const { schedule, errorMsg } = useMySchedule(location.key);

    if (errorMsg) {
        return (
            <Alert severity="error" sx={{ borderRadius: '10px' }}>
                {errorMsg}
            </Alert>
        );
    }

    if (!schedule) {
        return (
            <Box sx={{ display: 'flex', justifyContent: 'center', mt: 6 }}>
                <CircularProgress color="primary" />
            </Box>
        );
    }

    const { today, maxHoursPerWeek, publishedUntil, nextShift, nextDaysOff, weeks } = schedule;
    const currentWeek = weeks.find((week) => week.startDate <= today && today <= week.endDate);

    return (
        <Box sx={{ pb: 4 }}>
            <PageHeader
                title="Мої зміни"
                subtitle={
                    publishedUntil && publishedUntil >= today
                        ? `Графік опубліковано до ${formatDate(publishedUntil)}`
                        : 'Графік на наступні дні ще не опубліковано'
                }
            />

            <Box sx={{ display: 'grid', gap: 2, mb: 3, gridTemplateColumns: { xs: '1fr', md: 'repeat(3, 1fr)' } }}>
                <NextShiftCard shift={nextShift} today={today} />
                <SummaryCard
                    label="Години цього тижня"
                    value={`${currentWeek?.hours ?? 0} із ${maxHoursPerWeek}`}
                    hint={`Змін: ${currentWeek?.shifts.length ?? 0}`}
                />
                <DaysOffCard daysOff={nextDaysOff} today={today} />
            </Box>

            {weeks.length === 0 ? (
                <Paper elevation={0} sx={{ p: 5, borderRadius: '16px', textAlign: 'center' }}>
                    <Typography color="text.secondary">
                        Опублікованих змін поки немає. Коли адміністратор опублікує графік, ви отримаєте сповіщення.
                    </Typography>
                </Paper>
            ) : (
                weeks.map((week) => (
                    <WeekShifts key={week.startDate} week={week} today={today} maxHours={maxHoursPerWeek} />
                ))
            )}
        </Box>
    );
}
