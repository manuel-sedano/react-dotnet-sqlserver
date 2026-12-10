---
name: powershell-compatibility
description: Reglas para generar comandos CLI en entornos Windows que usan PowerShell. Evita constructos no soportados por PowerShell 5.x (&&, ||, bash/sh) y fuerza alternativas compatibles.
---

# Compatibilidad con PowerShell Windows

## Overview

El entorno de ejecución utiliza **PowerShell Windows** (versión 5.x o superior). PowerShell 5.x **no soporta** los operadores de shell `&&` ni `||`, por lo que es obligatorio evitarlos al generar comandos.

## Reglas

Antes de generar cualquier comando, asumir PowerShell salvo indicación explícita de Bash/Linux.

### PROHIBIDO

No usar nunca:

- `&&`
- `||`
- `bash`
- `sh`
- scripts Linux
- comandos de shell Unix a menos que se soliciten explícitamente

### Ejemplos incorrectos

```powershell
cd carpeta && dotnet build
```

### Formas correctas

Usar una de las siguientes opciones:

1. Cambiar de ubicación y ejecutar por separado:

```powershell
Set-Location SOLUCION-NAME
dotnet build Backend.sln
```

2. Usar `cd` y ejecutar en una línea con punto y coma:

```powershell
cd SOLUCION-NAME; dotnet build Backend.sln
```

3. Referenciar la ruta directamente:

```powershell
dotnet build .\SOLUCION-NAME\Backend.sln
```

## When to Apply

Aplicar siempre que se solicite:
- Compilar soluciones .NET
- Ejecutar migraciones de EF Core
- Correr tests
- Cualquier comando de CLI en Windows
- Construir pipelines o scripts de automatización para este entorno

## Instructions

1. Verificar que el comando propuesto sea válido en PowerShell Windows.
2. Preferir `Set-Location` o `cd` seguido de punto y coma en lugar de `&&`.
3. Cuando sea posible, usar rutas relativas con `.\` para referir archivos.
4. Si el usuario pide explícitamente Bash/Linux, entonces sí se pueden usar `&&`, `||` y scripts shell.
