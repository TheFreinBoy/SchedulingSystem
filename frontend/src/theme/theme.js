import { createTheme } from '@mui/material';
import { condensedFont } from './uiStyles';

const headingText = { fontFamily: condensedFont, fontWeight: 700, lineHeight: 1.15 };

/**
 * Кольори компонентів задають змінні з index.css, тому тут лише палітра самого MUI.
 * Вона має збігатися з --ground, --surface, --ink, --muted, --accent і --danger.
 */
export const appTheme = createTheme({
    cssVariables: { colorSchemeSelector: 'data-theme' },
    colorSchemes: {
        light: {
            palette: {
                background: { default: '#F1F0EB', paper: '#FBFAF7' },
                primary: { main: '#476B12', contrastText: '#FFFFFF' },
                error: { main: '#AD3623' },
                text: { primary: '#262624', secondary: '#62615A' },
            },
        },
        dark: {
            palette: {
                background: { default: '#191918', paper: '#222220' },
                primary: { main: '#B9DC6E', contrastText: '#191918' },
                error: { main: '#EE9583' },
                text: { primary: '#E6E4DC', secondary: '#A9A79E' },
            },
        },
    },
    shape: { borderRadius: 4 },
    typography: {
        fontFamily: '"Fira Sans", sans-serif',
        h1: headingText,
        h2: headingText,
        h3: headingText,
        h4: { ...headingText, fontSize: '2.2rem' },
        h5: { ...headingText, fontSize: '1.7rem' },
        h6: { ...headingText, fontSize: '1.25rem' },
        button: { fontWeight: 600, textTransform: 'none', fontSize: '0.92rem', lineHeight: 1.5 },
        body1: { fontSize: '0.95rem' },
        body2: { fontSize: '0.875rem' },
    },
    components: {
        MuiPaper: {
            styleOverrides: {
                root: { backgroundImage: 'none', border: '1px solid var(--line)' },
            },
        },
        MuiButton: {
            styleOverrides: {
                root: { transition: 'background-position .28s ease-out, color .2s, transform .1s', '&:active': { transform: 'translateY(2px)' } },
                startIcon: { marginRight: 6 },
            },
        },
        MuiDialog: {
            styleOverrides: {
                paper: { '.MuiDialog-root &': { animation: 'slam .28s ease-out backwards' } },
            },
        },
        MuiDialogTitle: {
            styleOverrides: {
                root: {
                    '&.MuiDialogTitle-root': {
                        padding: '20px 24px 8px',
                        fontFamily: condensedFont,
                        fontWeight: 700,
                        fontSize: '1.55rem',
                        lineHeight: 1.2,
                    },
                },
            },
        },
        MuiDialogContent: {
            styleOverrides: { root: { '.MuiDialogTitle-root + &': { paddingTop: '12px !important' } } },
        },
        MuiBackdrop: {
            styleOverrides: {
                root: {
                    '.MuiDialog-root &, .MuiDrawer-root &': { backgroundColor: 'rgba(20, 20, 19, .5)' },
                },
            },
        },
    },
});
