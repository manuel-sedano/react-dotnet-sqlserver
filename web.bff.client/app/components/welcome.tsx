import { Box, Grid, Typography, useTheme } from "@mui/material";
import { ReactSVG } from "react-svg";

export default function Welcome() {
    const theme = useTheme();

    const isDarkMode = theme.palette.mode === 'dark';

    return (<Grid container>
        <Grid size={12}>
            <Typography variant="h6" sx={{fontWeight: 'bold'}} component="h1" gutterBottom>
                Bienvenido a la aplicación!
            </Typography>
        </Grid>
        <Grid size={12}>
            <Typography variant="caption" sx={{mb: 1}}>Powered by:</Typography>
        </Grid>
        <Grid size={12}>
            <Box sx={{ display: 'flex', mt: 2, gap: 2 }}>
                <ReactSVG src={!isDarkMode ? "/logo-light.svg" : "/logo-dark.svg"} style={{ width: 220 }} />
                <ReactSVG src="/mui.svg" style={{ width: 42}} />
            </Box>
        </Grid>
    </Grid>);
}