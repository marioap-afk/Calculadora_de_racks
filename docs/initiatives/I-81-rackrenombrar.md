---
schema: rackcad-initiative/v2
id: I-81
title: RACKRENOMBRAR, renombrado secuencial de racks
type: feature
status: integrated
workflow: V2
conceptual_initiative: I-81
delivery_unit: I-81 (una sola unidad funcional; ID80 del Excel del Owner)
archetype: EXTENSION
materiality: []
branch: feature/i81-rackrenombrar
base_branch: main
priority:
size:
depends_on: [I-51, I-60, I-64]
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main; código nuevo en archivos nuevos; las intersecciones con I-74, I-78, I-79 e I-80 se miden en el Discovery y otra vez en READY-04
context_packs: [autocad-plugin, persistence, ui-editors, architecture-kernel, delivery-validation]
consumes: [Rack Identity, View Identity, Authored vs Effective, Custom Properties, Expressions, Shared View Foundation — AUTH-13 Authored Comparators]
extends: []
introduces: []
discovery_ref: docs/automation/evidence/I-81-evidence.md §2
freeze_ref: docs/initiatives/I-81-freeze.md
freeze_delta_ref:
amendment_refs: [docs/automation/decisions/I-81.md §8 A-1, docs/automation/decisions/I-81.md §8 A-2, docs/automation/decisions/I-81.md §20 A-3]
ov_assignment_ref: docs/initiatives/I-81-freeze.md §7
decision_refs: [docs/automation/decisions/I-81.md]
evidence_ref: docs/automation/evidence/I-81-evidence.md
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

# I-81 — RACKRENOMBRAR, renombrado secuencial de racks

## 1. Identidad y agrupación

Una iniciativa y una sola unidad de entrega, con un solo gate funcional. Corresponde al ID80 del Excel del Owner.

## 2. Objetivo

Que el usuario elija decenas o cientos de racks, les dé nombres en secuencia, revise el resultado en una tabla y lo aplique todo junto, con un solo
Deshacer.

## 3. Problema

El nombre de un rack se cambia hoy de uno en uno, abriendo su editor. Numerar un almacén entero es trabajo manual repetido.

## 4. Alcance y no-objetivos

El del encargo del Owner ([decisiones](../automation/decisions/I-81.md) §1). El Freeze lo fija con sus invariantes y su matriz de validación.

Fuera: ID81 del Excel; RACKDUPLICAR, RACKLAYOUT y Rellenar; nombres automáticos al duplicar; plantillas de nombres y expresiones de texto; un nombre
por fondo; orden en serpentina o por grupos; resaltado entre tabla y dibujo; el editor clásico; esquemas o migraciones del DWG.

## 5. Discovery, decisiones y Freeze

- Discovery: [evidencia](../automation/evidence/I-81-evidence.md) §2
- Freeze: [I-81-freeze.md](I-81-freeze.md)
- Decisiones: [decisions/I-81.md](../automation/decisions/I-81.md)

## 6. Dependencias, archivos calientes y coordinación

Consume el nombre lógico y la identidad de I-60 e I-51, y la ventana RackCad y sus borradores de I-64, todas integradas. En `docs/ROADMAP.md` solo se
añade la fila propia.

## 7. Gate funcional

Uno solo: la orden completa, de la selección a la confirmación en una sola transacción, con N-1 a N-28 del Freeze en verde por sus
clases, Core Full y UI Full, y la matriz de Owner Validation preparada.

## 8. Owner Validation

Requiere AutoCAD y Owner Validation: es comportamiento visible y escribe en el dibujo. La matriz va en el Freeze.

## 9. Evidencia y entrega

Evidencia en `docs/automation/evidence/I-81-evidence.md`; tag esperado `integration/I-81`. La integración a `main` es solo por orden del Owner.

## 10. Condiciones para detenerse

Una decisión material de producto, un conflicto de autoridad, una posible pérdida de datos, una intersección incompatible con otra rama o no poder
correr una evidencia obligatoria en este equipo.
