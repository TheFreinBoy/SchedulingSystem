import { Alert, Box, CircularProgress, Paper, Typography } from '@mui/material';

/** Завантаження, помилка та порожній список. */
export default function ListState({ items, loadError, emptyText, children }) {
    if (loadError) {
        return (
            <Alert severity="error" sx={{ borderRadius: '10px' }}>
                {loadError}
            </Alert>
        );
    }

    if (!items) {
        return (
            <Box sx={{ display: 'flex', justifyContent: 'center', mt: 6 }}>
                <CircularProgress color="primary" />
            </Box>
        );
    }

    if (items.length === 0) {
        return (
            <Paper elevation={0} sx={{ p: 5, borderRadius: '16px', textAlign: 'center' }}>
                <Typography color="text.secondary">{emptyText}</Typography>
            </Paper>
        );
    }

    return children;
}
