# Frontend application and shell

## Already implemented

- `root.tsx` defines the MUI theme (Spanish locale, light/dark schemes), global `SnackbarProvider`, `UserProvider`, app bar, drawer, footer and `Outlet`. `app.css` contains global styling. `components/materialUISwitch.tsx` and `components/footer.tsx` are part of the starter shell; the logo comes from `public/ypf.svg`.
- `routes.ts` registers home, Registros and the fallback route. `pages/registros.tsx` is the reference CRUD screen with a MUI table, server-side pagination, forms, notifications and cancellation of superseded list requests.
- `contexts/userContext.tsx` loads `/.auth/me`, initiates login on 401 and exposes `hasPermission`. `components/protectedRoute.tsx` protects views, while `components/menuDrawer.tsx` filters `utils/menuitems.json` by capability. `components/userMenu.tsx` handles logout through the BFF.

## Edit here

- `pages/` for feature views; register them in `routes.ts`.
- `components/` for reusable UI, and `root.tsx` / `app.css` for shell or theme changes. The starter visuals are a baseline, not a fixed application design.
- Add navigation entries in `utils/menuitems.json` using the same permission names as `TemplatePermissions` in the [BFF auth topic](../../web.bff.Server/Auth/README.md).
- Use [services/apiClient.ts](services/README.md) for all business operations; use the feature's DTO shape in TypeScript. Reference the [frontend skill](../../.agents/skills/react-mui-bff-frontend/SKILL.md) for conventions.

## Rules

- Keep feature state in the owning feature; do not duplicate HTTP/auth logic in presentational components. Clean up asynchronous effects and subscriptions when views unmount. Give list children stable keys.
- Use the target product requirements for branding, layout and accessible interaction; preserve authentication and route guards when changing chrome. Formik/Yup are available for more complex forms, not required for the small Registros example.
- Treat UI permissions as usability, not security. Never expose bearer tokens or query SQL from the SPA. Keep requests same-origin through the BFF.
- MUI page indices start at 0; API page indices start at 1. Use the server's total to drive pagination. See [HTTP client](services/README.md).
