# KomaRoute

KomaRoute es una aplicación de escritorio para leer manga, cómics y archivos de imágenes locales. Está construida con **C#**, **.NET 8** y **Avalonia**, con una interfaz simple enfocada en abrir contenido rápido y leer sin distracciones.

## Funcionalidades principales

- Abrir archivos **CBZ**.
- Abrir carpetas con imágenes.
- Navegar entre páginas con controles de siguiente/anterior.
- Modo de lectura de **página única**.
- Modo **continuo vertical**.
- Ajuste de página a pantalla.
- Ajuste de página a ancho.
- Tamaño real.
- Zoom manual: 80%, 100%, 125%, 150% y 200%.
- Pantalla completa.
- Velocidad configurable de desplazamiento en modo continuo.
- Persistencia local de preferencias del lector.
- Recordatorio del último archivo abierto y cómics recientes.
- Restauración de tamaño, posición y estado de la ventana.
- Asociación opcional de archivos desde el instalador para formatos de archivo comunes.

## Formatos soportados en esta versión

La versión 1.0.0 está enfocada en lectura local.

Soportado:

- `.cbz`
- carpetas con imágenes
- imágenes comunes dentro de carpetas o archivos compatibles

El instalador también registra asociaciones para extensiones como `.cbz`, `.cbr`, `.zip`, `.rar` y `.7z`, pero el soporte funcional principal de esta primera versión está centrado en carpetas e imágenes/CBZ.

## Instalación en Windows

### Opción recomendada: instalador

1. Ejecuta el instalador:

   ```text
   KomaRoute-1.0.0-Setup.exe
   ```

2. Sigue los pasos del asistente.
3. Opcionalmente marca la opción para crear acceso directo en el escritorio.
4. Al finalizar, puedes abrir KomaRoute desde el menú inicio o desde el acceso directo.

El instalador se genera localmente en:

```text
installer-output/KomaRoute-1.0.0-Setup.exe
```

### Opción portable / publicada

También puedes ejecutar la aplicación desde la carpeta publicada:

```text
src/MangaReader.Presentation.Avalonia/bin/Release/net8.0/win-x64/publish/KomaRoute.exe
```

Esta publicación es **self-contained**, por lo que incluye el runtime necesario de .NET para Windows x64.

## Uso básico

### Abrir un CBZ

1. Abre KomaRoute.
2. Ve a:

   ```text
   Archivo > Abrir CBZ
   ```

3. Selecciona el archivo `.cbz`.
4. La app cargará el cómic y mostrará la primera página.

### Abrir una carpeta

1. Ve a:

   ```text
   Archivo > Abrir carpeta
   ```

2. Selecciona una carpeta que contenga imágenes.
3. KomaRoute ordenará las páginas y las mostrará para lectura.

### Cambiar modo de lectura

Desde el menú:

```text
Lectura > Modo de lectura
```

Puedes elegir entre:

- Página única
- Continuo vertical

### Ajustar tamaño de pantalla

Desde:

```text
Tamaño de pantalla
```

Opciones disponibles:

- Ajustar a pantalla
- Ajustar a ancho
- Tamaño real
- Zoom 80%, 100%, 125%, 150% y 200%

### Pantalla completa

Desde:

```text
Vista > Pantalla completa
```

## Datos guardados localmente

KomaRoute guarda preferencias y estado local en el perfil del usuario, dentro de la carpeta de datos local de la aplicación. Esto incluye:

- último contenido abierto
- preferencias de lectura
- tamaño y posición de ventana
- estado maximizado
- lista de cómics recientes
- progreso de lectura

En Windows, normalmente se encuentra bajo:

```text
%LOCALAPPDATA%\MangaReader
```

## Compilar desde código fuente

### Requisitos

- .NET 8 SDK
- Windows 10/11 para generar instalador Windows
- Inno Setup 6 para crear el instalador

### Compilar Release

En algunos entornos puede ser necesario desactivar la telemetría de build de Avalonia para evitar errores de permisos al compilar:

```powershell
$env:AVALONIA_TELEMETRY_OPTOUT='1'
```

Compilar:

```powershell
dotnet build .\src\MangaReader.Presentation.Avalonia\MangaReader.Presentation.Avalonia.csproj -c Release
```

### Publicar versión self-contained Windows x64

```powershell
$env:AVALONIA_TELEMETRY_OPTOUT='1'
dotnet msbuild .\src\MangaReader.Presentation.Avalonia\MangaReader.Presentation.Avalonia.csproj /t:Restore,Publish /p:Configuration=Release /p:RuntimeIdentifier=win-x64 /p:SelfContained=true /m:1 /nr:false /v:minimal
```

Salida:

```text
src/MangaReader.Presentation.Avalonia/bin/Release/net8.0/win-x64/publish/
```

### Crear instalador

Con Inno Setup instalado:

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" .\installer\KomaRoute.iss
```

Salida:

```text
installer-output/KomaRoute-1.0.0-Setup.exe
```

## Ejecutar tests

```powershell
$env:AVALONIA_TELEMETRY_OPTOUT='1'
dotnet test .\MangaReader.sln -c Release -v:minimal /m:1 /nr:false
```

## Arquitectura

El proyecto está organizado en capas:

```text
src/
  MangaReader.Domain/
  MangaReader.Application/
  MangaReader.Infrastructure/
  MangaReader.Presentation.Avalonia/

tests/
  MangaReader.Domain.Tests/
  MangaReader.Application.Tests/
  MangaReader.Infrastructure.Tests/
  MangaReader.Presentation.Avalonia.Tests/
```

La interfaz usa Avalonia + MVVM. La lógica de lectura y persistencia está separada de la presentación para mantener una base simple y mantenible.

## Estado de la versión

Versión actual:

```text
v1.0.0
```

Esta primera versión está orientada a lectura local de manga/cómics, con navegación básica, modos de lectura, ajustes de pantalla y persistencia de preferencias.
