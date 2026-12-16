import { useState } from 'react';
import { Alert, Box, Button, Typography } from '@mui/material';
import { primaryBtnSx } from '../../../theme/uiStyles';

/** Спільна оболонка форм входу та зміни пароля. onSubmit кидає помилку з текстом для користувача. */
export default function AuthForm({ title, subtitle, submitText, onSubmit, children, footer = null }) {
    const [errorMsg, setErrorMsg] = useState('');
    const [submitting, setSubmitting] = useState(false);

    const handleSubmit = async (e) => {
        e.preventDefault();
        setErrorMsg('');
        setSubmitting(true);
        try {
            await onSubmit();
        } catch (err) {
            setErrorMsg(err instanceof TypeError ? 'Немає з’єднання із сервером. Спробуйте пізніше.' : err.message);
            setSubmitting(false);
        }
    };

    return (
        <Box component="form" onSubmit={handleSubmit} sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Box sx={{ mb: 1 }}>
                <Typography variant="h5" component="h1" sx={{ fontWeight: 700, mb: 0.5 }}>
                    {title}
                </Typography>
                <Typography variant="body2" color="text.secondary">
                    {subtitle}
                </Typography>
            </Box>

            {errorMsg && (
                <Alert severity="error" sx={{ borderRadius: '10px' }}>
                    {errorMsg}
                </Alert>
            )}

            {children}

            <Button type="submit" variant="contained" disabled={submitting} sx={{ ...primaryBtnSx, py: 1.2, mt: 1 }}>
                {submitting ? 'Зачекайте...' : submitText}
            </Button>
            {footer}
        </Box>
    );
}
