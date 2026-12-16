import { httpClient } from '../../../api/httpClient';

export const myScheduleApi = {
    get: () => httpClient.get('/MySchedule'),
};
