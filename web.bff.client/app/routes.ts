import { type RouteConfig, index, route } from "@react-router/dev/routes";


export default [
    index("pages/home.tsx"),
    route("registros", "pages/registros.tsx"),
    route("*", "pages/catchall.tsx")
] satisfies RouteConfig;
