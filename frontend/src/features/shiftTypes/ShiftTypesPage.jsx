import { useState } from 'react';
import { Box, Button, CircularProgress } from '@mui/material';
import AddRoundedIcon from '@mui/icons-material/AddRounded';
import { primaryBtnSx } from '../../theme/uiStyles';
import { formatTimeDisplay } from '../../utils/formatters';
import PageHeader from '../../components/ui/PageHeader';
import CrudFormDialog from '../../components/ui/CrudFormDialog';
import ToastNotification from '../../components/ui/ToastNotification';
import { useToast } from '../../hooks/useToast';
import { useShiftTypes } from './hooks/useShiftTypes';
import ShiftTypesTable from './components/ShiftTypesTable';
import ShiftTypeFormFields from './components/ShiftTypeFormFields';

const EMPTY_FORM = {
    name: '',
    shortCode: '',
    startTime: '08:00',
    endTime: '16:00',
    weekdayStaffCounts: Array(7).fill(1),
    staffingExceptions: [],
    positionId: '',
};

export default function ShiftTypesPage() {
    const {
        shiftTypes,
        positions,
        positionColorMap,
        loading,
        saving,
        saveShiftType,
        deleteShiftType,
    } = useShiftTypes();
    const { toast, showSuccess, closeToast } = useToast();

    const [dialogOpen, setDialogOpen] = useState(false);
    const [editingShiftType, setEditingShiftType] = useState(null);
    const [formData, setFormData] = useState(EMPTY_FORM);
    const [errorMsg, setErrorMsg] = useState('');

    const handleChangeField = (field, value) => {
        setFormData((prev) => ({ ...prev, [field]: value }));
    };

    const handleOpenCreate = () => {
        setEditingShiftType(null);
        setFormData({
            ...EMPTY_FORM,
            positionId: positions.length > 0 ? positions[0].id : '',
        });
        setErrorMsg('');
        setDialogOpen(true);
    };

    const handleOpenEdit = (st) => {
        setEditingShiftType(st);
        setFormData({
            name: st.name,
            shortCode: st.shortCode || st.name.charAt(0).toUpperCase(),
            startTime: formatTimeDisplay(st.startTime, '08:00'),
            endTime: formatTimeDisplay(st.endTime, '16:00'),
            weekdayStaffCounts: st.weekdayStaffCounts,
            staffingExceptions: st.staffingExceptions.map((item) => ({ ...item, comment: item.comment ?? '' })),
            positionId: st.positionId || (positions[0]?.id ?? ''),
        });
        setErrorMsg('');
        setDialogOpen(true);
    };

    const handleSave = async () => {
        if (!formData.name.trim() || !formData.shortCode.trim() || !formData.positionId) {
            setErrorMsg('Заповніть назву, код зміни та посаду.');
            return;
        }
        if (formData.staffingExceptions.some((item) => !item.date)) {
            setErrorMsg('Вкажіть дату для кожного винятку.');
            return;
        }

        setErrorMsg('');
        try {
            await saveShiftType(editingShiftType?.id ?? null, formData);
            setDialogOpen(false);
            showSuccess(editingShiftType ? 'Тип зміни оновлено.' : 'Тип зміни створено.');
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    const handleDelete = async () => {
        if (!editingShiftType) return;
        setErrorMsg('');
        try {
            await deleteShiftType(editingShiftType.id);
            setDialogOpen(false);
            showSuccess('Тип зміни видалено.');
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    return (
        <Box sx={{ pb: 4 }}>
            <PageHeader
                title="Типи змін"
                subtitle="Натисніть на рядок зміни, щоб змінити параметри або видалити її"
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
                        Додати тип зміни
                    </Button>
                }
            />

            {loading ? (
                <Box sx={{ display: 'flex', justifyContent: 'center', mt: 6 }}>
                    <CircularProgress color="primary" />
                </Box>
            ) : (
                <ShiftTypesTable
                    shiftTypes={shiftTypes}
                    positionColorMap={positionColorMap}
                    onSelect={handleOpenEdit}
                />
            )}

            <CrudFormDialog
                open={dialogOpen}
                onClose={() => setDialogOpen(false)}
                title={editingShiftType ? 'Редагувати тип зміни' : 'Новий тип зміни'}
                isEditing={Boolean(editingShiftType)}
                errorMsg={errorMsg}
                saving={saving}
                onSave={handleSave}
                onDelete={handleDelete}
            >
                <ShiftTypeFormFields
                    formData={formData}
                    positions={positions}
                    isEditing={Boolean(editingShiftType)}
                    onChangeField={handleChangeField}
                />
            </CrudFormDialog>

            <ToastNotification toast={toast} onClose={closeToast} />
        </Box>
    );
}
