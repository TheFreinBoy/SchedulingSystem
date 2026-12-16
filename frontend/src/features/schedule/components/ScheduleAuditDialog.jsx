import {
    Dialog,
    DialogTitle,
    DialogContent,
    DialogActions,
    Button,
    Stack,
    Box,
    Typography,
    Divider,
} from '@mui/material';
import FactCheckRoundedIcon from '@mui/icons-material/FactCheckRounded';
import CheckCircleOutlineRoundedIcon from '@mui/icons-material/CheckCircleOutlineRounded';
import GroupAddRoundedIcon from '@mui/icons-material/GroupAddRounded';
import WarningAmberRoundedIcon from '@mui/icons-material/WarningAmberRounded';
import Tag from '../../../components/ui/Tag';
import { formatDate, formatPeriod } from '../../../utils/dateUtils';
import { dialogPaperSlotProps, primaryBtnSx } from '../../../theme/uiStyles';

const RULE_LABELS = {
    UNDERSTAFFED: { label: 'Недоукомплектованість', color: 'var(--danger)' },
    'Недоукомплектованість': { label: 'Недоукомплектованість', color: 'var(--danger)' },
    REST_VIOLATION: { label: 'Відпочинок < 12 год', color: 'var(--warn)' },
    WEEKLY_OVERTIME: { label: 'Перепрацювання', color: 'var(--warn)' },
    UNAVAILABLE: { label: 'Відпустка / Відсутність', color: 'var(--danger)' },
    PATTERN_WORK_LIMIT: { label: 'Серія робочих днів', color: 'var(--accent)' },
    PATTERN_OFF_LIMIT: { label: 'Неповні вихідні', color: 'var(--accent)' },
    POSITION_MISMATCH: { label: 'Інша посада', color: 'var(--danger)' },
    INACTIVE: { label: 'Архівний працівник', color: 'var(--danger)' },
};

function KpiCard({ label, value, color = 'var(--ink)', subtitle }) {
    return (
        <Box
            sx={{
                flex: 1,
                p: 2,
                border: '1px solid var(--line)',
                borderRadius: '4px',
            }}
        >
            <Typography variant="body2" sx={{ fontWeight: 600 }}>
                {label}
            </Typography>
            <Typography variant="h4" sx={{ my: 0.5, color }}>
                {value}
            </Typography>
            <Typography variant="body2">
                {subtitle}
            </Typography>
        </Box>
    );
}

/** Вакансії, які не закрити жодним розкладом: потрібні нові люди, а не інша розстановка. */
function StaffShortages({ shortages }) {
    return (
        <Box
            sx={{
                p: 2,
                bgcolor: 'color-mix(in srgb, var(--warn) 8%, transparent)',
                borderRadius: '4px',
                display: 'flex',
                gap: 1.5,
            }}
        >
            <GroupAddRoundedIcon sx={{ color: 'var(--warn)' }} />
            <Box>
                <Typography sx={{ fontWeight: 700, color: 'var(--ink)', mb: 0.5 }}>
                    Наявних працівників не вистачить на всі зміни
                </Typography>
                {shortages.map((s) => (
                    <Typography key={s.positionName} variant="body2" sx={{ color: 'var(--muted)' }}>
                        <strong style={{ color: 'var(--warn)' }}>
                            {s.positionName}: бракує приблизно {s.additionalEmployees}
                        </strong>
                        {`. Потрібно змін: ${s.requiredShifts}, працівників зараз: ${s.employeesCount}, за своїми графіками вони закриють до ${s.capacityShifts}.`}
                    </Typography>
                ))}
            </Box>
        </Box>
    );
}

export default function ScheduleAuditDialog({ open, onClose, report, selectedPosition }) {
    return (
        <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth slotProps={dialogPaperSlotProps}>
            <DialogTitle sx={{ fontWeight: 700, pb: 1, display: 'flex', alignItems: 'center', gap: 1 }}>
                <FactCheckRoundedIcon />
                <span>
                    Перевірка графіка ({report && formatPeriod(report.startDate, report.endDate)}
                    {selectedPosition ? `, ${selectedPosition.name}` : ''})
                </span>
            </DialogTitle>

            <DialogContent sx={{ pt: '12px !important' }}>
                {report && (
                    <Stack spacing={2.5}>
                        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                            <KpiCard
                                label="Укомплектованість змін"
                                value={`${report.coveragePercent}%`}
                                subtitle={`Закрито ${report.filledSlots} із ${report.totalRequiredSlots} слотів`}
                            />
                            <KpiCard
                                label="Середня завантаженість"
                                value={`${report.averageWorkloadPercent}%`}
                                subtitle="Від тижневої норми активного штату"
                            />
                            <KpiCard
                                label="Конфлікти та відхилення"
                                value={report.violationsCount}
                                color={report.violationsCount === 0 ? 'var(--ok)' : 'var(--danger)'}
                                subtitle={
                                    report.violationsCount === 0
                                        ? 'Порушень не виявлено'
                                        : 'Потребують уваги адміністратора'
                                }
                            />
                        </Stack>

                        <Divider sx={{ borderColor: 'var(--line)' }} />

                        {report.staffShortages.length > 0 && <StaffShortages shortages={report.staffShortages} />}

                        {report.violationsCount === 0 ? (
                            <Box
                                sx={{
                                    p: 3,
                                    bgcolor: 'color-mix(in srgb, var(--ok) 8%, transparent)',
                                    borderRadius: '4px',
                                    display: 'flex',
                                    alignItems: 'center',
                                    gap: 2,
                                }}
                            >
                                <CheckCircleOutlineRoundedIcon sx={{ color: 'var(--ok)', fontSize: 32 }} />
                                <Box>
                                    <Typography sx={{ fontWeight: 700, color: 'var(--ink)' }}>
                                        Графік повністю коректний
                                    </Typography>
                                    <Typography variant="body2" sx={{ color: 'var(--muted)' }}>
                                        Усі зміни укомплектовані, міжзмінний відпочинок (≥ 12 год), тижневі норми годин та графіки відпусток дотримані.
                                    </Typography>
                                </Box>
                            </Box>
                        ) : (
                            <Stack spacing={1.2} sx={{ maxHeight: 340, overflowY: 'auto', pr: 0.5 }}>
                                {report.violations.map((v, idx) => {
                                    const badge = RULE_LABELS[v.ruleType] || {
                                        label: v.ruleType,
                                        color: 'var(--warn)',
                                    };
                                    return (
                                        <Box
                                            key={`${v.date}-${v.employeeName}-${idx}`}
                                            sx={{
                                                p: 1.6,
                                                border: '1px solid var(--line)',
                                                borderRadius: '4px',
                                                display: 'flex',
                                                alignItems: { xs: 'flex-start', sm: 'center' },
                                                justifyContent: 'space-between',
                                                flexDirection: { xs: 'column', sm: 'row' },
                                                gap: 1.5,
                                            }}
                                        >
                                            <Box sx={{ display: 'flex', alignItems: 'flex-start', gap: 1.2 }}>
                                                <WarningAmberRoundedIcon sx={{ color: badge.color, mt: 0.2, fontSize: 20 }} />
                                                <Box>
                                                    <Typography sx={{ fontSize: '0.88rem', fontWeight: 700, color: 'var(--ink)' }}>
                                                        {formatDate(v.date)}, {v.employeeName} ({v.shiftName})
                                                    </Typography>
                                                    <Typography sx={{ fontSize: '0.82rem', color: 'var(--muted)' }}>
                                                        {v.description}
                                                    </Typography>
                                                </Box>
                                            </Box>

                                            <Tag color={badge.color}>{badge.label}</Tag>
                                        </Box>
                                    );
                                })}
                            </Stack>
                        )}
                    </Stack>
                )}
            </DialogContent>

            <DialogActions sx={{ px: 3, pb: 2.5 }}>
                <Button variant="contained" onClick={onClose} sx={{ ...primaryBtnSx, px: 2.5 }}>
                    Закрити
                </Button>
            </DialogActions>
        </Dialog>
    );
}
