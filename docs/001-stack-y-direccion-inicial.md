# ADR 001 — Stack y dirección inicial del proyecto

- **Estado:** Aprobada
- **Fecha:** 2026-04-21
- **Contexto:** Inicio del proyecto

---

# 1. Título

Decidir el stack principal, la dirección técnica inicial y el alcance operativo de la primera ronda del lector de manga/cómics.

---

# 2. Contexto

El proyecto busca construir un lector de manga/cómics de escritorio inspirado en CDisplay, tomando como referencia principalmente:

- rapidez percibida
- simplicidad de uso
- lectura sin fricción
- navegación fluida
- interfaz poco intrusiva

Sin embargo, no se pretende replicar CDisplay como producto legado ni depender de su código, sino construir una base moderna y mantenible que permita evolucionar el producto por rondas.

Desde el inicio también se decidió que el proyecto debe ser **multiplataforma**, por lo que la elección de stack y arquitectura debe respetar ese objetivo.

---

# 3. Problema a resolver

El proyecto necesitaba definir con claridad:

1. qué lenguaje usar
2. qué framework de UI adoptar
3. qué estilo de arquitectura aplicar
4. qué alcance debe tener la primera ronda
5. cómo evitar que el proyecto arranque de forma difusa o sobrediseñada

Sin esta decisión, los agentes de desarrollo podrían:
- desviarse de la visión principal
- introducir tecnologías incompatibles con multiplataforma
- mezclar lógica de lectura con UI
- agregar alcance fuera de foco
- producir una base difícil de mantener

---

# 4. Decisión

Se decide adoptar como base inicial del proyecto:

## 4.1 Lenguaje
**C#**

## 4.2 Framework de UI
**Avalonia**

## 4.3 Arquitectura
Arquitectura por capas, con separación entre:

- Domain
- Application
- Infrastructure
- Presentation.Avalonia

Con uso de **MVVM** en la capa de presentación cuando corresponda.

## 4.4 Persistencia inicial
Persistencia local simple mediante:
- JSON como primera opción
- SQLite si aparece una necesidad clara que lo justifique

## 4.5 Alcance funcional de la Ronda 1
La primera ronda se enfoca solo en construir el núcleo del lector:

- abrir carpeta con imágenes
- abrir archivos CBZ
- enumerar páginas correctamente
- mostrar primera página
- navegar siguiente/anterior
- fullscreen
- modos básicos de ajuste
- persistencia de progreso
- base preparada para caché y precarga mínima

---

# 5. Decisiones derivadas

A partir de esta ADR quedan definidas estas reglas:

## 5.1 No usar WPF
WPF queda descartado para este proyecto por no alinearse con el objetivo multiplataforma.

## 5.2 No mezclar lógica de lectura con UI
La lógica central del lector no debe depender de Avalonia.

## 5.3 No introducir alcance fuera de la Ronda 1
No se implementarán por iniciativa propia en esta etapa:
- nube
- OCR
- IA
- scraping
- catálogo online
- plugins
- móvil
- biblioteca avanzada
- metadatos enriquecidos

## 5.4 Construcción por rondas
El proyecto se desarrollará en etapas cerradas, cada una con objetivos claros y criterios de aceptación verificables.

## 5.5 Uso de contexto de agente
Se reconoce como parte del flujo del repositorio:
- el uso de **Engram**
- la skill **desktop-apps**
- la skill complementaria de arquitectura del lector

---

# 6. Justificación

## 6.1 Por qué C#
Se eligió C# porque ofrece un equilibrio fuerte entre:
- productividad
- claridad
- ecosistema .NET
- soporte para apps de escritorio
- capacidad de estructurar bien el proyecto
- velocidad suficiente para este tipo de lector

## 6.2 Por qué Avalonia
Se eligió Avalonia porque permite una base multiplataforma razonable desde el inicio sin abandonar el ecosistema .NET.

Esto evita tener que:
- arrancar en Windows-only con WPF
- replantear la UI demasiado pronto
- romper la dirección del producto si luego se quiere expandir a Linux o macOS

## 6.3 Por qué arquitectura por capas
Se eligió separación por capas para evitar que el proyecto nazca acoplado a la UI o al acceso a archivos.

La separación facilita:
- pruebas
- mantenimiento
- evolución del producto
- incorporación futura de nuevos formatos
- revisión técnica por agentes

## 6.4 Por qué limitar tanto la Ronda 1
Se limita el alcance porque el valor real al inicio está en:
- experiencia de lectura
- claridad arquitectónica
- rapidez percibida
- estabilidad del núcleo

Agregar muchas funcionalidades desde el principio aumentaría complejidad sin validar primero el corazón del producto.

---

# 7. Consecuencias

## Consecuencias positivas
- el proyecto arranca con dirección clara
- el stack está alineado con multiplataforma
- los agentes tienen menos margen de desviación
- la arquitectura queda preparada para crecer
- se protege el foco de la primera ronda

## Consecuencias negativas o costos
- Avalonia puede requerir más cuidado que una opción Windows-only madura como WPF
- algunas decisiones de UI pueden requerir más validación
- se posponen funcionalidades que podrían parecer atractivas a corto plazo
- el producto inicial será más estrecho en alcance

---

# 8. Alternativas consideradas

## Opción: C# + WPF
### Ventaja
- muy maduro para desktop Windows
- excelente tooling clásico

### Motivo para descartarla
No cumple el objetivo de arrancar con dirección multiplataforma.

## Opción: C++ + framework nativo o Qt
### Ventaja
- alto control y potencial de rendimiento

### Motivo para descartarla
Aumenta demasiado la complejidad de arranque respecto al valor que se busca en esta fase.

## Opción: Rust + framework UI
### Ventaja
- seguridad de memoria
- muy buena base técnica a largo plazo

### Motivo para descartarla
Incrementa el costo de arranque y coordinación sin una ventaja inmediata suficiente para la primera ronda.

---

# 9. Regla de revisión futura

Esta ADR solo debe revisarse si ocurre uno de estos casos:

1. Avalonia demuestra ser un bloqueo real para la experiencia objetivo.
2. Cambia el objetivo de multiplataforma.
3. La arquitectura elegida demuestra fricción estructural seria.
4. El alcance del producto cambia de forma material.

Si nada de eso ocurre, esta ADR debe mantenerse como decisión vigente de arranque.

---

# 10. Resultado esperado

Con esta decisión, el proyecto debe arrancar como:

- lector multiplataforma de escritorio
- construido en C#
- con Avalonia
- con arquitectura limpia
- guiado por rondas
- enfocado primero en replicar la esencia de CDisplay, no en competir todavía por cantidad de funciones
