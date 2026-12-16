// Локальна дата, а не UTC: після опівночі в Україні UTC ще показує вчорашній день.
const toDateStr = (date) =>
    [
        date.getFullYear(),
        String(date.getMonth() + 1).padStart(2, '0'),
        String(date.getDate()).padStart(2, '0'),
    ].join('-');

const parseDate = (dateStr) => new Date(`${dateStr}T00:00:00`);

export const getTodayStr = () => toDateStr(new Date());

export const getPlusDaysStr = (days) => {
    const date = new Date();
    date.setDate(date.getDate() + days);
    return toDateStr(date);
};

/** «15.12.2026» */
export const formatDate = (dateStr) => dateStr.split('-').reverse().join('.');

/** «15.12.2026 – 18.12.2026» або одна дата, якщо період триває день. */
export const formatPeriod = (startStr, endStr) =>
    startStr === endStr ? formatDate(startStr) : `${formatDate(startStr)} – ${formatDate(endStr)}`;

/** «пн, 15 грудня» */
export const formatDayLabel = (dateStr) =>
    parseDate(dateStr).toLocaleDateString('uk-UA', { weekday: 'short', day: 'numeric', month: 'long' });

/** «15 груд., 14:05» */
export const formatDateTime = (isoStr) =>
    new Date(isoStr).toLocaleString('uk-UA', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });

/** «14:05» */
export const formatClock = (date) => date.toLocaleTimeString('uk-UA', { hour: '2-digit', minute: '2-digit' });

/** «середа, 16 грудня» */
export const formatFullDate = (date) =>
    date.toLocaleDateString('uk-UA', { weekday: 'long', day: 'numeric', month: 'long' });

export function calculateInclusiveDays(startStr, endStr) {
    if (!startStr || !endStr) return 1;
    const start = new Date(`${startStr}T00:00:00`);
    const end = new Date(`${endStr}T00:00:00`);
    const diff = Math.round((end - start) / (1000 * 60 * 60 * 24)) + 1;
    return diff > 0 ? diff : 1;
}

export function calculateShiftDurationHours(start, end) {
    if (!start || !end) return 0;
    const [sh, sm] = start.split(':').map(Number);
    const [eh, em] = end.split(':').map(Number);
    const startMins = sh * 60 + sm;
    const endMins = eh * 60 + em;
    const diff = endMins >= startMins ? endMins - startMins : 24 * 60 - startMins + endMins;
    return Number((diff / 60).toFixed(1));
}
