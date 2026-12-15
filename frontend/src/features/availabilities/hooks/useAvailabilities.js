import { useState, useEffect, useCallback, useMemo } from 'react';
import { availabilitiesApi } from '../api/availabilitiesApi';
import { employeesApi } from '../../employees/api/employeesApi';
import { positionsApi } from '../../positions/api/positionsApi';
import { buildPositionColorMap } from '../../../theme/uiStyles';

export function useAvailabilities() {
    const [availabilities, setAvailabilities] = useState([]);
    const [employees, setEmployees] = useState([]);
    const [positions, setPositions] = useState([]);
    const [absenceTypes, setAbsenceTypes] = useState([]);
    const [selectedEmployeeFilter, setSelectedEmployeeFilter] = useState('all');
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);

    const refreshData = useCallback(async () => {
        const [availData, empData, posData] = await Promise.all([
            availabilitiesApi.getAll(),
            employeesApi.getAll(),
            positionsApi.getAll(),
        ]);
        setAvailabilities(Array.isArray(availData) ? availData : []);
        setEmployees(Array.isArray(empData) ? empData : []);
        setPositions(Array.isArray(posData) ? posData : []);
    }, []);

    useEffect(() => {
        let cancelled = false;

        async function loadInitial() {
            try {
                const [availData, empData, posData, typeData] = await Promise.all([
                    availabilitiesApi.getAll(),
                    employeesApi.getAll(),
                    positionsApi.getAll(),
                    availabilitiesApi.getAbsenceTypes(),
                ]);
                if (!cancelled) {
                    setAvailabilities(Array.isArray(availData) ? availData : []);
                    setEmployees(Array.isArray(empData) ? empData : []);
                    setPositions(Array.isArray(posData) ? posData : []);
                    setAbsenceTypes(Array.isArray(typeData) ? typeData : []);
                }
            } catch (error) {
                console.error('Помилка завантаження доступності:', error);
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
