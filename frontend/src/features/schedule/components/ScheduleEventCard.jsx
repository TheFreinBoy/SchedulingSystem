import { Box, Typography, IconButton } from '@mui/material';
import CloseRoundedIcon from '@mui/icons-material/CloseRounded';

export default function ScheduleEventCard({
    event,
    isAdmin,
    showPositionName,
    positionColorMap,
    onQuickDelete,
}) {
    const {
        shiftType,
        shiftTypeShortCode,
        isUnassigned,
        isOwn,
        rawDate,
        positionId,
        positionName,
    } = event.extendedProps;

    const palette = positionId ? positionColorMap[positionId] : null;
    const accentColor = isUnassigned ? '#F87171' : palette?.accent || '#38BDF8';
    const bgColor = isUnassigned
        ? 'rgba(248, 113, 113, 0.14)'
        : palette?.bg || 'rgba(56, 189, 248, 0.14)';
    const shortShiftType =
        shiftTypeShortCode || (shiftType ? shiftType.charAt(0).toUpperCase() : '');

    return (
        <Box
            sx={{
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'space-between',
                gap: 0.5,
                bgcolor: bgColor,
                ...(isOwn && { outline: '1.5px solid #B4F82C', outlineOffset: '-1.5px' }),
                borderLeft: `3.5px solid ${accentColor}`,
                borderRadius: '4px',
                px: 0.9,
                py: 0.35,
                overflow: 'hidden',
                cursor: isAdmin ? 'grab' : 'default',
                transition: '0.15s',
                '&:hover .quick-delete-btn': { opacity: 1 },
                ...(isAdmin && { '&:hover': { filter: 'brightness(1.2)' } }),
            }}
        >
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75, overflow: 'hidden', minWidth: 0 }}>
                <Typography
                    component="span"
                    sx={{ fontSize: '0.76rem', fontWeight: 800, color: accentColor, whiteSpace: 'nowrap' }}
                >
                    {shortShiftType}
                </Typography>
                <Typography
                    component="span"
                    sx={{
                        fontSize: '0.76rem',
                        fontWeight: 600,
                        color: '#F3F3F3',
                        overflow: 'hidden',
                        textOverflow: 'ellipsis',
                        whiteSpace: 'nowrap',
                    }}
                >
                    {event.title}
                </Typography>
                {showPositionName && positionName && (
                    <Typography
                        component="span"
                        sx={{
                            fontSize: '0.66rem',
                            fontWeight: 600,
                            color: '#989898',
                            whiteSpace: 'nowrap',
                            display: { xs: 'none', xl: 'inline' },
                        }}
                    >
                        · {positionName}
                    </Typography>
                )}
            </Box>

            {isAdmin && (
                <IconButton
                    className="quick-delete-btn"
                    size="small"
                    onClick={(e) => {
                        e.stopPropagation();
                        e.currentTarget.blur();
                        onQuickDelete({
                            id: event.id,
                            title: event.title,
                            date: rawDate,
                            shiftType,
                        });
                    }}
                    sx={{
                        p: 0.15,
                        opacity: 0,
                        color: '#989898',
                        transition: 'opacity 0.15s, color 0.15s',
                        '&:hover': { color: '#F87171', bgcolor: 'rgba(248, 113, 113, 0.15)' },
                    }}
                >
                    <CloseRoundedIcon sx={{ fontSize: 14 }} />
                </IconButton>
            )}
        </Box>
    );
}
