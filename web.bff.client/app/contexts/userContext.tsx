import { Box, Button, CircularProgress, Grid, Typography, useTheme } from '@mui/material';
import { createContext, useState, useEffect, type ReactNode } from 'react';

import ErrorTwoToneIcon from '@mui/icons-material/ErrorTwoTone';
import GppBadTwoToneIcon from '@mui/icons-material/GppBadTwoTone';
import { grey } from '@mui/material/colors';

export interface User {
    id: string;
    name: string;
    email: string;
    permissions: string[];
    roles: string[];
    hasPermission: (permission: string) => boolean;
}

enum Stats {
    Loading,
    Authenticated,
    Forbidden,
    Error
}

export const UserContext = createContext<{ user: User | null } | null>(null);

export default function UserProvider(props: { children: ReactNode }) {
    const [auth, setAuth] = useState(false);
    const [user, setUser] = useState<User | null>(null);
    const [error, setError] = useState<Stats>(Stats.Loading);

    const theme = useTheme();

    const isDarkMode = theme.palette.mode === 'dark';

    useEffect(() => {
        const timer = setInterval(() => {
            userChecker();
        }, 60000);
        return () => clearInterval(timer);
    }, []);

    useEffect(() => {
        userChecker();
    }, [auth]);

    const userChecker = () => {
        fetch("/.auth/me", { cache: "no-store" }).then((response) => {
            if (response.status === 401) {
                window.location.replace("/.auth/login");
                return Promise.reject(Stats.Loading);
            }
            if (response.status === 403) return Promise.reject(Stats.Forbidden);
            if (!response.ok) return Promise.reject(Stats.Error);
            return response.json();
        }).then((user: User) => {

            // Los permisos los entrega el servidor en /.auth/me; la UI solo los consulta.
            // La autorización real se aplica en el BFF y en la API de negocio.
            const permissions = new Set<string>(Array.isArray(user.permissions) ? user.permissions : []);
            user.hasPermission = (permission: string) => permissions.has(permission);

            setAuth(true);
            setUser(user);

        }).catch((error) => {
            setAuth(false);
            if (typeof error === "number") {
                setError(error);
                return;
            }
            setError(Stats.Error);
        });
    };

    if (auth) {
        return (<UserContext value={{ user }}>
            {props.children}
        </UserContext>);
    } else {
        switch (error) {
            case Stats.Forbidden:
                return (
                    <Box sx={{ textAlign: 'center', alignContent: 'center', height: '100vh', backgroundColor: isDarkMode ? grey[900] : grey[300] }}>
                        <GppBadTwoToneIcon color="error" sx={{ fontSize: 160 }} />
                        <Typography variant="h4" fontWeight="bold">{import.meta.env.VITE_APP_NAME}</Typography>
                        <Typography variant="h5">Acceso restringido</Typography>
                        <Typography variant="body1">No cuenta con permisos para utilizar la aplicación.</Typography>
                        <Typography variant="body1">Contacte al administrador, si considera que esto es un error.</Typography>

                    </Box>);
            case Stats.Error:
                return (
                    <Box sx={{ textAlign: 'center', alignContent: 'center', height: '100vh', backgroundColor: isDarkMode ? grey[900] : grey[300] }}>
                        <ErrorTwoToneIcon color="warning" sx={{ fontSize: 160 }} />
                        <Typography variant="h4" fontWeight="bold">{import.meta.env.VITE_APP_NAME}</Typography>
                        <Typography variant="body1">Ocurrió un error inesperado durante el proceso de autenticación del usuario.</Typography>
                        <Typography variant="body1">Por favor reintente nuevamente.</Typography>
                        <br />
                        <Button variant="contained" onClick={() => window.location.reload()}>Reintentar</Button>
                    </Box>
                );
            case Stats.Loading:
                return (
                    <Box sx={{ textAlign: 'center', alignContent: 'center', height: '100vh', backgroundColor: isDarkMode ? grey[900] : grey[300] }}>
                        <Grid container sx={{ height: '100%', display: 'flex', flexGrow: 1 }}>
                            <Grid size={12} sx={{ alignContent: 'center', justifyItems: 'center' }}>
                                <Typography variant="h4" fontWeight="bold">{import.meta.env.VITE_APP_NAME}</Typography>
                                <Typography sx={{ marginBottom: 2 }}>
                                    Iniciando sesión de usuario...
                                </Typography>
                                <div><CircularProgress size={40} /></div>
                            </Grid>
                        </Grid>
                    </Box>
                );
        }
    }
};