/** Акцидентний шрифт плаката: лише назва сторінки та екран входу. */
export const displayFont = '"Dela Gothic One", "Arial Black", sans-serif';
/** Вузький шрифт для заголовків блоків, часу та щільних рядків. */
export const condensedFont = '"Fira Sans Extra Condensed", "Arial Narrow", sans-serif';

/** Кольори посад. Значення для обох тем задає index.css. */
export const POSITION_PALETTE = [1, 2, 3, 4, 5, 6].map((n) => ({
    color: `var(--pos-${n})`,
    tint: `color-mix(in srgb, var(--pos-${n}) 16%, var(--surface))`,
}));

export const buildPositionColorMap = (positions = []) => {
    const map = {};
    positions.forEach((pos, index) => {
        map[pos.id] = POSITION_PALETTE[index % POSITION_PALETTE.length];
    });
    return map;
};

/** Під час наведення колір заливає кнопку навскіс. */
const diagonalFill = (from, to) => ({
    backgroundColor: 'transparent',
    backgroundImage: `linear-gradient(115deg, ${to} 50%, ${from} 50%)`,
    backgroundSize: '260% 100%',
    backgroundPosition: '100% 0',
    // Інакше під рамкою градієнт повторюється, і видно смужку кольору наведення.
    backgroundOrigin: 'border-box',
});

const solidButton = (fill, onFill, hoverFill, onHoverFill, border = 'transparent') => ({
    ...diagonalFill(fill, hoverFill),
    color: onFill,
    border: `1px solid ${border}`,
    boxShadow: 'none',
    '&:hover': { backgroundColor: 'transparent', backgroundPosition: '0 0', color: onHoverFill, boxShadow: 'none' },
    '&.Mui-disabled': { color: onFill, opacity: 0.5 },
});

export const primaryBtnSx = solidButton('var(--yellow)', 'var(--black)', 'var(--ink)', 'var(--surface)');
export const accentBtnSx = solidButton('var(--green)', 'var(--black)', 'var(--ink)', 'var(--surface)');
export const dangerBtnSx = solidButton('var(--red)', '#FFFFFF', 'var(--ink)', 'var(--surface)');
export const quietBtnSx = solidButton('var(--surface)', 'var(--ink)', 'var(--ink)', 'var(--surface)', 'var(--edge)');

export const inputSx = {
    '& .MuiOutlinedInput-root': {
        bgcolor: 'var(--surface)',
        '& fieldset': { borderColor: 'var(--edge)' },
        '&:hover fieldset': { borderColor: 'var(--accent)' },
        '&.Mui-focused fieldset': { borderColor: 'var(--accent)', borderWidth: 2 },
    },
    '& .MuiInputLabel-root.Mui-focused': { color: 'var(--accent)' },
};

export const dialogPaperSlotProps = { paper: { sx: { bgcolor: 'var(--surface)' } } };

export const menuPaperSx = { mt: 1, bgcolor: 'var(--surface)' };

export const tableHeadCellSx = {
    py: 1.2,
    color: 'var(--muted)',
    fontWeight: 500,
    fontSize: '0.86rem',
    lineHeight: 1.3,
    borderBottom: '1px solid var(--line)',
    whiteSpace: 'nowrap',
};

export const clickableTableRowSx = {
    cursor: 'pointer',
    transition: 'background-color .15s, box-shadow .2s',
    '&:hover': { bgcolor: 'var(--hover)', boxShadow: 'inset 3px 0 0 var(--red)' },
    '&:last-child td': { borderBottom: 'none' },
    '& td': { borderBottom: '1px solid var(--line)' },
};
