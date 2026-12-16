export const ABSENCE_STATUSES = {
    PENDING: 'Pending',
    APPROVED: 'Approved',
    REJECTED: 'Rejected',
};

export const ABSENCE_STATUS_VIEW = {
    [ABSENCE_STATUSES.PENDING]: { label: 'Очікує', color: 'var(--warn)' },
    [ABSENCE_STATUSES.APPROVED]: { label: 'Схвалено', color: 'var(--ok)' },
    [ABSENCE_STATUSES.REJECTED]: { label: 'Відхилено', color: 'var(--danger)' },
};
