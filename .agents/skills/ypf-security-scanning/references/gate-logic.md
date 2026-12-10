# Lógica de compuerta AppScan — YPF (referencia)

Pseudocódigo de evaluación al desplegar a cualquier ambiente:

```
vulns = todas_las_vulnerabilidades(artefacto)
vulns -= linea_base            # si existe
vulns -= vulns_con_antiguedad(< 90 dias)   # primera deteccion < 90 dias
if any(v.severidad in {"alta", "critica"} for v in vulns):
    bloquear_despliegue()
else:
    permitir_despliegue()
```

- Activación de compuertas: automática para apps de fase 1; gradual/automática en fase 2 una vez regularizados los pipelines de build.
- Remediar vulnerabilidades nuevas dentro de los **3 meses** (antes de que superen los 90 días y cuenten para la compuerta).
