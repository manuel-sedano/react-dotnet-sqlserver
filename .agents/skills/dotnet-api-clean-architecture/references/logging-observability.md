# Logging y Observabilidad

## Stack

- Logging estructurado: Serilog.
- Trazas y métricas: OpenTelemetry (OTLP exporter).
- Health checks: `Microsoft.Extensions.Diagnostics.HealthChecks`.

## Reglas de logging

- Todo log es estructurado (parámetros nombrados), nunca interpolación de string:

```csharp
// Correcto
_logger.LogInformation("Orden {OrderId} creada para cliente {CustomerId}", order.Id, order.CustomerId);

// Incorrecto
_logger.LogInformation($"Orden {order.Id} creada para cliente {order.CustomerId}");
```

- Niveles:
  - `Debug`: detalle interno útil solo en desarrollo.
  - `Information`: eventos de negocio relevantes (orden creada, pago aprobado).
  - `Warning`: situación recuperable pero anómala (reintento, validación fallida esperada).
  - `Error`: excepción no controlada o falla de dependencia externa.
  - `Critical`: la aplicación no puede continuar operando normalmente.
- Nunca loguear datos sensibles (ver `security.md` sección 7).

## Pipeline behavior de logging (MediatR)

Todo Command y Query pasa por un `LoggingBehavior` en
`Application/Common/Behaviors/LoggingBehavior.cs` que registra automáticamente:
- Nombre del Command/Query.
- Tiempo de ejecución.
- Resultado (éxito/excepción) sin exponer el payload completo si contiene datos sensibles.

Los Handlers no necesitan loguear manualmente el inicio/fin de la operación;
sí deben loguear eventos de negocio significativos dentro de su lógica.

## Correlation ID

- Cada request HTTP obtiene o genera un `X-Correlation-Id`, propagado a todos
  los logs de esa request vía `LogContext.PushProperty` en un middleware.
- Este Correlation ID se incluye también en las respuestas de error al cliente,
  para poder correlacionar un ticket de soporte con los logs.

## Health checks

- `/health/live`: verifica que el proceso responde (sin dependencias externas).
- `/health/ready`: verifica dependencias críticas (base de datos, cola, cache).
- Ambos endpoints son públicos (sin autenticación) pero no exponen detalle
  interno en la respuesta, solo estado agregado.

## Métricas mínimas por endpoint

- Contador de requests por código de estado HTTP.
- Duración de request (histograma).
- Contador de excepciones no controladas por tipo.

## Qué evitar

- Logging excesivo en bucles (`Debug` dentro de loops de alta frecuencia sin
  muestreo).
- Un único `try/catch` genérico en `Program.cs` que capture todo sin loguear
  contexto suficiente para diagnosticar el problema.
