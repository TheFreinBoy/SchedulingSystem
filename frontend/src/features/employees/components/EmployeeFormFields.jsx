import { TextField, MenuItem, Stack } from '@mui/material';
import { inputSx } from '../../../theme/uiStyles';

export default function EmployeeFormFields({
    formData,
    positions,
    isEditing,
    onChangeField,
}) {
    const handleInput = (field) => (e) => onChangeField(field, e.target.value);

    return (
        <>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <TextField
                    label="Прізвище"
                    fullWidth
                    value={formData.lastName}
                    onChange={handleInput('lastName')}
                    sx={inputSx}
                />
                <TextField
                    label="Ім'я"
                    fullWidth
                    value={formData.firstName}
                    onChange={handleInput('firstName')}
                    sx={inputSx}
                />
                <TextField
                    label="По батькові"
                    fullWidth
                    value={formData.middleName}
                    onChange={handleInput('middleName')}
                    sx={inputSx}
                />
            </Stack>

            <TextField
                label="Email"
                type="email"
                fullWidth
                value={formData.email}
                onChange={handleInput('email')}
                sx={inputSx}
            />

            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <TextField
                    select
                    label="Посада"
                    fullWidth
                    value={formData.positionId}
                    onChange={handleInput('positionId')}
                    sx={inputSx}
                >
                    {positions.map((pos) => (
                        <MenuItem key={pos.id} value={pos.id}>
                            {pos.name}
                        </MenuItem>
                    ))}
                </TextField>

                {isEditing && (
                    <TextField
                        select
                        label="Статус"
                        fullWidth
                        value={formData.isActive ? 'true' : 'false'}
                        onChange={(e) => onChangeField('isActive', e.target.value === 'true')}
                        sx={inputSx}
                    >
                        <MenuItem value="true">Активний</MenuItem>
                        <MenuItem value="false">Архівний (неактивний)</MenuItem>
                    </TextField>
                )}
            </Stack>

            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <TextField
                    label="Макс. годин / тиждень"
                    type="number"
                    fullWidth
                    value={formData.maxHoursPerWeek}
                    onChange={handleInput('maxHoursPerWeek')}
                    sx={inputSx}
                />
                <TextField
                    label="Робочих днів"
                    type="number"
                    fullWidth
                    value={formData.workDaysPattern}
                    onChange={handleInput('workDaysPattern')}
                    sx={inputSx}
                />
                <TextField
                    label="Вихідних днів"
                    type="number"
                    fullWidth
                    value={formData.offDaysPattern}
                    onChange={handleInput('offDaysPattern')}
                    sx={inputSx}
                />
            </Stack>
        </>
    );
}
