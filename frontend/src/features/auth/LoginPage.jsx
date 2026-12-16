import { useState } from 'react';
import { TextField } from '@mui/material';
import { Navigate, useLocation } from 'react-router-dom';
import { inputSx } from '../../theme/uiStyles';
import { useAuth } from './context/AuthContext';
import AuthForm from './components/AuthForm';
import PasswordField from './components/PasswordField';

export default function LoginPage() {
    const { isAuthenticated, login } = useAuth();
    const location = useLocation();
    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');

    if (isAuthenticated) {
        return <Navigate to={location.state?.from ?? '/'} replace />;
    }

    return (
        <AuthForm
            title="Вхід"
            subtitle="Доступ надає адміністратор: він видає тимчасовий пароль для першого входу"
            submitText="Увійти"
            onSubmit={() => login(email.trim(), password)}
        >
            <TextField
                label="Email"
                type="email"
                fullWidth
                required
                autoFocus
                autoComplete="username"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                sx={inputSx}
            />
            <PasswordField
                label="Пароль"
                autoComplete="current-password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
            />
        </AuthForm>
    );
}
