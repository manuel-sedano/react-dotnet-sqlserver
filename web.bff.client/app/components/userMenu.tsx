import { Avatar, Box, Button, Divider, Grid, ListItemButton, ListItemIcon, ListItemText, Menu, Tooltip, Typography } from "@mui/material";
import { grey } from "@mui/material/colors";
import { useContext, useState } from "react";
import LogoutIcon from '@mui/icons-material/Logout';
import HomeRoundedIcon from '@mui/icons-material/HomeRounded';
import { Link } from "react-router";
import { UserContext } from "~/contexts/userContext";
import { getCsrfToken } from "~/services/apiClient";

export default function UserMenu() {
    const [anchorElUser, setAnchorElUser] = useState<null | HTMLElement>(null);

    const userContext = useContext(UserContext);

    const handleOpenUserMenu = (event: React.MouseEvent<HTMLElement>) => {
        setAnchorElUser(event.currentTarget);
    };

    const handleCloseUserMenu = () => {
        setAnchorElUser(null);
    };

    const logout = async () => {
        handleCloseUserMenu();
        try {
            const token = await getCsrfToken();
            const form = document.createElement('form');
            form.method = 'POST';
            form.action = '/.auth/end-session';
            const input = document.createElement('input');
            input.type = 'hidden';
            input.name = '__RequestVerificationToken';
            input.value = token;
            form.appendChild(input);
            document.body.appendChild(form);
            form.submit();
        } catch { window.alert('No fue posible cerrar sesión. Reintente.'); }
    };

    return (
        <Box sx={{ flexGrow: 0 }}>
            <Tooltip title="Open settings">
                <Button disableElevation size="large" color="inherit" onClick={handleOpenUserMenu} sx={{ textTransform: "none", width: "min-content" }}>
                    <Grid container sx={{ textAlign: 'end', marginRight: 1, display: { xs: 'none', sm: 'none', md: 'block' } }}>
                        <Grid size={12}>
                            <Typography noWrap variant='subtitle2'>{userContext?.user?.name ?? "Nombre"}</Typography>
                        </Grid>
                        <Grid sx={{ lineHeight: 1, textOverflow: "ellipsis", overflow: "hidden" }} size={12}>
                            <Typography noWrap variant='caption'>{userContext?.user?.email ?? "email@example.com"}</Typography>
                        </Grid>
                    </Grid>
                    <Avatar alt="User"  sx={{ backgroundColor: grey[100] }} />
                </Button>
            </Tooltip>
            <Menu
                sx={{ mt: '45px' }}
                id="menu-appbar"
                anchorEl={anchorElUser}
                anchorOrigin={{
                    vertical: 'top',
                    horizontal: 'right',
                }}
                keepMounted
                transformOrigin={{
                    vertical: 'top',
                    horizontal: 'right',
                }}
                open={Boolean(anchorElUser)}
                onClose={handleCloseUserMenu}
            >
                <ListItemButton dense component={Link} to="/" onClick={handleCloseUserMenu}>
                    <ListItemIcon sx={{ minWidth: 32 }}>
                        <HomeRoundedIcon />
                    </ListItemIcon>
                    <ListItemText>Dashboard</ListItemText>
                </ListItemButton>
                <Divider />
                <ListItemButton dense onClick={() => void logout()}>
                    <ListItemIcon sx={{ minWidth: 32 }}>
                        <LogoutIcon />
                    </ListItemIcon>
                    <ListItemText>Cerrar sesión</ListItemText>
                </ListItemButton>
            </Menu>
        </Box>);
}