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
import { calculateInclusiveDays, formatPeriod } from '../../../utils/dateUtils';
import PositionBadge from '../../../components/ui/PositionBadge';
import Tag from '../../../components/ui/Tag';
import AbsenceStatusBadge from './AbsenceStatusBadge';

export default function AvailabilitiesTable({
    items,
    showEmployee,
    employeePositionIdMap,
    positionColorMap,
    onSelect,
}) {
    return (
        <TableContainer component={Paper} elevation={0} >
            <Table>
                <TableHead>
                    <TableRow>
                        {showEmployee && (
                            <>
                                <TableCell sx={tableHeadCellSx}>Працівник</TableCell>
                                <TableCell sx={tableHeadCellSx}>Посада</TableCell>
                            </>
                        )}
                        <TableCell sx={tableHeadCellSx}>Період відсутності</TableCell>
                        <TableCell align="center" sx={tableHeadCellSx}>Тривалість</TableCell>
                        <TableCell sx={tableHeadCellSx}>Причина</TableCell>
                        <TableCell sx={tableHeadCellSx}>Стан</TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {items.length === 0 ? (
                        <TableRow>
                            <TableCell colSpan={showEmployee ? 6 : 4} align="center" sx={{ py: 5, color: 'var(--muted)', borderBottom: 'none' }}>
                                Записів про відпустки або відсутність поки немає
                            </TableCell>
                        </TableRow>
                    ) : (
                        items.map((item) => {
                            const days = item.daysCount ?? calculateInclusiveDays(item.startDate, item.endDate);
                            const posId = employeePositionIdMap[item.employeeId];
                            const posPalette = positionColorMap[posId] || POSITION_PALETTE[0];

                            return (
                                <TableRow
                                    key={item.id}
                                    onClick={() => onSelect(item)}
                                    sx={clickableTableRowSx}
                                >
                                    {showEmployee && (
                                        <>
                                            <TableCell sx={{ fontWeight: 600, color: 'var(--ink)' }}>
                                                {item.employeeFullName}
                                            </TableCell>
                                            <TableCell>
                                                <PositionBadge name={item.positionName} palette={posPalette} />
                                            </TableCell>
                                        </>
                                    )}
                                    <TableCell sx={{ fontWeight: 600, color: 'var(--ink)' }}>
                                        {formatPeriod(item.startDate, item.endDate)}
                                    </TableCell>
                                    <TableCell align="center">
                                        <Tag>{days} дн.</Tag>
                                    </TableCell>
                                    <TableCell>
                                        <Tag color="var(--danger)">{item.absenceTypeName}</Tag>
                                        {item.comment && (
                                            <Box sx={{ mt: 0.6, color: 'var(--muted)', fontSize: '0.82rem' }}>
                                                {item.comment}
                                            </Box>
                                        )}
                                    </TableCell>
                                    <TableCell>
                                        <AbsenceStatusBadge status={item.status} />
                                        {item.reviewComment && (
                                            <Box sx={{ mt: 0.6, color: 'var(--muted)', fontSize: '0.82rem' }}>
                                                {item.reviewComment}
                                            </Box>
                                        )}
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
