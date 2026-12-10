---
name: ypf-rest-api-design
description: "Diseña y revisa APIs REST conforme a YPF: naming de recursos (sustantivos en plural), verbos HTTP, versionado en URL, códigos y estructura de error, autenticación stateless con JWT/OAuth2 (Azure AD/STS YPF) y headers de trazabilidad CorrelationId/ApplicationId. Úsalo SIEMPRE que se diseñe, documente o revise un endpoint, recurso, contrato OpenAPI/Swagger, manejo de errores HTTP o autenticación de API en YPF."
---

# Diseño de APIs REST — YPF

Principios de diseño REST sobre HTTP para YPF. Subconjunto de status codes en `references/status-codes.md`; esquema de error y esqueleto OpenAPI en `assets/`.

## Recursos y URLs
- APIs **orientadas a recursos**; cada recurso es una URI única. Formato de intercambio: **JSON**.
- **Sustantivos, no verbos**, en la URL. ❌ `/getUsers` → ✅ `/users`.
- **2 URLs base por recurso:** `/users` y `/users/:id`.
- Nombres concretos en **plural** (`/posts`, `/videos`), no abstractos (`/items`, `/content`).
- **Relaciones:** profundidad máxima `recurso/:id/recurso` (2 niveles). Ej. `/users/:id/roles`. Más filtros vía query: `/users/:id/roles?type=:type`. Evitar `/clients/1/orders/99/products` → resolver en 2 accesos (`/clients/1/orders`, `/orders/99/products`).

## Verbos HTTP (CRUD)
`GET` (leer, sin payload) · `POST` (crear) · `PUT` (actualizar completo) · `PATCH` (actualizar parcial) · `DELETE` (borrar, sin payload) · `HEAD` (metadatos sin cuerpo) · `OPTIONS` (CORS).

## Versionado
- Versión **en la URL al nivel más alto** (ej. `/v2/me`).
- Al liberar una versión nueva, **mantener al menos la anterior** (no romper clientes existentes).

## Respuestas y errores
- Agrupar: `2xx` OK · `4xx` error del cliente · `5xx` error del servidor.
- Estructura de error útil = **3 criterios**: (1) código HTTP, (2) **ID de referencia interna** para seguimiento, (3) **mensaje descriptivo** con contexto, causa y solución. Ver `assets/error-schema.json`.

## Seguridad (stateless)
- Las APIs **no deben tener estado**: auth/authz **no dependen de cookies ni sesiones**.
- Cada solicitud lleva la credencial en el **header**. Preferir **OAuth2 + JWT**.
- Proveedor de identidad YPF: **Azure AD** (OAuth 2.0). El **STS YPF** firma el JWT (clave privada); la API valida con la clave pública. Access token + refresh token (validez por defecto 1 h). Detalle de autenticación en `ypf-secure-coding`.

## Trazabilidad (headers)
- `CorrelationId: [GUID]` — propagar entre frontend y cada backend para rastrear solicitudes end-to-end (clave en errores).
- `ApplicationId: [Nombre del mapa]` — para APIs/microservicios comunes a varias aplicaciones, identificar la app que invoca.

## Herramientas y plantilla
- Diseñar con **Swagger/OpenAPI Editor** o **SwaggerHub** (entorno colaborativo).
- Existe una **plantilla .NET Core** de Ingeniería de Software para nuevas Web APIs (incluye administración de usuarios/roles y documentación Swagger). Reutilizarla con las adecuaciones necesarias.

## API2API (gobierno)
La estrategia API2API resuelve visibilidad, segurización, documentación, escalabilidad, versionado y traslado de identidad de las personas a través de las llamadas (evitar servicios anónimos con usuario de servicio). Diseñar pensando en autenticación/autorización estándar (OIDC) y trazabilidad.
