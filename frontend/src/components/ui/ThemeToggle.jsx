import { flushSync } from 'react-dom';
import { IconButton, useColorScheme } from '@mui/material';
import DarkModeRoundedIcon from '@mui/icons-material/DarkModeRounded';
import LightModeRoundedIcon from '@mui/icons-material/LightModeRounded';

const reducesMotion = () => window.matchMedia('(prefers-reduced-motion: reduce)').matches;

export default function ThemeToggle() {
    const { mode, systemMode, setMode } = useColorScheme();
    const isDark = (mode === 'system' ? systemMode : mode) === 'dark';

    const handleToggle = () => {
        const next = isDark ? 'light' : 'dark';
        const root = document.documentElement;
        const apply = () => {
            flushSync(() => setMode(next));
            // Знімок для переходу робиться одразу, тому атрибут не може чекати на ефект MUI.
            root.setAttribute('data-theme', next);
        };

        if (!document.startViewTransition || reducesMotion()) {
            apply();
            return;
        }

        root.classList.add('theme-switch');

        const transition = document.startViewTransition(apply);
        // Браузер може пропустити анімацію (наприклад, у фоновій вкладці), але тему вже змінено.
        transition.ready.catch(() => {});
        transition.finished.finally(() => root.classList.remove('theme-switch'));
    };

    return (
        <IconButton
            onClick={handleToggle}
            aria-label={isDark ? 'Увімкнути денну тему' : 'Увімкнути нічну тему'}
            sx={{ color: 'inherit', '& svg': { transition: 'transform .4s' }, '&:hover svg': { transform: 'rotate(30deg)' } }}
        >
            {isDark ? <LightModeRoundedIcon /> : <DarkModeRoundedIcon />}
        </IconButton>
    );
}
