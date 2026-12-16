import { Routes, Route, Navigate } from 'react-router-dom';
import AuthLayout from '../layouts/AuthLayout';
import MainLayout from '../layouts/MainLayout';
import ProtectedRoute from './ProtectedRoute';
import { useAuth, USER_ROLES } from '../features/auth/context/AuthContext';
import LoginPage from '../features/auth/LoginPage';
import ChangePasswordPage from '../features/auth/ChangePasswordPage';
import MySchedulePage from '../features/mySchedule/MySchedulePage';
import OpenShiftsPage from '../features/openShifts/OpenShiftsPage';
import SchedulePage from '../features/schedule/SchedulePage';
import EmployeesPage from '../features/employees/EmployeesPage';
import ShiftTypesPage from '../features/shiftTypes/ShiftTypesPage';
import PositionsPage from '../features/positions/PositionsPage';
import AvailabilitiesPage from '../features/availabilities/AvailabilitiesPage';

/** Працівника насамперед цікавлять його зміни, адміністратора — загальний графік. */
function HomePage() {
    const { isAdmin } = useAuth();
    return isAdmin ? <Navigate to="/schedule" replace /> : <MySchedulePage />;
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
                    <Route path="/" element={<HomePage />} />
                    <Route path="/schedule" element={<SchedulePage />} />
                    <Route path="/open-shifts" element={<OpenShiftsPage />} />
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
