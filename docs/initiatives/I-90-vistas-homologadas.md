---
schema: rackcad-initiative/v2
id: I-90
title: Homologación de la selección e inserción de vistas en la ventana RackCad
type: feature
status: active
workflow: V2
conceptual_initiative: I-90
delivery_unit: I-90 (una unidad funcional; Picking y Viga como parches externos diferidos)
archetype: EXTENSION
materiality: []
branch: codex/i90-vistas
base_branch: main
priority:
size:
depends_on: []
conflicts_with: [I-79, I-88]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde aa6b06bf0; no toca ningún archivo que I-79 (a3ef02fbe) o I-88 (c868e6a9c) cambian respecto de aa6b06bf0, salvo la fila propia de docs/ROADMAP.md, insertada junto a I-64 y lejos de las filas de I-79 e I-88; las adaptaciones de Picking y Viga se preparan fuera del repositorio
context_packs: [delivery-validation]
consumes: []
extends: [I-64, I-55]
introduces: []
discovery_ref: docs/initiatives/I-90-vistas-homologadas.md §3
freeze_ref: docs/initiatives/I-90-vistas-homologadas.md §4
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-90-vistas-homologadas.md §7
decision_refs: []
evidence_ref: docs/initiatives/I-90-vistas-homologadas.md §6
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

# I-90 — Homologación de la selección e inserción de vistas en la ventana RackCad

## 1. Identidad y agrupación

Encargo del Owner del 2026-12-21, coordinado por Codex (caso (d) de [WORKFLOW](../WORKFLOW.md) §2). Una iniciativa y una unidad de
entrega sobre el editor soportado, la ventana RackCad. El editor clásico no cambia (ADR-0052).

Fuente: la auditoría de paridad del frente A (`e8ec4f4f0:docs/paridad/A.md` y `A.psv`, claves V01 a V16). Ese commit es de I-89 y no se
toca desde aquí.

## 2. Alcance

**Dentro.**

- A-1: la cancelación de un lote en un rack del dibujo (`PLACEMENT_CANCELLED_PARTIAL_BATCH`) frente al texto del panel (`CancelNote`).
- El panel común «Insertar vista…» de Selectivo, Dinámico, Push Back (uno y dos sentidos), Cantilever y Cabecera: selección individual y
  por grupo, todas y ninguna, solo las que faltan cuando la identidad de la vista del dibujo se demuestra, orden, resumen del conjunto antes
  de confirmar, y cancelar sin resultados inesperados.
- El Mezzanine con los mismos controles, conservando la planta por nivel y los cortes.
- Picking (I-79) y Viga (I-88): adaptaciones preparadas como parches externos, fuera del repositorio, para después de su integración.

**Fuera.** Cotas (C01 a C12), lógica de negocio, BOM, el editor clásico, la Cama (una sola vista por diseño, `RackViewExposure`), y todo
archivo que I-79 o I-88 cambian.

## 3. Problema

Ver la auditoría citada en §1. Resumen: el panel promete que una cancelación no coloca ninguna vista nueva, pero el lote deja colocadas las
anteriores (A-1); no hay modo de solo faltantes (B-1); no hay marcado por grupo salvo los cortes; y Mezzanine y Picking tienen controles
propios distintos.

## 4. Freeze

Se completa al cerrar cada hito, con lo implementado y lo que no cambia.

## 5. Cobertura V01-V16 y diferencias por sistema

Se completa al cerrar la implementación.

## 6. Evidencia

Se completa sobre el Candidato.

## 7. Validación del Owner

Se completa sobre el Candidato.
