import { useState } from 'react';
import { Alert, Box, Button, Chip, CircularProgress, TextField, MenuItem, Stack } from '@mui/material';
import AddRoundedIcon from '@mui/icons-material/AddRounded';
import { useLocation } from 'react-router-dom';
import { inputSx, primaryBtnSx } from '../../theme/uiStyles';
import { getTodayStr } from '../../utils/dateUtils';
import { formatEmployeeFullName } from '../../utils/formatters';
import PageHeader from '../../components/ui/PageHeader';
import CrudFormDialog from '../../components/ui/CrudFormDialog';
import ToastNotification from '../../components/ui/ToastNotification';
import { useToast } from '../../hooks/useToast';
import { useAuth } from '../auth/context/AuthContext';
import { useAvailabilities } from './hooks/useAvailabilities';
import { ABSENCE_STATUSES } from './absenceStatuses';
import AbsenceDetailsDialog from './components/AbsenceDetailsDialog';
import AvailabilitiesTable from './components/AvailabilitiesTable';
import AvailabilityFormFields from './components/AvailabilityFormFields';

function getDialogTitle(isAdmin, isEditing) {
    if (isAdmin) return isEditing ? 'Редагувати період відсутності' : 'Новий період відсутності';
    return isEditing ? 'Змінити запит' : 'Новий запит на відсутність';
}

export default function AvailabilitiesPage() {
    const { user, isAdmin } = useAuth();
    const location = useLocation();
    const {
        availabilities,
        filteredAvailabilities,
        employees,
        absenceTypes,
        positionColorMap,
        employeePositionIdMap,
        selectedEmployeeFilter,
        setSelectedEmployeeFilter,
        onlyPending,
        setOnlyPending,
        pendingCount,
        loading,
        saving,
        saveAvailability,
        reviewAvailability,
        deleteAvailability,
    } = useAvailabilities(isAdmin, location.key);
    const { toast, showSuccess, showWarning, closeToast } = useToast();

    const [dialogOpen, setDialogOpen] = useState(false);
    const [editingItem, setEditingItem] = useState(null);
    const [detailsId, setDetailsId] = useState(null);
    const [formData, setFormData] = useState({
        employeeId: '',
        startDate: getTodayStr(),
        endDate: getTodayStr(),
        absenceTypeId: '',
        comment: '',
    });
    const [errorMsg, setErrorMsg] = useState('');

    // За ідентифікатором, щоб відкритий діалог показував оновлений запис.
    const detailsItem = availabilities.find((a) => a.id === detailsId);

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

    // Адміністратор редагує чинні записи, а працівник лише свої ще не схвалені запити.
    const handleSelect = (item) => {
        const isApproved = item.status === ABSENCE_STATUSES.APPROVED;
        if (isAdmin === isApproved) {
            handleOpenEdit(item);
        } else {
            setErrorMsg('');
            setDetailsId(item.id);
        }
    };

    const handleReview = async (approve, comment) => {
        setErrorMsg('');
        try {
            const res = await reviewAvailability(detailsItem, approve, comment);
            setDetailsId(null);
            if (res.warning) {
                showWarning(res.warning);
            } else {
                showSuccess(res.message);
            }
            if (pendingCount === 1) setOnlyPending(false);
        } catch (err) {
            setErrorMsg(err.message);
        }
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
        setErrorMsg('');
        try {
            const res = await deleteAvailability(detailsId ?? editingItem.id);
            setDialogOpen(false);
            setDetailsId(null);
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
                        : 'Запит набуває чинності після схвалення. Натисніть на нього, щоб змінити або скасувати'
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
                            {isAdmin ? 'Додати запис' : 'Новий запит'}
                        </Button>
                    </Stack>
                }
            />

            {isAdmin && pendingCount > 0 && (
                <Stack direction="row" spacing={1} sx={{ mb: 2 }}>
                    {[
                        { value: false, label: `Усі (${availabilities.length})` },
                        { value: true, label: `Очікують рішення (${pendingCount})` },
                    ].map(({ value, label }) => (
                        <Chip
                            key={label}
                            label={label}
                            onClick={() => setOnlyPending(value)}
                            sx={{
                                fontWeight: 700,
                                borderRadius: '8px',
                                bgcolor: onlyPending === value ? '#B4F82C' : '#222222',
                                color: onlyPending === value ? '#181515' : '#989898',
                                '&:hover': { bgcolor: onlyPending === value ? '#a3e61e' : 'rgba(255, 255, 255, 0.08)' },
                            }}
                        />
                    ))}
                </Stack>
            )}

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
                    onSelect={handleSelect}
                />
            )}

            <CrudFormDialog
                open={dialogOpen}
                onClose={() => setDialogOpen(false)}
                title={getDialogTitle(isAdmin, Boolean(editingItem))}
                isEditing={Boolean(editingItem)}
                errorMsg={errorMsg}
                saving={saving}
                saveText={isAdmin ? 'Зберегти' : 'Надіслати'}
                onSave={handleSave}
                onDelete={handleDelete}
            >
                {editingItem?.status === ABSENCE_STATUSES.REJECTED && (
                    <Alert severity="warning" sx={{ borderRadius: '10px' }}>
                        Запит відхилено{editingItem.reviewComment ? `: ${editingItem.reviewComment}` : ''}. Змініть його та
                        надішліть ще раз.
                    </Alert>
                )}
                <AvailabilityFormFields
                    formData={formData}
                    showEmployee={isAdmin}
                    employees={selectableEmployees}
                    absenceTypes={absenceTypes}
                    onChangeField={handleChangeField}
                />
            </CrudFormDialog>

            {detailsItem && (
                <AbsenceDetailsDialog
                    key={detailsItem.id}
                    item={detailsItem}
                    isAdmin={isAdmin}
                    saving={saving}
                    errorMsg={errorMsg}
                    onReview={handleReview}
                    onDelete={handleDelete}
                    onClose={() => setDetailsId(null)}
                />
            )}

            <ToastNotification toast={toast} onClose={closeToast} duration={5000} />
        </Box>
    );
}
