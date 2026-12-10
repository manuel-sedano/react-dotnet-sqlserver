# Códigos HTTP — subconjunto aplicable (referencia YPF)

| Código | Nombre | Uso |
|---|---|---|
| 200 | OK | Operación exitosa |
| 201 | Created | Creación exitosa de un recurso |
| 204 | No Content | Borrado exitoso de un recurso |
| 400 | Bad Request | Parámetros o cuerpo no corresponden con lo esperado |
| 401 | Unauthorized | Cliente no autenticado (falta token o expiró) |
| 403 | Forbidden | Cliente no autorizado |
| 404 | Not Found | Recurso no encontrado |
| 405 | Method Not Allowed | Verbo/método no soportado por la API |
| 409 | Conflict | Se intentó crear un recurso que ya existe |
| 500 | Internal Server Error | La ejecución de la API falló |

Regla general: 4xx = el cliente hizo mal la invocación; 5xx = problema del servidor.
