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
import { calculateShiftDurationHours } from '../../../utils/dateUtils';
import { formatTimeDisplay } from '../../../utils/formatters';
import { formatWeekdayStaffCounts } from '../../../utils/staffing';
import DayTrack from '../../../components/ui/DayTrack';
import PositionBadge from '../../../components/ui/PositionBadge';
import Tag from '../../../components/ui/Tag';

export default function ShiftTypesTable({ shiftTypes, positionColorMap, onSelect }) {
    return (
        <TableContainer component={Paper} elevation={0} >
            <Table>
                <TableHead>
                    <TableRow>
                        <TableCell sx={tableHeadCellSx}>Код</TableCell>
                        <TableCell sx={tableHeadCellSx}>Назва зміни</TableCell>
                        <TableCell sx={tableHeadCellSx}>Посада</TableCell>
                        <TableCell sx={{ ...tableHeadCellSx, minWidth: 260 }}>Час зміни</TableCell>
                        <TableCell align="center" sx={tableHeadCellSx}>Тривалість</TableCell>
                        <TableCell align="center" sx={tableHeadCellSx}>Потрібно людей</TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {shiftTypes.length === 0 ? (
                        <TableRow>
                            <TableCell colSpan={6} align="center" sx={{ py: 5, color: 'var(--muted)', borderBottom: 'none' }}>
                                Типів змін поки не додано
                            </TableCell>
                        </TableRow>
                    ) : (
                        shiftTypes.map((st) => {
                            const start = formatTimeDisplay(st.startTime);
                            const end = formatTimeDisplay(st.endTime);
                            const hours = calculateShiftDurationHours(start, end);
                            const posPalette = positionColorMap[st.positionId] || POSITION_PALETTE[0];

                            return (
                                <TableRow
                                    key={st.id}
                                    onClick={() => onSelect(st)}
                                    sx={clickableTableRowSx}
                                >
                                    <TableCell>
                                        <Tag palette={posPalette}>{st.shortCode || st.name.charAt(0).toUpperCase()}</Tag>
                                    </TableCell>
                                    <TableCell sx={{ fontWeight: 600, color: 'var(--ink)' }}>{st.name}</TableCell>
                                    <TableCell>
                                        <PositionBadge name={st.positionName} palette={posPalette} />
                                    </TableCell>
                                    <TableCell>
                                        <Box sx={{ mb: 0.6, fontWeight: 700, fontVariantNumeric: 'tabular-nums' }}>
                                            {start}–{end}
                                        </Box>
                                        <DayTrack startTime={st.startTime} endTime={st.endTime} color={posPalette.color} />
                                    </TableCell>
                                    <TableCell align="center">
                                        <Tag>{hours} год</Tag>
                                    </TableCell>
                                    <TableCell align="center" sx={{ fontWeight: 600, color: 'var(--muted)' }}>
                                        {formatWeekdayStaffCounts(st.weekdayStaffCounts)}
                                        {st.staffingExceptions.length > 0 && (
                                            <Box sx={{ mt: 0.4, fontSize: '0.8rem', fontWeight: 500 }}>
                                                Винятків: {st.staffingExceptions.length}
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
