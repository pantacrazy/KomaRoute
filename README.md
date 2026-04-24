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

---

## Build y Distribución

### Requisitos
- .NET 8.0 SDK
- Windows 10/11 (para.pub)

### Compilar Release
```bash
dotnet build src/MangaReader.Presentation.Avalonia/MangaReader.Presentation.Avalonia.csproj -c Release
```

El ejecutable se genera en:
```
src/MangaReader.Presentation.Avalonia/bin/Release/net8.0/MangaReader.exe
```

### Publicar (self-contained, no requiere .NET instalado)
```bash
dotnet publish src/MangaReader.Presentation.Avalonia/MangaReader.Presentation.Avalonia.csproj -c Release -r win-x64 --self-contained true -o src/MangaReader.Presentation.Avalonia/bin/Release/net8.0/win-x64/publish
```

El directorio de salida contiene:
- `MangaReader.exe` - ejecutable principal
- Dependencies runtime de .NET y Avalonia

### Crear Instalador (Windows)

1. **Descargar Inno Setup**: https://jrsoftware.org/isdl.php
2. **Compilar el script**:
   ```
   iscc installer/MangaReader.iss
   ```
3. **Salida**: `installer-output/CDisplayRemastered-1.0.0-Setup.exe`

### Cambiar Icono
El icono se encuentra en:
```
src/MangaReader.Presentation.Avalonia/Assets/app-icon.ico
src/MangaReader.Presentation.Avalonia/Assets/app-icon.png
```

Para cambiar el icono:
1. Reemplazar `img/logo.png` con el nuevo logo (recomendado: 256x256 mínimo)
2. Regenerar los iconos usando PowerShell:
   ```powershell
   Add-Type -AssemblyName System.Drawing
   $png = [System.Drawing.Image]::FromFile("img\logo.png")
   $icon = [System.Drawing.Icon]::FromHandle($png.GetHicon())
   $iconStream = [System.IO.File]::Create("src\MangaReader.Presentation.Avalonia\Assets\app-icon.ico")
   $icon.Save($iconStream)
   $iconStream.Close()
   ```
3. Recompilar la aplicación
