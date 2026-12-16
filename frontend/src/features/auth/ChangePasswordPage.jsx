import { useState } from 'react';
import { Button } from '@mui/material';
import { useNavigate } from 'react-router-dom';
import { useAuth } from './context/AuthContext';
import AuthForm from './components/AuthForm';
import PasswordField from './components/PasswordField';

export default function ChangePasswordPage() {
    const { user, changePassword, logout } = useAuth();
    const navigate = useNavigate();
    const [isForced] = useState(user.mustChangePassword);
    const [currentPassword, setCurrentPassword] = useState('');
    const [newPassword, setNewPassword] = useState('');
    const [repeatPassword, setRepeatPassword] = useState('');

    const handleSubmit = async () => {
        if (newPassword !== repeatPassword) {
            throw new Error('Нові паролі не збігаються.');
        }
        await changePassword(currentPassword, newPassword);
        navigate('/', { replace: true });
    };

    return (
        <AuthForm
            title={isForced ? 'Створіть свій пароль' : 'Зміна пароля'}
            subtitle={
                isForced
                    ? 'Ви увійшли з тимчасовим паролем. Щоб продовжити, задайте власний'
                    : 'Після зміни пароля сеанси на інших пристроях завершаться'
            }
            submitText="Зберегти пароль"
            onSubmit={handleSubmit}
            footer={
                <Button onClick={isForced ? logout : () => navigate(-1)} sx={{ color: 'var(--muted)' }}>
                    {isForced ? 'Вийти' : 'Скасувати'}
                </Button>
            }
        >
            <PasswordField
                label={isForced ? 'Тимчасовий пароль' : 'Поточний пароль'}
                autoComplete="current-password"
                autoFocus
                value={currentPassword}
                onChange={(e) => setCurrentPassword(e.target.value)}
            />
            <PasswordField
                label="Новий пароль"
                helperText="Щонайменше 8 символів"
                autoComplete="new-password"
                value={newPassword}
                onChange={(e) => setNewPassword(e.target.value)}
            />
            <PasswordField
                label="Повторіть новий пароль"
                autoComplete="new-password"
                value={repeatPassword}
                onChange={(e) => setRepeatPassword(e.target.value)}
            />
        </AuthForm>
    );
}
