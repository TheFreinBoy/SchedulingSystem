import { Box, Paper, Typography } from '@mui/material';
import { formatDayLabel } from '../../../utils/dateUtils';
import { formatTimeDisplay } from '../../../utils/formatters';

/** Зміна з поясненням і діями: спільний вигляд для працівника та адміністратора. */
export default function ShiftRow({ shift, title = null, subtitle, notes = [], noteColor = '#989898', actions }) {
    return (
        <Paper
            elevation={0}
            sx={{
                p: 2.5,
                mb: 1.5,
                borderRadius: '16px',
                display: 'flex',
                flexDirection: { xs: 'column', sm: 'row' },
                alignItems: { xs: 'stretch', sm: 'center' },
                justifyContent: 'space-between',
                gap: 2,
            }}
        >
            <Box sx={{ minWidth: 0 }}>
                {title && <Typography sx={{ fontWeight: 700, mb: 0.3 }}>{title}</Typography>}
                <Typography sx={{ fontWeight: title ? 500 : 700 }}>
                    {formatDayLabel(shift.date)}, {formatTimeDisplay(shift.startTime)}–{formatTimeDisplay(shift.endTime)}
                </Typography>
                <Typography variant="body2" color="text.secondary">
                    {subtitle}
                </Typography>
                {notes.map((note) => (
                    <Typography key={note} variant="body2" sx={{ mt: 0.6, color: noteColor, overflowWrap: 'anywhere' }}>
                        {note}
                    </Typography>
                ))}
            </Box>
            <Box sx={{ display: 'flex', gap: 1, flexShrink: 0, justifyContent: 'flex-end', alignItems: 'center' }}>
                {actions}
            </Box>
        </Paper>
    );
}
