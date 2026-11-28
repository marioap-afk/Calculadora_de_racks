# I-71 — Evidencia de la unidad (cotas por vista de Dinámico en la ventana RackCad)

Unit / Initiative / Workflow: `I-71` / I-71 / V2. Claim-Id `482680c8-2388-48cd-b93a-81ba31e31370`.
Reclamo `93e6780ab691f0084830683d7add30ceb4033546`, base `origin/main` `c8a5273d2b8e6ac3ed6eef6642aa3227f0ad0374`; bootstrap `c3d2e883`.

Cada afirmación se etiqueta `MEASURED`, `RECONSTRUCTED`, `INFERENCE` o `UNKNOWN` (LIFECYCLE §4).

## 1. Reclamo y clasificación

- MEASURED: `git fetch` el 2026-11-28; `origin/main` = `c8a5273d` (la base auditada de la orden; no avanzó). `I-71` sin rama, contrato,
  evidencia ni tag en `origin` antes del reclamo; el push del reclamo fue aceptado sin force (`[new branch]`).
- MEASURED: `integration/I-56` es un tag anotado con `WORKFLOW_V2_EFFECTIVE_SHA` y la pausa registrada como terminada
  (`end=2026-09-17T22:30:00Z`).
- **Clasificación T7**: unidad nueva posterior a la activación, base que contiene el SHA efectivo, sin pausa, que consume un diseño V1
  integrado (I-50) fuera de I-49/I-52/I-55. V2 con contrato y Freeze delta propios; I-50 no se reescribe.
- Sesión: `claude-opus-5-5`, effort `xhigh` (observado con `get_session("self")`).

## 2. Discovery delta (DC-01..09 sobre `c8a5273d`)

Fuente V1 consumida: I-50 (ADR-0035 aceptado; [contrato](../../initiatives/I-50-cotas-independientes-por-vista.md)). No se reabre ninguna
decisión de I-50: el delta solo mide la superficie que falta.

**DC-01 Comportamiento actual.** MEASURED.
- `src/RackCad.UI/VentanaRackCad/DynamicEditorView.xaml`, expander `PostExpander` («Poste y anotaciones», `IsExpanded="False"`): contiene
  `PostFields` (escala de texto) y las casillas «Numerar frentes», «Numerar niveles», «Colocar nombre de rack». **No** hay «Cotas» ni
  «Mostrar cotas en» (búsqueda de `Dimension` en `DynamicEditor*`: solo `CaptureScalars`/`RestoreScalars` del ViewModel).
- Selectivo (`SelectiveEditorView.xaml` 430-437, `SelectiveEditorViewModel.cs` 1135-1150 y 2257-2267) y Push Back ofrecen ambos controles.
- Un Dinámico nuevo (`DynamicDraftEditor` ctor + `CreateNew`) nace con `Annotations = new DynamicAnnotationOptions()`:
  `Dimensions = None`, `DimensionViews = null`. Solo las casillas no producirían cotas.
- Semántica de «tocado» en las referencias (AR-07): la ventana Selectivo compara el cambio neto con lo cargado
  (`SelectiveDraftEditor.SetDimensionViews`, 238-244); la ventana Push Back (`PushBackEditorViewModel`, 479-491) y el clásico Dinámico
  (`RackDynamicSystemWindow.xaml.cs`, 338-341, 375-383) marcan «tocado» hasta la siguiente carga. I-71 adopta la de Selectivo (la que
  nombra la orden), compatible con ADR-0035 §5 y `FromEditor`; la diferencia solo se ve en el dato (null frente a 7, mismo dibujo).

**DC-02 Dueños.** MEASURED.

| Regla / valor | Dueño | Gobierno |
|---|---|---|
| Detalle efectivo por tipo de vista | `DimensionViewPolicy.EffectiveDetail` (Application/Systems/Shared) | ADR-0035 §7 |
| Valor que guarda un editor | `DimensionViewPolicy.FromEditor` | ADR-0035 §5, §8 |
| Dato persistido | `DynamicRackDesign.DimensionViews` / `DynamicRackSystem.DimensionViews` | ADR-0035 §4 |
| Estado editable de la ventana | `DynamicDraftEditor.Annotations` (`DynamicAnnotationOptions`) | I-64 (borrador; ADR-0052) |

**DC-03 Persistencia.** MEASURED. `DynamicRackSystemDocument.DimensionViews : int?` (líneas 71, 123, 173, 228, 323): cast crudo, `null` no se
escribe. Sin cambio en esta unidad.

**DC-04 Camino.** MEASURED. casilla → `DynamicDraftEditor.Annotations.DimensionViews` → `DynamicDraftEditor.Recompose` →
`DynamicEditorDesignAssembler.BuildDesign` (línea 120, C-09) → `DynamicRackSystemResolver.Resolve` (línea 245, C-10) → `Design`/`System` →
`SnapshotForWrite` (JSON del proyecto ida y vuelta + resolución) → `RackDoorWrite(Design, System)` → `IRackCadRackDoorPort.RequestDynamicUpdate`
(Actualizar, Insertar vista e inserción nueva) → Plugin. Lectura: `RackCadWindowViewModel` 777 → `DynamicDraftEditor.LoadFrom` (línea 246).
Dibujo: `DynamicViewDecorations` (51 Frontal, 112 Planta, 191 Lateral). Otros consumidores de la misma `SnapshotForWrite` (AR-05), que
llevan la política por construcción: Actualizar todo (`RackCadWindowViewModel.UpdateAll.cs` 549-566), guardar en biblioteca
(`RackCadWindowViewModel.Utilities.cs` 245-252), el BOM del borrador (`RackCadWindowViewModel.Bom.cs` 240-244) y Duplicar
(`RackCadWindowViewModel.Drafts.cs` 451).

**DC-05 Lectores.** MEASURED (búsqueda de `DimensionViews` en `src/`): documento (5 sitios), assembler, resolver (2), decoraciones (3),
`AuthoredTypedValues` (comparación), `DynamicDraftEditor.LoadFrom`. El Plugin no lee el campo directamente. `LoadFrom` lo llaman
`RackCadWindowViewModel` (abrir del dibujo), `RackCadWindowViewModel.Drafts.cs` 260 (borrador nuevo desde un proyecto o la biblioteca,
`RackCadDraftSeed.FromProject/FromLibrary`; AR-06), `Discard` y `TakeDesignAsEdit` (copia de «Duplicar»). `MarkWritten`, `MarkInserted` y la
respuesta de escritura no lo llaman (AR-02).

**DC-06 Pruebas.** MEASURED. Política y transporte: `DimensionViewPolicyTests`, `DimensionViewsLegacyJsonTests`,
`DimensionViewsCopySitesTests`, `DimensionViewsNoneWinsTests`, `DimensionViewsPhysicalAndBomInvarianceTests`, `DynamicDimensionViewsTests`,
`DynamicDimensionViewsDocumentTests`, `DynamicDimensionViewsEndToEndTests`. Ventana: `RackCadDynamicEditorTests`,
`DynamicDraftEditorEquivalenceTests`, `RackInsertedViewDesignTests`. **Hueco**: ninguna prueba ejercita los controles de cotas del Dinámico en
la ventana soportada; `DynamicDimensionViewsWindowTests` prueba el clásico (Legacy) y se conserva.

**DC-07 Intersecciones.** MEASURED. `origin/feature/selectivo-catalogo-componentes` = `b8ee58fa` (I-69) y
`origin/architecture/workspace-persistente-rackcad-t6-lg` = `e05c21cf` (Largueros), iguales a las puntas observadas por la orden; ninguna
toca `VentanaRackCad/Dynamic*`, `DynamicDraftEditor`, sus pruebas ni la guía (`git diff --name-only <merge-base> <rama>`). Tampoco
`portabilidad-coordinador-principal`, `placedclone-copia-anotaciones` ni `rackmirror-espejo-semantico`.

**DC-08 Fundaciones.** MEASURED. Entrada `DimensionViews` de `FOUNDATIONS.md`: autoridad, persistencia y pruebas coinciden con código y
ADR-0035 en la base. Borrador de la ventana (I-64): `SnapshotForWrite` serializa y resuelve una copia (líneas 425-438).

**DC-09 Materialidad.** M-01..M-08 **no activados**: la autoridad sigue en `DimensionViewPolicy` y el diseño (M-01); sin DTO ni wire nuevos
(M-02); el comportamiento cambia solo en lo pedido y los documentos existentes conservan su dato (M-03); un fallo de recomposición se trata
como el de cualquier otro campo (M-04); sin contratos, puntos de extensión ni mecanismos nuevos (M-05..M-07); ADR-0035 se consume sin
reinterpretarlo (M-08). **Arquetipo propuesto: EXTENSION** (el de la orden).

**EXP.** Ninguna activada. EXP-01: la guía §5.8 describe «Mostrar cotas en» como del editor sin distinguir clásico y ventana; es
descriptivo (clase B, confirmada por el Architect en AR-14) y se corrige con la nota de uso permitida. EXP-02: una sola autoridad
(`DimensionViewPolicy` y el diseño). EXP-03: el camino legacy (`null`) y la persistencia se localizan desde el Core (DC-03, DC-04). EXP-04:
el contrato consumido (`DimensionViews` del diseño) no cambia; sus consumidores fuera del Dinámico no se tocan. EXP-05: el hueco de DC-06
se cubre con la matriz invariante→prueba del Freeze delta. EXP-06: el fallo se trata por `Apply` como cualquier campo (rechazo visible y
rollback). EXP-07: ninguna rama activa toca la autoridad. EXP-08: ninguna deuda que el cambio haga visible; ocultar las cotas de Planta
desde la ventana puede reducir la huella que `RACKLAYOUT` mide, consecuencia aceptada por ADR-0035 y registrada en la guía §5.8. EXP-09:
DC-09 sin UNKNOWN. Pregunta expresa (qué debió activarse): ninguna adicional, respondida por el Ejecutor. **Revisión del Coordinator sobre
este Discovery delta: pendiente** (se entrega con el paquete; AR-13).

## 3. Freeze delta y revisión del Architect

- Borrador del Freeze delta: `1908a13d` (`docs/initiatives/I-71-freeze-delta.md`). Revisión del Architect, acuerdo y commit de Freeze:
  [decisiones](../decisions/I-71.md) §2.

## 4. RED → GREEN del gate único

Clases de RED del Freeze delta §5 (versión 2, AR-01). Todo MEASURED con SDK 8.0.423; los esqueletos y sabotajes son temporales, no
versionados, y el archivo se restauró byte a byte (md5 `e9496125…` antes y después).

**Conductual (UI)**, sobre el producto de la base:

| Ronda | Selección | Resultado |
|---|---|---|
| commit `6f66ad9a` (pruebas sobre la base) | los 7 métodos de entonces | 7 seleccionadas, 7 fallan: «Cotas»: 0 listas / «Mostrar cotas en la …»: 0 casillas en «Poste y anotaciones»; la comprobación de que el expander abre plegado pasa |
| pruebas de la versión 2 (con `src` de la base apartado por `git stash`) | los 2 nuevos de AR-02 y los 2 ampliados de AR-03 | 4 seleccionadas, 4 fallan por controles ausentes |

Las pruebas UI se conducen por los controles reales de `DynamicEditorView` (binding incluido) y solo usan API de la base.

**Core sobre la base**: no compila (22 errores `CS1061` únicos, todos `SetDimensionViews` / `ShowsDimensions` ausentes; ningún otro error).
Ese RED es de compilación, así que se mide además sobre un **esqueleto** y con **sabotajes** (selector
`FullyQualifiedName~RackCad.Tests.DynamicDraftDimensionViewsTests`, 27 pruebas):

| Variante de `DynamicDraftEditor.cs` | Resultado | Lo que demuestra |
|---|---|---|
| implementación (exploratoria: producto sin commitear, antes del Freeze; AR-17) | 27 pasan | referencia de las variantes; el GREEN que cuenta es el de §5 |
| esqueleto: `SetDimensionViews` sin efecto, `ShowsDimensions` = `false` | 26 fallan; pasa solo `TheBoxesChangeNeither…(True, True, True)` | T-02, T-04 (edición), T-05, T-08 y la precondición de T-03/T-09; con las tres casillas el diseño es el legacy por definición |
| S1: `null` → 7 al cargar en `Annotations` (no en la referencia) | 1 falla: `ALegacyNullStaysNull…` (`Assert.Null`) | guarda de T-03 |
| S2: «Ninguna» borra la política al recomponer | 1 falla: `NoneWinsWithoutChanging…` | guarda de T-05 |
| S3: la casilla mueve la geometría (`PalletDepth`) | 8 fallan: `TheBoxesChangeNeither…` (`Strings differ`) | guarda de T-09 |
| S4: la casilla borra el estilo | 9 fallan: los 8 de T-09 y `NoneWins…` | guarda de estilo (T-05, T-09) |
| S5: normalizar un valor presente al cargar (`& 7`) | 4 fallan: `APresentValue…` con 13, -1, -8 e `int.MinValue` | guarda de la ida y vuelta de T-04 |

**Oráculo del rollback** (E-09), exploratorio (producto sin commitear, antes del Freeze; AR-17): quitar
`_editor.Annotations.DimensionViews = s.Views;` de `RestoreScalars` hace fallar
`DiscardTheWriteInProgressAndARefusedRecompositionLeaveTheDetailAndThePolicyAsTheyWere` (`Assert.Null() Failure`); restaurada, pasa. Se
repite sobre el commit del gate en §5.
