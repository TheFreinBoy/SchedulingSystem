import { Alert, Paper, Typography } from '@mui/material';
import PageLoader from '../../../components/ui/PageLoader';

/** Завантаження, помилка та порожній список. */
export default function ListState({ items, loadError, emptyText, children }) {
    if (loadError) {
        return (
            <Alert severity="error" >
                {loadError}
            </Alert>
        );
    }

    if (!items) {
        return <PageLoader />;
    }

    if (items.length === 0) {
        return (
            <Paper elevation={0} sx={{ p: 5, textAlign: 'center' }}>
                <Typography color="text.secondary">{emptyText}</Typography>
            </Paper>
        );
    }

    return children;
}
