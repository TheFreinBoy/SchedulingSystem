export const getTodayStr = () => new Date().toISOString().split('T')[0];

export const getPlusDaysStr = (days) => {
    const date = new Date();
    date.setDate(date.getDate() + days);
    return date.toISOString().split('T')[0];
};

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
