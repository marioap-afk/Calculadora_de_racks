---
schema: rackcad-initiative/v2
id: I-79-L14
title: Torres de picking — Lote 14, el BOM de la torre por partes
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L14 (Lote 14; cada pieza del BOM de la torre con su parte, el filtro «Parte» de la página del BOM y la parte en sus archivos)
archetype: EXTENSION
materiality: [ui]
branch: feature/i79-l14-bom-por-partes
base_branch: feature/i79-l13-largueros-redondos-y-dinamico
priority:
size:
depends_on: [I-79, I-79-L13]
conflicts_with: []
hot_files: [src/RackCad.Application/Bom/BillOfMaterials.cs, src/RackCad.Application/Bom/ConsolidatedBom.cs, src/RackCad.UI/VentanaRackCad/RackBomPageViewModel.cs]
coordination_strategy: rama propia sobre la punta del Lote 13; lo compartido del BOM solo gana campos y columnas que aparecen con una torre, y sin torres queda igual
context_packs: [autocad-plugin]
consumes: [I-79-L13 (los largueros de troquel redondo y el dinámico de lado a lado)]
extends: [I-79 Lote 13 — los largueros de troquel redondo del Owner y el dinámico de lado a lado]
introduces: ["la parte de cada componente del BOM (BomComponent.Part, BomParts)", "el filtro «Parte» de la página del BOM", "la columna «Parte» y la hoja «Por parte» de los archivos del BOM"]
discovery_ref: docs/automation/decisions/I-79.md §18
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L14-bom-por-partes.md §4
decision_refs: [docs/automation/decisions/I-79.md]
evidence_ref: docs/initiatives/I-79-L14-bom-por-partes.md §5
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

# I-79 Lote 14 — El BOM de la torre por partes

Proceso corto (CD-L03-05). El Owner contestó la pregunta del Lote 13 (D-144) con «Hazlo como recomiendes» y dijo para qué: «poder filtrar para saber cuantas
piezas ocupa el pushback, cuantas el dinámico y así, es para poder presentar al cliente un mejor desglose» ([decisiones](../automation/decisions/I-79.md) §18,
con sus palabras). No hay cambio de arquitectura: el BOM de la torre ya contaba aparte la estructura, las camas, los pisos y la seguridad.

## 1. Qué hace

| Qué pidió el Owner | Cómo queda |
|---|---|
| «Estructura, Pushback de x fondo, Dinámico de X de fondo, etc», «lo que es cabeceras y separadores es estructura», «también paso de gato» | Cada componente del BOM de la torre dice su parte: Estructura, Push Back de N de fondo, Dinámico de N de fondo, Paso de gato y Seguridad (D-147 a D-149, D-153) |
| «poder filtrar para saber cuantas piezas ocupa el pushback, cuantas el dinámico» | La página del BOM filtra por parte, en el BOM de la torre y en el total del dibujo (D-151) |
| «para poder presentar al cliente un mejor desglose» | El Excel trae la columna «Parte», la hoja «Por parte» y el filtro «Parte» en «Resumen»; el CSV, la columna (D-152) |

## 2. Fuera

- **Dividir también los otros sistemas** (un Push Back o un Dinámico suelto en estructura y camas): en el total, cada uno es una parte, su sistema.
- **Las ventanas clásicas** (`RACKBOMTOTAL` sin la ventana de RackCad): exportan los mismos archivos, pero no tienen el filtro.
- **El mezzanine**: es de su sesión; su BOM no tiene partes.
- Lo que el Lote 13 dejó fuera sigue fuera.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Application | `Bom/BillOfMaterials.cs` (la parte de un componente y el BOM de una parte), `Bom/BomParts.cs` (los nombres), `Bom/ConsolidatedBom.cs` (las partes del dibujo y su total), los cuatro exportadores de `Bom/`, `BomItems/RackBomItems.cs` (una partida calculada conserva su parte), `Systems/PickTower/PickTowerBom.cs` |
| UI | `VentanaRackCad/RackBomPageViewModel.cs` y `RackBomPageView.xaml`: los dos cuadros «Parte» y el título de cada parte |
| Pruebas | Core: las partes de la torre, el total de una parte, el Excel y el CSV, la partida calculada; UI: la página del BOM con una torre |
| Documentación | [decisiones](../automation/decisions/I-79.md) §18 |

El esquema guardado sigue en 2.0, sin datos nuevos: la parte se calcula al contar.

## 4. Pruebas y validación

- **Core y UI**: las del BOM y de la torre, en local; las dos suites completas en la CI.
- **Dibujo real**: AutoCAD en modo consola, con una copia de la biblioteca de bloques del Owner: el BOM de las dos torres y el Excel del dibujo.
- **Owner Validation**: con el DLL Debug del Candidato y una guía que reemplaza la del Lote 13.

## 5. Resultado

**EN CURSO.**
