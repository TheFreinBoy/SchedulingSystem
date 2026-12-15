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
import PositionBadge from '../../../components/ui/PositionBadge';

export default function ShiftTypesTable({ shiftTypes, positionColorMap, onSelect }) {
    return (
        <TableContainer component={Paper} elevation={0} sx={{ borderRadius: '16px', overflow: 'hidden' }}>
            <Table>
                <TableHead sx={{ bgcolor: '#1D1A1A' }}>
                    <TableRow>
                        <TableCell sx={tableHeadCellSx}>Код</TableCell>
                        <TableCell sx={tableHeadCellSx}>Назва зміни</TableCell>
                        <TableCell sx={tableHeadCellSx}>Посада</TableCell>
                        <TableCell align="center" sx={tableHeadCellSx}>Час зміни</TableCell>
                        <TableCell align="center" sx={tableHeadCellSx}>Тривалість</TableCell>
                        <TableCell align="center" sx={tableHeadCellSx}>Потрібно людей</TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {shiftTypes.length === 0 ? (
                        <TableRow>
                            <TableCell colSpan={6} align="center" sx={{ py: 5, color: '#989898', borderBottom: 'none' }}>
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
                                        <Box
                                            component="span"
                                            sx={{
                                                display: 'inline-flex',
                                                alignItems: 'center',
                                                justifyContent: 'center',
                                                minWidth: 32,
                                                px: 1,
                                                py: 0.6,
                                                borderRadius: '4px',
                                                bgcolor: posPalette.bg,
                                                borderLeft: `4px solid ${posPalette.accent}`,
                                                color: posPalette.accent,
                                                fontSize: '0.85rem',
                                                fontWeight: 800,
                                            }}
                                        >
                                            {st.shortCode || st.name.charAt(0).toUpperCase()}
                                        </Box>
                                    </TableCell>
                                    <TableCell sx={{ fontWeight: 600, color: '#F3F3F3' }}>{st.name}</TableCell>
                                    <TableCell>
                                        <PositionBadge name={st.positionName} palette={posPalette} />
                                    </TableCell>
                                    <TableCell align="center" sx={{ fontWeight: 600, color: '#F3F3F3' }}>
                                        {start} – {end}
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
                                                fontSize: '0.85rem',
                                                fontWeight: 700,
                                            }}
                                        >
                                            {hours} год
                                        </Box>
                                    </TableCell>
                                    <TableCell align="center" sx={{ fontWeight: 600, color: '#989898' }}>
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
