---
name: ypf-lineamientos
description: "Punto de entrada a los Lineamientos de Ingeniería de Software de YPF S.A. Úsalo SIEMPRE que el usuario indique que un trabajo es para YPF, pida cumplir 'los lineamientos' o 'la normativa', o inicie un proyecto, feature, diseño o revisión en contexto YPF — aun si no nombra un lineamiento específico. Selecciona y activa los skills aplicables (clean-code, gitflow, secure-coding, security-scanning, REST APIs, SQL, portales, accesibilidad, UI/UX, mobile, IVR, SharePoint, GIS, Documentum, QA) según el tipo de proyecto, recordando siempre los fundacionales."
---

# Lineamientos YPF S.A. — Router

Este skill es el **paraguas** del pack de lineamientos de Ingeniería de Software de YPF. Su trabajo es reconocer el contexto YPF, identificar el tipo de trabajo y derivar a los skills específicos, asegurando que los **fundacionales** se apliquen siempre.

## Cómo decidir qué aplicar

1. **Confirma contexto YPF.** Señales: el usuario menciona YPF, "los lineamientos", "la normativa de Ingeniería de Software", Azure DevOps de YPF, STS YPF, ServiceNow YPF, TMO, AppScan, SonarQube, YLITE, etc.

2. **Aplica SIEMPRE los fundacionales** (transversales a todo desarrollo):
   - `ypf-clean-code` — código limpio (Clean Code adaptado por YPF).
   - `ypf-gitflow` — ramas, ambientes, rollback, migración/saneo de repos.
   - `ypf-secure-coding` — OWASP, OIDC/OAuth2, validación, cripto, logging.
   - `ypf-security-scanning` — AppScan/SonarQube/Pentest + compuertas.
   - `ypf-qa-testing` — testing y proceso TMO.

3. **Suma los específicos según el tipo de trabajo:**

| Si el trabajo involucra… | Activa |
|---|---|
| API/servicio REST, contrato OpenAPI, endpoints | `ypf-rest-api-design` |
| Base de datos, modelo de datos, SQL, stored procedures | `ypf-sql-database` |
| Portal/sitio web, HTML/CSS, maquetado YLITE | `ypf-portal-markup` |
| Accesibilidad, WCAG, ARIA, ONTI | `ypf-web-accessibility` |
| Diseño de interfaz, usabilidad, UX | `ypf-uiux-heuristics` |
| App móvil (APK/IPA, Flutter/Angular) | `ypf-mobile-app` |
| IVR / respuesta de voz / flujos telefónicos | `ypf-ivr-design` |
| SharePoint Online / SPFx / Azure Functions | `ypf-sharepoint-spfx` |
| Datos GIS / geodatabase / capas SDE | `ypf-gis-data` |
| Gestión documental / Documentum | `ypf-gdoc-documentum` |
| Headers HTTP / web.config / hardening de sitio | `ypf-http-security-headers` |

4. **Cuando varios apliquen, encadénalos.** Ej.: una API nueva → `ypf-rest-api-design` + `ypf-sql-database` + los 5 fundacionales.

## Disponibilidad en este template

Comprueba que cada skill seleccionada exista en `.agents/skills/`. Los packs de QA, accesibilidad y tecnologías no incluidas deben obtenerse de fuentes oficiales autorizadas antes de afirmar cumplimiento. Si una referencia no existe, informa la ausencia y aplica las reglas locales verificables de `AGENTS.md`; no inventes normativa corporativa.

## Principio

Ante la duda, prefiere activar de más: el riesgo en YPF es el **sub‑triggering** (no aplicar un lineamiento que correspondía). Si no estás seguro del tipo de proyecto, pregunta una sola cosa: *"¿Qué tipo de solución es (API, portal, mobile, IVR, SharePoint, GIS, documental)?"* y deriva.
