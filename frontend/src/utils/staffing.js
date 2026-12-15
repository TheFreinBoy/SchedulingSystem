export const WEEKDAY_LABELS = ['Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб', 'Нд'];

/** Стислий опис тижневої норми (від понеділка до неділі), напр. «Пн–Пт: 4, Сб: 2». */
export function formatWeekdayStaffCounts(counts = []) {
    if (counts.length === 0 || counts.every((count) => count === 0)) return 'Не потрібно';
    if (counts.every((count) => count === counts[0])) return `Щодня: ${counts[0]}`;

    const groups = [];
    counts.forEach((count, day) => {
        const last = groups[groups.length - 1];
        if (last && last.count === count) {
            last.to = day;
        } else {
            groups.push({ from: day, to: day, count });
        }
    });

    return groups
        .filter((group) => group.count > 0)
        .map(({ from, to, count }) => {
            const days =
                from === to ? WEEKDAY_LABELS[from] : `${WEEKDAY_LABELS[from]}–${WEEKDAY_LABELS[to]}`;
            return `${days}: ${count}`;
        })
        .join(', ');
}
