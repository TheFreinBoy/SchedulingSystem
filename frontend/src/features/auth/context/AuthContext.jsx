/* eslint-disable react-refresh/only-export-components */
import { createContext, useContext, useState, useMemo, useCallback, useEffect } from 'react';
import { tokenStorage } from '../../../api/tokenStorage';
import { authApi } from '../api/authApi';

const AuthContext = createContext(null);

export const USER_ROLES = {
    ADMIN: 'Admin',
    EMPLOYEE: 'Employee',
};

export const ROLE_LABELS = {
    [USER_ROLES.ADMIN]: 'Адміністратор',
    [USER_ROLES.EMPLOYEE]: 'Працівник',
};

export function AuthProvider({ children }) {
    const [user, setUser] = useState(null);
    const [initializing, setInitializing] = useState(() => Boolean(tokenStorage.get()));
    const [loadError, setLoadError] = useState('');

    const logout = useCallback(() => {
        tokenStorage.clear();
        setUser(null);
    }, []);

    const applySession = useCallback((session) => {
        tokenStorage.set(session.token);
        setUser(session.user);
    }, []);

    const login = useCallback(
        async (email, password) => applySession(await authApi.login({ email, password })),
        [applySession]
    );

    const changePassword = useCallback(
        async (currentPassword, newPassword) =>
            applySession(await authApi.changePassword({ currentPassword, newPassword })),
        [applySession]
    );

    // Після перезавантаження сторінки профіль відновлюється за збереженим токеном.
    useEffect(() => {
        if (!tokenStorage.get()) return undefined;
        let cancelled = false;

        authApi
            .getProfile()
            .then((profile) => {
                if (!cancelled) setUser(profile);
            })
            .catch((error) => {
                // 401 вже обробив httpClient. Інша помилка не означає, що сеанс завершено.
                if (!cancelled && error.status !== 401) setLoadError(error.message);
            })
            .finally(() => {
                if (!cancelled) setInitializing(false);
            });

        return () => {
            cancelled = true;
        };
    }, []);

    // Токен прострочено, доступ закрито або вихід виконано в іншій вкладці.
    useEffect(() => {
        const handleStorage = () => {
            if (!tokenStorage.get()) setUser(null);
        };
        window.addEventListener('auth:unauthorized', logout);
        window.addEventListener('storage', handleStorage);
        return () => {
            window.removeEventListener('auth:unauthorized', logout);
            window.removeEventListener('storage', handleStorage);
        };
    }, [logout]);

    const value = useMemo(
        () => ({
            user,
            isAdmin: user?.role === USER_ROLES.ADMIN,
            isAuthenticated: Boolean(user),
            initializing,
            loadError,
            login,
            logout,
            changePassword,
        }),
        [user, initializing, loadError, login, logout, changePassword]
    );

    return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
    const context = useContext(AuthContext);
    if (!context) {
        throw new Error('useAuth має використовуватися всередині AuthProvider');
    }
    return context;
}
