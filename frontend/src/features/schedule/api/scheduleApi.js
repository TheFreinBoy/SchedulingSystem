import { httpClient } from '../../../api/httpClient';

export const scheduleApi = {
    getAll: (params) => httpClient.get('/ShiftAssignments', { params }),
    validate: ({ startDate, endDate, positionId }) =>
        httpClient.get('/ShiftAssignments/Validate', {
            params: { startDate, endDate, positionId },
        }),
    assign: (payload) => httpClient.post('/ShiftAssignments/Assign', payload),
    update: (id, payload) => httpClient.put(`/ShiftAssignments/${id}`, payload),
    remove: (id) => httpClient.delete(`/ShiftAssignments/${id}`),
    clearRange: ({ startDate, endDate, positionId, includeManual }) =>
        httpClient.delete('/ShiftAssignments/Range', {
            params: { startDate, endDate, positionId, includeManual },
        }),
    generate: (payload) => httpClient.post('/ShiftAssignments/Generate', payload),
    getPublished: (params) => httpClient.get('/PublishedSchedule', { params }),
    getPublicationStatus: (params) => httpClient.get('/PublishedSchedule/Status', { params }),
    publish: (payload) => httpClient.post('/PublishedSchedule', payload),
};
