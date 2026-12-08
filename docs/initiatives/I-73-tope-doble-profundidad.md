---
schema: rackcad-initiative/v2
id: I-73
title: Tope en la cara exterior del Selectivo de doble profundidad
type: feature
status: implementing
workflow: V2
conceptual_initiative: I-73
delivery_unit: I-73
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-04, M-05, M-08]
branch: feature/tope-doble-profundidad
base_branch: main
priority:
size:
depends_on: [I-46, I-64]
conflicts_with: [I-72, I-69]
hot_files: [docs/ROADMAP.md, src/RackCad.Application/Systems/Selective/SelectiveSafetyPlacement.cs, src/RackCad.Application/Systems/Selective/SelectiveTopePlan.cs, src/RackCad.UI/VentanaRackCad/RackCadSafetyPanel.cs, src/RackCad.Domain/Systems/Selective/SelectivePalletDesign.cs, src/RackCad.Application/VentanaRackCad/SelectiveDraftEditor.cs]
coordination_strategy: rama propia desde main y aparte de I-72; los archivos del tope que I-72 también cambia se reconcilian al integrar la segunda, conservando las dos reglas; I-69 y Largueros intactos; el editor clásico no se modifica
context_packs: [system-selective, ui-editors, persistence]
consumes: []
extends: []
introduces: []
discovery_ref: docs/initiatives/I-73-discovery.md
freeze_ref: docs/initiatives/I-73-proposal-v4.md
freeze_delta_ref:
amendment_refs: [docs/initiatives/I-73-A-1.md, docs/initiatives/I-73-A-2.md]
ov_assignment_ref: docs/initiatives/I-73-proposal-v4.md
decision_refs: [docs/automation/decisions/I-73.md]
evidence_ref: docs/automation/evidence/I-73-evidence.md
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

# I-73 — Tope en la cara exterior del Selectivo de doble profundidad

Estado: **Owner Validation pendiente sobre el DLL de `48ed5f01`, con las enmiendas [A-1](I-73-A-1.md) y [A-2](I-73-A-2.md); sin
smoke y con G1 después de la OV, por orden del Owner ([decisiones](../automation/decisions/I-73.md) §16).** El smoke sobre `3098b580` dio
FAIL ([evidencia](../automation/evidence/I-73-evidence.md) §8); el Owner autorizó A-1 (decisiones §13) y el smoke sobre `c30c503d` pasó
(evidencia §10, decisiones §15). A-2 quita «Uno compartido» de «Contra qué fondo» (decisiones §16), y `c30c503d` dejó de ser el
Candidato. No hay Candidato declarado hasta que G1 cierre después de la OV. Sin integrar en `main`. Freeze:
[Proposal V4](I-73-proposal-v4.md) (2026-12-07) con A-1 y A-2.

## 1. Identidad y agrupación

Unidad única `I-73` de la iniciativa conceptual `I-73`. Abierta por orden directa del Owner en el chat de la sesión principal (caso (d)
de [WORKFLOW](../WORKFLOW.md) §2; fila creada en el bootstrap posterior al reclamo). Los mensajes literales del Owner y la regla que
confirmó son la fuente del alcance: [decisiones](../automation/decisions/I-73.md) §1. El mismo día el Owner amplió el alcance a
cualquier número de fondos, con un solo modelo (§4). El título, la rama y el nombre de este archivo se quedan como en el reclamo.

Arquetipo **sin proponer**: lo propone el Discovery con su evidencia ([INITIATIVE_LIFECYCLE](../INITIATIVE_LIFECYCLE.md) §3).
`archetype` vacío y `materiality: []` son provisionales, no una conclusión negativa: M-01..M-08 siguen UNKNOWN y, ante la duda, rige el
arquetipo superior.

## 2. Objetivo

En el Selectivo, con cualquier número de fondos, poder poner el tope en cualquier posición a lo ancho del rack: una de sus dos caras o
un hueco entre dos fondos, con un solo modelo y las mismas palabras en todos los casos. Izquierda y derecha se leen en la lateral y la
planta tal como RackCad las dibuja, con el fondo 1 a la izquierda. El caso que originó la iniciativa: un rack de 2 fondos pegado a una
pared lleva el tope en la cara de la pared, no en el hueco entre los fondos. RackCad dibuja el tope directamente en su posición; no se
resuelve espejando el dibujo, porque se espejarían también las cotas y los textos.

## 3. Problema

Lo describe el Owner ([decisiones](../automation/decisions/I-73.md) §1 y §4): con dos fondos se puede elegir izquierda, derecha o
ambas, pero el tope siempre queda en el centro, y no hay forma de ponerlo en el primer o en el segundo fondo según el lado por el que
se carga. Además, los casos de 1, 2, 3 y 4 fondos tienen que ser homogéneos en sus descripciones y conceptos.

Lectura del código en la base (INFERENCE; se mide en el Discovery, DC-01; la tabla por número de fondos está en las
[decisiones](../automation/decisions/I-73.md) §4):

- Con 2 o más fondos, ninguna combinación pone el tope en la cara izquierda. La cara derecha solo se alcanza con el último fondo y
  «Derecha», sin que la ventana lo explique.
- «Izquierda» y «Derecha» significan las caras del rack con 1 fondo y, con 2 o más, a cuál de los dos postes del hueco se pega el tope
  (`SelectiveSafetyPlacement.TopeSpots`).
- «Fondo k» significa el hueco que sigue al fondo k, salvo en el último fondo, donde significa el propio fondo.

## 4. Alcance y no-objetivos

Alcance, según el modelo que confirmó el Owner para cualquier número de fondos ([decisiones](../automation/decisions/I-73.md) §4,
que amplía §1):

- «Dónde va el tope» elige una posición a lo ancho del rack, de izquierda a derecha: «Cara izquierda», «Entre fondo k y fondo k+1» y
  «Cara derecha». Con 1 fondo solo hay las dos caras.
- «Contra qué fondo» se pregunta solo entre dos fondos: el de la izquierda, el de la derecha, los dos o uno compartido ([A-2](I-73-A-2.md)
  quita «uno compartido»). En una cara hay
  un solo poste y no se pregunta.
- Por omisión, el hueco del centro, como hoy; con 3 fondos, entre el fondo 2 y el 3.
- «Las dos caras» se conserva solo con 1 fondo, como hoy.
- Las mismas palabras en el campo, en su ayuda y en el resumen del tope.
- La lateral, la planta, el BOM y las celdas apagadas siguen la posición elegida. «Dibujar también en la frontal» no cambia: cada fondo
  dibuja el tope en su frontal si está marcado y el tope se dibuja, sea cual sea la posición ([Proposal V4](I-73-proposal-v4.md) §3.7).
- Los racks ya dibujados no cambian.
- **Preparado para el tope estructural**, por orden del Owner: la regla no depende del tipo de cabecera. En la rama de I-72, el Selectivo
  con cabecera estructural todavía no lleva tope. Allí el Owner dijo que ese tope es una pieza propia, aún sin bloque, que va en el
  troquel, y A-11 deja el Selectivo estructural sin topes hasta que esa pieza exista (decisiones de I-72, §25 y §26). Cuando exista,
  el mismo modelo le sirve, sin una regla aparte.

No-objetivos:

- espejar el dibujo o las anotaciones;
- el editor clásico ([ADR-0052](../adr/0052-editor-clasico-legacy-ventana-rackcad-soportada.md)), que no se modifica;
- Push Back, Dinámico y los demás sistemas;
- I-69 y Largueros;
- inventar piezas, bloques, medidas o reglas geométricas: la pieza de tope estructural todavía no tiene bloque y no se crea aquí;
- análisis estructural y RAM Elements.

Preguntas abiertas para el Discovery, sin decidir:

- cómo se lee en el modelo nuevo lo que hoy está guardado («Cuántos», «Fondo» y «Lado») sin mover ningún tope;
- qué fondo muestra la frontal cuando está marcado «Dibujar también en la frontal»;
- que un rack con los campos nuevos no los pierda si se edita con el editor clásico, que no se modifica.

Las dos preguntas sobre «Ambos» en la cara exterior y sobre «Cuántos» quedaron resueltas por el modelo (decisiones §4).

## 5. Fundaciones y evolución

```text
Consumes:   ADR-0014 (copia y persistencia de la seguridad); ADR-0052 (la ventana es el editor soportado)
Extends:    ninguna fundación declarada
Introduces: ninguna
```

Completado tras DC-08 ([Discovery](I-73-discovery.md) §9). M-08 (adenda §14 del Discovery): el «Aceptar» del clásico pierde el campo
nuevo, una excepción acotada a ADR-0014 que aceptó el Owner (decisiones §7 y §8) y que se registra como nota posterior en ADR-0014.
Las listas vacías del encabezado no afirman ausencia. `depends_on` nombra las dos fundaciones integradas que
la regla consume: el tope por lado del Selectivo (I-46, ID12) y la ventana RackCad (I-64).

## 6. Discovery, decisiones y Freeze

- Discovery: [I-73-discovery.md](I-73-discovery.md), por la orden de [decisiones](../automation/decisions/I-73.md) §6, con la
  revisión del Coordinator en la misma sesión (`SAME-SESSION ROLE`). Su EXP-01 clase A la cerró el Owner (decisiones §7 y, con el
  alcance exacto, §8). Adenda §14 tras la revisión del Architect.
- Proposal: [V1](I-73-proposal-v1.md), `BLOCKED — OWNER DECISION` del Architect (decisiones §8); [V2](I-73-proposal-v2.md),
  `CHANGES REQUIRED` (solo AR-17); [V3](I-73-proposal-v3.md), `CHANGES REQUIRED` (solo AR-22); [V4](I-73-proposal-v4.md),
  `AGREED` (rondas en la [evidencia](../automation/evidence/I-73-evidence.md) §4).
- Prototipo de la interfaz: aprobado por el Owner ([decisiones](../automation/decisions/I-73.md) §5). Es un lienzo privado del
  Owner, fuera del repositorio, y no es un Freeze.
- Freeze: [Proposal V4](I-73-proposal-v4.md), congelada en `0fbc9234` (blob `3bcc9f85`); identidad en la
  [evidencia](../automation/evidence/I-73-evidence.md) §5.
- Freeze delta: no aplica.
- A-n: ninguna.
- Decisiones: [decisions/I-73.md](../automation/decisions/I-73.md).

## 7. Dependencias, archivos calientes y coordinación

- I-72 (`feature/cabecera-estructural-atornillada`) sigue abierta y cambia los mismos archivos del tope: `SelectiveSafetyPlacement.cs`,
  `SelectiveTopePlan.cs`, `RackCadSafetyPanel.cs` y sus pruebas, por A-11. No se modifica desde aquí. La que se integre segunda
  reconcilia esos archivos y conserva las dos reglas: la cara exterior de I-73 y la disponibilidad del tope por tipo de cabecera de I-72.
  I-72 también cambia `SelectiveDraftEditor.cs`, fuera de `SetFondoCount`, que la propuesta toca (Discovery §14).
- I-69 (`feature/selectivo-catalogo-componentes`) sigue abierta. Su contrato declara caliente `SelectivePalletDesign.cs`, donde vive la
  selección de seguridad del Selectivo (`SelectiveSafetySelection`). No se modifica desde aquí, y toda intersección se coordina antes de
  escribir.
- Largueros (`architecture/workspace-persistente-rackcad-t6-lg`) no toca los archivos del tope en su punta.
- INFERENCE, por confirmar en el Discovery: un campo nuevo en la selección de seguridad compartida obliga a actualizar sus censos de
  campos, AUTH-13 y las fijaciones JSON. Confirmado en el [Discovery](I-73-discovery.md) §6; el mismo Discovery (§8) midió que I-73 no
  necesita tocar `SelectivePalletDesign.cs` ni `SelectiveTopePlan.cs`.
- `docs/ROADMAP.md` recibe solo la fila propia. I-72 añade la suya en el mismo punto de la tabla, y la segunda en integrarse ordena las
  filas. `docs/HANDOFF.md` no se toca hasta el cierre.

Las ramas observadas en el reclamo y sus intersecciones viven en la [evidencia](../automation/evidence/I-73-evidence.md).

## 8. Gates funcionales

G1 — modelo, dibujo, persistencia, cambio de fondos y panel: INV-01…INV-15 del Freeze (§8 y §11). Es el único gate que autoriza la
orden de decisiones §6.

G1: **`GATE PASS`** sobre `3098b580` ([decisiones](../automation/decisions/I-73.md) §11; evidencia §6 y §7) y, de nuevo con A-1,
sobre `c30c503d` (decisiones §14; evidencia §9).

## 9. Owner Validation

- Asignación OV: OV-1…OV-10 del Freeze (§9).
- Requiere AutoCAD: sí; cambia dónde se dibuja el tope.
- Requiere Owner Validation: sí; procedimiento en [validacion-manual-autocad.md](../guias/validacion-manual-autocad.md).

## 10. Evidencia y entrega

- Evidencia: [I-73-evidence.md](../automation/evidence/I-73-evidence.md).
- Tag esperado: `integration/I-73`.

## 11. Criterios de aceptación

G1 en verde según el Freeze §11 (RED por sabotaje registrado, Core Full y UI Full sobre el commit con el árbol limpio, build del
Plugin y CI) y, después, la Owner Validation del Freeze §9.

## 12. Condiciones para detenerse

- Colisión de identificador, rama u ownership.
- Intersección con I-72 o con I-69 que no esté coordinada.
- La solución pide tocar el editor clásico, espejar el dibujo o una pieza, bloque o medida que no existe.
- La solución cambia racks ya dibujados.

## 13. Hallazgos fuera de alcance

Ninguno por ahora.
