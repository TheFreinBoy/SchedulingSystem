import { Paper, Typography } from '@mui/material';

export default function SummaryCard({ label, value, hint, accent = '#F3F3F3', children = null }) {
    return (
        <Paper elevation={0} sx={{ p: 2.5, borderRadius: '16px' }}>
            <Typography variant="body2" color="text.secondary" sx={{ mb: 0.8 }}>
                {label}
            </Typography>
            <Typography sx={{ fontSize: '1.35rem', fontWeight: 700, color: accent }}>{value}</Typography>
            {hint && (
                <Typography variant="body2" color="text.secondary" sx={{ mt: 0.4 }}>
                    {hint}
                </Typography>
            )}
            {children}
        </Paper>
    );
}
