# Estado de implementación y validación

## Baseline publicado (primer commit)

La validación en Windows con Docker Desktop confirmó el build React/BFF/API, los cuatro servicios healthy y el inicializador SQL con código 0. Se comprobaron manualmente login/logout OIDC, CRUD, roles writer/reader/denied y persistencia después de recrear contenedores. La ejecución de Docker registró 17 pruebas unitarias y una de integración SQL exitosas (18/18); el smoke test pasó después de corregir el quoting de PowerShell. Estos resultados pertenecen al primer commit, no certifican modificaciones posteriores ni un E2E automatizado de navegador.

## Revisión de escalabilidad (segundo conjunto de cambios)

- Registros es una referencia CQRS con MediatR, FluentValidation, DTOs y paginación real mediante procedimiento almacenado; el middleware existente envuelve respuestas y excepciones.
- BFF JSON genérico para rutas versionadas, con destino fijo, token server-side, CSRF, CorrelationId, ApplicationId y límite de cuerpo de 1 MiB. No admite archivos ni destinos arbitrarios. El frontend usa cliente tipado, guard de ruta y capacidades derivadas del servidor.
- SQL inicializa con scripts numerados idempotentes, conserva datos y permisos mínimos. Los modelos heredados de RBAC quedan desactivados en EF y no forman parte del esquema de demo.
- EF Core se alineó a 10.0.9; se añadieron pruebas, separación de SQL, reglas de editor, CI de verificación, playbook y skills locales. Las skills de Gitflow, UX/UI y headers resumen los lineamientos suministrados; falta la fuente oficial de QA/accesibilidad dedicada. No se ha certificado el Quality Gate corporativo.
- Se conserva Windows PowerShell y se agrega una alternativa Bash para desarrollo local. No se ha cambiado la arquitectura de autenticación ni el runtime de Live Preview.

## Validación requerida tras aplicar la revisión

1. Desde la raíz, `docker compose down` (sin `-v`) y `docker compose up --build -d`. Verificar los cuatro servicios y que `sqlserver-init` termine con 0. No borrar volúmenes.
2. Ejecutar smoke test y `docker compose --profile test run --rm --build tests`. Validar páginas distintas, límites inválidos, CRUD, 404, writer/reader/denied y la ruta directa de Registros. Comprobar que el proxy conserva query strings y que una mutación sin CSRF se rechaza.
3. Ejecutar typecheck/build/test frontend y revisar `dotnet list package --vulnerable --include-transitive` y `npm audit`. No dar por cerrado NU1903 sin escaneo. Revisar cobertura y SonarQube corporativo antes de declarar cumplimiento.
4. Confirmar la alternativa Bash en macOS/Linux y los requisitos de OIDC corporativo, TLS, CSP, concurrencia y versiones de imágenes. El modo hot-reload aún no está implementado.
5. Generar `template-docs` sobre la versión revisada; resolver runtime, aislamiento de instancias y confianza HTTPS de Live Preview antes de registrar el template privado en RTDB. No hay cambios de RTDB en esta revisión.

## Second commit: observed local validation

The published archive `dd351a75e67844164c3749980ac25ab6d5089514` includes the scalability fixes and SQL readiness retry. The developer reported successful Docker build, smoke test, unit/integration test execution, writer/reader/denied checks, direct denied route protection, CRUD, pagination size change (10 to 25 with 15 records) and preserved records after recreating containers. This is developer-reported evidence, not a fresh CI or browser automation run. Separate page navigation, direct API forbidden responses, vulnerability audit, corporate Quality Gate and cross-platform smoke remain unverified. The root quick-start contains an older status note; this document records the later results.

## Coding Platform handoff

The catalog and topic instructions describe the second-commit architecture. The new local preview lifecycle is isolated from manual development; its certificate preparation and idempotence were checked in Linux, but the modified Compose/BFF and runtime still require actual build and Docker/Frida tests. The embedded iframe is blocked by deliberate BFF security headers. See [preview limitations](preview.md). No production RTDB changes have been made.
