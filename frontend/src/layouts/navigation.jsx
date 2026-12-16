import CalendarMonthRoundedIcon from '@mui/icons-material/CalendarMonthRounded';
import PeopleAltRoundedIcon from '@mui/icons-material/PeopleAltRounded';
import BadgeRoundedIcon from '@mui/icons-material/BadgeRounded';
import EventBusyRoundedIcon from '@mui/icons-material/EventBusyRounded';
import AddTaskRoundedIcon from '@mui/icons-material/AddTaskRounded';
import HomeRoundedIcon from '@mui/icons-material/HomeRounded';
import ViewTimelineRoundedIcon from '@mui/icons-material/ViewTimelineRounded';
import { USER_ROLES } from '../features/auth/context/AuthContext';

const NAVIGATION_ITEMS = [
    { text: 'Мої зміни', path: '/', icon: <HomeRoundedIcon />, roles: [USER_ROLES.EMPLOYEE] },
    { text: 'Графіки', path: '/schedule', icon: <CalendarMonthRoundedIcon /> },
    { text: 'Відкриті зміни', path: '/open-shifts', icon: <AddTaskRoundedIcon /> },
    { text: 'Працівники', path: '/employees', icon: <PeopleAltRoundedIcon />, roles: [USER_ROLES.ADMIN] },
    { text: 'Типи змін', path: '/shift-types', icon: <ViewTimelineRoundedIcon />, roles: [USER_ROLES.ADMIN] },
    { text: 'Посади', path: '/positions', icon: <BadgeRoundedIcon />, roles: [USER_ROLES.ADMIN] },
    { text: 'Відсутність', path: '/availabilities', icon: <EventBusyRoundedIcon /> },
];

export const getNavigationItems = (role) =>
    NAVIGATION_ITEMS.filter((item) => !item.roles || item.roles.includes(role));
