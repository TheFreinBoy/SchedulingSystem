import { TextField, MenuItem, Stack, Box, Chip } from '@mui/material';
import { inputSx } from '../../../theme/uiStyles';
import { formatEmployeeFullName } from '../../../utils/formatters';

const QUICK_REASONS = ['Відпустка', 'Лікарняний', 'Відгул', 'Особисті обставини'];

export default function AvailabilityFormFields({
    formData,
    employees,
    onChangeField,
}) {
    const handleStartDateChange = (e) => {
        const nextStart = e.target.value;
        onChangeField('startDate', nextStart);
        if (formData.endDate < nextStart) {
            onChangeField('endDate', nextStart);
        }
    };

    return (
        <>
            <TextField
                select
                label="Працівник"
                fullWidth
                value={formData.employeeId}
                onChange={(e) => onChangeField('employeeId', e.target.value)}
                sx={inputSx}
            >
                {employees.map((emp) => (
                    <MenuItem key={emp.id} value={emp.id}>
                        {formatEmployeeFullName(emp)} ({emp.positionName})
                    </MenuItem>
                ))}
            </TextField>

            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <TextField
                    label="Початкова дата"
                    type="date"
                    fullWidth
                    slotProps={{ inputLabel: { shrink: true } }}
                    value={formData.startDate}
                    onChange={handleStartDateChange}
                    sx={inputSx}
                />
                <TextField
                    label="Кінцева дата"
                    type="date"
                    fullWidth
                    slotProps={{ inputLabel: { shrink: true } }}
                    value={formData.endDate}
                    onChange={(e) => onChangeField('endDate', e.target.value)}
                    sx={inputSx}
                />
            </Stack>

            <Box>
                <TextField
                    label="Причина"
                    fullWidth
                    value={formData.reason}
                    onChange={(e) => onChangeField('reason', e.target.value)}
                    sx={inputSx}
                />
                <Stack direction="row" spacing={1} sx={{ mt: 1, flexWrap: 'wrap', gap: 0.8 }}>
                    {QUICK_REASONS.map((preset) => (
                        <Chip
                            key={preset}
                            label={preset}
                            size="small"
                            onClick={() => onChangeField('reason', preset)}
                            sx={{
                                bgcolor: formData.reason === preset ? 'rgba(180, 248, 44, 0.2)' : '#1D1A1A',
                                color: formData.reason === preset ? '#B4F82C' : '#989898',
                                border: '1px solid rgba(255, 255, 255, 0.08)',
                                fontWeight: 600,
                                '&:hover': { bgcolor: 'rgba(180, 248, 44, 0.14)', color: '#B4F82C' },
                            }}
                        />
                    ))}
                </Stack>
            </Box>
        </>
    );
}
