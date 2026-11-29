---
schema: rackcad-initiative/v2
id: I-71
title: Completar cotas por vista de Dinámico en la ventana RackCad
type: fix
status: integrated
workflow: V2
conceptual_initiative: I-71
delivery_unit: I-71
archetype: EXTENSION
materiality: []
branch: fix/dinamico-cotas-por-vista-ventana
base_branch: main
priority:
size: S
depends_on: [I-50, I-64]
conflicts_with: []
hot_files: []
coordination_strategy: unidad única; solo el editor Dinámico de la ventana RackCad (vista, ViewModel y borrador); I-69 y Largueros intactos
context_packs: []
consumes: [DimensionViews (ADR-0035, I-50), borrador y escritura de la ventana RackCad (I-64, ADR-0052)]
extends: []
introduces: []
discovery_ref: docs/automation/evidence/I-71-evidence.md
freeze_ref:
freeze_delta_ref: docs/initiatives/I-71-freeze-delta.md
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-71-freeze-delta.md
decision_refs: [docs/automation/decisions/I-71.md]
evidence_ref: docs/automation/evidence/I-71-evidence.md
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

# I-71 — Completar cotas por vista de Dinámico en la ventana RackCad

Estado: **INTEGRADA** (2026-11-28). Conformidad de Architect y Coordinator; Owner Validation aprobada sobre el Candidato final
([evidencia](../automation/evidence/I-71-evidence.md) §8-§10). Merge, CI posterior y limpieza en el tag `integration/I-71`.

## 1. Identidad y agrupación

Unidad única `I-71` de la iniciativa conceptual `I-71`. Abierta por orden de la cadena Orquestador Maestro → Coordinador → Ejecutor, transmitida
por el Owner (caso (d) de [WORKFLOW](../WORKFLOW.md) §2; fila creada en el bootstrap posterior al reclamo). Arquetipo **EXTENSION**: consume la
política `DimensionViews` ya integrada sin activar M-01..M-08 (evaluación en el Discovery delta de la [evidencia](../automation/evidence/I-71-evidence.md)).
No se agrupa con nada: un problema, una superficie.

## 2. Objetivo

El editor Dinámico (Pallet Flow) de la ventana RackCad ofrece «Cotas» y «Mostrar cotas en: Frontal / Lateral / Planta», como ya lo hacen
Selectivo y Push Back (con la semántica de «tocado» por cambio neto de Selectivo; Push Back y el clásico marcan «tocado» hasta la siguiente
carga, y eso no se unifica aquí), y la selección se conserva al insertar un rack nuevo, Actualizar, insertar otra vista, regenerar desde el
diseño y guardar/reabrir el DWG.

## 3. Problema

I-50 implementó la política para los tres sistemas y la validó en el editor clásico. La ventana soportada (ADR-0052) la ofrece para Selectivo
y Push Back, pero `DynamicEditorView.xaml` no tiene ni «Cotas» ni «Mostrar cotas en». El borrador ya transporta el dato; lo que falta es el
control y su estado. Un Dinámico nuevo nace con `Dimensions = None`, así que las tres casillas solas no bastarían para obtener cotas.

## 4. Alcance y no-objetivos

Autoridad de alcance, invariantes, no-objetivos y matriz OV: [Freeze delta](I-71-freeze-delta.md). Resumen: solo Dinámico en la ventana
RackCad, pestaña Rack › «Poste y anotaciones»; sin Selectivo, Push Back, Cantilever, Camas, Cabecera, Largueros ni editor clásico; sin
motor de cotas, estilos, DTO, migraciones ni autoridades nuevas.

## 5. Fundaciones y evolución

```text
Consumes:  DimensionViews (FOUNDATIONS.md; ADR-0035; I-50). Borrador/escritura de la ventana RackCad (I-64; ADR-0052).
Extends:   ninguna
Introduces: ninguna
```

La comprobación DC-08 vive en el Discovery delta de la evidencia.

## 6. Discovery, decisiones y Freeze

- Discovery delta: [evidencia](../automation/evidence/I-71-evidence.md) §2.
- Freeze: no aplica (EXTENSION que consume la fuente V1 integrada I-50 sin reescribirla, T7).
- Freeze delta: [I-71-freeze-delta.md](I-71-freeze-delta.md).
- A-n: ninguna.
- Decisiones: [decisions/I-71.md](../automation/decisions/I-71.md).

## 7. Dependencias, archivos calientes y coordinación

Depende de I-50 e I-64, ambas integradas. No toca archivos calientes de [WORKFLOW](../WORKFLOW.md) §7 (el editor clásico
`RackDynamicSystemWindow` queda fuera). Ramas activas revisadas en DC-07: I-69 (`feature/selectivo-catalogo-componentes`) y Largueros
(`architecture/workspace-persistente-rackcad-t6-lg`) no tocan los archivos permitidos. Si aparece una necesidad sobre sus archivos: STOP.

## 8. Gates funcionales

Un único gate funcional: los controles, su estado (carga, Descartar, rollback, bloqueo de escritura) y su propagación por Insertar,
Actualizar e Insertar vista, con RED→GREEN focal y la nota de uso de la guía. Evidencia según `AGENTS.md`.

## 9. Owner Validation

- Asignación OV: [Freeze delta](I-71-freeze-delta.md) §6 (OV-1..OV-4).
- Requiere AutoCAD: sí; cambia lo que la ventana permite dibujar.
- Requiere Owner Validation: sí; procedimiento en [validacion-manual-autocad.md](../guias/validacion-manual-autocad.md) §5.8 y §7.

## 10. Evidencia y entrega

- Evidencia: [I-71-evidence.md](../automation/evidence/I-71-evidence.md).
- Tag esperado: `integration/I-71`.

## 11. Criterios de aceptación

Los de la matriz invariante→prueba y OV del [Freeze delta](I-71-freeze-delta.md), sobre el Candidato final.

## 12. Condiciones para detenerse

Las del Freeze delta §7.

## 13. Hallazgos fuera de alcance

Ninguno por ahora.
