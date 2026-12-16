import { useState } from 'react';
import { Box, Button, CircularProgress, TextField, MenuItem, Stack } from '@mui/material';
import AddRoundedIcon from '@mui/icons-material/AddRounded';
import { inputSx, primaryBtnSx } from '../../theme/uiStyles';
import { getTodayStr } from '../../utils/dateUtils';
import { formatEmployeeFullName } from '../../utils/formatters';
import PageHeader from '../../components/ui/PageHeader';
import CrudFormDialog from '../../components/ui/CrudFormDialog';
import ToastNotification from '../../components/ui/ToastNotification';
import { useToast } from '../../hooks/useToast';
import { useAuth } from '../auth/context/AuthContext';
import { useAvailabilities } from './hooks/useAvailabilities';
import AvailabilitiesTable from './components/AvailabilitiesTable';
import AvailabilityFormFields from './components/AvailabilityFormFields';

export default function AvailabilitiesPage() {
    const { user, isAdmin } = useAuth();
    const {
        filteredAvailabilities,
        employees,
        absenceTypes,
        positionColorMap,
        employeePositionIdMap,
        selectedEmployeeFilter,
        setSelectedEmployeeFilter,
        loading,
        saving,
        saveAvailability,
        deleteAvailability,
    } = useAvailabilities(isAdmin);
    const { toast, showSuccess, showWarning, closeToast } = useToast();

    const [dialogOpen, setDialogOpen] = useState(false);
    const [editingItem, setEditingItem] = useState(null);
    const [formData, setFormData] = useState({
        employeeId: '',
        startDate: getTodayStr(),
        endDate: getTodayStr(),
        absenceTypeId: '',
        comment: '',
    });
    const [errorMsg, setErrorMsg] = useState('');

    const activeEmployees = employees.filter((e) => e.isActive !== false);
    const selectableEmployees = employees.filter(
        (emp) => emp.isActive !== false || emp.id === Number(formData.employeeId)
    );

    const handleChangeField = (field, value) => {
        setFormData((prev) => ({ ...prev, [field]: value }));
    };

    const handleOpenCreate = () => {
        setEditingItem(null);
        setFormData({
            employeeId: isAdmin ? (activeEmployees[0]?.id ?? '') : user.employeeId,
            startDate: getTodayStr(),
            endDate: getTodayStr(),
            absenceTypeId: absenceTypes[0]?.id ?? '',
            comment: '',
        });
        setErrorMsg('');
        setDialogOpen(true);
    };

    const handleOpenEdit = (item) => {
        setEditingItem(item);
        setFormData({
            employeeId: item.employeeId,
            startDate: item.startDate,
            endDate: item.endDate,
            absenceTypeId: item.absenceTypeId,
            comment: item.comment || '',
        });
        setErrorMsg('');
        setDialogOpen(true);
    };

    const handleSave = async () => {
        if (!formData.employeeId || !formData.startDate || !formData.endDate) {
            setErrorMsg('Оберіть працівника та період дат.');
            return;
        }
        if (formData.endDate < formData.startDate) {
            setErrorMsg('Кінцева дата не може бути ранішою за початкову.');
            return;
        }
        if (!formData.absenceTypeId) {
            setErrorMsg('Оберіть причину відсутності.');
            return;
        }

        setErrorMsg('');
        try {
            const res = await saveAvailability(editingItem?.id ?? null, formData);
            setDialogOpen(false);
            if (res?.warning) {
                showWarning(res.warning);
            } else {
                showSuccess(
                    res?.message ||
                        (editingItem ? 'Запис відсутності оновлено.' : 'Період відсутності збережено.')
                );
            }
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    const handleDelete = async () => {
        if (!editingItem) return;
        setErrorMsg('');
        try {
            const res = await deleteAvailability(editingItem.id);
            setDialogOpen(false);
            showSuccess(res?.message || 'Запис видалено.');
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    return (
        <Box sx={{ pb: 4 }}>
            <PageHeader
                title={isAdmin ? 'Відсутність та доступність' : 'Моя відсутність'}
                subtitle={
                    isAdmin
                        ? 'Відпустки, лікарняні та вихідні дні, які виключаються під час генерації графіка'
                        : 'У ці дні система не призначатиме вам зміни. Натисніть на запис, щоб змінити його'
                }
                action={
                    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5} sx={{ alignItems: { sm: 'center' } }}>
                        {isAdmin && (
                            <TextField
                                select
                                size="small"
                                label="Фільтр за працівником"
                                value={selectedEmployeeFilter}
                                onChange={(e) => setSelectedEmployeeFilter(e.target.value)}
                                sx={{ ...inputSx, minWidth: 230 }}
                            >
                                <MenuItem value="all">Усі працівники</MenuItem>
                                {employees.map((emp) => (
                                    <MenuItem key={emp.id} value={emp.id}>
                                        {formatEmployeeFullName(emp)}
                                    </MenuItem>
                                ))}
                            </TextField>
                        )}

                        <Button
                            variant="contained"
                            startIcon={<AddRoundedIcon />}
                            onClick={(e) => {
                                e.currentTarget.blur();
                                handleOpenCreate();
                            }}
                            sx={{ ...primaryBtnSx, px: 2.2, py: 1, whiteSpace: 'nowrap' }}
                        >
                            Додати запис
                        </Button>
                    </Stack>
                }
            />

            {loading ? (
                <Box sx={{ display: 'flex', justifyContent: 'center', mt: 6 }}>
                    <CircularProgress color="primary" />
                </Box>
            ) : (
                <AvailabilitiesTable
                    showEmployee={isAdmin}
                    items={filteredAvailabilities}
                    employeePositionIdMap={employeePositionIdMap}
                    positionColorMap={positionColorMap}
                    onSelect={handleOpenEdit}
                />
            )}

            <CrudFormDialog
                open={dialogOpen}
                onClose={() => setDialogOpen(false)}
                title={editingItem ? 'Редагувати період відсутності' : 'Новий період відсутності'}
                isEditing={Boolean(editingItem)}
                errorMsg={errorMsg}
                saving={saving}
                onSave={handleSave}
                onDelete={handleDelete}
            >
                <AvailabilityFormFields
                    formData={formData}
                    showEmployee={isAdmin}
                    employees={selectableEmployees}
                    absenceTypes={absenceTypes}
                    onChangeField={handleChangeField}
                />
            </CrudFormDialog>

            <ToastNotification toast={toast} onClose={closeToast} duration={5000} />
        </Box>
    );
}
