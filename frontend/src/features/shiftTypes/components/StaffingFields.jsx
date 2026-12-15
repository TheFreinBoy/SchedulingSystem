import { Box, Button, IconButton, Stack, TextField, Typography } from '@mui/material';
import AddRoundedIcon from '@mui/icons-material/AddRounded';
import DeleteOutlineRoundedIcon from '@mui/icons-material/DeleteOutlineRounded';
import { inputSx } from '../../../theme/uiStyles';
import { getTodayStr } from '../../../utils/dateUtils';
import { WEEKDAY_LABELS } from '../../../utils/staffing';

const presetBtnSx = { color: '#B4F82C', fontWeight: 600, borderRadius: '8px' };
const countInputProps = { htmlInput: { min: 0 } };

export default function StaffingFields({ weekdayStaffCounts, staffingExceptions, onChangeField }) {
    const monday = weekdayStaffCounts[0];

    const handleChangeDay = (day, value) =>
        onChangeField(
            'weekdayStaffCounts',
            weekdayStaffCounts.map((count, index) => (index === day ? value : count))
        );

    const handleChangeException = (index, field, value) =>
        onChangeField(
            'staffingExceptions',
            staffingExceptions.map((item, i) => (i === index ? { ...item, [field]: value } : item))
        );

    return (
        <>
            <Box>
                <Stack direction="row" sx={{ mb: 1, justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap' }}>
                    <Typography variant="subtitle2" sx={{ color: '#F3F3F3' }}>
                        Потрібно персоналу за днями
                    </Typography>
                    <Box>
                        <Button
                            size="small"
                            onClick={() => onChangeField('weekdayStaffCounts', Array(7).fill(monday))}
                            sx={presetBtnSx}
                        >
                            Щодня як у Пн
                        </Button>
                        <Button
                            size="small"
                            onClick={() =>
                                onChangeField(
                                    'weekdayStaffCounts',
                                    weekdayStaffCounts.map((_, day) => (day < 5 ? monday : 0))
                                )
                            }
                            sx={presetBtnSx}
                        >
                            Лише будні
                        </Button>
                    </Box>
                </Stack>
                <Box sx={{ display: 'grid', gridTemplateColumns: { xs: 'repeat(4, 1fr)', sm: 'repeat(7, 1fr)' }, gap: 1 }}>
                    {WEEKDAY_LABELS.map((label, day) => (
                        <TextField
                            key={label}
                            label={label}
                            type="number"
                            size="small"
                            slotProps={countInputProps}
                            value={weekdayStaffCounts[day]}
                            onChange={(e) => handleChangeDay(day, e.target.value)}
                            sx={inputSx}
                        />
                    ))}
                </Box>
            </Box>

            <Box>
                <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center' }}>
                    <Typography variant="subtitle2" sx={{ color: '#F3F3F3' }}>
                        Винятки на окремі дати
                    </Typography>
                    <Button
                        size="small"
                        startIcon={<AddRoundedIcon />}
                        onClick={() =>
                            onChangeField('staffingExceptions', [
                                ...staffingExceptions,
                                { date: getTodayStr(), requiredStaffCount: 0, comment: '' },
                            ])
                        }
                        sx={presetBtnSx}
                    >
                        Додати
                    </Button>
                </Stack>

                {staffingExceptions.length === 0 ? (
                    <Typography variant="body2" color="text.secondary">
                        Наприклад, 0 людей у свято або більше під час інвентаризації
                    </Typography>
                ) : (
                    <Stack spacing={1.5} sx={{ mt: 1.5 }}>
                        {staffingExceptions.map((item, index) => (
                            <Stack key={index} direction="row" spacing={1} sx={{ alignItems: 'center' }}>
                                <TextField
                                    label="Дата"
                                    type="date"
                                    size="small"
                                    slotProps={{ inputLabel: { shrink: true } }}
                                    value={item.date}
                                    onChange={(e) => handleChangeException(index, 'date', e.target.value)}
                                    sx={{ ...inputSx, minWidth: 150 }}
                                />
                                <TextField
                                    label="Людей"
                                    type="number"
                                    size="small"
                                    slotProps={countInputProps}
                                    value={item.requiredStaffCount}
                                    onChange={(e) =>
                                        handleChangeException(index, 'requiredStaffCount', e.target.value)
                                    }
                                    sx={{ ...inputSx, width: 90, flexShrink: 0 }}
                                />
                                <TextField
                                    label="Коментар"
                                    size="small"
                                    fullWidth
                                    slotProps={{ htmlInput: { maxLength: 200 } }}
                                    value={item.comment}
                                    onChange={(e) => handleChangeException(index, 'comment', e.target.value)}
                                    sx={inputSx}
                                />
                                <IconButton
                                    aria-label="Видалити виняток"
                                    onClick={() =>
                                        onChangeField(
                                            'staffingExceptions',
                                            staffingExceptions.filter((_, i) => i !== index)
                                        )
                                    }
                                    sx={{ color: '#F87171' }}
                                >
                                    <DeleteOutlineRoundedIcon />
                                </IconButton>
                            </Stack>
                        ))}
                    </Stack>
                )}
            </Box>
        </>
    );
}
