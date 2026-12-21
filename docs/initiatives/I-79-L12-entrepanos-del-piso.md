---
schema: rackcad-initiative/v2
id: I-79-L12
title: Torres de picking — Lote 12, los entrepaños del piso de los pasillos
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L12 (Lote 12; el piso de los pasillos sobre los entrepaños del mezzanine, con main mezclado)
archetype: EXTENSION
materiality: [ui]
branch: feature/i79-l12-entrepanos-del-piso
base_branch: feature/i79-l11-alturas-y-pisos-de-pasillo
priority:
size:
depends_on: [I-79, I-79-L11, I-78-L05]
conflicts_with: []
hot_files: [src/RackCad.Application/Systems/PickTower/PickTowerFloorPlan.cs]
coordination_strategy: rama propia sobre la punta del Lote 11, con main mezclado (merge --no-ff); del mezzanine se usa lo que ya está en main, sin cambiarlo
context_packs: [autocad-plugin]
consumes: [I-79-L11 (los pisos de los pasillos), I-78-L05 (los entrepaños y sus puntos, en main)]
extends: [I-79 Lote 11 — los pisos de los pasillos]
introduces: ["los entrepaños en el piso de los pasillos de una torre"]
discovery_ref: docs/automation/decisions/I-79.md §16
freeze_ref:
freeze_delta_ref:
amendment_refs: [docs/adr/0082-el-troquel-del-poste-elige-el-larguero-de-los-pisos-de-pasillo.md]
ov_assignment_ref: docs/initiatives/I-79-L12-entrepanos-del-piso.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/adr/0082-el-troquel-del-poste-elige-el-larguero-de-los-pisos-de-pasillo.md]
evidence_ref: docs/initiatives/I-79-L12-entrepanos-del-piso.md §5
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

# I-79 Lote 12 — Los entrepaños del piso de los pasillos

Proceso corto (CD-L03-05). El Owner pidió esperar a que el mezzanine estuviera en main, traer su lógica y dejarle lista una carpeta con las tablas de los CSV para
los largueros de troquel redondo ([decisiones](../automation/decisions/I-79.md) §16, con sus palabras). El cambio de arquitectura es una enmienda de
[ADR-0082](../adr/0082-el-troquel-del-poste-elige-el-larguero-de-los-pisos-de-pasillo.md).

## 1. Qué hace

| Qué pidió el Owner | Cómo queda |
|---|---|
| Traer la lógica del mezzanine cuando esté en main | La rama trae main (`659ca8e61`) con una mezcla. El piso de cada pasillo se apoya en los **entrepaños** del mezzanine, colgados de los apoyos de los largueros, en lugar de cargadores dibujados con líneas. La cubierta va sobre ellos. «Rack», «Pisos en los pasillos», dice «Entrepaños por frente» |
| La carpeta con las tablas de los CSV | `D:\Bloques RackCad\Largueros de troquel redondo`, fuera del repositorio: su LEEME y copias de `secciones.csv`, `blocks.csv` y `connection-layout.csv` con las filas de los tres largueros de troquel redondo, con los nombres que el Owner dio a sus bloques (D-140). Cada punto que mide su bloque dice RELLENAR; lo calculado va en el LEEME, para comparar |

Las vistas, el BOM, la tabla de estructura y «Actualizar» ya conocen los entrepaños. Una torre guardada antes abre con el mismo número, que ahora es de entrepaños.

## 2. Fuera

- **Los bloques del poste omega y de los largueros de troquel redondo**: los anexa el Owner. Mientras no esté el escalón con ángulo de troquel redondo, sobre los
  claros de una torre de troquel redondo no van entrepaños, y la página lo dice (D-135).
- **Subir al programa las filas de la carpeta**: cuando el Owner las llene, con sus bloques revisados en una copia de la biblioteca.
- **RACKRENOMBRAR para la torre**: la orden la rechaza con el camino, igual que al mezzanine (D-138).
- Lo que el Lote 11 dejó fuera sigue fuera: las camas con el troquel del poste, la regla del troquel en los demás racks y las vigas de los túneles.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Application | `Systems/PickTower/PickTowerFloorPlan.cs`: los entrepaños, sus avisos, sus vistas y su BOM; `PickTowerViews.cs`, `PickTowerRules.cs`; las propiedades con variable de la torre (solo el nombre); de la mezcla, `Renaming/RackDesignName.cs` y `RackRenameReading.cs` |
| Domain | `Systems/PickTower/PickTowerRack.cs` (solo la documentación de `Joists`) |
| UI | `VentanaRackCad/`: el nombre de la casilla, su ayuda y la vista previa de los entrepaños |
| Plugin | `PickTowerMaterializer`: ya no hay capa de cargadores |
| Pruebas | Core: los entrepaños, los avisos, el catálogo sin la pieza y con el escalón con ángulo de troquel redondo, y los censos de la mezcla; UI: la página |

El esquema guardado sigue en 2.0, sin datos nuevos.

## 4. Pruebas y validación

- **Core y UI**: las de la torre, en local; las dos suites completas en la CI.
- **Dibujo real**: AutoCAD en modo consola, con la biblioteca de bloques de verdad.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta.

## 5. Resultado

Pendiente.
