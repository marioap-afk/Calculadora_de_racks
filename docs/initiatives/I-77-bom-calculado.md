---
schema: rackcad-initiative/v2
id: I-77
title: BOM calculado — partidas con cantidad por fórmula (ID23)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-77
delivery_unit: I-77 (fase de propuesta; sin código hasta la decisión del Owner sobre ADR-0063)
archetype: NEW ARCHITECTURE
materiality: [M-02, M-04, M-05, M-06]
branch: architecture/bom-calculado
base_branch: main
priority:
size:
depends_on: [I-49, I-63]
conflicts_with: []
hot_files: [docs/ROADMAP.md, docs/adr/README.md]
coordination_strategy: rama propia desde main 9bddb466; solo documentos en esta fase; el código, si el Owner acepta ADR-0063, en una unidad posterior
context_packs: [documentation-governance]
consumes: [Expression Engine (ADR-0038), Computed Parameters & Project Summary (ADR-0049), BOM por componentes]
extends: [Computed Parameters (ADR-0049, la vía de ID23)]
introduces: [Partidas calculadas del BOM (propuesta)]
discovery_ref: docs/initiatives/I-77-bom-calculado.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref:
decision_refs: [docs/automation/decisions/I-77.md, docs/adr/0063-partidas-calculadas-del-bom.md]
evidence_ref:
automation_state_path:
requires_ci: true
requires_plugin_build: false
requires_autocad: false
requires_owner_decision: true
requires_owner_validation: false
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-77 — BOM calculado: partidas con cantidad por fórmula (ID23)

> Contrato **manual** (`automation.enabled: false`). Esta fase solo escribe la propuesta: el
> [ADR-0063](../adr/0063-partidas-calculadas-del-bom.md) y sus preguntas. Nada se programa hasta que el Owner decida.

## 1. Qué pide el Owner

«los campos calculados de BOM» (orden en el chat del 2026-12-15, después de los Lotes de variables de I-74). Es el ID23 de la lista de
ideas, «BOM calculado o personalizado», que ADR-0038 y ADR-0049 dejaron preparado y fuera de alcance.

## 2. Por qué solo la propuesta

- ID23 cambia lo que se guarda en el rack (una lista nueva, con fórmulas que leen `Rack.*`), y ADR-0049 D9 prohíbe hoy guardar `Rack.*`.
  Ese cambio exige un ADR antes de programar (WORKFLOW §8: el ADR nace antes de implementar su decisión).
- Hay decisiones de producto que son del Owner (ADR-0063, P-1 a P-6): de quién es la partida, qué piezas admite, cómo se redondea y qué
  métricas hacen falta.

## 3. Discovery corta

Lo que ya hay, comprobado en el código de main 9bddb466:

| Pieza | Dónde | Lo que da a ID23 |
|---|---|---|
| Motor de expresiones | `RackCad.Application.Expressions` (ADR-0038 D1) | parser, enlace, evaluación y formato, sin depender de las variables del proyecto |
| Contexto de rack | `RackComputedExpressionContext` (ADR-0049 D24) | evalúa una fórmula con `Rack.*` de UN rack; «la vía de ID23» |
| Métricas | `RackMetricIds`: `frentes`, `frentesVacios` (Rack); `totalRacks`, `rackCount`, `totalFrentes`, `totalFrentesVacios` (Project) | solo el Selectivo las calcula; Dinámico, Push Back y Cantiléver las declaran no soportadas |
| Persistencia | `PersistedBoundExpressionJson`; la tabla de *tokens* persistidos solo tiene `projectVariable` (ADR-0049 D9) | hoy una fórmula con `Rack.*` no se puede guardar; leer `"Namespace":"rack"` la marca ilegible |
| Documento del rack | `SelectivePalletDesignDocument.ExtensionData` (I-11) | una versión anterior conserva un campo nuevo que no conoce |
| BOM | `BomLine` / `BomComponent` con `Quantity` entero; `SelectiveBomBuilder` | ya usa una cantidad a mano (`SelectiveSafetySelection.Quantity`) para los elementos de seguridad sin regla de dibujo |
| Funciones | `MIN`, `MAX`, `ABS`; `ROUND`, `CEILING`, `FLOOR` diferidas (ADR-0038 D10) | «su consumidor natural es ID23» |

## 4. Propuesta

La del [ADR-0063](../adr/0063-partidas-calculadas-del-bom.md), en resumen: cada rack lleva partidas (una pieza del catálogo y la fórmula
de su cantidad); `rack` se hace persistible solo dentro de una partida; la cantidad se redondea hacia arriba y un error se ve, nunca es un
cero; el BOM del rack y el total las cuentan como un componente más. Primero el Selectivo.

## 5. Plan si el Owner acepta

1. **Unidad 1 — persistencia y evaluación** (Application): la lista de partidas en el documento del rack, la tabla de *tokens* persistidos
   de las partidas con `rack`, la evaluación con `RackComputedExpressionContext` y el redondeo; pruebas de ida y vuelta y de una versión
   anterior.
2. **Unidad 2 — BOM**: las partidas en el BOM del rack, en el total y en el Excel, con su error visible.
3. **Unidad 3 — ventana RackCad**: la lista «Partidas del BOM» del rack, con el editor de fórmulas.
4. **Unidad 4 — métricas** que elija el Owner (P-4), cada una con su definición escrita y sus pruebas.

Cada unidad con su CI, sus pruebas de sensibilidad y su guía de validación.

## 6. Fuera de alcance

- Costos, precios y proveedores.
- Condiciones en las fórmulas (`IF`, comparadores), como en ADR-0038.
- Que una variable del proyecto lea `Rack.*` (ADR-0049).
- El editor clásico (ADR-0052).
- Dinámico, Push Back y Cantiléver, hasta que tengan sus métricas.

## 7. Estado

**ADR-0063 aceptado por el Owner el 2026-12-15, con P-1 a P-6 contestadas.** El código empieza al terminar los sistemas de I-74.
