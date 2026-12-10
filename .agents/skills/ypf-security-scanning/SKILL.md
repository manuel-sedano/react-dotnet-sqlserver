---
name: ypf-security-scanning
description: "Guía el proceso obligatorio de seguridad de YPF: configurar AppScan (SAST en build, DAST en release), SonarQube y Pentest, las solicitudes ServiceNow a los grupos correctos, los Assets Groups y la lógica de compuerta (vulnerabilidad alta/crítica con más de 90 días bloquea el deploy). Úsalo SIEMPRE que se prepare un pipeline de build/release, se hable de escaneo de seguridad, vulnerabilidades, AppScan, SonarQube, Pentest, compuertas de calidad o puesta en producción en YPF."
---

# Detección de Vulnerabilidades y Escaneo de Código — YPF

Toda aplicación con código en un repositorio de YPF debe pasar por: **AppScan** (SAST + DAST), **SonarQube** y **Pentest** previo a producción. Grupos de ServiceNow y datos de contacto en `references/servicenow-groups.md`; lógica de compuerta en `references/gate-logic.md`.

## AppScan
- **SAST (caja blanca):** escaneo estático del código durante el **build** (pipeline de build), parámetro *Source Code Only (Simples)*; genera el archivo **IRX**.
- **DAST (caja negra):** escaneo dinámico durante el **release** (pipeline de release).
- Usar **siempre el template de pipeline de build** de Ingeniería de Software (genera IRX, ejecuta SAST y crea el proyecto SonarQube automáticamente).
- Tras cada compilación, validar el **log resultante** (errores de armado del IRX → notificar a Ing. de Software).
- Las apps se organizan en **Assets Group / Business Unit / Business Impact**.

## SonarQube
- Toda app debe tener su proyecto en SonarQube (se crea automáticamente si se usa el template de build).
- Tratar/remediar hallazgos por severidad (mayor a menor). Responsable: equipo de desarrollo.

## Pentest
- Antes de la puesta en producción, solicitar el Pentest al área de seguridad correspondiente.

## Lógica de compuerta (gate)
Al desplegar un artefacto a cualquier ambiente:
1. Se toman todas las vulnerabilidades del artefacto.
2. Se **descartan** las de la **línea base** (si existe).
3. Se **descartan** las de **menos de 90 días** desde su primera detección.
4. Si en el resultante queda **al menos una vulnerabilidad ALTA o CRÍTICA → la compuerta BLOQUEA el despliegue.**

> Recomendación: tras compilar, revisar AppScan. Ante nuevas vulnerabilidades, **planificar la remediación dentro de los 3 meses** (antes de que cuenten para la compuerta).

## Falsos positivos
Solicitar mesa de trabajo a los grupos de Ingeniería de Desarrollo y Ciberseguridad de Aplicaciones y Datos para argumentar y setear la vulnerabilidad como **"Ruido"**. Todo cambio de estado lo realiza Ciberseguridad Infraestructura de Aplicaciones.

## Flujo de solicitudes (ServiceNow)
Proyecto/repo en Azure DevOps Cloud, service connection de AppScan, permisos SonarQube, alta de Assets Group, acceso a AppScan Cloud — cada uno va a un grupo específico de ServiceNow. Ver `references/servicenow-groups.md`. Datos a indicar habitualmente: USR ID, Nombre y Apellido, Mail YPF, Assets Group / Business Unit, Business Impact según corresponda.
