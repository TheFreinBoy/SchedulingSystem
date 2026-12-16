import { httpClient } from '../../../api/httpClient';

export const employeesApi = {
    getAll: () => httpClient.get('/Employees'),
    create: (payload) => httpClient.post('/Employees', payload),
    update: (id, payload) => httpClient.put(`/Employees/${id}`, payload),
    remove: (id) => httpClient.delete(`/Employees/${id}`),
    grantAccess: (id) => httpClient.post(`/Employees/${id}/Account`),
    revokeAccess: (id) => httpClient.delete(`/Employees/${id}/Account`),
};
