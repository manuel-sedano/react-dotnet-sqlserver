# Arquitectura del template

```text
Navegador ─ HTTPS :8443 ─ BFF .NET / React estático
     │                         │
     └─ login local :8080 ── Keycloak (OIDC)
                               │
              JWT Bearer       │ descubrimiento / tokens
       BFF ───────────────── API .NET (interno)
        │                      │
        ▼                      ▼
   DistCache.CacheData     YpfTemplate.Registro + SP
        └──────────── SQL Server ───────────────┘
```

- Redes Compose: `data` y `application` internas; `identity` permite el IdP local. Solo BFF y Keycloak publican puertos y se enlazan a 127.0.0.1. El inicializador SQL termina correctamente antes de arrancar la API y el BFF.
- OIDC: el realm local emite un ID token al BFF y un access token con audiencia `ypf-template-api` y roles planos `api.read`/`api.write`. Authorization Code con PKCE, cookie con identificador de ticket, ticket cifrado guardado en `DistCache`. La API nunca acepta cookie del navegador. El BFF solo reenvía las rutas de Registros permitidas, usa el access token del ticket y valida CSRF en mutaciones; la API decide la autorización.
- CorrelationId GUID del BFF al API; el middleware existente de API se registra antes de los logs. La API preserva su formato de respuesta `{data, meta, errors}` y los errores Problem Details.
- Capas: `Backend.Api` → `Backend.Application` (interfaz IRegistroService) → implementación Infrastructure → Domain/EF Core. Los SP de demo tienen nombres `Registro_Select/Insert/Update/Delete`; la cuenta de API no puede consultar directamente la tabla. El sample usa CRUD, no se debe confundir con una aplicación de negocio.
- SQL: el contenedor init hace DDL y grants como `sa`; las aplicaciones no hacen DDL. Los volúmenes guardan bases, realm de desarrollo y claves del BFF. El almacenamiento del IdP es dev-file y no está pensado para producción.

## Configuración por entorno

| Variable | Servicio | Propósito |
|---|---|---|
| `Oidc__Authority`, `Oidc__ClientId`, `Oidc__ClientSecret` | BFF | IdP y cliente confidencial |
| `Oidc__BackchannelBaseUrl` | BFF | Solo Development, destino interno del IdP local |
| `OpenId__Authority`, `OpenId__Audience`, `OpenId__RoleClaimType`, `RoleMapping__ReadRole`, `RoleMapping__WriteRole` | API | Validación JWT y roles |
| `OpenId__BackchannelBaseUrl` | API | Solo desarrollo con metadata HTTP local |
| `ConnectionStrings__DbCache` | BFF | SQL cache, login dedicado |
| `ConnectionStrings__DefaultConnection`, `Database__Password` | API | SQL negocio, login dedicado |
| `Api__BaseUrl` | BFF | Dirección interna de API |
| `DataProtection__KeysPath` | BFF | Persistencia de claves de ticket |

Para otros entornos usar configuración segura de autoridad/audiencia/clientes y HTTPS real; nunca reutilizar la configuración de desarrollo de Keycloak ni el backchannel rewrite. Entra ID/GDI, token exchange, rotación y operación corporativa se validan por separado.
