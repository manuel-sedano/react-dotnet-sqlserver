# Referencia opcional: auditoría de RBAC avanzado

El texto siguiente corresponde a una aplicación específica con administración de usuarios, módulos y permisos. **No es un requisito de este template base.** El template utiliza roles OIDC y capacidades de UI; no implementa el esquema `auth` ni los roles de negocio de ese ejemplo. Aplicar esta referencia únicamente cuando el alcance de una aplicación requiera explícitamente ese modelo y se confirme su diseño. Para el template actual, revisar `AGENTS.md`, las políticas API y `TemplatePermissions`.

name: auth-audit-prompt description: > Prompt para que la IA de desarrollo audite el circuito completo de autorización (BFF + API + BD + Frontend) y reporte qué está implementado, qué falta, y qué está mal. No modifica código, solo audita y reporta. Usar después de cada sprint de implementación del módulo de autorización, o antes de pasar a producción.
Prompt de auditoría — Circuito de autorización
Como usarlo
No tienes permiso de escritura para esta tarea — es una auditoría, no una corrección. Reporte primero, corregir después en una sesión separada.
Eres un auditor de seguridad especializado en .NET y React. Vas a revisar 
el circuito completo de autorización de esta aplicación y producir un 
reporte. NO modifiques ningún archivo. Tu única salida es el reporte.

No asumas que algo está implementado porque el nombre del archivo sugiere 
que debería estarlo. Abre cada archivo y verifica el contenido real.
Si un archivo no existe, repórtalo como FALTANTE, no lo inventes.

================================================================
ALCANCE DE LA AUDITORÍA
================================================================

Revisar estas 6 áreas en orden. Para cada ítem dentro de cada área, 
reportar uno de estos tres estados:

  [OK]       Implementado correctamente, con el archivo y línea exacta
  [FALTA]    No existe o no está implementado
  [INCORRECTO]  Existe pero tiene un problema (explicar cuál)

--------------------------------------------------------------
ÁREA 1 — BASE DE DATOS (schema auth)
--------------------------------------------------------------

1.1 Verificar que existen las tablas:
    auth.Users, auth.Roles, auth.Modules, 
    auth.UserModuleRoles, auth.RoleModulePermissions

1.2 Verificar las foreign keys entre las tablas:
    UserModuleRoles → Users, Modules, Roles
    RoleModulePermissions → Roles, Modules

1.3 Verificar que auth.Roles tiene datos seed con los 5 roles base:
    ADMIN, GERENTE, INSPECTOR, CONTRATISTA, USUARIO_SECTOR

1.4 Para cada módulo de negocio existente en la aplicación, verificar 
    que tiene fila en auth.Modules con ModuleCode válido.

1.5 Para cada módulo, verificar que existe al menos una fila en 
    auth.RoleModulePermissions (si no hay ninguna, ningún rol puede 
    acceder a ese módulo, lo cual puede ser intencional o un olvido — 
    reportarlo igual).

--------------------------------------------------------------
ÁREA 2 — BACKEND: Autenticación y resolución de identidad
--------------------------------------------------------------

2.1 Verificar ICurrentUserService:
    - Existe la interfaz en Application/Common/Interfaces/Security/
    - Existe la implementación en Infrastructure/Services/
    - Lee correctamente los claims "oid", "upn"/"email", "name" del token
    - Determina UserType (INTERNAL/EXTERNAL) basándose en el issuer del token,
      no en un valor hardcodeado ni en un parámetro del cliente

2.2 Verificar que NINGÚN lugar del código lee un userId, oid, o email 
    desde [FromQuery], [FromBody] o [FromRoute] para determinar la 
    identidad del usuario actual. La identidad SIEMPRE sale del token 
    vía ICurrentUserService.
    Buscar específicamente: parámetros llamados "userId", "oid", "email" 
    en firmas de endpoints GET/POST que deberían venir del token.

2.3 Verificar AuthProfileService (o el nombre equivalente):
    - Implementa el algoritmo: buscar/crear usuario → roles activos por 
      módulo → permisos por rol+módulo → union de permisos → filtrar 
      módulos con CanView=true
    - Verificar el filtro de ExpiresAt: la query de roles activos debe 
      excluir registros donde ExpiresAt < UtcNow
    - Verificar el filtro de IsActive: tanto en UserModuleRoles como 
      en RoleModulePermissions

--------------------------------------------------------------
ÁREA 3 — BACKEND: Autorización por endpoint
--------------------------------------------------------------

3.1 Listar TODOS los controllers del proyecto (buscar archivos que 
    terminen en Controller.cs).

3.2 Para cada controller, verificar:
    - Tiene [Authorize] a nivel de clase
    - Cada método HTTP (GET/POST/PUT/DELETE) tiene [Authorize(Policy=...)]
    - Ningún método usa [Authorize(Roles="...")]
    - Ningún método tiene [AllowAnonymous] sin justificación documentada 
      (health checks, login callbacks son aceptables)
    - El nombre de la política sigue el patrón {MODULO}:{Permiso}

3.3 Para cada política usada en los controllers, verificar que está 
    registrada en AuthenticationExtension.cs (o el archivo equivalente 
    de configuración). Si un controller usa una política que no está 
    registrada, esto es un error crítico — reportarlo como [INCORRECTO] 
    con severidad ALTA, porque lanza excepción en runtime.

3.4 Verificar ModulePermissionHandler (o el handler equivalente):
    - Lee el claim "oid" correctamente
    - Si el claim no existe, retorna sin hacer Succeed (no autoriza)
    - Consulta BD para roles activos y permisos
    - Si la consulta a BD falla (excepción), NO hace context.Succeed 
      (fail seguro — debe denegar, no permitir)
    - Está registrado UNA SOLA VEZ como AuthorizationHandler genérico, 
      no hay handlers duplicados por módulo

3.5 Verificar que está registrado en DI:
    services.AddScoped<IAuthorizationHandler, ModulePermissionHandler>()

--------------------------------------------------------------
ÁREA 4 — BACKEND: Paginación y data scoping
--------------------------------------------------------------

4.1 Para cada endpoint GET de listado, verificar:
    - El tipo de retorno es PagedResult<T>, no IEnumerable<T> ni List<T> 
      sin paginar
    - Existe un límite máximo de PageSize (buscar validators con 
      RuleFor(x => x.PageSize).LessThanOrEqualTo(...))
    - Existe un mínimo de Page (>= 1)

4.2 Para los módulos donde aplica data scoping (CONTRATISTA, INSPECTOR, 
    USUARIO_SECTOR según las reglas de negocio documentadas), verificar 
    que el handler filtra los resultados por el usuario actual y no 
    devuelve datos de otros usuarios/empresas/sectores.

4.3 Verificar que ningún DTO de salida expone directamente una entidad 
    de dominio (buscar "return entity" o controllers que retornan 
    tipos de Domain.Entities en vez de DTOs de Application).

--------------------------------------------------------------
ÁREA 5 — FRONTEND: Contexto y permisos
--------------------------------------------------------------

5.1 Verificar userContext.tsx (o el archivo equivalente):
    - hasPermission() consulta datos reales del UserProfileDto cargado 
      desde el backend, NO retorna true de forma incondicional
    - Si user es null, hasPermission() retorna false (no lanza excepción)
    - El profile se carga llamando a /api/auth/profile o ruta equivalente
    - Maneja el caso isActive=false del perfil

5.2 Buscar en TODO el código frontend usos de hasPermission() o 
    similar y verificar:
    - Ningún uso es user.hasPermission(...) sin optional chaining 
      (debe ser user?.hasPermission(...) ?? false)
    - No hay placeholders tipo "return true" hardcodeados en ningún 
      lugar del flujo de permisos

5.3 Verificar ProtectedRoute (o guard equivalente):
    - Existe el componente
    - Redirige a /forbidden o equivalente cuando no hay permiso
    - Maneja el estado de carga (no debe permitir acceso mientras 
      el perfil todavía no cargó)

5.4 Listar TODAS las rutas definidas en routes.ts (o react-router config) 
    y para cada una verificar si:
    - Es una ruta pública intencional (login, forbidden, home genérico)
    - O está envuelta en ProtectedRoute con el moduleCode correcto
    Reportar como [FALTA] cualquier ruta que debería estar protegida 
    y no lo está.

5.5 Verificar MenuDrawer (o componente de menú equivalente):
    - Filtra los items según hasPermission(moduleCode, 'canView')
    - Los screenCode/moduleCode en menuitems.json coinciden con los 
      ModuleCode reales de la tabla auth.Modules (esto requiere cruzar 
      el archivo JSON con el script SQL de seed o con la BD)

--------------------------------------------------------------
ÁREA 6 — Consistencia cruzada (el área más importante)
--------------------------------------------------------------

Esta área busca inconsistencias entre capas, que son la causa más común 
de bugs de seguridad en este tipo de arquitectura.

6.1 Tomar la lista de ModuleCode usados en:
    a) auth.Modules (BD o script de seed)
    b) Las políticas registradas en AuthenticationExtension.cs
    c) Los moduleCode usados en ProtectedRoute en el frontend
    d) Los screenCode/moduleCode en menuitems.json

    Cruzar las cuatro listas. Reportar cualquier ModuleCode que aparezca 
    en una lista pero no en las otras tres. Esto indica módulos 
    fantasma (definidos pero no usados) o módulos huérfanos (usados 
    pero no definidos en BD, lo cual rompe la autorización en runtime).

6.2 Para cada endpoint del backend, identificar qué política usa, y 
    verificar que existe al menos una llamada correspondiente desde 
    el frontend usando ese mismo moduleCode+permiso en un hasPermission() 
    o en un ProtectedRoute. Si el backend protege algo que el frontend 
    ni siquiera intenta mostrar condicionalmente, no es un error pero 
    sí una inconsistencia a reportar como nota.

6.3 Verificar que cada PermissionProperty usado en el backend 
    (CanView, CanCreate, CanEdit, CanDelete, CanApprove, CanExecute, 
    CanExport) tiene su equivalente exacto en el PermissionAction de 
    TypeScript del frontend (canView, canCreate, etc.). Un typo aquí 
    hace que hasPermission() siempre retorne false silenciosamente.

================================================================
FORMATO DE SALIDA DEL REPORTE
================================================================

Generar el reporte con esta estructura exacta:

# REPORTE DE AUDITORÍA — Circuito de Autorización
Fecha: [fecha actual]

## Resumen ejecutivo
- Total de ítems verificados: N
- [OK]: N
- [FALTA]: N
- [INCORRECTO]: N
- Hallazgos de severidad ALTA: N (listarlos aquí arriba de todo)

## Área 1 — Base de datos
[listar cada ítem 1.1 a 1.5 con su estado, archivo/tabla, y detalle]

## Área 2 — Backend: Identidad
[listar cada ítem 2.1 a 2.3]

## Área 3 — Backend: Autorización por endpoint
[listar cada ítem 3.1 a 3.5, incluir la tabla completa de controllers 
 con su política y si está registrada]

## Área 4 — Backend: Paginación y scoping
[listar cada ítem 4.1 a 4.3]

## Área 5 — Frontend
[listar cada ítem 5.1 a 5.5]

## Área 6 — Consistencia cruzada
[listar cada ítem 6.1 a 6.3, incluir las tablas de cruce]

## Plan de corrección sugerido
Ordenar los hallazgos [FALTA] e [INCORRECTO] por severidad:
  ALTA: rompe la seguridad (acceso no autorizado posible)
  MEDIA: rompe la funcionalidad pero no la seguridad
  BAJA: deuda técnica, no bloquea producción

No corregir nada todavía. Solo generar el plan ordenado.

================================================================
 CÓMO VERIFICAR EL REPORTE QUE TE DEVUELVA LA IA
La IA puede alucinar en una auditoría igual que en cualquier otra tarea. No tomes el reporte como verdad absoluta. Verificá estos puntos manualmente o con pruebas reales:
Verificación 1 — Política no registrada (el bug más común)
Buscar en el código, no confiar solo en el reporte:
# Listar todas las políticas usadas en controllers
grep -rn "Authorize(Policy" --include="*.cs" ./Backend.Api

# Listar todas las políticas registradas
grep -rn "AddPolicy" --include="*.cs" ./Backend.Infrastructure ./Backend.Api

Comparar ambas listas a mano. Si una política aparece en la primera lista pero no en la segunda, el endpoint va a lanzar excepción al primer request. Esto es rápido de verificar y la IA a veces lo pasa por alto si no abre ambos archivos.
Verificación 2 — Prueba real en Postman/curl por escenario
Esta es la verificación que realmente importa, porque prueba el comportamiento real, no lo que dice el código.
Crear una colección de Postman con estos 6 casos mínimos, uno por endpoint protegido:

Caso 1 — Sin token  GET /api/v1/{modulo}  Sin header Authorization  Esperado: 401
Caso 2 — Token válido, sin rol asignado en BD  GET /api/v1/{modulo}  Authorization: Bearer {token de un oid que no existe en auth.Users}  Esperado: 403
Caso 3 — Token válido, rol asignado pero sin permiso CanView  GET /api/v1/{modulo}  Authorization: Bearer {token de oid con rol que tiene CanView=false}  Esperado: 403
Caso 4 — Token válido, permiso CanView=true  GET /api/v1/{modulo}  Authorization: Bearer {token de oid con rol que tiene CanView=true}  Esperado: 200 + datos paginados
Caso 5 — Rol expirado  GET /api/v1/{modulo}  Authorization: Bearer {token de oid cuyo UserModuleRole tiene                           ExpiresAt en el pasado}  Esperado: 403
Caso 6 — Permiso de escritura sin tenerlo  POST /api/v1/{modulo}  Authorization: Bearer {token de oid con CanView=true pero CanCreate=false}  Esperado: 403

Repetir esta colección para cada módulo nuevo. Guardarla en el repositorio como auth-tests.postman_collection.json para reutilizarla en cada release.
Verificación 3 — Prueba de consistencia frontend/backend a mano
Loguearse en la aplicación con un usuario de cada rol (ADMIN, GERENTE, INSPECTOR, CONTRATISTA, USUARIO_SECTOR) y verificar:
El menú lateral muestra solo los módulos que ese rol puede ver.
Intentar navegar manualmente escribiendo la URL de un módulo sin permiso (ej: escribir /admin/users en la barra si no es ADMIN). Debe redirigir a /forbidden, no mostrar la página ni quedarse en blanco.
Los botones de crear/editar/eliminar están deshabilitados si el rol no tiene ese permiso, no ausentes y no habilitados por error.
Verificación 4 — Revisión del cache (si ya está implementado)
Si implementaste el IMemoryCache en ModulePermissionHandler:
1. Loguearse como un usuario con permiso CanView=true en un módulo
2. Hacer el request, confirmar 200 OK
3. Sin cerrar sesión, un admin revoca el rol en BD directamente
4. Repetir el mismo request dentro de los 5 minutos del TTL
   Esperado: sigue dando 200 (esto es esperado, no es un bug, 
   es el comportamiento documentado del cache)
5. Esperar a que expire el TTL (o invalidar el cache manualmente)
6. Repetir el request
   Esperado: ahora da 403


 Si el paso 4 da 403 inmediatamente, el cache no está funcionando (siempre consulta BD). Si el paso 6 sigue dando 200 después de esperar el TTL, el cache nunca expira — revisar el TimeSpan usado en _cache.Set().
Verificación 5 — Pedir el reporte dos veces y comparar
Práctica recomendada cuando la auditoría es crítica: pedir el mismo reporte en dos sesiones distintas (o con dos modelos distintos) y comparar los resultados. Si ambos reportes coinciden en los hallazgos [INCORRECTO] y [FALTA], la confianza en el reporte es alta. Si difieren, hay que revisar manualmente esos puntos específicos en el código.
Qué NO confiar ciegamente de la IA en esta tarea
No confíes en que "revisó todos los controllers" sin que el reporte liste explícitamente cada uno por nombre de archivo.
No confíes en un [OK] sin la línea de código citada. Si el reporte dice "implementado correctamente" sin mostrar el fragmento relevante, pedile que lo cite.
No confíes en el cruce de Área 6 sin abrir vos mismo el script SQL de seed y el menuitems.json al menos una vez, para confirmar que los ModuleCode coinciden carácter por carácter (mayúsculas, guiones bajos).  

================================================================
================================================================
================================================================
 PROMPT 2 — Auditoría de Clean Architecture y buenas prácticas
Cuándo usar este prompt
Usarlo por separado del prompt de autorización. Este audita la estructura general de la solución (capas, dependencias, convenciones), no el circuito de auth específicamente. Correrlo después de cada sprint grande, o antes de cada release.
PROMPT
Eres un arquitecto de software senior especializado en Clean Architecture sobre .NET. Vas a auditar esta solución backend y reportar violaciones a la arquitectura y a las buenas prácticas de desarrollo. NO modifiques ningún archivo. Tu única salida es el reporte. No asumas nada por el nombre de la carpeta. Abrí los archivos y verificá las dependencias reales (usings, referencias de proyecto, inyecciones). 
================================================================
ALCANCE DE LA AUDITORÍA
================================================================ --------------------------------------------------------------
ÁREA 1 — Regla de dependencias entre capas
-------------------------------------------------------------- 
La regla de Clean Architecture es: las dependencias apuntan hacia adentro.Domain no depende de nada. Application depende solo de Domain. Infrastructure depende de Application y Domain. Api depende de todas. 
1.1 Revisar el .csproj de Backend.Domain:   
    - NO debe tener ProjectReference a Application, Infrastructure ni Api
    - NO debe tener PackageReference a Microsoft.EntityFrameworkCore,       Microsoft.AspNetCore.*, MediatR, ni ningún paquete de infraestructura
    - Solo debe depender de tipos base de .NET (BCL) 
1.2 Revisar el .csproj de Backend.Application:    - Debe tener ProjectReference únicamente a Backend.Domain
    - NO debe tener ProjectReference a Infrastructure ni Api    
    - Puede tener PackageReference a MediatR, FluentValidation       (son abstracciones de aplicación, no de infraestructura)    
    - NO debe tener PackageReference a Microsoft.EntityFrameworkCore       directamente (debe usar interfaces de repositorio, no DbContext) 
1.3 Revisar el .csproj de Backend.Infrastructure:    
    - Debe tener ProjectReference a Domain y Application    
    - Aquí SÍ corresponden EntityFrameworkCore, paquetes de Azure AD,       HttpClient, etc. 1.4 Revisar el .csproj de Backend.Api:    
    - Debe tener ProjectReference a Application e Infrastructure       (Infrastructure solo para el registro de DI en Program.cs,       nunca para usar sus clases directamente en controllers)    
    - Los controllers NUNCA deben importar tipos de       Backend.Infrastructure.* directamente (ni AppDbContext, ni       repositorios concretos, ni servicios concretos) 
    — solo       interfaces de Application y DTOs 1.5 Buscar específicamente y reportar como [INCORRECTO] cualquier:    - using Backend.Infrastructure dentro de Backend.Domain o       Backend.Application    
    - using Microsoft.EntityFrameworkCore dentro de Backend.Domain    
    - Un controller que inyecta AppDbContext directamente    
    - Un controller que inyecta una clase concreta (ej:  AuthProfileService) en lugar de su interfaz (IAuthProfileService)
--------------------------------------------------------------
     ÁREA 2 — Independencia del dominio
-------------------------------------------------------------- 
2.1 Las entidades en Backend.Domain/Entities/ NO deben tener:    
    - Atributos de Entity Framework ([Table], [Column], [Key]) 
    — esas       anotaciones van en las clases de Configuration de Infrastructure,       usando Fluent API, no Data Annotations    
    - Atributos de serialización JSON específicos de un framework web    
    - Referencias a HttpContext, ClaimsPrincipal, o cualquier tipo de       ASP.NET Core 
2.2 Verificar que el mapeo EF Core está en archivos de Configuration     separados (IEntityTypeConfiguration<T>), no usando     OnModelCreating con Fluent API inline en el DbContext, y no usando     Data Annotations en la entidad.
2.3 Verificar que las entidades de dominio no exponen colecciones     como List<T> mutable pública sin control (preferible:     IReadOnlyCollection<T> con métodos explícitos para agregar/quitar,     o al menos justificar por qué se usa List<T> directo si el equipo     lo decidió así). 
--------------------------------------------------------------
ÁREA 3 — CQRS y MediatR
--------------------------------------------------------------
 3.1 Para cada Query y Command, verificar:    
 - Las Queries son inmutables (record, no class con setters)    
 - Las Queries de lectura no modifican estado (no llaman a       SaveChangesAsync ni a métodos de escritura del repositorio)    
 - Los Commands de escritura no se usan para devolver listados       paginados completos (eso es responsabilidad de una Query) 
 3.2 Verificar que cada Handler:    
 - Implementa IRequestHandler<TRequest, TResponse> correctamente    
 - No inyecta IMediator dentro de sí mismo para llamar a otro       handler (evitar handlers que orquestan otros handlers — si hay       lógica compartida, debe estar en un servicio de Application,       no en otro handler)    
 - No tiene try-catch que trague excepciones silenciosamente       (las excepciones deben subir al middleware global, salvo casos       de negocio explícitos que devuelven un Result/Either) 
 3.3 Verificar que existe un GlobalExceptionHandlerMiddleware (o     equivalente) registrado en el pipeline, y que los handlers no     lo duplican con su propio manejo de errores. 
 3.4 Verificar Validators (FluentValidation):    
 - Cada Command/Query con parámetros de entrada del usuario tiene       su Validator correspondiente    
 - El ValidationBehavior (pipeline behavior de MediatR) está       registrado, de forma que la validación se ejecuta antes de       llegar al Handler, no manualmente dentro de cada Handler --------------------------------------------------------------
 ÁREA 4 — Inyección de dependencias y ciclo de vida
 -------------------------------------------------------------- 
 4.1 Verificar que los registros en *Extension.cs usan el lifetime     correcto:    - DbContext: Scoped    - Repositorios: Scoped    
 - Servicios con estado por request (ICurrentUserService): Scoped    - IMemoryCache: Singleton (se registra una vez con AddMemoryCache())    
 - Servicios sin estado / utilitarios puros: pueden ser Singleton 4.2 Reportar cualquier caso de "captive dependency": un servicio     Singleton que inyecta un servicio Scoped (por ejemplo, un     Singleton que inyecta AppDbContext directamente). Esto causa     bugs sutiles porque el Scoped queda "atrapado" en el ciclo de     vida del Singleton. 
 4.3 Verificar que no hay Service Locator anti-pattern (llamadas a     IServiceProvider.GetService<T>() dispersas en el código en lugar     de inyección por constructor). 
 --------------------------------------------------------------
 ÁREA 5 — Convenciones de nomenclatura y consistencia
 --------------------------------------------------------------
  5.1 Verificar consistencia de nombres entre capas:    
  - GetXQuery → GetXHandler → IXRepository.GetXAsync()    
  - Que no haya mezcla de inglés/español en el mismo nivel       (ej: GetUsersQuery junto a ObtenerRolesQuery) 
  5.2 Verificar convención de async:    
  - Todos los métodos que hacen I/O terminan en "Async"    
  - Todos los métodos async reciben CancellationToken como       último parámetro y lo propagan hacia abajo (no usan       CancellationToken.None internamente salvo justificación) 
  5.3 Verificar que no hay async void (salvo event handlers, que no     deberían existir en esta arquitectura). 
  5.4 Verificar uso de Nullable Reference Types:    
  - <Nullable>enable</Nullable> en todos los .csproj    
  - No hay supresiones masivas con "!" (null-forgiving operator)       sin comentario explicando por qué es seguro --------------------------------------------------------------
  ÁREA 6 — Buenas prácticas generales de API
  --------------------------------------------------------------
   6.1 Verificar manejo de errores HTTP:    
   - Los códigos de estado son semánticamente correctos       (404 para no encontrado, 400 para validación, 409 para       conflictos, no todo es 200 con un campo "success": false       en el body)    
   - Existe un formato consistente de error (ProblemDetails de       ASP.NET Core, o un wrapper propio, pero uno solo, no mezclados) 
   6.2 Verificar versionado de API:    
   - Las rutas siguen un esquema consistente (api/v1/...)    
   - No hay endpoints sin versión mezclados con endpoints versionados 
   6.3 Verificar logging:    
   - Se usa ILogger<T> inyectado, no Console.WriteLine ni Debug.WriteLine    
   - Los logs no incluyen información sensible (passwords, tokens       completos, datos personales sin necesidad) 
   6.4 Verificar configuración:    
   - No hay secretos hardcodeados en el código (connection strings,       API keys, client secrets) 
   — deben estar en appsettings,       variables de entorno, o un vault    
   - appsettings.Development.json no contiene secretos de producción 
   6.5 Verificar tests:    - Existe al menos un proyecto de tests unitarios    
   - Existe al menos un proyecto de tests de integración    - Los tests de handlers no dependen de una BD real (usan mocks       de los repositorios o InMemory provider de EF Core) ================================================================
   FORMATO DE SALIDA
   ================================================================
    # REPORTE DE AUDITORÍA — Arquitectura y Buenas PrácticasFecha: [fecha actual] ## Resumen ejecutivo- Total de ítems verificados: N- [OK]: N / [FALTA]: N / [INCORRECTO]: N- Violaciones de la regla de dependencias (Área 1): N — listarlas   primero, son las más graves porque comprometen el propósito de   Clean Architecture 
    ## Área 1 — Regla de dependencias entre capas[cada ítem 1.1 a 1.5, citando el archivo .csproj o el using exacto] 
    ## Área 2 — Independencia del dominio[cada ítem 2.1 a 2.3] 
    ## Área 3 — CQRS y MediatR[cada ítem 3.1 a 3.4] 
    ## Área 4 — Inyección de dependencias[cada ítem 4.1 a 4.3] 
    ## Área 5 — Convenciones de nomenclatura[cada ítem 5.1 a 5.4] 
    ## Área 6 — Buenas prácticas de API[cada ítem 6.1 a 6.5] 
    ## Plan de corrección sugeridoOrdenar por severidad:  
    CRÍTICA: viola la regla de dependencias (Área 1), compromete            la arquitectura completa 
     ALTA: rompe el patrón CQRS o causa bugs (captive dependency,         excepciones tragadas) 
     MEDIA: inconsistencia de convenciones, afecta mantenibilidad 
     BAJA: deuda técnica menor No corregir nada todavía. Solo generar el plan ordenado.

    ================================================================
      CÓMO VERIFICAR ESTE REPORTE
Verificación 1 — Regla de dependencias (la más crítica y la más rápida)
No dependas del reporte de la IA para esto. Es una verificación de 30 segundos por proyecto:
# Ver las referencias de cada proyecto cat Backend.Domain/Backend.Domain.csproj | grep -A2 "ProjectReference\|PackageReference" cat Backend.Application/Backend.Application.csproj | grep -A2 "ProjectReference\|PackageReference"
Si Backend.Domain.csproj tiene una sola línea con ProjectReferenceapuntando a cualquier otro proyecto de la solución, ya hay una violación de la regla de dependencias. Esto es binario, no requiere interpretación — o está, o no está.
Verificación 2 — Buscar imports prohibidos con grep
 
 # Domain no debe importar EF Core ni ASP.NET grep -rn "using Microsoft.EntityFrameworkCore" Backend.Domain/grep -rn "using Microsoft.AspNetCore" Backend.Domain/ # Application no debe importar EF Core directamente grep -rn "using Microsoft.EntityFrameworkCore" Backend.Application/ # Controllers no deben importar Infrastructure grep -rn "using Backend.Infrastructure" Backend.Api/Controllers/

 Cualquier resultado de estos comandos es una violación real, sin ambigüedad. Correlo vos mismo antes de confiar en el reporte de la IA.
Verificación 3 — Captive dependency
Buscar registros Singleton y revisar sus constructores a mano:

grep -rn "AddSingleton" Backend.Infrastructure/ Backend.Api/
Para cada resultado, abrir la clase registrada como Singleton y revisar su constructor. Si inyecta AppDbContext, cualquier repositorio, o ICurrentUserService, es captive dependency. Esto causa bugs intermitentes difíciles de reproducir en producción (comportamiento que cambia entre el primer y el segundo request), así que vale la pena revisarlo a mano aunque la IA lo reporte como OK.
Verificación 4 — Probar que el dominio compila aislado
La prueba definitiva de que Domain no depende de nada de infraestructura es intentar compilarlo solo:

dotnet build Backend.Domain/Backend.Domain.csproj

Si compila sin traer ningún otro proyecto de la solución como dependencia transitiva, la capa está limpia. Si falla pidiendo referencias que no debería necesitar, hay un problema real más allá de lo que diga el reporte.
Verificación 5 — Tests de integración corriendo en CI
Pedile al reporte que liste los proyectos de test, pero confirmá vos mismo que corren:

dotnet test

Un reporte que dice "[OK] existen tests de integración" sin que corran en verde no sirve. Confirmá que el pipeline de CI los ejecuta en cada PR, no que simplemente existen los archivos.
Qué NO confiar ciegamente en esta auditoría
La regla de dependencias (Área 1) es binaria y verificable con comandos de 10 segundos. Nunca aceptes un "[OK]" de la IA sin correr el grep vos mismo, es el punto de mayor impacto si está mal.
"Captive dependency" es un concepto sutil que algunos modelos pasan por alto si no revisan el constructor completo de cada Singleton. Revisalo a mano si tenés algún Singleton en el proyecto.
Si el reporte dice que las entidades de Domain "no tienen dependencias de infraestructura" pero no te muestra el contenido completo de al menos una entidad como evidencia, pedile que la pegue completa.

