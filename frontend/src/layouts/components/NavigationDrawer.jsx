import { Box, Drawer, IconButton } from '@mui/material';
import CloseRoundedIcon from '@mui/icons-material/CloseRounded';
import { Link, useLocation } from 'react-router-dom';
import { condensedFont } from '../../theme/uiStyles';

const ITEM_DELAY_MS = 50;

export default function NavigationDrawer({ open, onClose, items }) {
    const { pathname } = useLocation();

    return (
        <Drawer
            anchor="left"
            open={open}
            onClose={onClose}
            slotProps={{
                paper: {
                    className: 'poster on-black',
                    sx: {
                        width: 360,
                        maxWidth: '92vw',
                        border: 'none',
                        position: 'fixed',
                        bgcolor: 'var(--poster)',
                        color: '#FFFFFF',
                        overflow: 'hidden auto',
                        '--wedge': 'polygon(0 0, 100% 0, 100% 90%, 0 100%)',
                    },
                },
            }}
        >
            <div className="poster__wedge" />

            <IconButton onClick={onClose} aria-label="Закрити меню" sx={{ m: 1.5, alignSelf: 'flex-start', color: '#FFFFFF' }}>
                <CloseRoundedIcon sx={{ fontSize: 28 }} />
            </IconButton>

            <Box component="nav" aria-label="Розділи" sx={{ pt: 1, pb: 14 }}>
                {items.map((item, index) => {
                    const isActive = item.path === pathname;
                    return (
                        <Box
                            key={item.path}
                            component={Link}
                            to={item.path}
                            onClick={onClose}
                            aria-current={isActive ? 'page' : undefined}
                            className="slam"
                            style={{ '--delay': `${80 + index * ITEM_DELAY_MS}ms` }}
                            sx={{
                                px: 3,
                                py: 1.4,
                                display: 'flex',
                                alignItems: 'center',
                                gap: 1.75,
                                bgcolor: isActive ? 'rgba(255, 255, 255, .07)' : 'transparent',
                                boxShadow: isActive ? 'inset 3px 0 0 var(--yellow)' : 'none',
                                color: isActive ? '#FFFFFF' : 'rgba(255, 255, 255, .78)',
                                fontFamily: condensedFont,
                                fontWeight: 600,
                                fontSize: '1.4rem',
                                lineHeight: 1.2,
                                textDecoration: 'none',
                                transition: 'background-color .2s, color .2s, padding-left .2s',
                                '&:hover': { pl: 3.75, bgcolor: 'rgba(255, 255, 255, .07)', color: '#FFFFFF' },
                            }}
                        >
                            {item.icon}
                            {item.text}
                        </Box>
                    );
                })}
            </Box>
        </Drawer>
    );
}
