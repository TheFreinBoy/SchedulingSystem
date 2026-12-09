import { httpClient } from '../../../api/httpClient';

export const positionsApi = {
    getAll: () => httpClient.get('/Positions'),
    create: (payload) => httpClient.post('/Positions', payload),
    update: (id, payload) => httpClient.put(`/Positions/${id}`, payload),
    remove: (id) => httpClient.delete(`/Positions/${id}`),
};
