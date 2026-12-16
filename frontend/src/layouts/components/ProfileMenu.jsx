import { useState } from 'react';
import { Avatar, Box, ButtonBase, Divider, Menu, MenuItem, Typography } from '@mui/material';
import KeyRoundedIcon from '@mui/icons-material/KeyRounded';
import LogoutRoundedIcon from '@mui/icons-material/LogoutRounded';
import { Link } from 'react-router-dom';
import { useAuth, ROLE_LABELS } from '../../features/auth/context/AuthContext';
import { menuPaperSx } from '../../theme/uiStyles';

const getInitials = (name) =>
    name
        .split(' ')
        .slice(0, 2)
        .map((part) => part.charAt(0).toUpperCase())
        .join('');

export default function ProfileMenu() {
    const [anchor, setAnchor] = useState(null);
    const { user, logout } = useAuth();
    const close = () => setAnchor(null);

    return (
        <>
            <ButtonBase
                onClick={(e) => setAnchor(e.currentTarget)}
                aria-label="Профіль"
                aria-haspopup="menu"
                sx={{
                    p: 0.6,
                    gap: 1.2,
                    textAlign: 'left',
                    color: 'inherit',
                    transition: 'background-color .2s',
                    '&:hover': { bgcolor: 'rgba(255, 255, 255, .14)' },
                }}
            >
                <Avatar
                    variant="rounded"
                    sx={{ width: 32, height: 32, bgcolor: 'var(--yellow)', color: 'var(--black)', fontSize: '0.85rem', fontWeight: 600 }}
                >
                    {getInitials(user.displayName)}
                </Avatar>
                <Box sx={{ display: { xs: 'none', sm: 'block' }, minWidth: 0, pr: 0.5 }}>
                    <Typography noWrap sx={{ fontWeight: 700, fontSize: '0.98rem', lineHeight: 1.2 }}>
                        {user.displayName}
                    </Typography>
                    <Typography sx={{ fontSize: '0.86rem', lineHeight: 1.2 }}>{ROLE_LABELS[user.role]}</Typography>
                </Box>
            </ButtonBase>

            <Menu
                anchorEl={anchor}
                open={Boolean(anchor)}
                onClose={close}
                slotProps={{ paper: { sx: { ...menuPaperSx, minWidth: 220 } } }}
            >
                <Box sx={{ px: 2, py: 1, maxWidth: 280 }}>
                    <Typography variant="body2" sx={{ fontWeight: 700 }}>
                        {user.displayName}
                    </Typography>
                    <Typography variant="caption" color="text.secondary" sx={{ wordBreak: 'break-all' }}>
                        {user.email}
                    </Typography>
                </Box>
                <Divider sx={{ borderColor: 'var(--line)' }} />
                <MenuItem component={Link} to="/change-password" onClick={close} sx={{ gap: 1.5, py: 1.2, fontWeight: 600 }}>
                    <KeyRoundedIcon fontSize="small" sx={{ color: 'var(--muted)' }} />
                    Змінити пароль
                </MenuItem>
                <MenuItem onClick={logout} sx={{ gap: 1.5, py: 1.2, fontWeight: 600, color: 'var(--danger)' }}>
                    <LogoutRoundedIcon fontSize="small" />
                    Вийти
                </MenuItem>
            </Menu>
        </>
    );
}
