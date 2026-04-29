# Revisión independiente: salto visual de arranque en KomaRoute

Fecha: 2026-04-29  
Alcance: análisis estático + revisión documental. No se compila, no se ejecuta la app y no se modifica código de producción.

---

## 1. Resumen ejecutivo

La conclusión anterior —"no hay múltiples ventanas reales; hay un salto visual de una ventana maximizada"— sigue siendo compatible con la evidencia del código y con el informe previo. PERO el código actual no está en un estado limpio: todavía contiene experimentos activos que distorsionan el diagnóstico.

La nueva lectura técnica es esta:

1. **El detonante primario del salto sigue siendo el arranque maximizado en Avalonia/Windows.**  
   `WindowState = Maximized` se aplica antes de asignar `desktop.MainWindow`, y aun así el tamaño final puede llegar después por el ciclo nativo de creación/show/layout.

2. **El problema visible puede estar amplificado por rendimiento y por instrumentación experimental.**  
   Hay 38 llamadas a `Console.WriteLine` en el arranque/ventana/ViewModel. Además, el contenido principal (`ReaderView`) se crea durante `InitializeComponent`, aunque el `DataContext` esté diferido. Si el primer frame tarda, el usuario tiene más tiempo para percibir el salto.

3. **El código actual fuerza maximizado siempre.**  
   `App.axaml.cs` ya no lee `reader-settings.json`; crea `new WindowPlacement(1200, 800, 0, 0, true)`. Esto invalida cualquier prueba de restauración real de estado.

4. **El experimento de DataContext diferido está activo y probablemente roto.**  
   `MainWindow.axaml.cs` no asigna `DataContext` inmediatamente. Espera `BoundsProperty` y `Opacity < 1`, pero no hay ninguna asignación previa de `Opacity = 0`; por defecto la opacidad es 1. Resultado probable: el `DataContext` no se asigna nunca en el flujo actual.

5. **La pregunta clave tiene respuesta mixta:**  
   El verdadero problema técnico de geometría es el maximizado. El verdadero problema de experiencia puede ser que el arranque tarda o hace suficiente trabajo/logging para que ese cambio geométrico sea perceptible. NO son hipótesis excluyentes.

Analogía arquitectónica: el maximizado es una junta estructural que se mueve cuando la casa asienta; el rendimiento es la iluminación que hace visible la grieta. Si solo miras la grieta sin mirar la luz, haces parches. Si solo apagas la luz, sigues teniendo movimiento estructural.

---

## 2. Evidencia revisada

### 2.1 Documento previo

Leído: `docs/startup-window-diagnostics.md`.

Puntos relevantes:

- Se confirmó previamente que `MainWindow` y `ReaderViewModel` se creaban una sola vez.
- Se descartaron pruebas como `Opacity=0`, `DispatcherPriority.Render`, `WindowState` en XAML, tamaño base y `WorkingArea`.
- El documento ya advertía que quedaban experimentos activos en `App.axaml.cs` y `MainWindow.axaml.cs`.

### 2.2 Archivos de arranque y ventana

Revisados:

- `src/MangaReader.Presentation.Avalonia/Program.cs`
- `src/MangaReader.Presentation.Avalonia/App.axaml.cs`
- `src/MangaReader.Presentation.Avalonia/App.axaml`
- `src/MangaReader.Presentation.Avalonia/MainWindow.axaml`
- `src/MangaReader.Presentation.Avalonia/MainWindow.axaml.cs`
- `src/MangaReader.Presentation.Avalonia/Views/ReaderView.axaml`
- `src/MangaReader.Presentation.Avalonia/Views/ReaderView.axaml.cs`
- `src/MangaReader.Presentation.Avalonia/Services/MainWindowPlacementService.cs`
- `src/MangaReader.Infrastructure/Persistence/JsonReaderSettingsStore.cs`
- `src/MangaReader.Application/Abstractions/IReaderSettingsStore.cs`
- `src/MangaReader.Presentation.Avalonia/ViewModels/ReaderViewModel.cs`
- `src/MangaReader.Presentation.Avalonia/Services/ReaderCompositionRoot.cs`

### 2.3 Referencias externas consultadas

- Avalonia docs: `StartWithClassicDesktopLifetime` inicia el lifetime desktop, muestra la ventana principal y corre el loop de aplicación.
- Avalonia docs: `IClassicDesktopStyleApplicationLifetime.MainWindow` es la ventana principal de la aplicación.
- Avalonia docs: `WindowState` representa `Normal`, `Minimized`, `Maximized` y `FullScreen`.
- GitHub Avalonia #8869: caso Windows donde mezclar tamaño explícito y `WindowState` antes de `Show()` causa comportamiento incorrecto.
- GitHub Avalonia #14517: reporte de dificultad restaurando posición, tamaño y estado en conjunto.

Fuentes:

- https://api-docs.avaloniaui.net/docs/M_Avalonia_ClassicDesktopStyleApplicationLifetimeExtensions_StartWithClassicDesktopLifetime
- https://docs.avaloniaui.net/docs/fundamentals/main-window
- https://docs.avaloniaui.net/api/avalonia/controls/windowstate
- https://github.com/AvaloniaUI/Avalonia/issues/8869
- https://github.com/AvaloniaUI/Avalonia/issues/14517

---

## 3. Verificación de conclusiones previas contra el código actual

| Conclusión previa | Estado | Evidencia |
|---|---:|---|
| `MainWindow` se crea una sola vez | Confirmado por búsqueda estática | Solo aparece `new MainWindow(startupPlacement)` en `App.axaml.cs:36`. No hay otros `new MainWindow` reales en `src` fuera de una coincidencia textual accidental por nombre de clase. |
| No hay `.Show()` manual duplicado | Confirmado | Búsqueda de `.Show(` en `src` no encontró llamadas. La ventana la muestra el lifetime de Avalonia. |
| `ReaderViewModel` se crea una sola vez | Parcialmente confirmado / condicionado | Solo aparece `new ReaderViewModel(...)` en `ReaderCompositionRoot.cs:22`. Pero en el código actual `ReaderCompositionRoot.CreateViewModel(...)` solo se llamaría desde el DataContext diferido. Si ese diferido no dispara, el ViewModel no se crea. |
| DataContext no era la causa original del salto | Compatible, pero el estado actual contamina | El informe previo dice que la ventana vacía también saltaba. En el código actual, el DataContext diferido está activo y probablemente impide asignar ViewModel; eso no demuestra que DataContext cause el salto, pero sí demuestra que el experimento debe limpiarse antes de cualquier conclusión nueva. |
| `WindowState` se aplica temprano | Sí, pero con un segundo set experimental | `MainWindow.axaml.cs:45-53` aplica `WindowState.Maximized` en constructor. Además `App.axaml.cs:40-47` vuelve a programar `WindowState.Maximized` con `Dispatcher.UIThread.InvokeAsync`. |
| No se mezclan `Width/Height/Position` con maximized | Dentro de `MainWindow`, sí se evita; en `App`, se fuerza metadata normal | Si `startupPlacement.IsMaximized == true`, `MainWindow` no aplica `Width/Height/Position`. Pero `App.axaml.cs:32` fabrica `WindowPlacement(1200, 800, 0, 0, true)`, lo que conserva tamaño/posición de prueba aunque no se aplique directamente al maximizado. |
| Quedan hacks experimentales activos | Confirmado | `App.axaml.cs:31-47`, `MainWindow.axaml.cs:87-96`, `MainWindow.axaml.cs:178-197`, logs extensivos. |
| Quedan logs excesivos | Confirmado | 38 ocurrencias de `Console.WriteLine` en `Program.cs`, `App.axaml.cs`, `MainWindow.axaml.cs`, `ReaderViewModel.cs`. |

---

## 4. Hallazgos específicos del código actual

### 4.1 `Program.cs`

- Usa `BuildAvaloniaApp().StartWithClassicDesktopLifetime(args)`.
- No crea ventanas directamente.
- Mantiene `Stopwatch` global para logging de startup.
- Escribe en consola al inicio, argumentos y final.

Riesgo: bajo. El problema no nace aquí, salvo el costo menor de logging.

### 4.2 `App.axaml.cs`

Hallazgo crítico:

```csharp
var startupPlacement = new WindowPlacement(1200, 800, 0, 0, true);
```

Esto fuerza maximizado siempre. La ruta real debería ser algo parecido a:

- crear `JsonReaderSettingsStore`
- leer `GetWindowPlacementSync()`
- pasar ese placement real a `MainWindow`

Pero eso NO ocurre en el código actual. Por tanto, cualquier prueba actual mide un escenario artificial.

También hay este experimento:

```csharp
Dispatcher.UIThread.InvokeAsync(() =>
{
    mainWindow.WindowState = WindowState.Maximized;
});
```

Eso introduce un segundo write de `WindowState`. Aunque sea el mismo valor, puede encolar trabajo adicional justo en el periodo sensible del primer show/layout. No afirmo que cause el salto; afirmo que contamina la prueba.

### 4.3 `MainWindow.axaml`

La ventana es pequeña como shell:

- `MinWidth=760`
- `MinHeight=520`
- `Icon=/Assets/app-icon.ico`
- `Background=#101014`
- Contenido principal: `<views:ReaderView />`

No hay `WindowState` en XAML actualmente. Eso es bueno si el estado se controla desde código.

### 4.4 `MainWindow.axaml.cs`

El constructor hace demasiado para estar en modo producción:

1. Log de inicio.
2. `InitializeComponent()`.
3. Log de métricas.
4. Crea `JsonReaderSettingsStore`.
5. Crea `MainWindowPlacementService`.
6. Aplica placement.
7. Difiere DataContext experimentalmente.
8. Suscribe múltiples eventos para logging.

El bloque correcto conceptualmente es este:

```csharp
if (startupPlacement?.IsMaximized == true)
{
    WindowState = WindowState.Maximized;
}
else
{
    Width = startupPlacement?.Width ?? 1200;
    Height = startupPlacement?.Height ?? 800;
    // position / center
}
```

Eso respeta la regla importante: **no mezclar `Width/Height/Position` explícitos al arrancar maximizado**.

Pero el experimento de DataContext diferido es problemático:

```csharp
// DataContext = ReaderCompositionRoot.CreateViewModel(this, settingsStore);
PropertyChanged += OnPropertyChangedForDeferredContent;
```

Y luego:

```csharp
if (bounds.Width > 0 && bounds.Height > 0 && Opacity < 1)
```

No hay `Opacity = 0` antes. Por tanto, con `Opacity` por defecto en 1, esta condición probablemente no se cumple nunca. Esto no es un detalle menor: es un cable pelado en el tablero eléctrico. Antes de seguir investigando UX, hay que quitar o corregir este experimento.

### 4.5 `MainWindowPlacementService.cs`

Aspectos positivos:

- Captura `WindowState == Maximized` al cerrar.
- Si está maximizada, usa `lastNormalPlacement` para conservar el último tamaño normal.
- No aplica placement en el constructor; solo engancha eventos.

Aspectos pendientes:

- `ClampToVisibleArea` y `TryFindScreen` existen pero no se usan. Esto significa que la restauración normal no está validando pantalla visible en el flujo actual.
- `lastNormalPlacement` empieza en `null`. Si la app arranca maximizada y se cierra sin haber pasado por `Normal`, guarda default `1200x800`. Esto puede ser aceptable, pero debe ser una decisión explícita.

### 4.6 `JsonReaderSettingsStore.cs` e `IReaderSettingsStore.cs`

- Existe `GetWindowPlacementSync()` justamente para startup temprano.
- El método lee JSON con `File.ReadAllText` y `JsonDocument.Parse`, devolviendo `null` en error.
- Pero `App.axaml.cs` actualmente NO lo usa.

Esto es una contradicción clara entre diseño y estado actual. Ya hay infraestructura para restaurar placement antes de crear la ventana; está puenteada por un experimento.

### 4.7 `ReaderViewModel.cs`

Constructor:

- Crea comandos.
- Crea `ContinuousPageLoader`.
- Lanza `_ = InitializeAsync()` por defecto.

`InitializeAsync`:

- Carga settings async.
- Aplica preferencias.
- No abre cómic por sí mismo.
- No decodifica imágenes por sí mismo.

Conclusión: el constructor del ViewModel no parece hacer trabajo pesado comparable a carga de páginas. Pero sí añade tareas async y logging durante arranque.

### 4.8 `ReaderView.axaml` / `ReaderView.axaml.cs`

`ReaderView.axaml` mide ~8.5 KB. No es monstruoso, pero tampoco trivial:

- Menús.
- Barra superior.
- `ScrollViewer` de página única.
- `ScrollViewer` continuo con `ItemsControl` y `DataTemplate` de imágenes.
- Overlay de loading.
- Overlay de error.

Punto importante: `ReaderView` se crea durante `MainWindow.InitializeComponent()` aunque no tenga DataContext. Diferir DataContext no evita crear el árbol visual principal. Si el objetivo era reducir primer render, la estrategia no ataca el costo de `InitializeComponent` de `ReaderView`.

---

## 5. Hipótesis descartadas o debilitadas

| Hipótesis | Estado | Razón |
|---|---:|---|
| Hay 2 o 3 `MainWindow` reales | Descartada por código actual | Solo hay una creación estática de `MainWindow`; no hay `.Show()` manual. |
| El salto nace por `ReaderViewModel` | Debilitada | El informe previo probó sin DataContext. Además el árbol visual se crea antes del ViewModel. |
| XAML vs C# cambia el fenómeno | Debilitada | El informe previo probó ambos; código actual no usa `WindowState` en XAML. |
| `WorkingArea`/tamaño manual antes de maximizar ayuda | Debilitada | Issue #8869 y pruebas previas apuntan a que mezclar tamaño explícito con maximized en Windows es frágil. |
| `DispatcherPriority.Render` elimina el salto | Debilitada | Prueba previa reporta que no lo elimina. Además `InvokeAsync` actual sigue activo y contamina. |
| Opacity oculta limpiamente el salto | Debilitada | Prueba previa falló. En código actual el diferido con opacidad está incompleto o roto. |

---

## 6. Nuevas hipótesis técnicas

### H1 — El lifetime muestra la ventana después de `OnFrameworkInitializationCompleted`, pero antes de que Windows/Avalonia estabilice geometría maximizada

Avalonia `StartWithClassicDesktopLifetime` es quien muestra la ventana principal. En este flujo, el código configura `MainWindow` antes de retornar de `OnFrameworkInitializationCompleted`, lo cual es correcto dentro del modelo público de Avalonia. Sin embargo, “configurada” no significa “con HWND nativo ya medido y maximizado”.

Hipótesis: la transición visible ocurre en la frontera entre asignación de `MainWindow`, creación/show nativo y actualización posterior de bounds/client size.

Estado: probable, pero requiere repro mínimo o instrumentación nativa para confirmarlo.

### H2 — El problema de UX es más de primer frame que de maximizado

Si el primer frame tarda poco, el usuario quizá no nota el cambio de bounds. Si tarda cientos de ms o más, el usuario ve una ventana inicial incompleta o de tamaño transitorio.

Evidencia local:

- `InitializeComponent` crea `ReaderView` completo.
- Hay 38 logs de consola.
- Hay experimentos `Dispatcher.InvokeAsync` y eventos de logging en cada cambio relevante.
- El documento previo reporta saltos alrededor de 250-900 ms.

Estado: plausible. NO probado con medición limpia actual.

### H3 — Diferir DataContext no resuelve porque el costo visual está en crear el árbol, no en bindear datos

El `ReaderView` se instancia desde XAML dentro de `MainWindow.InitializeComponent`. Aunque el ViewModel se asigne después, la estructura de controles ya existe. Si lo costoso es XAML/load/layout/theme, diferir DataContext es el lugar incorrecto.

Estado: fuerte por inspección del XAML.

### H4 — La app debería separar “ventana nativa estable” de “contenido pesado visible”

En vez de intentar ganar una carrera contra `WindowState`, se puede aceptar que la ventana nativa necesita estabilizarse y diseñar la UX: shell mínimo/splash/placeholder hasta que `Bounds`/`ClientSize` y `WindowState` estén consistentes.

Estado: opción arquitectónica viable.

### H5 — Windows-only puede reducir el salto si se controla el show nativo con `ShowWindow(SW_SHOWMAXIMIZED)` o estilo inicial

Avalonia no expone claramente, en el flujo actual, una API pública para crear la ventana ya maximizada a nivel HWND antes del primer show. Una vía Windows-only sería enganchar APIs nativas cuando el handle exista y controlar show/maximize con Win32. Pero esto puede pelear con Avalonia, romper cross-platform y aumentar deuda.

Estado: viable solo como spike aislado, no como cambio directo de producción.

### H6 — No restaurar maximized en startup puede ser mejor UX

Muchos programas restauran tamaño normal y dejan al usuario maximizar manualmente, o recuerdan maximized pero lo aplican después con una transición diseñada. Perder maximized exacto puede ser menos molesto que una “doble apertura”.

Estado: producto/UX, no puramente técnico.

---

## 7. Revisión de rendimiento de arranque

No se hicieron pruebas runtime por restricción de no repetir pruebas costosas y no ejecutar build. Esto es inspección estática.

| Área | Evidencia | Riesgo de rendimiento |
|---|---|---:|
| `MainWindow.InitializeComponent` | Carga `MainWindow.axaml` y crea `<views:ReaderView />` | Medio |
| `ReaderView.axaml` | ~8.5 KB, menús, dos `ScrollViewer`, `ItemsControl`, overlays | Medio |
| `App.axaml` | Solo `FluentTheme` | Bajo/normal |
| Icono | `Assets/app-icon.ico` ~372 KB | Bajo/medio; puede afectar carga de ventana/taskbar, no confirmado |
| `ReaderViewModel` constructor | Crea comandos y servicios; no carga imágenes | Bajo/medio |
| `ReaderViewModel.InitializeAsync` | Carga settings async | Bajo, salvo IO lento o bloqueo de archivo |
| Logs | 38 `Console.WriteLine` | Medio en Debug/consola; bajo en Release sin consola, pero sigue siendo ruido |
| Eventos de logging | `Opened`, `Loaded`, `AttachedToVisualTree`, `Activated`, `LayoutUpdated`, `PropertyChanged`, `Closing`, `Closed` | Medio durante arranque, porque cada evento escribe a consola |
| `Dispatcher.UIThread.InvokeAsync` experimental | Reaplica maximized | Bajo/medio; contamina orden temporal |

Conclusión de rendimiento: no hay evidencia de un monstruo obvio como carga síncrona de imágenes en constructor. El candidato real es la suma de XAML + theme + logging + experimentos + primer layout. NO es “un solo culpable”; es una cola de espera en hora pico.

---

## 8. Opciones de solución

| Opción | Qué cambia | Riesgo | Beneficio esperado | Windows-only | Rompe comportamiento nativo | Recomendación |
|---|---|---:|---:|---:|---:|---|
| A) Aceptar limitación y documentarla | Limpiar hacks, mantener restore maximized temprano, documentar salto como limitación Avalonia/Windows | Bajo | Bajo/medio: código sano, UX igual o ligeramente mejor | No | No | Recomendable como baseline, pero insuficiente si el usuario lo percibe mucho |
| B) Restaurar solo ventana normal, no maximized | Si settings dice maximized, arrancar con último tamaño normal y quizá mostrar botón/estado | Bajo/medio | Alto si elimina salto visible | No | No, pero cambia expectativa de restore | Buena opción de producto si priorizamos UX sobre fidelidad |
| C) Splash real controlada | Mostrar splash/ventana ligera; crear main maximizada detrás o mostrarla cuando esté estable | Medio | Alto si se diseña bien | No necesariamente | No, si se hace con APIs Avalonia | Recomendable si se quiere experiencia pulida sin Win32 |
| D) Optimizar arranque para que el salto sea menos perceptible | Quitar logs, quitar experimentos, shell más liviano, diferir contenido pesado real | Bajo/medio | Medio | No | No | Recomendación inmediata tras cleanup |
| E) Implementación Windows-only Win32 | Investigar HWND/show nativo maximizado antes del primer frame visible | Alto | Potencialmente alto, no garantizado | Sí | Sí, puede pelear con Avalonia | Solo spike aislado con repro mínimo |
| F) Issue/repro mínimo para Avalonia | Crear app mínima con placement/maximized/logs y reportar | Bajo | Medio/largo plazo | No | No | Muy recomendable antes de Win32 |
| G) Mostrar contenido después de tamaño estable | MainWindow aparece con shell/placeholder; asignar contenido cuando `ClientSize/Bounds` sean estables por N frames | Medio | Medio/alto para percepción visual | No | No | Buena alternativa UX; cuidado con no dejar pantalla vacía |

---

## 9. Recomendación final

Mi recomendación NO es “resignarse” todavía. Es ordenar el laboratorio antes de seguir experimentando. Ahora mismo el código tiene cinta adhesiva, cables puenteados y medidores conectados; pretender sacar conclusiones finas en ese estado es mala ingeniería.

### Fase 1 — Limpieza diagnóstica mínima, sin cambiar arquitectura

Objetivo: volver a un baseline confiable.

1. Quitar forced placement en `App.axaml.cs`.
2. Usar `JsonReaderSettingsStore.GetWindowPlacementSync()` para obtener placement real.
3. Quitar `Dispatcher.UIThread.InvokeAsync` que reaplica `WindowState.Maximized`.
4. Restaurar asignación normal de `DataContext` o implementar diferido correcto, pero no este híbrido roto.
5. Pasar logs a `Debug.WriteLine` o condicional `#if DEBUG`, y reducirlos.
6. Mantener regla: si `IsMaximized`, aplicar solo `WindowState`, no `Width/Height/Position`.

No hacer esta fase sería construir el segundo piso con los andamios cruzados. Se puede, pero luego no sabes qué parte pertenece al edificio y qué parte al andamio.

### Fase 2 — Medición limpia de startup

Medir en baseline limpio:

- Tiempo de `App.Initialize`.
- Tiempo de `MainWindow.InitializeComponent`.
- Tiempo de creación de `ReaderView`.
- Tiempo hasta `Opened`, `Activated`, primer `Bounds` válido, primer `ClientSize` válido.
- Tiempo de `ReaderViewModel.InitializeAsync`.
- Comparación Debug vs Release.

Importante: medir sin spamear consola. Un medidor que frena la máquina no es medidor; es parte del problema.

### Fase 3 — Decisión UX

Con datos limpios, elegir una política:

- Si el salto dura poco pero es visible: optimizar arranque y documentar.
- Si el salto sigue siendo feo: no restaurar maximized en startup o usar splash/placeholder.
- Si se exige maximized perfecto en Windows: spike Win32 aislado, no directo en producción.

### Fase 4 — Repro mínimo para Avalonia

Crear proyecto mínimo con:

- Avalonia 11.3.14.
- `WindowState = Maximized` antes de asignar MainWindow.
- Sin DataContext.
- Logs de `Opened`, `Activated`, `Bounds`, `ClientSize`, `Width`, `Height`.

Si reproduce, abrir issue con vídeo/logs. Si no reproduce, entonces KomaRoute tiene factor propio: XAML, icono, theme, timing o contenido.

---

## 10. Respuesta directa a la pregunta

> ¿El verdadero problema es el maximizado, o es que el arranque tarda tanto que el salto se vuelve visible?

La respuesta técnicamente honesta es: **el maximizado parece ser el origen geométrico; el rendimiento/arranque parece ser el amplificador perceptual**.

- Si no arrancas maximizado, no esperaría el mismo salto de `NaN/tamaño inicial -> bounds maximizados`.
- Si arrancas maximizado pero todo estabiliza antes de que el usuario perciba el primer frame, el defecto existe pero casi no molesta.
- Si arrancas maximizado con logging, XAML completo, experimentos y primer layout lento, el defecto se convierte en “doble apertura”.

Por eso la solución seria no es una línea mágica. Es una decisión de arquitectura de startup: **o haces restore nativo y aceptas su timing, o diseñas una transición controlada para que el usuario no vea el asentamiento de la ventana**.

---

## 11. Pendientes no confirmados

- No se midió runtime limpio de `InitializeComponent`; solo se inspeccionó código.
- No se confirmó visualmente si el estado actual asigna o no `DataContext`; por lógica de código, la condición `Opacity < 1` sugiere que no.
- No se probó Win32 nativo.
- No se creó repro mínimo.
- No se comparó Debug vs Release.

---

## 12. Plan de implementación sugerido en fases

### Fase 0 — Protección

- Crear rama o commit de seguridad si el usuario lo autoriza.
- No mezclar cleanup con experimento Win32.

### Fase 1 — Cleanup del baseline

Archivos candidatos:

- `src/MangaReader.Presentation.Avalonia/App.axaml.cs`
- `src/MangaReader.Presentation.Avalonia/MainWindow.axaml.cs`
- `src/MangaReader.Presentation.Avalonia/ViewModels/ReaderViewModel.cs`

Cambios:

- Restaurar lectura real de placement.
- Quitar forced maximized.
- Quitar `InvokeAsync` experimental.
- Quitar DataContext diferido roto.
- Reducir logs.

### Fase 2 — Instrumentación limpia opcional

- Crear logger de startup condicional y acumulado en memoria.
- Emitir resumen único al final, no 30+ escrituras de consola.

### Fase 3 — Medición manual controlada

- Normal restore.
- Maximized restore.
- Sin último archivo abierto.
- Con archivo abierto por argumento.
- Debug vs Release, solo cuando el usuario autorice build/ejecución.

### Fase 4 — Elegir estrategia UX

Orden recomendado:

1. Baseline limpio + optimización.
2. Si no basta: placeholder/shell hasta bounds estables.
3. Si se desea polish: splash real.
4. Si se exige perfección Windows: spike Win32 aislado.

### Fase 5 — Repro/issue Avalonia

- Crear muestra mínima.
- Adjuntar logs y video.
- Referenciar #8869 y #14517 solo si la reproducción es equivalente.
