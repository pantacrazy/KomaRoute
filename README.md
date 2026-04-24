# MangaReader

Lector de manga/cómics de escritorio, inspirado en la experiencia de rapidez y simplicidad de CDisplay, pero diseñado desde el inicio para ser **multiplataforma**, extensible y guiado por rondas de desarrollo bien delimitadas.

## Estado actual
El proyecto está en fase de definición y arranque técnico.

La **Ronda 1** se centra en construir el núcleo del lector:
- apertura rápida de contenido local
- navegación fluida
- experiencia de lectura limpia
- persistencia local básica
- arquitectura preparada para crecer

## Objetivo de producto
Construir una aplicación que permita abrir un cómic y empezar a leer casi de inmediato, con la menor fricción posible y sin ruido innecesario en la interfaz.

## Principios del proyecto
- rapidez percibida
- simplicidad de uso
- separación clara entre lógica y UI
- base técnica mantenible
- compatibilidad multiplataforma
- crecimiento por rondas, no por acumulación caótica de features

## Stack decidido
- **Lenguaje:** C#
- **UI:** Avalonia
- **Arquitectura:** capas + MVVM
- **Persistencia inicial:** JSON o SQLite según necesidad real
- **Testing:** unit tests en Domain y Application como mínimo

## Estructura prevista
```text
/
  AGENTS.md
  README.md
  docs/
    vision.md
    roadmap.md
    ronda-1.md
    architecture.md
    decisions/
  src/
    MangaReader.Domain/
    MangaReader.Application/
    MangaReader.Infrastructure/
    MangaReader.Presentation.Avalonia/
  tests/
    MangaReader.Domain.Tests/
    MangaReader.Application.Tests/
    MangaReader.Infrastructure.Tests/
  assets/
  tools/
  .engram/
```

## Alcance de la Ronda 1
Incluye:
- abrir carpetas con imágenes
- abrir archivos CBZ
- enumerar páginas correctamente
- mostrar primera página
- navegación siguiente/anterior
- fullscreen
- fit to screen
- fit to width
- zoom básico
- persistencia de progreso
- caché y precarga mínima
- modo manga si no rompe alcance

No incluye:
- nube
- OCR
- IA
- scraping
- catálogo online
- biblioteca avanzada
- plugins
- móvil
- demasiados formatos desde el inicio

## Convenciones de trabajo
- mantener el proyecto compilando
- avanzar en pasos pequeños
- no mezclar lógica de dominio con UI
- no abrir frentes fuera de la ronda vigente
- documentar decisiones importantes
- justificar dependencias externas

## Herramientas de agente
Este repositorio asume:
- uso de **Engram** para continuidad y contexto
- uso de la skill **desktop-apps** para tareas de interfaz
- uso opcional de la skill complementaria de arquitectura del lector

## Documentación clave
- `AGENTS.md`: reglas operativas para agentes
- `docs/architecture.md`: arquitectura del sistema
- `docs/ronda-1.md`: alcance y aceptación de la primera ronda
- `docs/roadmap.md`: secuencia de rondas futuras

## Meta de salida de la Ronda 1
Una app Avalonia multiplataforma que:
- abra carpetas de imágenes y CBZ
- muestre páginas correctamente
- navegue con fluidez
- tenga fullscreen y modos básicos de ajuste
- recuerde progreso
- deje una base clara para futuras rondas
