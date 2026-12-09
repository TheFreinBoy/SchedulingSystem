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
import PositionBadge from '../../../components/ui/PositionBadge';

export default function PositionsTable({ positions, onSelect }) {
    return (
        <TableContainer component={Paper} elevation={0} sx={{ borderRadius: '16px', overflow: 'hidden' }}>
            <Table>
                <TableHead sx={{ bgcolor: '#1D1A1A' }}>
                    <TableRow>
                        <TableCell sx={{ ...tableHeadCellSx, width: 90 }}>ID</TableCell>
                        <TableCell sx={tableHeadCellSx}>Назва посади</TableCell>
                        <TableCell align="center" sx={tableHeadCellSx}>Працівників</TableCell>
                        <TableCell align="center" sx={tableHeadCellSx}>Типів змін</TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {positions.length === 0 ? (
                        <TableRow>
                            <TableCell colSpan={4} align="center" sx={{ py: 5, color: '#989898', borderBottom: 'none' }}>
                                Посад поки не додано
                            </TableCell>
                        </TableRow>
                    ) : (
                        positions.map((pos, idx) => {
                            const palette = POSITION_PALETTE[idx % POSITION_PALETTE.length];
                            return (
                                <TableRow
                                    key={pos.id}
                                    onClick={() => onSelect(pos)}
                                    sx={clickableTableRowSx}
                                >
                                    <TableCell sx={{ color: '#989898', fontWeight: 600 }}>#{pos.id}</TableCell>
                                    <TableCell>
                                        <PositionBadge name={pos.name} palette={palette} />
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
                                            {pos.employeesCount ?? 0} ос.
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
                                                bgcolor: 'rgba(255, 255, 255, 0.06)',
                                                color: '#F3F3F3',
                                                fontSize: '0.85rem',
                                                fontWeight: 700,
                                            }}
                                        >
                                            {pos.shiftTypesCount ?? 0}
                                        </Box>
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
