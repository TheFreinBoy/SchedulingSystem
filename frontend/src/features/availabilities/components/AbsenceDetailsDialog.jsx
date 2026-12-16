import { useState } from 'react';
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, TextField, Typography } from '@mui/material';
import { dangerBtnSx, dialogPaperSlotProps, inputSx, primaryBtnSx } from '../../../theme/uiStyles';
import { formatPeriod, getTodayStr } from '../../../utils/dateUtils';
import { ABSENCE_STATUSES } from '../absenceStatuses';
import AbsenceImpact from './AbsenceImpact';
import AbsenceStatusBadge from './AbsenceStatusBadge';

/**
 * Записи, які не редагуються: адміністратор ухвалює рішення щодо запиту,
 * а працівник може лише скасувати схвалену відсутність.
 */
export default function AbsenceDetailsDialog({ item, isAdmin, saving, errorMsg, onReview, onDelete, onClose }) {
    const [comment, setComment] = useState('');

    const isPending = item.status === ABSENCE_STATUSES.PENDING;
    const isApproved = item.status === ABSENCE_STATUSES.APPROVED;
    const hasStarted = item.startDate <= getTodayStr();
    const canReview = isAdmin && isPending;

    return (
        <Dialog open onClose={onClose} maxWidth="sm" fullWidth slotProps={dialogPaperSlotProps}>
            <DialogTitle sx={{ fontWeight: 700, pb: 1 }}>
                {isAdmin ? item.employeeFullName : 'Схвалена відсутність'}
            </DialogTitle>

            <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
                {errorMsg && (
                    <Alert severity="error" sx={{ borderRadius: '10px' }}>
                        {errorMsg}
                    </Alert>
                )}

                <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 2 }}>
                    <Box>
                        <Typography sx={{ fontWeight: 700 }}>{formatPeriod(item.startDate, item.endDate)}</Typography>
                        <Typography variant="body2" color="text.secondary">
                            {item.absenceTypeName}, {item.daysCount} дн.
                        </Typography>
                    </Box>
                    <AbsenceStatusBadge status={item.status} />
                </Box>

                {item.comment && (
                    <Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>
                        Коментар працівника: {item.comment}
                    </Typography>
                )}
                {item.reviewComment && (
                    <Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>
                        Коментар адміністратора: {item.reviewComment}
                    </Typography>
                )}

                {canReview && (
                    <>
                        <AbsenceImpact key={item.updatedAt} id={item.id} />
                        <TextField
                            label="Коментар для працівника (необов'язково)"
                            fullWidth
                            multiline
                            maxRows={4}
                            slotProps={{ htmlInput: { maxLength: 500 } }}
                            value={comment}
                            onChange={(e) => setComment(e.target.value)}
                            sx={inputSx}
                        />
                    </>
                )}

                {!isAdmin && isApproved && (
                    <Typography variant="body2" color="text.secondary">
                        {hasStarted
                            ? 'Ця відсутність уже почалася. Щоб змінити її, зверніться до адміністратора.'
                            : 'Щоб змінити дати, скасуйте відсутність і надішліть новий запит.'}
                    </Typography>
                )}
            </DialogContent>

            <DialogActions sx={{ px: 3, pb: 2.5 }}>
                <Button onClick={onClose} sx={{ color: '#989898' }}>
                    Закрити
                </Button>
                {canReview ? (
                    <>
                        <Button onClick={() => onReview(false, comment)} disabled={saving} sx={{ color: '#F87171' }}>
                            Відхилити
                        </Button>
                        <Button
                            variant="contained"
                            onClick={() => onReview(true, comment)}
                            disabled={saving}
                            sx={{ ...primaryBtnSx, px: 2.5 }}
                        >
                            Схвалити
                        </Button>
                    </>
                ) : (
                    (isAdmin || !hasStarted) && (
                        <Button variant="contained" onClick={onDelete} disabled={saving} sx={dangerBtnSx}>
                            {isAdmin ? 'Видалити запит' : 'Скасувати відсутність'}
                        </Button>
                    )
                )}
            </DialogActions>
        </Dialog>
    );
}
