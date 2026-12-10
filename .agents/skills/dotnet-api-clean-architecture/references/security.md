# Seguridad — Reglas Obligatorias (OWASP API Security Top 10)

## 1. Validación de input

- Todo Command y Query que reciba datos externos tiene un Validator con
  FluentValidation. Ningún Handler confía en el input sin validar primero.
- El pipeline behavior de MediatR (`Application/Common/Behaviors/ValidationBehavior.cs`)
  ejecuta todos los validadores antes de llegar al Handler; el Handler nunca
  valida manualmente reglas de formato/rango (sí puede validar reglas de negocio
  que requieren consultar el estado actual).
- Nunca usar `string` sin restricciones para IDs, emails, montos: usar Value
  Objects o al menos anotaciones + validación explícita.

## 2. Autenticación y autorización

- Todo Controller requiere `[Authorize]` explícito (a nivel de clase o de acción),
  salvo que esté documentado por qué es público (ej. `/health`, `/login`).
- Usar políticas de autorización nombradas (`[Authorize(Policy = "CanManageOrders")]`),
  nunca solo roles hardcodeados dispersos en el código.
- Autorización a nivel de recurso (ownership) se valida dentro del Handler
  consultando `ICurrentUserService`, no solo con atributos de rol.
- JWT: expiración corta para access token (≤ 60 min), refresh token con rotación.

## 3. Manejo de secretos

- Ningún secreto (connection string, API key, JWT signing key) se escribe en
  código ni en `appsettings.json` versionado. Usar `dotnet user-secrets` en
  desarrollo y un proveedor externo (Azure Key Vault, AWS Secrets Manager,
  variables de entorno) en producción.
- `appsettings.json` solo contiene placeholders o valores no sensibles;
  `appsettings.Development.json` está en `.gitignore` si contiene secretos.

## 4. Exposición de datos

- Los endpoints nunca devuelven entidades de Domain directamente: siempre un DTO
  mapeado explícitamente, para evitar exponer campos internos (contraseñas,
  campos de auditoría, relaciones completas no necesarias).
- Mensajes de error hacia el cliente son genéricos; el detalle técnico
  (stack trace, excepción interna) solo va al log, nunca a la respuesta HTTP.

## 5. Rate limiting y protección de recursos

- Endpoints de autenticación (`/login`, `/register`, `/forgot-password`) tienen
  rate limiting explícito (`AddRateLimiter` de ASP.NET Core).
- Paginación obligatoria en toda Query que devuelva colecciones; nunca un
  endpoint sin límite superior de resultados.

## 6. Inyección

- Acceso a datos siempre vía EF Core con LINQ o parámetros tipados. Prohibido
  concatenar SQL con input del usuario, incluso en `FromSqlRaw`
  (usar `FromSqlInterpolated` si es imprescindible SQL crudo).

## 7. Logging seguro

- Nunca loguear contraseñas, tokens, números de tarjeta u otro dato sensible,
  ni siquiera en nivel Debug. Ver `logging-observability.md` para el detalle
  de qué sí debe loguearse.

## 8. Dependencias

- Antes de agregar un paquete NuGet nuevo, verificar que no tenga
  vulnerabilidades conocidas activas (`dotnet list package --vulnerable`).

## Checklist final antes de entregar código de un endpoint nuevo

- [ ] ¿Tiene Validator con FluentValidation?
- [ ] ¿Tiene `RequireAuthorization` (o está justificado que sea público)?
- [ ] ¿Devuelve un DTO y no una entidad de Domain?
- [ ] ¿Tiene paginación si devuelve una colección?
- [ ] ¿Algún secreto quedó hardcodeado? (debe ser no)
- [ ] ¿El logging incluido no expone datos sensibles?
