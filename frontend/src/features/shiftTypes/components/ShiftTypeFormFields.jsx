import { TextField, MenuItem, Stack } from '@mui/material';
import DayTrack from '../../../components/ui/DayTrack';
import { inputSx } from '../../../theme/uiStyles';
import StaffingFields from './StaffingFields';

export default function ShiftTypeFormFields({
    formData,
    positions,
    isEditing,
    onChangeField,
}) {
    const handleNameChange = (e) => {
        const val = e.target.value;
        onChangeField('name', val);
        if (!isEditing && val.trim().length > 0) {
            onChangeField('shortCode', val.trim().charAt(0).toUpperCase());
        }
    };

    return (
        <>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <TextField
                    label="Назва (напр. Денна)"
                    fullWidth
                    value={formData.name}
                    onChange={handleNameChange}
                    sx={inputSx}
                />
                <TextField
                    label="Код у календарі"
                    value={formData.shortCode}
                    onChange={(e) => onChangeField('shortCode', e.target.value.slice(0, 3).toUpperCase())}
                    sx={{ ...inputSx, minWidth: { sm: 150 } }}
                />
            </Stack>

            <TextField
                select
                label="Посада"
                fullWidth
                value={formData.positionId}
                onChange={(e) => onChangeField('positionId', e.target.value)}
                sx={inputSx}
            >
                {positions.map((pos) => (
                    <MenuItem key={pos.id} value={pos.id}>
                        {pos.name}
                    </MenuItem>
                ))}
            </TextField>

            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <TextField
                    label="Початок зміни"
                    type="time"
                    fullWidth
                    slotProps={{ inputLabel: { shrink: true } }}
                    value={formData.startTime}
                    onChange={(e) => onChangeField('startTime', e.target.value)}
                    sx={inputSx}
                />
                <TextField
                    label="Кінець зміни"
                    type="time"
                    fullWidth
                    slotProps={{ inputLabel: { shrink: true } }}
                    value={formData.endTime}
                    onChange={(e) => onChangeField('endTime', e.target.value)}
                    sx={inputSx}
                />
            </Stack>

            {formData.startTime && formData.endTime && (
                <DayTrack
                    startTime={formData.startTime}
                    endTime={formData.endTime}
                    height={12}
                    showRuler
                />
            )}

            <StaffingFields
                weekdayStaffCounts={formData.weekdayStaffCounts}
                staffingExceptions={formData.staffingExceptions}
                onChangeField={onChangeField}
            />
        </>
    );
}
