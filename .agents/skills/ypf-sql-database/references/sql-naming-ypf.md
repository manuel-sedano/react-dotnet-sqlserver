# Formas normales y naming SQL — YPF (referencia)

## Primera Forma Normal (1FN)
Sin atributos multi-valor ni grupos de repetición.
- Mal: `Proveedor(IdProveedor, IdRepresentantes="567,235,678")` o columnas `IdRepresentante1/2/3`.
- Bien: tabla asociativa `RepresentanteProveedor(IdProveedor PK, IdRepresentante PK)`.

## Segunda Forma Normal (2FN)
1FN + todo campo no clave depende de TODA la clave primaria.
- En `ValoracionCompetencia(IdEmpleado PK, IdCompetencia PK, Nombre, Competencia, Valor)`, `Nombre` depende solo de `IdEmpleado` y `Competencia` solo de `IdCompetencia` → separar en `Empleado`, `Competencia` y `ValoracionCompetencia(IdEmpleado, IdCompetencia, Valor)`.

## Tercera Forma Normal (3FN)
2FN + sin dependencias transitivas.
- En `Equipo(IdEquipo PK, IdPropietario FK, NumeroSerie, NombrePropietario)`, `NombrePropietario` depende de `IdPropietario` (no de la PK) → moverlo a `Empleado`.

## Resumen de naming
- PascalCase, sin `_`, sin acentos/ñ, sin palabras reservadas.
- Tabla: sustantivo singular. Asociativa: naturaleza de la relación.
- Vista: nombre representativo del resultado o de la totalización.
- Campo ID: `Id` + tabla. FK: `Id` + naturaleza de la relación.
- SP: `[Prefijo_]Entidad_Accion` con Accion ∈ {Select, Insert, Update, Delete}.
