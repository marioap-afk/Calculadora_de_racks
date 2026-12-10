---
schema: rackcad-initiative/v2
id: I-74-L02
title: Ampliación del sistema paramétrico — Lote 02, holguras y medidas del rack vinculables en la ventana RackCad (Selectivo)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L02 (Lote 02)
archetype:
materiality: []
branch: architecture/ampliacion-sistema-parametrico-l02
base_branch: main
priority:
size:
depends_on: [I-74]
conflicts_with: [architecture/workspace-persistente-rackcad-t6-lg]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main (merge de I-74 Lote 01); las intersecciones con la rama de Largueros (RackCadWindowViewModel.cs, RackCadWindowView.xaml, RackCadRackDoorPort.cs, RackDesignValidation.cs) se presentan antes de modificar; el editor clásico no gana funciones (ADR-0052)
context_packs: [system-selective, ui-editors, persistence]
consumes: [I-74 Lote 01 (Proposal V5, Freeze d598b519, integrado en 50bac487)]
extends: []
introduces: []
discovery_ref: docs/initiatives/I-74-L02-discovery-delta.md
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref:
decision_refs: [docs/automation/decisions/I-74-L02.md]
evidence_ref: docs/automation/evidence/I-74-L02-evidence.md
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

# I-74-L02 — Ampliación del sistema paramétrico (ID22) — Lote 02

Estado: **CLAIMED, Discovery delta escrito** (reclamo `56ae2d68`, base `origin/main` `50bac487`, el merge de I-74 Lote 01). Siguiente paso:
revisión del Coordinador del [Discovery delta](I-74-L02-discovery-delta.md).
IMPLEMENTATION AUTHORIZATION = NO hasta el Freeze del Coordinador con el Architect `AGREED`.

## 1. Identidad

Segunda unidad de entrega de la iniciativa conceptual `I-74` (ID funcional ID22), que sigue abierta (CD-I74-09). Abierta por orden directa
del Owner en el chat (caso (d) de [WORKFLOW](../WORKFLOW.md) §2), registrada en las [decisiones](../automation/decisions/I-74-L02.md) §1.
El identificador `I-74-L02` y la rama los propone la sesión; el Coordinador puede cambiarlos.

Una unidad no consume el Freeze de una hermana hasta que este sea alcanzable desde `origin/main` (INITIATIVE_LIFECYCLE §2). El Lote 01 lo es
desde el merge `50bac487`.

Arquetipo y materialidad vacíos: los propone el Discovery delta y los decide el Coordinador (LIFECYCLE §3).

## 2. Objetivo del lote (propuesto; lo confirma el Discovery delta)

Ampliar las variables utilizables en la ventana RackCad del Selectivo, reutilizando lo que construyó el Lote 01 (campo vinculable, observación
de apertura, guarda de medios frentes y propagación):

1. Las dos holguras ya registradas, `selective.verticalClearance` y `selective.palletTolerance`, editables en la ventana como literal, vínculo
   o fórmula. Hoy, vinculadas, abren de solo lectura. Con la guarda de medios frentes extendida a la holgura horizontal (EXP-08 del Lote 01).
2. El fondo de tarima (`PalletDepth`).
3. La altura del larguero de piso (`FloorBeamRise`).

El Owner aceptó esta propuesta en el chat. El Discovery delta decide si los puntos 2 y 3 caben tal como están: la lectura previa del código
indica que el fondo de tarima se guarda por fondo y la altura del larguero de piso por frente, de modo que vincular el valor general no
gobernaría el dibujo de un rack ya guardado ([evidencia](../automation/evidence/I-74-L02-evidence.md) §3).

## 3. No-objetivos (preliminares)

El peralte del larguero, que necesita vínculos por celda (el Owner dejó I-69 fuera de la cuenta); otros sistemas (Dinámico, Push Back), que
necesitan su propia familia de descriptor; racks nuevos que nacen vinculados (CD-I74-08); H-1 y R-6 del Lote 01; motor de expresiones o
registro de variables nuevos; versión de schema por conveniencia; el editor clásico (ADR-0052).

## 4. Coordinación

Intersecciones observadas en el reclamo: [evidencia](../automation/evidence/I-74-L02-evidence.md) §2.
