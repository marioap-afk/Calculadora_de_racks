---
schema: rackcad-initiative/v2
id: I-79-L16
title: Torres de picking — Lote 16, el acero de los túneles con los marcos rígidos y las vigas de I-88
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L16 (Lote 16; los marcos rígidos, las vigas, los marcos de transferencia y los separadores de marco de los túneles de la torre, hechos por los motores de I-88, en sus vistas y en su BOM, con la pestaña «Túneles»)
archetype: EXTENSION
materiality: [ui]
branch: feature/i79-l16-vigas-columnas-marcos
base_branch: feature/i79-l15-refuerzo-frente-y-seleccion
priority:
size:
depends_on: [I-79, I-79-L15, I-88]
conflicts_with: []
hot_files: [src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.PickTower.cs, src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Templates.cs]
coordination_strategy: rama propia sobre la punta del Lote 15, con main (I-88) ya mezclado; lo compartido de la ventana solo agrega que la torre reciba las plantillas de marcos y vigas que la ventana ya lee, y cualquier otro rack queda igual
context_packs: [autocad-plugin]
consumes: [I-79-L15 (la torre con sus postes derivados reforzados, el largo calculado y las cotas), I-88 (la viga, la columna y el marco rígido, con sus motores, sus vistas, su BOM y sus plantillas)]
extends: [I-79 Lote 15 — los postes derivados reforzados, el largo de larguero, la torre al seleccionarla y las cotas]
introduces: ["el acero de los túneles de la torre (PickTowerRack.Steel, PickTowerSteel, PickTowerCrossSteel)", "el plan del acero (PickTowerSteelPlan) y sus medidas (PickTowerSteelSizes)", "las vistas del acero (PickTowerSteelViews) y sus capas RACKCAD_TORRE_ACERO y RACKCAD_TORRE_ACERO_OCULTAS", "las plantillas de la torre (PickTowerSteelTemplates)", "la pestaña «Túneles» de la página de la torre", "ADR-0088"]
discovery_ref: docs/automation/decisions/I-79.md §20
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L16-vigas-columnas-marcos.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/adr/0088-el-acero-de-los-tuneles-de-la-torre.md]
evidence_ref: docs/initiatives/I-79-L16-vigas-columnas-marcos.md §5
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

# I-79 Lote 16 — El acero de los túneles, con los marcos rígidos y las vigas de I-88

Proceso corto (CD-L03-05). El Owner pidió un módulo de columnas y vigas «que alimente esta sección», y ese módulo es I-88, ya en `main`. Después aprobó
un prototipo de cómo van esas piezas en la torre («Así está bien») y mandó programarlo: «Empieza» ([decisiones](../automation/decisions/I-79.md) §20,
con sus palabras). La decisión de arquitectura está en el [ADR-0088](../adr/0088-el-acero-de-los-tuneles-de-la-torre.md): la torre no tiene un motor de
acero propio; cada pieza la hace el motor de I-88 con una plantilla del dibujo, y la torre solo decide dónde va.

## 1. Qué hace

| Qué pidió el Owner | Cómo queda |
|---|---|
| «con ambos… en el caso del marco rígido, se mete en el túnel el marco rígido» | En «Túneles», el túnel central se carga con **marcos rígidos dentro del túnel** o con **una viga sobre los postes de orilla** (D-173) |
| «En la unión entre el transversal y el longitudinal, se usa un marco de transferencia» | Cada túnel transversal lleva un **marco de transferencia** en su fila de orilla; las vigas del central llegan a su alma, y bajan con los postes de encima, o recortadas al ras (D-175, D-176) |
| «normalmente se usan 3, esto debe de ser paramétrico» · «A partes iguales» · «una placa soldada en la viga de separador» | **Separadores de marco** entre cada dos marcos, a partes iguales, al centro, con su placa soldada y los barrenos en el alma de los marcos; 3 por omisión, de 0 a 20, en el central y en cada transversal (D-178) |
| «está bien que sea más baja si así lo elijo, con un aviso. Arregla las alturas» | El **alto de las vigas de los túneles se calcula** del acero; el marco de transferencia puede quedar **más bajo, con aviso** (D-174) |
| «las vigas deben de tener atiesadores donde caen los postes» | Un **atiesador bajo cada poste**, en cada viga que lo recibe (D-179) |
| «El ancho sí sale de los frentes» | El ancho del túnel sigue siendo el de «Rack»; con marcos, también se puede medir **libre entre las columnas** (D-173) |
| «Pero todo eso debe de ser paramétrico, por eso es el motor de vigas» | Las piezas son **plantillas del dibujo** de «Marco rígido» y «Viga»; la torre guarda su copia (D-171) |
| «Sí se cambia la plantilla, al actualizar» | **«Insertar» y «Actualizar» toman la plantilla como la tiene el dibujo**; mientras tanto la pestaña dice cuál cambió (D-172) |
| «En el bom debe de venir como marco rígido, en estructura» | Cada marco es un **«Marco rígido» en «Estructura»**; los separadores, «Separador de marco»; una viga sola, «Viga» (D-181) |

El acero se dibuja en los cortes, en las caras y en la planta del piso, con lo de detrás oculto, en sus capas `RACKCAD_TORRE_ACERO` y
`RACKCAD_TORRE_ACERO_OCULTAS` (D-180). La pestaña «Túneles» va después de «Avanzado» (D-182).

Una torre guardada antes abre y dibuja como estaba: su acero está apagado hasta que se le pida (D-170).

## 2. Fuera

- **Las variables de los campos del acero** (D-183): el número de separadores y el ancho libre se escriben.
- **El cálculo de cargas** de los marcos y las vigas, como en I-88.
- **Los bloques del Owner para el acero**: el acero son líneas de la vista, como las páginas de I-88; no hay bloques que anexar.
- **El mezzanine**, que tomará sus vigas de I-88 en su propia sesión.
- Lo que el Lote 15 dejó fuera sigue fuera.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Domain | `Systems/PickTower/PickTowerSteel.cs` (nuevo: el acero, sus opciones y sus plantillas elegidas) y `PickTowerRack.cs` (`Steel`) |
| Application | `Persistence/PickTowerSteelDocument.cs` (nuevo) y `PickTowerDocument.cs`; en `Systems/PickTower`: `PickTowerSteelSizes.cs`, `PickTowerSteelPlan.cs`, `PickTowerSteelViews.cs` y `PickTowerSteelTemplates.cs` (nuevos), `PickTowerLayout.cs` (lo que bajan los postes), `PickTowerPlans.cs`, `PickTowerViews.cs` (las líneas del acero), `PickTowerBom.cs`, `PickTowerRules.cs` y `PickTowerEditing.cs`; `VentanaRackCad/PickTowerDraftEditor.cs` (las medidas del acero, antes de las alturas) |
| Plugin | `Drawing/PickTower/PickTowerMaterializer.cs`: las dos capas del acero y su tipo de línea |
| UI | `VentanaRackCad/PickTowerPageView.xaml` (la pestaña «Túneles»), `PickTowerPageViewModel.Steel.cs` (nuevo), `.Tower.cs`, `.Items.cs` y `PickTowerPageViewModel.cs`, `PickTowerPreviewPainter.cs` (el acero en la vista previa), `RackCadWindowViewModel.PickTower.cs` y `.Templates.cs` (las plantillas de marcos y vigas para la torre) |
| Pruebas | Core: las medidas, el plan, los barrenos y atiesadores, las vistas, el BOM, las reglas, las plantillas, quitar un túnel, el documento y la guarda del plugin. UI: la pestaña, sus listas, las cajas que gobierna y «Insertar» con la plantilla de ahora |
| Documentación | [decisiones](../automation/decisions/I-79.md) §20, el [ADR-0088](../adr/0088-el-acero-de-los-tuneles-de-la-torre.md) y la guía de la Owner Validation |

El esquema guardado sigue en 2.0: el acero es opcional.

## 4. Pruebas y validación

- **Core y UI**: las de la torre, de I-88, de las variables y del BOM, en local; las dos suites completas en la CI.
- **Dibujo real**: AutoCAD en modo consola, con una copia de la biblioteca de bloques del Owner: una torre sin acero comparada pieza por pieza con el DLL
  del Lote 15; una torre con marcos y otra con vigas de orilla y vigas recortadas, con sus capas, su BOM y sus tiempos; y una «Actualización» con una
  plantilla cambiada.
- **Owner Validation**: con el DLL Debug del Candidato y su guía.

## 5. Resultado

Pendiente.
