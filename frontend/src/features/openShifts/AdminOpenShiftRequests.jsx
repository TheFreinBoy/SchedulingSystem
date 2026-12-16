import { useState } from 'react';
import { Box, Button, TextField } from '@mui/material';
import { useLocation } from 'react-router-dom';
import ConfirmDialog from '../../components/ui/ConfirmDialog';
import PageHeader from '../../components/ui/PageHeader';
import ToastNotification from '../../components/ui/ToastNotification';
import { useToast } from '../../hooks/useToast';
import { dangerBtnSx, inputSx, primaryBtnSx } from '../../theme/uiStyles';
import { openShiftsApi } from './api/openShiftsApi';
import ListState from './components/ListState';
import ShiftRow from './components/ShiftRow';
import { useOpenShiftList } from './hooks/useOpenShiftList';

export default function AdminOpenShiftRequests() {
    const location = useLocation();
    const { items, loadError, saving, runAction } = useOpenShiftList(openShiftsApi.getRequests, location.key);
    const { toast, showSuccess, showError, closeToast } = useToast();
    const [rejecting, setRejecting] = useState(null);
    const [rejectOpen, setRejectOpen] = useState(false);
    const [comment, setComment] = useState('');

    const review = async (id, payload) => {
        try {
            const res = await runAction(() => openShiftsApi.review(id, payload));
            showSuccess(res.message);
        } catch (err) {
            showError(err.message);
        }
    };

    const handleReject = () => {
        review(rejecting.id, { approve: false, comment: comment.trim() || null });
        setRejectOpen(false);
    };

    return (
        <Box sx={{ pb: 4 }}>
            <PageHeader
                title="Запити на відкриті зміни"
                subtitle="Працівники просять зміни понад свою норму. Зміни в межах норми вони беруть самі, без запиту"
            />

            <ListState items={items} loadError={loadError} emptyText="Нових запитів немає.">
                {items?.map((request) => (
                    <ShiftRow
                        key={request.id}
                        shift={request}
                        title={request.employeeFullName}
                        subtitle={`${request.positionName}, ${request.shiftTypeName}, ${request.hours} год`}
                        notes={request.reasons}
                        noteColor={request.canApprove ? 'var(--warn)' : 'var(--danger)'}
                        actions={
                            <>
                                <Button
                                    disabled={saving}
                                    onClick={() => {
                                        setComment('');
                                        setRejecting(request);
                                        setRejectOpen(true);
                                    }}
                                    sx={{ color: 'var(--danger)' }}
                                >
                                    Відхилити
                                </Button>
                                <Button
                                    variant="contained"
                                    disabled={saving || !request.canApprove}
                                    onClick={() => review(request.id, { approve: true })}
                                    sx={{ ...primaryBtnSx, px: 2.5 }}
                                >
                                    Схвалити
                                </Button>
                            </>
                        }
                    />
                ))}
            </ListState>

            <ConfirmDialog
                open={rejectOpen}
                title="Відхилити запит?"
                confirmText="Відхилити"
                confirmSx={dangerBtnSx}
                onConfirm={handleReject}
                onClose={() => setRejectOpen(false)}
                extraContent={
                    <TextField
                        label="Коментар для працівника (необов'язково)"
                        fullWidth
                        multiline
                        maxRows={4}
                        slotProps={{ htmlInput: { maxLength: 500 } }}
                        value={comment}
                        onChange={(e) => setComment(e.target.value)}
                        sx={{ ...inputSx, mt: 2 }}
                    />
                }
            >
                {rejecting?.employeeFullName} не зможе повторити запит на цю зміну.
            </ConfirmDialog>

            <ToastNotification toast={toast} onClose={closeToast} duration={5000} />
        </Box>
    );
}
