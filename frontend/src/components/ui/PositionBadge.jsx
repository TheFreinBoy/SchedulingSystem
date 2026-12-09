import { Box } from '@mui/material';
import { POSITION_PALETTE } from '../../theme/uiStyles';

export default function PositionBadge({ name, palette }) {
    const activePalette = palette || POSITION_PALETTE[0];

    return (
        <Box
            component="span"
            sx={{
                display: 'inline-block',
                px: 1.5,
                py: 0.8,
                borderRadius: '4px',
                bgcolor: activePalette.bg,
                borderLeft: `4px solid ${activePalette.accent}`,
                color: activePalette.accent,
                fontSize: '0.85rem',
                fontWeight: 700,
            }}
        >
            {name}
        </Box>
    );
}
