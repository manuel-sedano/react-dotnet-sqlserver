import { Button, Grid } from "@mui/material";
import { useContext } from "react";
import { UserContext } from "~/contexts/userContext";
import { Link } from "react-router";
import Welcome from "~/components/welcome";
import type { Route } from "../+types/root";

export function meta({ }: Route.MetaArgs) {
  return [
    { title: `${import.meta.env.VITE_APP_NAME} - Dashboard` },
    { name: "description", content: `Bienvenido a ${import.meta.env.VITE_APP_NAME}` },
  ];
}

export default function Home() {
  const canRead = useContext(UserContext)?.user?.hasPermission("registros.read");
  return (<Grid container>
    <Welcome />
    {canRead && <Grid size={12} sx={{ mt: 3 }}><Button variant="contained" component={Link} to="/registros">Probar conexión y registros</Button></Grid>}
  </Grid>);
}