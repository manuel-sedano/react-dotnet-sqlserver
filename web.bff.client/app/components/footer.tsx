import { AppBar, Box, Container, Toolbar, Typography } from "@mui/material";
import { Grid } from "@mui/material";
import { grey } from '@mui/material/colors';

export default function Footer() {
    return (
        <Box
            sx={{
                width: "100%",
                height: "auto",
                backgroundColor: grey[700],
                color: grey[50],
                py: 1,
                position: "fixed",
                bottom: 0
            }}
        >
            <Container maxWidth="lg">
                <Grid container direction="column" alignItems="center">
                    <Grid size={12}>
                        <Typography variant="subtitle1">
                            {`${new Date().getFullYear()} | YPF`}
                        </Typography>
                    </Grid>
                </Grid>
            </Container>
        </Box>
    );
}