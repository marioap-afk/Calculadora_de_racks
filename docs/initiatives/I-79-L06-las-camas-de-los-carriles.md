---
schema: rackcad-initiative/v2
id: I-79-L06
title: Torres de picking — Lote 6, las camas de los carriles
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L06 (Lote 6; cada carril de la torre es una cama de RackCad, de Dinámico, de Push Back o de célula de picking, y entra al BOM de la torre con sus piezas)
archetype: EXTENSION
materiality: []
branch: feature/i79-l06-las-camas-de-los-carriles
base_branch: feature/i79-l05-la-torre-en-la-ventana
priority:
size:
depends_on: [I-79, I-79-L05]
conflicts_with: []
hot_files: []
coordination_strategy: rama propia apilada sobre la del Lote 5 (punta 81526740b); la cama de RackCad se usa tal como está, sin cambiarla
context_packs: [autocad-plugin]
consumes: [I-79 Lote 5 (READY FOR OWNER VALIDATION, Candidato 8ee9dcec; consumido desde su rama, punta 81526740b)]
extends: [I-79 Lote 4 — la torre guardada (su BOM, D-28)]
introduces: ["las camas de los carriles en el BOM de la torre"]
discovery_ref: docs/initiatives/I-79-torres-de-picking.md §5 y §7
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L06-las-camas-de-los-carriles.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/adr/0073-la-torre-de-picking-como-rack-guardado.md]
evidence_ref: docs/initiatives/I-79-L06-las-camas-de-los-carriles.md §5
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

# I-79 Lote 6 — Las camas de los carriles

Proceso corto (CD-L03-05), por la orden nocturna del Owner ([decisiones](../automation/decisions/I-79.md) §6 y §10). La propuesta de la
iniciativa está en [I-79](I-79-torres-de-picking.md) §1–§7. Este documento es solo el contrato del Lote 6. El formato guardado es el del
Lote 4 ([ADR-0073](../adr/0073-la-torre-de-picking-como-rack-guardado.md)); este lote no lo cambia.

## 1. Qué hace

1. **Cada carril es una cama de RackCad** (D-45): un carril de Dinámico, una cama de Dinámico; uno de Push Back, una de Push Back; una
   célula de picking, una de Push Back sin pendiente. Sale del carril, del fondo por posición y del rodillo de siempre; no se guarda nada.
2. **Su largo** (D-46): el Dinámico, el carril menos 4"; el Push Back y la célula, el carril entero.
3. **Sus frenos** (D-47): solo en el Dinámico, uno menos que sus posiciones con fondos de 40" a 60" enteros y hasta 20 posiciones; con
   fracciones o carriles muy largos la cama puede poner uno menos, nunca más.
4. **El BOM de la torre** (D-50, D-52): después de la línea de cabeceras, un componente por cada clase de cama, con su tipo como categoría,
   cuántas hay (frentes × carriles) y las piezas de una cama (riel, tope, rodillos y frenos). La célula es su propia clase (D-48).

## 2. Fuera

- Dibujar las camas en el corte, con sus bloques y su pendiente; la pendiente misma; el carton flow (D-51).
- El rodillo por capacidad y el paso por carril: la torre no guarda el peso de la carga (D-49).
- Aberturas, seguridad, accesos y cotización: Lotes 7 a 10.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Application | `Systems/PickTower/PickTowerBeds.cs`: la cama de cada carril y sus componentes del BOM; `Systems/PickTower/PickTowerSaved.cs`: el BOM de la torre agrega las camas |
| Plugin | `KindHandlers/PickTowerKindHandler.cs`: el BOM de la torre recibe el catálogo |
| Pruebas | Core: las camas del ejemplo, la cama de RackCad que usa cada una, los largos, los frenos N−1, las piezas, el BOM y sus textos |

## 4. Pruebas y validación

- **Core**: las camas, sus piezas y el BOM de la torre; suite Core completa en local.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta, en la página «BOM» de la ventana.

## 5. Resultado

**READY FOR OWNER VALIDATION.** La Owner Validation y la integración en main son del Owner.

- **Candidato:** `2aa6cdd13a74ce2db1d34f4fffcacb74b272cede`, el código tras la revisión independiente y la prueba de sensibilidad.
- **DLL Debug:** `D:\i79-l06-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256
  `36A26E7242AE53E782412A1A291EF6C571A68E16CC051A3B66A1BE3BF15B0866`. Está en un worktree separado, detached en el Candidato, y ya trae los
  Lotes 1 a 5. No trae la rama de mezzanines.
- **Guía:** [I-79-L06-ov-guide.md](../automation/evidence/I-79-L06-ov-guide.md), cinco casos: cuatro en un dibujo nuevo y uno en una copia de
  un dibujo del Owner. Trae una pregunta para el Owner: si una cama real lleva uno o dos rieles (D-49).
- **Decisiones:** D-45 a D-51 ([decisiones](../automation/decisions/I-79.md) §10) y D-52 (lo que encontró la revisión), aceptadas por
  delegación con la orden nocturna del Owner.

| Prueba | Resultado |
|---|---|
| Core de la torre (`PickTower`) | 193 correctas: las 176 del Lote 5, ajustadas, y 17 de `PickTowerBedsTests` y de la fuente del manejador |
| Core completa (`Category!=Legacy`) sobre el Candidato, en local | 23009 correctas, 0 fallos, 403 omitidas |
| CI del Candidato (ejecución 50293675085) | Correcta en los 4 trabajos |
| Sensibilidad | 11 de 11 errores puestos a propósito detectados: el claro de 4", el margen del freno, la célula como Dinámico, la clase sin posiciones, una sola categoría, la cantidad sin carriles, el corte sin revisar, el carril derecho perdido, el BOM sin camas, el manejador sin catálogo y el texto de las posiciones |
| Revisión independiente | Sin daño a dibujos: 1 mayor (los frenos N−1 no son exactos fuera del rango usual) y 2 menores (el total del dibujo juntaba una célula con un Push Back y nombraba con los niveles de una torre las camas de otra; la duda del riel); corregidos o explicados (D-52) |

La primera CI del código (50291054430) falló en la guarda de carpetas: el archivo de pruebas nuevo usaba otro namespace. Se corrigió con la
revisión.

**Fuera de este lote** (D-51): dibujar las camas en la lateral, con sus bloques y su pendiente, y el carton flow. El rodillo por capacidad
queda pendiente (D-49).

**Sin prueba de humo en AutoCAD.** El BOM de la torre se ve en la página «BOM» de la ventana; la pantalla se comparte con otras dos sesiones.
La Owner Validation es la primera vez que las camas de la torre se ven en AutoCAD.
