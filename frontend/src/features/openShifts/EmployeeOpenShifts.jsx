import { useState } from 'react';
import { Box, Button, Typography } from '@mui/material';
import { useLocation } from 'react-router-dom';
import ConfirmDialog from '../../components/ui/ConfirmDialog';
import PageHeader from '../../components/ui/PageHeader';
import ToastNotification from '../../components/ui/ToastNotification';
import { useToast } from '../../hooks/useToast';
import { primaryBtnSx } from '../../theme/uiStyles';
import { formatDayLabel } from '../../utils/dateUtils';
import { formatTimeDisplay } from '../../utils/formatters';
import { openShiftsApi } from './api/openShiftsApi';
import ListState from './components/ListState';
import ShiftRow from './components/ShiftRow';
import { useOpenShiftList } from './hooks/useOpenShiftList';

const AVAILABILITY = {
    AVAILABLE: 'Available',
    NEEDS_APPROVAL: 'NeedsApproval',
    REQUESTED: 'Requested',
    REJECTED: 'Rejected',
    UNAVAILABLE: 'Unavailable',
};

const NOTE_COLORS = {
    [AVAILABILITY.NEEDS_APPROVAL]: '#FBBF24',
    [AVAILABILITY.REJECTED]: '#F87171',
};

const getSlotKey = (shift) => `${shift.date}-${shift.shiftTypeId}-${shift.startTime}-${shift.endTime}`;

function getNotes(shift) {
    if (shift.availability === AVAILABILITY.REJECTED) {
        return [`Адміністратор відхилив запит${shift.reviewComment ? `: ${shift.reviewComment}` : ''}`];
    }
    return shift.reasons;
}

function ShiftAction({ shift, saving, onTake, onCancel }) {
    switch (shift.availability) {
        case AVAILABILITY.AVAILABLE:
            return (
                <Button variant="contained" disabled={saving} onClick={onTake} sx={{ ...primaryBtnSx, px: 2.5 }}>
                    Взяти зміну
                </Button>
            );
        case AVAILABILITY.NEEDS_APPROVAL:
            return (
                <Button
                    variant="outlined"
                    disabled={saving}
                    onClick={onTake}
                    sx={{ borderColor: 'rgba(251, 191, 36, 0.45)', color: '#FBBF24', fontWeight: 700, borderRadius: '10px' }}
                >
                    Надіслати запит
                </Button>
            );
        case AVAILABILITY.REQUESTED:
            return (
                <>
                    <Typography variant="body2" sx={{ color: '#FBBF24', fontWeight: 700 }}>
                        Очікує рішення
                    </Typography>
                    <Button disabled={saving} onClick={onCancel} sx={{ color: '#989898' }}>
                        Відкликати
                    </Button>
                </>
            );
        default:
            return (
                <Typography variant="body2" color="text.secondary">
                    Недоступна
                </Typography>
            );
    }
}

export default function EmployeeOpenShifts() {
    const location = useLocation();
    const { items, loadError, saving, runAction } = useOpenShiftList(openShiftsApi.getAvailable, location.key);
    const { toast, showSuccess, showError, closeToast } = useToast();
    const [selected, setSelected] = useState(null);
    const [confirmOpen, setConfirmOpen] = useState(false);

    const run = async (action) => {
        try {
            const res = await runAction(action);
            showSuccess(res.message);
        } catch (err) {
            showError(err.message);
        }
    };

    const handleTake = () => {
        setConfirmOpen(false);
        const { date, shiftTypeId, startTime, endTime } = selected;
        run(() => openShiftsApi.take({ date, shiftTypeId, startTime, endTime }));
    };

    const needsApproval = selected?.availability === AVAILABILITY.NEEDS_APPROVAL;

    return (
        <Box sx={{ pb: 4 }}>
            <PageHeader
                title="Відкриті зміни"
                subtitle="Вакантні зміни вашої посади. Якщо зміна перевищує вашу норму, потрібна згода адміністратора"
            />

            <ListState
                items={items}
                loadError={loadError}
                emptyText="Відкритих змін зараз немає. Коли вони з’являться, ви отримаєте сповіщення."
            >
                {items?.map((shift) => (
                    <ShiftRow
                        key={getSlotKey(shift)}
                        shift={shift}
                        subtitle={`${shift.shiftTypeName}, ${shift.hours} год${shift.vacantCount > 1 ? `, місць: ${shift.vacantCount}` : ''}`}
                        notes={getNotes(shift)}
                        noteColor={NOTE_COLORS[shift.availability]}
                        actions={
                            <ShiftAction
                                shift={shift}
                                saving={saving}
                                onTake={() => {
                                    setSelected(shift);
                                    setConfirmOpen(true);
                                }}
                                onCancel={() => run(() => openShiftsApi.cancelRequest(shift.requestId))}
                            />
                        }
                    />
                ))}
            </ListState>

            <ConfirmDialog
                open={confirmOpen}
                title={needsApproval ? 'Надіслати запит на зміну?' : 'Взяти зміну?'}
                confirmText={needsApproval ? 'Надіслати' : 'Взяти'}
                confirmSx={{ ...primaryBtnSx, px: 2.5 }}
                onConfirm={handleTake}
                onClose={() => setConfirmOpen(false)}
            >
                {selected && (
                    <>
                        <strong style={{ color: '#F3F3F3' }}>
                            {formatDayLabel(selected.date)}, {formatTimeDisplay(selected.startTime)}–
                            {formatTimeDisplay(selected.endTime)}
                        </strong>
                        .{' '}
                        {needsApproval
                            ? 'Якщо адміністратор погодиться, зміна одразу стане вашою. До рішення запит можна відкликати.'
                            : 'Зміна одразу з’явиться у вашому графіку. Відмовитися від неї можна буде лише через адміністратора.'}
                    </>
                )}
            </ConfirmDialog>

            <ToastNotification toast={toast} onClose={closeToast} duration={5000} />
        </Box>
    );
}
