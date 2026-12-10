---
schema: rackcad-initiative/v2
id: I-74
title: Ampliación del sistema paramétrico — Lote 01, peralte general de poste formado vinculable en Selectivo
type: architecture
status: integrated
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74 (Lote 01)
archetype: FOUNDATION EVOLUTION
materiality: [M-01, M-02, M-03, M-04, M-05, M-06, M-08]
branch: architecture/ampliacion-sistema-parametrico
base_branch: main
priority: HIGH
size:
depends_on: [I-47, I-48, I-49, I-64]
conflicts_with: [architecture/workspace-persistente-rackcad-t6-lg, I-69]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main; no se tocan los archivos de la ventana que cambia la rama de Largueros (RackCadWindowViewModel.cs, RackCadWindowView.xaml, RackCadRackDoorPort.cs, RackDesignValidation.cs) sin presentar antes la intersección; el peralte de larguero de I-69 solo se caracteriza; el editor clásico no se modifica
context_packs: [system-selective, ui-editors, persistence]
consumes: [I-47/ADR-0034, I-49/ADR-0043, I-64/ADR-0052, I-72/ADR-0053, I-72/ADR-0054, I-48 LinkedPropertyEditSession]
extends: [I-48 fundacion vinculable (catalogo, WithDesign, reconciliador), I-64 frontera de escritura de la ventana, I-49 propagacion]
introduces: []
discovery_ref: docs/initiatives/I-74-discovery.md, docs/initiatives/I-74-discovery-delta.md
freeze_ref: docs/initiatives/I-74-proposal-v5.md (Freeze d598b519; acordada c375c5f2, blob 69994eb2)
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-proposal-v5.md §15
decision_refs: [docs/automation/decisions/I-74.md]
evidence_ref: docs/automation/evidence/I-74-evidence.md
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

# I-74 — Ampliación del sistema paramétrico (ID22) — Lote 01

Estado: **INTEGRADA** (2026-12-09). `FINAL_CANDIDATE_SHA` = `f8ef8d45`, con READY-01..READY-09 cumplidos, conformidad del Architect y del Coordinador (SAME-SESSION ROLE) y Owner Validation APROBADA con un DLL combinado con el arreglo de Push Back, desviación aceptada por el Owner ([decisiones](../automation/decisions/I-74.md) §21, [evidencia](../automation/evidence/I-74-evidence.md) §12). Merge, CI posterior y limpieza en el tag `integration/I-74`. I-74 sigue abierta como iniciativa conceptual de ID22 (CD-I74-09).

Historial: **READY FOR OWNER VALIDATION — `FINAL_CANDIDATE_SHA` `f8ef8d45`** ([Proposal V5](I-74-proposal-v5.md) congelada en
`d598b519`; Architect AGREED en R6; Coordinador: E-1 y X-1 ACCEPTED, Freeze y G1 autorizados; G1 revisado en
[decisiones](../automation/decisions/I-74.md) §§16-17; conformidad y Candidato en §20). Arquetipo FOUNDATION EVOLUTION. Todo cambio
congelable va por A-n ([INITIATIVE_LIFECYCLE](../INITIATIVE_LIFECYCLE.md) §6).

## 1. Identidad

Iniciativa conceptual `I-74`, ID funcional ID22, unidad de entrega Lote 01. Abierta por orden del Owner en el chat (caso (d) de
[WORKFLOW](../WORKFLOW.md) §2; fila creada en el bootstrap posterior al reclamo). Fuente del alcance: el prompt del Coordinador y la
autorización del Owner, registrados en [decisiones](../automation/decisions/I-74.md) §1.

Arquetipo preliminar del Coordinador: FOUNDATION EVOLUTION. `archetype` vacío y `materiality: []` son provisionales: el Discovery
propone con evidencia y el Coordinador decide (LIFECYCLE §3). El identificador definitivo de la unidad lo fija el Coordinador.

## 2. Objetivo del lote

Una sola propiedad nueva vinculable: el **peralte general de poste formado del Selectivo** (authored
`SelectivePalletDesignDocument.PostPeralte`, efectivo `SelectivePalletDesign.PostPeralte`, ámbito rack, `VariableType.Length`, pulgadas;
token candidato `selective.postPeralte`). Editar literal, vincular a una variable, guardar y cambiar expresiones, desvincular, mostrar
fuente/expresión/efectivo en la ventana RackCad, propagar por el flujo vigente y conservar los overrides individuales de `PostPeraltes`.

## 3. No-objetivos

Los del prompt del Coordinador ([decisiones](../automation/decisions/I-74.md) §1): vínculos individuales en `PostPeraltes`, peralte
estructural independiente del perfil, selección paramétrica de perfiles, peralte o longitud de larguero, tarimas, claros nuevos, frentes,
fondos o reconstrucción topológica, separadores, ID23, motor de expresiones o registro de variables nuevos, versión de schema por
conveniencia, rediseño de la ventana, el editor clásico y los destinos de comandos. No redefine el objetivo completo de ID22.

## 4. Límites de escritura

Allowlist candidata del Coordinador, no autorización definitiva; el inventario real lo cierra el Discovery. Las intersecciones con la rama
de Largueros se presentan antes de modificar. Sin CSV, catálogos, Classic UI, comandos ni infraestructura general.

## 5. Coordinación

Intersecciones observadas en el reclamo: [evidencia](../automation/evidence/I-74-evidence.md) §2.
