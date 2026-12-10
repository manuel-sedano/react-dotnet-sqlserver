# Clean Architecture — Estructura por Tipo Técnico

## Estructura de un módulo nuevo

```
Application/Features/{MODULO}/
├── Commands/
│   ├── Create{MODULO}Command.cs        [si aplica]
│   ├── Update{MODULO}Command.cs        [si aplica]
│   └── Delete{MODULO}Command.cs        [si aplica]
├── Queries/
│   ├── GetAll{MODULO}Query.cs          [obligatorio si el módulo lista datos — hereda PagedQuery<T>]
│   ├── GetById{MODULO}Query.cs         [obligatorio si el módulo tiene detalle — no paginada]
│   └── [Queries adicionales específicas]
├── Handlers/
│   ├── Commands/
│   │   ├── Create{MODULO}Handler.cs
│   │   ├── Update{MODULO}Handler.cs
│   │   └── Delete{MODULO}Handler.cs
│   └── Queries/
│       ├── GetAll{MODULO}Handler.cs
│       └── GetById{MODULO}Handler.cs
├── DTOs/
│   ├── {MODULO}Dto.cs                  [respuesta general — SIN success/data/meta]
│   ├── {MODULO}DetailDto.cs            [respuesta con detalle, si aplica]
│   ├── Create{MODULO}Dto.cs            [request de creación, si aplica]
│   └── Update{MODULO}Dto.cs            [request de actualización, si aplica]
└── Validators/
    ├── GetAll{MODULO}QueryValidator.cs [hereda PagedQueryValidator<T>]
    ├── GetById{MODULO}QueryValidator.cs
    ├── Create{MODULO}CommandValidator.cs
    ├── Update{MODULO}CommandValidator.cs
    └── Delete{MODULO}CommandValidator.cs

Application/Interfaces/
└── I{MODULO}Service.cs                 [contrato del servicio]

Infrastructure/Services/
└── {MODULO}Service.cs                  [implementación — real o mock según se indique]

Infrastructure/Repositories/
└── {MODULO}Repository.cs               [solo si el patrón Repository ya existe en el proyecto — no crearlo ad-hoc]

Infrastructure/Persistence/Configurations/
└── {MODULO}Configuration.cs            [IEntityTypeConfiguration<{MODULO}>]

Api/Controllers/{MODULO}/
└── {MODULO}Controller.cs               [único punto de entrada HTTP del módulo]

tests/IntegrationTests/{NAMESPACE_BASE}.Api.IntegrationTests/
├── Endpoints/
│   └── {MODULO}ControllerTests.cs
└── Scenarios/
    └── {MODULO}CompleteScenarioTests.cs
```

**IMPORTANTE: esta estructura es por tipo técnico, NO por caso de uso.** Todas las
Queries del módulo van juntas en `Queries/`, todos los Handlers de Query juntos en
`Handlers/Queries/`, etc. No crear una subcarpeta por cada Command/Query individual.

## Reglas de dependencia

```
Api (Controllers)  →  Infrastructure (Services/Repositories/EF Core)  →  Application (Commands/Queries/DTOs)  →  Domain (Entities)
```

- **Application** no depende de EF Core directamente en las interfaces (`I{MODULO}Service`
  expone métodos con DTOs, no `DbContext`).
- **Infrastructure** implementa `I{MODULO}Service` y ahí sí usa EF Core / acceso a datos real.
- **Api** solo contiene Controllers, atributos de ruta/autorización, y el `_mediator.Send()`.
  Cero lógica de negocio, cero acceso a datos, cero validación manual.

## Antes de crear cualquier archivo

Revisar la tabla de "Componentes globales existentes" en `SKILL.md`. Si el
componente ya existe (paginación, behaviors, middleware, excepciones, response
wrapping), **reutilizarlo**; no generar una versión nueva ni específica del módulo.
