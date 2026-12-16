import { Alert, Slide, Snackbar } from '@mui/material';

const ICON_COLORS = {
    success: 'var(--green)',
    warning: 'var(--yellow)',
    error: '#FFFFFF',
    info: '#FFFFFF',
};

export default function ToastNotification({ toast, onClose, duration = 4500 }) {
    return (
        <Snackbar
            open={toast.open}
            autoHideDuration={duration}
            onClose={onClose}
            anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}
            slots={{ transition: Slide }}
            slotProps={{ transition: { direction: 'left' } }}
            sx={{ maxWidth: { sm: 560 } }}
        >
            <Alert
                onClose={onClose}
                severity={toast.severity}
                variant="filled"
                sx={{
                    bgcolor: toast.severity === 'error' ? 'var(--red)' : 'var(--black)',
                    color: '#FFFFFF',
                    fontWeight: 500,
                    '& .MuiAlert-icon': { color: ICON_COLORS[toast.severity] },
                }}
            >
                {toast.message}
            </Alert>
        </Snackbar>
    );
}
