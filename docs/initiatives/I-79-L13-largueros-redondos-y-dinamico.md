---
schema: rackcad-initiative/v2
id: I-79-L13
title: Torres de picking — Lote 13, los largueros de troquel redondo del Owner y el dinámico de lado a lado
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L13 (Lote 13; las filas de los tres largueros de troquel redondo del Owner en el catálogo y «Cama corrida» como «Dinámico de lado a lado»)
archetype: EXTENSION
materiality: [ui]
branch: feature/i79-l13-largueros-redondos-y-dinamico
base_branch: feature/i79-l12-entrepanos-del-piso
priority:
size:
depends_on: [I-79, I-79-L12]
conflicts_with: []
hot_files: [assets/catalogs/secciones.csv, assets/catalogs/blocks.csv, assets/catalogs/connection-layout.csv]
coordination_strategy: rama propia sobre la punta del Lote 12; las filas del catálogo se agregan al final, sin cambiar las que ya estaban
context_packs: [autocad-plugin]
consumes: [I-79-L12 (los entrepaños del piso de los pasillos), las tablas que llenó el Owner en D:\Bloques RackCad\Largueros de troquel redondo]
extends: [I-79 Lote 12 — los entrepaños del piso de los pasillos]
introduces: ["los largueros escalón con ángulo, escalón invertido calibre 14 y escalón invertido con ángulo de troquel redondo en el catálogo"]
discovery_ref: docs/automation/decisions/I-79.md §17
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L13-largueros-redondos-y-dinamico.md §4
decision_refs: [docs/automation/decisions/I-79.md]
evidence_ref: docs/initiatives/I-79-L13-largueros-redondos-y-dinamico.md §5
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

# I-79 Lote 13 — Los largueros de troquel redondo del Owner y el dinámico de lado a lado

Proceso corto (CD-L03-05). El Owner subió sus piezas y pidió dos cosas más ([decisiones](../automation/decisions/I-79.md) §17, con sus palabras). No hay cambio
de arquitectura: el programa ya elegía el larguero con ángulo por el troquel del poste ([ADR-0082](../adr/0082-el-troquel-del-poste-elige-el-larguero-de-los-pisos-de-pasillo.md)).

## 1. Qué hace

| Qué pidió el Owner | Cómo queda |
|---|---|
| «En esas partes también van entrepaños, ahí es donde va el larguero con ángulo, ya subí las piezas» | Las filas de sus tres largueros de troquel redondo entran al catálogo del programa tal como las llenó (D-142). En una torre de troquel redondo, «Automático» pone el escalón con ángulo en los postes de en medio, los entrepaños van en todos los claros y el aviso de los claros sin entrepaños ya no sale |
| «La cama corrida no es una cama corrida, es un dinámico» | Se llama «Dinámico de lado a lado» en todo lo que se lee de la torre (D-143). Lo guardado no cambia |
| Dividir el BOM en Estructura, Push Back de N de fondo, Dinámico de N de fondo… | **No se hizo**: se le pregunta al Owner cómo verlo (D-144) |

## 2. Fuera

- **El BOM dividido en partes**, hasta que el Owner diga cómo lo quiere ver.
- **El poste omega y el tubo de troquel redondo**: todavía no tienen bloque.
- Lo que el Lote 12 dejó fuera sigue fuera: las camas con el troquel del poste, la regla del troquel en los demás racks, las vigas de los túneles y RACKRENOMBRAR
  para la torre.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Catálogo | `assets/catalogs/secciones.csv` (3 filas), `blocks.csv` (9) y `connection-layout.csv` (25), al final |
| Application | `Systems/PickTower/PickTowerViews.cs` y `PickTowerRules.cs` (textos); `ProjectVariables/PickTowerLinkedProperties.cs` (el nombre de una variable); `BomItems/RackItemMetrics.cs` (la ayuda de «Camas») |
| UI | `VentanaRackCad/`: la opción, la leyenda, el texto de la celda, «Sentido de lado a lado» y los textos de la guía de entrada |
| Pruebas | Core: la torre con los largueros del Owner, la torre sin el de ángulo en una copia del catálogo, los censos del catálogo y los textos; UI: la página |
| Documentación | [decisiones](../automation/decisions/I-79.md) §17, la [guía de las piezas de troquel redondo](../guias/piezas-troquel-redondo.md) |

El esquema guardado sigue en 2.0, sin datos nuevos.

## 4. Pruebas y validación

- **Core y UI**: las de la torre, en local; las dos suites completas en la CI.
- **Dibujo real**: AutoCAD en modo consola, con una copia de la biblioteca de bloques del Owner, que ya tiene sus nueve bloques.
- **Owner Validation**: con el DLL Debug del Candidato y una guía que reemplaza la del Lote 12.

## 5. Resultado

**EN CURSO.**
