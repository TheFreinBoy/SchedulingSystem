import { useState } from 'react';
import {
    Box,
    Button,
    CircularProgress,
    TextField,
    MenuItem,
    Stack,
    InputAdornment,
} from '@mui/material';
import AddRoundedIcon from '@mui/icons-material/AddRounded';
import SearchRoundedIcon from '@mui/icons-material/SearchRounded';
import { inputSx, primaryBtnSx } from '../../theme/uiStyles';
import PageHeader from '../../components/ui/PageHeader';
import PositionFilterBar from '../../components/ui/PositionFilterBar';
import CrudFormDialog from '../../components/ui/CrudFormDialog';
import ToastNotification from '../../components/ui/ToastNotification';
import { useToast } from '../../hooks/useToast';
import { useEmployees } from './hooks/useEmployees';
import EmployeesTable from './components/EmployeesTable';
import EmployeeFormFields from './components/EmployeeFormFields';
import AccountAccessPanel from './components/AccountAccessPanel';
import CredentialsDialog from './components/CredentialsDialog';

const EMPTY_FORM = {
    firstName: '',
    lastName: '',
    middleName: '',
    email: '',
    maxHoursPerWeek: 40,
    positionId: '',
    workDaysPattern: 5,
    offDaysPattern: 2,
    isActive: true,
};

export default function EmployeesPage() {
    const {
        filteredEmployees,
        positions,
        positionColorMap,
        positionCounts,
        selectedPositionId,
        setSelectedPositionId,
        statusFilter,
        setStatusFilter,
        searchQuery,
        setSearchQuery,
        loading,
        saving,
        saveEmployee,
        deleteEmployee,
        grantAccess,
        revokeAccess,
    } = useEmployees();
    const { toast, showSuccess, showWarning, closeToast } = useToast();

    const [dialogOpen, setDialogOpen] = useState(false);
    const [editingEmployee, setEditingEmployee] = useState(null);
    const [formData, setFormData] = useState(EMPTY_FORM);
    const [errorMsg, setErrorMsg] = useState('');
    const [credentials, setCredentials] = useState(null);

    const handleChangeField = (field, value) => {
        setFormData((prev) => ({ ...prev, [field]: value }));
    };

    const handleOpenCreate = () => {
        setEditingEmployee(null);
        setFormData({
            ...EMPTY_FORM,
            positionId:
                selectedPositionId !== 'all'
                    ? Number(selectedPositionId)
                    : positions.length > 0
                        ? positions[0].id
                        : '',
        });
        setErrorMsg('');
        setDialogOpen(true);
    };

    const handleOpenEdit = (emp) => {
        setEditingEmployee(emp);
        setFormData({
            firstName: emp.firstName,
            lastName: emp.lastName,
            middleName: emp.middleName || '',
            email: emp.email,
            maxHoursPerWeek: emp.maxHoursPerWeek,
            positionId: emp.positionId || (positions[0]?.id ?? ''),
            workDaysPattern: emp.workDaysPattern,
            offDaysPattern: emp.offDaysPattern,
            isActive: emp.isActive ?? true,
        });
        setErrorMsg('');
        setDialogOpen(true);
    };

    const handleSave = async () => {
        if (!formData.firstName.trim() || !formData.lastName.trim() || !formData.email.trim() || !formData.positionId) {
            setErrorMsg('Заповніть усі обов’язкові поля.');
            return;
        }

        setErrorMsg('');
        try {
            await saveEmployee(editingEmployee?.id ?? null, formData);
            setDialogOpen(false);
            showSuccess(editingEmployee ? 'Дані працівника оновлено.' : 'Працівника додано.');
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    const handleDelete = async () => {
        if (!editingEmployee) return;
        setErrorMsg('');
        try {
            const res = await deleteEmployee(editingEmployee.id);
            setDialogOpen(false);
            if (res?.warning) {
                showWarning(`${res.message} ${res.warning}`);
            } else {
                showSuccess(res?.message || 'Працівника видалено.');
            }
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    const handleGrantAccess = async () => {
        setErrorMsg('');
        try {
            setCredentials(await grantAccess(editingEmployee.id));
            setDialogOpen(false);
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    const handleRevokeAccess = async () => {
        setErrorMsg('');
        try {
            const res = await revokeAccess(editingEmployee.id);
            setDialogOpen(false);
            showSuccess(res.message);
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    return (
        <Box sx={{ pb: 4 }}>
            <PageHeader
                title="Працівники"
                subtitle="Натисніть на рядок працівника, щоб змінити дані, надати доступ до системи або перевести в архів"
                action={
                    <Button
                        variant="contained"
                        startIcon={<AddRoundedIcon />}
                        onClick={(e) => {
                            e.currentTarget.blur();
                            handleOpenCreate();
                        }}
                        sx={{ ...primaryBtnSx, px: 2.2, py: 1 }}
                    >
                        Додати працівника
                    </Button>
                }
            />

            <PositionFilterBar
                positions={positions}
                counts={positionCounts}
                selectedPositionId={selectedPositionId}
                onSelectPosition={setSelectedPositionId}
                positionColorMap={positionColorMap}
                rightContent={
                    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.2} sx={{ alignItems: 'center' }}>
                        <TextField
                            size="small"
                            placeholder="Пошук за ПІБ або Email..."
                            value={searchQuery}
                            onChange={(e) => setSearchQuery(e.target.value)}
                            slotProps={{
                                input: {
                                    startAdornment: (
                                        <InputAdornment position="start">
                                            <SearchRoundedIcon sx={{ color: '#989898', fontSize: 19 }} />
                                        </InputAdornment>
                                    ),
                                },
                            }}
                            sx={{ ...inputSx, minWidth: { xs: '100%', sm: 220 } }}
                        />

                        <TextField
                            select
                            size="small"
                            value={statusFilter}
                            onChange={(e) => setStatusFilter(e.target.value)}
                            sx={{ ...inputSx, minWidth: { xs: '100%', sm: 145 } }}
                        >
                            <MenuItem value="all">Усі статуси</MenuItem>
                            <MenuItem value="active">Активні</MenuItem>
                            <MenuItem value="archived">Архівні</MenuItem>
                        </TextField>
                    </Stack>
                }
            />

            {loading ? (
                <Box sx={{ display: 'flex', justifyContent: 'center', mt: 6 }}>
                    <CircularProgress color="primary" />
                </Box>
            ) : (
                <EmployeesTable
                    employees={filteredEmployees}
                    positionColorMap={positionColorMap}
                    onSelect={handleOpenEdit}
                />
            )}

            <CrudFormDialog
                open={dialogOpen}
                onClose={() => setDialogOpen(false)}
                title={editingEmployee ? 'Редагувати працівника' : 'Новий працівник'}
                isEditing={Boolean(editingEmployee)}
                errorMsg={errorMsg}
                saving={saving}
                onSave={handleSave}
                onDelete={handleDelete}
            >
                <EmployeeFormFields
                    formData={formData}
                    positions={positions}
                    isEditing={Boolean(editingEmployee)}
                    onChangeField={handleChangeField}
                />
                {editingEmployee && (
                    <AccountAccessPanel
                        status={editingEmployee.accountStatus}
                        isActiveEmployee={editingEmployee.isActive !== false}
                        saving={saving}
                        onGrant={handleGrantAccess}
                        onRevoke={handleRevokeAccess}
                    />
                )}
            </CrudFormDialog>

            <CredentialsDialog credentials={credentials} onClose={() => setCredentials(null)} />

            <ToastNotification toast={toast} onClose={closeToast} />
        </Box>
    );
}
