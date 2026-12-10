---
name: ypf-sql-database
description: "Aplica la guía de estilo de modelado de bases de datos y SQL de YPF: formas normales (1FN/2FN/3FN), PascalCase sin acentos ni guiones bajos, y naming de tablas, vistas, campos, claves foráneas y stored procedures (patrón Entidad_Acción). Úsalo SIEMPRE que se diseñe un modelo de datos, se nombre una tabla/columna/vista/SP, se escriba T-SQL o se revise un esquema de base de datos en YPF."
---

# Base de Datos y SQL — YPF

Guía de estilo para modelado y programación SQL en proyectos YPF. Validar naming con `scripts/check_sql_naming.py`. Detalle de formas normales en `references/sql-naming-ypf.md`.

## Formas normales (diseño)
- **1FN:** sin atributos multi-valor ni grupos de repetición (ej. `IdRepresentante1/2/3` → tabla asociativa `RepresentanteProveedor`).
- **2FN:** 1FN + todo campo no clave depende de **toda** la clave primaria (no de una parte).
- **3FN:** 2FN + sin **dependencias transitivas** (un campo que depende de otro no clave debe moverse a su propia tabla).

## Reglas de nomenclatura (general)
- **PascalCase**, sin guiones bajos ni separadores.
- **Sin acentos, sin ñ, sin palabras reservadas** del motor.
- Nombres mnemotécnicos y descriptivos, ligados a entidades del mundo real, que perduren todo el ciclo de vida.

## Tablas
- Sustantivo en **singular**: `Proveedor`, `Persona`, `Valoracion`, `Competencia`.
- **Tablas asociativas:** nombre que refleje la naturaleza de la relación: `ValoracionCompetencia`, `RepresentanteProveedor`.

## Vistas
- Misma convención que tablas, con excepciones:
  - Si combina entidades, usar un nombre representativo del resultado (`PersonaCompetencia`, `CompetenciasDePersona`).
  - Si totaliza/reporta, reflejarlo: `VentaDeProductosTotalizada2022`.

## Campos
- **PascalCase**, sin separadores.
- Campos **ID**: prefijo `Id` + nombre de la tabla (`IdProveedor`).
- **Claves foráneas:** prefijo `Id` + naturaleza de la relación (`IdPropietario`). Aplica a entidades y a relaciones.

## Stored procedures
- Describen una **acción** → empiezan con un verbo representativo.
- Nomenclatura: `[PrefijoDeSistemaOModulo_]NombreRepresentativo` (prefijo opcional, ≤4 caracteres).
- Para CRUD sobre una entidad: **`NombreEntidad_Acción`**, con `Acción ∈ {Select, Insert, Update, Delete}`.
  - `se_Funcion_Insert`
  - `se_EquipoPorNumeroSerie_Select` (criterio de selección en el nombre)
  - `se_ListadoEmpleadosSobreequipados`

## Variables
Dentro de los SP, siguen la nomenclatura de los campos de tablas.

## Al revisar
Cita la regla violada (ej. "`id_proveedor` usa snake_case → `IdProveedor`"; "`sp_GetUsers` no sigue `Entidad_Acción` → `Usuario_Select`"). Corre el linter sobre los nombres antes de aprobar.
