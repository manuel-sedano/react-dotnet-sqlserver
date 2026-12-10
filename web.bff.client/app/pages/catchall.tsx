import ErrorTwoToneIcon from '@mui/icons-material/ErrorTwoTone';
import { Grid, Typography } from '@mui/material';

export default function CatchAll() {
    return (<Grid container flexGrow={1}>
        <Grid size={12} alignSelf="center" textAlign="center">
            <ErrorTwoToneIcon color="warning" style={{ fontSize: 160 }} />
            <Typography variant='h6'>La página que busca no existe.</Typography>
        </Grid>
    </Grid>);
}