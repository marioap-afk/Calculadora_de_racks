---
schema: rackcad-initiative/v2
id: I-72
title: Cabecera estructural atornillada
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-72
delivery_unit: I-72
archetype:
materiality: []
branch: feature/cabecera-estructural-atornillada
base_branch: main
priority:
size:
depends_on: [I-64]
conflicts_with: [I-69]
hot_files: [docs/ROADMAP.md, assets/catalogs/]
coordination_strategy: G0 solo prepara el entorno; los CSV compartidos los edita el Owner en el worktree de esta rama, append-only; I-69 y Largueros intactos; toda intersección se coordina antes de escribir
context_packs: [catalogs-data]
consumes: []
extends: []
introduces: []
discovery_ref:
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref:
decision_refs: [docs/automation/decisions/I-72.md]
evidence_ref: docs/automation/evidence/I-72-evidence.md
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

# I-72 — Cabecera estructural atornillada

Estado: **RECLAMADA, en G0 (preparación del entorno)**. **IMPLEMENTATION AUTHORIZATION = NO.** G0 autoriza solo el reclamo, el
bootstrap y la identificación de los catálogos y de la biblioteca DWG que el Owner usará para preparar bloques y conexiones. No hay
Discovery, Freeze ni código hasta una orden nueva del Coordinador.

## 1. Identidad y agrupación

Unidad única `I-72` de la iniciativa conceptual `I-72`. Abierta por la orden G0 del Coordinador, transmitida por el Owner (caso (d) de
[WORKFLOW](../WORKFLOW.md) §2; fila creada en el bootstrap posterior al reclamo). La orden literal es la fuente del alcance:
[decisiones](../automation/decisions/I-72.md) §1.

Arquetipo **sin proponer**: [INITIATIVE_LIFECYCLE](../INITIATIVE_LIFECYCLE.md) §3 pide que el Executor lo proponga con la evidencia de
DC-09, que todavía no existe. `archetype` vacío y `materiality: []` son provisionales, no una conclusión negativa: M-01..M-08 siguen
UNKNOWN y, ante la duda, rige el arquetipo superior.

## 2. Objetivo

Una categoría nueva, **Cabecera estructural**: el poste y la celosía se eligen, cada uno por su lado, del catálogo de perfiles
estructurales, y se unen con placas atornilladas. Caso inicial: poste de canal y celosía de ángulo. La unidad cubre geometría,
disposición, longitudes, vistas, BOM y persistencia, y solo en la ventana RackCad soportada.

## 3. Problema

Por caracterizar en Discovery (DC-01). La orden G0 fija el objetivo y no describe el comportamiento actual.

## 4. Alcance y no-objetivos

Alcance: el de la orden G0 ([decisiones](../automation/decisions/I-72.md) §1), resumido en el objetivo. Todavía no hay Freeze; cuando
exista, será la autoridad de alcance, invariantes, no-objetivos y matriz OV.

No-objetivos que la orden ya fija:

- análisis estructural, RAM Elements, cálculo de resistencia y validación de capacidad;
- el editor clásico ([ADR-0052](../adr/0052-editor-clasico-legacy-ventana-rackcad-soportada.md));
- I-69 y Largueros;
- inventar bloques, conexiones, dimensiones o reglas geométricas: los aporta el Owner.

## 5. Fundaciones y evolución

```text
Consumes:   UNKNOWN en el bootstrap
Extends:    UNKNOWN en el bootstrap
Introduces: UNKNOWN en el bootstrap
```

Se completan tras DC-08. Las listas vacías del encabezado no afirman ausencia. `depends_on` nombra la ventana RackCad (I-64), que la
orden cita. El bootstrap nombró también el catálogo neutral de secciones (I-36A) y se retiró: el Owner definió las piezas como piezas
con bloque del catálogo legado, y AISC queda para después ([decisiones](../automation/decisions/I-72.md) §3.1). La fila de ROADMAP
conserva «I-36A» hasta el cierre, que es cuando puede editarse ([WORKFLOW](../WORKFLOW.md) §2).

## 6. Discovery, decisiones y Freeze

- Discovery: no iniciado; espera los datos geométricos del Owner y la orden del Coordinador.
- Freeze: no existe.
- Freeze delta: no aplica todavía.
- A-n: ninguna.
- Decisiones: [decisions/I-72.md](../automation/decisions/I-72.md). Su §3 recoge los datos del Owner posteriores a G0: piezas, puntos de
  conexión, lógica de armado, interfaz confirmada y lo que sigue pendiente de decisión.

## 7. Dependencias, archivos calientes y coordinación

- `assets/catalogs/` es archivo caliente ([WORKFLOW](../WORKFLOW.md) §7): filas nuevas al final, sin reordenar y sin cambiar el
  encoding. Las filas de I-72 las escribe el Owner en el worktree de esta rama; el Ejecutor no escribe filas por cuenta propia.
- I-69 (`feature/selectivo-catalogo-componentes`) sigue abierta y su alcance pendiente usa los mismos catálogos.
- Largueros (`architecture/workspace-persistente-rackcad-t6-lg`) sigue abierta sobre la ventana RackCad y el perfil estructural.
- Ninguna de las dos se modifica desde aquí. Una necesidad sobre sus archivos es STOP y vuelve al Coordinador.
- `docs/ROADMAP.md` recibe solo la fila propia; `docs/HANDOFF.md` no se toca hasta el cierre.

El inventario de catálogos, la biblioteca DWG y las ramas observadas en G0 viven en la
[evidencia](../automation/evidence/I-72-evidence.md).

## 8. Gates funcionales

G0, el único autorizado: reclamo, bootstrap y entorno listo para que el Owner prepare bloques y conexiones. Los gates funcionales se
definen después del Discovery y del Freeze.

## 9. Owner Validation

- Asignación OV: por definir en el Freeze.
- Requiere AutoCAD: sí; es una categoría nueva de dibujo.
- Requiere Owner Validation: sí; procedimiento en [validacion-manual-autocad.md](../guias/validacion-manual-autocad.md).

## 10. Evidencia y entrega

- Evidencia: [I-72-evidence.md](../automation/evidence/I-72-evidence.md).
- Tag esperado: `integration/I-72`.

## 11. Criterios de aceptación

Por definir en el Freeze.

## 12. Condiciones para detenerse

- Colisión de identificador, rama u ownership.
- Intersección con I-69, con Largueros o con un CSV compartido que no esté coordinada.
- Falta un dato geométrico: no se inventa.
- La solución pide tocar el editor clásico o entrar en análisis estructural.

## 13. Hallazgos fuera de alcance

Ninguno por ahora.
