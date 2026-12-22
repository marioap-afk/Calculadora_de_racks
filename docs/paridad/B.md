# Paridad RackCad | Frente B: paleta, experiencia de uso, variables, plantillas y biblioteca

**Alcance:** U01-U10 y P01-P10 de `docs/NEW-SYSTEM-CHECKLIST.md`. La matriz por sistema está en [B.psv](B.psv).

**Tipo de revisión:** análisis estático y documental. No se ejecutaron suites, AutoCAD ni Excel, y no se cambió producto.

**Versiones revisadas:**

- Producción: `aa6b06bf0`.
- Torre de picking: solo en `a3ef02fbe` (I-79 L15).
- Viga: solo en `da6f3ca6a` (I-88).

Las dos ramas descienden de `aa6b06bf0` y no están integradas. Lo que se dice de PIC y VIG vale solo para su SHA. No se trasladan al tronco ni se suponen funciones posteriores.

**Columnas:** SEL Selectivo, DIN Dinámico, PB1 y PB2 Push Back de uno y de dos sentidos, CAN Cantiléver, CAM cama de rodamiento suelta, CAB cabecera, MEZ mezzanine modulado, PIC torre de picking, COL columna, VIG viga.

**Referencia de paridad:** la ventana RackCad, que es el editor soportado. El editor clásico no cuenta como paridad (ADR-0052 y ADR-0084). Solo se usa como referencia de valores en U03 y como ruta de escape cuando la ventana no cubre un caso.

## 1. Síntesis

1. **Hay un núcleo común sólido en los seis sistemas originales** de la ventana: SEL, DIN, PB (uno y dos sentidos), CAN, CAM y CAB. Comparten paleta no modal, borradores por dibujo, «Actualizar todo», vínculos de campo con «Variable…» en listas y casillas (ADR-0068 §9), la biblioteca de variables y la ida y vuelta de expresiones. La evidencia es de código y de pruebas de la ventana. La interacción con el dibujo sigue pendiente de AutoCAD, por eso muchas casillas quedan en **P** y no en S.
2. **Los tres sistemas recientes tienen página propia y un patrón distinto.** Mezzanine, Picking y Viga son una sola instancia ligada a un dibujo, no «Borrador N». Tienen menos integración transversal:
   - **MEZ:** sin variables, sin «Actualizar todo», sin biblioteca, sin Descartar y sin marca «El dibujo cambió».
   - **VIG:** sin variables y sin «Actualizar todo».
   - **PIC:** sin biblioteca.
3. **Las plantillas no son uniformes**, y es la brecha transversal más visible:
   - Solo SEL crea plantillas desde su editor.
   - DIN, PB y PIC aplican una plantilla de cabecera para todo el rack.
   - CAN, CAM y CAB no usan plantillas.
   - VIG tiene un tipo de plantilla propio.
   - MEZ toma plantillas de frente como origen de sus niveles.
4. **Biblioteca de diseños:** CAB se guarda y se abre por el configurador clásico, y MEZ y PIC no participan. Los racks con cabeceras estructurales se rechazan a propósito (ADR-0054).
5. **COL no existe en ningún SHA revisado.** I-88 decidió hacer primero las vigas (D-08 y D-10), así que todas sus filas son N. No es una brecha de paridad: el módulo todavía no tiene código que evaluar.

Recuento de la matriz (20 filas × 11 sistemas): las F constatadas se concentran en MEZ (U08, P02, P04, P08), VIG (U08, P02, P04), CAB (P06, P08), CAN y CAM (P06) y PIC (P08).

## 2. Brechas priorizadas

**Prioridad alta:** rompen el flujo común o dejan un sistema fuera de una operación transversal.

| # | Sistema | Brecha | Evidencia | Estado documental |
|---|---|---|---|---|
| A1 | MEZ | Sus campos no aceptan variables (P02). En consecuencia, cambiar una variable no lo actualiza (P04). Los niveles que toma de un Selectivo son una copia del valor en vigor | `MezzanineSources.OfDrawing`. `ProjectVariableScanEntry.KeepsLinksInTheDesign` no incluye `KindMezzanine` | Diferido: `docs/ideas-futuras.md`, «I-78 Lote 5 — lo que el mezzanine modulado deja para después», «Variables en los campos del mezzanine», «el lote que sigue» |
| A2 | MEZ | «Actualizar todo» no lo incluye (U08) | `enum UpdateAllSystem` en `src/RackCad.Application/VentanaRackCad/RackCadUpdateAll.cs` no tiene Mezzanine | No encontré un diferido explícito. Propuesta: registrarlo |
| A3 | VIG (`da6f3ca6a`) | Sin variables (P02, P04) y fuera de «Actualizar todo» (U08) | `git grep -i variable da6f3ca6a -- src/RackCad.UI/VentanaRackCad/SteelBeam*` no devuelve nada. `UpdateAllSystem` no tiene SteelBeam | El contrato I-88 §4.1 no menciona las variables, ni dentro ni fuera del alcance. Choca con el principio de ADR-0068 («nada debe quedar sin variable»). Propuesta: declararlo |
| A4 | CAB | Biblioteca: el diseño se abre en el configurador clásico, que bloquea AutoCAD, y la ventana no puede guardar una cabecera (P08) | `RackCadWindowViewModel.OpensHere` excluye `RackSystemKind.Selective` (etiqueta «Cabecera»). No hay `BeginLibrarySave` para `CabeceraEditorViewModel`. `CabeceraDoorInsertion` cita T7cab-S9 | Documentado como condición para retirar el clásico (`ideas-futuras`, «Retirar el editor clásico») |

**Prioridad media:**

| # | Sistema | Brecha | Evidencia | Estado |
|---|---|---|---|---|
| M1 | MEZ | No está en la biblioteca de diseños (P08). Solo se copia con RACKDUPLICAR (P09) | `RackCadLibraryViewModel.KindOrder` no lo incluye | Diferido: «Guardar un mezzanine en la biblioteca de diseños» |
| M2 | PIC (`a3ef02fbe`) | No está en la biblioteca de diseños (P08) | `KindOrder` y `OpensHere` en `a3ef02fbe` no tienen PickTower. Ningún `new RackCadLibrarySaveSource` es de la torre | No encontré un diferido. Propuesta: decidirlo antes de integrar |
| M3 | CAB | No aplica plantillas y le falta «Guardar como plantilla…» (P06 y P07) | Ninguna referencia a `CabeceraTemplate` en `CabeceraEditor*` | Documentado: CB-11, en «Retirar el editor clásico» |
| M4 | CAN y CAM | No tienen ningún tipo de plantilla (P06) | `git grep -l "CabeceraTemplate\|DrawingSystemTemplate"` no devuelve nada en `Cantilever*` ni `Cama*` | Sin diferido. Puede ser una diferencia legítima (§5), pero hay que decidirlo |
| M5 | MEZ | Ni Descartar ni la marca «El dibujo cambió» (U07). Tiene Deshacer y «Volver al ejemplo» | `MezzaninePageView.xaml`: botones `MezzanineUndoButton` y `MezzanineResetButton`. No existe `MezzaninePage*DrawingChange*` | Sin diferido |
| M6 | DIN | Las cabeceras de los módulos («Editar cabecera…», «Copiar a otros módulos…») solo en el clásico (U01) | `ideas-futuras`, «Retirar el editor clásico» | Documentado |
| M7 | CAN | La pieza suelta solo en los configuradores clásicos (U01) | Ídem (RCT, CT5-08) | Documentado |

**Prioridad baja o por verificar:**

- **B1. Ayuda sobre botones deshabilitados (U04).** En los seis editores, el motivo de bloqueo va en la cabecera compartida. Ninguno de sus XAML usa `ToolTipService.ShowOnDisabled`; las páginas propias sí (MEZ 1, PIC 6, VIG 2). Hay que comprobar en pantalla que el motivo se ve igual de cerca del botón.
- **B2. Restablecer (U06).** Solo SEL tiene un panel «Restablecer» (`SelectiveEditorViewModel.Restore.cs`). Los demás usan «vacío = calculada», la opción Calculadas de la plantilla y Desvincular.
- **B3. PB2 en biblioteca y en la ida y vuelta (P08 y P10).** No encontré pruebas específicas de un rack de dos sentidos guardado y abierto desde la biblioteca, ni una ida y vuelta completa del lado B con vínculos. Las pruebas del compuesto (`PushBackComposite*Tests`) cubren una parte.
- **B4. Una sola instancia (U09).** MEZ, PIC y VIG abren un rack a la vez por página, ligado a una sesión. Hay que comprobar que, al cambiar de dibujo y volver, la página no muestra el rack del otro dibujo.

## 3. Evidencia por aspecto

Cada aspecto cita al menos un símbolo y un archivo reales, y las pruebas que lo cubren.

**Paleta no modal (U01)**
- La aloja `WorkspacePaletteHost` (`src/RackCad.Plugin/Workspace/WorkspacePaletteHost.cs`), que crea un `PaletteSet`.
- `IRackCadModalPort` existe (`RackCadModalDialogs.cs`), pero en `aa6b06bf0` el campo `_modal` de `RackCadWindowViewModel` se asigna y no se usa: ningún editor de la ventana abre un modal propio.
- Las únicas rutas que bloquean AutoCAD son las del clásico, y lo dicen: `OpenLibraryDesignInClassicEditor` muestra «bloquea AutoCAD hasta que lo cierres».

**Lista y localización (U02)**
- `RackListViewModel.KindOrder`, `SearchText` y `SelectedKind`.
- La selección del dibujo llega por `AutoCadEventBridge` (`ImpliedSelectionChanged`) y `WorkspaceNavigationViewModel`.
- Pruebas: `WorkspaceNavigationViewModelTests` y `RackCadBomPageTests`, que usan `SearchText`.

**Borradores y cambio de dibujo (U07 y U09)**
- Las claves son `(SessionId, RackId)`, por ejemplo `_cabeceraDrafts` en `RackCadWindowViewModel.Cabecera.cs`.
- La poda está en `RackCadWindowViewModel.Prune.cs`.
- «El dibujo cambió» lo lleva `RackEditorDrawingChange` y un parcial `*EditorViewModel.DrawingChange.cs` por editor.
- Pruebas: `RackCadNewDraftsTests`, `RackCadDrawingChangeTests` y `WorkspacePanelContextTests`.

**Actualizar todo (U08)**
- `enum UpdateAllSystem` (Application) y `RackCadWindowViewModel.UpdateAll.cs`: una entrada `UpdateAllEntry` por sistema, todo o nada.
- Prueba: `RackCadUpdateAllTests`.
- En `a3ef02fbe` se añade `UpdateAllSystem.PickTower`.

**Campos vinculables (P01 y P02)**
- Un catálogo por sistema: `SelectiveLinkedProperties`, `DynamicLinkedProperties`, `PushBackLinkedProperties`, `CantileverLinkedProperties`, `CamaLinkedProperties` y `CabeceraLinkedProperties` (`src/RackCad.Application/ProjectVariables/`).
- La interfaz está en `SelectiveLinkedFieldItem`, `DraftLinkFields` y `*EditorViewModel.Links.cs`.
- PB2: `PushBackEditorViewModel.Boxes.cs`, `TwoWayLink`.
- Pruebas: `SelectiveChoiceLinksTests`, `SelectiveYesNoLinksTests`, `DynamicLinkFieldsTests`, `PushBackLinkFieldsTests`, `CantileverLinkFieldsTests`, `CamaLinkFieldsTests` y `CabeceraLinkFieldsTests`.
- Pruebas de PIC en `a3ef02fbe`: `PickTowerLinkedPropertyTests` y `RackCadPickTowerLinksTests*`.

**Validación (P03)**
- Ciclos: `ProjectVariablesBatch` (`ExpressionDiagnosticCode.Cycle`) y `ProjectVariableMutationPreflight`.
- Unidades: ADR-0080.
- Límites: `LinkedPropertyDomains`.
- Pruebas: `ProjectVariablesDocumentTests` y `ExpressionSyntaxGrammarTests`.

**Propagación (P04)**
- Racks afectados: `LinkedVariableRacks` y `ProjectVariableConsumerDiscovery`.
- BOM: `IRackKindHandler.BuildBom(..., projectVariables)`.

**Biblioteca de variables (P05)**
- `ProjectVariablesLibrary`, con `LibraryImportStatus`, `LibraryConflictChoice` y `ProjectVariablesLibraryExport.AddedDependencies`.
- Interfaz: `VariablesPageViewModel.Library.cs`.
- Pruebas: `ProjectVariablesLibraryTests` y `VariablesLibraryPageTests`.

**Plantillas de dibujo (P06 y P07)**
- Registro: `DrawingTemplatesDocument` y `DrawingTemplatesRegister`, con Cabeceras, Sistemas y Vinculos (ADR-0061, ADR-0066 y ADR-0070).
- Editores: `SelectiveEditorViewModel.Templates.cs` y `.Systems.cs`, `DynamicEditorViewModel.Templates.cs`, `PushBackEditorViewModel.Templates.cs` y la página `TemplatesPageViewModel` (`TemplateUpdateRow`).
- Mezzanine: `DrawingTemplatesRules` y `SystemTemplatesViewModel.MezzaninesText`.
- Pruebas: `SelectiveTemplatesEditorTests`, `RackCadTemplatesPageTests`, `RackCadSystemTemplatesPageTests` y `RackCadTemplateLinksTests`.
- PIC: `PickTowerCabeceraTemplate`, con `PickTowerTemplateTests`.
- VIG: `SteelBeamTemplates` y `SteelBeamTemplateDocument`.

**Biblioteca de diseños (P08)**
- `RackCadLibraryViewModel.KindOrder`, `RackCadWindowViewModel.OpensHere`, `OpenDesignAsNewRack` y `StartSaveToLibrary`.
- `RackProjectStore.Save` (`RefuseStructuralInTheLibrary` y `LeaveLinksInTheDrawing`) y `RackProjectStore.Load`, que limpia los `ValueLinks`.
- Pruebas: `DynamicLibraryLinksTests` y los parciales `*.Lib.cs` de `RackCadUtilitiesTests`, `RackCadPushBackEditorTests`, `RackCadCamaWindowTests` y `RackCadCantileverWindowTests`.

**Duplicar (P09)**
- `IRackKindHandler.RestampDesign`, con un manejador por tipo en `src/RackCad.Plugin/KindHandlers/`, y `RackDuplicarCommands`.
- Prueba: `RackCadDraftLinkedCopyTests`.
- Mezzanine: `MezzanineEditing.DuplicateFrame`.

**Guardar y reabrir (P10)**
- Pruebas: `RackCadDraftReopenTests` y las de ida y vuelta de vínculos en Core.
- PB2: `PushBackComposite*Tests`.
- PIC: `EveryFieldTakesWhatItsVariableGivesAndKeepsItInTheDrawing`.
- VIG: `SteelBeamDoorTests.EveryValueOfABeamIsStoredAndReadBack`.

## 4. Pasos de reproducción para las brechas

Se hacen en AutoCAD 2025, sobre una copia del DWG y con el DLL Debug del SHA indicado (`docs/guias/validacion-manual-autocad.md`).

- **A1 (MEZ sin variables).** En `aa6b06bf0`, crear una variable de número en «Variables». Abrir «Nuevo › Mezzanine» e intentar escribir `=` y la variable en una altura o una separación: el campo no ofrece vínculo. Después cambiar la variable que gobierna un frente de un Selectivo usado como origen de un tipo de frente. Volver al mezzanine: sus niveles no cambian hasta que se vuelve a tomar la fuente.
- **A2 (MEZ fuera de «Actualizar todo»).** Abrir un mezzanine existente y modificarlo sin pulsar «Actualizar». Modificar también un Selectivo y pulsar «Actualizar todo»: la lista de resultados no incluye el mezzanine, que sigue modificado.
- **A3 (VIG).** En `da6f3ca6a`, abrir «Nuevo › Viga» y buscar «Variable…» o `=` en el largo o en el perfil: no existe. Abrir una viga existente, modificarla y pulsar «Actualizar todo»: la viga no aparece.
- **A4 (CAB en biblioteca).** En «Biblioteca», elegir un diseño de tipo Cabecera y pulsar «Abrir». La ventana avisa de que abre el editor clásico y que bloquea AutoCAD. En el editor de una cabecera de la ventana, «Más» no ofrece «Guardar en biblioteca…».
- **M1 y M2.** En «Biblioteca», el filtro «Sistema» no tiene Mezzanine ni (en `a3ef02fbe`) Torre de picking, y sus editores no tienen «Guardar en biblioteca…».
- **M3 y M4.** En un Cantiléver, una cama suelta o una cabecera suelta no hay selector de plantilla. Falta comprobar si la página «Plantillas», en «Dónde se usa», llega a listar racks de esos sistemas: no lo verifiqué.
- **M5.** Modificar un mezzanine existente y, desde otra sesión o a mano, cambiar su bloque en el dibujo. La página no marca «El dibujo cambió» y no ofrece «Descartar», solo «Deshacer» y «Volver al ejemplo».
- **B4.** Con un mezzanine, una torre o una viga abiertos en el dibujo A, pasar al dibujo B y volver. Comprobar que la página no enseña ni escribe el rack del otro dibujo.

## 5. Diferencias de diseño legítimas

Estas diferencias son intencionales y no se cuentan como brecha:

1. **El mezzanine toma niveles por copia.** Un tipo de frente guarda `SourceLevels` y su `MezzanineLevelSource` (ADR-0077: el mezzanine es racks). Una plantilla de frente lo lleva consigo cuando se abre en su página, y la página «Plantillas» lo dice (`MezzaninesText`). Es coherente con ADR-0061 §1: cada rack lleva su copia.
2. **Una cabecera estructural no entra en la biblioteca** (ADR-0054, `RefuseStructuralInTheLibrary`), porque los editores clásicos también abren ese archivo. Afecta a SEL, DIN y PB.
3. **Una sola plantilla de cabecera para todo el rack en DIN y PB.** El Owner eligió «Todo el rack», y la plantilla por cabecera quedó descartada por ahora (`ideas-futuras`, «Elegir la plantilla cabecera por cabecera en Dinámico y Push Back»).
4. **Las páginas propias (MEZ, PIC, VIG) tienen una sola instancia.** No usan «Borrador N». Es un patrón distinto, no una omisión, pero obliga a verificar U09 (B4).
5. **Las plantillas guardan solo números en la copia de cada rack.** Los vínculos de la plantilla viven en el registro del dibujo (ADR-0066 §1-2), y la biblioteca guarda las fórmulas por nombre (ADR-0057). Al abrir un diseño de la biblioteca, `RackProjectStore.Load` limpia los `ValueLinks` y vuelve a teclear las fórmulas.
6. **CAN y CAM sin plantillas de cabecera.** Sus estructuras no usan la cabecera de rack. La falta de **otro** tipo de plantilla de configuración sí cuenta como F (M4) mientras no haya una decisión.

## 6. Criterios N agrupados

- **COL (todas las filas):** no hay módulo en `aa6b06bf0`, `a3ef02fbe` ni `da6f3ca6a`. I-88 D-08 y D-10 dejan la página «Columna» para después de la viga.
- **P05 en MEZ y VIG:** no tienen campos que sigan variables. Exportar o importar variables no les afecta.
- **P07 en CAN, CAM y CAB:** no tienen plantillas que editar (ver P06 y M3/M4).

## 7. Método y límites

- Se usaron `git grep`, `git show` y `git ls-tree` sobre los tres SHA, sin checkout.
- Las cifras de `AutomationProperties.Name` y `ShowOnDisabled` son recuentos por texto en el XAML. Las celdas construidas en código (MEZ, VIG) heredan el nombre por estilo y pueden tener más.
- Una búsqueda vacía solo se marcó F donde se pudo contrastar con el símbolo positivo de otro sistema, como los enums `UpdateAllSystem`, `KindOrder`, `OpensHere` y `KeepsLinksInTheDesign`.
- No se arrastra a `main` ninguna conclusión sobre PIC o VIG.
