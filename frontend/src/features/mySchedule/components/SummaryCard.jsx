import { Paper, Typography } from '@mui/material';

export default function SummaryCard({ label, value, hint, delay = 0, children = null }) {
    return (
        <Paper
            elevation={0}
            className="slam"
            style={{ '--delay': `${delay}ms` }}
            sx={{ p: 2.5, display: 'flex', flexDirection: 'column', justifyContent: 'center' }}
        >
            <Typography sx={{ color: 'var(--muted)' }}>
                {label}
            </Typography>
            <Typography variant="h5" component="p" sx={{ mt: 0.6 }}>
                {value}
            </Typography>
            {children}
            {hint && <Typography variant="body2" sx={{ mt: 0.6, color: 'var(--muted)' }}>{hint}</Typography>}
        </Paper>
    );
}
