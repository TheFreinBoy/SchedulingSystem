import { Box, Paper, Typography } from '@mui/material';
import DayTrack from '../../../components/ui/DayTrack';
import { condensedFont } from '../../../theme/uiStyles';
import { formatDayLabel } from '../../../utils/dateUtils';
import { formatTimeDisplay } from '../../../utils/formatters';

/** Зміна з поясненням і діями: спільний вигляд для працівника та адміністратора. */
export default function ShiftRow({ shift, title = null, subtitle, notes = [], noteColor = 'var(--muted)', actions }) {
    return (
        <Paper
            elevation={0}
            className="slam"
            sx={{
                mb: 1.25,
                display: 'grid',
                gridTemplateColumns: { xs: '1fr', md: '220px minmax(0, 1fr) auto' },
                alignItems: 'center',
                overflow: 'hidden',
            }}
        >
            <Box
                sx={{
                    alignSelf: 'stretch',
                    display: 'flex',
                    flexDirection: 'column',
                    justifyContent: 'center',
                    px: 2.5,
                    pt: 2,
                    pb: { xs: 0, md: 2 },
                    borderRight: { md: '1px solid var(--line)' },
                }}
            >
                <Typography sx={{ color: 'var(--muted)' }}>
                    {formatDayLabel(shift.date)}
                </Typography>
                <Typography sx={{ fontFamily: condensedFont, fontWeight: 700, fontSize: '1.9rem', lineHeight: 1.15, whiteSpace: 'nowrap' }}>
                    {formatTimeDisplay(shift.startTime)}–{formatTimeDisplay(shift.endTime)}
                </Typography>
            </Box>

            <Box sx={{ minWidth: 0, px: 2.5, py: 2 }}>
                {title && (
                    <Typography variant="h6" component="p">
                        {title}
                    </Typography>
                )}
                <Typography>{subtitle}</Typography>
                <Box sx={{ maxWidth: 520, mt: 1 }}>
                    <DayTrack startTime={shift.startTime} endTime={shift.endTime} />
                </Box>
                {notes.map((note) => (
                    <Typography key={note} variant="body2" sx={{ mt: 0.8, color: noteColor, overflowWrap: 'anywhere' }}>
                        {note}
                    </Typography>
                ))}
            </Box>

            <Box
                sx={{
                    display: 'flex',
                    flexWrap: 'wrap',
                    gap: 1,
                    justifyContent: 'flex-end',
                    alignItems: 'center',
                    px: 2.5,
                    pb: { xs: 2, md: 0 },
                }}
            >
                {actions}
            </Box>
        </Paper>
    );
}
