import { httpClient } from '../../../api/httpClient';

export const notificationsApi = {
    getFeed: () => httpClient.get('/Notifications'),
    markRead: (upToId) => httpClient.post('/Notifications/Read', { upToId }),
};
