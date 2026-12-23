---
schema: rackcad-initiative/v2
id: I-91
title: Cotas configurables del mezzanine
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-91
delivery_unit: I-91 (una unidad funcional)
archetype: FOUNDATION EVOLUTION
materiality: [M-02]
branch: feature/i91-cotas-mezzanine
base_branch: main
priority:
size: M
depends_on: [I-78-L05, I-89, I-90]
conflicts_with: [I-92]
hot_files: [docs/ROADMAP.md, docs/FEATURE-PARITY.md, docs/paridad/A.psv, docs/paridad/B.psv]
coordination_strategy: rama propia desde main 136e9edda. Solo archivos del mezzanine y sus pruebas; no toca el panel común, Picking, Viga, Marco ni el editor clásico. Con I-92 (Codex) comparte ROADMAP y la matriz de paridad; I-91 escribe las filas C y M10 del Mezzanine, e I-92 la fila V06. La fila de ROADMAP va junto a I-78-L05, lejos de la de I-92. La matriz se regenera desde los .psv al cierre. Antes de publicar el Candidato, comprobar con merge-tree contra la rama de I-92.
context_packs: [system-selective, ui-editors, persistence, autocad-plugin, delivery-validation]
consumes: [DimensionDetail, DimensionViewVisibility, DimensionViewPolicy (I-50, ADR-0035)]
extends: [MezzanineRack, MezzanineDocument, MezzanineViews, página Mezzanine de la ventana RackCad]
introduces: []
discovery_ref: docs/initiatives/I-91-cotas-mezzanine.md §3
freeze_ref: docs/initiatives/I-91-cotas-mezzanine.md §4
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-91-cotas-mezzanine.md §6
decision_refs: []
evidence_ref: docs/automation/evidence/I-91-evidence.md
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

# I-91 — Cotas configurables del mezzanine

## 1. Identidad

El Owner la ordenó el 2026-12-22, caso (d) de [WORKFLOW](../WORKFLOW.md) §2: «El Owner autoriza iniciar I-91, cotas configurables de
Mezzanine, hasta dejar un candidato listo para validar en AutoCAD. No integres en main.»

Es una iniciativa con una sola unidad, en el editor soportado, la ventana RackCad. El editor clásico no cambia (ADR-0052).

Proceso corto, como en I-78-L05: este documento hace de Discovery y de Freeze. Lleva pruebas automáticas, una revisión independiente al final
y la validación del Owner. Lo que el proceso corto omite se declara en la evidencia.

## 2. Objetivo

Que el usuario cambie las cotas del mezzanine desde su página, con los mismos niveles, palabras y controles de los sistemas que ya lo
permiten:

- nivel: Ninguna, Mínimo, Estándar y Detallado;
- casillas por familia de vista: frontal, cortes y laterales, y planta.

Estándar reproduce exactamente las cotas que el mezzanine dibuja hoy. Es el valor por defecto de un mezzanine nuevo y de uno guardado antes
de I-91.

## 3. Discovery

Pendiente: se escribe en el commit siguiente, antes de cambiar código.

Fuentes:

- [paridad, frente A](../paridad/A.md): filas C01 a C12 y hallazgo B-3;
- [matriz](../FEATURE-PARITY.md): fila M10.

## 4. Freeze

Pendiente: se fija con la Discovery.

## 5. Alcance y no-objetivos

**Dentro.**

- Las cotas que el mezzanine ya dibuja, repartidas por nivel y por familia.
- Su configuración guardada con el mezzanine.
- Su efecto en las vistas que ya están en el dibujo y en las que se inserten después.

**Fuera.**

- El panel común de vistas y los cortes equivalentes (I-92).
- Picking, Viga, Marco y el editor clásico.
- Medidas de ingeniería nuevas.
- Variables para estos campos (ADR-0068): el mezzanine aún no tiene variables.

## 6. Owner Validation

Requiere AutoCAD, porque solo se juzga el dibujo (C09). El Owner la hace con el DLL del Candidato y la guía de la evidencia.

## 7. Evidencia

- [Evidencia](../automation/evidence/I-91-evidence.md), cuando exista el Candidato.
- Tag esperado: `integration/I-91`.
