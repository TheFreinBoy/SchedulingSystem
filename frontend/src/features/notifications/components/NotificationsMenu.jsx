import { useState } from 'react';
import { Badge, Box, IconButton, Menu, MenuItem, Typography } from '@mui/material';
import NotificationsNoneRoundedIcon from '@mui/icons-material/NotificationsNoneRounded';
import { useNavigate } from 'react-router-dom';
import { menuPaperSx } from '../../../theme/uiStyles';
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
                sx={{ color: 'inherit' }}
            >
                <Badge
                    badgeContent={unreadCount}
                    max={99}
                    sx={{ '& .MuiBadge-badge': { bgcolor: 'var(--yellow)', color: 'var(--black)', fontWeight: 700 } }}
                >
                    <NotificationsNoneRoundedIcon />
                </Badge>
            </IconButton>

            <Menu
                anchorEl={anchor}
                open={Boolean(anchor)}
                onClose={() => setAnchor(null)}
                slotProps={{
                    paper: { sx: { ...menuPaperSx, width: 380, maxWidth: 'calc(100vw - 32px)', maxHeight: 460 } },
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
                                    borderRadius: '2px',
                                    flexShrink: 0,
                                    bgcolor: item.isRead ? 'transparent' : 'var(--red)',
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
