import { Box } from '@mui/material';

/** Частка тижневої норми. Понаднормові години забарвлюють смугу в червоний. */
export default function HoursBar({ hours, maxHours }) {
    const percent = maxHours > 0 ? Math.min(100, (hours / maxHours) * 100) : 0;

    return (
        <Box sx={{ height: 6, my: 1.2, borderRadius: '2px', bgcolor: 'var(--sunken)', overflow: 'hidden' }}>
            <Box
                sx={{
                    width: `${percent}%`,
                    height: '100%',
                    bgcolor: hours > maxHours ? 'var(--red)' : 'var(--accent)',
                    transformOrigin: 'left',
                    animation: 'unroll .7s .35s cubic-bezier(.2, .9, .25, 1) backwards',
                }}
            />
        </Box>
    );
}
