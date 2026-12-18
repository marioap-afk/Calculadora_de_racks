---
schema: rackcad-initiative/v2
id: I-79-L03
title: Torres de picking — Lote 3, la estructura en la lateral
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L03 (Lote 3; la lateral de la torre dibuja su estructura —cabeceras para pickeo, separadores, poste de orilla del túnel, viga del túnel y cabeceras sobre la viga— con bloques provisionales con nombre, y una vista nueva cuenta las piezas)
archetype: EXTENSION
materiality: []
branch: feature/i79-l03-la-estructura
base_branch: feature/i79-l02-vistas-a-lo-largo
priority:
size:
depends_on: [I-79, I-79-L02]
conflicts_with: []
hot_files: [src/RackCad.Application/Systems/PickTower/PickTowerSchematic.cs, src/RackCad.Plugin/Drawing/PickTower/PickTowerMaterializer.cs, src/RackCad.UI/VentanaRackCad/PickTowerPageViewModel.cs]
coordination_strategy: rama propia apilada sobre la del Lote 2 (punta e0528dfd); solo archivos PickTower de I-79; nada se guarda
context_packs: [ui-editors, autocad-plugin]
consumes: [I-79 Lote 2 (READY FOR OWNER VALIDATION, Candidato 19f48a08; consumido desde su rama, punta e0528dfd)]
extends: [I-79 Lote 2 — las vistas de la torre]
introduces: ["Estructura de la torre en la lateral", "Bloques provisionales de la torre", "Piezas de la estructura por línea de cabeceras", "Fondo de cabecera y de cabecera sobre viga"]
discovery_ref: docs/initiatives/I-79-torres-de-picking.md §2 y §6
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L03-la-estructura.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/automation/decisions/I-74-L15.md]
evidence_ref: docs/initiatives/I-79-L03-la-estructura.md §5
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

# I-79 Lote 3 — La estructura en la lateral

Proceso corto (CD-L03-05), por la orden nocturna del Owner ([decisiones](../automation/decisions/I-79.md) §6 y §7). La propuesta de la
iniciativa está en [I-79](I-79-torres-de-picking.md) §1–§7; este documento es solo el contrato del Lote 3.

## 1. Qué hace

1. En la página «Torre de picking», dos campos nuevos: **fondo de cabecera** (50" por omisión) y **fondo de cabecera sobre viga** (42").
2. La **lateral** dibuja la estructura de una línea de cabeceras, como en los planos revisados, en lugar de los postes genéricos del Lote 1:
   - en cada bloque, desde su cara exterior hacia el túnel: **cabeceras para pickeo** con un **separador** después de cada una, y un **poste de
     orilla** en el borde del túnel;
   - sobre el túnel, la **viga del túnel** de orilla a orilla y, encima, **cabeceras sobre viga** con un separador antes, entre y después de
     ellas;
   - un separador a la altura de cada nivel que lo cruza: en los bloques, todos los niveles; sobre el túnel, los que van arriba de la viga;
   - cuántas cabeceras caben se elige para que el separador quede lo más cerca posible del de los planos (47" en los bloques, 39" sobre el
     túnel), nunca menor de 12".
3. Cada pieza es un **bloque con nombre** (`TORRE_CABECERA_PARA_PICKEO_50_X_305_LATERAL`, …), con la medida en el nombre. Si el dibujo o la
   biblioteca de bloques ya tienen un bloque con ese nombre, AutoCAD usa ese; si no, RackCad lo crea con una **geometría provisional**. Nunca
   redefine un bloque que ya existe. La lista para el Owner está en
   [I-79-bloques-provisionales.md](../automation/evidence/I-79-bloques-provisionales.md).
4. Una vista nueva en «Vistas a insertar»: **«Piezas de la estructura»**, una tabla con la pieza, su medida, cuántas van por línea de cabeceras,
   las líneas (una más que los frentes) y el total. Sin pesos ni precios.

**Reglas nuevas:**
- los dos fondos de cabecera son mayores que 0 y como máximo 20000";
- aviso (no error) cuando en un bloque no cabe ni una cabecera con su poste y un separador de 12", o cuando sobre el túnel no cabe ninguna
  cabecera y hay niveles arriba de la viga: esa parte se dibuja sin cabeceras.

## 2. Fuera

- Nada se guarda, como en los Lotes 1 y 2. La torre como sistema guardado va en el Lote 4.
- La viga del túnel **como perfil del catálogo** (I-36): el dibujo solo necesita su peralte, que ya da el corte; el perfil importa para el peso y
  el BOM y va con la torre guardada (decisión D-19).
- Las cabeceras reales de RackCad (cabecera estructural de I-72, con sus placas y celosía): cuando la torre sea un rack (Lotes 4 y 5). Hasta
  entonces, bloques provisionales.
- Alturas de catálogo: las cabeceras miden lo que los postes del Lote 1.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Domain | `Systems/PickTower/PickTowerSection.cs`: los dos fondos de cabecera |
| Application | `Systems/PickTower/`: la estructura y sus piezas, los bloques provisionales, la lateral, la tabla de piezas, las reglas y la hoja |
| UI | `VentanaRackCad/PickTowerPage*`: los dos campos, la casilla y la vista previa de los bloques |
| Plugin | `Drawing/PickTower/PickTowerMaterializer.cs`: los bloques de las piezas, de la biblioteca o provisionales, dentro de la lateral |
| Pruebas | Core: estructura, nombres, geometría provisional, tabla, reglas y fuentes del Plugin; UI: la página |

**Coordinación.** Solo archivos de I-79. Ninguna otra rama los toca.

## 4. Pruebas y validación

- **Core**: la estructura de una línea (cuántas cabeceras, separadores y su largo, poste, viga, cabeceras sobre viga), los nombres de los
  bloques, la geometría provisional, la tabla de piezas, las reglas y avisos nuevos, y que el Plugin nunca redefine un bloque; suite Core
  completa en local.
- **UI**: los campos, la casilla y la vista previa; suite UI completa en el CI.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta.

## 5. Resultado

Pendiente.
