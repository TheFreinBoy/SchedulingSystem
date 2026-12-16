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
import AbsenceStatusBadge from './AbsenceStatusBadge';

export default function AvailabilitiesTable({
    items,
    showEmployee,
    employeePositionIdMap,
    positionColorMap,
    onSelect,
}) {
    return (
        <TableContainer component={Paper} elevation={0} sx={{ borderRadius: '16px', overflow: 'hidden' }}>
            <Table>
                <TableHead sx={{ bgcolor: '#1D1A1A' }}>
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
                            <TableCell colSpan={showEmployee ? 6 : 4} align="center" sx={{ py: 5, color: '#989898', borderBottom: 'none' }}>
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
                                            <TableCell sx={{ fontWeight: 600, color: '#F3F3F3' }}>
                                                {item.employeeFullName}
                                            </TableCell>
                                            <TableCell>
                                                <PositionBadge name={item.positionName} palette={posPalette} />
                                            </TableCell>
                                        </>
                                    )}
                                    <TableCell sx={{ fontWeight: 600, color: '#F3F3F3' }}>
                                        {formatPeriod(item.startDate, item.endDate)}
                                    </TableCell>
                                    <TableCell align="center">
                                        <Box
                                            component="span"
                                            sx={{
                                                display: 'inline-block',
                                                px: 1.5,
                                                py: 0.65,
                                                borderRadius: '4px',
                                                bgcolor: 'rgba(180, 248, 44, 0.12)',
                                                color: '#B4F82C',
                                                fontSize: '0.82rem',
                                                fontWeight: 700,
                                            }}
                                        >
                                            {days} дн.
                                        </Box>
                                    </TableCell>
                                    <TableCell>
                                        <Box
                                            component="span"
                                            sx={{
                                                display: 'inline-block',
                                                px: 1.5,
                                                py: 0.65,
                                                borderRadius: '4px',
                                                bgcolor: 'rgba(248, 113, 113, 0.14)',
                                                color: '#F87171',
                                                fontSize: '0.82rem',
                                                fontWeight: 700,
                                            }}
                                        >
                                            {item.absenceTypeName}
                                        </Box>
                                        {item.comment && (
                                            <Box sx={{ mt: 0.6, color: '#989898', fontSize: '0.82rem' }}>
                                                {item.comment}
                                            </Box>
                                        )}
                                    </TableCell>
                                    <TableCell>
                                        <AbsenceStatusBadge status={item.status} />
                                        {item.reviewComment && (
                                            <Box sx={{ mt: 0.6, color: '#989898', fontSize: '0.82rem' }}>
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
