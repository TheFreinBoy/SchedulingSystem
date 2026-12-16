import { useState, useEffect, useCallback, useMemo, useRef } from 'react';
import { scheduleApi } from '../api/scheduleApi';
import { positionsApi } from '../../positions/api/positionsApi';
import { shiftTypesApi } from '../../shiftTypes/api/shiftTypesApi';
import { employeesApi } from '../../employees/api/employeesApi';
import { buildPositionColorMap } from '../../../theme/uiStyles';

const FRESH_HIGHLIGHT_MS = 1500;
const NO_IDS = new Set();

/** Адміністратор працює з чернеткою графіка, працівник бачить лише опубліковану версію. */
async function loadScheduleData(isAdmin) {
    if (!isAdmin) {
        const [assignments, positionList] = await Promise.all([scheduleApi.getPublished(), positionsApi.getAll()]);
        return { assignments, positionList, shiftTypeList: [], employeeList: [], status: null };
    }

    const [assignments, positionList, shiftTypeList, employeeList, status] = await Promise.all([
        scheduleApi.getAll(),
        positionsApi.getAll(),
        shiftTypesApi.getAll(),
        employeesApi.getAll(),
        scheduleApi.getPublicationStatus(),
    ]);
    return { assignments, positionList, shiftTypeList, employeeList, status };
}

export function useSchedule(isAdmin, ownEmployeeId = null) {
    const [rawAssignments, setRawAssignments] = useState([]);
    // Зміни, яких не було до останнього оновлення: календар показує їх появу.
    const [freshIds, setFreshIds] = useState(NO_IDS);
    const knownIdsRef = useRef(NO_IDS);
    const [positions, setPositions] = useState([]);
    const [employees, setEmployees] = useState([]);
    const [shiftTypes, setShiftTypes] = useState([]);
    const [publicationStatus, setPublicationStatus] = useState(null);
    const [loading, setLoading] = useState(true);

    const [selectedPositionId, setSelectedPositionId] = useState('all');

    const [generating, setGenerating] = useState(false);
    const [validating, setValidating] = useState(false);
    const [clearingRange, setClearingRange] = useState(false);
    const [publishing, setPublishing] = useState(false);
    const [saving, setSaving] = useState(false);

    const applyData = useCallback(({ assignments, positionList, shiftTypeList, employeeList, status }) => {
        const ids = assignments.map((shift) => String(shift.id));
        setFreshIds(new Set(ids.filter((id) => !knownIdsRef.current.has(id))));
        knownIdsRef.current = new Set(ids);
        setRawAssignments(assignments);
        setPositions(positionList);
        setShiftTypes(shiftTypeList);
        setEmployees(employeeList);
        setPublicationStatus(status);
    }, []);

    const refreshAllData = useCallback(
        async () => applyData(await loadScheduleData(isAdmin)),
        [applyData, isAdmin]
    );

    useEffect(() => {
        let cancelled = false;

        loadScheduleData(isAdmin)
            .then((data) => {
                if (!cancelled) applyData(data);
            })
            .catch((error) => console.error('Помилка завантаження даних розкладу:', error))
            .finally(() => {
                if (!cancelled) setLoading(false);
            });

        return () => {
            cancelled = true;
        };
    }, [applyData, isAdmin]);

    useEffect(() => {
        if (freshIds.size === 0) return undefined;
        const timer = setTimeout(() => setFreshIds(NO_IDS), FRESH_HIGHLIGHT_MS);
        return () => clearTimeout(timer);
    }, [freshIds]);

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
            const isUnassigned = !shift.employeeId;
            const stInfo = shiftTypeMap[shift.shiftTypeId];
            return {
                id: String(shift.id),
                title: isUnassigned ? 'Непризначено' : shift.employeeFullName,
                start: shift.date,
                allDay: true,
                extendedProps: {
                    shiftType: shift.shiftTypeName,
                    shiftTypeShortCode: shift.shiftTypeShortCode,
                    startTime: shift.startTime,
                    endTime: shift.endTime,
                    isUnassigned,
                    employeeId: shift.employeeId ?? '',
                    shiftTypeId: shift.shiftTypeId,
                    rawDate: shift.date,
                    positionId: shift.positionId ?? stInfo?.positionId ?? null,
                    positionName: shift.positionName ?? stInfo?.positionName ?? '',
                    isOwn: !isUnassigned && shift.employeeId === ownEmployeeId,
                },
            };
        });
    }, [rawAssignments, shiftTypeMap, ownEmployeeId]);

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

    const publishSchedule = async (startDate, endDate) => {
        setPublishing(true);
        try {
            const res = await scheduleApi.publish({
                startDate,
                endDate,
                positionId: selectedPosition ? selectedPosition.id : null,
            });
            await refreshAllData();
            return res;
        } finally {
            setPublishing(false);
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
        freshIds,
        positionCounts,
        selectedPositionId,
        setSelectedPositionId,
        selectedPosition,
        loading,
        generating,
        validating,
        clearingRange,
        publishing,
        publicationStatus,
        saving,
        generateSchedule,
        validateSchedule,
        clearScheduleRange,
        publishSchedule,
        saveShiftAssignment,
        moveShiftAssignment,
        deleteShiftAssignment,
    };
}
