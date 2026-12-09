import { TextField, MenuItem } from '@mui/material';
import { inputSx } from '../../../theme/uiStyles';
import { formatEmployeeFullName, formatTimeDisplay } from '../../../utils/formatters';
import CrudFormDialog from '../../../components/ui/CrudFormDialog';

export default function ShiftFormDialog({
    open,
    onClose,
    editingShift,
    formData,
    onChangeForm,
    employees,
    shiftTypes,
    errorMsg,
    saving,
    onSave,
    onDelete,
}) {
    return (
        <CrudFormDialog
            open={open}
            onClose={onClose}
            title={editingShift ? 'Редагувати зміну' : 'Призначити зміну'}
            isEditing={Boolean(editingShift)}
            errorMsg={errorMsg}
            saving={saving}
            onSave={onSave}
            onDelete={onDelete}
            maxWidth="xs"
        >
            <TextField
                label="Дата"
                type="date"
                fullWidth
                slotProps={{ inputLabel: { shrink: true } }}
                value={formData.date}
                onChange={(e) => onChangeForm('date', e.target.value)}
                sx={inputSx}
            />

            <TextField
                select
                label="Працівник"
                fullWidth
                value={formData.employeeId}
                onChange={(e) => onChangeForm('employeeId', e.target.value)}
                sx={inputSx}
            >
                <MenuItem value="">
                    <em>— Непризначено (вакантна зміна) —</em>
                </MenuItem>
                {employees.map((emp) => (
                    <MenuItem key={emp.id} value={emp.id}>
                        {formatEmployeeFullName(emp)} ({emp.positionName})
                    </MenuItem>
                ))}
            </TextField>

            <TextField
                select
                label="Тип зміни"
                fullWidth
                value={formData.shiftTypeId}
                onChange={(e) => onChangeForm('shiftTypeId', e.target.value)}
                sx={inputSx}
            >
                {shiftTypes.map((st) => (
                    <MenuItem key={st.id} value={st.id}>
                        [{st.shortCode || st.name.charAt(0).toUpperCase()}] {st.name} (
                        {formatTimeDisplay(st.startTime)} – {formatTimeDisplay(st.endTime)})
                    </MenuItem>
                ))}
            </TextField>
        </CrudFormDialog>
    );
}
