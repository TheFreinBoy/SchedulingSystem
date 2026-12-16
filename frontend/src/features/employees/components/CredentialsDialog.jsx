import { useState } from 'react';
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Typography } from '@mui/material';
import ContentCopyRoundedIcon from '@mui/icons-material/ContentCopyRounded';
import { dialogPaperSlotProps, primaryBtnSx } from '../../../theme/uiStyles';

function CredentialRow({ label, value }) {
    return (
        <Box sx={{ mb: 1.5 }}>
            <Typography variant="caption" color="text.secondary">
                {label}
            </Typography>
            <Typography sx={{ fontFamily: 'monospace', fontSize: '1.05rem', wordBreak: 'break-all' }}>{value}</Typography>
        </Box>
    );
}

/** Тимчасовий пароль сервер показує лише один раз, тому діалог не закривається кліком повз нього. */
export default function CredentialsDialog({ credentials, onClose }) {
    const [copyState, setCopyState] = useState('idle');

    const handleCopy = async () => {
        try {
            await navigator.clipboard.writeText(
                `Email: ${credentials.email}\nТимчасовий пароль: ${credentials.temporaryPassword}`
            );
            setCopyState('copied');
        } catch {
            setCopyState('failed');
        }
    };

    const handleClose = () => {
        setCopyState('idle');
        onClose();
    };

    return (
        <Dialog open={Boolean(credentials)} maxWidth="xs" fullWidth slotProps={dialogPaperSlotProps}>
            <DialogTitle sx={{ fontWeight: 700 }}>Дані для входу</DialogTitle>
            <DialogContent>
                <Alert severity="warning" sx={{ mb: 2, borderRadius: '10px' }}>
                    Передайте їх працівнику зараз: пароль більше не буде показано. Під час першого входу працівник
                    створить власний.
                </Alert>
                <CredentialRow label="Email" value={credentials?.email} />
                <CredentialRow label="Тимчасовий пароль" value={credentials?.temporaryPassword} />
                {copyState === 'failed' && (
                    <Typography variant="body2" color="error">
                        Не вдалося скопіювати. Виділіть дані вручну.
                    </Typography>
                )}
            </DialogContent>
            <DialogActions sx={{ px: 3, pb: 2.5 }}>
                <Button startIcon={<ContentCopyRoundedIcon />} onClick={handleCopy} sx={{ color: '#B4F82C' }}>
                    {copyState === 'copied' ? 'Скопійовано' : 'Копіювати'}
                </Button>
                <Button variant="contained" onClick={handleClose} sx={{ ...primaryBtnSx, px: 2.5 }}>
                    Готово
                </Button>
            </DialogActions>
        </Dialog>
    );
}
