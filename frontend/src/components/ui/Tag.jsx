import { Box } from '@mui/material';

/** Позначка на тлі свого ж блідого тону. palette задає колір посади. */
export default function Tag({ color = 'var(--ink)', palette = null, children }) {
    return (
        <Box
            component="span"
            sx={{
                display: 'inline-block',
                px: 1,
                py: 0.2,
                borderRadius: '4px',
                bgcolor: palette?.tint ?? `color-mix(in srgb, ${color} 9%, transparent)`,
                boxShadow: palette ? `inset 3px 0 0 ${palette.color}` : 'none',
                color: palette ? 'var(--ink)' : color,
                fontSize: '0.85rem',
                fontWeight: 500,
                lineHeight: 1.5,
                whiteSpace: 'nowrap',
            }}
        >
            {children}
        </Box>
    );
}
