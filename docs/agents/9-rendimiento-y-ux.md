# 9. Rendimiento y UX

La app debe sentirse rápida aunque internamente siga evolucionando.

Reglas:

- No bloquear UI en lectura/descompresión.
- Cancelar cargas obsoletas.
- Limitar memoria de cache/bitmaps.
- No decodificar más páginas de las necesarias.
- Priorizar tiempo a primera página.
- Mantener navegación y fullscreen consistentes.
- Evitar ruido visual durante lectura.

Para modo continuo:

- preferir lazy loading/cache controlado sobre carga eager ilimitada;
- liberar recursos fuera de ventana visible;
- mostrar progreso claro si hay preparación costosa.

---
