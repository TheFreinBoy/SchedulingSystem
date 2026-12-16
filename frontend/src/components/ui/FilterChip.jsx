import { Box, ButtonBase } from '@mui/material';

/** Перемикач із лічильником. Квадратик показує колір посади. */
export default function FilterChip({ label, count, palette = null, isSelected, onClick }) {
    return (
        <ButtonBase
            onClick={onClick}
            aria-pressed={isSelected}
            sx={{
                gap: 1,
                px: 1.5,
                py: 0.6,
                border: `1px solid ${isSelected ? 'var(--ink)' : 'var(--edge)'}`,
                borderRadius: '4px',
                bgcolor: isSelected ? 'var(--ink)' : 'transparent',
                color: isSelected ? 'var(--surface)' : 'var(--ink)',
                fontFamily: 'inherit',
                fontSize: '0.9rem',
                fontWeight: 500,
                lineHeight: 1.4,
                transition: 'background-color .2s, color .2s',
                '&:hover': { bgcolor: isSelected ? 'var(--ink)' : 'var(--sunken)' },
            }}
        >
            {palette && <Box component="span" sx={{ width: 10, height: 10, borderRadius: '2px', bgcolor: palette.color }} />}
            {label}
            <Box component="span" sx={{ opacity: 0.7 }}>
                {count}
            </Box>
        </ButtonBase>
    );
}
