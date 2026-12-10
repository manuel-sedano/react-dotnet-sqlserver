# React + .NET + SQL Server — YPF template

Monorepo de referencia para proyectos web de YPF. Reutiliza la estructura y los componentes React/MUI y la API .NET 10 con Clean Architecture de las bases proporcionadas. El BFF sirve el SPA compilado; el navegador no consume directamente la API ni recibe sus access/refresh tokens. La funcionalidad **Registros** demuestra el flujo de autenticación, autorización y persistencia, sin lógica de negocio específica.

> **Estado:** implementación inicial de Fase 1, pendiente de compilación y validación end-to-end en Docker Desktop. El Compose es exclusivamente de desarrollo local. No es una configuración aprobada para producción ni un template registrado en Frida Coding Platform.

## Arranque rápido (Windows)

Requisitos: Docker Desktop iniciado, contenedores Linux, Docker Compose v2, puertos locales 8443 y 8080 disponibles. No hace falta instalar .NET, Node ni SQL Server en Windows. Se descargan las imágenes y dependencias públicas al primer build.

Desde la raíz de **este** repositorio, en CMD o PowerShell:

```cmd
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\start-local.ps1 -TrustCertificate
```

El script genera contraseñas aleatorias de desarrollo en `.env` (ignorado), un certificado local de `localhost`, lo instala en el almacén de confianza del usuario actual por solicitud explícita (`-TrustCertificate`) y ejecuta `docker compose up --build -d`. Windows puede solicitar confirmación para confiar en el certificado. Sin ese parámetro no cambia el almacén de confianza; será necesario confiar manualmente en el certificado local para que el navegador valide HTTPS. Conserva `.env` y `.local/` mientras existan los volúmenes. No compartas ni versiones estos archivos.

Comprueba el estado:

```cmd
docker compose ps -a
```

`sqlserver-init` debe aparecer con salida 0; es un inicializador de una sola ejecución, no un servidor. `sqlserver`, `keycloak`, `api` y `bff` deben estar healthy. Si el BFF todavía está arrancando, usa `docker compose ps -a` de nuevo o consulta los logs.

Abre **https://localhost:8443** (usa localhost, no 127.0.0.1). Keycloak local está en http://localhost:8080. Los puertos de SQL Server y API no se publican al host.

### macOS y Linux (alternativa local)

Con Docker Compose v2, Bash, OpenSSL y curl instalados, ejecuta `bash scripts/start-local.sh`. El script genera los mismos valores y certificados locales, no los instala automáticamente en el almacén de confianza. Confía en el certificado de `localhost` de manera explícita según tu entorno antes de usar el navegador. Para preparar sin levantar Docker usa `bash scripts/start-local.sh --prepare`; para comprobar salud y 401 con el certificado local usa `bash scripts/smoke-local.sh`. Este flujo alternativo requiere validación de Docker en la plataforma destino. No es un runtime de Live Preview.

### Usuarios locales

| Usuario | Contraseña (en `.env` local) | Permisos |
|---|---|---|
| `demo-writer` | `DEMO_WRITER_PASSWORD` | Leer, crear, editar y eliminar registros |
| `demo-reader` | `DEMO_READER_PASSWORD` | Leer registros |
| `demo-denied` | `DEMO_DENIED_PASSWORD` | Sin permisos de registros |
| `local-admin` | `KEYCLOAK_ADMIN_PASSWORD` | Administración de Keycloak solamente |

El script no imprime contraseñas. Abre `.env` localmente y copia **solo el valor** de la variable correspondiente al usuario. No uses credenciales corporativas ni pegues este archivo en chats.

### Demostración de extremo a extremo

1. Entra como `demo-writer`. En el Dashboard, pulsa **Probar conexión y registros**.
2. Crea un registro de prueba, por ejemplo `Prueba local`, y comprueba que aparece. Edita y elimina si deseas probar el CRUD.
3. Ejecuta `docker compose restart api bff` y vuelve a entrar a Registros. El registro debe seguir allí; vuelve a iniciar sesión si es necesario.
4. Cierra sesión desde el menú. Entra como `demo-reader`: debe poder listar, no escribir. Entra como `demo-denied`: el menú oculta Registros y la ruta directa muestra acceso restringido; la API debe rechazar la consulta con 403.
5. Desde el navegador, revisa Network: las solicitudes de negocio van a `/bff/api/v1/registros`. `/.auth/me` contiene perfil, roles y permisos, no access/refresh tokens. Los POST/PUT/DELETE requieren el token CSRF. El `CorrelationId` permite localizar la misma solicitud en los logs de ambos servicios.

### Desarrollo y pruebas rápidas

El ejemplo Registros usa MediatR, FluentValidation, DTOs y paginación SQL (`page` desde 1, `limit` 1–100). Las respuestas de lista contienen `data` y `meta` con total/página/límite. `AGENTS.md` describe cómo extenderlo.

Con .NET 10 SDK y Node 22 instalados:

```text
dotnet test Backend/Backend.sln --filter "Category!=SqlServer"
cd web.bff.client
npm ci
npm run typecheck
npm test
npm run build
npm audit --audit-level=high
```

El perfil Compose sigue ejecutando y exigiendo la prueba SQL real; no la omite si faltan credenciales. El workflow de CI comprueba build, pruebas rápidas y auditorías, no despliega ni certifica SonarQube.

### Pruebas automatizadas

```cmd
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-local.ps1
docker compose --profile test run --rm --build tests
```

El smoke comprueba los health checks, 401 anónimo y esquema SQL. El perfil `test` ejecuta la solución Backend, incluyendo las pruebas existentes y una prueba de integración que usa el SQL Server real, crea/consulta/actualiza/elimina un registro temporal y comprueba que `ypf_api` no puede leer la tabla directamente. El login y los roles deben comprobarse además desde el navegador, tal como se describe arriba.

Para revisar logs sin exponer secretos, comparte solo fragmentos relevantes y redacta valores sensibles:

```cmd
docker compose ps -a
docker compose logs --tail=100 sqlserver-init keycloak api bff
```

Si falla un build, ejecuta `docker compose build api` o `docker compose build bff` para identificarlo; los logs de build no aparecen en `docker compose logs`. No uses `docker system prune` ni borres volúmenes para solucionar problemas de compilación.

### Arranques posteriores y detención

```cmd
docker compose up --build -d
docker compose down
```

`down` conserva los volúmenes. **No uses `down -v`** salvo que quieras eliminar las bases, el realm y las claves de sesión de este proyecto. Si cambia el archivo de importación del realm, Keycloak no reemplaza automáticamente un realm existente; modifica la configuración de desarrollo de manera explícita o recrea únicamente su volumen después de respaldar lo necesario. No cambies las contraseñas generadas sin un procedimiento de rotación.

## Estructura

```text
web.bff.client/       React, TypeScript, Vite, MUI, React Router SPA
web.bff.Server/       ASP.NET Core BFF: OIDC, cookie, CSRF, proxy HTTP, caché SQL
Backend/              API, Application, Domain, Infrastructure, Test
infra/keycloak/       Realm local, clientes, roles y usuarios de demostración
infra/sql/            Inicialización SQL idempotente y permisos
infra/oidc/           Adaptación de conectividad backchannel solo local
scripts/              Preparación de Windows y smoke test
.agents/skills/       Skills de YPF proporcionadas
Dockerfile.bff        Build multi-stage React + .NET
Dockerfile.api        Build de API .NET
Dockerfile.tests      Pruebas Backend opcionales
docker-compose.yml    Orquestación local
```

## Decisiones y límites

- SQL Server 2022 Developer: una instancia con `DistCache` para tickets del BFF y `YpfTemplate` para negocio. `sa` solo inicializa; `ypf_bff` tiene permisos de datos sobre CacheData; `ypf_api` solo EXECUTE sobre los SP de Registro (incluida la consulta paginada). Los SP se invocan mediante EF Core con parámetros. El esquema de demo se crea con scripts idempotentes, no con migraciones EF en el arranque. Las entidades de usuarios/roles heredadas quedan como referencia de extensibilidad; sus mapeos EF están deshabilitados, sus tablas no se inicializan y no intervienen en el login de esta demo.
- `Microsoft.AspNetCore.SpaProxy` sustituye al paquete privado de YPF. El flujo Compose sirve el build SPA desde `wwwroot`, sin ejecutar Vite en runtime ni depender de `.esproj`. La configuración opcional `EnableSpaDevelopmentProxy` está reservada para una futura validación de desarrollo desde IDE; el arranque soportado en esta entrega es Compose.
- Para completar un flujo OIDC estándar sin acoplar el BFF a una API de proxy no validada, se usa el middleware oficial de ASP.NET Core `Microsoft.AspNetCore.Authentication.OpenIdConnect`, con Authorization Code + PKCE, tickets cifrados en SQL mediante `ITicketStore`, cookie `Secure`/`HttpOnly`, antiforgery y reenvío del token desde servidor. Esto sustituye el wrapper OidcProxy.Net de la implementación intermedia; es una decisión técnica que debe revisarse con el líder. La API valida JWT, issuer y audience, y aplica roles por servidor. No hay autenticación simulada ni endpoint de access token.
- En desarrollo, el BFF usa HTTPS local y Keycloak usa HTTP únicamente en loopback; los backchannels usan la red Docker. Se conserva un issuer canónico `http://localhost:8080/realms/ypf-template` y se adapta el destino de red para acceder a la misma instancia de Keycloak. En producción se necesita IdP y transporte HTTPS, certificados confiables, gestión de secretos, configuración de audiencias/roles, claves de protección con resguardo apropiado y revisión corporativa. No se certifica compatibilidad con Entra ID/GDI.
- Los tokens de acceso tienen una ventana local de 30 minutos; la sesión expira y exige nuevo login. No se implementó renovación silenciosa; puede añadirse si el estándar del cliente lo requiere. El `id_token_hint` de logout puede viajar hacia el IdP como parte del protocolo; access/refresh tokens no se retornan al navegador.
- Se retiró Swagger del BFF porque no lo necesita y era una vía de la dependencia OpenApi reportada; Swagger de la API se conserva internamente, con entrada JWT Bearer de diagnóstico. El cierre de NU1903 y la auditoría de dependencias requieren ejecutar el escaneo real; no se han validado en este entorno. El CSP local conserva `unsafe-inline` por el bootstrap SPA y MUI; el endurecimiento con nonce y los escaneos SonarQube/AppScan son posteriores a esta primera validación.
- Las imágenes usan .NET 10 y Node 22 por línea de versión y SQL Server `2022-latest`; Keycloak está fijado a 26.7.4. Para publicar el template, resolver tags/digests concretos y revisar parches y vulnerabilidades en todos los componentes.
- Los lineamientos/skills de YPF proporcionados son la referencia; algunas skills mencionadas por el router no se entregaron en el ZIP. No se han inventado reglas faltantes. Conservar los PDF originales fuera del repo si no existe autorización de redistribución. La Fase 2 (template-docs, runtime de Coding Platform, Live Preview y RTDB) queda pendiente de validar sobre la revisión actual.

Ver también `docs/architecture.md` y `docs/IMPLEMENTATION-STATUS.md`.
