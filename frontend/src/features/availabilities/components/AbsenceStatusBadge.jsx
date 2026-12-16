import { Box } from '@mui/material';
import { ABSENCE_STATUS_VIEW } from '../absenceStatuses';

export default function AbsenceStatusBadge({ status }) {
    const { label, color, bg } = ABSENCE_STATUS_VIEW[status];

    return (
        <Box
            component="span"
            sx={{
                display: 'inline-block',
                px: 1.5,
                py: 0.65,
                borderRadius: '4px',
                bgcolor: bg,
                color,
                fontSize: '0.82rem',
                fontWeight: 700,
            }}
        >
            {label}
        </Box>
    );
}
