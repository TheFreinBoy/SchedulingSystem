import { httpClient } from '../../../api/httpClient';

export const authApi = {
    login: (payload) => httpClient.post('/Auth/Login', payload),
    getProfile: () => httpClient.get('/Auth/Me'),
    changePassword: (payload) => httpClient.post('/Auth/ChangePassword', payload),
};
