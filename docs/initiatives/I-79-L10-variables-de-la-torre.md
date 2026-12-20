---
schema: rackcad-initiative/v2
id: I-79-L10
title: Torres de picking — Lote 10, las variables de la torre con el cambio de variables de main
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L10 (Lote 10; un solo tipo de número con unidades en la torre, y variables en sus elementos de seguridad)
archetype: EXTENSION
materiality: [persistence, ui]
branch: feature/i79-l10-variables-de-la-torre
base_branch: feature/i79-l09-seguridad-y-pestanas-de-la-torre
priority:
size:
depends_on: [I-79, I-79-L09, I-74-L25, I-74-L26]
conflicts_with: []
hot_files: [src/RackCad.Application/ProjectVariables/SelectivePlace.cs, src/RackCad.Application/ProjectVariables/LinkedRackDesign.cs, src/RackCad.Application/VentanaRackCad/DrawingTemplatesRules.cs, src/RackCad.Application/VentanaRackCad/RackCadRackDoor.cs]
coordination_strategy: rama propia apilada sobre la del Lote 9, con main f765cdad unido por merge --no-ff; en las piezas compartidas solo cambia lo de la torre
context_packs: [autocad-plugin]
consumes: [I-79-L09 (la seguridad de la torre), I-74-L26 (un solo tipo de número, con unidades), I-74-L25 (el peralte propio de una plantilla), I-74-L16 (los campos de seguridad con variable del Dinámico)]
extends: [I-79 Lote 9 — las pestañas y los elementos de seguridad]
introduces: ["variables en los elementos de seguridad de la torre", "unidades entre corchetes en las casillas de la torre"]
discovery_ref: docs/automation/decisions/I-79.md §14
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L10-variables-de-la-torre.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/adr/0081-seguridad-y-pestanas-de-la-torre-de-picking.md, docs/adr/0080-un-solo-tipo-de-numero-y-unidades-entre-corchetes.md]
evidence_ref: docs/initiatives/I-79-L10-variables-de-la-torre.md §5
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

# I-79 Lote 10 — Las variables de la torre

Proceso corto (CD-L03-05). El Owner pidió, el 2026-12-19, esperar a que se integrara el cambio de variables de la otra iniciativa y corregir después
las de la torre ([decisiones](../automation/decisions/I-79.md) §14, con sus palabras). Ese cambio son los Lotes 25 y 26 de I-74, que están en main desde
`f765cdad`. No hay ADR nuevo: se aplican [ADR-0080](../adr/0080-un-solo-tipo-de-numero-y-unidades-entre-corchetes.md) y
[ADR-0078](../adr/0078-peralte-de-los-postes-en-la-plantilla-de-cabecera.md), y [ADR-0081](../adr/0081-seguridad-y-pestanas-de-la-torre-de-picking.md)
lleva la nota de los campos de seguridad.

## 1. Qué hace

| Qué cambió en main, o qué faltaba | Cómo queda la torre |
|---|---|
| Un solo tipo de variable, «Número» (Lote 26) | Cada medida y cada cantidad de la torre ofrece todas las variables de número. Una medida la toma en pulgadas; una cantidad, sin unidad y entera |
| Unidades entre corchetes: `[mm]`, `[cm]`, `[m]`, `[in]` y `[ft]` (Lote 26) | Toda casilla de medida de la torre acepta `3[m]` y lo escribe en pulgadas, también las que no toman variable, como las de «Avanzado». Una cantidad con unidad se rechaza, con el mismo texto que en los demás editores |
| La plantilla de cabecera puede traer el peralte de sus postes (Lote 25) | La torre lo usa completo: en las cabeceras del piso, en las que van sobre un túnel, en la separación de las líneas de postes y en las camas |
| Los elementos de seguridad no aceptaban variables (D-91 del Lote 9) | Aceptan las mismas trece que en el Dinámico: variantes, lados, medidas del desviador, defensa de cada poste y lado, desviador de cada poste y nivel, y guía de entrada de cada celda |

«Variables» cambia también la seguridad de las torres del dibujo, en la misma operación que los demás racks.

## 2. Fuera

- **Nombres propios de la torre en la página «Variables»**: la lista de una variable de lado es la misma para todos los racks, así que allí «Izquierda o
  salida» es el lado A, y «Derecha, entrada o posterior», el B. En la página de la torre se lee «Lado A» y «Lado B».
- **Dibujar las vigas de los túneles**: siguen para después, como pidió el Owner.
- Accesos, cotización y la biblioteca de diseños de la torre.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Application | `ProjectVariables/PickTowerSafetyProperties.cs` (nuevo: los trece campos) y las tablas de la torre; `SelectivePlace`: el lugar de un poste y su nivel; las puertas y las plantillas, que ahora reciben el catálogo para una torre con seguridad vinculada; `Systems/PickTower/`: el peralte propio y las reglas de la guía y del protector |
| UI | `VentanaRackCad/`: la página de la torre y sus casillas |
| Plugin | Abrir, escribir y resolver una torre reciben el catálogo |
| Pruebas | Core: los campos, sus lugares, sus rechazos, el peralte; UI: cada familia, la guía, las unidades y una torre del dibujo |

El dato guardado no cambia de forma: un vínculo más en la lista que la torre ya tenía, con el mismo esquema 2.0.

## 4. Pruebas y validación

- **Core y UI**: las de la torre y las de la seguridad de los demás sistemas, en local; las dos suites completas en la CI.
- **Dibujo real**: AutoCAD en modo consola, con la biblioteca de bloques de verdad.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta.

## 5. Resultado

En curso.
