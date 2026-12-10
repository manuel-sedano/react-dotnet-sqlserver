---
name: react-mui-bff-frontend
description: Build or review React, TypeScript, MUI, React Router and BFF features in this template; apply when adding UI routes, forms, API calls, permissions or authentication flows.
---
# React + MUI + BFF conventions

- Extend the React Router SPA under `web.bff.client/app`; reuse the existing MUI theme, shell, components and Spanish UI conventions. Do not replace the visual system with a second framework.
- Use typed request/response DTOs and `services/apiClient.ts` with a versioned relative path. The shared client manages CSRF, 401/403 and API errors, preserves pagination metadata and never handles access tokens. Use `getCsrfToken` for form-based logout. Never call the internal API or IdP token endpoint from the browser.
- Use `contexts/userContext.tsx` and `components/protectedRoute.tsx`; add capability requirements in `utils/menuitems.json`. Capabilities come from `/.auth/me`; do not invent numeric permission IDs. Extend `TemplatePermissions` on the server. Always enforce authorization independently in the API.
- Follow `pages/registros.tsx` for pagination, load/empty/error states and create/update/delete. Use stable keys and accessible labels. For complex forms reuse installed Formik/Yup; server FluentValidation remains authoritative. Use MUI alerts/snackbars for feedback, do not display internal exception details.
- Use the single JSON `ApiProxyController` in the BFF. New business endpoints stay under the versioned API prefix; do not build arbitrary upstream URLs, forward browser authorization headers, or bypass CSRF. File uploads/downloads require an explicitly designed endpoint, content-type and size policy.
- Verify Node 22 typecheck, build and tests, and exercise direct navigation as a user lacking permissions. Add tests for success, validation, 401/403 and pagination. Consult the installed UX and security skills.
