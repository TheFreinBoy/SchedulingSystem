import { Box } from '@mui/material';
import { POSITION_PALETTE } from '../../theme/uiStyles';
import FilterChip from './FilterChip';

export default function PositionFilterBar({
    positions,
    counts,
    selectedPositionId,
    onSelectPosition,
    positionColorMap,
    rightContent = null,
}) {
    return (
        <Box
            sx={{
                mb: 2,
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: { xs: 'stretch', lg: 'center' },
                flexDirection: { xs: 'column', lg: 'row' },
                gap: 1.5,
            }}
        >
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                <FilterChip
                    label="Усі посади"
                    count={counts.all ?? 0}
                    isSelected={selectedPositionId === 'all'}
                    onClick={() => onSelectPosition('all')}
                />
                {positions.map((pos) => (
                    <FilterChip
                        key={pos.id}
                        label={pos.name}
                        count={counts[pos.id] ?? 0}
                        palette={positionColorMap[pos.id] ?? POSITION_PALETTE[0]}
                        isSelected={Number(selectedPositionId) === pos.id}
                        onClick={() => onSelectPosition(pos.id)}
                    />
                ))}
            </Box>

            {rightContent}
        </Box>
    );
}
