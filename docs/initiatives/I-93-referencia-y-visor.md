---
schema: rackcad-initiative/v2
id: I-93
title: G01, lote 1 — tabla de referencia y visor local de seis secciones inventadas
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-93
delivery_unit: I-93 (una sola unidad)
archetype: EXTENSION (confirmado por la coordinadora y ratificado por MG-R1 el 2026-12-25)
materiality: []
branch: architecture/g01-referencia-y-visor
base_branch: main
priority:
size: M
depends_on: [I-36A, I-36B, I-36D]
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama y worktree propios desde main, en paralelo con I-94 e I-79; no se tocan sus ramas; en los archivos compartidos solo se añade lo propio; los cambios de main entran con merge, por decisión del Owner
context_packs: [architecture-kernel, catalogs-data, delivery-validation]
consumes: [geometría paramétrica de secciones y plan de representación (ADR-0022, I-36B e I-36D), instancia prismática y marco local (ADR-0022)]
extends: []
introduces: []
discovery_ref: docs/initiatives/I-93-discovery.md
freeze_ref: docs/initiatives/I-93-freeze.md
freeze_delta_ref:
amendment_refs: [docs/initiatives/I-93-A-1.md]
ov_assignment_ref: docs/initiatives/I-93-freeze.md
decision_refs: [docs/automation/decisions/I-93.md]
evidence_ref: docs/automation/evidence/I-93-evidence.md
automation_state_path:
requires_ci: true
requires_plugin_build: true
requires_autocad: false
requires_owner_decision: true
requires_owner_validation: true
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-93 — G01, lote 1: tabla de referencia y visor local

## 1. Identidad y agrupación

Una iniciativa y una sola unidad de entrega. Es el lote 1 de la propuesta G01 («núcleo geométrico de Montilla»). Se abre por autorización expresa del Owner,
sin fila previa (caso (d) de [WORKFLOW](../WORKFLOW.md) §2): [decisión](../automation/decisions/I-93.md) §1.

Los lotes 2 (sacar el núcleo geométrico) y 3 (piezas resueltas) no comparten su resultado con este, tienen decisiones propias del Owner y no están
autorizados. Por eso van aparte ([INITIATIVE_LIFECYCLE](../INITIATIVE_LIFECYCLE.md) §2). Es independiente de I-94.

Sesiones: MG-04 coordina; MG-R1 es el Architect, en sesión separada.

## 2. Objetivo

Que el Owner pueda abrir una página, sin AutoCAD ni internet, y ver el dibujo que RackCad calcula hoy para seis piezas inventadas, superpuesto a una tabla de
coordenadas calculada a mano desde sus medidas. Que las diferencias se vean y se midan, y que las pruebas fallen si el motor se aparta de la tabla.

## 3. Problema

El motor de secciones se comprueba hoy con pruebas propias y con capturas en AutoCAD. No hay una referencia escrita por otra mano que diga dónde cae cada
esquina, ni una forma de mirar la geometría fuera de AutoCAD. Antes de mover el motor (lote 2) hace falta poder demostrar que nada cambió. El detalle está en
el [Discovery](I-93-discovery.md).

## 4. Alcance y no-objetivos

Alcance: una herramienta de revisión en `tools/`, que usa RackCad.Application y genera una página HTML local; la tabla de referencia; sus pruebas en la suite
Core; y los documentos de la iniciativa. Seis casos por cuatro vistas, el tubo de control y las piezas sintéticas que necesiten las pruebas.

Fuera de alcance:

- cambios en `src/`, `assets/`, `deploy/`, `eng/`, `.github/` o en cualquier ADR;
- los lotes 2 y 3, el nombre de la biblioteca y una quinta DLL;
- el canal con patines de distinto ancho, las secciones del catálogo y las puntas redondeadas del ángulo;
- datos reales de clientes, precios, rutas o nombres personales, y bloques DWG;
- publicar el visor en internet, montar servicios, separar proyectos de pruebas o cambiar el CI y el proceso de integración;
- corregir el motor. Un defecto que aparezca detiene el lote y se registra.

**Prohibición vigente, también para todo encargo que salga de esta iniciativa:** fuera del trabajo «Build Plugin without AutoCAD» del CI no se usa
`UseAutoCADNuGetReferences=true` para obtener los paquetes ni para compilar el Plugin, tampoco en sesiones en la nube. Fuera del CI, el Plugin se compila con
las DLL de AutoCAD 2025 instaladas en Windows.

La autoridad del alcance es el [Freeze](I-93-freeze.md).

## 5. Fundaciones y evolución

```text
Consumes: geometría de secciones y plan de representación (ADR-0022, ADR-0023); instancia prismática y marco local (ADR-0022)
Extends: —
Introduces: —
```

[FOUNDATIONS](../FOUNDATIONS.md) no tiene entrada para la geometría de secciones. La comprobación DC-08 se hace contra el ADR, el código y las pruebas.

## 6. Discovery, decisiones y Freeze

- Discovery: [I-93-discovery.md](I-93-discovery.md)
- Revisión de la coordinadora: [I-93-coordinator-review.md](I-93-coordinator-review.md)
- Diseño: [I-93-freeze.md](I-93-freeze.md), `Frozen: YES`. No se edita: un cambio pide una enmienda A-n
- Acuerdo: [dictamen de MG-R1](I-93-architect-review-v2.md), `AGREED`
- Futuro del motor: [I-93-evolucion-motor.md](I-93-evolucion-motor.md), informativo y fuera del Freeze
- A-n: [A-1](I-93-A-1.md), las seis huellas de la tabla
- Decisiones del Owner: [decisions/I-93.md](../automation/decisions/I-93.md)
- Paridad de capacidades: no aplica; no añade un sistema ni una función transversal del producto

## 7. Dependencias, archivos calientes y coordinación

Depende de I-36A, I-36B e I-36D, integradas. Archivos existentes que se editan: `docs/ROADMAP.md`, `docs/ideas-futuras.md`,
`RackCad.sln` y `tests/RackCad.Tests/RackCad.Tests.csproj`. En todos se añade solo lo propio. `docs/HANDOFF.md` no se toca hasta el cierre.

Antes del cierre hacen falta las dos medidas de ADR-0003, que no hace esta iniciativa:

- la protección I-94, lista para integrar;
- en la PC de trabajo, una sesión local (INF-02) hace el inventario, avisa al Owner antes de borrar, retira solo las copias que confirme y documenta el resultado, copia por
  copia. La evidencia de I-93 enlaza ese resultado. Una sesión en la nube no puede darlo por hecho.

El inventario por sí solo no cumple la segunda. Las dos están cumplidas: estado en la [evidencia](../automation/evidence/I-93-evidence.md) §10 y
[constancia de la retirada](../automation/evidence/I-93-evidence.md#16-constancia-de-la-retirada-selectiva-2026-12-26) en su §16.

**Turno de la rama.** Lo tiene MG-04 desde que se aceptó la tabla. Si hubiera que cambiarla, el turno volvería a quien la escribió, y solo para `tabla/`.

## 8. Gates funcionales

Los fija el [Freeze](I-93-freeze.md) §10.

| Gate | Estado |
|---|---|
| G1. La tabla | Cerrado: tabla conforme para MG-R1 y [A-1](I-93-A-1.md) versionada. [Evidencia](../automation/evidence/I-93-evidence.md) §12 |
| G2. Motor contra tabla | Cerrado: las 24 comparaciones coinciden en Linux y los 38 errores provocados dan rojo. [Evidencia](../automation/evidence/I-93-evidence.md) §13 |
| G3. La página | Cerrado: página, [guía](../guias/visor-secciones.md) y pruebas, y las 24 comparaciones coinciden también en Windows. [Evidencia](../automation/evidence/I-93-evidence.md) §14 y §15 |
| G4. Cierre | Abierto, hasta la revisión independiente ([decisión](../automation/decisions/I-93.md) §14). Cumplidas las dos medidas de ADR-0003 (apartado 7). No hay Candidato |

La mejora opcional N-01 queda fuera de G3 ([decisión](../automation/decisions/I-93.md) §8 y §12).

## 9. Owner Validation

- Asignación OV: [Freeze](I-93-freeze.md)
- Requiere AutoCAD: no. No cambia el dibujo ni el producto
- Requiere Owner Validation: sí. El Owner aprueba la página con su SHA-256. La integración es un permiso aparte

El cierre se hace en Windows con AutoCAD 2025 instalado, porque el Candidato exige la suite UI y compilar el Plugin.

## 10. Evidencia y entrega

Evidencia en `docs/automation/evidence/I-93-evidence.md`; tag esperado `integration/I-93`. La integración a `main` es solo por orden expresa del Owner.

## 11. Criterios de aceptación

- Los seis casos coinciden con la tabla en las cuatro vistas, y cada error de la lista del Freeze, provocado en una copia desechable, da rojo.
- El tubo de control da las diferencias previstas y nunca cuenta como aprobado.
- La página se abre en local y sin conexión, dice de qué versión y de qué datos sale, y no lleva rutas ni nombres personales.
- El visor se compila y se prueba con RackCad en el CI, y queda fuera del producto y del paquete de instalación.

## 12. Condiciones para detenerse

- Una contradicción de clase A, o una duda entre A y B.
- Una diferencia entre el motor y la tabla que no venga de un error de la tabla.
- Que reaparezca una línea repetida en alguno de los seis casos.
- Necesitar un archivo fuera del alcance, un ADR nuevo o una excepción en la comparación.
- Un cambio de `main` que afecte a la geometría de secciones o al trabajo autorizado de ADR-0003.
- No poder publicar en la rama reclamada.

## 13. Hallazgos fuera de alcance

Se anotan en el [Discovery](I-93-discovery.md) y pasan a `docs/ideas-futuras.md`.
