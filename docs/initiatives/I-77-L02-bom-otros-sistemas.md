---
schema: rackcad-initiative/v2
id: I-77-L02
title: BOM calculado — Lote 2, partidas con fórmula en Dinámico, Push Back y Cantiléver (ID23)
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-77
delivery_unit: I-77-L02 (Lote 2; las partidas calculadas del BOM, en Dinámico, Push Back y Cantiléver, con las medidas de cada sistema)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-04, M-05]
branch: feature/i77-l02-bom-otros-sistemas
base_branch: main
priority:
size:
depends_on: [I-77, I-74-L20]
conflicts_with: [feature/i74-l20-cantilever-y-piezas, architecture/bom-calculado, fix/plantilla-cabecera-claro-corto, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia apilada sobre el Lote 20 de I-74, que lleva I-77 y los Lotes 02 a 19; se integra después de ellos; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, ui-editors]
consumes: [I-77 (partidas del BOM del Selectivo), I-74-L15 a I-74-L20 (variables en las puertas de los tres sistemas); consumidos desde su rama]
extends: [Partidas calculadas del BOM (ADR-0063)]
introduces: [Las medidas de Dinámico, de Push Back y de Cantiléver para las partidas]
discovery_ref: docs/initiatives/I-77-L02-bom-otros-sistemas.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-77-L02-bom-otros-sistemas.md §7
decision_refs: [docs/automation/decisions/I-77-L02.md, docs/automation/decisions/I-77.md, docs/adr/0063-partidas-calculadas-del-bom.md]
evidence_ref: docs/initiatives/I-77-L02-bom-otros-sistemas.md §8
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

# I-77-L02 — Partidas calculadas del BOM en Dinámico, Push Back y Cantiléver (ID23) — Lote 2

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-77-L02.md). Forma: [ADR-0063](../adr/0063-partidas-calculadas-del-bom.md) §§7 y 8, que
dejó estos sistemas para «cuando tengan sus métricas».

## 1. Objetivo

La pestaña «Partidas del BOM» del Selectivo, también en Dinámico, Push Back y Cantiléver: piezas del catálogo que el rack no dibuja, con su cantidad
como fórmula. Las mismas reglas, los mismos textos y el mismo renglón en el BOM. Lo único propio de cada sistema son sus medidas.

## 2. Fuera

- La cama, la cabecera y el larguero sueltos: no son un rack y no tienen frentes ni niveles que medir.
- Reglas del proyecto para todos los racks (ADR-0063, P-1), texto libre como pieza (P-2) y condiciones en las fórmulas (ADR-0038).
- El editor clásico, que conserva las partidas y no las muestra (ADR-0052).
- Piezas nuevas en el catálogo.

## 3. Cómo funciona

1. **Medidas.** Dinámico y Push Back: `Frentes`, `FrentesVacios`, `Niveles`, `Postes`, `PlacasBase`, `Largueros`, `LarguerosIntermedios`, `Separadores`,
   `Camas` y `PosicionesTarima`. Cantiléver: `Columnas`, `Claros`, `Caras`, `Niveles`, `Bases`, `Brazos`, `Separadores` y `Tensores`. Lo que es una
   pieza se cuenta en el BOM del propio rack. Definiciones, en las decisiones §2.
2. **Una medida de otro sistema no se admite.** El mensaje dice que el rack no la tiene.
3. **Dónde se guardan.** Una lista en la raíz del documento del rack. Uno sin partidas se escribe igual que antes; una versión anterior las conserva.
4. **En la ventana RackCad**, la pestaña va antes de «Propiedades». Las partidas son parte del borrador: «Modificado», «Descartar», «Actualizar», «Insertar
   en el dibujo…», «Actualizar todo», «Duplicar» y «Volver a abrir».
5. **BOM.** El del rack, el del borrador, el total y los archivos las cuentan y las marcan como calculadas.
6. **Variables.** La que usa una partida no se elimina ni se desvincula, sea del sistema que sea.
7. **Biblioteca.** Se guardan con los nombres de las variables (ADR-0057), y al abrir el diseño se vuelven a escribir con las del dibujo.

## 4. Puntos que toca

`BomItems` (las medidas y el contexto de las fórmulas, que eran del Selectivo), `Persistence` (la lista en el documento del rack), `ProjectVariables` (el
barrido), `VentanaRackCad` (las tres puertas) y el comparador de vistas. En `RackCad.UI`, los tres editores y los caminos de la ventana que ya llevan las
partidas del Selectivo. En el Plugin, las órdenes de las tres puertas, «Actualizar todo» y el BOM de los tres sistemas.

## 5. Coordinación

Se integra después de los Lotes 02 a 20 de I-74 y de I-77, que esperan la validación del Owner.

## 6. Pruebas

Las medidas de cada sistema contra su BOM, en racks simples, con frentes en blanco, con fondos por celda y compuestos; guardado, lectura y reescritura; vistas
con partidas distintas; el BOM con y sin ellas; la variable que no se puede eliminar; la biblioteca; los editores de la ventana. Y que un rack sin partidas
se escribe igual que antes. Suites Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-77-L02-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

**READY FOR OWNER VALIDATION.**

- Candidato: `d7fef8e09b41afd31d6e405ad2c407c46ce230e9`. CI en verde (ejecución 50036128263).
- Pruebas locales: Domain y Application completas, 22 546 bien y ninguna mal; de la interfaz, las de las partidas, 59. La suite de interfaz entera la corre el CI.
- Revisión independiente, en dos pasadas: en las [decisiones](../automation/decisions/I-77-L02.md), §4.
- Smoke de la sesión en AutoCAD: en las decisiones, §5.
- Casos y DLL: en la [guía de validación](../automation/evidence/I-77-L02-ov-guide.md).
- Owner Validation e integración sin autorizar.
