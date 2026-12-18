---
schema: rackcad-initiative/v2
id: I-78
title: Mezzanines — análisis y larguero de un solo lado en el Selectivo
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-78
delivery_unit: I-78 (esta ronda; análisis sin código de cómo se hacen los mezzanines y, en código, el larguero de un solo lado por celda del Selectivo)
archetype: FEATURE
materiality: [M-04, M-08]
branch: feature/i78-larguero-de-un-lado
base_branch: main
priority:
size:
depends_on: [I-75, I-76, I-74-L23]
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main (bc4b0e80); I-74-L24 trabaja en paralelo solo en la UI de «Plantillas» (TemplatesPageView, SystemTemplatesViewModel), que esta rama no toca; el editor clásico no gana funciones (ADR-0052)
context_packs: [ui-editors]
consumes: [I-75 (larguero trasero), I-76 (plantillas de frente y de nivel), I-74-L07 y L23 (listas con variable)]
extends: [Selectivo de entrepiso (I-75)]
introduces: ["Lados del larguero por celda", "ADR-0070"]
discovery_ref: docs/initiatives/I-78-mezzanines-larguero-de-un-lado.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-78-mezzanines-larguero-de-un-lado.md §7
decision_refs: [docs/automation/decisions/I-78.md, docs/adr/0070-larguero-de-un-solo-lado-por-celda.md]
evidence_ref: docs/initiatives/I-78-mezzanines-larguero-de-un-lado.md §8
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

# I-78 — Mezzanines: análisis y larguero de un solo lado

## 1. Objetivo

Dos partes, por orden del Owner (2026-12-17):

- **A. Análisis, sin código.** Entender cómo se diseñan, montan y cotizan los mezzanines, con los planos y propuestas que el Owner dejó en su
  carpeta, y proponer cómo crecer RackCad hacia un módulo de mezzanine. El informe completo, con clientes y precios, se queda en esa carpeta,
  fuera del repositorio. En el repositorio solo entran las ideas del módulo, sin nombres ni precios ([ideas futuras](../ideas-futuras.md)).
- **B. Código.** En el Selectivo, cada celda (frente y nivel) puede llevar el larguero de los dos lados, solo adelante o solo atrás, para el
  piso de un mezzanine en una fila de orilla. Se puede aplicar a un nivel entero de una vez.

## 2. Fuera de esta ronda

- Las plantillas de frente y de nivel no guardan los lados (la página «Plantillas» la trabaja I-74-L24). Queda como pendiente.
- `RACKMIRROR` (I-52) no está en `main`; se deja la regla del espejo lista (`SelectiveBeamSidesRules.Mirror`) para cuando se integre.
- El editor clásico (ADR-0052).
- El módulo de mezzanine en sí: solo se propone.

## 3. Cómo funciona

[ADR-0070](../adr/0070-larguero-de-un-solo-lado-por-celda.md). En la ventana RackCad, grupo «Larguero» de la celda: lista «Lados del larguero»
con «Los dos lados», «Solo adelante», «Solo atrás» y «Variable…». Seleccionar una fila de la matriz (un nivel) y elegir aplica a todo el nivel.
La matriz marca la celda con « · solo ad.» o « · solo at.».

- La altura del nivel no cambia; el larguero de adelante sigue gobernando la pila.
- Frontal: la cara de adelante (un nivel «solo atrás» no tiene larguero ahí). Lateral y planta: cada lado donde está.
- BOM: perfil y ménsulas solo donde hay larguero.
- Un nivel de un solo lado no lleva tarima, ni posiciones de tarima, ni parrilla, ni tope. Sus casillas no se borran.
- Guardado: `BeamSides` opcional en la celda; los dos lados no se escriben (dibujos de antes, mismos bytes).

## 4. Puntos que toca

- Domain: `SelectiveBeamSides`, `SelectiveCell.BeamSides`, `SelectiveLevel.BeamSides` (`HasFrontBeam`, `HasBackBeam`, `CarriesLoad`).
- Application: resolver; frontal, lateral y planta; planes de parrilla y tope; documento; estado del editor; borrador de la ventana
  (`SetBeamSides`); variables (`VariableType.ChoiceBeamSides`, `SelectiveBeamSidesOptions`, propiedad `selective.cell.beamSides`); plantillas
  (`SelectiveSystemTemplates`: comparar y dar los lados, rehusar hacer una plantilla con un nivel de un solo lado); `SelectiveBeamSidesRules`.
- UI: lista «Lados del larguero» y su variable en `SelectiveEditorViewModel`; marca en la matriz.
- No toca: `TemplatesPageView.xaml`, `SystemTemplatesViewModel*.cs`, el Plugin, el editor clásico.

## 5. Coordinación

Sale de `main` (`bc4b0e80`). I-74-L24 trabaja en paralelo solo en la UI de «Plantillas». La fila del ROADMAP va junto a la de I-77, lejos de la de
L24, para no chocar al integrar.

## 6. Pruebas

- Core: `SelectiveBeamSidesTests` (modelo, tres vistas, tarimas, BOM, parrilla y tope, documento, espejo, editor, plantillas, variable);
  ajustes en `LinkedChoiceTests` y `LinkedPropertyContractCases` (una lista más).
- UI (en CI): `RackCadSelectiveFidelityTests` (la lista en el grupo del larguero, un nivel entero, la marca de la matriz) y
  `SelectiveBeamSidesLinksTests` (la variable).
- Suite Core Full local; UI Full en CI.

## 7. Validación del Owner

Guía corta en [decisiones](../automation/decisions/I-78.md) §6, con el DLL Debug de su propia carpeta. La Owner Validation y la integración a
`main` son solo del Owner.

## 8. Resultado

Se llena al entregar: commit, CI, revisión independiente, DLL y su SHA-256.
