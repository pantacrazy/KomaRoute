# 17. Auditoría arquitectónica antes de refactors

Cuando el proyecto ya tenga una implementación funcional avanzada, el agente no debe proponer refactors amplios sin antes auditar la arquitectura existente.

## 17.1 Obligatorio antes de cambios estructurales
Antes de refactorizar componentes importantes, el agente debe:
- identificar qué patrones ya existen aunque no estén nombrados explícitamente
- señalar qué partes del diseño actual funcionan bien y deben conservarse
- distinguir entre problema real y preferencia de estilo
- priorizar hallazgos por impacto y riesgo
- proponer primero el cambio mínimo efectivo

## 17.2 Patrones a evaluar cuando aporten valor real
El agente puede evaluar si existen o conviene reforzar:
- MVVM
- Command
- Strategy
- State
- Factory
- Repository
- Adapter
- Facade
- Cache / Lazy Loading

## 17.3 Regla de prudencia
No introducir un patrón solo por pureza arquitectónica.
Solo hacerlo si:
- reduce acoplamiento real
- simplifica evolución futura probable
- mejora testabilidad, rendimiento o claridad
- evita duplicación o condicionales crecientes

## 17.4 Formato esperado de auditoría
Si se pide revisión arquitectónica, el agente debe entregar:
- resumen ejecutivo
- hallazgos priorizados
- archivos implicados
- riesgo de cada problema
- cambio mínimo sugerido
- plan por fases pequeñas
## 17.5 Regla de preservación de comportamiento
En refactors de arquitectura, el agente debe preservar:
- comportamiento visible actual
- atajos y flujo de lectura existentes
- persistencia ya funcional
- rendimiento percibido o mejorarlo

Si un cambio arquitectónico implica alterar comportamiento visible, debe explicitarlo antes y justificarlo.
# 18. Señales de mala ubicación de lógica

El agente debe considerar sospechoso:
- ViewModels que leen archivos directamente
- code-behind con navegación o persistencia
- servicios de infraestructura decidiendo reglas de lectura
- condicionales grandes por modo de lectura repartidos por la UI
- configuración de usuario mezclada con estado efímero de sesión
- múltiples modelos duplicados sin razón entre capas