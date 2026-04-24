# 13. Estructura esperada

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
    MangaReader.Presentation.Avalonia.Tests/
  assets/
  tools/
```

Reglas:

- no crear proyectos nuevos sin justificación;
- no mezclar tests dentro de `src`;
- actualizar `docs/` cuando cambie dirección técnica;
- evitar carpetas vagas como `Common`, `Helpers`, `Utils` si no tienen propósito explícito.

---
