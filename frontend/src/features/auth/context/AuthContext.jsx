/* eslint-disable react-refresh/only-export-components */
import { createContext, useContext, useState, useMemo, useCallback } from 'react';

const AuthContext = createContext(null);

export const USER_ROLES = {
    ADMIN: 'Admin',
    EMPLOYEE: 'Employee',
};

export function AuthProvider({ children }) {
    const [role, setRole] = useState(() => {
        return localStorage.getItem('dev_role') || USER_ROLES.ADMIN;
    });

    const switchRole = useCallback((newRole) => {
        setRole(newRole);
        localStorage.setItem('dev_role', newRole);
    }, []);

    const value = useMemo(
        () => ({
            user: null,
            role,
            isAdmin: role === USER_ROLES.ADMIN,
            isAuthenticated: true,
            switchRole,
        }),
        [role, switchRole]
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
