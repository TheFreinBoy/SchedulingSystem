import { TextField, MenuItem, Stack } from '@mui/material';
import { inputSx } from '../../../theme/uiStyles';
import { formatEmployeeFullName } from '../../../utils/formatters';

export default function AvailabilityFormFields({
    formData,
    showEmployee,
    employees,
    absenceTypes,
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
            {showEmployee && (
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
            )}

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

            <TextField
                select
                label="Причина"
                fullWidth
                value={formData.absenceTypeId}
                onChange={(e) => onChangeField('absenceTypeId', e.target.value)}
                sx={inputSx}
            >
                {absenceTypes.map((type) => (
                    <MenuItem key={type.id} value={type.id}>
                        {type.name}
                    </MenuItem>
                ))}
            </TextField>

            <TextField
                label="Коментар (необов'язково)"
                fullWidth
                multiline
                maxRows={4}
                slotProps={{ htmlInput: { maxLength: 500 } }}
                value={formData.comment}
                onChange={(e) => onChangeField('comment', e.target.value)}
                sx={inputSx}
            />
        </>
    );
}
