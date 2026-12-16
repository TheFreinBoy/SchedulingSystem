import {
    Table,
    TableBody,
    TableCell,
    TableContainer,
    TableHead,
    TableRow,
    Paper,
} from '@mui/material';
import { POSITION_PALETTE, tableHeadCellSx, clickableTableRowSx } from '../../../theme/uiStyles';
import PositionBadge from '../../../components/ui/PositionBadge';
import Tag from '../../../components/ui/Tag';

export default function PositionsTable({ positions, onSelect }) {
    return (
        <TableContainer component={Paper} elevation={0} >
            <Table>
                <TableHead>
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
                            <TableCell colSpan={4} align="center" sx={{ py: 5, color: 'var(--muted)', borderBottom: 'none' }}>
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
                                    <TableCell sx={{ color: 'var(--muted)', fontWeight: 600 }}>#{pos.id}</TableCell>
                                    <TableCell>
                                        <PositionBadge name={pos.name} palette={palette} />
                                    </TableCell>
                                    <TableCell align="center">
                                        <Tag>{pos.employeesCount ?? 0} ос.</Tag>
                                    </TableCell>
                                    <TableCell align="center">
                                        <Tag>{pos.shiftTypesCount ?? 0}</Tag>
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
