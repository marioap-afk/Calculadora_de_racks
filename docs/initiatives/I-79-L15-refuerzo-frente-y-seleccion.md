---
schema: rackcad-initiative/v2
id: I-79-L15
title: Torres de picking — Lote 15, los postes derivados reforzados, el largo de larguero, la torre al seleccionarla y las cotas
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L15 (Lote 15; los postes derivados reforzados salvo que se pida lo contrario, el largo de larguero del frente de la tarima + 8 in , la torre abierta mostrada en su página al seleccionarla y las cotas con sus opciones, como en los otros sistemas)
archetype: EXTENSION
materiality: [ui]
branch: feature/i79-l15-refuerzo-frente-y-seleccion
base_branch: feature/i79-l14-bom-por-partes
priority:
size:
depends_on: [I-79, I-79-L14]
conflicts_with: []
hot_files: [src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.cs, src/RackCad.UI/VentanaRackCad/RackListViewModel.cs, src/RackCad.UI/VentanaRackCad/RackCadWindowView.xaml]
coordination_strategy: rama propia sobre la punta del Lote 14, con main (I-82 a I-87) ya mezclado; lo compartido de la ventana solo cambia la página que muestra una torre abierta, y cualquier otro rack queda igual
context_packs: [autocad-plugin]
consumes: [I-79-L14 (el BOM de la torre por partes)]
extends: [I-79 Lote 14 — el BOM de la torre por partes]
introduces: ["«Reforzar el poste derivado» de la torre (PickTowerRack.DerivedPostReinforced, variable picktower.reinforced)", "el largo de larguero calculado de la torre (PickTowerRack.IsFrontWidthCalculated, PickTowerWidths)", "la página de la torre abierta al seleccionarla (PageOfTheActiveRack, RackListViewModel.RackClosed, «Ver su BOM» de la torre)", "las cotas de la torre (PickTowerRack.Dimensions y DimensionViews, variables picktower.dimensions*)"]
discovery_ref: docs/automation/decisions/I-79.md §19
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L15-refuerzo-frente-y-seleccion.md §4
decision_refs: [docs/automation/decisions/I-79.md]
evidence_ref: docs/initiatives/I-79-L15-refuerzo-frente-y-seleccion.md §5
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

# I-79 Lote 15 — Los postes derivados reforzados, el largo de larguero, la torre al seleccionarla y las cotas

Proceso corto (CD-L03-05). Con el DLL del Lote 14, el Owner pidió tres cambios: «postes derivados siempre van reforzados, a menos que se pida lo contrario»,
«El frente se tiene que calcular automáticamente, recuerda que es el frente de la tarima + 8"» y «al seleccionar el rack no aparece en rackcad
automáticamente como en los otros sistemas». Después pidió las cotas: «observa como se dibujan las cotas en los otros sistemas, debe de haber opción de
poner o no y cuantas», y el merge de `main` ([decisiones](../automation/decisions/I-79.md) §19, con sus palabras). No hay cambio de arquitectura: la
torre usa la regla del refuerzo, el cálculo del largo y la regla de las cotas que ya tenían el Dinámico y el Push Back.

## 1. Qué hace

| Qué pidió el Owner | Cómo queda |
|---|---|
| «postes derivados siempre van reforzados, a menos que se pida lo contrario» | Una torre nueva lleva sus postes derivados reforzados; la casilla «Reforzar el poste derivado» de «Avanzado», con su variable, lo quita (D-156). El BOM los cuenta como el del Dinámico (D-157) |
| «El frente se tiene que calcular automáticamente… es el frente de la tarima + 8"» | «Largo de larguero» vacío es el frente de la tarima + 8 in y la sigue; escrito, se queda fijo (D-158) |
| «al seleccionar el rack no aparece en rackcad automáticamente como en los otros sistemas» | La torre abierta en su página se muestra ahí al seleccionarla en el dibujo o en la lista; una que no está abierta ofrece «Editar aquí», como los demás sistemas (D-160). La página de la torre tiene «Ver su BOM» (D-164) |
| «debe de haber opción de poner o no y cuantas» | En «Rack», el grupo «Cotas»: la lista Ninguna, Mínimo, Estándar o Detallado y las casillas de la frontal, los cortes y las plantas, con sus variables; «Estándar» son las cotas de siempre (D-166) |
| «Hubo una integración en main, realiza el pull» | `main` (I-82 a I-87) está mezclado en la rama (D-167) |

Además, lo que encontró la revisión independiente: el larguero de piso que llega a un poste reforzado cuelga del perfil principal (D-163), y «Insertar» y
«Actualizar» avisan cuando cambia el refuerzo (D-165).

Una torre guardada antes abre y dibuja como estaba, con sus postes solos, su largo escrito y sus cotas de siempre, hasta que se le pida la regla nueva
(D-159).

## 2. Fuera

- **Leer sola una torre que no está abierta** al seleccionarla: soltaría lo seleccionado en el dibujo; se ofrece «Editar aquí», como en los demás sistemas.
- **El mezzanine**, que tiene el mismo comportamiento al seleccionarlo: es de su sesión.
- **El estilo de las cotas**: sigue siendo el de las otras vistas de RackCad.
- **Un archivo anexo**: del mensaje del Owner solo llegó el texto.
- Lo que el Lote 14 dejó fuera sigue fuera.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Domain | `Systems/PickTower/PickTowerRack.cs`: `DerivedPostReinforced`, `IsFrontWidthCalculated`, `Dimensions` y `DimensionViews` |
| Application | `Systems/PickTower/PickTowerWidths.cs` (nuevo, el largo calculado), `PickTowerPlans.cs` (el refuerzo al motor), `PickTowerBom.cs` (el poste reforzado), `PickTowerFloorPlan.cs` (el larguero de piso en el perfil principal), `PickTowerViews.cs` (las cotas), `PickTowerExample.cs`; `Persistence/PickTowerDocument.cs` (los datos nuevos, solo cuando no valen lo de antes); `ProjectVariables/PickTowerLinkedProperties.cs` (el largo vacío y las variables del refuerzo y de las cotas); `VentanaRackCad/PickTowerDraftEditor.cs` y `PickTowerStructureCounts.cs` (el aviso del refuerzo) |
| UI | `VentanaRackCad/PickTowerPageView.xaml` y `PickTowerPageViewModel.Tower.cs` / `.Links.cs` / `.Dimensions.cs` (nuevo): la casilla, el campo y las cotas; `RackCadWindowViewModel.cs`, `.PickTower.cs`, `.Bom.cs`, `RackCadWindowView.xaml` y `RackListViewModel.cs`: la página de la torre abierta, «Ver su BOM» y el cierre de una pestaña |
| Pruebas | Core: el refuerzo en el dibujo, el piso y el BOM, estructural y formada; el largo calculado, con variables; las cotas por detalle y por vista; la torre de antes. UI: el campo, la casilla, las cotas, la selección, «Ver su BOM» y el cierre |
| Documentación | [decisiones](../automation/decisions/I-79.md) §19 y la guía de la Owner Validation |

El esquema guardado sigue en 2.0: los datos nuevos son opcionales.

## 4. Pruebas y validación

- **Core y UI**: las de la torre y de los censos de variables, en local; las dos suites completas en la CI.
- **Dibujo real**: AutoCAD en modo consola, con una copia de la biblioteca de bloques del Owner: una torre nueva estructural y una formada, una de antes
  comparada con el DLL del Lote 14, una «Actualización» con otra tarima y tres torres con cotas distintas.
- **Owner Validation**: con el DLL Debug del Candidato y una guía que reemplaza la del Lote 14.

## 5. Resultado

**READY FOR OWNER VALIDATION.** La Owner Validation y la integración en main son del Owner y siguen pendientes. Reemplaza al Lote 14 para esa validación: el
Lote 14 no cambia y su DLL sigue en `D:\i79-l14-ov`.

- **Candidato:** `501d7b35910c9833f185769abd70b24c5b24a02c`, el código tras las dos revisiones independientes, la sensibilidad y la CI.
- **DLL Debug:** `D:\i79-l15-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256
  `F0472B363B61D0B6E4024030E909B0FCE3F0B433D4723F87C094B6721A1A4993`. Está en un worktree separado, detached en el Candidato. Los DLL de los Lotes 7 a 14 y
  los del mezzanine no se tocaron.
- **Guía:** [I-79-L15-ov-guide.md](../automation/evidence/I-79-L15-ov-guide.md), treinta y dos casos: cuatro nuevos, del 1 al 4, de lo que pidió el Owner
  con el DLL del Lote 14, y después los veintiocho del Lote 14, del 5 al 32. Reemplaza a la del Lote 14.
- **Decisiones:** D-156 a D-168 ([decisiones](../automation/decisions/I-79.md) §19), tomadas por delegación (orden nocturna del 2026-12-17) con las palabras del
  Owner.

| Prueba | Resultado |
|---|---|
| Core de la torre, de las variables y del BOM, en local | Correctas: 1,654 de 1,654 sobre `f8035c9ac`, el último cambio de código (filtro `PickTower`, `LinkedProperty`, `LinkedPropertyTablesCensus`, `Bom`) |
| Páginas de la torre y del BOM, en local | Correctas: 164 de 164 sobre `f8035c9ac` (`RackCadPickTower`, `RackCadBomPageTests`) y 123 de 123 sobre el Candidato (`RackCadPickTower`) |
| Core completa en local, sin las Legacy | Correcta sobre `a7219e70e` (23,861), sobre `6c4978eab` (23,982) y sobre el Candidato: 23,983 correctas, 0 fallos y 403 omitidas |
| CI del Candidato (ejecución 50878753781) | Correcta: Core completa, 23,983 correctas, 0 fallos y 403 omitidas; ventanas, en dos partes, 4,314 correctas, 0 fallos y 34 omitidas |
| CI anteriores | Correctas sobre `a7219e70e` (50840719523), el merge de `main` `e1cfa2f88` (50858095471), `6c4978eab` (50862008609) y `f8035c9ac` (50872952108) |
| Compilación Debug del DLL que se entrega | 0 errores y 0 advertencias, compilado desde cero |
| Dibujo real: AutoCAD en modo consola, con una copia de la biblioteca de bloques del Owner y el DLL del Candidato | Correcto. Una torre como las de antes (sin refuerzo y con su largo escrito) dibuja, pieza por pieza, lo mismo que con el DLL del Lote 14: 12,047 piezas en 14 vistas, y el mismo BOM, 13,787 piezas. Una torre nueva estructural y una formada insertan sus vistas sin que falte ningún bloque, con los postes reforzados; frente a la corrida anterior al arreglo del piso, la estructural cambia solo en el larguero de piso del pasillo y sus entrepaños. Una «Actualización» con la tarima de 42 in dejó los largueros en 50 in. El BOM por partes del dibujo suma 37,363 piezas, igual a sus partes. Las cotas, en tres torres: «Estándar», 2 en cada frontal, 20 en cada corte y 2 en cada planta, las mismas que un dibujo hecho con el DLL anterior a las cotas; «Detallado» sin los cortes, 39, 0 y 52; «Ninguna», 0; la torre leída del dibujo conserva su detalle y sus vistas. Insertar tardó de 2.6 a 4.4 segundos y actualizar, 3.8 |
| Sensibilidad | En un worktree aparte, uno a la vez. Primera pasada, sobre `6c4978eab`, 61 errores en el largo, el documento, el refuerzo, el BOM, la página, la ventana, lo de la primera revisión y las cotas: se detectan 53. Los 8 que no se detectaban tienen ahora su prueba (una de ellas cerraba una pestaña que ya no existía). Segunda pasada, sobre el Candidato: esos 8 y 8 de lo que cambió la segunda revisión; se detectan los 16. Con el código restaurado y compilado otra vez, las pruebas pasan |
| Revisiones independientes | Dos lecturas de un revisor que no escribió el código. Sobre `a7219e70e`: 0 bloqueantes, 1 mayor (el larguero de piso, D-163), 2 menores (D-164 y las pruebas) y 6 detalles. Sobre `a7219e70e..6c4978eab`: 0 bloqueantes, 0 mayores, 3 menores y 4 detalles (D-168). Resueltos o explicados |

**Lo que el proceso corto omite:** las pruebas que abren ventanas corrieron completas solo en la CI, porque varias sesiones comparten esta computadora; aquí
corrieron las de la página de la torre, la de la página del BOM y las de la selección. Cada revisión fue una sola lectura.

**Sin prueba de humo en la pantalla.** El dibujo y el BOM se comprobaron en AutoCAD sin ventana, y la página y la ventana, con sus pruebas. La Owner
Validation es la primera vez que alguien usa dentro de AutoCAD la casilla del refuerzo, la selección de la torre, «Ver su BOM» y el grupo «Cotas».
