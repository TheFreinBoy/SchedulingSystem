import { useState } from 'react';
import {
    AppBar,
    Toolbar,
    Typography,
    Container,
    Box,
    IconButton,
    Drawer,
    List,
    ListItem,
    ListItemButton,
    ListItemIcon,
    ListItemText,
    Avatar,
    Divider,
    Menu,
    MenuItem,
} from '@mui/material';
import MenuRoundedIcon from '@mui/icons-material/MenuRounded';
import CalendarMonthRoundedIcon from '@mui/icons-material/CalendarMonthRounded';
import PeopleAltRoundedIcon from '@mui/icons-material/PeopleAltRounded';
import PersonRoundedIcon from '@mui/icons-material/PersonRounded';
import KeyRoundedIcon from '@mui/icons-material/KeyRounded';
import LogoutRoundedIcon from '@mui/icons-material/LogoutRounded';
import BadgeRoundedIcon from '@mui/icons-material/BadgeRounded';
import EventBusyRoundedIcon from '@mui/icons-material/EventBusyRounded';
import AddTaskRoundedIcon from '@mui/icons-material/AddTaskRounded';
import HomeRoundedIcon from '@mui/icons-material/HomeRounded';
import AccessTimeRoundedIcon from '@mui/icons-material/AccessTimeRounded';
import { Link, Outlet, useLocation } from 'react-router-dom';
import { useAuth, ROLE_LABELS, USER_ROLES } from '../features/auth/context/AuthContext';
import NotificationsMenu from '../features/notifications/components/NotificationsMenu';

const NAVIGATION_ITEMS = [
    { text: 'Мої зміни', path: '/', icon: <HomeRoundedIcon />, roles: [USER_ROLES.EMPLOYEE] },
    { text: 'Графіки', path: '/schedule', icon: <CalendarMonthRoundedIcon /> },
    { text: 'Відкриті зміни', path: '/open-shifts', icon: <AddTaskRoundedIcon /> },
    { text: 'Працівники', path: '/employees', icon: <PeopleAltRoundedIcon />, roles: [USER_ROLES.ADMIN] },
    { text: 'Типи змін', path: '/shift-types', icon: <AccessTimeRoundedIcon />, roles: [USER_ROLES.ADMIN] },
    { text: 'Посади', path: '/positions', icon: <BadgeRoundedIcon />, roles: [USER_ROLES.ADMIN] },
    { text: 'Відсутність', path: '/availabilities', icon: <EventBusyRoundedIcon /> },
];

export default function MainLayout() {
    const [drawerOpen, setDrawerOpen] = useState(false);
    const [profileAnchor, setProfileAnchor] = useState(null);
    const location = useLocation();
    const { user, isAdmin, logout } = useAuth();

    const visibleMenuItems = NAVIGATION_ITEMS.filter((item) => !item.roles || item.roles.includes(user.role));

    return (
        <Box sx={{ flexGrow: 1, bgcolor: 'background.default', minHeight: '100vh', color: 'text.primary' }}>
            <AppBar
                position="sticky"
                elevation={0}
                sx={{
                    bgcolor: 'rgba(24, 21, 21, 0.85)',
                    backdropFilter: 'blur(12px)',
                    borderBottom: '1px solid rgba(255, 255, 255, 0.06)',
                }}
            >
                <Toolbar sx={{ justifyContent: 'space-between', px: { xs: 2, md: 4 } }}>
                    <IconButton
                        onClick={() => setDrawerOpen(true)}
                        sx={{
                            bgcolor: '#222222',
                            color: '#F3F3F3',
                            border: '1px solid rgba(255, 255, 255, 0.08)',
                            borderRadius: '10px',
                            '&:hover': { bgcolor: '#2C2929', borderColor: '#B4F82C' },
                        }}
                    >
                        <MenuRoundedIcon />
                    </IconButton>

                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5 }}>
                        <Box
                            component="span"
                            sx={{
                                px: 1.2,
                                py: 0.4,
                                borderRadius: '4px',
                                fontSize: '0.75rem',
                                fontWeight: 700,
                                bgcolor: isAdmin ? 'rgba(180, 248, 44, 0.14)' : 'rgba(56, 189, 248, 0.14)',
                                color: isAdmin ? '#B4F82C' : '#38BDF8',
                            }}
                        >
                            {ROLE_LABELS[user.role]}
                        </Box>

                        <NotificationsMenu />

                        <Avatar
                            onClick={(e) => setProfileAnchor(e.currentTarget)}
                            sx={{
                                width: 40,
                                height: 40,
                                bgcolor: '#222222',
                                color: '#B4F82C',
                                border: '1px solid rgba(180, 248, 44, 0.35)',
                                cursor: 'pointer',
                                transition: '0.2s',
                                '&:hover': { bgcolor: 'rgba(180, 248, 44, 0.12)' },
                            }}
                        >
                            <PersonRoundedIcon fontSize="small" />
                        </Avatar>
                    </Box>

                    <Menu
                        anchorEl={profileAnchor}
                        open={Boolean(profileAnchor)}
                        onClose={() => setProfileAnchor(null)}
                        sx={{
                            mt: 1,
                            '& .MuiPaper-root': {
                                bgcolor: '#222222',
                                borderRadius: '12px',
                                border: '1px solid rgba(255, 255, 255, 0.08)',
                                minWidth: 210,
                            },
                        }}
                    >
                        <Box sx={{ px: 2, py: 1, maxWidth: 280 }}>
                            <Typography variant="body2" sx={{ fontWeight: 700 }}>
                                {user.displayName}
                            </Typography>
                            <Typography variant="caption" color="text.secondary" sx={{ wordBreak: 'break-all' }}>
                                {user.email}
                            </Typography>
                        </Box>
                        <Divider sx={{ borderColor: 'rgba(255, 255, 255, 0.06)' }} />
                        <MenuItem
                            component={Link}
                            to="/change-password"
                            onClick={() => setProfileAnchor(null)}
                            sx={{ gap: 1.5, py: 1.2 }}
                        >
                            <KeyRoundedIcon fontSize="small" sx={{ color: '#989898' }} />
                            <Typography variant="body2" sx={{ fontWeight: 600 }}>
                                Змінити пароль
                            </Typography>
                        </MenuItem>
                        <MenuItem onClick={logout} sx={{ gap: 1.5, py: 1.2, color: '#F87171' }}>
                            <LogoutRoundedIcon fontSize="small" />
                            <Typography variant="body2" sx={{ fontWeight: 600 }}>
                                Вийти
                            </Typography>
                        </MenuItem>
                    </Menu>
                </Toolbar>
            </AppBar>

            <Drawer
                anchor="left"
                open={drawerOpen}
                onClose={() => setDrawerOpen(false)}
                sx={{
                    '& .MuiDrawer-paper': {
                        width: 420,
                        bgcolor: '#1D1A1A',
                        borderRight: '1px solid rgba(255, 255, 255, 0.07)',
                        p: 3,
                    },
                }}
            >
                <Box
                    sx={{
                        height: 54,
                        mb: 2,
                        borderRadius: '12px',
                        border: '1px dashed rgba(255, 255, 255, 0.15)',
                        display: 'flex',
                        alignItems: 'center',
                        justifyContent: 'center',
                        color: 'text.secondary',
                        fontSize: '0.8rem',
                        fontWeight: 600,
                        letterSpacing: '0.08em',
                    }}
                >
                    SCHEDULING SYSTEM
                </Box>

                <Divider sx={{ borderColor: 'rgba(255, 255, 255, 0.06)', mb: 2 }} />

                <List sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
                    {visibleMenuItems.map((item) => {
                        const isActive = location.pathname === item.path;
                        return (
                            <ListItem key={item.path} disablePadding>
                                <ListItemButton
                                    component={Link}
                                    to={item.path}
                                    onClick={() => setDrawerOpen(false)}
                                    sx={{
                                        borderRadius: '10px',
                                        bgcolor: isActive ? 'rgba(180, 248, 44, 0.14)' : 'transparent',
                                        color: isActive ? '#B4F82C' : '#F3F3F3',
                                        '&:hover': {
                                            bgcolor: isActive
                                                ? 'rgba(180, 248, 44, 0.2)'
                                                : 'rgba(255, 255, 255, 0.05)',
                                        },
                                    }}
                                >
                                    <ListItemIcon sx={{ minWidth: 38, color: isActive ? '#B4F82C' : '#989898' }}>
                                        {item.icon}
                                    </ListItemIcon>
                                    <ListItemText
                                        disableTypography
                                        primary={
                                            <Typography sx={{ fontWeight: isActive ? 700 : 500, fontSize: '0.95rem' }}>
                                                {item.text}
                                            </Typography>
                                        }
                                    />
                                </ListItemButton>
                            </ListItem>
                        );
                    })}
                </List>
            </Drawer>

            <Container maxWidth="xl" sx={{ mt: 3, px: { xs: 2, md: 4 } }}>
                <Outlet />
            </Container>
        </Box>
    );
}
