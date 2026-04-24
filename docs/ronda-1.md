# Ronda 1

## Objetivo
Replicar la esencia de CDisplay para construir un núcleo de lectura sólido:
- apertura rápida
- navegación fluida
- interfaz limpia
- persistencia local básica
- base arquitectónica extensible

---

# Alcance incluido

## Apertura de contenido
- abrir carpeta con imágenes
- abrir `.cbz`
- tratar `.zip` como contenedor válido si aplica
- soporte de drag and drop si no complica el núcleo

## Lectura
- mostrar primera página
- navegar siguiente/anterior
- fullscreen
- fit to screen
- fit to width
- zoom manual básico
- pan básico si existe zoom
- modo manga previsto o implementado si entra sin romper alcance

## Persistencia local
- recordar última página por archivo
- recordar último archivo abierto
- recientes si el costo es bajo

## Calidad técnica
- UI no bloqueante
- manejo básico de errores
- logs mínimos
- solución organizada por capas

---

# Alcance excluido
- biblioteca avanzada
- metadatos enriquecidos
- scraping
- nube
- OCR
- IA
- plugins
- PDF si complica el foco
- CBR/RAR si retrasa el núcleo

---

# Prioridades

## P0
- solución base compilable
- apertura de carpeta y CBZ
- enumeración correcta de páginas
- visualización de primera página
- navegación siguiente/anterior
- fullscreen
- persistencia de progreso

## P1
- fit modes
- zoom/pan
- recientes
- drag and drop
- modo manga
- caché y precarga mínima

## P2
- doble página
- miniaturas
- asociaciones de archivo
- refinamiento de rendimiento

---

# Criterios de aceptación

La ronda se considera lograda si:
1. la app abre carpetas de imágenes y CBZ
2. la primera página aparece sin bloqueos fuertes
3. la navegación se siente fluida
4. existe fullscreen
5. hay al menos modos básicos de ajuste
6. se recuerda progreso
7. la arquitectura sigue limpia y sin lógica atrapada en UI

---

# Entregables mínimos
- solución Avalonia creada
- proyectos por capas
- apertura de fuentes locales
- navegación funcional
- persistencia básica
- documentación técnica inicial

---

# Qué no hacer en esta ronda
- reescribir por perfeccionismo
- meter demasiados formatos
- construir biblioteca avanzada
- meter dependencias innecesarias
- diseñar un framework genérico enorme

---

# Salida esperada
Una app de escritorio multiplataforma, funcional y mantenible, que ya se sienta como un lector serio aunque todavía no sea un producto completo.
