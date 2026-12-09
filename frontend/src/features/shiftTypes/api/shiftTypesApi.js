import { httpClient } from '../../../api/httpClient';

export const shiftTypesApi = {
    getAll: () => httpClient.get('/ShiftTypes'),
    create: (payload) => httpClient.post('/ShiftTypes', payload),
    update: (id, payload) => httpClient.put(`/ShiftTypes/${id}`, payload),
    remove: (id) => httpClient.delete(`/ShiftTypes/${id}`),
};
