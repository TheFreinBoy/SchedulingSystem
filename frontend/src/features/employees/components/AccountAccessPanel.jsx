import { Box, Button, Stack, Typography } from '@mui/material';
import { ACCOUNT_STATUS_LABELS } from '../accountStatuses';

export default function AccountAccessPanel({ status, isActiveEmployee, saving, onGrant, onRevoke }) {
    const hasAccess = status === 'Active' || status === 'Pending';

    return (
        <Box sx={{ p: 2, borderRadius: '12px', bgcolor: '#1D1A1A', border: '1px solid rgba(255, 255, 255, 0.08)' }}>
            <Stack
                direction={{ xs: 'column', sm: 'row' }}
                spacing={1.5}
                sx={{ justifyContent: 'space-between', alignItems: { sm: 'center' } }}
            >
                <Box>
                    <Typography variant="body2" sx={{ fontWeight: 700 }}>
                        Доступ до системи
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {isActiveEmployee ? ACCOUNT_STATUS_LABELS[status] : 'Закрито: працівник в архіві'}
                    </Typography>
                </Box>
                {isActiveEmployee && (
                    <Stack direction="row" spacing={1}>
                        {hasAccess && (
                            <Button size="small" onClick={onRevoke} disabled={saving} sx={{ color: '#F87171' }}>
                                Закрити доступ
                            </Button>
                        )}
                        <Button size="small" onClick={onGrant} disabled={saving} sx={{ color: '#B4F82C' }}>
                            {hasAccess ? 'Скинути пароль' : 'Надати доступ'}
                        </Button>
                    </Stack>
                )}
            </Stack>
        </Box>
    );
}
