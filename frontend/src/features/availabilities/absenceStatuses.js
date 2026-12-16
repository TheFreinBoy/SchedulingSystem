export const ABSENCE_STATUSES = {
    PENDING: 'Pending',
    APPROVED: 'Approved',
    REJECTED: 'Rejected',
};

export const ABSENCE_STATUS_VIEW = {
    [ABSENCE_STATUSES.PENDING]: { label: 'Очікує', color: '#FBBF24', bg: 'rgba(251, 191, 36, 0.14)' },
    [ABSENCE_STATUSES.APPROVED]: { label: 'Схвалено', color: '#B4F82C', bg: 'rgba(180, 248, 44, 0.12)' },
    [ABSENCE_STATUSES.REJECTED]: { label: 'Відхилено', color: '#F87171', bg: 'rgba(248, 113, 113, 0.14)' },
};
