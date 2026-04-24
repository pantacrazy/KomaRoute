# Arquitectura del proyecto

## Objetivo arquitectónico
Construir un lector de manga/cómics multiplataforma cuya lógica central no dependa del framework de interfaz.

La arquitectura debe permitir:
- evolucionar el producto por rondas
- mantener el núcleo de lectura desacoplado de Avalonia
- soportar nuevas fuentes y formatos más adelante
- optimizar rendimiento sin reescribir la base
- cambiar o ampliar presentación sin romper dominio

---

# 1. Principios de arquitectura

## 1.0 Regla de hardening de Fase 2
En Fase 2, ninguna operación de lectura debe cambiar estado permanente o visible hasta que el recurso crítico requerido para esa transición haya cargado correctamente.

## 1.1 Separación estricta de responsabilidades
Cada capa debe tener un propósito claro. La lógica del lector no debe dispersarse entre UI, servicios improvisados y adaptadores técnicos.

## 1.2 Independencia del framework UI
Avalonia es una decisión de presentación, no una dependencia del dominio.

## 1.3 Complejidad progresiva
La arquitectura debe ser suficiente para la ronda actual, no una plataforma abstracta sobrediseñada desde el primer día.

## 1.4 Diseño orientado a casos de uso
Las decisiones deben favorecer los flujos principales de lectura:
- abrir contenido
- mostrar páginas
- navegar
- restaurar progreso
- mantener fluidez

## 1.5 Decisiones reversibles
Siempre que sea posible, elegir caminos que permitan ajuste posterior con costo razonable.

---

# 2. Capas del sistema

## 2.1 Domain
Representa el núcleo conceptual del lector.

### Responsabilidades
- entidades del dominio
- value objects
- enums del comportamiento de lectura
- reglas conceptuales
- modelos del estado de lectura

### Ejemplos esperados
- `ComicBook`
- `ComicPage`
- `ReadingSession`
- `ReadingProgress`
- `ReadingDirection`
- `ViewerMode`
- `PageFitMode`

### Lo que no debe contener
- tipos de Avalonia
- acceso a disco
- parsing ZIP
- serialización JSON
- lógica visual

---

## 2.2 Application
Coordina los casos de uso del sistema.

### Responsabilidades
- orquestar apertura de cómic
- navegar páginas
- restaurar y guardar progreso
- exponer operaciones que la UI consume
- definir contratos hacia infraestructura

### Ejemplos esperados
- `OpenComicUseCase`
- `GoToNextPageUseCase`
- `GoToPreviousPageUseCase`
- `RestoreReadingProgressUseCase`
- `SaveReadingProgressUseCase`

### Lo que no debe contener
- detalles concretos de filesystem
- lógica específica de Avalonia
- parsing de formatos

---

## 2.3 Infrastructure
Implementa los adaptadores técnicos.

### Responsabilidades
- leer carpetas con imágenes
- leer CBZ/ZIP
- persistir estado local
- logging
- caché concreta
- acceso al filesystem

### Ejemplos esperados
- `FolderComicSourceReader`
- `CbzComicSourceReader`
- `JsonReadingProgressStore`
- `FileSystemService`
- `ImageCache`

### Lo que no debe contener
- reglas de negocio que pertenezcan a Domain
- decisiones de layout o UX

---

## 2.4 Presentation.Avalonia
Capa visual y de interacción con el usuario.

### Responsabilidades
- ventanas y vistas
- viewmodels
- bindings
- commands de UI
- fullscreen
- shortcuts
- wiring hacia Application

### Lo que no debe contener
- parsing de archivos
- reglas de lectura
- persistencia directa
- navegación de páginas implementada como lógica de negocio

---

# 3. Dirección de dependencias

La dirección esperada de dependencias es:

```text
Presentation.Avalonia -> Application -> Domain
Infrastructure -> Application
Infrastructure -> Domain
```

## Reglas
- `Domain` no depende de nadie
- `Application` depende de `Domain`
- `Infrastructure` implementa contratos usados por `Application`
- `Presentation.Avalonia` depende de `Application` y, si es necesario, de modelos muy controlados de `Domain`

---

# 4. Estructura sugerida de solución

```text
src/
  MangaReader.Domain/
    Entities/
    ValueObjects/
    Enums/
    Services/
  MangaReader.Application/
    Abstractions/
    UseCases/
    DTOs/
  MangaReader.Infrastructure/
    ComicSources/
    Persistence/
    Caching/
    Logging/
    FileSystem/
  MangaReader.Presentation.Avalonia/
    Views/
    ViewModels/
    Commands/
    Services/
    Assets/
tests/
  MangaReader.Domain.Tests/
  MangaReader.Application.Tests/
  MangaReader.Infrastructure.Tests/
```

---

# 5. Flujos principales

## 5.1 Abrir cómic
1. La UI solicita abrir un archivo o carpeta.
2. Application delega en un contrato de lectura de fuente.
3. Infrastructure detecta tipo de fuente y enumera páginas.
4. Application construye una sesión de lectura inicial.
5. Presentation muestra la primera página.

## 5.2 Navegar página
1. La UI dispara comando siguiente/anterior.
2. Application actualiza sesión o índice actual.
3. Infrastructure puede precargar páginas vecinas.
4. Presentation actualiza render de la página activa.

## 5.3 Restaurar progreso
1. Al abrir un cómic, Application consulta el store de progreso.
2. Infrastructure devuelve el estado si existe.
3. Application lo valida.
4. Presentation abre en la última página registrada.

---

# 6. Contratos clave esperados

## 6.1 Lectura de fuente de cómic
Debe existir una abstracción que permita tratar de forma uniforme:
- carpeta con imágenes
- CBZ
- futuras fuentes

## 6.2 Navegación
La navegación debe encapsular:
- índice actual
- límites válidos
- siguiente/anterior
- posibilidad de extenderse a modo manga y doble página

## 6.3 Persistencia de progreso
Debe existir una abstracción para:
- guardar progreso por cómic
- restaurar progreso
- guardar preferencias simples
- mantener recientes si aplica

## 6.4 Caché
La caché debe poder evolucionar sin afectar Domain ni la mayor parte de Application.

---

# 7. Ronda 1 y decisiones de simplicidad

Durante la Ronda 1:
- preferir JSON si cubre bien la persistencia mínima
- no introducir un sistema genérico exagerado de plugins
- no diseñar todavía un catálogo universal de formatos
- no construir un motor visual complejo antes de validar el flujo base

La meta no es arquitectura maximalista.
La meta es una arquitectura **correcta, limpia y suficiente**.

---

# 8. Riesgos arquitectónicos a vigilar

## Riesgo 1: lógica de lectura en ViewModels
Se vuelve difícil probar, mantener y portar.

## Riesgo 2: contratos demasiado abstractos
Si una abstracción no tiene un segundo caso real, probablemente es prematura.

## Riesgo 3: duplicación de modelos
Demasiados DTOs y modelos espejo agregan ruido.

## Riesgo 4: caché improvisada
Puede derivar en consumo excesivo de RAM o bloqueos.

## Riesgo 5: mezcla entre parsing y sesión de lectura
La apertura técnica de páginas debe separarse del estado conceptual de lectura.

---

# 9. Criterios de validación arquitectónica

Una implementación va bien si:
- la UI se puede cambiar sin reescribir el núcleo
- abrir un nuevo formato no exige tocar ViewModels centrales
- el progreso de lectura no depende del framework visual
- los casos de uso se entienden sin abrir archivos de presentación
- el código sigue siendo razonable para la ronda vigente

---

# 10. Próximos documentos relacionados
- `docs/ronda-1.md`
- `docs/roadmap.md`
- `docs/decisions/`

