import { httpClient } from '../../../api/httpClient';

export const availabilitiesApi = {
    getAll: (employeeId) =>
        httpClient.get('/EmployeeAvailabilities', {
            params: employeeId ? { employeeId } : undefined,
        }),
    getAbsenceTypes: () => httpClient.get('/AbsenceTypes'),
    create: (payload) => httpClient.post('/EmployeeAvailabilities', payload),
    update: (id, payload) => httpClient.put(`/EmployeeAvailabilities/${id}`, payload),
    remove: (id) => httpClient.delete(`/EmployeeAvailabilities/${id}`),
};
