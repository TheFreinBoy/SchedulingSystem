import { useState } from 'react';
import { Box, Button, CircularProgress, TextField } from '@mui/material';
import AddRoundedIcon from '@mui/icons-material/AddRounded';
import { inputSx, primaryBtnSx } from '../../theme/uiStyles';
import PageHeader from '../../components/ui/PageHeader';
import CrudFormDialog from '../../components/ui/CrudFormDialog';
import ToastNotification from '../../components/ui/ToastNotification';
import { useToast } from '../../hooks/useToast';
import { usePositions } from './hooks/usePositions';
import PositionsTable from './components/PositionsTable';

export default function PositionsPage() {
    const { positions, loading, saving, savePosition, deletePosition } = usePositions();
    const { toast, showSuccess, closeToast } = useToast();

    const [dialogOpen, setDialogOpen] = useState(false);
    const [editingPosition, setEditingPosition] = useState(null);
    const [name, setName] = useState('');
    const [errorMsg, setErrorMsg] = useState('');

    const handleOpenCreate = () => {
        setEditingPosition(null);
        setName('');
        setErrorMsg('');
        setDialogOpen(true);
    };

    const handleOpenEdit = (pos) => {
        setEditingPosition(pos);
        setName(pos.name);
        setErrorMsg('');
        setDialogOpen(true);
    };

    const handleSave = async () => {
        if (!name.trim()) {
            setErrorMsg('Введіть назву посади.');
            return;
        }

        setErrorMsg('');
        try {
            await savePosition(editingPosition?.id ?? null, name);
            setDialogOpen(false);
            showSuccess(editingPosition ? 'Посаду оновлено.' : 'Посаду додано.');
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    const handleDelete = async () => {
        if (!editingPosition) return;
        setErrorMsg('');
        try {
            const res = await deletePosition(editingPosition.id);
            setDialogOpen(false);
            showSuccess(res?.message || 'Посаду видалено.');
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    return (
        <Box sx={{ pb: 4 }}>
            <PageHeader
                title="Посади"
                subtitle="Натисніть на рядок посади, щоб змінити її назву або видалити"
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
                        Додати посаду
                    </Button>
                }
            />

            {loading ? (
                <Box sx={{ display: 'flex', justifyContent: 'center', mt: 6 }}>
                    <CircularProgress color="primary" />
                </Box>
            ) : (
                <PositionsTable positions={positions} onSelect={handleOpenEdit} />
            )}

            <CrudFormDialog
                open={dialogOpen}
                onClose={() => setDialogOpen(false)}
                title={editingPosition ? 'Редагувати посаду' : 'Нова посада'}
                isEditing={Boolean(editingPosition)}
                errorMsg={errorMsg}
                saving={saving}
                onSave={handleSave}
                onDelete={handleDelete}
                maxWidth="xs"
            >
                <TextField
                    label="Назва посади (напр. Бариста)"
                    fullWidth
                    autoFocus
                    value={name}
                    onChange={(e) => setName(e.target.value)}
                    onKeyDown={(e) => {
                        if (e.key === 'Enter') handleSave();
                    }}
                    sx={inputSx}
                />
            </CrudFormDialog>

            <ToastNotification toast={toast} onClose={closeToast} />
        </Box>
    );
}
