---
name: ypf-clean-code
description: "Aplica los lineamientos de código limpio de YPF (basados en 'Clean Code' de Robert C. Martin) al escribir, refactorizar o revisar código. Úsalo SIEMPRE que se escriba, refactorice o revise código para un proyecto YPF, o cuando aparezcan nombres de funciones/variables, tamaño de funciones, comentarios, code smells, números mágicos, duplicación o TDD — aun si el usuario no dice 'clean code' explícitamente."
---

# Código Limpio — YPF

Lineamientos de Clean Code adoptados por Ingeniería de Software de YPF (referencia: *Clean Code*, Robert C. Martin). Aplican a todo desarrollo. Para el catálogo completo con ejemplos antes/después, ver `references/clean-code-ypf.md`.

## Principios rectores

- **Regla del boy scout:** deja el código mejor de lo que lo encontraste.
- **Alta cohesión, bajo acoplamiento:** módulos pequeños y cohesivos; el acoplamiento dificulta pruebas y modularización (clave en microservicios).
- **Estructura sobre convención:** no "así se hizo siempre"; apuntar a soluciones seguras, mantenibles y escalables.
- **Consistencia:** si desarrollás de cierta manera, hacelo siempre así. Consistente ≠ mal hecho.

## Checklist de revisión

### Funciones
- Hacen **una sola cosa** y descienden **un solo nivel de abstracción**.
- **≤3 argumentos** (0 es ideal; >3 → revisar). Evitar **argumentos de salida** y **argumentos booleanos** (delatan que la función hace más de una cosa).
- Eliminar **funciones muertas** (nunca invocadas) — el control de versiones las recuerda.
- Encapsular condicionales: `if (shouldBeDeleted(timer))` mejor que `if (timer.hasExpired() && !timer.isRecurrent())`.
- Evitar condicionales negativos: `if (buffer.shouldCompact())` mejor que `if (!buffer.shouldNotCompact())`.

### Nombres
- **Descriptivos e inequívocos**; los nombres son el 90% de la legibilidad.
- Longitud acorde al alcance (`i,j,k` solo en bloques cortos ≤5 líneas).
- Seguir **convenciones existentes** del lenguaje/framework (ej. `ToString`, sufijo `Attribute`).
- **Sin notación húngara** ni prefijos de tipo/alcance (`m_`, `f_`, `d_`).

### Comentarios
- No metadatos (autor, fecha) — eso vive en el control de versiones.
- Sin comentarios **obsoletos**, **redundantes** (`i++; // incrementar i`) ni mal escritos.
- **Borrar código comentado**: el VCS lo recuerda.

### Code smells a eliminar
- **Duplicación** de código.
- **Código muerto** (bloques que nunca se ejecutan).
- **Números mágicos** → constantes nombradas (centralizadas si son de uso común; al inicio de la clase si son exclusivas).
- **Navegación transitiva** (`a.getB().getC().doSomething()`) → delegar (`a.doSomething()`).
- **Acoplamiento artificial**, **intención oculta**, **desorden**, **inconsistencia**.

### TDD (3 reglas)
1. No escribir código productivo sin un test unitario que falle primero.
2. No escribir en el test más de lo necesario para que falle.
3. No escribir más código productivo del necesario para pasar el test.

## Al revisar código
Señala cada hallazgo citando la regla (ej. "función con 5 argumentos → reducir a ≤3", "número mágico `50` → constante `CST_OVERTHRESHOLD`"). Propón el refactor concreto. Si vas a tocar código existente que viola los lineamientos, corrígelo (boy scout) en vez de replicar el patrón.
