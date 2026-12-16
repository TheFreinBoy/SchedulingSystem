const COLUMNS = 5;
const ROWS = 4;
/** Кольорові клітинки з номерами зліва направо. Решта чорні. */
const ACCENTS = { 2: 'var(--red)', 6: 'var(--sheet-head)', 13: 'var(--red)', 15: 'var(--sheet-head)' };

const CELLS = Array.from({ length: COLUMNS * ROWS }, (_, index) => ({
    x: 22 + (index % COLUMNS) * 32,
    y: 66 + Math.floor(index / COLUMNS) * 32,
    fill: ACCENTS[index] ?? 'var(--black)',
}));

/** Емблема плаката: аркуш графіка. isWorking заповнює клітинки по черзі, доки система складає графік. */
export default function PosterCalendar({ size, isWorking = false, style }) {
    return (
        <svg
            aria-hidden="true"
            viewBox="0 0 200 200"
            className={`poster-calendar${isWorking ? ' poster-calendar--working' : ''}`}
            style={{ width: size, ...style }}
        >
            <rect x="4" y="4" width="192" height="192" fill="var(--sheet)" stroke="var(--black)" strokeWidth="6" />
            <rect x="4" y="4" width="192" height="46" fill="var(--sheet-head)" stroke="var(--black)" strokeWidth="6" />
            {[50, 150].map((x) => (
                <circle key={x} cx={x} cy="27" r="9" fill="var(--black)" />
            ))}
            {CELLS.map(({ x, y, fill }, index) => (
                <rect
                    key={index}
                    className="poster-calendar__cell"
                    style={{ '--i': index }}
                    x={x}
                    y={y}
                    width="25"
                    height="25"
                    fill={fill}
                />
            ))}
        </svg>
    );
}
