import { Paper, Box, Typography, TextField, Button, CircularProgress } from '@mui/material';
import AutoAwesomeRoundedIcon from '@mui/icons-material/AutoAwesomeRounded';
import AutorenewRoundedIcon from '@mui/icons-material/AutorenewRounded';
import FactCheckRoundedIcon from '@mui/icons-material/FactCheckRounded';
import CampaignRoundedIcon from '@mui/icons-material/CampaignRounded';
import DeleteSweepRoundedIcon from '@mui/icons-material/DeleteSweepRounded';
import { accentBtnSx, inputSx, primaryBtnSx, quietBtnSx } from '../../../theme/uiStyles';

function ToolbarButton({ icon, busyText, isRunning = false, onClick, sx, children, ...props }) {
    return (
        <Button
            startIcon={isRunning ? <CircularProgress size={18} color="inherit" /> : icon}
            onClick={(e) => {
                e.currentTarget.blur();
                onClick();
            }}
            sx={{ px: 2, py: 0.7, whiteSpace: 'nowrap', ...sx }}
            {...props}
        >
            {isRunning ? busyText : children}
        </Button>
    );
}

export default function ScheduleToolbar({
    genRange,
    onChangeRange,
    selectedPosition,
    generating,
    validating,
    clearingRange,
    publishing,
    onGenerate,
    onOpenRebuildConfirm,
    onValidate,
    onOpenClearConfirm,
    onOpenPublishConfirm,
}) {
    const busy = generating || clearingRange || validating || publishing;

    return (
        <Paper elevation={0} sx={{ p: 2.5, mb: 2 }}>
            <Box
                sx={{
                    display: 'grid',
                    gridTemplateColumns: { xs: '1fr 1fr', sm: 'auto auto minmax(0, 1fr)' },
                    alignItems: 'center',
                    gap: 1.5,
                    mb: 2,
                }}
            >
                {[
                    ['startDate', 'Початкова дата'],
                    ['endDate', 'Кінцева дата'],
                ].map(([field, label]) => (
                    <TextField
                        key={field}
                        label={label}
                        type="date"
                        size="small"
                        slotProps={{ inputLabel: { shrink: true } }}
                        value={genRange[field]}
                        onChange={(e) => onChangeRange(field, e.target.value)}
                        sx={{ ...inputSx, minWidth: { sm: 160 } }}
                    />
                ))}
                <Typography
                    variant="body2"
                    color="text.secondary"
                    sx={{ gridColumn: { xs: '1 / -1', sm: 'auto' }, pl: { sm: 1 } }}
                >
                    {selectedPosition
                        ? `Дії стосуються лише посади «${selectedPosition.name}» за цей період`
                        : 'Дії стосуються всіх посад за цей період'}
                </Typography>
            </Box>

            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1.25 }}>
                <ToolbarButton
                    variant="contained"
                    icon={<AutoAwesomeRoundedIcon />}
                    isRunning={generating}
                    busyText="Складаємо графік..."
                    onClick={onGenerate}
                    disabled={busy}
                    sx={primaryBtnSx}
                >
                    Згенерувати
                </ToolbarButton>
                <ToolbarButton
                    variant="contained"
                    icon={<CampaignRoundedIcon />}
                    isRunning={publishing}
                    busyText="Публікація..."
                    onClick={onOpenPublishConfirm}
                    disabled={busy}
                    sx={accentBtnSx}
                >
                    Опублікувати
                </ToolbarButton>
                <ToolbarButton
                    variant="outlined"
                    icon={<FactCheckRoundedIcon />}
                    isRunning={validating}
                    busyText="Перевірка..."
                    onClick={onValidate}
                    disabled={busy}
                    sx={quietBtnSx}
                >
                    Перевірити графік
                </ToolbarButton>
                <ToolbarButton
                    variant="outlined"
                    icon={<AutorenewRoundedIcon />}
                    onClick={onOpenRebuildConfirm}
                    disabled={busy}
                    sx={quietBtnSx}
                >
                    Перебудувати
                </ToolbarButton>
                <ToolbarButton
                    icon={<DeleteSweepRoundedIcon />}
                    isRunning={clearingRange}
                    busyText="Очищення..."
                    onClick={onOpenClearConfirm}
                    disabled={busy}
                    sx={{ color: 'var(--danger)', ml: { lg: 'auto' } }}
                >
                    Очистити
                </ToolbarButton>
            </Box>
        </Paper>
    );
}
