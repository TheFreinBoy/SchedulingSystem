import { useState } from 'react';
import { Box, Button, Checkbox, CircularProgress, FormControlLabel } from '@mui/material';
import UnfoldMoreRoundedIcon from '@mui/icons-material/UnfoldMoreRounded';
import UnfoldLessRoundedIcon from '@mui/icons-material/UnfoldLessRounded';
import { useAuth } from '../auth/context/AuthContext';
import { primaryBtnSx } from '../../theme/uiStyles';
import { getTodayStr, getPlusDaysStr } from '../../utils/dateUtils';
import PageHeader from '../../components/ui/PageHeader';
import PositionFilterBar from '../../components/ui/PositionFilterBar';
import ConfirmDialog from '../../components/ui/ConfirmDialog';
import ToastNotification from '../../components/ui/ToastNotification';
import { useToast } from '../../hooks/useToast';
import { useSchedule } from './hooks/useSchedule';
import ScheduleToolbar from './components/ScheduleToolbar';
import PublicationBanner from './components/PublicationBanner';
import ScheduleCalendar from './components/ScheduleCalendar';
import ScheduleAuditDialog from './components/ScheduleAuditDialog';
import ShiftFormDialog from './components/ShiftFormDialog';

export default function SchedulePage() {
    const { user, isAdmin } = useAuth();
    const {
        positions,
        employees,
        shiftTypes,
        positionColorMap,
        filteredEvents,
        positionCounts,
        selectedPositionId,
        setSelectedPositionId,
        selectedPosition,
        loading,
        generating,
        validating,
        clearingRange,
        publishing,
        publicationStatus,
        saving,
        generateSchedule,
        validateSchedule,
        clearScheduleRange,
        publishSchedule,
        saveShiftAssignment,
        moveShiftAssignment,
        deleteShiftAssignment,
    } = useSchedule(isAdmin, user.employeeId);

    const { toast, showSuccess, showWarning, showError, closeToast } = useToast();

    const [expandAllInOverview, setExpandAllInOverview] = useState(false);
    const [genRange, setGenRange] = useState({
        startDate: getTodayStr(),
        endDate: getPlusDaysStr(7),
    });

    const [confirmClearDialog, setConfirmClearDialog] = useState(false);
    const [clearManualToo, setClearManualToo] = useState(false);
    const [confirmRebuildDialog, setConfirmRebuildDialog] = useState(false);
    const [confirmPublishDialog, setConfirmPublishDialog] = useState(false);
    const [auditDialogOpen, setAuditDialogOpen] = useState(false);
    const [auditReport, setAuditReport] = useState(null);
    const [quickDeleteTarget, setQuickDeleteTarget] = useState(null);

    const [dialogOpen, setDialogOpen] = useState(false);
    const [editingShift, setEditingShift] = useState(null);
    const [formData, setFormData] = useState({ date: '', employeeId: '', shiftTypeId: '' });
    const [errorMsg, setErrorMsg] = useState('');

    const validateRange = () => {
        if (!genRange.startDate || !genRange.endDate || genRange.startDate > genRange.endDate) {
            showError('Вкажіть коректний діапазон дат.');
            return false;
        }
        return true;
    };

    const handleGenerate = async (rebuild = false) => {
        setConfirmRebuildDialog(false);
        if (!validateRange()) return;
        try {
            const data = await generateSchedule(genRange.startDate, genRange.endDate, rebuild);
            if (data?.warning) {
                showWarning(`${data.message} ${data.warning}`);
            } else {
                showSuccess(data?.message || 'Розклад успішно згенеровано!');
            }
        } catch (err) {
            showError(err.message);
        }
    };

    const handlePublish = async () => {
        setConfirmPublishDialog(false);
        if (!validateRange()) return;
        try {
            const data = await publishSchedule(genRange.startDate, genRange.endDate);
            if (data?.warning) {
                showWarning(`${data.message} ${data.warning}`);
            } else {
                showSuccess(data?.message || 'Графік опубліковано.');
            }
        } catch (err) {
            showError(err.message);
        }
    };

    const handleValidate = async () => {
        if (!validateRange()) return;
        try {
            const report = await validateSchedule(genRange.startDate, genRange.endDate);
            setAuditReport(report);
            setAuditDialogOpen(true);
        } catch (err) {
            showError(err.message);
        }
    };

    const handleClearRange = async () => {
        setConfirmClearDialog(false);
        if (!validateRange()) return;
        try {
            const data = await clearScheduleRange(genRange.startDate, genRange.endDate, clearManualToo);
            showSuccess(data?.message || 'Зміни за період видалено.');
        } catch (err) {
            showError(err.message);
        }
    };

    const handleEventDrop = async (dropInfo) => {
        if (!isAdmin) {
            dropInfo.revert();
            return;
        }

        const { id, extendedProps } = dropInfo.event;
        const newDate = dropInfo.event.startStr.slice(0, 10);
        if (!newDate || newDate === extendedProps.rawDate) return;

        try {
            const data = await moveShiftAssignment(
                id,
                newDate,
                extendedProps.employeeId,
                extendedProps.shiftTypeId
            );

            if (data?.warning) {
                showWarning(data.warning);
            } else {
                showSuccess(data?.message || `Зміну перенесено на ${newDate}.`);
            }
        } catch (err) {
            dropInfo.revert();
            showError(err.message || 'Не вдалося перенести зміну на цю дату.');
        }
    };

    const handleQuickDeleteConfirm = async () => {
        if (!quickDeleteTarget) return;
        try {
            await deleteShiftAssignment(quickDeleteTarget.id);
            showSuccess('Зміну видалено.');
        } catch (err) {
            showError(err.message);
        } finally {
            setQuickDeleteTarget(null);
        }
    };

    const handleDateClick = (arg) => {
        if (!isAdmin) return;
        const activeEmployees = employees.filter((e) => e.isActive !== false);
        const preferredEmployees = selectedPosition
            ? activeEmployees.filter((e) => e.positionId === selectedPosition.id)
            : activeEmployees;
        const preferredShifts = selectedPosition
            ? shiftTypes.filter((st) => st.positionId === selectedPosition.id)
            : shiftTypes;

        setEditingShift(null);
        setErrorMsg('');
        setFormData({
            date: arg.dateStr || getTodayStr(),
            employeeId: (preferredEmployees[0] ?? activeEmployees[0])?.id ?? '',
            shiftTypeId: (preferredShifts[0] ?? shiftTypes[0])?.id ?? '',
        });
        setDialogOpen(true);
    };

    const handleEventClick = (clickInfo) => {
        if (!isAdmin) return;
        const { id, extendedProps } = clickInfo.event;
        setEditingShift({ id });
        setErrorMsg('');
        setFormData({
            date: extendedProps.rawDate,
            employeeId: extendedProps.employeeId || '',
            shiftTypeId: extendedProps.shiftTypeId || (shiftTypes[0]?.id ?? ''),
        });
        setDialogOpen(true);
    };

    const handleSaveShift = async () => {
        if (!formData.date || !formData.shiftTypeId) {
            setErrorMsg('Оберіть дату та тип зміни.');
            return;
        }

        setErrorMsg('');
        try {
            const data = await saveShiftAssignment(editingShift?.id ?? null, formData);
            setDialogOpen(false);
            if (data?.warning) {
                showWarning(data.warning);
            }
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    const handleDeleteShift = async () => {
        if (!editingShift) return;
        try {
            await deleteShiftAssignment(editingShift.id);
            setDialogOpen(false);
            showSuccess('Зміну видалено.');
        } catch (err) {
            setErrorMsg(err.message);
        }
    };

    const selectableEmployees = employees.filter((emp) => {
        if (emp.id === Number(formData.employeeId)) return true;
        if (emp.isActive === false) return false;
        return selectedPosition ? emp.positionId === selectedPosition.id : true;
    });

    const selectableShiftTypes = shiftTypes.filter((st) => {
        if (st.id === Number(formData.shiftTypeId)) return true;
        return selectedPosition ? st.positionId === selectedPosition.id : true;
    });

    const effectiveDayMaxEvents =
        selectedPositionId !== 'all' ? false : expandAllInOverview ? false : 4;

    return (
        <Box sx={{ pb: 4 }}>
            <PageHeader
                title="Графік роботи"
                subtitle={
                    isAdmin
                        ? 'Натисніть на день для призначення, перетягніть зміну для переносу або натисніть на неї для редагування'
                        : 'Опублікований графік. Ваші зміни виділено рамкою'
                }
            />

            {isAdmin && (
                <ScheduleToolbar
                    genRange={genRange}
                    onChangeRange={(field, value) => setGenRange((prev) => ({ ...prev, [field]: value }))}
                    selectedPosition={selectedPosition}
                    generating={generating}
                    validating={validating}
                    clearingRange={clearingRange}
                    publishing={publishing}
                    onOpenPublishConfirm={() => setConfirmPublishDialog(true)}
                    onGenerate={() => handleGenerate()}
                    onOpenRebuildConfirm={() => setConfirmRebuildDialog(true)}
                    onValidate={handleValidate}
                    onOpenClearConfirm={() => {
                        setClearManualToo(false);
                        setConfirmClearDialog(true);
                    }}
                />
            )}

            {isAdmin && <PublicationBanner status={publicationStatus} />}

            <PositionFilterBar
                positions={positions}
                counts={positionCounts}
                selectedPositionId={selectedPositionId}
                onSelectPosition={setSelectedPositionId}
                positionColorMap={positionColorMap}
                rightContent={
                    selectedPositionId === 'all' && (
                        <Button
                            size="small"
                            startIcon={expandAllInOverview ? <UnfoldLessRoundedIcon /> : <UnfoldMoreRoundedIcon />}
                            onClick={() => setExpandAllInOverview((prev) => !prev)}
                            sx={{
                                color: expandAllInOverview ? '#B4F82C' : '#989898',
                                bgcolor: '#1D1A1A',
                                border: '1px solid rgba(255, 255, 255, 0.08)',
                                borderRadius: '8px',
                                px: 1.5,
                                py: 0.5,
                                fontWeight: 600,
                                whiteSpace: 'nowrap',
                                alignSelf: { xs: 'flex-start', lg: 'center' },
                                '&:hover': { bgcolor: 'rgba(255, 255, 255, 0.08)', color: '#F3F3F3' },
                            }}
                        >
                            {expandAllInOverview ? 'Згорнути (до 4)' : 'Показати всіх у дні'}
                        </Button>
                    )
                }
            />

            {loading ? (
                <Box sx={{ display: 'flex', justifyContent: 'center', mt: 8 }}>
                    <CircularProgress color="primary" />
                </Box>
            ) : (
                <ScheduleCalendar
                    events={filteredEvents}
                    isAdmin={isAdmin}
                    showPositionName={selectedPositionId === 'all'}
                    positionColorMap={positionColorMap}
                    dayMaxEvents={effectiveDayMaxEvents}
                    onDateClick={handleDateClick}
                    onEventClick={handleEventClick}
                    onEventDrop={handleEventDrop}
                    onQuickDelete={setQuickDeleteTarget}
                />
            )}

            <ScheduleAuditDialog
                open={auditDialogOpen}
                onClose={() => setAuditDialogOpen(false)}
                report={auditReport}
                selectedPosition={selectedPosition}
            />

            {isAdmin && (
                <>
                    <ConfirmDialog
                        open={Boolean(quickDeleteTarget)}
                        title="Видалити зміну?"
                        confirmText="Видалити"
                        loading={saving}
                        onConfirm={handleQuickDeleteConfirm}
                        onClose={() => setQuickDeleteTarget(null)}
                    >
                        Видалити зміну <strong style={{ color: '#F3F3F3' }}>{quickDeleteTarget?.shiftType}</strong> для{' '}
                        <strong style={{ color: '#F3F3F3' }}>{quickDeleteTarget?.title}</strong> на{' '}
                        <strong style={{ color: '#F3F3F3' }}>{quickDeleteTarget?.date}</strong>?
                    </ConfirmDialog>

                    <ConfirmDialog
                        open={confirmRebuildDialog}
                        title="Перебудувати графік?"
                        confirmText="Перебудувати"
                        confirmSx={{ ...primaryBtnSx, px: 2.5 }}
                        onConfirm={() => handleGenerate(true)}
                        onClose={() => setConfirmRebuildDialog(false)}
                    >
                        Система звільнить згенеровані зміни, які порушують правила або перевищують потребу, і знайде їм
                        заміну. За потреби переставить інших працівників. Ручні призначення та минулі дні не
                        зміняться. Період: <strong style={{ color: '#F3F3F3' }}>{genRange.startDate}</strong> –{' '}
                        <strong style={{ color: '#F3F3F3' }}>{genRange.endDate}</strong>
                        {selectedPosition ? `, посада: ${selectedPosition.name}` : ''}.
                    </ConfirmDialog>

                    <ConfirmDialog
                        open={confirmPublishDialog}
                        title="Опублікувати графік?"
                        confirmText="Опублікувати"
                        confirmSx={{ ...primaryBtnSx, px: 2.5 }}
                        onConfirm={handlePublish}
                        onClose={() => setConfirmPublishDialog(false)}
                    >
                        Працівники побачать поточну версію графіка замість попередньої. Період:{' '}
                        <strong style={{ color: '#F3F3F3' }}>{genRange.startDate}</strong> –{' '}
                        <strong style={{ color: '#F3F3F3' }}>{genRange.endDate}</strong>
                        {selectedPosition ? `, посада: ${selectedPosition.name}` : ''}.
                    </ConfirmDialog>

                    <ConfirmDialog
                        open={confirmClearDialog}
                        title="Очистити розклад за період?"
                        confirmText="Очистити"
                        onConfirm={handleClearRange}
                        onClose={() => setConfirmClearDialog(false)}
                        extraContent={
                            <FormControlLabel
                                sx={{ mt: 1.5 }}
                                control={
                                    <Checkbox
                                        checked={clearManualToo}
                                        onChange={(e) => setClearManualToo(e.target.checked)}
                                        sx={{ color: '#989898', '&.Mui-checked': { color: '#F87171' } }}
                                    />
                                }
                                label="Видалити й ручні призначення"
                            />
                        }
                    >
                        {selectedPosition ? (
                            <>
                                Згенеровані та вакантні зміни для посади <strong style={{ color: '#F3F3F3' }}>{selectedPosition.name}</strong> з{' '}
                                <strong style={{ color: '#F3F3F3' }}>{genRange.startDate}</strong> по{' '}
                                <strong style={{ color: '#F3F3F3' }}>{genRange.endDate}</strong> будуть видалені.
                            </>
                        ) : (
                            <>
                                Згенеровані та вакантні зміни (для всіх посад) з{' '}
                                <strong style={{ color: '#F3F3F3' }}>{genRange.startDate}</strong> по{' '}
                                <strong style={{ color: '#F3F3F3' }}>{genRange.endDate}</strong> будуть видалені.
                            </>
                        )}{' '}
                        Цю дію неможливо скасувати.
                    </ConfirmDialog>

                    <ShiftFormDialog
                        open={dialogOpen}
                        onClose={() => setDialogOpen(false)}
                        editingShift={editingShift}
                        formData={formData}
                        onChangeForm={(field, value) => setFormData((prev) => ({ ...prev, [field]: value }))}
                        employees={selectableEmployees}
                        shiftTypes={selectableShiftTypes}
                        errorMsg={errorMsg}
                        saving={saving}
                        onSave={handleSaveShift}
                        onDelete={handleDeleteShift}
                    />
                </>
            )}

            <ToastNotification toast={toast} onClose={closeToast} duration={5500} />
        </Box>
    );
}
