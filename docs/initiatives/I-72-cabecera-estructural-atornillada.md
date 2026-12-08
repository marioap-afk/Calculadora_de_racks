---
schema: rackcad-initiative/v2
id: I-72
title: Cabecera estructural atornillada
type: feature
status: integrated
workflow: V2
conceptual_initiative: I-72
delivery_unit: I-72
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-04, M-05, M-06, M-08]
branch: feature/cabecera-estructural-atornillada
base_branch: main
priority:
size:
depends_on: [I-64]
conflicts_with: [I-69]
hot_files: [docs/ROADMAP.md, assets/catalogs/, src/RackCad.Plugin/RackCabeceraCommands.Door.cs]
coordination_strategy: los datos de catálogo los dicta el Owner; I-69 y Largueros intactos; no se escribe en los archivos de la ventana que edita Largueros; toda intersección se coordina antes de escribir
context_packs: [catalogs-data, persistence, ui-editors, autocad-plugin, delivery-validation]
consumes: [Rack Identity, View Identity, RACKDUPLICAR / Restamp Identity, Unknown-field Preservation in Persisted Envelopes, Shared View Foundation AUTH-08, ventana RackCad (I-64, ADR-0052)]
extends: [Shared View Foundation AUTH-13 (comparador de cabecera), Shared View Foundation AUTH-12 (papel de la placa de celosía), Computed Parameters & Project Summary (lector de diseño de cabecera y puerta de salida)]
introduces: []
discovery_ref: docs/initiatives/I-72-discovery.md
freeze_ref: docs/initiatives/I-72-proposal-v6.md
freeze_delta_ref:
amendment_refs: [docs/initiatives/I-72-A-1.md, docs/initiatives/I-72-A-2.md, docs/initiatives/I-72-A-3.md, docs/initiatives/I-72-A-4.md, docs/initiatives/I-72-A-5.md, docs/initiatives/I-72-A-6.md, docs/initiatives/I-72-A-7.md, docs/initiatives/I-72-A-8.md, docs/initiatives/I-72-A-9.md, docs/initiatives/I-72-A-10.md, docs/initiatives/I-72-A-11.md, docs/initiatives/I-72-A-12.md, docs/initiatives/I-72-A-13.md, docs/initiatives/I-72-A-14.md, docs/initiatives/I-72-A-15.md, docs/initiatives/I-72-A-16.md, docs/initiatives/I-72-A-17.md, docs/initiatives/I-72-A-18.md]
ov_assignment_ref: docs/initiatives/I-72-proposal-v6.md
decision_refs: [docs/automation/decisions/I-72.md]
evidence_ref: docs/automation/evidence/I-72-evidence.md
automation_state_path:
requires_ci: true
requires_plugin_build: true
requires_autocad: true
requires_owner_decision: true
requires_owner_validation: true
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-72 — Cabecera estructural atornillada

Estado: **INTEGRADA** (2026-12-08). `FINAL_CANDIDATE_SHA` = `8be9134d`, con READY-01..READY-09 cumplidos, conformidad del Architect y del Coordinador (SAME-SESSION ROLE) y Owner Validation APROBADA ([decisiones](../automation/decisions/I-72.md) §50, [evidencia](../automation/evidence/I-72-evidence.md) §§69–70). Freeze: [Proposal V6](I-72-proposal-v6.md) con A-1…A-18. Merge, CI posterior y limpieza en el tag `integration/I-72`.

**G1 y G2 cerrados.** La [Proposal V6](I-72-proposal-v6.md) quedó congelada el 2026-11-29 y el Owner aceptó
[ADR-0053](../adr/0053-cabecera-estructural-construccion-catalogo-y-frontera-de-persistencia.md).
El [registro de decisiones](../automation/decisions/I-72.md) §§12–13 documenta la autorización de cierre y la conformidad.
**A-6, A-7, A-8, A-9, A-10, A-11, A-12, A-13, A-14, A-15, A-16, A-17 y A-18 implementadas.** La [integración en sistemas](I-72-A-6.md) sigue la validación de la cabecera suelta de A-5. [A-7](I-72-A-7.md) la corrige tras la revisión del 2026-12-03. [A-8](I-72-A-8.md) la simplifica: un rack usa un solo tipo de cabecera. El Owner aceptó [ADR-0054](../adr/0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md) el 2026-12-03. El smoke técnico de A-8 terminó en FAIL (evidencia §44). [A-9](I-72-A-9.md) corrige sus hallazgos y el poste reforzado estructural; el hallazgo H-5, el tope posterior del Push Back estructural, espera un dato del Owner. El smoke se repitió sobre `ca864843` y lo corregido pasa (evidencia §46); H-5 sigue abierto. El Owner dijo que el tope de la cabecera estructural es una pieza propia, aún sin bloque, que va en el troquel (decisiones §25). [A-10](I-72-A-10.md) deja el Push Back estructural sin tope posterior, ni dibujado ni contado, hasta que esa pieza exista. El smoke enfocado de A-10 sobre `4c98b49e` pasa (evidencia §48). El Owner ordenó aplicar ya la misma regla al Selectivo estructural (decisiones §26): [A-11](I-72-A-11.md) lo deja sin topes, ni dibujados ni contados, hasta que esa pieza exista. La ronda de A-11 sobre `2afe0fbc` pasa Core Full, UI Full y el CI (evidencia §49). Su smoke en AutoCAD no se ejecutó: espera el permiso del Owner para controlar AutoCAD. El Owner ordenó corregir el medio frente del Selectivo, formado y estructural (decisiones §27): [A-12](I-72-A-12.md) deja el poste intermedio estructural en la frontal, no coloca la cabecera a la que no llega ningún larguero, da bota elegible al poste intermedio y deja elegir el tramo calculado. El smoke de A-11 y A-12 sobre `b11a01d6` pasa salvo el hallazgo H-7 (evidencia §51), y el Owner ordenó corregirlo (decisiones §30). La corrección sobre `77eddd66` pasa Core Full, UI Full y el CI (evidencia §52); su smoke enfocado en AutoCAD pasa en formada y en estructural, sin capturas (evidencia §53). Una revisión independiente de la rama dejó ocho hallazgos, y el Owner ordenó corregir tres en una ronda (decisiones §32): R-1, la causa del fallo repetido de seis pruebas de binding en el CI (evidencia §47); R-2, el desviador en la frontal de otro fondo; y R-7, las caras de la bota en la tabla por poste. Los tres están corregidos en `cf123fe0`, con Core Full, UI Full, CI y smoke enfocado (evidencia §54); R-7 corrige un dato que la ventana hoy no muestra. El Owner ordenó continuar con la siguiente ronda (decisiones §35): corrige R-3, la planta de Dinámico y Push Back estructurales; R-5, la longitud de los protectores laterales en el BOM; R-6, el corte lateral de un poste junto a un tramo vacío; R-8, cambiar el tipo de cabecera y volver; y cuatro detalles menores de la ventana. Está hecha en `526682e2`, con Core Full, UI Full y CI (evidencia §55), y su smoke enfocado pasa (evidencia §56). Para R-4 el Owner dio un dato (decisiones §36, con precisiones en la §37): en un poste CPS, la guía de entrada y el desviador van en el mismo troquel que el larguero. Esa corrección está hecha en `5b44125b`, con Core Full, UI Full y CI (evidencia §57); su smoke enfocado pasa en el Dinámico (evidencia §58), y en Push Back y Selectivo pasa en el smoke hecho por la sesión (evidencia §65). El smoke rápido del Owner dejó dos hallazgos sin corregir: el larguero intermedio del poste derivado reforzado y el suelo de la bota y la defensa sobre la placa soldada (evidencia §59). El Owner ordenó corregir el primero: el larguero intermedio va en el origen del poste (decisiones §38 y §39); corregido en `c88a5964` (evidencia §60), sin smoke. El segundo espera el cambio del bloque de la placa soldada. El Owner pidió travesaños también en el troquel de arriba de la placa M (decisiones §40): [A-13](I-72-A-13.md) deja poner hasta cuatro por horizontal, con un campo propio; implementado en `e0839ccb` (evidencia §61). Su smoke, hecho por la sesión, pasa OV-3 y OV-12 (evidencia §65); el Owner confirmó que el travesaño de arriba va orientado como el de abajo (decisiones §43). El Owner informó de su smoke: el larguero intermedio queda bien; el larguero de salida de una cama de Push Back que termina en un poste derivado reforzado, no (evidencia §62). La causa está localizada. El Owner ordenó llevarlo al origen del poste, solo en estructural (decisiones §41): [A-14](I-72-A-14.md) fija la regla; implementado en `98a8b2dc` (evidencia §63). Su smoke en AutoCAD, hecho por la sesión por orden del Owner, pasa en el lateral y en la planta (evidencia §64). Queda sin regla la cama corta de un rack de dos lados que termina en el poste derivado con postes distintos en sus dos líneas. La bota de R-4 sigue esperando su dato. I-73 está integrada en `main` y la rama la trajo con un merge de `main` (`0220ce5c`). El Owner dijo que el poste tope del formado sirve en una cabecera estructural y dio su punto en el troquel del CPS (decisiones §45): [A-15](I-72-A-15.md) fija la regla para el Selectivo; implementado en `c52ef5b1` (evidencia §66). El Owner lo probó, «Funciona bien», y pidió lo mismo en el Push Back (decisiones §46): [A-16](I-72-A-16.md) pone el poste tope en el tope posterior del Push Back estructural; implementado en `081c1e1b` (evidencia §67). El Owner lo probó, «Funciona bien en el pushback también», movió el origen del bloque de la placa soldada al suelo y dio su `MONTAJE_POSTE` (decisiones §47): [A-17](I-72-A-17.md) lo pone en el catálogo y responde el hallazgo 2 de la evidencia §59; implementado en `d30623cb` (evidencia §68). El Owner lo probó: «Funciona bien la placa». Preguntó qué quedaba pendiente y pasó a `docs/ideas-futuras.md` todo lo que la evidencia §68 lista, incluida la parte de R-4 que esperaba su dato (decisiones §48). Al preparar el Candidato, READY-09 encontró que A-6 se editó después de versionarse: [A-18](I-72-A-18.md) registra esas ediciones (decisiones §49). Candidato declarado: `8be9134d` (evidencia §69). Owner Validation aprobada (decisiones §50, evidencia §70). [A-1](I-72-A-1.md) añade las dos operaciones de claro en la cabecera suelta y
[A-2](I-72-A-2.md) incorpora el canal de 4 in. [A-4](I-72-A-4.md) separa las plantillas de los perfiles de poste. [A-5](I-72-A-5.md) recupera la celosía de plantilla al volver a 3 in. La identidad del Candidato y las instrucciones OV-1…OV-11 están en la [ficha de A-5](../automation/evidence/I-72-evidence.md#40-ronda-a-5-y-candidato-para-owner-validation).

## 1. Identidad y agrupación

Unidad única `I-72` de la iniciativa conceptual `I-72`. Abierta por la orden G0 del Coordinador, transmitida por el Owner (caso (d) de
[WORKFLOW](../WORKFLOW.md) §2; fila creada en el bootstrap posterior al reclamo). Las órdenes literales son la fuente del alcance:
[decisiones](../automation/decisions/I-72.md) §1 (G0) y §4 (Discovery y Proposal).

Arquetipo **propuesto por el Ejecutor: FOUNDATION EVOLUTION**, por M-02, M-04, M-05, M-06 y M-08 (Discovery §10); el Architect lo
confirmó en su ronda 1. Lo decide el Coordinador
y el Architect puede elevarlo ([INITIATIVE_LIFECYCLE](../INITIATIVE_LIFECYCLE.md) §3).

## 2. Objetivo

Una categoría nueva de cabecera, **estructural atornillada**: poste de canal con placas soldadas y celosía de ángulo atornillada a
esas placas. La unidad cubre geometría, disposición, longitudes, vistas, BOM y persistencia, solo en la ventana RackCad soportada y
solo como cabecera suelta. Caso inicial: poste de canal de 3 in y ángulo de 1-1/2 in.

## 3. Problema

RackCad solo arma cabeceras formadas de poste omega, con la celosía en troqueles del poste. La cabecera estructural no se puede
diseñar, dibujar ni contar. Comportamiento actual caracterizado en el [Discovery](I-72-discovery.md) §2.

## 4. Alcance y no-objetivos

Autoridad de alcance, invariantes, no-objetivos y matriz OV: la [Proposal V6](I-72-proposal-v6.md), congelada.

No-objetivos que las órdenes ya fijan:

- análisis estructural, RAM Elements, cálculo de resistencia y validación de capacidad;
- el editor clásico ([ADR-0052](../adr/0052-editor-clasico-legacy-ventana-rackcad-soportada.md));
- I-69 y Largueros;
- el catálogo AISC, diferido;
- el cambio de nombre del poste omega que hizo el Owner (decisión D-03 del Coordinador);
- inventar bloques, conexiones, dimensiones o reglas geométricas: los aporta el Owner.

## 5. Fundaciones y evolución

```text
Consumes:   Rack Identity; View Identity; RACKDUPLICAR / Restamp Identity; Unknown-field Preservation in Persisted Envelopes;
            Shared View Foundation AUTH-08; ventana RackCad (I-64, ADR-0052)
Extends:    Shared View Foundation AUTH-13 (comparador de cabecera) y AUTH-12 (papel de la placa de celosía);
            Computed Parameters & Project Summary (lector de diseño de cabecera y puerta de salida, D-26 y D-27)
Introduces: ninguna
```

La comprobación DC-08 está en el Discovery §9. El catálogo de piezas no es una entrada de FOUNDATIONS: I-72 lo extiende contra
ADR-0020 §4, con M-08 activado y un ADR nuevo que lo delimita (Discovery §11, EXP-01). `depends_on` nombra la ventana RackCad (I-64). El bootstrap nombró también el catálogo
neutral de secciones (I-36A) y se retiró: las piezas del caso inicial son piezas con bloque del catálogo legado, y AISC queda
diferido (decisión D-08 del Coordinador). La fila de ROADMAP conserva «I-36A» hasta el cierre, que es cuando puede editarse
([WORKFLOW](../WORKFLOW.md) §2).

## 6. Discovery, decisiones y Freeze

- Discovery: [I-72-discovery.md](I-72-discovery.md).
- Freeze: [I-72-proposal-v6.md](I-72-proposal-v6.md), inmutable desde su commit de Freeze. Sustituye a [V1](I-72-proposal-v1.md),
  [V2](I-72-proposal-v2.md), [V3](I-72-proposal-v3.md), [V4](I-72-proposal-v4.md) y [V5](I-72-proposal-v5.md), que quedan como
  historia.
- A-n: [A-1, claro general y recálculo de paneles](I-72-A-1.md), [A-2, canal de 4 in](I-72-A-2.md) y [A-3, selector de plantilla](I-72-A-3.md), [A-4, plantillas independientes del poste](I-72-A-4.md) y [A-5, celosía al volver a 3 in](I-72-A-5.md). [A-6, integración en sistemas](I-72-A-6.md), [A-7, correcciones tras la revisión](I-72-A-7.md), [A-8, un solo tipo de cabecera por rack](I-72-A-8.md) [A-9, correcciones del smoke de A-8 y poste reforzado estructural](I-72-A-9.md), [A-10, tope de un rack de cabeceras estructurales](I-72-A-10.md) [A-11, topes de un Selectivo de cabeceras estructurales](I-72-A-11.md) [A-12, medio frente del Selectivo](I-72-A-12.md) [A-13, travesaños en el troquel de arriba de la placa M](I-72-A-13.md) [A-14, larguero de salida de Push Back en el poste derivado reforzado](I-72-A-14.md) [A-15, poste tope en un Selectivo de cabeceras estructurales](I-72-A-15.md) [A-16, poste tope en el tope posterior de un Push Back estructural](I-72-A-16.md) [A-17, placa base soldada con su origen en el suelo](I-72-A-17.md) y [A-18, las tres ediciones de A-6 después de versionarla](I-72-A-18.md).
- Decisiones: [decisions/I-72.md](../automation/decisions/I-72.md). §3, datos del Owner; §4, orden de Discovery con D-01…D-08; §5,
  cierre de arriba; §6, largo del ángulo; §7, poste reforzado; §8, las cuatro rondas del Architect y el Freeze; §9, apertura de G1;
  §11, cierre de G1 y apertura de G2; §21, revisión de A-6 y orden de corregirla; §22, un solo tipo de cabecera por rack; §23, aceptación de ADR-0054; §24, orden de corregir el smoke de A-8 y regla del poste reforzado estructural; §25, el tope de la cabecera estructural; §26, la regla del tope se aplica ya al Selectivo (H-6); §27, medio frente del Selectivo: cuatro correcciones y tres reglas; §28, lo que se va con una cabecera que no se coloca; §29, la bota del poste intermedio; §30, orden de corregir H-7: la frontal de un fondo no dibuja la bota de una cabecera que no se coloca; §31, el Owner acepta que en el smoke de H-7 el aviso «Load Once» se contestara por script; §32, revisión independiente de la rama y orden de corregir R-1, R-2 y R-7 en una ronda; §33, el Owner guardó la biblioteca de bloques que cambió durante esa ronda; §34, ese cambio no toca a I-72; §35, segunda ronda de la revisión: R-3, R-5, R-6, R-8 y cuatro detalles menores; §45, el poste tope del formado en un Selectivo de cabeceras estructurales (A-15); §46, el poste tope en el tope posterior del Push Back estructural (A-16); §47, la placa base soldada con su origen en el suelo (A-17); §48, los pendientes de I-72 pasan a ideas futuras; §49, READY-09: A-6 se editó después de versionarse (A-18).
- ADR: [ADR-0053](../adr/0053-cabecera-estructural-construccion-catalogo-y-frontera-de-persistencia.md), `aceptado` el 2026-11-29.
  [ADR-0054](../adr/0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md), `aceptado` el 2026-12-03, ya revisado con A-8: amplía ADR-0053 para los sistemas.
- Datos del caso inicial dictados por el Owner: decisiones §10.

## 7. Dependencias, archivos calientes y coordinación

- `assets/catalogs/` es archivo caliente ([WORKFLOW](../WORKFLOW.md) §7): filas nuevas al final, sin reordenar y sin cambiar el
  encoding. Las filas de I-72 las dictó el Owner y están en la rama desde G1 (`bac9f42b`). Lo que el Owner editó fuera del
  alcance (D-03) no está en la rama: sigue respaldado fuera del repositorio ([evidencia](../automation/evidence/I-72-evidence.md)
  §5).
- I-69 (`feature/selectivo-catalogo-componentes`) sigue abierta y añade filas al final de los mismos CSV.
- Largueros (`architecture/workspace-persistente-rackcad-t6-lg`) sigue abierta sobre archivos de la ventana RackCad que I-72 no
  prevé tocar (Proposal §10).
- Ninguna de las dos se modifica desde aquí. Una necesidad sobre sus archivos es STOP y vuelve al Coordinador.
- I-73 (`feature/tope-doble-profundidad`), abierta por el Owner el 2026-12-07, cambiará los mismos archivos del tope que A-11.
  No se modifica desde aquí; la rama que se integre segunda reconcilia y conserva las dos reglas ([decisiones](../automation/decisions/I-72.md)
  §44).
- `docs/ROADMAP.md` recibe solo la fila propia; `docs/HANDOFF.md` no se toca hasta el cierre.

## 8. Gates funcionales

G0, cerrado por reclamo, bootstrap y entorno. G1, geometría, conexiones, piezas y BOM, **cerrado** con evidencia
§§9–17 y decisiones §11. G2, experiencia en la ventana RackCad, **cerrado** con evidencia §§18–26, §§29–32 y decisiones §§12–13.
La Proposal V6 §11 fija ambos gates.

## 9. Owner Validation

- Asignación OV: Proposal V6 §9, OV-1…OV-9, enmienda A-1, OV-10, enmiendas A-2…A-5, OV-11, y A-6, OV-12…OV-15. A-7 añade pasos a OV-12…OV-14. A-8 retira los pasos de mezcla de OV-12…OV-15 y pone los suyos. A-9 añade pasos a OV-12…OV-14. A-10 añade un paso a OV-14. A-11 añade un paso a OV-12. A-12 añade tres pasos a OV-12. A-13 añade un paso a OV-3 y otro a OV-12. A-14 añade un paso a OV-14. A-15 cambia el paso de A-11 en OV-12. A-16 cambia el paso de A-10 en OV-14. A-17 añade un paso a OV-11, OV-12, OV-13 y OV-14. A-18 no añade escenarios ni pasos.
- Requiere AutoCAD: sí; es una categoría nueva de dibujo.
- Requiere Owner Validation: sí; procedimiento en [validacion-manual-autocad.md](../guias/validacion-manual-autocad.md).
- Smoke técnico en evidencia §§25 y 29. Ficha del Candidato y aceptación del Owner pendiente en evidencia §33. El smoke de la integración en sistemas está en evidencia §44 y §46; el enfocado de A-10, en §48. La ronda de A-11 está en §49, sin smoke. La de A-12, en §50, sin smoke. El smoke enfocado de A-11 y A-12 está en §51, con H-7 abierto. La ronda que corrige H-7 está en §52 y su smoke enfocado, en §53. La ronda que corrige R-1, R-2 y R-7 está en §54, con su smoke enfocado. La segunda ronda de la revisión está en §55 y su smoke enfocado, en §56. La corrección de R-4 (guía de entrada y desviador) está en §57 y su smoke enfocado, parcial, en §58; el resto, en §65. El smoke rápido del Owner, con dos hallazgos, está en §59. La corrección del primero, el larguero intermedio, está en §60, sin smoke. La ronda de A-13, los travesaños en el troquel de arriba, está en §61, y su smoke, hecho por la sesión, en §65. El smoke del Owner sobre los largueros, con el hallazgo del larguero de salida, está en §62. La ronda de A-14, el larguero de salida en el origen del poste derivado, está en §63, y su smoke, hecho por la sesión, en §64. La ronda de A-15, el poste tope del Selectivo estructural, con su sabotaje y la prueba del Owner, está en §66. La ronda de A-16, el poste tope del Push Back estructural, con su sabotaje, está en §67. La ronda de A-17, la placa base soldada, con su sabotaje y las dos pruebas del Owner, está en §68. La ronda del Candidato sobre `8be9134d`, con READY-01…READY-09, Core Full, UI Full, CI y el DLL para la Owner Validation, está en §69, y la Owner Validation aprobada y el cierre, en §70.

## 10. Evidencia y entrega

- Evidencia: [I-72-evidence.md](../automation/evidence/I-72-evidence.md).
- Tag esperado: `integration/I-72`.

## 11. Criterios de aceptación

Los invariantes (§8) y la matriz OV (§9) de la Proposal V6, sobre el Candidato final.

## 12. Condiciones para detenerse

- Colisión de identificador, rama u ownership.
- Intersección con I-69, con Largueros o con un CSV compartido que no esté coordinada.
- Falta un dato geométrico: no se inventa.
- La solución pide tocar el editor clásico o entrar en análisis estructural.

## 13. Hallazgos fuera de alcance

- En la cabecera formada el BOM no usa el largo dibujado y cuenta diagonales por cara que el dibujo no muestra (Discovery §11,
  EXP-08). Va a `docs/ideas-futuras.md` en el cierre.
