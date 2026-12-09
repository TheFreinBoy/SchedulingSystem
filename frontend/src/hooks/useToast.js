import { useState, useCallback } from 'react';

export function useToast() {
    const [toast, setToast] = useState({
        open: false,
        message: '',
        severity: 'success',
    });

    const showToast = useCallback((message, severity = 'success') => {
        setToast({ open: true, message, severity });
    }, []);

    const showSuccess = useCallback((message) => showToast(message, 'success'), [showToast]);
    const showWarning = useCallback((message) => showToast(message, 'warning'), [showToast]);
    const showError = useCallback((message) => showToast(message, 'error'), [showToast]);

    const closeToast = useCallback(() => {
        setToast((prev) => ({ ...prev, open: false }));
    }, []);

    return {
        toast,
        showToast,
        showSuccess,
        showWarning,
        showError,
        closeToast,
    };
}
