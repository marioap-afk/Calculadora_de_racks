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
introduces: ["Lados del larguero por celda", "ADR-0071"]
discovery_ref: docs/initiatives/I-78-mezzanines-larguero-de-un-lado.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-78-mezzanines-larguero-de-un-lado.md §7
decision_refs: [docs/automation/decisions/I-78.md, docs/adr/0071-larguero-de-un-solo-lado-por-celda.md]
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

[ADR-0071](../adr/0071-larguero-de-un-solo-lado-por-celda.md). En la ventana RackCad, grupo «Larguero» de la celda: las listas «Larguero» y
«Larguero trasero» tienen «Ninguno» (decisión 18). Seleccionar una fila de la matriz (un nivel) y elegir aplica a todo el nivel. La matriz marca
la celda con « · solo izq.» o « · solo der.». La lista «Lados del larguero» solo aparece cuando el dibujo tiene una variable de ese tipo.

- La altura del nivel no cambia; el larguero de adelante sigue gobernando la pila.
- Frontal: cada fondo tiene dos, lado izquierdo (adelante, la de siempre) y lado derecho (atrás); cada una enseña los largueros de su lado
  (decisión 20). Lateral y planta: cada lado donde está.
- BOM: perfil y ménsulas solo donde hay larguero.
- Un nivel de un solo lado no lleva tarima, ni posiciones de tarima, ni parrilla, ni tope. Sus casillas no se borran.
- Guardado: `BeamSides` opcional en la celda; los dos lados no se escriben (dibujos de antes, mismos bytes).

## 4. Puntos que toca

- Domain: `SelectiveBeamSides`, `SelectiveCell.BeamSides`, `SelectiveLevel.BeamSides` (`HasFrontBeam`, `HasBackBeam`, `CarriesLoad`).
- Application: resolver; frontal, lateral y planta; planes de parrilla y tope; documento; estado del editor; borrador de la ventana
  (`SetFrontBeam`, `RemoveFrontBeam`, `RemoveBackBeam`, `SetBeamSides`); variables (`VariableType.ChoiceBeamSides`, `SelectiveBeamSidesOptions`, propiedad `selective.cell.beamSides`); plantillas
  (`SelectiveSystemTemplates`: comparar y dar los lados, rehusar hacer una plantilla con un nivel de un solo lado); `SelectiveBeamSidesRules`.
- UI: «Ninguno» en las dos listas del larguero y la lista de la variable en `SelectiveEditorViewModel`; marca en la matriz.
- Vistas (decisión 20): `RackFondoSide` en `RackViewAddress.Fondo`, vista `frontal-derecha` en `RackViewCodec`, `SelectiveRackSystem.ViewBackFace`,
  `SelectiveFrontalBuilder`, nombres, marco de proyección y «Insertar vista…».
- Plugin: los tres caminos que redibujan una frontal del Selectivo («Actualizar», «Insertar vista…» y «Variables») usan el lado que dice la vista.
- No toca: `TemplatesPageView.xaml`, `SystemTemplatesViewModel*.cs`, el editor clásico.

## 5. Coordinación

Sale de `main` (`bc4b0e80`). I-74-L24 trabaja en paralelo solo en la UI de «Plantillas». La fila del ROADMAP va junto a la de I-77, lejos de la de
L24, para no chocar al integrar.

## 6. Pruebas

- Core: `SelectiveBeamSidesTests` (modelo, tres vistas, tarimas, BOM, parrilla y tope, documento, espejo, editor, plantillas, variable);
  ajustes en `LinkedChoiceTests` y `LinkedPropertyContractCases` (una lista más).
- Core: `SelectiveFondoSideTests` (los dos lados de un fondo: qué enseña cada uno, qué se guarda, nombres, BOM igual, lista de racks).
- UI (en CI): `RackCadSelectiveFidelityTests` («Ninguno» en cada lista, un nivel entero, la marca de la matriz) y
  `SelectiveBeamSidesLinksTests` (la variable).
- Suite Core Full local; UI Full en CI.

## 7. Validación del Owner

Guía corta en [decisiones](../automation/decisions/I-78.md) §6, con el DLL Debug de su propia carpeta. La Owner Validation y la integración a
`main` son solo del Owner.

## 8. Resultado

Estado: **READY FOR OWNER VALIDATION** (2026-12-18). La Owner Validation y la integración a `main` quedan para el Owner.

- **Candidato `26cb05aa2`**: CI verde en los cuatro trabajos (ejecución 50310232924). Commits de la rama: `e878a333c` (reclamo),
  `f8cd9ac15` (el campo), `1814ce057` (ideas del módulo de mezzanine y dos pruebas de ventana), `29c4807e4` (correcciones de la revisión; el
  Candidato anterior) y `26cb05aa2` («Ninguno» en las dos listas, por la pregunta del Owner). Encima, solo documentos.
- **Pruebas:** Core completa local 22 886 correctas, 0 fallos (403 omitidas, como siempre); `SelectiveBeamSidesTests` 37/37; la suite de
  ventana (4 461 correctas, 0 fallos) corrió en CI, no en este equipo, para no robar el foco.
- **Revisión independiente:** tres hallazgos importantes y tres menores; cinco corregidos y uno anotado
  ([decisiones](../automation/decisions/I-78.md) §5). Fue sobre la primera versión, con la lista aparte.
- **DLL Debug:** `D:\i78-ov2\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` (worktree separado, detached en
  `26cb05aa2`; ProductVersion `1.0.0+26cb05aa2…`), SHA-256 `F4E20B30DA8B64E858E11FEABCA54ECB4479A58EC2011414BCE5844FDC3703CC`.
- **Guía:** [decisiones](../automation/decisions/I-78.md) §6, nueve casos.
- **No se probó en un AutoCAD** con este DLL: el dibujo, el BOM y la ventana se probaron sin AutoCAD y en CI.
