---
schema: rackcad-initiative/v2
id: I-77-L03
title: BOM calculado — Lote 3, la partida personalizada (una descripción libre en vez de una pieza del catálogo)
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-77
delivery_unit: I-77-L03 (Lote 3; una partida del BOM puede ser una pieza que no está en el catálogo, con su descripción y su fórmula)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-04, M-05]
branch: feature/i77-l03-partida-personalizada
base_branch: main
priority:
size:
depends_on: [I-77, I-77-L02, I-74-L23]
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia apilada sobre la del Lote 23 de I-74, que lleva I-77, I-77-L02 y los Lotes 02 a 23; se integra después de ellos; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, ui-editors]
consumes: [I-77 e I-77-L02 (partidas del BOM de los cuatro sistemas); consumidos desde su rama]
extends: [Partidas calculadas del BOM (ADR-0063)]
introduces: [La partida personalizada (ADR-0069)]
discovery_ref: docs/initiatives/I-77-L03-partida-personalizada.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-77-L03-partida-personalizada.md §7
decision_refs: [docs/automation/decisions/I-77-L03.md, docs/adr/0069-partida-personalizada-del-bom.md, docs/adr/0063-partidas-calculadas-del-bom.md]
evidence_ref: docs/initiatives/I-77-L03-partida-personalizada.md §8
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

# I-77-L03 — La partida personalizada del BOM (ID23) — Lote 3

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-77-L03.md). Forma: [ADR-0069](../adr/0069-partida-personalizada-del-bom.md).

## 1. Objetivo

Que una partida del BOM pueda ser una pieza que no está en el catálogo: una descripción escrita a mano y su cantidad como fórmula, por ejemplo un elemento
de seguridad especial, uno por frente.

## 2. Fuera

- Precio, peso, unidad o una categoría elegible para la pieza personalizada.
- La cama, la cabecera y el larguero sueltos, que no tienen partidas (I-77-L02).
- El editor clásico, que conserva las partidas y no las muestra (ADR-0052).

## 3. Cómo funciona

1. **En la pestaña «Partidas del BOM»** de Selectivo, Dinámico, Push Back y Cantiléver, la lista «Pieza» empieza con «Personalizada · escribe la
   descripción…». Al elegirla aparece debajo el campo «Descripción».
2. **La descripción** no puede quedar vacía; nada más se comprueba. Hasta 250 caracteres.
3. **La cantidad** es una fórmula, como en cualquier partida; la longitud, opcional.
4. **En el BOM** del rack, el total y los archivos: categoría «Personalizada», perfil = la descripción en mayúsculas, descripción = la escrita, marcada como
   calculada. La misma descripción en varias partidas o racks es un renglón.
5. **Se guarda** en un campo nuevo de la partida; las del catálogo se guardan como antes. Viaja al copiar, duplicar y a la biblioteca.
6. **La página «Variables»** nombra la partida por su descripción.

## 4. Puntos que toca

`BomItems` (el documento de la partida, su lectura, su renglón del BOM y sus mensajes) y, en `RackCad.UI`, la pestaña «Partidas del BOM», que es la misma en
los cuatro sistemas.

## 5. Coordinación

Se integra después de I-77, I-77-L02 y los Lotes 02 a 23 de I-74, que esperan la validación del Owner.

## 6. Pruebas

La partida personalizada en el BOM del rack y en el total (junta las iguales, separa las distintas, no se junta con una del catálogo); la descripción vacía;
guardar, leer y reescribir; que una partida del catálogo se guarda igual que antes; la biblioteca; la pestaña de la ventana. Suites Core y UI, y CI en Release.

## 7. Validación del Owner

Un caso nuevo en la guía única de lo pendiente. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

**READY FOR OWNER VALIDATION.**

- Candidato: `c5fd9b028eeb538019cb4b6305360fc827b72d88`. CI en verde (ejecución 50205474065), con la suite de interfaz entera.
- Pruebas locales: la suite principal sin las Legacy, 22 773 bien y ninguna mal; de la interfaz, las de las partidas, 62.
- Revisión independiente, una pasada: en las [decisiones](../automation/decisions/I-77-L03.md), §4.
- Smoke de la sesión en AutoCAD: no hecho, a la espera de la computadora libre.
- Caso 35 de la guía única de lo pendiente, con el DLL de la copia combinada local `acdd42251`.
- Owner Validation: hecha por el Owner el 2026-12-17 con el DLL de la copia combinada `acdd42251`: «Ya lo probé, funciona bien» (decisiones §6).
- Integración sin autorizar; va después de los lotes sobre los que está apilada.
