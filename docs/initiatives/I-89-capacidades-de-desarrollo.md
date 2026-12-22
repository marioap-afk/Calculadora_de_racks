---
schema: rackcad-initiative/v2
id: I-89
title: Capacidades de desarrollo — matriz de paridad con fuente de verdad y regla de proceso
type: docs
status: candidate
workflow: V2
conceptual_initiative: I-89
delivery_unit: I-89 (una sola unidad; solo documentación y su verificador local)
archetype: EXTENSION
materiality: []
branch: codex/i89-capacidades
base_branch: main
priority:
size: S
depends_on: []
conflicts_with: []
hot_files: [docs/ROADMAP.md, AGENTS.md, docs/WORKFLOW.md]
coordination_strategy: rama propia desde aa6b06bf0; solo docs/ y AGENTS.md; fila de ROADMAP en la tabla de Engineering Productivity, lejos de las filas de I-79 e I-88; I-90 no toca los documentos de paridad, AGENTS ni WORKFLOW; fusión con I-79, I-88 e I-90 comprobada en memoria con git merge-tree
context_packs: [documentation-governance]
consumes: []
extends: []
introduces: []
discovery_ref: docs/automation/evidence/I-89-evidence.md §2
freeze_ref: docs/initiatives/I-89-capacidades-de-desarrollo.md §4
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-89-capacidades-de-desarrollo.md §6
decision_refs: []
evidence_ref: docs/automation/evidence/I-89-evidence.md
automation_state_path:
requires_ci: true
requires_plugin_build: false
requires_autocad: false
requires_owner_decision: false
requires_owner_validation: true
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-89 — Capacidades de desarrollo: matriz de paridad con fuente de verdad y regla de proceso

## 1. Identidad y agrupación

Una iniciativa y una sola unidad de entrega. Abierta por orden del Owner, coordinada por Codex (caso (d) de
[WORKFLOW](../WORKFLOW.md) §2), en paralelo con I-90 (`codex/i90-vistas`, selección e inserción de vistas). Proceso
corto: no cambia producto, pruebas de producto, build ni CI.

**Arquetipo propuesto por el ejecutor: EXTENSION.** No activa M-01..M-08 en el producto. Introduce un verificador de
documentación local, no un framework ni un registro del producto. Lo decide el Coordinator
([INITIATIVE_LIFECYCLE](../INITIATIVE_LIFECYCLE.md) §3).

## 2. Problema

La auditoría de paridad funcional por sistema (commit local del Owner, sin publicar) dejó una matriz de 68
comportamientos por 11 sistemas, un checklist de 87 criterios y un mapa de capacidades. Sin un procedimiento, cada
sistema nuevo y cada función transversal vuelve a descubrir qué le falta, y la matriz copiada a mano en
`FEATURE-PARITY.md` y en sus archivos de datos diverge en cuanto alguien edita uno solo.

## 3. Objetivo

- La auditoría queda versionada tal como se hizo, con sus SHA históricos.
- Los `.psv` y el checklist son la fuente de verdad. Las tablas de `FEATURE-PARITY.md` se regeneran desde ellos y una
  comprobación local rechaza omisiones, duplicados, estados inválidos y sistemas o criterios sin clasificar.
- AGENTS, WORKFLOW y la plantilla de iniciativa dicen, en pocas líneas, cuándo y cómo se usa.

## 4. Freeze

- **Restauración.** `docs/CAPABILITIES.md`, `docs/FEATURE-PARITY.md`, `docs/NEW-SYSTEM-CHECKLIST.md` y `docs/paridad/`
  se restauran byte a byte del commit de la auditoría. Después solo se añaden marcas `paridad:`, una nota de vigencia de
  los cortes y el procedimiento de actualización. Las filas, estados, notas, evidencias y SHA no cambian.
- **Fuente de verdad.** `docs/paridad/A.psv`, `B.psv` y `C.psv` (estados por sistema), `sistemas.psv` (columnas),
  `grupos.psv` (prefijo, tipo, archivo y título) y los textos del checklist. Solo los grupos `funcional` (C, V, U, P,
  M, T) tienen fila y cuentan en los totales. Cierre (Q01–Q05) y controles (X01–X14) quedan fuera.
- **Verificador.** `docs/paridad/verificar-paridad.ps1`, PowerShell 5.1 o 7, sin dependencias externas. Comprueba y,
  con `-Escribir`, regenera tres secciones entre marcas. `docs/paridad/probar-verificar-paridad.ps1` prueba casos
  positivos y negativos sobre copias temporales.
- **Proceso.** WORKFLOW §4 «Paridad de capacidades» (Discovery, configurable/por defecto/por vista, ausencias y
  diferidos con seguimiento, pruebas y revisión, cierre), una casilla en §5 y una fila de archivos calientes en §7.
  AGENTS: los dos comandos y una fila en «Fuentes de verdad». TEMPLATE: una línea en §6.
- **No cambia:** `src/`, `tests/`, `assets/`, `eng/`, `deploy/`, `.github/`, el editor clásico, `docs/HANDOFF.md`, los
  archivos de I-79, I-88 e I-90, la Full ni el CI. Diferir no obliga a implementar: la regla exige motivo y
  seguimiento, no la capacidad.
- **Supuesto registrado.** Los estados de la matriz siguen siendo F, P, V, S y N. «Diferido» es una casilla del
  checklist de cada iniciativa, no un estado nuevo de la matriz.

## 5. Validación

- `verificar-paridad.ps1` verde sobre el repositorio, en Windows PowerShell 5.1 y en PowerShell 7.
- `probar-verificar-paridad.ps1` verde, en ambos, y sensible: anulando una comprobación del verificador fallan sus casos.
- Fidelidad: los blobs restaurados coinciden con los del commit de la auditoría; las 68 filas, los 11 sistemas y los 87
  criterios cuadran con la matriz generada.
- Focales Core de los documentos que leen las pruebas (`AgentExecutionProtocolTests`). CI de la rama sobre el SHA del
  Candidato, que ejecuta las dos suites Full.
- Fusión en memoria (`git merge-tree`) con I-79 L15, I-88 e I-90, sin escribir en sus ramas.

## 6. Owner Validation

Sin AutoCAD. El Owner revisa la matriz, la regla de WORKFLOW §4 y ejecuta los dos comandos de AGENTS. La guía corta
está en la evidencia.

## 7. Hallazgos fuera de alcance

Las propuestas de CAPABILITIES §8 no adoptadas (X06, X12, censo de despacho, reserva del número del enum, anexo de 38
ficheros) siguen siendo propuesta y no se transfieren aquí.
