# ADR-0083: El cierre documental se acredita con la CI de su propio SHA

- **Estado:** **aceptado**
- **Fecha:** 2026-12-20
- **Decisores:** dueño del repo, que lo aceptó al ordenar la integración («Sí, hay que integrar las 3»); Claude (redacción)
- **Iniciativa relacionada:** ninguna; rama `fix/regla-cierre-documental`, a pedido del dueño («me agradaría reducir tiempos de
  prueba de suite o cuando se corre la suite de forma innecesaria»)

## Contexto

Al integrar, el último commit de la rama es el cierre: solo actualiza documentos. `AGENTS.md` y la lista de `WORKFLOW.md` §5 le exigían las dos
suites completas en local, además de su propia corrida de CI. Esa corrida de CI ejecuta las mismas dos suites, completas y sobre ese mismo commit.

Así, al integrar el arreglo de los tiempos de la CI (cierre `f32d4c6e`, un solo archivo de `docs/`), la corrida de CI tardó 6 minutos y la repetición en
local, 50. La suite de ventanas, además, quita el foco de la pantalla mientras corre. Ninguna de las dos repeticiones podía decir nada del producto
que no hubieran dicho ya las del Candidato, porque entre los dos commits no cambia ni código, ni pruebas, ni build.

`WORKFLOW.md` §4.5.4 ya pedía al cierre solo dos cosas, la comprobación mecánica y la CI verde. Las otras dos frases pedían más.

## Decisión

Un commit de cierre que **solo toca documentación** se acredita con su propia corrida de CI de `push`, con todos los trabajos requeridos en verde sobre su
SHA exacto. Las suites no se repiten en local.

- «Solo documentación» se comprueba, no se declara: `git diff --name-only <candidato>..<cierre>` no lista nada fuera de `docs/`, `README.md` o
  `CLAUDE.md`. `AGENTS.md` no está en la lista.
- Si lista otra cosa, no es un cierre documental y exige todo lo del Candidato.

No cambian: las dos suites en local del Candidato, Core completo al cerrar cada gate funcional, la CI posterior al merge, la cobertura ni la validación
del dueño.

## Alternativas consideradas

- **Dejarlo igual** — repite casi una hora por integración sin evidencia nueva.
- **Reutilizar las suites del Candidato** — contradice la regla de SHA exacto. Aquí no se reutiliza nada: el cierre tiene su propia evidencia, la de
  su CI.
- **No exigir nada al cierre** — hay pruebas que leen los documentos, así que un cierre sí puede romper la suite. La CI las corre.
- **Quitar también las suites locales del Candidato** — es otra decisión: el Candidato lleva el producto, y Core en Windows y en el servidor no son la
  misma clase de evidencia.

## Consecuencias

- Positivas: cada integración se ahorra las dos suites en local del cierre, y el equipo del dueño queda libre ese rato.
- Negativas: un fallo que dependa de un documento y solo aparezca en Windows no se vería en Core antes del merge, porque el servidor corre Core en Linux.
  La suite de ventanas sí corre en Windows en los dos sitios.
- Qué vigilar: que la excepción no se extienda por analogía al Candidato ni a un commit que toque algo más que documentos.

## Referencias

- [`AGENTS.md`](../../AGENTS.md), «Pruebas — definicion de terminado».
- [`docs/WORKFLOW.md`](../WORKFLOW.md), §4.5 y §5.
- [ADR-0033](0033-validacion-por-clase-de-evidencia-y-sha-exacto.md) §§3–5 y [ADR-0045](0045-workflow-v2-ciclo-evidencia-e-integracion.md) punto 7, que
  no cambian.
