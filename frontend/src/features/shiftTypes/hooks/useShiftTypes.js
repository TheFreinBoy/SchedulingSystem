import { useState, useEffect, useCallback, useMemo } from 'react';
import { shiftTypesApi } from '../api/shiftTypesApi';
import { positionsApi } from '../../positions/api/positionsApi';
import { buildPositionColorMap } from '../../../theme/uiStyles';
import { formatTimeForApi } from '../../../utils/formatters';

export function useShiftTypes() {
    const [shiftTypes, setShiftTypes] = useState([]);
    const [positions, setPositions] = useState([]);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);

    const refreshData = useCallback(async () => {
        const [typesData, posData] = await Promise.all([
            shiftTypesApi.getAll(),
            positionsApi.getAll(),
        ]);
        setShiftTypes(Array.isArray(typesData) ? typesData : []);
        setPositions(Array.isArray(posData) ? posData : []);
    }, []);

    useEffect(() => {
        let cancelled = false;

        async function loadInitial() {
            try {
                const [typesData, posData] = await Promise.all([
                    shiftTypesApi.getAll(),
                    positionsApi.getAll(),
                ]);
                if (!cancelled) {
                    setShiftTypes(Array.isArray(typesData) ? typesData : []);
                    setPositions(Array.isArray(posData) ? posData : []);
                }
            } catch (error) {
                console.error('Помилка завантаження типів змін:', error);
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

    const positionColorMap = useMemo(() => buildPositionColorMap(positions), [positions]);

    const saveShiftType = async (editingId, formData) => {
        setSaving(true);
        try {
            const payload = {
                name: formData.name.trim(),
                shortCode: formData.shortCode.trim().toUpperCase(),
                startTime: formatTimeForApi(formData.startTime),
                endTime: formatTimeForApi(formData.endTime),
                weekdayStaffCounts: formData.weekdayStaffCounts.map(Number),
                staffingExceptions: formData.staffingExceptions.map((item) => ({
                    date: item.date,
                    requiredStaffCount: Number(item.requiredStaffCount),
                    comment: item.comment.trim() || null,
                })),
                positionId: Number(formData.positionId),
            };

            if (editingId) {
                await shiftTypesApi.update(editingId, payload);
            } else {
                await shiftTypesApi.create(payload);
            }
            await refreshData();
        } finally {
            setSaving(false);
        }
    };

    const deleteShiftType = async (id) => {
        setSaving(true);
        try {
            await shiftTypesApi.remove(id);
            await refreshData();
        } finally {
            setSaving(false);
        }
    };

    return {
        shiftTypes,
        positions,
        positionColorMap,
        loading,
        saving,
        saveShiftType,
        deleteShiftType,
    };
}
