import { useState, useEffect, useCallback, useMemo } from 'react';
import { availabilitiesApi } from '../api/availabilitiesApi';
import { employeesApi } from '../../employees/api/employeesApi';
import { positionsApi } from '../../positions/api/positionsApi';
import { buildPositionColorMap } from '../../../theme/uiStyles';

/** Список працівників потрібен лише адміністратору: працівник отримує від API тільки власні записи. */
async function loadAvailabilityData(isAdmin) {
    const [items, positionList, employeeList] = await Promise.all([
        availabilitiesApi.getAll(),
        positionsApi.getAll(),
        isAdmin ? employeesApi.getAll() : Promise.resolve([]),
    ]);
    return { items, positionList, employeeList };
}

export function useAvailabilities(isAdmin) {
    const [availabilities, setAvailabilities] = useState([]);
    const [employees, setEmployees] = useState([]);
    const [positions, setPositions] = useState([]);
    const [absenceTypes, setAbsenceTypes] = useState([]);
    const [selectedEmployeeFilter, setSelectedEmployeeFilter] = useState('all');
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);

    const applyData = useCallback(({ items, positionList, employeeList }) => {
        setAvailabilities(items);
        setPositions(positionList);
        setEmployees(employeeList);
    }, []);

    const refreshData = useCallback(
        async () => applyData(await loadAvailabilityData(isAdmin)),
        [applyData, isAdmin]
    );

    useEffect(() => {
        let cancelled = false;

        Promise.all([loadAvailabilityData(isAdmin), availabilitiesApi.getAbsenceTypes()])
            .then(([data, typeList]) => {
                if (cancelled) return;
                applyData(data);
                setAbsenceTypes(typeList);
            })
            .catch((error) => console.error('Помилка завантаження доступності:', error))
            .finally(() => {
                if (!cancelled) setLoading(false);
            });

        return () => {
            cancelled = true;
        };
    }, [applyData, isAdmin]);

    const positionColorMap = useMemo(() => buildPositionColorMap(positions), [positions]);

    const employeePositionIdMap = useMemo(() => {
        const map = {};
        employees.forEach((emp) => {
            map[emp.id] = emp.positionId;
        });
        return map;
    }, [employees]);

    const filteredAvailabilities = useMemo(() => {
        if (selectedEmployeeFilter === 'all') return availabilities;
        return availabilities.filter((a) => a.employeeId === Number(selectedEmployeeFilter));
    }, [availabilities, selectedEmployeeFilter]);

    const saveAvailability = async (editingId, formData) => {
        setSaving(true);
        try {
            const payload = {
                employeeId: Number(formData.employeeId),
                startDate: formData.startDate,
                endDate: formData.endDate,
                absenceTypeId: Number(formData.absenceTypeId),
                comment: formData.comment.trim() || null,
            };

            const result = editingId
                ? await availabilitiesApi.update(editingId, payload)
                : await availabilitiesApi.create(payload);

            await refreshData();
            return result;
        } finally {
            setSaving(false);
        }
    };

    const deleteAvailability = async (id) => {
        setSaving(true);
        try {
            const result = await availabilitiesApi.remove(id);
            await refreshData();
            return result;
        } finally {
            setSaving(false);
        }
    };

    return {
        availabilities,
        filteredAvailabilities,
        employees,
        absenceTypes,
        positionColorMap,
        employeePositionIdMap,
        selectedEmployeeFilter,
        setSelectedEmployeeFilter,
        loading,
        saving,
        saveAvailability,
        deleteAvailability,
    };
}
