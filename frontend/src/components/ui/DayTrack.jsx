import { Box } from '@mui/material';
import { getDaySegments } from '../../utils/dayTime';
import { formatTimeDisplay } from '../../utils/formatters';

const RULER_HOURS = [0, 6, 12, 18, 24];

/** Зміна на осі 24 годин. nowHour додає позначку поточного часу. */
export default function DayTrack({
    startTime,
    endTime,
    color = 'var(--ink)',
    height = 8,
    nowHour = null,
    showRuler = false,
    delay = 0,
}) {
    return (
        <Box
            role="img"
            aria-label={`Зміна ${formatTimeDisplay(startTime)}–${formatTimeDisplay(endTime)}`}
            sx={{ width: '100%', minWidth: 0 }}
        >
            <div className="day-track" style={{ height, '--delay': `${delay}ms` }}>
                {getDaySegments(startTime, endTime).map((segment, index) => (
                    <div
                        key={index}
                        className="day-track__bar"
                        style={{
                            left: `${(segment.from / 24) * 100}%`,
                            width: `${((segment.to - segment.from) / 24) * 100}%`,
                            backgroundColor: color,
                        }}
                    />
                ))}
                {nowHour !== null && (
                    <div className="day-track__now" style={{ left: `${(nowHour / 24) * 100}%` }} />
                )}
            </div>
            {showRuler && (
                <Box
                    aria-hidden="true"
                    sx={{ display: 'flex', justifyContent: 'space-between', mt: 0.6, color: 'var(--muted)', fontSize: '0.8rem' }}
                >
                    {RULER_HOURS.map((hour) => (
                        <span key={hour}>{String(hour).padStart(2, '0')}:00</span>
                    ))}
                </Box>
            )}
        </Box>
    );
}
