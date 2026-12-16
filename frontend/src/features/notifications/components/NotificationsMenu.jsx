import { useState } from 'react';
import { Badge, Box, IconButton, Menu, MenuItem, Typography } from '@mui/material';
import NotificationsNoneRoundedIcon from '@mui/icons-material/NotificationsNoneRounded';
import { useNavigate } from 'react-router-dom';
import { formatDateTime } from '../../../utils/dateUtils';
import { useNotifications } from '../hooks/useNotifications';

const TARGET_PATHS = {
    SchedulePublished: '/',
    AbsenceRequest: '/availabilities',
    AbsenceDecision: '/availabilities',
    OpenShiftsPublished: '/open-shifts',
    OpenShiftTaken: '/schedule',
    OpenShiftRequest: '/open-shifts',
    OpenShiftDecision: '/open-shifts',
};

export default function NotificationsMenu() {
    const { items, unreadCount, openFeed } = useNotifications();
    const [anchor, setAnchor] = useState(null);
    const navigate = useNavigate();

    const handleOpen = (e) => {
        setAnchor(e.currentTarget);
        openFeed();
    };

    const handleSelect = (item) => {
        setAnchor(null);
        navigate(TARGET_PATHS[item.type] ?? '/');
    };

    return (
        <>
            <IconButton
                onClick={handleOpen}
                aria-label={unreadCount > 0 ? `Сповіщення, непрочитаних: ${unreadCount}` : 'Сповіщення'}
                sx={{ color: '#F3F3F3' }}
            >
                <Badge
                    badgeContent={unreadCount}
                    max={99}
                    sx={{ '& .MuiBadge-badge': { bgcolor: '#B4F82C', color: '#181515', fontWeight: 700 } }}
                >
                    <NotificationsNoneRoundedIcon />
                </Badge>
            </IconButton>

            <Menu
                anchorEl={anchor}
                open={Boolean(anchor)}
                onClose={() => setAnchor(null)}
                sx={{
                    mt: 1,
                    '& .MuiPaper-root': {
                        bgcolor: '#222222',
                        borderRadius: '12px',
                        border: '1px solid rgba(255, 255, 255, 0.08)',
                        width: 380,
                        maxWidth: 'calc(100vw - 32px)',
                        maxHeight: 460,
                    },
                }}
            >
                {items.length === 0 ? (
                    <MenuItem disabled>Сповіщень поки немає</MenuItem>
                ) : (
                    items.map((item) => (
                        <MenuItem
                            key={item.id}
                            onClick={() => handleSelect(item)}
                            sx={{ whiteSpace: 'normal', alignItems: 'flex-start', gap: 1.2, py: 1.2 }}
                        >
                            <Box
                                sx={{
                                    mt: 0.8,
                                    width: 8,
                                    height: 8,
                                    flexShrink: 0,
                                    borderRadius: '50%',
                                    bgcolor: item.isRead ? 'transparent' : '#B4F82C',
                                }}
                            />
                            <Box sx={{ minWidth: 0 }}>
                                <Typography
                                    variant="body2"
                                    sx={{ fontWeight: item.isRead ? 400 : 700, overflowWrap: 'anywhere' }}
                                >
                                    {item.message}
                                </Typography>
                                <Typography variant="caption" color="text.secondary">
                                    {formatDateTime(item.createdAt)}
                                </Typography>
                            </Box>
                        </MenuItem>
                    ))
                )}
            </Menu>
        </>
    );
}
