# 7. Patrones arquitectónicos esperados

Evaluar patrones solo cuando aporten valor real:

- MVVM.
- Command.
- Strategy.
- State.
- Factory.
- Repository.
- Adapter.
- Facade.
- Cache / Lazy Loading.

No introducir patrones por pureza. Solo hacerlo si reduce acoplamiento real, mejora testabilidad/rendimiento, evita duplicación o facilita una evolución probable.

## Señales de mala ubicación de lógica

- ViewModels leyendo archivos directamente.
- Code-behind con navegación de dominio o persistencia.
- Infrastructure decidiendo reglas de lectura.
- Condicionales grandes por modo de lectura repartidos por UI.
- Settings de usuario mezclados con estado efímero de sesión.
- Modelos duplicados entre capas sin razón.

---
