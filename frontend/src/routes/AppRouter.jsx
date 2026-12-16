import { Box, Typography } from '@mui/material';
import { Routes, Route, Navigate } from 'react-router-dom';
import AuthLayout from '../layouts/AuthLayout';
import MainLayout from '../layouts/MainLayout';
import ProtectedRoute from './ProtectedRoute';
import { useAuth, USER_ROLES } from '../features/auth/context/AuthContext';
import LoginPage from '../features/auth/LoginPage';
import ChangePasswordPage from '../features/auth/ChangePasswordPage';
import SchedulePage from '../features/schedule/SchedulePage';
import EmployeesPage from '../features/employees/EmployeesPage';
import ShiftTypesPage from '../features/shiftTypes/ShiftTypesPage';
import PositionsPage from '../features/positions/PositionsPage';
import AvailabilitiesPage from '../features/availabilities/AvailabilitiesPage';

function HomeOverview() {
    const { isAdmin } = useAuth();

    return (
        <Box sx={{ textAlign: 'center', mt: 10 }}>
            <Typography variant="h4" gutterBottom>
                Головна панель
            </Typography>
            <Typography color="text.secondary">
                Відкрийте меню зліва зверху, щоб перейти до графіків{isAdmin ? ' або працівників' : ''}
            </Typography>
        </Box>
    );
}

export default function AppRouter() {
    return (
        <Routes>
            <Route element={<AuthLayout />}>
                <Route path="/login" element={<LoginPage />} />
            </Route>

            <Route element={<ProtectedRoute />}>
                <Route element={<AuthLayout />}>
                    <Route path="/change-password" element={<ChangePasswordPage />} />
                </Route>

                <Route element={<MainLayout />}>
                    <Route path="/" element={<HomeOverview />} />
                    <Route path="/schedule" element={<SchedulePage />} />
                    <Route path="/availabilities" element={<AvailabilitiesPage />} />

                    <Route element={<ProtectedRoute allowedRoles={[USER_ROLES.ADMIN]} />}>
                        <Route path="/employees" element={<EmployeesPage />} />
                        <Route path="/shift-types" element={<ShiftTypesPage />} />
                        <Route path="/positions" element={<PositionsPage />} />
                    </Route>

                    <Route path="*" element={<Navigate to="/schedule" replace />} />
                </Route>
            </Route>
        </Routes>
    );
}
