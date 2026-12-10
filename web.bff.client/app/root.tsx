import { AppBar, Box, Container, createTheme, CssBaseline, ThemeProvider, Toolbar, Typography, useColorScheme } from "@mui/material";
import { isRouteErrorResponse, Links, Meta, Outlet, Scripts, ScrollRestoration } from "react-router";
import type { Route } from "./+types/root";
import "./app.css";
import MenuDrawer from "./components/menuDrawer";
import UserMenu from "./components/userMenu";
import { ReactSVG } from "react-svg";
import { MaterialUISwitch } from "./components/materialUISwitch";
import Footer from "~/components/footer";
import { esES } from '@mui/material/locale';
import UserProvider from "./contexts/userContext";
import { SnackbarProvider } from "notistack";

const theme = createTheme({
  colorSchemes: {
    dark: true
  }
}, esES);

export function meta({ }: Route.MetaArgs) {
  return [
    { title: "Template App" },
    { name: "description", content: "Template base de YPF" },
  ];
}

export function Layout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="es">
      <head>
        <meta charSet="utf-8" />
        <meta name="viewport" content="width=device-width, initial-scale=1" />
        <Meta />
        <Links />
      </head>
      <body style={{ display: "flex", flexDirection: "column", minHeight: "100vh" }}>
        <ThemeProvider theme={theme} noSsr defaultMode="light">
          <CssBaseline enableColorScheme />
          {children}
          <ScrollRestoration />
        </ThemeProvider>
        <Scripts />
      </body>
    </html>
  );
}

export default function App() {
  const { mode, setMode } = useColorScheme();

  return (<>
    <SnackbarProvider maxSnack={3}>
    <UserProvider>
      <AppBar position="sticky" sx={{ top: 0, left: 0 }}>
        <Toolbar>
          <MenuDrawer />
          <ReactSVG src="/ypf.svg" style={{ width: 150, height: 38, marginRight: 8 }} />
          <Typography variant="h6" component="div" sx={{ flexGrow: 1 }}>
            {import.meta.env.VITE_APP_NAME}
          </Typography>
          <MaterialUISwitch checked={mode === 'dark'} onChange={(event) => setMode(event.target.checked ? 'dark' : 'light')} />
          <UserMenu />
        </Toolbar>
      </AppBar>
      <Container maxWidth="xl" sx={{ marginTop: 2, paddingBottom: 7, display: "flex", flexDirection: "column", flexGrow: 1 }}>
        <Box sx={{ flexGrow: 1, display: "flex", flexDirection: "column" }}>
          <Outlet />
        </Box>
      </Container>
      <Footer />
    </UserProvider>
    </SnackbarProvider>

  </>);
}

export function ErrorBoundary({ error }: Route.ErrorBoundaryProps) {
  let message = "Oops!";
  let details = "An unexpected error occurred.";
  let stack: string | undefined;

  if (isRouteErrorResponse(error)) {
    message = error.status === 404 ? "404" : "Error";
    details =
      error.status === 404
        ? "The requested page could not be found."
        : error.statusText || details;
  } else if (import.meta.env.DEV && error && error instanceof Error) {
    details = error.message;
    stack = error.stack;
  }

  return (
    <>
      <h1>{message}</h1>
      <p>{details}</p>
      {stack && (
        <pre className="w-full p-4 overflow-x-auto">
          <code>{stack}</code>
        </pre>
      )}
    </>
  );
}