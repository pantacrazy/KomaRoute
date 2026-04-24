# 3. Stack y arquitectura

## 3.1 Stack obligatorio

- Lenguaje: **C#**.
- UI: **Avalonia UI**.
- Arquitectura: capas + MVVM.
- Persistencia inicial: JSON; SQLite solo si hay necesidad real.
- Testing: unit tests en Domain/Application/Infrastructure; tests UI solo si son baratos.

> WPF está prohibido salvo decisión estratégica explícita del usuario y actualización de documentación.

## 3.2 Capas

### Domain

Contiene entidades, value objects, enums y reglas conceptuales de lectura.

No conoce Avalonia, filesystem, ZIP, JSON ni infraestructura.

### Application

Contiene casos de uso, contratos y coordinación entre dominio e infraestructura.

No conoce detalles concretos de disco, compresión ni framework UI.

### Infrastructure

Contiene adaptadores concretos: filesystem, CBZ/ZIP, persistencia, sorting técnico, cache concreta.

No debe decidir reglas de lectura que pertenezcan a Domain/Application.

### Presentation.Avalonia

Contiene views, viewmodels, commands UI, bindings, servicios Avalonia y wiring visual.

No debe hacer parsing de formatos ni persistencia directa salvo a través de casos de uso/servicios.

---
