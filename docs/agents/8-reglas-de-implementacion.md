# 8. Reglas de implementación

Antes de escribir código, aclarar internamente:

- problema exacto;
- capa responsable;
- comportamiento visible esperado;
- qué queda fuera de alcance.

Durante la implementación:

- hacer cambios pequeños;
- mantener UI desacoplada de filesystem/persistencia;
- usar interfaces estables;
- evitar abstracciones “por si acaso”;
- preservar comportamiento visible salvo instrucción contraria;
- no degradar rendimiento percibido.

Después de implementar:

- indicar archivos modificados;
- motivo;
- riesgos/deuda;
- validación realizada o pendiente.

---
