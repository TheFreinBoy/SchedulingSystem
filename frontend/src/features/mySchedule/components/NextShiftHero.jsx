import { Box, Paper, Typography } from '@mui/material';
import DayTrack from '../../../components/ui/DayTrack';
import { useNow } from '../../../hooks/useNow';
import { condensedFont } from '../../../theme/uiStyles';
import { formatDayLabel } from '../../../utils/dateUtils';
import { formatTimeLeft, getDayHour, getShiftBounds } from '../../../utils/dayTime';
import { formatTimeDisplay } from '../../../utils/formatters';

const heroSx = {
    p: { xs: 2.5, sm: 3.5 },
    gridColumn: { lg: 'span 2' },
    containerType: 'inline-size',
};

const captionSx = { fontWeight: 500, fontSize: '1.05rem' };

function getHeading(shift, today) {
    if (shift.isInProgress) return 'Зараз триває ваша зміна';
    return `Найближча зміна, ${shift.date === today ? 'сьогодні' : formatDayLabel(shift.date)}`;
}

function getCountdown(shift, now) {
    const { start, end } = getShiftBounds(shift);
    if (now < start) return `Почнеться через ${formatTimeLeft(now, start)}`;
    return now < end ? `До кінця ${formatTimeLeft(now, end)}` : null;
}

/** Найближча зміна: найбільший напис на сторінці. */
export default function NextShiftHero({ shift, today }) {
    const now = useNow();

    if (!shift) {
        return (
            <Paper elevation={0} className="slam" sx={{ ...heroSx, display: 'flex', flexDirection: 'column', justifyContent: 'center' }}>
                <Typography variant="h5" component="h2">
                    Змін попереду немає
                </Typography>
                <Typography sx={{ mt: 1 }}>
                    В опублікованому графіку немає ваших майбутніх змін.
                </Typography>
            </Paper>
        );
    }

    const countdown = getCountdown(shift, now);

    return (
        <Paper elevation={0} className="slam" sx={heroSx}>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', gap: 1 }}>
                <Typography component="h2" sx={captionSx}>
                    {getHeading(shift, today)}
                </Typography>
                {countdown && <Typography sx={{ ...captionSx, color: 'var(--accent)' }}>{countdown}</Typography>}
            </Box>

            <Typography
                component="p"
                sx={{
                    fontFamily: condensedFont,
                    fontWeight: 700,
                    fontSize: 'clamp(3.2rem, 13cqw, 6.5rem)',
                    lineHeight: 1,
                    whiteSpace: 'nowrap',
                    my: 1.5,
                }}
            >
                {formatTimeDisplay(shift.startTime)}–{formatTimeDisplay(shift.endTime)}
            </Typography>
            <Typography sx={{ mb: 2, color: 'var(--muted)' }}>
                {shift.shiftTypeName}, {shift.hours} год
            </Typography>

            <DayTrack
                startTime={shift.startTime}
                endTime={shift.endTime}
                color="var(--yellow)"
                height={16}
                nowHour={shift.date === today ? getDayHour(now) : null}
                delay={150}
                showRuler
            />
        </Paper>
    );
}
