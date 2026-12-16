import { Box, IconButton } from '@mui/material';
import CloseRoundedIcon from '@mui/icons-material/CloseRounded';
import { POSITION_PALETTE } from '../../../theme/uiStyles';
import { formatTimeDisplay } from '../../../utils/formatters';

const ellipsisSx = { overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' };

/** Працівник бачить тонованими лише свої зміни, адміністратор бачить так усі призначені. */
function getCardColors({ isUnassigned, isTinted, palette }) {
    if (isUnassigned) return { color: 'var(--danger)', border: '1px dashed color-mix(in srgb, var(--danger) 55%, transparent)' };
    return {
        color: isTinted ? 'var(--ink)' : 'var(--muted)',
        bgcolor: isTinted ? palette.tint : 'transparent',
        border: '1px solid transparent',
        boxShadow: `inset 3px 0 0 ${isTinted ? palette.color : 'var(--line)'}`,
    };
}

export default function ScheduleEventCard({
    event,
    isFresh,
    isAdmin,
    showPositionName,
    positionColorMap,
    onQuickDelete,
}) {
    const {
        shiftType,
        shiftTypeShortCode,
        startTime,
        endTime,
        isUnassigned,
        isOwn,
        rawDate,
        positionId,
        positionName,
    } = event.extendedProps;

    const palette = positionColorMap[positionId] ?? POSITION_PALETTE[0];
    const shortShiftType = shiftTypeShortCode || (shiftType ? shiftType.charAt(0).toUpperCase() : '');
    const period = `${formatTimeDisplay(startTime)}–${formatTimeDisplay(endTime)}`;

    return (
        <Box
            className={`shift-card${isFresh ? ' shift-card--fresh' : ''}`}
            style={{ '--order': Number(rawDate.slice(8)) }}
            title={`${event.title}: ${shiftType}, ${period}${positionName ? `, ${positionName}` : ''}`}
            sx={{
                ...getCardColors({ isUnassigned, isTinted: isAdmin || isOwn, palette }),
                position: 'relative',
                width: '100%',
                overflow: 'hidden',
                borderRadius: '3px',
                cursor: isAdmin ? 'grab' : 'default',
                transition: 'filter .15s',
                ...(isAdmin && {
                    '&:hover': { filter: 'brightness(.95)' },
                    '&:hover .quick-delete-btn, & .quick-delete-btn:focus-visible': { opacity: 1 },
                }),
            }}
        >
            <Box
                sx={{
                    display: 'flex',
                    alignItems: 'baseline',
                    gap: 0.7,
                    pl: 1,
                    pr: 0.6,
                    py: 0.2,
                    fontSize: '0.82rem',
                    fontWeight: 500,
                    lineHeight: 1.45,
                }}
            >
                <Box component="span" sx={{ fontWeight: 700 }}>
                    {shortShiftType}
                </Box>
                <Box component="span" sx={ellipsisSx}>
                    {event.title}
                </Box>
                {showPositionName && positionName && (
                    <Box
                        component="span"
                        sx={{
                            ...ellipsisSx,
                            flexShrink: 2,
                            ml: 'auto',
                            color: 'var(--muted)',
                            fontWeight: 400,
                            fontSize: '0.76rem',
                            display: { xs: 'none', xl: 'inline' },
                        }}
                    >
                        {positionName}
                    </Box>
                )}
            </Box>

            {isAdmin && (
                <IconButton
                    className="quick-delete-btn"
                    size="small"
                    aria-label={`Видалити зміну: ${event.title}, ${rawDate}`}
                    onClick={(e) => {
                        e.stopPropagation();
                        e.currentTarget.blur();
                        onQuickDelete({ id: event.id, title: event.title, date: rawDate, shiftType });
                    }}
                    sx={{
                        position: 'absolute',
                        top: 0,
                        right: 0,
                        p: 0.4,
                        opacity: 0,
                        borderRadius: 0,
                        bgcolor: 'var(--surface)',
                        color: 'var(--muted)',
                        transition: 'opacity .15s, background-color .15s',
                        '&:hover': { bgcolor: 'var(--red)', color: '#FFFFFF' },
                    }}
                >
                    <CloseRoundedIcon sx={{ fontSize: 16 }} />
                </IconButton>
            )}
        </Box>
    );
}
