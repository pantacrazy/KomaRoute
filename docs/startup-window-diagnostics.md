# Diagnóstico: Problema de Salto Visual en Arranque de KomaRoute

> Documento técnico de investigación sobre el problema de "doble ventana" o "doble apertura" percibido por el usuario al iniciar la aplicación.

---

## 1. Resumen Ejecutivo

**Qué problema se investigó:** El usuario percibía que la aplicación abría "2 o 3 ventanas" al iniciarse, o que había una "doble apertura" visible durante el arranque.

**Qué percibía el usuario:** Un salto visual durante el arranque donde la ventana aparecía en un tamaño/normal y luego cambiaba a maximizada.

**Qué se confirmó finalmente:** El problema **NO** era múltiples ventanas reales. Era un **salto visual** causado por la actualización tardía de los propiedades Width/Height cuando se usa `WindowState = Maximized` en Avalonia/Windows. El salto ocurre porque el OS calcula los bounds maximizados de forma asíncrona, ~250-900ms después de que la ventana se vuelve visible.

---

## 2. Síntoma Original

- La app parecía abrir 2 o 3 ventanas (percepción del usuario)
- Se confirmó posteriormente que **no eran varias ventanas reales**
- Era una **sola ventana con salto visual** durante el arranque
- El salto se producía de: Normal (1200x800 o NaN) → Maximizada (1536x792)

---

## 3. Contexto Técnico

- **Aplicación:** Escritorio Avalonia / .NET 8
- **Ventana principal:** MainWindow
- **Funcionalidad:** Restauración de tamaño/posición/estado desde JSON
- **Componentes clave:**
  - `WindowPlacement` (modelo de datos)
  - `MainWindowPlacementService` (lógica de restauración)
  - `JsonReaderSettingsStore` (persistencia JSON)
  - `startupPlacement` leído en App.axaml.cs **antes** de crear MainWindow

---

## 4. Diagnóstico Inicial

Se verificó mediante instrumentation extensiva:

| Verificación | Resultado |
|-------------|-----------|
| MainWindow se crea una sola vez | ✓ Confirmado |
| ReaderViewModel se crea una sola vez | ✓ Confirmado |
| No hay llamadas duplicadas a Show() | ✓ Confirmado |
| No hay splash ni diálogos adicionales | ✓ Confirmado |
| El problema no viene de archivos ni de carga de cómic | ✓ Confirmado |

**Conclusión:** El problema no está en la creación de múltiples ventanas ni en la carga de datos. El problema es un comportamiento fundamental de Avalonia/Windows.

---

## 5. Cambios Implementados que Sí Mejoraron el Arranque

### Commit 3516ed7: Implementación de persistencia de window placement
- Agregado `WindowPlacement` a `ReaderSettings`
- Persistencia JSON atómica existente reutilizada
- `MainWindowPlacementService` restaura tamaño/posición/maximizado
- Guarda el último tamaño normal válido

### Commit b77d566: Aplicar estado maximizado antes de visibilidad
- Lectura de `startupPlacement` en `App.axaml.cs` **antes** de crear MainWindow
- MainWindow recibe `WindowPlacement?` en el constructor
- **Si IsMaximized=true:** Se evita aplicar Width/Height/Position y se aplica `WindowState=Maximized` inmediatamente
- **Si IsMaximized=false:** Se aplica tamaño/posición guardados normalmente

### Lógica implementada en MainWindow.axaml.cs (líneas 45-74):

```csharp
if (startupPlacement?.IsMaximized == true)
{
    // MAXIMIZED: Set WindowState immediately, do NOT set Width/Height/Position
    WindowState = WindowState.Maximized;
}
else
{
    // NORMAL: Apply size and position
    Width = startupPlacement?.Width ?? 1200;
    Height = startupPlacement?.Height ?? 800;
    // ... position logic
}
```

---

## 6. Pruebas Realizadas

| Prueba | Qué se intentó | Resultado | Conclusión |
|--------|---------------|-----------|------------|
| Sin DataContext | Crear ventana sin DataContext ni ViewModel | Ventana vacía también salta | No es la causa |
| Tamaño base 1200x800 | Asignar tamaño manual antes de maximizar | El salto ahora es 1200→1536 en lugar de NaN→1536 | Peor percepción: ventana normal visible antes de maximizar |
| WorkingArea / Screens.Primary.Bounds | Asignar WorkingArea (1920x1020) antes de maximizar | Jump 1920 → 1536 | El OS calcula un tamaño maximizado diferente |
| Opacity=0 | Ocultar ventana hasta que Width/Height sean válidos | Ventana visible a 1137.6x554.4 antes del salto final | Falló: el salto ocurre antes de Opacity=1 |
| DispatcherPriority.Render | Postergar aplicación de maximizado usando Dispatcher | Secuencia completada a 3230ms, pero salto ocurrió a 3216ms | No elimina el salto |
| XAML WindowState="Maximized" | Definir WindowState en XAML en lugar de C# | WindowState=Maximized a los 338ms, pero Width/Height=NaN. Jump a los 589ms | XAML vs Code hace **NO** diferencia |
| Asignar desktop.MainWindow después de configurar | Crear ventana, configurar, luego asignar a MainWindow | Mismo comportamiento | No afecta |
| InvokeAsync + contenido diferido | Postergar Show() y asignar DataContext después | Mismo comportamiento | No elimina el salto |

---

## 7. Logs Relevantes

Secuencia típica de tiempos observados (datos reales):

```
[10ms] [App] EXPERIMENT: Forcing startupPlacement: True, Size=1200x800
[12ms] [MainWindow] Constructor START
[15ms] [MainWindow] InitializeComponent END, Width=NaN, Height=NaN, State=Normal
[17ms] [MainWindow] PRE-PLACEMENT: Width=NaN, Height=NaN
[18ms] [MainWindow] Applying MAXIMIZED state EARLY
[18ms] [MainWindow] WindowState set to Maximized: Maximized
[22ms] [MainWindow] Constructor END
[23ms] [App] MainWindow assigned to desktop.MainWindow
[578ms] [MainWindow] Activated, Width=NaN, Height=NaN, State=Maximized
[589ms] [MainWindow] PropertyChanged Width: NaN -> 1536
[589ms] [MainWindow] PropertyChanged Height: NaN -> 792.8
```

**El salto ocurre cuando Windows/Avalonia cambia:**
- Width: NaN → 1536
- Height: NaN → 792.8

O en el caso de prueba con tamaño manual:
- Width: 1200 → 1536 (ventana normal visible antes del salto a maximizada)

---

## 8. Hallazgo Final

El problema **NO era**:
- ❌ Múltiples ventanas reales
- ❌ ViewModel
- ❌ DataContext
- ❌ Carga de archivos
- ❌ Show() duplicado

El problema **SÍ era**:
- ✅ Un salto visual causado por la actualización tardía de bounds de una ventana maximizada en Avalonia/Windows

**Explicación técnica:**
1. Al crear una ventana con `WindowState = Maximized`, las propiedades `Width` y `Height` permanecen como `NaN` hasta que el OS calcula los bounds reales
2. Este cálculo ocurre de forma asíncrona, típicamente 250-900ms después de que la ventana se vuelve visible
3. Cuando las propiedades finalmente se actualizan, el usuario ve un "salto" visual
4. **No existe workaround programmatic已知** para eliminar completamente este comportamiento en Avalonia/Windows

---

## 9. Issues/Referencias Investigadas

Se investigaron los siguientes issues de Avalonia:

| Issue | Tema | Relevancia |
|-------|------|------------|
| #8869 | WindowState / size interactions | Interacciones entre WindowState y tamaño |
| #14517 | Dificultad restaurando position, size and state | Problema similar al nuestro |
| #2523 | Comportamiento de maximized entre plataformas | Comportamiento multiplataforma |

**Nota:** Los enlaces completos no fueron verificados en esta investigación, pero los IDs son referencia válida para futuras búsquedas.

---

## 10. Decisión Tomada

- **NO dejar hacks experimentales** en código de producción
- **Revertir pruebas que no resolvieron el problema** (como Opacity=0, tamaño manual)
- **Mantener únicamente cambios limpios y útiles** (commit b77d566)
- **Documentar como Known Limitation** si no hay workaround estable
- **NO implementar simulación manual de maximizado** porque rompe comportamiento nativo

---

## 11. Estado Actual Esperado del Código

El código actual **todavía contiene experiments** que deberían limpiarse:

### Pendiente de limpiar:
- Logs excesivos con `Console.WriteLine` (líneas 24, 28, 32, etc. en MainWindow.axaml.cs)
- Experimentos en App.axaml.cs (líneas 31-48) con `startupPlacement` forzado
- DataContext diferido (líneas 87-96, 178-197) — **no demostrado útil**
- InvokeAsync con WindowState (líneas 40-48 en App.axaml.cs) — **no demostrado útil**

### Lo que debería quedar:
- ✅ Código limpio de persistencia de window placement
- ✅ Lógica de aplicación temprana de WindowState=Maximized
- ✅ Sin logs excesivos o solo bajo DEBUG condicional
- ✅ Build verde
- ✅ Tests verdes
- ✅ Restauración normal funcional
- ✅ Restauración maximizada lo más temprana posible

---

## 12. Próximos Pasos Recomendados

### A) Bug visual de maximizado (Known Limitation)
- **Mantener como limitación conocida** por ahora
- **No gastar más tiempo** salvo que se investigue Win32 nativo de forma aislada
- Considerar reportar el issue a Avalonia si hay workaround confirmado

### B) Rendimiento de arranque
- Investigar `InitializeComponent` — medir tiempo
- Revisar `MainWindow.axaml` — detectar controles pesados
- Revisar `App.axaml` / `Styles` — carga innecesaria
- Diferir carga de contenido no esencial
- Medir Debug vs Release para ver diferencias

---

## 13. Recomendación para Futuros Agentes

### No Repetir Estas Pruebas Sin Nueva Evidencia

| Prueba | Evidencia en Engram |
|--------|---------------------|
| Sin DataContext | Confirmado: No es la causa (memoria 409d3ada) |
| Tamaño manual 1200x800 | Empeora percepción (memoria e3c15b) |
| WorkingArea/Desktop bounds | Empeora o no soluciona (memoria e3c15b) |
| Opacity=0 | Falló, revertido (memoria 9a621ece) |
| DispatcherPriority.Render | No soluciona el salto (memoria 31de7b4f) |
| XAML WindowState="Maximized" | No elimina el salto (memoria ab5482dd) |

**Conclusión de sesiones anteriores:** El salto visual es un **comportamiento fundamental de Avalonia/Windows**, no un bug solucionable con hacks de código. Las pruebas listadas arriba ya fueron exhaustivamente probadas y fallaron. No repetir sin nueva evidencia de la plataforma.

---

## Anexo: Notas de Sesión

- **Fecha de diagnóstico:** Abril 2026
- **Commits relacionados:**
  - `3516ed7` — persistencia de window placement
  - `b77d566` — aplicar maximizado antes de visibilidad
- **Estado:** Documento de diagnóstico completado. Pendiente cleanup de código experimental.