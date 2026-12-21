---
schema: rackcad-initiative/v2
id: I-85
title: Textos, «Push Back» en RACKLISTA y la cabecera nueva cancelada
type: fix
status: integrated
workflow: V2
conceptual_initiative: I-85
delivery_unit: I-85 (una sola unidad funcional; dos textos)
archetype: EXTENSION
materiality: []
branch: codex/i85-textos-lista
base_branch: main
priority:
size:
depends_on: []
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde 659ca8e61; un case nuevo junto al del Dinámico en RackListBuilder.KindLabel, lejos del de Mezzanine donde I-79 añade el de la torre; un método nuevo junto a AnswerForNewRack en RackCadRackDoor.cs, lejos del PickTowerWriteRefusal de I-79; la fusión con feature/i79-l13-largueros-redondos-y-dinamico se comprueba en memoria
context_packs: [delivery-validation]
consumes: []
extends: []
introduces: []
discovery_ref: docs/automation/evidence/I-85-evidence.md §2
freeze_ref: docs/initiatives/I-85-textos-lista-y-cabecera-nueva.md §4
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-85-textos-lista-y-cabecera-nueva.md §6
decision_refs: []
evidence_ref: docs/automation/evidence/I-85-evidence.md
automation_state_path:
requires_ci: true
requires_plugin_build: true
requires_autocad: true
requires_owner_decision: false
requires_owner_validation: true
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-85 — Textos, «Push Back» en RACKLISTA y la cabecera nueva cancelada

## 1. Identidad y agrupación

Una iniciativa y una sola unidad de entrega. Es el frente D del encargo nocturno del Owner del 2026-12-20 (caso (d) de
[WORKFLOW](../WORKFLOW.md) §2), con proceso corto.

## 2. Problema

- **RACKLISTA.** La columna del tipo enseña `pushback`, el identificador interno, para un Push Back. `RackListBuilder.KindLabel` no tiene su caso,
  y un comentario dice que ese hueco era de otra iniciativa.
- **Cabecera nueva.** Si se cancela la colocación de una cabecera nueva de la ventana (Esc en el jig de `RACKCABECERANUEVO`), el mensaje dice
  «AutoCAD no insertó el rack nuevo…», porque la orden usa la respuesta del Dinámico.

## 3. Objetivo

- RACKLISTA dice «Push Back» para el tipo `pushback`. Un tipo desconocido se sigue enseñando tal cual, y el identificador interno (`Kind`) no cambia.
  Se quita el comentario que ya no vale.
- La cabecera nueva cancelada dice «AutoCAD no insertó la cabecera nueva: se canceló la colocación o no se pudo preparar. El borrador sigue en la
  ventana; revisa la línea de órdenes de AutoCAD.», tenga o no nombre el borrador.

## 4. Freeze

- `RackListBuilder.KindLabel`: un `case RackEmbedDocument.KindPushBack: return "Push Back";` junto al del Dinámico. Los demás casos, el
  `default` y el `Kind` de la fila no cambian.
- `RackDoorRules.AnswerForNewCabecera(requestId, rackId, placed, name)`, junto a `AnswerForNewRack`: con alguna vista colocada da exactamente lo
  mismo que `AnswerForNewRack`; sin ninguna, el texto de arriba, sin escribir. `RACKCABECERANUEVO` la usa en lugar de `AnswerForNewRack`.
- No cambia: el mensaje de la cabecera insertada (sigue «AutoCAD insertó el rack nuevo «…» con N vistas…»), los de los demás sistemas, el de la
  excepción («No se pudo insertar la cabecera nueva: …»), las decisiones de escribir o no, el dominio, la persistencia, el editor clásico, la BOM
  (que ya decía «Push Back» con sus propias palabras) ni la infraestructura.
- **Supuesto registrado:** el mensaje de la cancelación no lleva el nombre. La orden no lo conoce cuando no colocó nada (le pasa `null`), como hoy
  en los demás sistemas. «Con y sin nombre» se lee como «diga cabecera tanto si el borrador tiene nombre como si no».

## 5. Validación

- Focales Core: `RackListBuilderTests` (Push Back, desconocido, nulo, `Kind` crudo) y `CabeceraDoorTests` (respuesta nueva con y sin nombre, igual
  a la del rack con vistas colocadas, y la orden la usa).
- Focal UI: `RackCadNewCabeceraTests.ACancelledJigWritesNothingAndTheDraftKeepsItsChanges` con el texto nuevo y un caso sin nombre.
- Build Debug del Plugin; Core Full y UI Full (sin Legacy) con el bloqueo común de la máquina; CI de la rama.
- Fusión en memoria (`git merge-tree`) con `feature/i79-l13-largueros-redondos-y-dinamico`, sin escribir en esa rama.

## 6. Owner Validation

En AutoCAD, con el DLL Debug del worktree: RACKLISTA en un dibujo con un Push Back dice «Push Back»; en la ventana RackCad, «Nuevo › Cabecera»,
«Insertar en el dibujo…» y Esc en el jig, con nombre y sin nombre: el mensaje dice «la cabecera nueva». No hay AutoCAD real en el encargo nocturno.

## Cierre conjunto del 2026-12-21

Tipo «Push Back» en RACKLISTA y aviso al cancelar una cabecera nueva. [Validación y alcance final](../automation/evidence/I-82-I-87-conjunta.md).
