import { useState, useEffect, useCallback } from 'react';
import { positionsApi } from '../api/positionsApi';

export function usePositions() {
    const [positions, setPositions] = useState([]);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);

    const refreshPositions = useCallback(async () => {
        const data = await positionsApi.getAll();
        setPositions(Array.isArray(data) ? data : []);
    }, []);

    useEffect(() => {
        let cancelled = false;

        async function loadInitial() {
            try {
                const data = await positionsApi.getAll();
                if (!cancelled) {
                    setPositions(Array.isArray(data) ? data : []);
                }
            } catch (error) {
                console.error('Помилка завантаження посад:', error);
            } finally {
                if (!cancelled) {
                    setLoading(false);
                }
            }
        }

        loadInitial();
        return () => {
            cancelled = true;
        };
    }, []);

    const savePosition = async (editingId, name) => {
        setSaving(true);
        try {
            const payload = { name: name.trim() };
            if (editingId) {
                await positionsApi.update(editingId, payload);
            } else {
                await positionsApi.create(payload);
            }
            await refreshPositions();
        } finally {
            setSaving(false);
        }
    };

    const deletePosition = async (id) => {
        setSaving(true);
        try {
            const result = await positionsApi.remove(id);
            await refreshPositions();
            return result;
        } finally {
            setSaving(false);
        }
    };

    return {
        positions,
        loading,
        saving,
        savePosition,
        deletePosition,
    };
}
