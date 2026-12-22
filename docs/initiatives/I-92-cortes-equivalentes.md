---
schema: rackcad-initiative/v2
id: I-92
title: Cortes equivalentes en el panel común
type: feature
status: active
workflow: V2
conceptual_initiative: I-92
delivery_unit: I-92
archetype: EXTENSION
materiality: []
branch: codex/i92-cortes-equivalentes
base_branch: main
priority:
size: M
depends_on: [I-90]
conflicts_with: [I-91, I-79, I-88]
hot_files: [docs/ROADMAP.md, docs/paridad/A.psv]
coordination_strategy: panel común y pruebas propias. Las cotas de Mezzanine quedan a cargo de I-91. Coordinar el cierre de la matriz.
context_packs: [delivery-validation]
consumes: [I-90]
extends: [I-90]
introduces: []
discovery_ref: docs/initiatives/I-92-cortes-equivalentes.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-92-cortes-equivalentes.md §5
decision_refs: []
evidence_ref:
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

# I-92 · Cortes equivalentes

## 1. Apertura

Por orden del Owner, WORKFLOW §2 (d). Reclamo 6d75d8fe sobre 136e9edda. Una única entrega sobre el panel soportado.

## 2. Alcance

V06 en Selectivo, Dinámico, Push Back de uno y dos sentidos y Cantilever donde se ofrezcan cortes indexados.
Excluir los editores de Mezzanine, Picking, Viga, Marco y clásico. Sin cambios en su persistencia ni en el BOM.
No cambiar la selección inicial ni sustituir Todos los postes o Todas las estaciones.

## 3. Diagnóstico inicial

RackViewInsertChoice ofrece etiquetas y direcciones y permite elegir cada corte. No recibe información para demostrar
que dos cortes se dibujan igual. El agrupamiento debe usar el diseño efectivo de cada sistema con sus excepciones,
geometría y anotaciones. No inferir equivalencia por nombre, longitud o numeración. Si no puede demostrarse, mantener
el corte separado. No confundir índices de poste y de frente.

## 4. Primer incremento

Probar el selector con equivalencias explícitas. Conservar un representante ya elegido, mantener el orden relativo de
las demás vistas y, con Solo las que faltan, omitir un grupo si ya se dibujó un equivalente. La selección individual
y el filtro normal de I-90 conservan sus reglas por dirección. Recalcular grupos al cambiar el borrador.
Antes de conectar cada sistema, verificar los datos que usa para dibujar sus cortes. No publicar grupos ficticios.

## 5. Validación prevista

Comparar los 30 cortes de un caso de tres grupos con los tres representantes. Probar grupos no contiguos, un solo
corte diferente, cambio de plantilla, selección manual del segundo equivalente, todos y ninguno, filtro de faltantes,
orden manual y automático, cancelar, deshacer, guardar y reabrir. Confirmar identidad y BOM. Actualizar V06 por
sistema solo con evidencia. No integrar sin autorización del Owner.
