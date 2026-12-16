import { httpClient } from '../../../api/httpClient';

export const openShiftsApi = {
    getAvailable: () => httpClient.get('/OpenShifts'),
    take: (slot) => httpClient.post('/OpenShifts/Take', slot),
    cancelRequest: (id) => httpClient.delete(`/OpenShifts/Requests/${id}`),
    getRequests: () => httpClient.get('/OpenShifts/Requests'),
    review: (id, payload) => httpClient.post(`/OpenShifts/Requests/${id}/Review`, payload),
};
