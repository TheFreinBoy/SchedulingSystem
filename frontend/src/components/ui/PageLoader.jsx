import { Box } from '@mui/material';

const BARS = ['var(--ink)', 'var(--yellow)', 'var(--red)'];

export default function PageLoader() {
    return (
        <Box role="status" aria-label="Завантаження" sx={{ display: 'flex', justifyContent: 'center', py: 9 }}>
            <Box sx={{ width: 120 }}>
                {BARS.map((color, index) => (
                    <Box
                        key={color}
                        sx={{
                            height: 5,
                            mb: '6px',
                            bgcolor: color,
                            transformOrigin: 'left',
                            animation: `loader-bar .9s ${index * 0.12}s cubic-bezier(.6, 0, .3, 1) infinite`,
                        }}
                    />
                ))}
            </Box>
        </Box>
    );
}
