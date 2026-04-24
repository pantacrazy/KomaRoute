# 6. Skills y split-agents

## 6.1 `desktop-apps`

Usar cuando el trabajo toque:

- vistas/layout;
- navegación de ventana/pantallas;
- UX de escritorio;
- estados visuales;
- comandos y atajos;
- accesibilidad básica;
- flujo de lectura.

No usarla para decidir dominio, persistencia, parsing ni contratos de infraestructura.

## 6.2 `split-agents` / división de trabajo

Cuando una tarea sea grande, dividirla por responsabilidades claras antes de ejecutar.

### Dividir si

- requiere leer 4+ archivos para entender contexto;
- mezcla auditoría + implementación + verificación;
- toca módulos independientes;
- puede analizarse en paralelo sin bloquear el camino crítico;
- hay riesgo de inflar contexto innecesariamente.

### No dividir si

- el cambio es mecánico y de un solo archivo;
- la siguiente acción depende directamente del resultado;
- la coordinación cuesta más que la tarea;
- el usuario pidió explícitamente una intervención pequeña y directa.

### Roles recomendados

- **Explorer**: leer código y responder preguntas concretas. No edita.
- **Worker**: implementa cambios con ownership de archivos claro.
- **Verifier**: revisa build/tests/riesgos contra criterios concretos.

### Reglas de coordinación

- Definir ownership de archivos para evitar conflictos.
- No duplicar trabajo entre agentes.
- No delegar trabajo bloqueante si puede resolverse localmente más rápido.
- Integrar resultados con revisión crítica; no aceptar conclusiones sin evidencia.

---
