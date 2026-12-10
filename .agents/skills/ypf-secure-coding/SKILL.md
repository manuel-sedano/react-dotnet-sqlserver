---
name: ypf-secure-coding
description: "Aplica el checklist de código seguro de YPF (OWASP Top 10, OIDC/OAuth2 con Azure AD, validación de entrada, manejo de sesión, criptografía, logging y auditoría) al diseñar o revisar autenticación, autorización, manejo de datos sensibles o cualquier superficie expuesta. Úsalo SIEMPRE que aparezca login, tokens, permisos, roles, cifrado, validación de entrada, cookies o sesiones en un proyecto YPF."
---

# Código Seguro — YPF

Buenas prácticas de código seguro exigidas por Ingeniería de Software de YPF. Referencias: OWASP Top 10 y *Guidelines for Secure Coding*.

## Prácticas obligatorias
- **Diseñar la seguridad ANTES de escribir código.** No dejar autenticación/autorización para el final.
- Usar las herramientas de CI/CD provistas por YPF y analizar el código con sus herramientas de calidad/seguridad (ver `ypf-security-scanning`).
- Verificar cumplimiento de **OWASP Top 10**.

## Checklist

### Validación de entrada
- No confiar en los datos de entrada; **centralizar** la validación.
- **No confiar en la validación del lado del cliente.**
- Restringir, rechazar y sanear la entrada: validar **tipo, longitud y formato**.

### Autenticación
- Usar los métodos provistos por YPF (**OIDC**).
- Particionar la app por área **anónima / identificada / autenticada**.
- **No almacenar credenciales.**
- Cifrar canales de comunicación (**HTTPS**).

### Autorización
- Usar los métodos provistos por YPF (**OAuth2**).
- **Principio de mínimos privilegios.**
- Autorización granular (roles y funciones).
- Restringir el acceso directo de usuarios a los recursos del sistema; validar siempre; proteger métodos y recursos confidenciales.
- Protegerse contra **CSRF**.

### Manejo de sesión
- Idealmente, aplicaciones **session-less** (especialmente APIs).
- Crear el identificador de sesión en el servidor; terminar sesión con el logout; generar un nuevo identificador al reiniciar sesión.
- Atributo **`secure`** en cookies transmitidas por TLS.

### Criptografía
- Cifrado **en tránsito y en reposo**; protocolos estándar.
- Mantener los datos sin cifrar lo más cerca posible de su uso; **ciclar llaves** periódicamente.

### Logging y auditoría
- Identificar comportamiento malicioso; auditar y registrar la actividad en **todos los niveles**.

### Codificación de salida
- Codificaciones estándar (XML/JSON), validación de esquemas y **headers de seguridad** (ver `ypf-http-security-headers`).

## Contexto de identidad YPF
El proveedor de identidades para apps en la nube es **Azure Active Directory (Azure AD)** con **OAuth 2.0**. El **STS de YPF** firma los JWT con clave privada; las APIs los validan con la clave pública. El STS entrega un *access token* y un *refresh token* (validez por defecto 1 hora). Para diseño de APIs ver `ypf-rest-api-design`.
