import { useState } from 'react';
import { Box, IconButton, Typography } from '@mui/material';
import MenuRoundedIcon from '@mui/icons-material/MenuRounded';
import { Outlet, useLocation } from 'react-router-dom';
import ThemeToggle from '../components/ui/ThemeToggle';
import { useAuth } from '../features/auth/context/AuthContext';
import NotificationsMenu from '../features/notifications/components/NotificationsMenu';
import { useNow } from '../hooks/useNow';
import { condensedFont } from '../theme/uiStyles';
import { formatClock } from '../utils/dateUtils';
import NavigationDrawer from './components/NavigationDrawer';
import ProfileMenu from './components/ProfileMenu';
import { getNavigationItems } from './navigation';

export default function MainLayout() {
    const [drawerOpen, setDrawerOpen] = useState(false);
    const { user } = useAuth();
    const { pathname } = useLocation();
    const now = useNow();

    return (
        <Box sx={{ minHeight: '100dvh' }}>
            <Box
                component="header"
                className="on-black"
                sx={{
                    position: 'sticky',
                    top: 0,
                    zIndex: 1100,
                    height: 56,
                    px: { xs: 1, md: 2.5 },
                    display: 'flex',
                    alignItems: 'center',
                    gap: 1.5,
                    bgcolor: 'var(--black)',
                    color: '#FFFFFF',
                }}
            >
                <IconButton
                    onClick={() => setDrawerOpen(true)}
                    aria-label="Відкрити меню"
                    sx={{ color: '#FFFFFF', '&:hover': { color: 'var(--yellow)' } }}
                >
                    <MenuRoundedIcon sx={{ fontSize: 28 }} />
                </IconButton>
                <Typography sx={{ fontFamily: condensedFont, fontWeight: 600, fontSize: '1.45rem' }}>{formatClock(now)}</Typography>
                <Box sx={{ ml: 'auto', display: 'flex', alignItems: 'center', gap: 0.5 }}>
                    <NotificationsMenu />
                    <ThemeToggle />
                    <ProfileMenu />
                </Box>
            </Box>

            <NavigationDrawer
                open={drawerOpen}
                onClose={() => setDrawerOpen(false)}
                items={getNavigationItems(user.role)}
            />

            <Box component="main" key={pathname} sx={{ px: { xs: 2, md: 4 }, pb: 2 }}>
                <Outlet />
            </Box>
        </Box>
    );
}
