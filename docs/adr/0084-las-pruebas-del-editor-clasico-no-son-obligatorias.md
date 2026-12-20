# ADR-0084: Las pruebas del editor clásico no son obligatorias

- **Estado:** **aceptado**
- **Fecha:** 2026-12-20
- **Decisores:** dueño del repo (**decide**, en el chat: «Sí, quitalas, si se rompe el editor clásico se usa el nuevo, el objetivo es que el usuario se
  acostumbre a lo nuevo»); Claude (redacción)
- **Iniciativa relacionada:** ninguna; rama `fix/pruebas-del-clasico-no-obligatorias`
- **Modifica a:** [ADR-0052](0052-editor-clasico-legacy-ventana-rackcad-soportada.md), punto 3

## Contexto

ADR-0052 dejó el editor clásico sin funciones nuevas ni arreglos, y separó las pruebas que solo miran su pantalla en la categoría «Legacy»: fuera del día a
día, pero dentro de la CI y de cada integración. Son 451 de las 4 523 de la suite de ventanas y 35 de las 23 378 de Core. En la suite de ventanas
ocuparon el 11 % del tiempo en las dos corridas locales del 2026-12-19 y el 2026-12-20.

Un fallo en ellas pararía una integración por algo que ya se decidió no arreglar.

## Decisión

1. **Ningún paso del proceso exige las pruebas Legacy, y la CI no las corre.** «Full» significa todas las pruebas menos esas, en local y en la CI.
2. **Se quedan en el código y se pueden correr a mano** con `--filter "Category=Legacy"` hasta que se retire el clásico. Siguen compilando con las demás.
3. **Un fallo Legacy no bloquea nada.** Si algo del clásico se rompe, se usa la ventana RackCad.
4. **El criterio para marcar una prueba como Legacy no cambia** (`AGENTS.md`). Una prueba que abre una ventana clásica para comprobar cálculo, BOM,
   guardado o código compartido sigue siendo obligatoria.

## Alternativas consideradas

- **Dejarlas como estaban** — cuestan tiempo en cada integración y su fallo no llevaría a ningún arreglo.
- **Borrarlas ya** — ahorra lo mismo. Mientras el clásico siga en el producto, todavía pueden servir para entender un fallo suyo.
- **Quitar también las que abren el clásico para probar otra cosa** — son otras 781, y según el criterio de clasificación protegen código que usa la
  ventana nueva. Hay que revisarlas una a una.

## Consecuencias

- Positivas: corridas más cortas, y ninguna integración parada por una pantalla sin soporte.
- Negativas: si un cambio rompe una pantalla clásica, nadie se entera hasta abrirla. Hoy todavía la abren `RACKEDITAR` y las órdenes clásicas, y la ventana
  RackCad no cubre todo lo que hace el clásico (ADR-0052, punto 4).
- Qué vigilar: que no se marque como Legacy una prueba que protege código compartido.

## Referencias

- [`AGENTS.md`](../../AGENTS.md), «Comandos canonicos» y «Pruebas — definicion de terminado».
- [ADR-0033](0033-validacion-por-clase-de-evidencia-y-sha-exacto.md) y [ADR-0083](0083-el-cierre-documental-se-acredita-con-su-ci.md): qué evidencia
  exige cada paso. No cambian.
