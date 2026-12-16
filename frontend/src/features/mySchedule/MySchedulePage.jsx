import { Alert, Box, Paper, Typography } from '@mui/material';
import { useLocation } from 'react-router-dom';
import PageHeader from '../../components/ui/PageHeader';
import PageLoader from '../../components/ui/PageLoader';
import { calculateInclusiveDays, formatDate, formatDayLabel } from '../../utils/dateUtils';
import { useMySchedule } from './hooks/useMySchedule';
import HoursBar from './components/HoursBar';
import NextShiftHero from './components/NextShiftHero';
import SummaryCard from './components/SummaryCard';
import WeekShifts from './components/WeekShifts';

function DaysOffCard({ daysOff, today }) {
    if (!daysOff) {
        return <SummaryCard label="Найближчі вихідні" value="Невідомо" delay={180} hint="Попереду немає опублікованих вихідних" />;
    }

    const { startDate, endDate } = daysOff;
    const start = startDate === today ? 'Сьогодні' : formatDayLabel(startDate);
    return (
        <SummaryCard
            label="Найближчі вихідні"
            delay={180}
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
            <Alert severity="error" >
                {errorMsg}
            </Alert>
        );
    }

    if (!schedule) {
        return <PageLoader />;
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

            <Box
                sx={{
                    display: 'grid',
                    gap: 2,
                    mb: 3,
                    gridTemplateColumns: { xs: '1fr', lg: 'minmax(0, 1fr) minmax(0, 1fr) minmax(260px, 0.8fr)' },
                }}
            >
                <NextShiftHero shift={nextShift} today={today} />
                <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr', lg: '1fr' } }}>
                    <SummaryCard
                        label="Години цього тижня"
                        delay={100}
                        value={`${currentWeek?.hours ?? 0} із ${maxHoursPerWeek}`}
                        hint={`Змін: ${currentWeek?.shifts.length ?? 0}`}
                    >
                        <HoursBar hours={currentWeek?.hours ?? 0} maxHours={maxHoursPerWeek} />
                    </SummaryCard>
                    <DaysOffCard daysOff={nextDaysOff} today={today} />
                </Box>
            </Box>

            {weeks.length === 0 ? (
                <Paper elevation={0} sx={{ p: 5, textAlign: 'center' }}>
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
