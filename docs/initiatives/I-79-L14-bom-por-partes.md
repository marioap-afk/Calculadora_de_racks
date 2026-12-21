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

**READY FOR OWNER VALIDATION.** La Owner Validation y la integración en main son del Owner y siguen pendientes. Reemplaza al Lote 13 para esa validación: el
Lote 13 no cambia y su DLL sigue en `D:\i79-l13-ov`.

- **Candidato:** `b859c225aba29d1f14319ca564dd018214f57eb9`, el código tras la revisión independiente, la sensibilidad y la CI.
- **DLL Debug:** `D:\i79-l14-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256
  `E3DB76DAA7F070C69995928250CD97C158B83146782EB1EFA6E9153030FDECFF`. Está en un worktree separado, detached en el Candidato. Los DLL de los Lotes 7 a 13 y
  los del mezzanine no se tocaron.
- **Guía:** [I-79-L14-ov-guide.md](../automation/evidence/I-79-L14-ov-guide.md), veintiocho casos: los veinticinco del Lote 13 y tres nuevos, del 22 al
  24, del BOM por partes; el último, el de tus dibujos de siempre, revisa además que sin torres no aparezca «Parte». Reemplaza a la del Lote 13.
- **Decisiones:** D-147 a D-155 ([decisiones](../automation/decisions/I-79.md) §18), aceptadas por delegación («Hazlo como recomiendes»).

| Prueba | Resultado |
|---|---|
| Core del BOM y de la torre, en local | Correctas: 1,004 de 1,004 (filtro `Bom`, `PickTower`, `Consolidated`, `Xlsx`, `Csv`, `RackItem`) |
| Páginas de la torre, paneles de seguridad y página del BOM, en local | Correctas: 335 de 335, con las 6 pruebas nuevas de la página del BOM con una torre |
| Core completa en local, sin las Legacy | Correcta sobre `2b9245952` y otra vez sobre `52cf4c7a2`: 23,858 correctas, 0 fallos y 403 omitidas. Después solo cambiaron una prueba y las decisiones |
| CI del Candidato (ejecución 50808822151) | Correcta: Core completa, 23,859 correctas, 0 fallos y 403 omitidas; ventanas, en dos partes, 4,269 correctas, 0 fallos y 34 omitidas |
| CI anteriores | Correctas sobre `2b9245952` (50798240137) y `52cf4c7a2` (50802375316) |
| Compilación Debug del DLL que se entrega | 0 errores y 0 advertencias |
| El BOM contra el del Lote 13 | El BOM completo de la torre de ejemplo, leído con el DLL del Lote 13 y con el de este lote, es el mismo línea por línea: 13,787 piezas y 4,680 componentes. Las partes no quitan ni repiten nada |
| Dibujo real: AutoCAD en modo consola, con una copia de la biblioteca de bloques del Owner y el DLL del Candidato | Correcto. Dos torres con pisos, una estructural y una formada, insertan sus 15 vistas sin que falte ningún bloque, y lo que dibujan (y la «Actualización» de una) es, renglón por renglón, lo mismo que en la prueba del Lote 13. Insertar tardó 8.6 y 15.8 segundos, y actualizar, 15.2. La lectura del BOM del dibujo, la misma de la página, da las cinco partes de cada torre, y sus totales suman exactamente el del dibujo: 23,796 piezas y 9,424 componentes. El Excel sale con sus cuatro hojas, «Parte» al final de «Por rack» y tres filtros en «Resumen»; el CSV, con «Parte» al final |
| Sensibilidad | En un worktree aparte, uno a la vez. Primera pasada, 31 errores en la parte de cada pieza, su orden, el BOM de una parte, el total de una parte, los cuatro archivos y la página: se detectan los 31. Segunda pasada, 9 errores en lo que cambió la revisión: se detectan 6; los tres de la partida de una pieza en dos partes no, porque en la torre de hoy ese caso no se da (D-155). Tercera pasada, sobre el Candidato con su prueba nueva, hecha a mano: esos tres y las guías de entrada al principio de «Seguridad»; se detectan los 4. Con el código restaurado y compilado otra vez, las pruebas pasan |
| Revisión independiente | Una lectura de un revisor que no escribió el código, sobre `08393c397..2b9245952`: 0 bloqueantes, 0 mayores, 3 menores y 4 detalles, resueltos o explicados en D-155 |

**Lo que el proceso corto omite:** las pruebas que abren ventanas corrieron completas solo en la CI, porque varias sesiones comparten esta computadora; aquí
corrieron las de la página de la torre, los paneles de seguridad y la página del BOM. La revisión fue una sola lectura.

**Sin prueba de humo en la pantalla.** El BOM y el dibujo se comprobaron en AutoCAD sin ventana, y la página, con sus pruebas. La Owner Validation es la
primera vez que alguien usa los cuadros «Parte» dentro de AutoCAD.
