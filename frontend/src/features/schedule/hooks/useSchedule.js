import { useState, useEffect, useCallback, useMemo } from 'react';
import { scheduleApi } from '../api/scheduleApi';
import { positionsApi } from '../../positions/api/positionsApi';
import { shiftTypesApi } from '../../shiftTypes/api/shiftTypesApi';
import { employeesApi } from '../../employees/api/employeesApi';
import { buildPositionColorMap } from '../../../theme/uiStyles';

export function useSchedule(isAdmin) {
    const [rawAssignments, setRawAssignments] = useState([]);
    const [positions, setPositions] = useState([]);
    const [employees, setEmployees] = useState([]);
    const [shiftTypes, setShiftTypes] = useState([]);
    const [loading, setLoading] = useState(true);

    const [selectedPositionId, setSelectedPositionId] = useState('all');

    const [generating, setGenerating] = useState(false);
    const [validating, setValidating] = useState(false);
    const [clearingRange, setClearingRange] = useState(false);
    const [saving, setSaving] = useState(false);

    const refreshAllData = useCallback(async () => {
        const [schedData, posData, typesData, empData] = await Promise.all([
            scheduleApi.getAll(),
            positionsApi.getAll(),
            shiftTypesApi.getAll(),
            isAdmin ? employeesApi.getAll() : Promise.resolve([]),
        ]);

        setRawAssignments(Array.isArray(schedData) ? schedData : []);
        setPositions(Array.isArray(posData) ? posData : []);
        setShiftTypes(Array.isArray(typesData) ? typesData : []);
        if (isAdmin) {
            setEmployees(Array.isArray(empData) ? empData : []);
        }
    }, [isAdmin]);

    useEffect(() => {
        let cancelled = false;

        async function loadInitial() {
            try {
                const [schedData, posData, typesData, empData] = await Promise.all([
                    scheduleApi.getAll(),
                    positionsApi.getAll(),
                    shiftTypesApi.getAll(),
                    isAdmin ? employeesApi.getAll() : Promise.resolve([]),
                ]);

                if (!cancelled) {
                    setRawAssignments(Array.isArray(schedData) ? schedData : []);
                    setPositions(Array.isArray(posData) ? posData : []);
                    setShiftTypes(Array.isArray(typesData) ? typesData : []);
                    if (isAdmin) {
                        setEmployees(Array.isArray(empData) ? empData : []);
                    }
                }
            } catch (error) {
                console.error('Помилка завантаження даних розкладу:', error);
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
    }, [isAdmin]);

    const positionColorMap = useMemo(() => buildPositionColorMap(positions), [positions]);

    const shiftTypeMap = useMemo(() => {
        const map = {};
        shiftTypes.forEach((st) => {
            map[st.id] = st;
        });
        return map;
    }, [shiftTypes]);

    const enrichedEvents = useMemo(() => {
        return rawAssignments.map((shift) => {
            const isUnassigned = shift.status === 'Unassigned' || !shift.employeeId;
            const stInfo = shiftTypeMap[shift.shiftTypeId];
            return {
                id: String(shift.id),
                title: isUnassigned ? 'Непризначено' : shift.employeeFullName,
                start: shift.date,
                allDay: true,
                extendedProps: {
                    shiftType: shift.shiftTypeName,
                    shiftTypeShortCode: shift.shiftTypeShortCode,
                    isUnassigned,
                    employeeId: shift.employeeId ?? '',
                    shiftTypeId: shift.shiftTypeId,
                    rawDate: shift.date,
                    positionId: stInfo?.positionId ?? null,
                    positionName: stInfo?.positionName ?? '',
                },
            };
        });
    }, [rawAssignments, shiftTypeMap]);

    const filteredEvents = useMemo(() => {
        if (selectedPositionId === 'all') return enrichedEvents;
        return enrichedEvents.filter(
            (ev) => ev.extendedProps.positionId === Number(selectedPositionId)
        );
    }, [enrichedEvents, selectedPositionId]);

    const positionCounts = useMemo(() => {
        const counts = { all: enrichedEvents.length };
        positions.forEach((p) => {
            counts[p.id] = 0;
        });
        enrichedEvents.forEach((ev) => {
            const pid = ev.extendedProps.positionId;
            if (pid != null && counts[pid] !== undefined) counts[pid] += 1;
        });
        return counts;
    }, [enrichedEvents, positions]);

    const selectedPosition = useMemo(() => {
        if (selectedPositionId === 'all') return null;
        return positions.find((p) => p.id === Number(selectedPositionId)) || null;
    }, [positions, selectedPositionId]);

    const generateSchedule = async (startDate, endDate, rebuild = false) => {
        setGenerating(true);
        try {
            const res = await scheduleApi.generate({
                startDate,
                endDate,
                positionId: selectedPosition ? selectedPosition.id : null,
                rebuild,
            });
            await refreshAllData();
            return res;
        } finally {
            setGenerating(false);
        }
    };

    const validateSchedule = async (startDate, endDate) => {
        setValidating(true);
        try {
            return await scheduleApi.validate({
                startDate,
                endDate,
                positionId: selectedPosition ? selectedPosition.id : undefined,
            });
        } finally {
            setValidating(false);
        }
    };

    const clearScheduleRange = async (startDate, endDate, includeManual) => {
        setClearingRange(true);
        try {
            const res = await scheduleApi.clearRange({
                startDate,
                endDate,
                positionId: selectedPosition ? selectedPosition.id : undefined,
                includeManual,
            });
            await refreshAllData();
            return res;
        } finally {
            setClearingRange(false);
        }
    };

    const saveShiftAssignment = async (editingId, formData) => {
        setSaving(true);
        try {
            const payload = {
                date: formData.date,
                employeeId: formData.employeeId ? Number(formData.employeeId) : null,
                shiftTypeId: Number(formData.shiftTypeId),
            };
            const res = editingId
                ? await scheduleApi.update(editingId, payload)
                : await scheduleApi.assign(payload);
            await refreshAllData();
            return res;
        } finally {
            setSaving(false);
        }
    };

    const moveShiftAssignment = async (id, newDate, employeeId, shiftTypeId) => {
        const res = await scheduleApi.update(id, {
            date: newDate,
            employeeId: employeeId ? Number(employeeId) : null,
            shiftTypeId: Number(shiftTypeId),
        });
        await refreshAllData();
        return res;
    };

    const deleteShiftAssignment = async (id) => {
        setSaving(true);
        try {
            await scheduleApi.remove(id);
            await refreshAllData();
        } finally {
            setSaving(false);
        }
    };

    return {
        positions,
        employees,
        shiftTypes,
        positionColorMap,
        filteredEvents,
        positionCounts,
        selectedPositionId,
        setSelectedPositionId,
        selectedPosition,
        loading,
        generating,
        validating,
        clearingRange,
        saving,
        generateSchedule,
        validateSchedule,
        clearScheduleRange,
        saveShiftAssignment,
        moveShiftAssignment,
        deleteShiftAssignment,
    };
}
