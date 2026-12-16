import { POSITION_PALETTE } from '../../theme/uiStyles';
import Tag from './Tag';

export default function PositionBadge({ name, palette }) {
    return <Tag palette={palette ?? POSITION_PALETTE[0]}>{name}</Tag>;
}
