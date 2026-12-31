---
schema: rackcad-initiative/v2
id: I-96
title: Paridad de los registros de sistemas
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-96
delivery_unit: I-96 (una sola unidad)
archetype: EXTENSION
materiality: []
branch: architecture/paridad-registros-sistemas
base_branch: main
priority:
size: S
depends_on: []
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main; con I-79 no comparte archivos, y quien integre segundo añade la línea de la torre a la prueba
context_packs: [persistence, autocad-plugin]
consumes: []
extends: []
introduces: []
discovery_ref: docs/initiatives/I-96-discovery.md
freeze_ref: docs/initiatives/I-96-freeze.md
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-96-freeze.md
decision_refs: [docs/automation/decisions/I-96.md]
evidence_ref: docs/automation/evidence/I-96-evidence.md
automation_state_path: docs/automation/state/I-96.yml
requires_ci: true
requires_plugin_build: true
requires_autocad: false
requires_owner_decision: false
requires_owner_validation: false
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-96 — Paridad de los registros de sistemas

**Reclamada, con G1 abierto:** la prueba está escrita y medida en local; falta su CI. Autorizada por el Owner ([decisión](../automation/decisions/I-96.md) §1).

## 1. Identidad y agrupación

Una iniciativa y una sola unidad de entrega, **solo de pruebas**. Atiende la parte A de H227: el control X06 de [CAPABILITIES](../CAPABILITIES.md) §7.
Se abre sin fila previa (caso (d) de [WORKFLOW](../WORKFLOW.md) §2): [decisión](../automation/decisions/I-96.md).

Arquetipo: EXTENSION, sin disparadores M-01 a M-08, confirmado por el Coordinator.

La parte B de H227 (X12) no se agrupa aquí: resuelve otro problema y depende de I-79 (§4).

## 2. Objetivo

Que una prueba falle, y diga qué sistema y qué lugar, cuando un sistema de rack esté en unos registros y falte en otros.

## 3. Problema

Un sistema se registra en cuatro lugares: las constantes `Kind*` de `RackEmbedDocument`, `IsKnownKind`, los controladores de
`KindHandlerRegistry.Default` y los descriptores de `SystemRegistry.Default`. Hay pruebas de cada uno, pero ninguna compara los cuatro.
Si falta uno, el sistema funciona en unas funciones y no en otras.

## 4. Alcance y no-objetivos

Alcance: `tests/RackCad.Tests/RackKindRegistryParityTests.cs` y, en el mismo cambio, la nota de X06 en `CAPABILITIES.md`.

Fuera de alcance:

- **El producto:** no cambia `src/`, catálogos, build ni CI.
- **X12, los recuentos de sistemas escritos a mano (H227-B).** Es otra garantía: X06 protege al producto de un registro incompleto y X12 reduce
  el mantenimiento de las pruebas. La rama de I-79 cambia esos mismos recuentos. **Espera a que I-79 esté en `main`** y se decide entonces.
- Los demás controles de CAPABILITIES §7.

I-96 no cierra H227: queda parcial hasta resolver H227-B.

## 5. Fundaciones y evolución

```text
Consumes: —
Extends: —
Introduces: —
```

La prueba lee los registros existentes y no cambia ninguno. Los ADR que los rigen se comprueban en el Discovery (DC-02 y DC-08).

## 6. Discovery, decisiones y Freeze

- Discovery: [I-96-discovery.md](I-96-discovery.md), revisión 2, conforme
- Freeze: [I-96-freeze.md](I-96-freeze.md), versión 1, congelado ([decisión](../automation/decisions/I-96.md) §8)
- A-n: ninguna
- Decisiones: [decisions/I-96.md](../automation/decisions/I-96.md)
- Paridad de capacidades: no añade un sistema ni una función transversal

Existe una prueba anterior al reclamo. Se conserva como insumo y **no** como candidato de I-96: [evidencia](../automation/evidence/I-96-evidence.md).

## 7. Dependencias, archivos calientes y coordinación

- **I-79:** solo comparte `docs/ROADMAP.md`, donde cada una escribe su fila. Git no avisará del cruce que importa. La torre de picking entra en los cuatro registros, así que la prueba pedirá su
  línea. **Quien integre segundo** la añade, comprueba su pareja y ejecuta la prueba en el árbol combinado antes de fijar su Candidato.
- `docs/ROADMAP.md`: solo se añade la fila propia. `docs/HANDOFF.md` no se toca hasta el cierre.

## 8. Gates funcionales

1. **G0, reclamo y bootstrap.** Conforme ([decisión](../automation/decisions/I-96.md) §5).
2. **Diseño.** Discovery DC-01 a DC-09, revisión del Coordinator, revisión del Architect para EXTENSION y Freeze breve.
3. **G1, la prueba de paridad.** Llevar la prueba corregida a esta rama, verla fallar con las roturas del Freeze y verla pasar completa sobre el SHA nuevo.
   Marcar X06 como hecho y dejar X12 como propuesta.

Después, READY, Candidato e integración según [INITIATIVE_LIFECYCLE](../INITIATIVE_LIFECYCLE.md) §8 y [WORKFLOW](../WORKFLOW.md) §11.5.

## 9. Owner Validation

- Requiere AutoCAD: no. No cambia el dibujo ni el producto.
- Requiere Owner Validation: no, por la misma razón. La matriz OV del Freeze está vacía.

## 10. Evidencia y entrega

Evidencia en `docs/automation/evidence/I-96-evidence.md`; tag esperado `integration/I-96`. La integración a `main` exige orden expresa.

El estado reanudable está en `docs/automation/state/I-96.yml` y se lee con `initiative-state.ps1 resume`.

## 11. Criterios de aceptación

- Los sistemas de los cuatro lugares coinciden, con Larguero como única excepción declarada y con su motivo.
- Si falta un sistema en un lugar, el fallo nombra el sistema correcto y el lugar.
- Un controlador que no esté en la lista de `KindHandlerRegistry.Default` hace fallar la prueba, aunque se construya en otro punto del archivo.
- Cada sistema está unido al texto de sobre que le corresponde.
- La prueba no fija totales: un sistema nuevo solo añade su línea.
- Nada cambia fuera de `tests/` y `docs/`.

## 12. Condiciones para detenerse

- La prueba encuentra una diferencia real entre registros: se informa y no se corrige aquí.
- Hace falta cambiar `src/` o alguno de los recuentos de X12.
- **I-79 entra en `main` antes:** I-96 incorpora `main`, añade la línea de la torre y ejecuta la prueba en ese árbol antes de su Candidato.
- **I-96 entra antes:** I-79 necesita un SHA nuevo con esa línea y repetir las validaciones de ese SHA. El Coordinator de I-79 debe saberlo antes de la
  integración de I-96.

## 13. Hallazgos fuera de alcance

- H227-B (X12), diferido hasta que I-79 esté en `main`. Dos de las citas de su fila en CAPABILITIES §7 ya no apuntan a la línea correcta.
