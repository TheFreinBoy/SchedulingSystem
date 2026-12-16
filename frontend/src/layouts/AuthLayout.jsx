import { Box, Paper, Typography } from '@mui/material';
import { Outlet } from 'react-router-dom';
import PosterCalendar from '../components/ui/PosterCalendar';
import { useNow } from '../hooks/useNow';
import { displayFont } from '../theme/uiStyles';
import { formatFullDate } from '../utils/dateUtils';

export default function AuthLayout() {
    const now = useNow();

    return (
        <Box
            className="poster on-black"
            sx={{
                minHeight: '100dvh',
                display: 'grid',
                gridTemplateColumns: { xs: '1fr', md: 'minmax(0, 1fr) minmax(340px, 430px)' },
                alignContent: { xs: 'start', md: 'center' },
                alignItems: 'center',
                gap: { xs: 4, md: 5 },
                px: { xs: 2, sm: 4, lg: 9 },
                py: { xs: 4, md: 5 },
                '--wedge': {
                    xs: 'polygon(0 0, 125% 0, 55% 100%, 0 100%)',
                    md: 'polygon(0 0, 84% 0, 56% 100%, 0 100%)',
                },
            }}
        >
            <div className="poster__wedge" />
            <Box sx={{ position: 'absolute', zIndex: -1, inset: 0 }}>
                <PosterCalendar size="min(34vh, 52vw)" style={{ left: '34%', bottom: '-9vh' }} />
            </Box>

            <Box sx={{ alignSelf: 'start', pt: { xs: 2, md: 6 } }}>
                <Typography
                    component="p"
                    className="poster__title"
                    sx={{ fontFamily: displayFont, fontSize: 'clamp(2.3rem, 1rem + 4.6vw, 5.4rem)', lineHeight: 1.02 }}
                >
                    Scheduling
                    <br />
                    <Box component="span" sx={{ color: 'var(--yellow)' }}>
                        System
                    </Box>
                </Typography>
                <Typography sx={{ mt: 2, fontSize: { xs: '1rem', md: '1.15rem' }, color: 'rgba(255, 255, 255, .78)' }}>
                    {formatFullDate(now)}
                </Typography>
            </Box>

            <Paper
                elevation={0}
                className="slam"
                style={{ '--delay': '180ms' }}
                sx={{ p: { xs: 3, sm: 4 }, width: '100%', maxWidth: 430, justifySelf: 'center', color: 'var(--ink)' }}
            >
                <Outlet />
            </Paper>
        </Box>
    );
}
