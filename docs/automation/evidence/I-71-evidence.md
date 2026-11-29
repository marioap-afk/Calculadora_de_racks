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

## 5. Ronda del Candidato — SHA del gate `034a26f8323b8e1944cfeb4259dc41e9e28975fd`

Base `origin/main` `c8a5273d` (sin avance; fetch 2026-11-28T22:2xZ y 22:57Z). Diff `c8a5273d..034a26f8`: solo los archivos permitidos por la orden
(`DynamicEditorView.xaml`, la clase `DynamicEditorViewModel`, `DynamicDraftEditor.cs`, las dos pruebas, la guía §5.8 y los documentos propios).

```text
Candidate SHA:        034a26f8323b8e1944cfeb4259dc41e9e28975fd   (CANDIDATE-READY; FINAL_CANDIDATE_SHA no declarado, ver READY)
Arbol limpio:         SI   (git status --porcelain = 0 antes y despues de cada corrida contada)
SDK resuelto:         8.0.423 (%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe)
Core Full local:      PASS  19694 superadas, 0 fallos, 403 omitidas, 20097 total (22:49:38Z-22:55:29Z, 5 m 32 s)
UI Full local:        PASS  3417 superadas, 0 fallos, 48 omitidas, 3465 total (22:38:38Z-22:49:24Z, 10 m 32 s)
Debug UI build:       PASS  0 errores, 0 avisos
Debug Plugin build:   PASS  0 errores, 0 avisos (22:56:31Z)
CI exact SHA:         run 46196862207, event=push, ref=refs/heads/fix/dinamico-cotas-por-vista-ventana, head_sha=034a26f8
                      attempt 1: UI Tests FAILURE (6 pruebas de binding, ver abajo); Tests, Build UI, Build Plugin success
                      attempt 2 (rerun del job fallido): los 4 jobs success
Owner validation:     required; pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json)  SHA-256 68FE02C3C1A59FF69AF10E2719AD81199613852B25143D6700336D247C09E029
```

- Una Core Full anterior sobre el mismo SHA (22:30:20Z-22:37:37Z, 19694/0/403) **no cuenta**: el árbol quedó sucio durante la corrida por una sonda
  temporal de diagnóstico en `tests/RackCad.UI.Tests` (invalidador «árbol sucio»).
- **Focales sobre el SHA, árbol limpio**: Core `FullyQualifiedName~RackCad.Tests.DynamicDraftDimensionViewsTests` 27/27; UI, los 9 métodos de
  `RackCadDynamicEditorTests.Dimensions.cs` 9/9. Relevantes (exploratorias, antes del commit): Core 787/787, UI 120/120.
- **Oráculo del rollback sobre el SHA** (AR-17): con `_editor.Annotations.DimensionViews = s.Views;` quitado, la prueba del rollback falla
  (`Assert.Null() Failure`); restaurado el archivo (md5 `3aa6466a…` igual) y el árbol limpio.

### 5.1 No determinismo del job UI Tests (attempt 1)

- MEASURED: las 6 pruebas que fallaron son **las mismas 6 y con el mismo texto** que I-70 registró en su §9.4 («BindingExpression path error: 'Error'
  property not found…»): `SelectiveSafetyTabTests.The_safety_tab_is_built_with_no_binding_error_…`, `RackCadPushBackEditorTests.TheEditorViewHasItsFiveTabs…`,
  `.TheSafetyTabOfATwoSidedPushBackShowsTheBotasOfSideB`, `.TheSafetyTabOfPushBackShowsItsColumns…`, `RackCadSafetyPanelTests.Selectivo_…` y `.Dinamico_…`.
  I-71 no toca ninguno de esos archivos ni de sus vistas.
- MEASURED: una sonda temporal (no versionada, ya borrada) con el oyente de `PresentationTraceSources.DataBindingSource` alrededor de los 9 escenarios
  de I-71 registró **0 errores de binding** en cada uno. La UI Full local del mismo SHA y el attempt 2 del CI pasaron.
- MEASURED: esta vez ocurrió en el CI, sin control de pantalla; la hipótesis de I-70 (el acceso de computer-use) no lo explica sola.
- INFERENCE (no demostrada): las 6 pruebas construyen la tabla de seguridad, y `RackCadSafetyTableView.xaml:74` tiene
  `<TextBlock DataContext="{Binding Length}" Text="{Binding Error}">`, que emite un error transitorio si `Text` se evalúa antes que su propio
  `DataContext`; sería un defecto latente de esa vista, fuera del alcance de I-71 (archivo no permitido). Hallazgo para `docs/ideas-futuras.md` en el cierre.
- **Decisión pendiente** (READY-05): por la regla de fallo repetido, el Ejecutor **no** aplica por analogía la aceptación del Owner en I-70 («Acepta la
  2.ª y sigue»); el attempt 2 en verde es una señal de no determinismo (AGENTS.md, «Mismo SHA, misma clase, mismo entorno, resultados incompatibles»), no
  una equivalencia. Decide el Coordinator (o el Owner).

### 5.2 READY-01..09 (estado real)

| ID | Estado | Nota |
|---|---|---|
| READY-01 | cumplido | Freeze delta congelado (`e1c160ed`; versión acordada `33f19b84`, blob `9eb2b49e`); sin diferimientos |
| READY-02 | **pendiente** | el gate tiene su evidencia sobre `034a26f8`, pero su GATE PASS (revisión del diff contra el Freeze) es del Coordinator; D-01 abierta |
| READY-03 | **pendiente** | sin REQUIRED abiertos ni discrepancia A; quedan dos decisiones: D-01 y el no determinismo de §5.1 |
| READY-04 | cumplido | fetch y preflight a las 22:57Z: `origin/main` = `c8a5273d`, I-69 `b8ee58fa` y Largueros `e05c21cf` sin cambio; no hace falta rebase |
| READY-05 | **pendiente** | focales y relevantes verdes; CI del SHA: attempt 1 rojo, attempt 2 verde (§5.1) |
| READY-06 | **pendiente** | conformidad del Architect: ver decisiones §4; la del Coordinator no ha ocurrido |
| READY-07 | cumplido | árbol limpio; HEAD del producto `034a26f8` |
| READY-08 | cumplido | OV-1..OV-4 asignados a I-71 y preparados para este SHA (ficha §6) |
| READY-09 | cumplido | blob acordado `9eb2b49e` = blob en `33f19b84`; `e1c160ed` solo cambia `Frozen`; el Freeze no cambia después; sin A-n |

`FINAL_CANDIDATE_SHA` **no se declara** mientras READY-02, 03, 05 y 06 estén pendientes. Si se cumplen sin cambiar el SHA, `034a26f8` pasa a ser el
Candidato final y la evidencia de esta sección se reutiliza por SHA exacto (misma clase, alcance y propósito; sin invalidantes).

## 6. Owner Validation — identidad y ficha

```text
FINAL_CANDIDATE_SHA:   034a26f8323b8e1944cfeb4259dc41e9e28975fd (cuando se declare; hoy CANDIDATE-READY)
DLL Debug:             D:\w71\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
Fecha del DLL:         2026-11-28 16:56:31 (local) / 2026-11-28T22:56:31Z, 495616 bytes
InformationalVersion:  1.0.0+034a26f8323b8e1944cfeb4259dc41e9e28975fd
SHA-256 del DLL:       9491F43BFA3AE15B63F420F0AB33BE19C5A46E8AAB8D0EB6499E1D685EE8248C
RackCad.UI.dll:        1.0.0+034a26f8… SHA-256 375E619EA365C51FA154612408E49B6D77203DAA3400668488BA14DD5A6ABC2A
AutoCAD:               AutoCAD 2025, R25.0.171.0.0 (acad.exe)
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg, SHA-256 68FE02C3C1A59FF69AF10E2719AD81199613852B25143D6700336D247C09E029
```

La ficha para el Owner (pasos y resultados de OV-1..OV-4 del Freeze delta §6) se entrega en el chat; el Owner solo anota lo que ve y firma.
Veredicto: **pendiente**. Ninguna prueba automatizada ni la validación histórica de I-50 lo sustituye.

## 7. Métricas

| Métrica | Valor |
|---|---|
| Arquetipo inicial / final | EXTENSION / EXTENSION; M-01..M-08 no activados |
| Rondas Discovery / EXP | 1 (delta) / 0 activadas |
| Rondas Architect / modo | 2 de diseño (R1 CHANGES REQUIRED, R2 AGREED) / SAME-SESSION ROLE, subagente de lectura |
| Gates totales / verificables | 1 / 1 |
| Full locales por Candidato | Core 2 (1 invalidada por árbol sucio), UI 1 |
| Intentos e invalidaciones de Candidato | 1 / 0 |
| Intentos CI del SHA y rojos no leídos | 2 attempts (1 rojo leído y diagnosticado) / 0 |
| Rondas Owner | 0 de política; OV pendiente |
| Desviaciones | D-01 (revisión del Coordinator del Discovery y la versión 2) |
| Invalidaciones de Freeze | 0 |
| Findings escapados después del merge | UNKNOWN (no integrada) |
| Duración activa del Owner | UNKNOWN |

### 6.1 Ficha de ejecución para el Owner (texto exacto entregado en el chat)

Antes de empezar: AutoCAD 2025 cerrado y vuelto a abrir; `NETLOAD` de
`D:\w71\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` (no cargar otro RackCad en esa sesión). Los datos de máquina (SHA, hashes,
versiones) ya los midió la sesión (§6); el Owner solo anota lo que ve y firma.

- **OV-1 — Nuevo.** `RACKCAD` → Nuevo → Dinámico. Pestaña Rack → desplegar «Poste y anotaciones» (debe abrir plegado). Comprobar: «Cotas» =
  Ninguna y las tres casillas Frontal, Lateral, Planta marcadas. Elegir **Estándar**, desmarcar Lateral y Planta (solo Frontal). «Insertar en el
  dibujo…» con Frontal · salida, Frontal · entrada, un Lateral y Planta. **Esperado:** solo las dos frontales tienen cotas.
- **OV-2 — Actualizar y vista nueva.** En el mismo rack: marcar solo **Lateral** y Actualizar. **Esperado:** frontales y planta sin cotas, el
  lateral con cotas. «Insertar vista…» con otro corte lateral y otra frontal. **Esperado:** el corte nuevo con cotas y la frontal nueva sin
  ellas. Cambiar «Numerar frentes» y Actualizar otra vez. **Esperado:** la selección de casillas sigue igual y el dibujo también.
- **OV-3 — Reapertura y precedencia.** Guardar, cerrar y reabrir el DWG; abrir el rack desde la ventana RackCad. **Esperado:** «Cotas» = Estándar,
  solo Lateral marcada, y el estilo de las cotas se ve igual. Elegir **Ninguna** y Actualizar. **Esperado:** ninguna vista tiene cotas y las
  casillas siguen como estaban (solo Lateral).
- **OV-4 — Legacy e invariancia.** Abrir un Dinámico sin `DimensionViews` que tenga **frontal, lateral y planta dibujadas** (dibujado antes de
  I-50, o creado en la ventana sin tocar sus casillas). **Esperado:** las tres casillas marcadas. Anotar `RACKBOMTOTAL`. Cambiar solo «Cotas»
  (Ninguna → Estándar, o Estándar → Detallado) y Actualizar. **Esperado:** los tres tipos de vista con cotas al nivel elegido. Desmarcar
  Planta y Actualizar. **Esperado:** solo la planta pierde sus cotas; `RACKBOMTOTAL` y la geometría iguales a antes. (El dato `null` conservado
  no se ve en AutoCAD: lo cubren T-03 y S1.)

Registro por punto: PASS / FAIL con lo observado; firma del Owner con fecha.

## 8. Declaración del Candidato final

Tras la resolución del Coordinator ([decisiones](../decisions/I-71.md) §5) y el fetch de las 23:1xZ (`origin/main` = `c8a5273d2b8e6ac3ed6eef6642aa3227f0ad0374`, sin
avance), READY se completa sin cambiar el SHA de producto:

| ID | Estado |
|---|---|
| READY-01 | cumplido (§5.2) |
| READY-02 | cumplido: GATE PASS del Coordinator sobre `034a26f8`; D-01 resuelta (revisión posterior al Freeze, cronología conservada) |
| READY-03 | cumplido: sin REQUIRED, discrepancia A ni decisión pendiente; READY-05 decidido por el Coordinator |
| READY-04 | cumplido: `origin/main` sin avance, sin rebase |
| READY-05 | cumplido por decisión del Coordinator: attempt 2 del run `46196862207` (push, `refs/heads/fix/dinamico-cotas-por-vista-ventana`, head_sha `034a26f8`, 4 jobs success); attempt 1 rojo registrado en §5.1 |
| READY-06 | cumplido: Architect CONFORMING (decisiones §4) y Coordinator CONFORMING (decisiones §5) |
| READY-07 | cumplido: producto en `034a26f8`, árbol limpio |
| READY-08 | cumplido (§5.2) |
| READY-09 | cumplido (§5.2); el Freeze no cambió después de `e1c160ed` |

```text
FINAL_CANDIDATE_SHA:  034a26f8323b8e1944cfeb4259dc41e9e28975fd
Owner validation:     pending
```

`FINAL_CANDIDATE_SHA` es el SHA de **producto**. La punta de la rama es documental (commits posteriores que solo tocan `docs/automation/`) y no es el
Candidato. La evidencia de §5 se reutiliza solo porque recae sobre ese SHA exacto, con su clase, alcance y propósito, y sin invalidantes: SDK
8.0.423 sin cambio, árbol limpio al producirla y, para el smoke, la misma versión de AutoCAD y la misma biblioteca de bloques (§6).

## 9. Smoke técnico en AutoCAD sobre `FINAL_CANDIDATE_SHA` (ejecutado por el Ejecutor)

Por orden del Owner/Coordinador del 2026-11-28, el Ejecutor ejecutó la ronda única OV-1..OV-4 con el acceso a AutoCAD concedido por el Owner al
inicio de la sesión. **No es la aceptación del Owner**: Owner Validation sigue `pending` hasta su confirmación explícita.

```text
Fecha y zona:          2026-11-28, 17:44-18:22 hora local (UTC-6)
Operador:              Ejecutor I-71 (Claude, sesión de escritorio, control de pantalla de AutoCAD); el Owner podía observar
Commit:                FINAL_CANDIDATE_SHA 034a26f8323b8e1944cfeb4259dc41e9e28975fd
Worktree:              D:\w71 (punta documental de la rama posterior; el DLL no se recompiló)
DLL cargado:           D:\w71\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll (NETLOAD, «Load Once»)
InformationalVersion:  1.0.0+034a26f8323b8e1944cfeb4259dc41e9e28975fd (antes y después del smoke)
SHA-256 del DLL:       9491F43BFA3AE15B63F420F0AB33BE19C5A46E8AAB8D0EB6499E1D685EE8248C (antes y después)
Otra versión cargada:  ninguna (sin bundle en ApplicationPlugins, sin Applications\RackCad en el registro, Startup Suite vacía);
                       módulos RackCad del proceso acad.exe: solo los cuatro de D:\w71
AutoCAD:               AutoCAD 2025 R25.0.171.0.0, arrancado limpio para el smoke (no había otra instancia)
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg, SHA-256 68FE02C3C1A59FF69AF10E2719AD81199613852B25143D6700336D247C09E029
DWG de prueba:         D:\i71-smoke\ov-i71-nuevo.dwg (OV-1..OV-3) y D:\i71-smoke\ov-i71-legacy.dwg (OV-4), creados para el smoke con la
                       plantilla por defecto acadiso.dwt; ningún documento del Owner se abrió ni modificó
```

**Método.** Cada paso se hizo en la ventana RackCad (Rack › «Poste y anotaciones», Actualizar, Insertar vista, Insertar en el dibujo). El resultado
se midió además por COM de solo lectura (`views.ps1`, en el scratchpad de la sesión): por cada vista del rack, el número de cotas de su
definición, `Dimensions`, `DimensionViews` y `DimensionStyle` del diseño embebido, y una firma física de las piezas (sin cotas ni textos, con los
anidados recorridos). Las lecturas y las capturas se guardan en `D:\i71-smoke\evidencia\` (no se versionan: el repositorio es público y las
capturas muestran datos de la cuenta del equipo).

| OV | Resultado | Observación (medida) |
|---|---|---|
| OV-1 | **PASS** | Rack › «Poste y anotaciones» abre plegado; «Cotas» = Ninguna y Frontal, Lateral y Planta marcadas. Con Estándar y solo Frontal, «Insertar en el dibujo…» con salida, lateral (poste 1), planta y entrada: `DimensionViews=1`, `Dimensions=2` en las 4 vistas; cotas: salida 6, entrada 6, lateral 0, planta 0 |
| OV-2 | **PASS** | Solo Lateral y Actualizar: `DimensionViews=2`; lateral 13 cotas, frontales y planta 0. Insertar vista con el corte del poste 2 y otra frontal de salida: corte nuevo 13 cotas, frontal nueva 0. «Numerar frentes» y Actualizar: 6 vistas redibujadas, selección intacta (laterales 13, frontales y planta 0) |
| OV-3 | **PASS** | QSAVE, CLOSE y reapertura: el DWG conserva `DimensionViews=2`, `Dimensions=2` y estilo `null` (automático) en las 6 vistas; «Editar aquí» muestra Estándar y solo Lateral. «Ninguna» y Actualizar: 0 cotas en las 6 vistas, `DimensionViews=2` conservado y la casilla Lateral sigue marcada |
| OV-4 | **PASS** | Dinámico creado en la ventana sin tocar casillas ni «Cotas», insertado con frontal, lateral y planta: `DimensionViews` **ausente**, `Dimensions=0`. Releído del dibujo: tres casillas marcadas. BOM base: 1 rack, 96 componentes, 203 piezas, 11 partidas. Solo «Cotas» → Estándar y Actualizar: frontal 6, lateral 13, planta 10 cotas, y `DimensionViews` **sigue ausente** en el DWG. Planta desmarcada y Actualizar: `DimensionViews=3`, planta 0 cotas, frontal 6 y lateral 13; firmas físicas de frontal y planta idénticas a las de antes y la del lateral idéntica línea a línea salvo el sufijo `_1` de 7 definiciones anidadas; BOM recalculado: 96, 203 y 11, igual que la base |

**Notas de diagnóstico** (no cambian el resultado):

- Una lectura COM tomada justo después de Actualizar contó 5 cotas en la frontal; releída a los pocos segundos tenía las 6 de antes (204, 50, 53.494,
  6.605, 72 y 72). Es una lectura transitoria tras la redefinición, ya conocida en la operación por COM; las mediciones finales se tomaron con
  espera.
- La firma física por nombres de bloque varía entre redibujos porque las definiciones anidadas alternan sufijo (`DIN_…_Post_0` / `…_0_1`,
  `Cabecera F54 A204` / `…_1`, `Cama dinamica F1` / `…_1`). Es preexistente y ajeno a I-71: con los nombres normalizados la geometría es idéntica.
  Volviendo a marcar Planta, el diseño regresó a `DimensionViews` ausente (la referencia leída era `null`, E-05).
- El aviso no bloqueante de INSUNITS (I-05) apareció porque la plantilla por defecto es métrica; no afecta a las cotas por vista.
- Al terminar: `FILEDIA` restaurado a 1; los dos DWG de prueba guardados; AutoCAD queda abierto con ellos para que el Owner pueda revisarlos.

**Smoke técnico: satisfactorio (4/4 PASS).** Owner Validation: **pending** — se presenta al Owner para su aceptación explícita.

## 10. Owner Validation — veredicto

```text
Owner validation:      APROBADA (2026-11-28, declarada por el Owner en el chat: «Sí, la acepto»)
Sobre:                 FINAL_CANDIDATE_SHA 034a26f8323b8e1944cfeb4259dc41e9e28975fd
DLL:                   1.0.0+034a26f8…, SHA-256 9491F43BFA3AE15B63F420F0AB33BE19C5A46E8AAB8D0EB6499E1D685EE8248C
AutoCAD:               2025 R25.0.171.0.0
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg, SHA-256 68FE02C3C1A59FF69AF10E2719AD81199613852B25143D6700336D247C09E029
Escenarios:            OV-1..OV-4 (§9), ejecutados por el Ejecutor y revisados por el Owner
Duración activa del Owner: UNKNOWN (no declarada)
```

Decisión registrada en [decisiones](../decisions/I-71.md) §6. Siguen pendientes el cierre documental y la integración, que exigen orden de
integración (WORKFLOW §11.5).

## 11. Cierre documental e integración

- **Commit de cierre** (este): solo documentación desde el Candidato `034a26f8` (HANDOFF §1, §2, §4 y §5; ROADMAP, fila propia; contrato, estado;
  `ideas-futuras.md`, «I-71 — después del cierre»; esta sección). Su SHA, su CI y sus suites Full se registran en el cuerpo de commits posteriores y en
  el tag, nunca aquí (WORKFLOW §11.4).
- **Hallazgos fuera de alcance** transferidos a `docs/ideas-futuras.md`: el no determinismo de las seis pruebas de binding (con la sospecha de
  `RackCadSafetyTableView.xaml:74`), la semántica de «tocado» distinta en Push Back y el clásico, la falta de prueba propia de Actualizar todo y los
  sufijos de las definiciones anidadas.
- **FOUNDATIONS:** sin cambios; I-71 consume `DimensionViews` y la ventana sin extenderlas (DC-08).
- **Merge, CI posterior, cobertura del Candidato, limpieza:** en el tag `integration/I-71`.
