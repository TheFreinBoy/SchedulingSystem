const HOURS_IN_DAY = 24;
const MINUTE_MS = 60_000;

/** «08:30:00» → 8.5 */
const toHours = (timeStr) => {
    const [hours, minutes] = timeStr.split(':').map(Number);
    return hours + minutes / 60;
};

export const getDayHour = (date) => date.getHours() + date.getMinutes() / 60;

/** Відрізки зміни на осі 0–24. Нічна зміна має два: до опівночі та після неї. */
export function getDaySegments(startTime, endTime) {
    const start = toHours(startTime);
    const end = toHours(endTime);
    if (end > start) return [{ from: start, to: end }];

    return [
        { from: start, to: HOURS_IN_DAY },
        { from: 0, to: end },
    ].filter(({ from, to }) => to > from);
}

/** Початок і кінець зміни як дати. Якщо зміна закінчується після опівночі, кінець припадає на наступний день. */
export function getShiftBounds({ date, startTime, endTime }) {
    const start = new Date(`${date}T${startTime}`);
    const end = new Date(`${date}T${endTime}`);
    if (end <= start) end.setDate(end.getDate() + 1);
    return { start, end };
}

/** «2 дн. 5 год», «3 год 20 хв» або «15 хв». */
export function formatTimeLeft(from, to) {
    const minutes = Math.max(1, Math.ceil((to - from) / MINUTE_MS));
    const days = Math.floor(minutes / (HOURS_IN_DAY * 60));
    const hours = Math.floor((minutes % (HOURS_IN_DAY * 60)) / 60);

    if (days > 0) return hours > 0 ? `${days} дн. ${hours} год` : `${days} дн.`;
    if (hours > 0) return minutes % 60 > 0 ? `${hours} год ${minutes % 60} хв` : `${hours} год`;
    return `${minutes} хв`;
}
