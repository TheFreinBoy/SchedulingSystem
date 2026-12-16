import { useState, useEffect, useCallback, useMemo } from 'react';
import { employeesApi } from '../api/employeesApi';
import { positionsApi } from '../../positions/api/positionsApi';
import { buildPositionColorMap } from '../../../theme/uiStyles';
import { formatEmployeeFullName } from '../../../utils/formatters';

export function useEmployees() {
    const [employees, setEmployees] = useState([]);
    const [positions, setPositions] = useState([]);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);

    const [selectedPositionId, setSelectedPositionId] = useState('all');
    const [statusFilter, setStatusFilter] = useState('all');
    const [searchQuery, setSearchQuery] = useState('');

    const refreshData = useCallback(async () => {
        const [empData, posData] = await Promise.all([
            employeesApi.getAll(),
            positionsApi.getAll(),
        ]);
        setEmployees(Array.isArray(empData) ? empData : []);
        setPositions(Array.isArray(posData) ? posData : []);
    }, []);

    useEffect(() => {
        let cancelled = false;

        async function loadInitial() {
            try {
                const [empData, posData] = await Promise.all([
                    employeesApi.getAll(),
                    positionsApi.getAll(),
                ]);
                if (!cancelled) {
                    setEmployees(Array.isArray(empData) ? empData : []);
                    setPositions(Array.isArray(posData) ? posData : []);
                }
            } catch (error) {
                console.error('Помилка завантаження працівників:', error);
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

    const positionCounts = useMemo(() => {
        const counts = { all: employees.length };
        positions.forEach((p) => {
            counts[p.id] = 0;
        });
        employees.forEach((emp) => {
            if (emp.positionId != null && counts[emp.positionId] !== undefined) {
                counts[emp.positionId] += 1;
            }
        });
        return counts;
    }, [employees, positions]);

    const filteredEmployees = useMemo(() => {
        const normalizedSearch = searchQuery.trim().toLowerCase();

        return employees.filter((emp) => {
            if (selectedPositionId !== 'all' && emp.positionId !== Number(selectedPositionId)) {
                return false;
            }
            if (statusFilter === 'active' && emp.isActive === false) return false;
            if (statusFilter === 'archived' && emp.isActive !== false) return false;

            if (normalizedSearch) {
                const fullName = formatEmployeeFullName(emp).toLowerCase();
                const email = (emp.email || '').toLowerCase();
                if (!fullName.includes(normalizedSearch) && !email.includes(normalizedSearch)) {
                    return false;
                }
            }

            return true;
        });
    }, [employees, selectedPositionId, statusFilter, searchQuery]);

    const saveEmployee = async (editingId, formData) => {
        setSaving(true);
        try {
            const payload = {
                firstName: formData.firstName.trim(),
                lastName: formData.lastName.trim(),
                middleName: formData.middleName.trim() ? formData.middleName.trim() : null,
                email: formData.email.trim(),
                maxHoursPerWeek: Number(formData.maxHoursPerWeek),
                positionId: Number(formData.positionId),
                workDaysPattern: Number(formData.workDaysPattern),
                offDaysPattern: Number(formData.offDaysPattern),
                ...(editingId ? { isActive: Boolean(formData.isActive) } : {}),
            };

            if (editingId) {
                await employeesApi.update(editingId, payload);
            } else {
                await employeesApi.create(payload);
            }
            await refreshData();
        } finally {
            setSaving(false);
        }
    };

    const deleteEmployee = async (id) => {
        setSaving(true);
        try {
            const result = await employeesApi.remove(id);
            await refreshData();
            return result;
        } finally {
            setSaving(false);
        }
    };

    const changeAccess = async (request) => {
        setSaving(true);
        try {
            const result = await request();
            await refreshData();
            return result;
        } finally {
            setSaving(false);
        }
    };

    const grantAccess = (id) => changeAccess(() => employeesApi.grantAccess(id));
    const revokeAccess = (id) => changeAccess(() => employeesApi.revokeAccess(id));

    return {
        employees,
        filteredEmployees,
        positions,
        positionColorMap,
        positionCounts,
        selectedPositionId,
        setSelectedPositionId,
        statusFilter,
        setStatusFilter,
        searchQuery,
        setSearchQuery,
        loading,
        saving,
        saveEmployee,
        deleteEmployee,
        grantAccess,
        revokeAccess,
    };
}
