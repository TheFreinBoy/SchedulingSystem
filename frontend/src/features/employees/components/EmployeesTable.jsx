import {
    Table,
    TableBody,
    TableCell,
    TableContainer,
    TableHead,
    TableRow,
    Paper,
    Box,
} from '@mui/material';
import { POSITION_PALETTE, tableHeadCellSx, clickableTableRowSx } from '../../../theme/uiStyles';
import { formatEmployeeFullName } from '../../../utils/formatters';
import { ACCOUNT_STATUS_COLORS, ACCOUNT_STATUS_LABELS } from '../accountStatuses';
import PositionBadge from '../../../components/ui/PositionBadge';

export default function EmployeesTable({ employees, positionColorMap, onSelect }) {
    return (
        <TableContainer component={Paper} elevation={0} sx={{ borderRadius: '16px', overflow: 'hidden' }}>
            <Table>
                <TableHead sx={{ bgcolor: '#1D1A1A' }}>
                    <TableRow>
                        <TableCell sx={tableHeadCellSx}>ID</TableCell>
                        <TableCell sx={tableHeadCellSx}>ПІБ працівника</TableCell>
                        <TableCell sx={tableHeadCellSx}>Посада</TableCell>
                        <TableCell sx={tableHeadCellSx}>Email</TableCell>
                        <TableCell align="center" sx={tableHeadCellSx}>Години (тиждень)</TableCell>
                        <TableCell align="center" sx={tableHeadCellSx}>Графік</TableCell>
                        <TableCell sx={tableHeadCellSx}>Доступ</TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {employees.length === 0 ? (
                        <TableRow>
                            <TableCell colSpan={7} align="center" sx={{ py: 5, color: '#989898', borderBottom: 'none' }}>
                                Працівників за вибраними фільтрами не знайдено
                            </TableCell>
                        </TableRow>
                    ) : (
                        employees.map((emp) => {
                            const isArchived = emp.isActive === false;
                            const currentHours = emp.currentWeekHours ?? 0;
                            const isOvertime = currentHours > emp.maxHoursPerWeek;
                            const posPalette = positionColorMap[emp.positionId] || POSITION_PALETTE[0];

                            return (
                                <TableRow
                                    key={emp.id}
                                    onClick={() => onSelect(emp)}
                                    sx={{
                                        ...clickableTableRowSx,
                                        opacity: isArchived ? 0.55 : 1,
                                    }}
                                >
                                    <TableCell sx={{ color: '#989898', fontWeight: 600 }}>#{emp.id}</TableCell>
                                    <TableCell sx={{ fontWeight: 600, color: '#F3F3F3' }}>
                                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                                            <span>{formatEmployeeFullName(emp)}</span>
                                            {isArchived && (
                                                <Box
                                                    component="span"
                                                    sx={{
                                                        px: 1,
                                                        py: 0.25,
                                                        borderRadius: '4px',
                                                        bgcolor: 'rgba(248, 113, 113, 0.14)',
                                                        color: '#F87171',
                                                        fontSize: '0.72rem',
                                                        fontWeight: 700,
                                                    }}
                                                >
                                                    Архів
                                                </Box>
                                            )}
                                        </Box>
                                    </TableCell>
                                    <TableCell>
                                        <PositionBadge name={emp.positionName} palette={posPalette} />
                                    </TableCell>
                                    <TableCell sx={{ color: '#989898' }}>{emp.email}</TableCell>
                                    <TableCell align="center">
                                        <Box
                                            component="span"
                                            sx={{
                                                display: 'inline-block',
                                                px: 1.5,
                                                py: 0.65,
                                                borderRadius: '4px',
                                                bgcolor: isOvertime
                                                    ? 'rgba(248, 113, 113, 0.14)'
                                                    : 'rgba(255, 255, 255, 0.06)',
                                                color: isOvertime ? '#F87171' : '#F3F3F3',
                                                fontSize: '0.85rem',
                                                fontWeight: 700,
                                            }}
                                        >
                                            {currentHours} / {emp.maxHoursPerWeek} год
                                        </Box>
                                    </TableCell>
                                    <TableCell align="center">
                                        <Box
                                            component="span"
                                            sx={{
                                                display: 'inline-block',
                                                px: 1.5,
                                                py: 0.65,
                                                borderRadius: '4px',
                                                whiteSpace: 'nowrap',
                                                bgcolor: 'rgba(180, 248, 44, 0.12)',
                                                color: '#B4F82C',
                                                fontSize: '0.85rem',
                                                fontWeight: 700,
                                            }}
                                        >
                                            {emp.workDaysPattern} / {emp.offDaysPattern}
                                        </Box>
                                    </TableCell>
                                    <TableCell
                                        sx={{
                                            color: isArchived ? '#989898' : ACCOUNT_STATUS_COLORS[emp.accountStatus],
                                            fontWeight: 600,
                                        }}
                                    >
                                        {isArchived ? '—' : ACCOUNT_STATUS_LABELS[emp.accountStatus]}
                                    </TableCell>
                                </TableRow>
                            );
                        })
                    )}
                </TableBody>
            </Table>
        </TableContainer>
    );
}
