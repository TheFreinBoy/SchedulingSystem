import { Dialog, DialogTitle, DialogContent, DialogActions, Button, Typography } from '@mui/material';
import { dialogPaperSlotProps, dangerBtnSx } from '../../theme/uiStyles';

export default function ConfirmDialog({
    open,
    title,
    children,
    confirmText = 'Підтвердити',
    onConfirm,
    onClose,
    loading = false,
    confirmSx = dangerBtnSx,
    extraContent = null,
}) {
    return (
        <Dialog open={open} onClose={onClose} slotProps={dialogPaperSlotProps}>
            <DialogTitle sx={{ fontWeight: 700 }}>{title}</DialogTitle>
            <DialogContent>
                <Typography color="text.secondary">{children}</Typography>
                {extraContent}
            </DialogContent>
            <DialogActions sx={{ px: 3, pb: 2 }}>
                <Button onClick={onClose} sx={{ color: 'var(--muted)' }}>
                    Скасувати
                </Button>
                <Button
                    variant="contained"
                    onClick={onConfirm}
                    disabled={loading}
                    sx={confirmSx}
                >
                    {confirmText}
                </Button>
            </DialogActions>
        </Dialog>
    );
}
