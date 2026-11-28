---
schema: rackcad-initiative/v2
id: I-70
title: Separar las pruebas exclusivas del editor clasico como Legacy (H83)
type: refactor
status: integrated
workflow: V2
conceptual_initiative: I-70
delivery_unit: I-70
archetype: EXTENSION
materiality: []
branch: claude/editor-clasico-legacy-tests-g9u4wj
base_branch: main
priority: medium
size: S
depends_on: []
conflicts_with: []
hot_files: []
coordination_strategy: unidad unica; solo anota pruebas y suma un aviso de linea de comandos
context_packs: []
consumes: [ADR-0052]
extends: []
introduces: []
decision_refs: []
evidence_ref: docs/automation/evidence/I-70-evidence.md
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

# I-70 — Separar las pruebas exclusivas del editor clásico como Legacy (H83)

Estado: **INTEGRADA** (2026-11-28). El Owner dispensó READY y la conformidad, y validó con un smoke sobre el DLL exacto, ejecutado por la sesión por
orden suya ([evidencia](../automation/evidence/I-70-evidence.md) §9). Unidad: `I-70`; Owner la nombra H83. Rama: `claude/editor-clasico-legacy-tests-g9u4wj` (nombre fijado por
la sesión en la nube). Autorización: mandato directo del Owner (WORKFLOW §2, caso d). Arquetipo EXTENSION: consume ADR-0052 sin reabrirlo.

## Objetivo
Que el bucle local habitual no ejecute las pruebas cuyo único valor es la pantalla del editor clásico (ADR-0052), sin borrar ninguna
y sin tocar Full ni el CI, y avisar en la línea de comandos cuando se abre una superficie clásica.

## Alcance
- `[Trait("Category", "Legacy")]` por método (por clase solo si todas sus pruebas lo son) en `tests/`. Sin `Skip`, sin cambiar aserciones.
- Comandos Habitual / Legacy / Full definidos una vez en `AGENTS.md` («Comandos canonicos»).
- Aviso Legacy: `RackLegacyEditorAdvisory` (Plugin), una línea no modal en la línea de comandos, llamada solo desde las ramas que abren
  una ventana clásica. Una guardia de fuente nueva (`LegacyEditorAdvisoryGuardTests`) lo fija.

## No-objetivos
RACKEDITAR sigue abriendo el clásico (eso es H89); ninguna redirección a la ventana RackCad; ningún cambio funcional del clásico ni de la
ventana RackCad; el CI conserva Full sin filtro y sus umbrales; Full del Candidato y del cierre no cambia.

## Criterio de clasificación futura
AGENTS.md, «Habitual, Legacy y Full». Ante la duda, Habitual.

Evidencia, inventario por prueba y mediciones: [I-70-evidence.md](../automation/evidence/I-70-evidence.md).
