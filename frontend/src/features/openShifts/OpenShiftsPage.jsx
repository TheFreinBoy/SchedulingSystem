import { useAuth } from '../auth/context/AuthContext';
import AdminOpenShiftRequests from './AdminOpenShiftRequests';
import EmployeeOpenShifts from './EmployeeOpenShifts';

export default function OpenShiftsPage() {
    const { isAdmin } = useAuth();
    return isAdmin ? <AdminOpenShiftRequests /> : <EmployeeOpenShifts />;
}
