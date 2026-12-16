import { useState } from 'react';
import { IconButton, InputAdornment, TextField } from '@mui/material';
import VisibilityRoundedIcon from '@mui/icons-material/VisibilityRounded';
import VisibilityOffRoundedIcon from '@mui/icons-material/VisibilityOffRounded';
import { inputSx } from '../../../theme/uiStyles';

export default function PasswordField(props) {
    const [visible, setVisible] = useState(false);

    return (
        <TextField
            type={visible ? 'text' : 'password'}
            fullWidth
            required
            slotProps={{
                htmlInput: { maxLength: 128 },
                input: {
                    endAdornment: (
                        <InputAdornment position="end">
                            <IconButton
                                edge="end"
                                onClick={() => setVisible((prev) => !prev)}
                                aria-label={visible ? 'Сховати пароль' : 'Показати пароль'}
                                sx={{ color: 'var(--muted)' }}
                            >
                                {visible ? <VisibilityOffRoundedIcon /> : <VisibilityRoundedIcon />}
                            </IconButton>
                        </InputAdornment>
                    ),
                },
            }}
            sx={inputSx}
            {...props}
        />
    );
}
