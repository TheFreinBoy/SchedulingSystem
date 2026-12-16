import Tag from '../../../components/ui/Tag';
import { ABSENCE_STATUS_VIEW } from '../absenceStatuses';

export default function AbsenceStatusBadge({ status }) {
    const { label, color } = ABSENCE_STATUS_VIEW[status];

    return (
        <Tag color={color}>{label}</Tag>
    );
}
