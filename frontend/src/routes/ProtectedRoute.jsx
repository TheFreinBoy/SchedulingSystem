import { Box, Button, CircularProgress, Typography } from '@mui/material';
import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../features/auth/context/AuthContext';

const CHANGE_PASSWORD_PATH = '/change-password';

export default function ProtectedRoute({
    allowedRoles = null,
    redirectTo = '/schedule',
}) {
    const { user, isAuthenticated, initializing, loadError } = useAuth();
    const location = useLocation();

    if (initializing) {
        return (
            <Box sx={{ display: 'flex', justifyContent: 'center', mt: 10 }}>
                <CircularProgress color="primary" />
            </Box>
        );
    }

    if (!isAuthenticated && loadError) {
        return (
            <Box sx={{ textAlign: 'center', mt: 10, color: 'text.primary' }}>
                <Typography gutterBottom>Не вдалося зв’язатися із сервером.</Typography>
                <Button onClick={() => window.location.reload()}>Спробувати ще раз</Button>
            </Box>
        );
    }

    if (!isAuthenticated) {
        return <Navigate to="/login" state={{ from: location.pathname }} replace />;
    }

    if (user.mustChangePassword && location.pathname !== CHANGE_PASSWORD_PATH) {
        return <Navigate to={CHANGE_PASSWORD_PATH} replace />;
    }

    if (allowedRoles && !allowedRoles.includes(user.role)) {
        return <Navigate to={redirectTo} replace />;
    }

    return <Outlet />;
}
