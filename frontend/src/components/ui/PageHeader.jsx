import { Box, Typography } from '@mui/material';
import { displayFont } from '../../theme/uiStyles';
import PosterCalendar from './PosterCalendar';

/** Вузька плашка з назвою сторінки на всю ширину екрана, продовжує верхню панель. */
export default function PageHeader({ title, subtitle, action = null, isWorking = false }) {
    return (
        <Box
            className="on-black"
            sx={{
                mx: { xs: -2, md: -4 },
                mb: 2.5,
                px: { xs: 2, md: 4 },
                pt: 1,
                pb: 2,
                display: 'flex',
                flexDirection: { xs: 'column', md: 'row' },
                alignItems: { xs: 'stretch', md: 'center' },
                justifyContent: 'space-between',
                gap: 2,
                bgcolor: 'var(--black)',
                color: '#FFFFFF',
            }}
        >
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 2, minWidth: 0 }}>
                <PosterCalendar size="44px" isWorking={isWorking} style={{ position: 'static', flexShrink: 0 }} />
                <Box sx={{ minWidth: 0 }}>
                    <Typography
                        variant="h4"
                        component="h1"
                        className="poster__title"
                        sx={{
                            fontFamily: displayFont,
                            fontWeight: 400,
                            fontSize: 'clamp(1.3rem, 1.1rem + 0.7vw, 1.75rem)',
                            lineHeight: 1.2,
                        }}
                    >
                        {title}
                    </Typography>
                    {subtitle && (
                        <Typography variant="body2" sx={{ mt: 0.3, textWrap: 'pretty', color: 'rgba(255, 255, 255, .78)' }}>
                            {subtitle}
                        </Typography>
                    )}
                </Box>
            </Box>
            {action && <Box sx={{ flexShrink: 0 }}>{action}</Box>}
        </Box>
    );
}
