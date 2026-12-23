# Paridad RackCad · Frente A · Cotas (C01-C12) y vistas (V01-V16)

> Informe histórico. I-90 resolvió el aviso A-1 y el filtro B-1, y añadió la colocación en fila. Para el estado actual, consultar la [matriz](../FEATURE-PARITY.md).

- **Base de producción:** `aa6b06bf0`.
- **Revisadas sin checkout, por `git show` y `git grep`:** I-79 L15, `a3ef02fbe` (Torre de picking), e I-88, `da6f3ca6a` (Viga). Ninguna está integrada en la base. Lo que se dice de ellas vale solo para su SHA: no se trasladan al tronco ni se suponen heredadas.
- **Alcance:** análisis estático. No se ejecutaron suites, AutoCAD ni Excel.
- **Editor:** se evalúa el soportado, la ventana RackCad. El editor clásico (ADR-0052, ADR-0084) no cuenta para la paridad.
- **Matriz:** [A.psv](A.psv), una fila por clave.
- **Letras:**
  - S: soporte observable en código para todo el criterio;
  - P: parcial;
  - F: falta constatada;
  - N: no aplica;
  - V: pendiente de verificar en AutoCAD.

Columnas: SEL Selectivo · DIN Dinámico · PB1 Push Back de un sentido · PB2 Push Back de dos sentidos (compuesto A/B) ·
CAN Cantilever · CAM Cama de rodamiento · CAB Cabecera suelta · MEZ Mezzanine modulado · PIC Torre de picking (`a3ef02fbe`) ·
COL Columna · VIG Viga (`da6f3ca6a`).

## 1. Síntesis

1. **Cotas: hay tres niveles de soporte.**
   - **Completo, con la misma regla:** Selectivo, Dinámico y Push Back, con sus dos variantes. Comparten el nivel `DimensionDetail` (Ninguna, Mínimo, Estándar, Detallado), la política por familia `DimensionViewVisibility` (Frontal, Lateral y Planta) y la regla única `DimensionViewPolicy.EffectiveDetail` (`src/RackCad.Application/Systems/Shared/DimensionViewPolicy.cs`). La Torre de picking, en `a3ef02fbe`, copia ese modelo (`PickTowerPageViewModel.Dimensions.cs`, `PickTowerViews.DetailOf`).
   - **Fijo:** el Mezzanine dibuja siempre el mismo juego de cotas (`MezzanineViews.Sheet.Measure`), sin control de nivel ni de familia.
   - **Ninguno:** Cantilever, Cama, Cabecera suelta y Viga no emiten cotas en el dibujo. En `aa6b06bf0`, el rol `HeaderBlockRole.Dimension` solo lo crean `SelectiveDimensions`, `DynamicViewDecorations` y `MezzanineViews`. Cantilever lo declara en su interfaz: «Las cotas de nivel, en otra entrega» (`CantileverEditorView.xaml`). La Viga solo acota su vista previa (`SteelBeamPictures`, `SteelBeamLooks.Dimension`).
2. **Vistas: hay tres modelos de inserción.**
   - **Panel común «Insertar vista…»** (`RackViewInsertChoice`, `RackViewInsertPanelViewModel`), en Selectivo, Dinámico, Push Back, Cantilever y Cabecera:
     - la selección es por vista individual, con orden editable;
     - cada vista se coloca con su propio punto, a través del lote ID18 (`RackViewBatchPlan`, `RackViewBatchDriver`).
   - **Página propia con un punto único** y vistas en fila, todo en una transacción y un solo «U»: Mezzanine (`MezzanineWriter`), Picking (`PickTowerMaterializer`) y Viga (`SteelBeamWriter`).
     - Mezzanine y Viga eligen por vista.
     - Picking elige por **grupo**: cortes, frontales de los dos lados, planta de cada nivel, tabla de posiciones y piezas.
   - **Cama:** una sola vista, por decisión de producto (`RackViewExposure`: solo `CreateFirst`; el lote rechaza `FLOW_BED_BATCH_UNSUPPORTED`).
3. **Selección individual frente a selección por grupos.**
   - El panel común y el Mezzanine dejan pedir una vista concreta: fondo y lado, extremo, corte A/B, poste, estación, piso o línea.
   - Picking solo ofrece grupos: no se puede pedir solo la planta del nivel 2, solo la frontal B ni un solo corte (V04 a V06, F o P).
   - A cambio, Picking es el único con «Solo las que faltan en el dibujo» (V10) y con tablas independientes en el dibujo (V07).
   - El panel común admite que «una vista que ya existe se coloca otra vez» (`RackViewInsertPanelViewModel.ExistingText`).
4. **Columna:** no existe en ninguna base revisada. I-88 deja para lotes posteriores «la página Columna» (`da6f3ca6a`, `docs/initiatives/I-88-columnas-y-vigas.md`). Todas sus filas se clasifican como N hasta que exista el módulo. No es una regresión: es alcance pendiente.

## 2. Brechas priorizadas

Prioridad:

- **A:** afecta al resultado del dibujo o contradice un texto visible.
- **B:** falta de paridad con impacto en el trabajo diario.
- **C:** mejora o diferido.

| # | Prio | Sistema | Brecha | Evidencia | Propuesta (no evidencia) |
|---|---|---|---|---|---|
| A-1 | A | SEL, DIN, PB1, PB2, CAN, CAB | Si se cancela durante la colocación de un lote, quedan colocadas las vistas anteriores (`PLACEMENT_CANCELLED_PARTIAL_BATCH`). Pero el panel promete: «Si cancelas la colocación en AutoCAD, las vistas que ya existían quedan escritas y no se coloca ninguna nueva». Con dos o más vistas, el texto contradice el código. | `RackViewBatchPlan.cs` (`RackViewBatchOutcome`), `RackSelectivoCommands.InsertSelectiveViews` (devuelve `PlacedCount`), `RackViewInsertPanelViewModel.CancelNote` | Verificar en AutoCAD (V12). Después, corregir el texto o deshacer las vistas ya colocadas del lote. |
| A-2 | A | PIC (`a3ef02fbe`) | Sin selección individual: el grupo «Planta de cada nivel» inserta todas las plantas, y «Vistas frontales de los dos lados» inserta A y B. | `PickTowerPageView.xaml` (`TowerIncludePlans`, `TowerIncludeFaces`), `PickTowerPageViewModel.Tower.cs` (`IncludedViews`) | Antes de integrar L15, decidir si se adopta el panel común o subcasillas por nivel y lado. |
| B-1 | B | SEL, DIN, PB1, PB2, CAN, CAB, MEZ | No hay «solo faltantes»: una vista existente se duplica si se vuelve a marcar. El panel solo conoce los tipos de vista que existen, no cuáles concretamente. | `RackViewInsertPanelViewModel.ExistingText`; `MezzanineDoor.cs`: `Insert.Distinct().Where(Has)` no cruza con el dibujo | Llevar a la ventana las direcciones existentes, tomadas de las envolventes, y reutilizar la regla de `PickTowerDoorRules.KeysOf`. |
| B-2 | B | CAN, CAM, CAB | Sin cotas en el dibujo (C01 a C10, F). | Ningún emisor de `HeaderBlockRole.Dimension` en esos sistemas; `CantileverEditorView.xaml` | Diferido explícito en Cantilever. En Cama y Cabecera no se encontró una decisión escrita: registrar un ID. |
| B-3 | B | MEZ | Cotas fijas, sin Ninguna, Mínimo, Estándar o Detallado, ni familias. | `MezzanineViews.cs` (`Measure`, `IsMeasured`) | Conectar a `DimensionViewPolicy` cuando el Owner lo pida. |
| B-4 | B | SEL, DIN, PB1, PB2, CAN | Los cortes se ofrecen uno por poste o estación, sin agrupar los idénticos. Mezzanine («Solo los cortes distintos») y Picking (`CutsText`) sí identifican los equivalentes. | `SelectiveLateralBuilder.Cortes`, `RackViewInsertChoice.IsIndexedCut`, `MezzaninePageViewModel.Rack.cs` (`CutText`) | Marcar en el panel los postes equivalentes. |
| B-5 | B | Todos con cotas | Valor predeterminado distinto. Selectivo, Dinámico y Push Back crean con Ninguna y leen el legacy sin campo como Ninguna. Picking crea con Estándar y lee el legacy como Estándar. | `SelectiveRackSystem.Dimensions`, `SelectivePalletDesignDocument.ToDimensionDetail`, `PickTowerDocument` (`a3ef02fbe`) | Decisión del Owner. No cambiar valores predeterminados sin ella (lo dice el borrador común). |
| C-1 | C | Todos | La escala no es un parámetro de colocación. Mezzanine, Picking y Viga no permiten colocar cada vista por separado (V11). | `RackJigPrompt`, `RackMezzanineCommands.Written`, `PickTowerMaterializer` | Diferencia de diseño (§4). Revisar solo si hay una petición. |
| C-2 | C | SEL, DIN, PB1, PB2 | H3: los bloques anónimos `*D` de las cotas no se encolan para purga en la inserción cancelada ni en `EraseViewBlocks`. | `docs/ideas-futuras.md` H3; `LateralHeaderDrawer.cs`, líneas 107 a 111 | Ya registrado. Verificar en AutoCAD junto con V12. |
| C-3 | C | SEL, DIN, PB, PIC | El control es por familia de vista, nunca por vista individual (C08). | ADR-0035, comentario de `DimensionViewVisibility` | Diseño vigente, no es una brecha. |

## 3. Pasos de reproducción (para validar en AutoCAD sobre una copia)

- **R-A1 (V12, A-1).**
  1. Abrir un Selectivo del dibujo con dos fondos en la ventana RackCad.
  2. En «Insertar vista…», marcar «Frontal · fondo 1 · lado izquierdo», «Lateral · poste 1» y «Planta».
  3. Pulsar «Insertar 3 vistas», colocar la primera y pulsar Esc en la segunda.
  4. Esperado según el texto del panel: ninguna vista nueva. Esperado según el código: una vista nueva enlazada. Anotar el mensaje de la ventana y hacer `U` una vez.
- **R-A2 (V04 y V05, PIC).** Con el DLL de `a3ef02fbe`, crear una torre de tres niveles y dos lados. Intentar insertar solo la planta del nivel 2 y solo la frontal B. Registrar que no se puede elegir.
- **R-B1 (V10).**
  1. En un Selectivo del dibujo que ya tenga su «Planta», abrir «Insertar vista…».
  2. Marcar «Planta» e insertar.
  3. Comprobar que hay dos plantas con el mismo GUID (RACKLISTA).
  4. Repetir con el Mezzanine, marcando una planta que ya existe.
- **R-C12 (C12).** Abrir un DWG anterior a I-50 con un Selectivo y una torre de picking guardada antes del Lote 15. Verificar que el Selectivo queda en Ninguna y la torre en Estándar, y que al guardar no cambia el dibujo de cada uno.
- **R-C04 (C02 a C04).** Selectivo: pasar de Estándar a Ninguna, a Detallado y a Estándar con «Actualizar». Contar las cotas en la capa `RACKCAD_COTAS` y comprobar que el BOM no cambia (`DimensionViewsPhysicalAndBomInvarianceTests` acredita la lógica).

## 4. Diferencias de diseño legítimas

- **Cama de una sola vista:** `RackViewExposure.IsExposed` («Flow Bed deliberately remains a single-view product»). Por eso CAM es N en V01 a V10. Con esta clave se marcaron N las filas de vista hermana, cola o selección de la Cama.
- **Cotas por familia y no por instancia:** ADR-0035 (I-50). La autoridad es el rack por tipo de vista. El nivel y el estilo son globales.
- **Punto único en Mezzanine, Picking y Viga:** las vistas se escriben en una transacción y un «U», a la derecha del punto. Se cambia la colocación libre por atomicidad. En el lote ID18, en cambio, cada colocación es independiente (`RackViewBatchPlan`: «never treats the independent placements as one transaction»).
- **Insertar escribe también el borrador** en las vistas existentes (nota del panel, decisión 10 del Dinámico). V16 queda en S porque la interfaz lo distingue y lo explica: no hay un camino para insertar sin aplicar los cambios.
- **Cabecera, sus variantes:**
  - la **Cabecera suelta** (`RackSystemKind.Selective` en `RackViewExposure`) tiene «Lateral» y «Planta» enteras, sin cortes ni cotas;
  - las cabeceras **dentro** del Selectivo, del Dinámico o del Mezzanine se dibujan en el lateral del sistema que las contiene, y heredan sus cotas;
  - las variantes estándar o estructural y de plantilla (`FormedCabecera`, `StructuralCabeceraModel`, `DrawingCabeceraTemplates`) no cambian la inserción ni las cotas.
  - La columna CAB evalúa la suelta.
- **Push Back de uno y de dos sentidos:**
  - mismo editor y mismo panel. PB2 solo añade las frontales del lado B (`PushBackEditorViewModel.Ins.cs`, `IsTwoSided`);
  - las cotas de cada lado se emiten después de quitar las de la estructura compartida (`PushBackSystemLateralBuilder.WithoutDecorations`);
  - `PushBackDimensionViewsTests` cubre `SingleSided` y `Composite`.

### N agrupadas

- **Columna:** la página aún está fuera del alcance de I-88.

- **V04:** todo sistema con una sola planta (dirección `Whole`). Es así en Selectivo, Dinámico, Push Back, Cantilever, Cabecera y Viga.
- **V05:** Cantilever y Cabecera tienen una sola frontal o lateral.
- **V06:** Cabecera, Cama y Viga no tienen cortes.
- **V07:** ningún sistema de la base inserta tablas ni despieces en el dibujo, salvo Picking.
- **C09, C11 y C12:** N donde no hay cotas que verificar, conservar o leer.

### F agrupadas

- **Cotas en Cantilever, Cama, Cabecera y Viga:** sin emisor de cotas en el dibujo.
- **Cotas del Mezzanine (C02 a C08 y C10):** sin controles.
- **Picking V04 y V05:** no se elige por nivel ni por lado.
- **V10 en el panel común y en el Mezzanine:** no hay un modo de solo faltantes.

## 5. Referencias por aspecto

| Aspecto | Clase y símbolo | Archivo | Pruebas |
|---|---|---|---|
| Nivel de cotas | `DimensionDetail` | `src/RackCad.Domain/Systems/Shared/DimensionDetail.cs` | `SelectiveDimensionsTests`, `DynamicDimensionViewsTests` |
| Familias de cotas | `DimensionViewPolicy.EffectiveDetail`, `FromEditor`, `With` | `src/RackCad.Application/Systems/Shared/DimensionViewPolicy.cs` | `DimensionViewPolicyTests`, `DimensionViewsNoneWinsTests`, `DimensionViewScenarios` |
| Emisión de cotas en Selectivo | `SelectiveDimensions.AddFrontal`, `AddLateralCorte`, `AddPlanta` | `src/RackCad.Application/Systems/Selective/SelectiveDimensions.cs` | `SelectiveDimensionViewsEndToEndTests` |
| Emisión de cotas en Dinámico | `DynamicViewDecorations` | `src/RackCad.Application/Systems/Dynamic/DynamicViewDecorations.cs` | `DynamicDimensionViewsEndToEndTests` |
| Emisión de cotas en Push Back | `PushBackSystemLateralBuilder.WithoutDecorations`, `PushBackMirror` | `src/RackCad.Application/Systems/PushBack/` | `PushBackDimensionViewsTests`, `PushBackDimensionViewsWindowTests` (UI) |
| Cotas del Mezzanine | `MezzanineViews.Sheet.Measure` | `src/RackCad.Application/Systems/Mezzanine/MezzanineViews.cs` | `tests/RackCad.Tests/Mezzanine/MezzanineViewsTests.cs` |
| Cotas de Picking | `PickTowerViews.DetailOf`, `PickTowerPageViewModel.Dimensions` | `a3ef02fbe`: `src/RackCad.Application/Systems/PickTower/PickTowerViews.cs` | `a3ef02fbe`: `PickTowerViewsTests`, `RackCadPickTowerPageTests.Lote15` |
| Materialización de cotas | `LateralHeaderDrawer.AppendDimension` (`RotatedDimension`) | `src/RackCad.Plugin/Drawing/LateralHeaderDrawer.cs` | Solo manual |
| Persistencia y legacy | `SelectivePalletDesignDocument.ToDimensionDetail`, `DynamicRackSystemDocument.ValidDimensions` | `src/RackCad.Application/Persistence/` | `DimensionViewsLegacyJsonTests`, `SelectiveDimensionViewsDocumentTests`, `DynamicDimensionViewsDocumentTests`, `DimensionViewsCopySitesTests` |
| Cotas fuera del BOM | (invariancia) | — | `DimensionViewsPhysicalAndBomInvarianceTests` |
| Panel de vistas | `RackViewInsertChoice` (`SeedFirstOfEachGroup`, `Follow`, `ToInsert`, `MarkAllCuts`) | `src/RackCad.Application/VentanaRackCad/RackViewInsertChoice.cs` | `tests/RackCad.Tests/Workspace/RackViewInsertChoiceTests.cs` |
| Interfaz del panel | `RackViewInsertPanelViewModel` (`InsertLabel`, `CanInsert`, `ExistingText`, `Note`, `CancelNote`) | `src/RackCad.UI/VentanaRackCad/RackViewInsertPanelViewModel.cs` | `tests/RackCad.UI.Tests/Workspace/InsertPanelTestSupport.cs` y pruebas de editor |
| Exposición por sistema | `RackViewExposure.IsExposed` | `src/RackCad.Application/Views/Policy/RackViewExposure.cs` | `RackViewExposureTests` |
| Vistas que ofrece cada editor | `SelectiveDoorInsertion.ViewOptions`, `RackCadModalDialogs.DynamicViewOptions`, `PushBackEditorViewModel.InsertOptions`, `CantileverEditorViewModel.InsertOptions`, `CabeceraEditorViewModel.InsertOptions` | `src/RackCad.Application/VentanaRackCad/`, `src/RackCad.UI/VentanaRackCad/` | `SelectiveDoorInsertionTests` |
| Lote y cancelación | `RackViewBatchPlan.Execute`, `RackViewBatchOutcome` | `src/RackCad.Application/Views/Batch/RackViewBatchPlan.cs`, `src/RackCad.Plugin/Views/RackViewBatchDriver.cs` | `RackViewBatchPlanTests`, `RackViewBatchDriverGuardTests`, `RackSingleViewPlacementTests` |
| Vista hermana | `RackSiblingInsertRun`, `RackSiblingAuthoredGate` | `src/RackCad.Application/Views/Insertion/`, `src/RackCad.Application/Views/Placement/` | `RackSiblingInsertRunTests`, `RackSiblingAuthoredGateTests`, `RackSiblingRedrawTests` |
| Inserción en Selectivo | `RackCadRackDoorCommands.InsertSelectiveViews` (`RACKSELECTIVOINSERTAR`), `RackSelectivoCommands.ApplySelectiveEdit` | `src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorCommands.cs`, `src/RackCad.Plugin/RackSelectivoCommands.cs` | `SelectiveDoorInsertionTests` |
| Vistas del Mezzanine | `MezzaninePageViewModel` (`ViewMarks`, `ViewsChanged`), `MezzanineViews.DefaultKeys`, `MezzanineDoorRules`, `RackMezzanineCommands.Written` | `src/RackCad.UI/VentanaRackCad/MezzaninePageViewModel.Rack.cs`, `src/RackCad.Application/VentanaRackCad/MezzanineDoor.cs`, `src/RackCad.Plugin/RackMezzanineCommands.cs` | `tests/RackCad.UI.Tests/Workspace/RackCadMezzaninePageTests.cs` |
| Vistas de Picking | `PickTowerViewSet`, `PickTowerDoorRules.KeysOf` (`OnlyMissing`), `PickTowerMaterializer` | `a3ef02fbe`: `src/RackCad.Application/VentanaRackCad/PickTowerDoor.cs`, `src/RackCad.Plugin/Drawing/PickTower/` | `a3ef02fbe`: `PickTowerEditTests`, `RackCadPickTowerPageTests` |
| Vistas de la Viga | `SteelBeamViewKind`, `SteelBeamPageViewModel.ChosenViews`, `SteelBeamDoorRules.ViewsOf`, `RackVigaCommands` | `da6f3ca6a`: `src/RackCad.Application/Systems/SteelBeams/SteelBeamViews.cs`, `src/RackCad.UI/VentanaRackCad/SteelBeamPageViewModel*.cs` | `da6f3ca6a`: `SteelBeamViewsTests`, `SteelBeamDoorTests`, `RackCadSteelBeamPageTests` |

## 6. Límites de esta revisión

- Las letras S acreditan la lógica en código o en pruebas, no la salida gráfica. Las filas C09 y V11 a V15 dependen de AutoCAD (Q03).
- Las búsquedas de ausencia se contrastaron con el emisor o el filtro concreto, no con una sola cadena. Aun así:
  - **V10 de la Viga** queda en V;
  - **las filas PIC y VIG** describen ramas no integradas y pueden cambiar al rebasarlas.
- No se revisó el texto de V16 en la página de Picking más allá de su panel de inserción.
