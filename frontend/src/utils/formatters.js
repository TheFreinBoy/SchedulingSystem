export function formatEmployeeFullName(employee) {
    if (!employee) return '';
    return [employee.lastName, employee.firstName, employee.middleName]
        .filter(Boolean)
        .join(' ');
}

export function formatTimeDisplay(timeStr, fallback = '') {
    return timeStr ? timeStr.slice(0, 5) : fallback;
}

export function formatTimeForApi(timeStr) {
    if (!timeStr) return '00:00:00';
    return timeStr.length === 5 ? `${timeStr}:00` : timeStr;
}
