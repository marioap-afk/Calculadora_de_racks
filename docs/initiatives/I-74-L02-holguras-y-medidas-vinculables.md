---
schema: rackcad-initiative/v2
id: I-74-L02
title: Ampliación del sistema paramétrico — Lote 02, holguras vinculables en la ventana RackCad (Selectivo)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L02 (Lote 02)
archetype: FOUNDATION EVOLUTION
materiality: [M-01, M-03, M-04, M-05, M-06, M-08]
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

Estado: **CLAIMED, Discovery delta revisado (revisión 1) y alcance decidido por el Owner** (reclamo `56ae2d68`, base `origin/main`
`50bac487`, el merge de I-74 Lote 01). Coordinador: CHANGES REQUIRED en la ronda 1 (CD-L02-01..17), incorporado en la revisión 1. El Owner
llevó el fondo de tarima y la altura del larguero de piso a un Lote 03 ([decisiones](../automation/decisions/I-74-L02.md) §5). Siguiente
paso: Proposal V1 para el Architect.
IMPLEMENTATION AUTHORIZATION = NO hasta el Freeze del Coordinador con el Architect `AGREED`.

## 1. Identidad

Segunda unidad de entrega de la iniciativa conceptual `I-74` (ID funcional ID22), que sigue abierta (CD-I74-09). Abierta por orden directa
del Owner en el chat (caso (d) de [WORKFLOW](../WORKFLOW.md) §2), registrada en las [decisiones](../automation/decisions/I-74-L02.md) §1.
El identificador `I-74-L02` y la rama los propone la sesión; el Coordinador puede cambiarlos.

Una unidad no consume el Freeze de una hermana hasta que este sea alcanzable desde `origin/main` (INITIATIVE_LIFECYCLE §2). El Lote 01 lo es
desde el merge `50bac487`.

Arquetipo y materialidad: los decidió el Coordinador (CD-L02-11), con la corrección de las decisiones §5: FOUNDATION EVOLUTION; M-01,
M-03, M-04, M-05, M-06 y M-08.

## 2. Objetivo del lote

Ampliar las variables utilizables en la ventana RackCad del Selectivo, reutilizando lo que construyó el Lote 01 (campo vinculable, observación
de apertura, guarda de medios frentes y propagación):

1. Las dos holguras ya registradas, `selective.verticalClearance` y `selective.palletTolerance`, editables en la ventana como literal, vínculo
   o fórmula. Hoy, vinculadas, abren de solo lectura. Con la guarda de medios frentes extendida a la holgura horizontal (EXP-08 del Lote 01).
2. El dominio de cada propiedad vinculable, declarado como dato por su descriptor (ADR-0043 D2; D-L02-01 (a), CD-L02-12): `> 0` para el
   peralte y `>= 0` para las holguras, siempre finito.

**Historial del alcance.** La propuesta que el Owner aceptó al abrir el lote incluía también el fondo de tarima (`PalletDepth`) y la altura
del larguero de piso (`FloorBeamRise`). El Discovery delta y el Coordinador midieron que su autoridad es por fondo y por `(fondo, frente)`
(ADR-0032 D8, D10), y el Owner decidió llevarlos a un Lote 03 con la regla «todos» ([decisiones](../automation/decisions/I-74-L02.md) §5).

## 3. No-objetivos

El fondo de tarima y la altura del larguero de piso (Lote 03, decisiones §5); el peralte del larguero, que necesita vínculos por celda (el Owner dejó I-69 fuera de la cuenta); otros sistemas (Dinámico, Push Back), que
necesitan su propia familia de descriptor; racks nuevos que nacen vinculados (CD-I74-08); H-1 y R-6 del Lote 01; motor de expresiones o
registro de variables nuevos; versión de schema por conveniencia; el editor clásico (ADR-0052).

## 4. Coordinación

Intersecciones observadas en el reclamo: [evidencia](../automation/evidence/I-74-L02-evidence.md) §2.
