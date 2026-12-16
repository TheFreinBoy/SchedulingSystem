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
import Tag from '../../../components/ui/Tag';

export default function EmployeesTable({ employees, positionColorMap, onSelect }) {
    return (
        <TableContainer component={Paper} elevation={0} >
            <Table>
                <TableHead>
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
                            <TableCell colSpan={7} align="center" sx={{ py: 5, color: 'var(--muted)', borderBottom: 'none' }}>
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
                                    <TableCell sx={{ color: 'var(--muted)', fontWeight: 600 }}>#{emp.id}</TableCell>
                                    <TableCell sx={{ fontWeight: 600, color: 'var(--ink)' }}>
                                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                                            <span>{formatEmployeeFullName(emp)}</span>
                                            {isArchived && (
                                                <Tag color="var(--danger)">Архів</Tag>
                                            )}
                                        </Box>
                                    </TableCell>
                                    <TableCell>
                                        <PositionBadge name={emp.positionName} palette={posPalette} />
                                    </TableCell>
                                    <TableCell sx={{ color: 'var(--muted)' }}>{emp.email}</TableCell>
                                    <TableCell align="center">
                                        <Tag color={isOvertime ? 'var(--danger)' : undefined}>
                                            {currentHours} / {emp.maxHoursPerWeek} год
                                        </Tag>
                                    </TableCell>
                                    <TableCell align="center">
                                        <Tag>{emp.workDaysPattern} / {emp.offDaysPattern}</Tag>
                                    </TableCell>
                                    <TableCell
                                        sx={{
                                            color: isArchived ? 'var(--muted)' : ACCOUNT_STATUS_COLORS[emp.accountStatus],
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
