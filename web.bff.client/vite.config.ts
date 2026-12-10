import { reactRouter } from "@react-router/dev/vite";
import { defineConfig } from "vite";
import tsconfigPaths from "vite-tsconfig-paths";

const isProduction = process.env.NODE_ENV === "production";

const noExternal = ["@mui/icons-material"];

if (isProduction) {
  noExternal.push(
    "@mui/material",
    "@mui/utils",
    "@mui/system",
    "@mui/styled-engine"
  );
}

export default defineConfig({
  plugins: [reactRouter(), tsconfigPaths()],
  appType: "spa",
  optimizeDeps: {
    include: ['@mui/icons-material'],
  },
  ssr: {
    noExternal,
  },
  build: {
    ssr: false,
  }
});
