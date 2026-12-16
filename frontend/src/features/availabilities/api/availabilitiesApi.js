import { httpClient } from '../../../api/httpClient';

export const availabilitiesApi = {
    getAll: (employeeId) =>
        httpClient.get('/EmployeeAvailabilities', {
            params: employeeId ? { employeeId } : undefined,
        }),
    getAbsenceTypes: () => httpClient.get('/AbsenceTypes'),
    create: (payload) => httpClient.post('/EmployeeAvailabilities', payload),
    update: (id, payload) => httpClient.put(`/EmployeeAvailabilities/${id}`, payload),
    getImpact: (id) => httpClient.get(`/EmployeeAvailabilities/${id}/Impact`),
    review: (id, payload) => httpClient.post(`/EmployeeAvailabilities/${id}/Review`, payload),
    remove: (id) => httpClient.delete(`/EmployeeAvailabilities/${id}`),
};
