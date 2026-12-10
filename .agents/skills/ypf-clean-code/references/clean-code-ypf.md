# Clean Code YPF — Catálogo de code smells (referencia)

Extracto depurado del lineamiento "Generales" de YPF. Fuente declarada: libro *Clean Code* de Robert C. Martin y *Guidelines for Secure Coding*.

## Generales

- **Múltiples idiomas en un archivo fuente:** idealmente un solo lenguaje por archivo. Si es inevitable mezclar (CS con snippets de HTML/JS/XML), minimizar el impacto.
- **El comportamiento obvio debe implementarse:** una función `stringToDay("Lunes")` debería aceptar también "lunes", "LUNES" y abreviaciones razonables.
- **Comportamiento correcto en los extremos:** tomarse el tiempo de entender límites y casos borde; que pasen algunas pruebas no garantiza todo el código.

## Duplicación
La repetición obliga a modificar en varios lugares y multiplica errores. Eliminar duplicación es parte del código limpio.

## Código muerto / comentado
- Código muerto: bloques que nunca se ejecutan (ej. un `if` imposible). Las pruebas unitarias completas ayudan a detectarlos.
- Código comentado: se vuelve obsoleto, contamina y distrae. Borrarlo; el VCS lo recuerda.

## Inconsistencia y desorden
Mantener un mismo estilo a lo largo del desarrollo mejora legibilidad y mantenibilidad. Si algo está mal hecho, corregirlo en vez de imitarlo por consistencia.

## Acoplamiento artificial
Evitar, por ejemplo, definir un enum general dentro de una clase específica. Diseñar dónde va cada pieza.

## Intención oculta / variables explicativas
El código debe ser tan expresivo como sea posible. Nombres abreviados lo hacen casi imposible de entender. Usar nombres largos y explicativos que comuniquen la intención.

## Funciones: ejemplo de refactor por nivel de abstracción
Una función que dibuja una línea HR mezclando "tamaño de la línea" con "sintaxis de HTML" debe separarse: un módulo `HtmlTag` para la sintaxis y la noción de `extraDashes` para el tamaño. Separar niveles de abstracción es de las tareas más importantes (y difíciles) del refactor.

## Navegación transitiva (Ley de Demeter)
Si `A` usa `B` y `B` usa `C`, los clientes de `A` no deberían conocer a `C`. `a.getB().getC().doSomething()` genera rigidez. Preferir `a.doSomething()` que internamente delega `getB().doSomething()` → `getC().doSomething()`.

## Nombres ambiguos / largos
`doRename()` no dice qué hace; mejor `renamePageAndOptionallyAllReferences()` aunque sea largo. La longitud del nombre debe ser proporcional a su alcance.

## Evitar codificaciones (notación húngara)
Prefijos `m_`, `f_`, `d_` ya no aportan en IDEs modernos. Mantener el código libre de esa contaminación.

## Comentarios bien escritos
Si vale la pena comentarlo, vale la pena hacerlo bien: gramática y puntuación correctas, breve, sin divagar, sin decir lo obvio. Reservar comentarios para notas técnicas sobre código y diseño.
