# I-74-L03 G2 — Mapa ejecutable: borrador, inserción y copia (Proposal V3-R1 §16.1)

**Estimación: ~935 líneas de `src` y ~3.650 de pruebas.** Cabe en el tope (1.000 / 5.750), pero `src` queda un 17 % por encima de lo estimado (800), con un
margen de 65 líneas. §6 fija un control intermedio al integrar la ola 1.

**Aceptado por el Coordinador con condiciones** (ronda 13, CD-L03-86 a 94; decisiones §22). Este texto ya lleva sus correcciones, marcadas con su ID. §7 conserva la
pregunta tal como se hizo; la respuesta está en §7.4.

## 1. Cabecera
- **Base del mapa:** `2aefb463` de `architecture/ampliacion-sistema-parametrico-l03` (G1 completo). Todas las líneas se midieron ahí.
- **Corrección posterior:** `778fa6ed` (CD-L03-82) cambia dos archivos de `src`. Sus citas llevan «(778)». Cierre de G1: `274618d1`, solo documentos.
- **Base del conteo:** el commit que abre G2 (`274618d1`). Se cuentan líneas añadidas, A-1 incluida.
- Nada se compiló ni se ejecutó para este mapa. Los «RED en S» son predicciones: hay que medirlos.
- **Autoridad:** Proposal V3-R1 congelada, ADR-0055, enmienda A-1 (blob `f6c1b808`) y decisiones §§15-21. Si una línea de aquí contradice la Proposal, manda
  la Proposal, salvo lo que §7 someta y se acepte.
- **Alcance de G2:** el catálogo sigue con **tres** filas. Ninguna fila real usa una familia: eso es G3. G2 abre los vínculos en un rack nuevo y en la copia,
  inserta con sello, confirma, ofrece «Volver a abrir» y lleva los avisos a sus portadores.
- **Antes del primer commit de producto:** las dos condiciones de cierre de G1 cumplidas y el aviso a Largueros dado (§5.1).

**Abreviaturas.** `A/`=`src/RackCad.Application/`, `P/`=`src/RackCad.Plugin/`, `U/`=`src/RackCad.UI/`, `T/`=`tests/RackCad.Tests/`,
`TU/`=`tests/RackCad.UI.Tests/`; `PV/`=`A/ProjectVariables/`, `SS/`=`A/Systems/Selective/`, `VR/`=`A/VentanaRackCad/`, `UV/`=`U/VentanaRackCad/`. «Window.X» =
`UV/RackCadWindowViewModel.X.cs`; «Editor.X» = `UV/SelectiveEditorViewModel.X.cs`.

**Vocabulario.** *Fila*: una propiedad vinculable del catálogo. *Contexto*: `SelectiveLinkedContext` (filas + productos). *Productos*: el `RackCatalog`.
*Portador*: el documento autorado que viaja con el borrador. *Foto*: lo que se toma del original al pulsar «Duplicar». *Sello*: el documento que se coloca y
la observación con que se acreditó.

**Tipos de prueba.** **C**: RED en S, por una aserción. **C\***: pasa o no existe en S; su RED se mide retirando la corrección (§5.3). **K**: caracterización,
verde antes y después. **(control)**: no puede dar RED; lleva su sabotaje.

**Reglas del RED.** Nunca por compilación ni por una excepción de S. Lo que puede lanzar se envuelve en `Record.Exception` y se afirma sobre el resultado. Una
teoría cuenta como un método; «×n» son sus casos.

### 1.1 Superficie S: firmas nuevas con la conducta de hoy
S compila, pasa todas las pruebas existentes y no toca el Plugin.

| API nueva | Qué hace en S |
|---|---|
| `SelectiveLinkedContext.Fields` | forma final (las filas con campo, por orden) |
| Formas con contexto de §2.3 | llaman a la de hoy e ignoran el contexto |
| `PlanNewRack(…, registry, name)` y su forma con contexto | ignora los dos; rechaza todo vínculo, como hoy |
| `SelectiveDoorInsertion.IsLinked` | `false` |
| `SelectiveDoorInsertion.WithMovedValue` | devuelve la misma respuesta |
| `SelectiveDoorInsertion.PlanCopy` | copia `From(diseño)`, sin vínculos, sin aviso y sin guarda |
| `ConfirmSelectiveInsertion(…, context, plan)` | ignora los dos |
| `VariablesDoorWritten.RegistryWritten`, `VariablesWritePlan.ChangesRegistry`, `WarningOf` | `false`; `false`; nulo |
| `SelectiveDraftEditor(SelectiveLinkedContext)`, `SetCarrier` | usa solo los productos; no hace nada |
| `SelectiveDraftSnapshot.Carrier/Products`, `SelectiveDoorWrite.Carrier/Products` | nulos |
| `SelectiveDraftEditor.HeightsNotice` | nulo |
| `SelectiveChangeReview.Blocks`, `.HeightsNotice`, `.Contained` | vacío; nulo; mide sin capturar |
| `SelectiveChangeState.Products` | se ignora |
| `ForNewRack(…, linked)`, `TakeDesignAsEdit(…, states…)` | ignoran lo nuevo |
| `SelectiveEditorViewModel.OffersReopen`, `ReopenBlockedText`, `WriteRefused` | `false`; nulo; dice el mensaje, como hoy |
| `RackCadDraftItem.CanReopen`, `RackCadDraftOpening.IsWaiting`, `ReopenDraft` | `false`; `false`; no hace nada |
| `RackCadWindowViewModel.LinkedContextOf` | existe y nadie lo usa |
| `SelectiveInsertionRequest` y `NewRackRequest` (sello y productos) | guardan lo que reciben; nadie lo da |
| `InternalsVisibleTo` de `A/RackCad.Application.csproj` a `RackCad.UI.Tests` | forma final (CD-L03-76; hoy `:11` solo admite `RackCad.Tests`) |

Convenciones de G1 que siguen: nombres de pruebas en español y mayúsculas en el núcleo, PascalCase inglés en `Workspace/` y en la UI; comentarios en inglés,
cortos; `\r\n` según `.gitattributes`.

### 1.2 Clases de prueba
Doce archivos nuevos, con su dueño en los títulos de §4. Se amplían cinco: `T/SelectiveChangeReviewTests.cs` (WP-R), `T/RegistryCommitAccreditationTests.cs` y
`T/Workspace/VariablesNoticesTests.cs` (WP-A), `T/SelectiveLinkedSourceGuardTests.cs` y `TU/Workspace/RackCadUpdateAllTests.cs` (WP-D).

## 2. Superficie de `src`
### 2.1 Archivos, cambio, dueño y líneas
«L»: líneas añadidas estimadas. INFERENCE: sale de leer el código, no de escribirlo.

| Archivo | Qué cambia | Dueño | L |
|---|---|---|---|
| `PV/SelectiveAuthoredAuthority.cs` | `ComparisonOptions` (`:86-90`) gana el conversor de fórmulas (A-1) | WP-0 | 5 |
| `PV/SelectiveLinkedContext.cs`, `A/RackCad.Application.csproj` | `Fields`; internos a `RackCad.UI.Tests` | S | 5 + 1 |
| `UV/RackCadWindowViewModel.cs` | tres líneas: `:508`, `:580`, `:909` (D-22) | S | 3 |
| `U/Systems/Selective/ISelectiveEditOutcome.cs`, `U/Editor/RackInsertionRequest.cs` | sello y productos opacos | S | 5 + 9 |
| `SS/SelectiveChangeReview.cs` | bloqueos solos, productos por lado, alturas sueltas, `Contained` | WP-R | 35 |
| `PV/LinkedPropertyReconciler.cs` | contexto en `:172, 187, 215, 253-254, 301-328` | WP-A | 14 |
| `PV/LinkedPropertyOptions.cs`, `PV/SelectiveBindingIntent.cs` | `ForProperty` (`:187-190`) y `Run` (`:138-158`) con contexto | WP-A | 8 + 6 |
| `PV/RecoveryAssessment.cs` | `Assess` con contexto (`:81-164, 185-186, 243, 293`) | WP-A | 8 |
| `PV/RegistryCommit.cs` | `:437-443` pide solo los bloqueos (CD-L03-83) | WP-A | 4 |
| `SS/SelectiveEditorOpen.cs`, `SS/SelectiveOpeningObservation.cs` | contexto en `:158-215` y `:47-67` | WP-A | 8 + 5 |
| `SS/SelectiveLibraryExport.cs`, `A/ComputedParameters/RackMetricRequest.cs` | contexto en `:61-78` y `:64-107` | WP-A | 5 + 8 |
| `VR/SelectiveReconciledSystem.cs` | filas del contexto en `:69-78` | WP-A | 8 |
| `VR/SelectiveDoorInsertion.cs` | plan con sello, plan de la copia, valor movido | WP-A | 155 |
| `VR/RackCadRackDoor.cs` | puerta con contexto; confirmaciones; miembros de las peticiones | WP-A | 62 |
| `VR/RackCadVariablesDoor.cs` | `RegistryWritten` y `WarningOf` | WP-A | 8 |
| `VR/SelectiveDraftEditor.cs`, `.AllPosts.cs`, `.Splits.cs` | portador, valores por fila, aviso de alturas | WP-B | 45 + 22 + 12 |
| `UV/SelectiveEditorViewModel.cs`, `.AllPosts`, `.Insert`, `.Drafts` | campo genérico, lectura del rack nuevo, oferta de reabrir | WP-B | 50 + 12 + 22 + 28 |
| `UV/SelectiveEditorViewModel.Restore.cs`, `.Safety.cs`, `.Seg.cs` | el aviso se añade, no se pisa (`:240`, `:491`, `:91`) | WP-B | 5 |
| `UV/SelectiveLinkedFieldItem.cs` | dominio de las opciones (`:372`); variable recién creada (`:395-396`) | WP-B | 12 |
| `UV/RackCadDrafts.cs` | estados nuevos del borrador y textos | WP-C | 40 |
| `UV/RackCadWindowViewModel.Drafts.cs` | espera, foto, copia y reapertura | WP-C | 190 |
| `UV/RackCadWindowViewModel.Variables.cs`, `.Selective.cs` | respuesta al borrador que espera; oferta (b); contexto | WP-C | 22 + 10 |
| `UV/RackCadWindowViewModel.NewRackProperties.cs`, `UV/RackPropertiesTabViewModel.cs` | filas de «Propiedades» en la foto | WP-C | 15 |
| `UV/RackCadWindowView.xaml` y `.cs` | **un botón** | WP-C | 10 |
| `P/RackSelectivoCommands.cs` | la carga sube; contexto en todas sus rutas | WP-D | 18 |
| `P/VentanaRackCad/RackCadRackDoorCommands.cs` | ABRIR, APLICAR, INSERTAR y NUEVO con contexto; sello | WP-D | 34 |
| `P/RackMenuCommands.cs` (`:210-222`), `P/Views/RackViewBatchProducts.cs` (`:28-49`) | sello y productos de la orden | WP-D | 3 + 8 |
| `P/Views/RackProjectionKindSessions.cs` (`:279`) | contexto | WP-D | 3 |
| `P/VentanaRackCad/RackCadVariablesDoorCommands.cs`, `RackCadUpdateAllCommands.cs` | `RegistryWritten`, `Warning`, contexto | WP-D | 3 + 9 |
| **Total** | Application 423 · csproj 1 · UI 433 · Plugin 78 | | **935** |

**De la allowlist, no cambian en G2:** `SelectiveLinkedProperties`, `SelectiveLinkedPropertyLabels`, `SelectiveLinkedPropertyKernel`, `LinkedPropertyDomains`,
`LinkedPropertyEditState`, `LinkedPropertyEditSession`, `BindingInspection`, `PlanReadSet`, `ProjectPropertyIds`, los cuatro archivos del lote de variables,
`SelectiveCabeceraHeightReview`, los planes de desviador y parrilla, `SelectiveSplitFitGuard`, `SelectiveSafetyView`, `RackCadUpdateAll.cs`,
`SelectivePalletDesignDocument.cs`, `VariablesPageViewModel.cs`, `ProjectVariableMutationExecutor`, `RackVariablesCommands` y `SelectiveKindHandler`. Si
alguno hace falta, se dice antes de tocarlo.

### 2.2 El contexto, ruta a ruta
| Ruta | De dónde sale |
|---|---|
| Ventana: borrador nuevo, copia, reapertura, rack del dibujo | `LinkedContextOf(_catalog())` |
| RACKSELECTIVOABRIR (`P/…/RackCadRackDoorCommands.cs:260-317`) | carga de la orden, antes de `AnswerForSelectiveOpen` |
| APLICAR e INSERTAR (`:324-401`, `:419-522`) | la carga que ya hacen; la firma con `catalog` no cambia |
| NUEVO (`:531-589`) | la carga de `:559`, una vez, antes del plan |
| Clásico: abrir (`P/RackSelectivoCommands.cs:76-77`) | la carga sube antes de `:77` |
| Clásico: insertar vistas (`:168-176`) | la carga de `:176` sube antes de `:168` |
| Clásico: actualizar (`:311-320`) | la carga de `:320` sube antes de `:311` |
| Clásico: `ApplyBinding` (`:524-545`) y `SerializeSelectiveDesign` (`:594`) | carga de la orden |
| Métricas (`RackMetricRequest.cs:87`) | el catálogo de la petición; sin productos, `CatalogUnavailable` antes de resolver |
| Planta del proyecto (`RackProjectionKindSessions.cs:279`) | el catálogo de la sesión |
| Biblioteca (`SelectiveLibraryExport.cs:61-78`) | argumento; sin productos no exporta |

### 2.3 Formas viejas: cuáles quedan sin nadie en `src/`
G1 dejó sobrecargas de una línea que pasan `WithoutProducts`. Al cerrar G2 **ningún archivo de `src/` las llama**, salvo la excepción de D-25.

| Forma sin contexto | Quién la usa hoy | Quién la deja |
|---|---|---|
| `Resolve(authored, vars)` | `SelectiveLibraryExport.cs:69` | WP-A |
| `ResolveAccredited(authored, read)` | `RackMetricRequest.cs:87`; `RackProjectionKindSessions.cs:279` | WP-A; WP-D |
| `ResolveAgainst(authored, registry)` | `LinkedPropertyReconciler.cs:215`; `SelectiveEditorOpen.cs:194` | WP-A |
| `WithDesign(design, id, name)` | `LinkedPropertyReconciler.cs:187`; `RackSelectivoCommands.cs:594` | WP-A; WP-D |
| `Link`, `Unlink` | `SelectiveBindingIntent.cs:157-158` | WP-A |
| `Execute(document, plan)` | `RackSelectivoCommands.cs:539` | WP-D |
| `InspectBinding`, `Probe`, `DiscoverConsumers` | `RecoveryAssessment.cs` | WP-A |
| `Reconcile(…)` de 6 | `RackCadRackDoor.cs:413`; `RackSelectivoCommands.cs:168, 311` | WP-A; WP-D |
| `SelectiveEditorOpen.Resolve`, `Observe`, `ForProperty` | puerta, clásico, opciones | WP-A; WP-D |
| `AnswerForSelectiveOpen`, `ConfirmSelectiveWrite`, `ConfirmSelectiveInsertion` | las órdenes de la puerta y «Actualizar todo» | WP-D |
| `Materialize`, `Assess`, `SelectiveBindingIntentPreflight.Run` | nadie o el clásico | WP-A; WP-D |

Las sobrecargas se conservan: las usan ~220 llamadas de pruebas. G-3 las prohíbe en `src/` (§4.6). Su única excepción (CD-L03-89) es **un archivo**
(`RackSelectivoCommands.cs`), **una llamada** (`ForProperty`) y **una propiedad** (`SelectiveVerticalClearance`), y dura mientras viva el pin G10-Legacy, no «hasta G3».

## 3. Contratos entre paquetes
Las firmas son literales y S las deja compilando. Cambiar una exige avisar a la sesión antes.

### 3.1 Contexto en el núcleo (WP-A)
```csharp
public IReadOnlyList<SelectiveLinkedField> SelectiveLinkedContext.Fields { get; }

public static LinkedPropertyReconciliation Reconcile(SelectivePalletDesignDocument initialAuthored, SelectivePalletDesign editedDesign,
    IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finalStates, ProjectVariablesReadResult read,
    string id, string name, SelectiveLinkedContext context);

SelectiveEditorOpen.Resolve(authored, registry, context);
SelectiveOpeningObservation.Observe(open, context);
LinkedPropertyOptions.ForProperty(property, read, context);
SelectiveLibraryExport.Materialize(authored, read, context);
RecoveryAssessment.Assess(/* los de hoy */, context);
internal static … SelectiveBindingIntentPreflight.Run(intent, registry, entries, context);

RackDoorRules.AnswerForSelectiveOpen(requestId, rackId, kind, json, registry, context);
RackDoorRules.ConfirmSelectiveWrite(requestId, rackId, persistedJson, redrawConfirmed, after, registry, context);
RackDoorRules.PlanSelectiveApply(kind, designJson, registry, write, RackCatalog catalog = null);              // igual que hoy
internal static … PlanSelectiveApply(kind, designJson, registry, write, SelectiveLinkedContext context);      // pruebas

SelectiveReconciledSystem.For(edited, editorSystem, reconciled, RackCatalog catalog, out error);              // igual que hoy
internal static … For(edited, editorSystem, reconciled, SelectiveLinkedContext context, out error);
```

- La forma pública con `catalog` hace `SelectiveLinkedContext.Of(catalog)` dentro. Cuatro llamadas del Plugin están fijadas por pin con esa forma literal
  (§4.7).
- Donde hoy se lee `SelectiveLinkedProperties.All` dentro de estas rutas se lee `context.Properties`: `LinkedPropertyOptions.cs:190`,
  `LinkedPropertyReconciler.cs:172`, `RecoveryAssessment.cs:186`, `SelectiveEditorOpen.cs:213`, `SelectiveOpeningObservation.cs:60`, `RackCadRackDoor.cs:337,
  420, 438`, `SelectiveReconciledSystem.cs:71`.
- `WithDesign` ya tiene forma con contexto (`SelectivePalletDesignDocument.cs:382-406`). G2 solo hace que todas sus rutas la usen: es **condición de G2**.
- Un vínculo de familia sin productos falla en cada ruta con el texto de Proposal §5. Sin entradas de familia, el resultado es el mismo con y sin productos.

### 3.2 Revisión antes/después (WP-R → WP-A, WP-B)
```csharp
internal sealed record SelectiveChangeState(SelectivePalletDesign Design, SelectiveRackSystem System,
    IReadOnlyCollection<PropertyId> Judged = null, Func<int, string> DeflectorPost = null, RackCatalog Products = null);

internal static IReadOnlyList<SelectiveChangeFinding> Blocks(SelectiveChangeState previous, SelectiveChangeState candidate, SelectiveLinkedContext context);
internal static string HeightsNotice(SelectiveRackSystem before, SelectiveRackSystem after);
internal static string Contained(Func<string> measure);
```

- `Products` nulo = los del contexto. Con valor, **cada lado se mide con los suyos** (AR-L03-25): el encaje del anterior con `previous.Products`, el del
  candidato con `candidate.Products`. Desviador y parrilla siguen la misma regla.
- `Blocks` devuelve solo lo que impide (encaje de medio frente). No construye desviadores, parrillas, dominios ni alturas.
- `Contained`: ejecuta la medida; si lanza, devuelve `UnverifiedText` (`SelectiveChangeReview.cs:57`). Un texto nulo sigue nulo.
- **Regla de G2 (CD-L03-82, generalizada): un aviso nunca impide escribir, copiar, insertar ni editar, tampoco cuando medirlo lanza.** Un **bloqueo** que no
  se puede medir sí rechaza.
- `NoticesOf` ya lleva su captura (`RackCadVariablesDoor.cs:157-190` (778)) y su prueba. No se rehace: solo debe seguir compilando con el miembro nuevo.

### 3.3 El borrador (WP-B → WP-C)
```csharp
public SelectiveDraftEditor(RackCatalog catalog);                    // = Of(catalog)
public SelectiveDraftEditor(SelectiveLinkedContext context);
public SelectiveLinkedContext LinkedContext { get; }
public void SetCarrier(SelectivePalletDesignDocument authored);      // antes de LoadFrom
public string HeightsNotice(SelectiveRackSystem before);             // .Splits.cs; pasa por Contained

public sealed record SelectiveDraftSnapshot(/* los de hoy */, SelectiveOpeningObservation Opening = null,
    SelectivePalletDesignDocument Carrier = null, RackCatalog Products = null);

// UI
public static SelectiveEditorViewModel ForNewRack(SelectiveDraftEditor editor, string rackId, /* los de hoy */, SelectiveDesignRead linked = null);
internal bool TakeDesignAsEdit(SelectivePalletDesign design, IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> states = null,
    string name = null, IReadOnlyDictionary<VariableId, string> variableNames = null);
public bool OffersReopen { get; }                                    // «Volver a abrir» tiene sentido en este editor
internal void OfferReopen();                                         // no se retira hasta reabrir o insertar
internal string ReopenBlockedText();                                 // nulo si se puede
internal void WriteRefused(RackDesignWritten written);               // dice el mensaje; si StaleDraft, ofrece reabrir
```

1. **Valores por rack en un solo sitio.** El borrador guarda un valor por fila de rack del contexto y los escribe en el diseño al componerlo
   (`SelectiveDraftEditor.cs:928-1009`). `PostPeralte`, `PalletTolerance` y `VerticalClearance` siguen como propiedades y delegan. `ValueOf`, `PutValue` y
   `DescriptorOf` (`.AllPosts.cs:163-183`) pierden las ramas por nombre.
2. **Admisión sin nombres.** `AdmitLinked` y `SetLinkedSource` (`.AllPosts.cs:200-293`) recorren la fila: dominio, «solo formado», resolución y guarda. Todo
   diseño aceptado pasó la guarda.
3. **Portador.** Lo tiene todo borrador nuevo desde que nace: `SelectivePalletDesignDocument.From(diseño, id, null)` o el que sale de la plantilla. La foto y
   la petición lo llevan con los productos con que se midió.
4. **Estados iniciales.** Con portador, `LoadFrom` da estado literal a **todas** las filas de rack del contexto. Sin portador, los dos de hoy (D-31).
5. `linked` da opciones y nombres de variables, pero **no** es una confirmación: `_confirmation` (`SelectiveEditorViewModel.cs:692`) sigue nulo hasta
   insertar.
6. **Aviso de alturas (CD-L03-O2).** `Apply` (`:1967-2014`) y `WriteLinked` (`.AllPosts.cs:161-171`) toman el sistema de antes y, tras un cambio a mano
   aceptado, añaden `HeightsNotice`. Los cuatro sitios que pisan el mensaje lo añaden: `.AllPosts.cs:108`, `.Restore.cs:240`, `.Safety.cs:491`, `.Seg.cs:91`.
   Escribir una cabecera a mano (`.Cabecera.cs:212-231`) conserva su mensaje y no lo repite.
7. **Campo genérico (§4.1).** Al construir «Lo esencial», donde se dibuja un campo cuya clave está en `LinkedContext.Fields` va el campo vinculable de esa
   fila. Una fila de rack sin sitio va al grupo por defecto, al final. Etiqueta: `ShortLabel`, si no el título, si no el token. Dominio: el de sus opciones
   (`PV/LinkedPropertyOptions.cs:237`).
8. `LinkableFields` estático (`:663-664`) se queda: lo fija un pin de cuenta que cambia en G3.
9. **Variable recién creada (CD-L03-65).** En un rack nuevo, el texto de Proposal §4.2 y `OfferReopen()`. En un rack del dibujo, el de hoy
   (`SelectiveLinkedFieldItem.cs:395-396`).
10. `ReopenBlockedText` reutiliza las comprobaciones de `InsertViewBlockedText` (`.Insert.cs:103-109`) y añade `CabeceraPending` (`.Cabecera.cs:127`).
11. Tras `MarkInserted` sin confirmación y con `StaleDraft`, el editor queda como hoy queda una colocación sin confirmar (`.Insert.cs:170-171`), con el texto
    del valor anterior, y **no** queda limpio. **No ofrece «Volver a abrir»**: ya está colocado, y Proposal §6.3 manda cerrarlo y usar RACKEDITAR (CD-L03-91).
    `OffersReopen` exige un rack nuevo.

### 3.4 Peticiones y respuestas (WP-A → WP-C, WP-D)
```csharp
public sealed record SelectiveDoorWrite(/* los de hoy */, SelectiveOpeningObservation Opening = null,
    SelectivePalletDesignDocument Carrier = null, RackCatalog Products = null);

public sealed record RackDesignWritten(/* los de hoy */, SelectiveDesignRead Confirmed = null, bool StaleDraft = false);

public sealed record VariablesDoorWritten(/* los de hoy */, IReadOnlyList<VariablesRackNotice> Notices = null, bool RegistryWritten = false);
public bool VariablesWritePlan.ChangesRegistry { get; }                  // su mutación del registro no es None
public static VariablesDoorWritten AnswerForWrite(/* los de hoy */, IReadOnlyList<VariablesRackNotice> notices = null, bool registryWritten = false);
public static string VariablesDoorRules.WarningOf(IReadOnlyList<VariablesRackNotice> notices);               // nulo sin avisos
```

- `StaleDraft`: el rechazo se arregla volviendo a abrir (valor movido o productos cambiados), o el rack quedó colocado con un valor anterior. En el segundo caso el
  editor solo lo dice: ya no es un rack nuevo y no ofrece reabrir (CD-L03-91).
- `RegistryWritten`: verdadero solo si el plan cambia el registro **y** se aplicó. Con solo propiedades del proyecto, o solo reparaciones, es falso
  (AR-L03-26). Las dos órdenes pasan `variablesWritten && plan.ChangesRegistry` a `AnswerForWrite` (`RackCadVariablesDoor.cs:196` (778)), que hoy solo recibe
  si se escribió.
- `WarningOf` junta los avisos por rack con el mismo texto que usa la página Variables. «Actualizar todo» lo pone en `UpdateAllApplied.Warning`
  (`VR/RackCadUpdateAll.cs:241`) y no en la respuesta de Variables, para decirlo una vez; la ventana ya lo enseña (`Window.UpdateAll:355-374`).

### 3.5 Insertar con sello (WP-A → WP-D)
```csharp
public sealed record SelectiveNewRackPlan(bool CanInsert, IReadOnlyList<RackViewAddress> Views, string Reason,
    string SealedJson = null, SelectiveOpeningObservation Accredited = null, bool StaleDraft = false);

public static bool IsLinked(SelectiveDoorWrite write);
public static SelectiveNewRackPlan PlanNewRack(SelectiveDoorWrite write, bool identityInDrawing, RackCatalog catalog,
    ProjectVariablesReadResult registry = null, string name = null);
internal static SelectiveNewRackPlan PlanNewRack(SelectiveDoorWrite write, bool identityInDrawing, SelectiveLinkedContext context,
    ProjectVariablesReadResult registry, string name);

public static SelectiveDesignRead ConfirmSelectiveInsertion(long requestId, string rackId, IReadOnlyList<RackSiblingView> after,
    ProjectVariablesReadResult registry, SelectiveLinkedContext context = null, SelectiveNewRackPlan plan = null);
public static RackDesignWritten WithMovedValue(RackDesignWritten answer, SelectiveNewRackPlan plan,
    ProjectVariablesReadResult registry, SelectiveLinkedContext context);
```

`PlanNewRack`, en este orden:

1. Las comprobaciones de hoy (`SelectiveDoorInsertion.cs:119-124`).
2. Sin vínculos: el camino de hoy, byte a byte. `SealedJson` y `Accredited` nulos. Fin.
3. Registro no usable: rechaza con su causa. Sin productos, o con un catálogo vacío (`HasCatalog`): rechaza con `MissingCatalogText`, **sin** `StaleDraft` y antes de
   comparar instancias (CD-L03-94). Con un catálogo que no cargó, la ventana y la orden crean uno vacío cada una y nunca serían la misma instancia.
4. `write.Products` no es **la misma instancia** que los del contexto: rechaza, `StaleDraft`, y solo ofrece «Volver a abrir».
5. `Reconcile` sobre `write.Carrier` con la identidad y el nombre ya resuelto. Una variable que ya no existe: solo ofrece desvincular.
6. Cada efectivo reconciliado es **exactamente** el del diseño enviado. Si no, rechaza, `StaleDraft`, y nombra los dos valores y las dos salidas: «Volver a
   abrir» para seguir con el nuevo, o desvincular para quedarse con el anterior.
7. Dominio y «solo formado», por el mismo camino. Un medio frente que ya no cabía no bloquea: mismo valor y mismos productos, misma geometría.
8. Las vistas dibujables, como hoy.
9. Sella: serializa el documento reconciliado y guarda su observación. No pide ningún aviso.

`ConfirmSelectiveInsertion`: sin sello, la regla de hoy. Con sello confirma si hay ≥ 1 vista, una sola autoridad, apertura correcta, la autoridad releída es
**la misma** que la sellada (`SelectiveAuthoredAuthority`, ya con A-1) y la observación releída es la acreditada. El número de vistas colocadas no se compara.

`WithMovedValue`: si la respuesta está escrita, sin confirmar y con sello, resuelve el sello con el registro de después. Si una fila cambió de valor, pone
`StaleDraft` y el texto de Proposal §6.3 con su título. Si no, devuelve la respuesta igual.

La orden RACKSELECTIVONUEVO (WP-D):
- Con vínculos lee el registro **antes** (otra variable local) y después, como hoy, en `:572`. Sin vínculos solo después.
- Carga los productos una vez. Resuelve el nombre con `RackNewRackName.Resolve`, que es idempotente (`P/Systems/Shared/RackNewRackName.cs:17-25`).
- Pasa `plan.SealedJson` y sus productos a `NewRackRequest`. `SelectiveNew` usa `sealedDesignJson ?? …Serialize(authored)` y los productos de la petición, o
  los de hoy si son nulos.
- El sello nunca sale de la orden: `DispatchInsertion` no devuelve nada y la respuesta no lo lleva.
- Esc antes de la primera vista: no hay colocado, el borrador sigue nuevo con sus vínculos. Esc entre vistas: se confirman las que hay.

### 3.6 Plan de la copia (WP-A → WP-C)
```csharp
public sealed record SelectiveCopyPlan(bool CanCopy, SelectivePalletDesignDocument Document, SelectiveDesignRead Read, string Notice, string Reason);

public static SelectiveCopyPlan PlanCopy(SelectiveDraftSnapshot original, string rackId, string name,
    ProjectVariablesReadResult registry, SelectiveLinkedContext context);
```

0. **Sin catálogo** (`HasCatalog` falso en los productos vigentes): rechaza con `MissingCatalogText` (CD-L03-94). `Fit` no se consulta sin catálogo.
1. **Con vínculos:** `Reconcile(original.Carrier, original.Design, original.LinkedPropertyFinalStates, registry, rackId, name, context)`. Conserva las entradas con la
   misma fuente, los datos desconocidos y el literal congelado crudo. Es la **misma** ayuda privada que usa `PlanNewRack` (D-24, censo).
   **Sin vínculos** (CD-L03-92): no pide registro. El documento sale de `original.Carrier` con el diseño, la identidad y el nombre, por `WithDesign` con el contexto;
   conserva los datos desconocidos y pasa la guarda del paso 3. Nace aunque la lectura falle o el registro no se pueda usar; `Read` es entonces nulo.
2. Con registro utilizable, abre ese documento con `AnswerForSelectiveOpen`. Un vínculo ilegible o que no se acredita: no se copia y dice por qué.
3. Guarda: `Blocks` entre el original tal como se resolvió, con `original.System` y `original.Products`, y la copia con `context.Products`. Si un medio frente
   que cabía deja de caber, no se copia y nombra cuál (`SelectiveSplitFitGuard.cs:307`) y por qué. Si no se puede medir, rechaza.
4. `Notice`: las filas cuyo valor cambió, antes y ahora, y los avisos de la revisión, dentro de `Contained`.
5. «Duplicar» pasa identidad nueva y nombre nulo. «Volver a abrir», los del borrador.
6. El documento resultante es el portador del editor nuevo.

### 3.7 La ventana (WP-C)
```csharp
internal Func<RackCatalog, SelectiveLinkedContext> LinkedContextOf { get; set; } = SelectiveLinkedContext.Of;   // .Selective.cs
public sealed record RackCadDraftOpening(bool Opened, string Reason, RackCadDraftItem Draft, bool IsWaiting = false);
public bool RackCadDraftItem.CanReopen { get; }          // su editor lo ofrece y no está escribiendo
public void ReopenDraft(RackCadDraftItem item);
internal IReadOnlyList<(string Name, string Value)> RackPropertiesTabViewModel.CopiedRows();
internal void RackPropertiesTabViewModel.TakeRows(IReadOnlyList<(string Name, string Value)> rows);
```

1. **Una sola ruta.** Crear, duplicar y reabrir un Selectivo piden RACKVARIABLESLEER (`RequestVariables`) con `IsVariables: true` y un pendiente propio:
   número de petición, gesto, dibujo y semilla o foto. `OnVariablesRead` (`Window.Variables:123-133`) y `StopWaitingVariables` (`:262-267`) miran antes si la
   petición es del pendiente. **La página Variables la cuenta como ajena** (`Window.Variables:278`, CD-L03-93): no la toma por suya ni se queda esperándola.
2. **Nacer con la lectura.** `CreateNew` da el diseño por defecto; su documento pasa por `AnswerForSelectiveOpen` con el registro leído y el contexto; después
   `SetCarrier`, `LoadFrom` con los estados y `ForNewRack(…, linked: lectura)`. Es la misma ruta que abre un rack del dibujo.
3. **Sin registro usable, ocupado o fallo:** lo nuevo y la copia de un original **sin** vínculos nacen literales y lo dicen; el editor ofrece reabrir. La
   copia de un original **con** vínculos no nace.
4. **Sin puerta de Variables** (`_variablesDoor` nulo): síncrono y literal, como hoy, sin mensaje nuevo y sin oferta.
5. **Mientras espera:** el texto de hoy (`RackCadWindowViewModel.cs:378`) sirve. Otro clic o petición recibe `DoorBusyText`; nada se encola.
6. **Al llegar:** si se dejó de esperar, se ignora por número. Si hay otro dibujo presentado, no nace y se dice. El límite de ocho se mira al pulsar y al
   llegar. Al reabrir no cuenta.
7. **Foto de «Duplicar»:** al pulsar se toman el `SelectiveDraftSnapshot`, la base y las filas de «Propiedades». Nada se relee del original al llegar.
8. **«Descartar» en la copia** vuelve a la base de su original, que nunca lleva vínculos: los estados de la copia entran por `TakeDesignAsEdit`, sobre la base
   literal.
9. Otros sistemas y las plantillas de la biblioteca nacen en el acto, como hoy (`Window.Drafts:108-145`).
10. **«Volver a abrir».** `ReopenBlockedText` se mira al pulsar y al llegar. La copia sale de lo que hay **al llegar**. Si `PlanCopy` rechaza, el borrador
    queda intacto y se dice. Si acepta, el editor nuevo sustituye al anterior en el mismo puesto: mismo `RackCadDraftItem`, misma identidad, número y nombre,
    mismas filas de «Propiedades» y misma base de «Modificado».
11. **Quién ofrece reabrir**, siempre en un rack nuevo, nunca en uno ya colocado (CD-L03-91): (a) `WriteRefused` con `StaleDraft`; (b) `VariablesWrittenFor` (`Window.Variables:202-225`) sobre los borradores
    Selectivo nuevos de ese dibujo, **solo si `RegistryWritten`**, aunque no se redibujara ningún rack; (c) la variable desconocida; (d) el nacimiento literal
    de la regla 3.
12. (b) sirve igual para «Actualizar», «Actualizar todo» (`Window.UpdateAll:338` llama al mismo método) y una variable sin consumidores. La salida temprana de
    `:206` mira la página: la oferta va antes.
13. **El botón.** `ReopenActiveDraftButton`, «Volver a abrir», junto a «Duplicar» (`RackCadWindowView.xaml:499-502`), visible solo con `CanReopen`, con nombre
    accesible y la misma altura que sus vecinos.

### 3.8 Petición de inserción y etiquetas de las órdenes (S → WP-D)
```csharp
public SelectiveInsertionRequest(/* los de hoy */, string sealedDesignJson = null, RackCatalog products = null);
public static SelectiveInsertionRequest SelectiveDraftOutcome.NewRackRequest(/* los de hoy */, string sealedDesignJson = null, RackCatalog products = null);
```

La UI y el menú los transportan sin leerlos. El clásico no los da y su petición queda igual.

## 4. Pruebas
Formato: **tipo** · criterio · método. Qué afirma. *S:* qué se espera ver en S.

### 4.1 WP-0 — A-1 (`T/SelectiveAuthoredAuthorityFormulaTests.cs`) — HECHO en `8728b8fe` (RED) y `0671a06e`
- **C ×3** · 49 · `TwoFormulasOfTheSameShapeAreNotTheSameAuthority`. Otra variable, otro número, otro operador; en memoria, releídas y por `Resolve`, que da
  «divergente». RED medido: 3 de 3.
- **K** · 49 · `TheSameFormulaInMemoryAndReadBackIsOneAuthority`. Unidad explícita, esquema sellado y datos desconocidos en la raíz y en la entrada de un
  vínculo a variable: el almacén los rechaza en la de una fórmula (`SelectivePalletDesignStore.cs:137-141`).
- **K** · 49 · `TheOrderOfTheMembersOfTheFileDoesNotMatter`.
- **K** · 49 · `TwoIdenticalViewsConfirmTheWrite`.
- **C ×2** · 49 · `AViewWithAnotherFormulaConfirmsNothing`. Solo la segunda hermana, y todas; mismo efectivo. RED medido: 2 de 2.

`src` +6. El RED se midió sobre el commit de cierre de G1, sin S.

### 4.2 WP-A — puerta y núcleo
`T/Workspace/SelectiveNewRackLinkedTests.cs`
- **C ×2** · 23 · `ANewRackWithLinksIsPlannedWithItsSealedDocument`. Referencia y fórmula: se planea, con Id, nombre, entrada y observación; con cabecera baja
  y claro corto se planea igual, sin aviso. *S:* rechaza con `LinkedNewRackText`.
- **C ×3** · 23 · `NothingIsPlacedWhenTheRegisterCannotBeUsed`. Ilegible, de versión futura, ambiguo: rechaza con su causa. *S:* rechaza con otro texto.
- **C** · 23 · `AValueThatChangedPlacesNothingAndNamesBothValuesAndBothExits`. Con `StaleDraft`. *S:* otro texto y sin marca.
- **C** · 23 · `AVariableThatNoLongerExistsOffersOnlyToUnlink`. Sin «Volver a abrir» ni marca. *S:* otro texto.
- **C** · 23 · `ALinkOutOfItsDomainPlacesNothing`. El texto del dominio de su fila. *S:* otro texto.
- **C\*** · 47 · `TheSameEffectivesWithOtherProductsPlaceNothingAndOfferToReopen`. Otra instancia de catálogo con el mismo contenido. RED: S-02.
- **C** · 23 · `AnEmptyCatalogSaysSoAndDoesNotOfferToReopen` (CD-L03-94). Dos catálogos vacíos distintos: `MissingCatalogText`, sin `StaleDraft`. *S:* otro texto.
- **C** · 23 · `AHalfFrontThatAlreadyDidNotFitDoesNotBlock`. *S:* rechaza por el vínculo.
- **K** · 26, 47 · `ANewRackWithoutLinksKeepsThePathOfToday`. Mismas vistas y textos, sello nulo, aunque la instancia de productos sea otra.
- **C ×2** · 25 · `TheInsertionIsConfirmedWhenTheReReadIsTheSealedOne`. Referencia y fórmula. *S:* nulo con cualquier vínculo.
- **C ×4** · 25 · `ALiteralAnotherVariableAnotherFormulaOrAnotherAuthorityIsNotConfirmed`. *S:* solo cae el caso literal. Los otros tres son control: S-03.
- **C\*** · 36 · `ALinkAccreditedInThreeAndReReadInFourIsNotConfirmedAndTheTextNamesIt`. Sin confirmar, `StaleDraft`, título y salida. RED: S-04.
- **C** · 24 · `APartialPlacementIsConfirmedOnTheViewsThatExist`. Tres pedidas, una colocada. *S:* nulo.
- **C** · 24 · `EveryViewCarriesTheSealedText`. La petición de `NewRackRequest` lleva el sello carácter a carácter. *S:* el plan no tiene sello.
- **C\*** · 41 · `TheSealedDocumentKeepsUnknownDataAndTheRawFrozenLiteral`. RED: S-08.
- **C** · 49 · `TwoSistersWithTheSealedFormulaConfirmAndAnotherFormulaInTheSecondDoesNot`. La primera hermana es igual al sello en los dos casos. *S:* no
  confirma ninguno.

`T/Workspace/SelectiveCopyPlanTests.cs`
- **C ×3** · 29 · `ACopyKeepsItsLinks`. Referencia, fórmula y sin vínculos; identidad nueva, sin nombre. *S:* los dos primeros pierden la entrada.
- **C** · 29 · `ACopyTakesTheValuesInForceAndSaysWhatChanged`. *S:* sin `Notice` ni `Read`.
- **C ×3** · 29 · `ALinkThatCannotBeAccreditedIsNotCopied`. Variable inexistente, fórmula rota, dominio. *S:* copia.
- **C\*** · 37 · `AHalfFrontThatStopsFittingIsNotCopiedAndIsNamed`. RED: S-06.
- **C** · 37 · `AHalfFrontThatAlreadyDidNotFitDoesNotStopTheCopy`. *S:* la copia nace sin `Read`.
- **C\*** · 47 · `TheOriginalIsMeasuredWithItsProductsAndTheCopyWithTheOnesInForce`. Catálogo nuevo que rompe el encaje de los dos lados: no se copia. RED:
  S-07 (AR-L03-25).
- **C\*** · 41 · `TheCopyKeepsUnknownDataAndTheRawFrozenLiteral`. RED: S-08.
- **C ×2** · 29 · `ACopyWithoutLinksIsBornWithoutARegister` (CD-L03-92). Lectura fallida y registro no usable; conserva los datos desconocidos del portador y pasa la
  guarda. *S:* pierde los datos desconocidos.
- **C** · 29 · `WithoutACatalogNothingIsCopied` (CD-L03-94). `MissingCatalogText`. *S:* copia.
- **C ×2** · 21 · `TheNoticesOfACopyNeverStopIt`. Cabecera baja: se copia y se dice. Medir lanza: se copia con `UnverifiedText`. *S:* sin aviso.

`T/SelectiveLinkedContextRoutesTests.cs`, con la fila sintética de familia de G1
- **C ×6** · 08 · `SIN_PRODUCTOS_UN_VINCULO_DE_FAMILIA_FALLA_EN_CADA_RUTA`. Abrir, reconciliar, observar, exportar, confirmar y vincular. *S:* «no es
  vinculable» o éxito.
- **C** · 08 · `LAS_METRICAS_SIN_PRODUCTOS_DAN_CATALOGO_NO_DISPONIBLE`. *S:* otro resultado.
- **K** · 09 · `SIN_ENTRADAS_DE_FAMILIA_DA_LO_MISMO_CON_Y_SIN_PRODUCTOS`. Mismo documento y mismo diseño en cada ruta.
- **C** · 01 · `EL_CATALOGO_DEL_CONTEXTO_DECIDE_QUE_OPCIONES_HAY`. `ForProperty` con la sintética de rack y sin ella. *S:* nunca la conoce.

Ampliaciones:
- **C** · CD-83 · `EL_COMMIT_SOLO_PIDE_LOS_BLOQUEOS` (`T/RegistryCommitAccreditationTests.cs`). Guarda de fuente: `RegistryCommit.cs` llama a `Blocks(` y no a
  `.Of(`; la causa del medio frente se conserva. *S:* encuentra `.Of(` en `:437`.
- **C ×4** · AR-26 · `TheAnswerSaysIfTheRegisterWasWritten` (`T/Workspace/VariablesNoticesTests.cs`). Variable cambiada, variable sin consumidores, solo
  propiedades, solo reparación. *S:* siempre falso; caen los dos primeros, los otros dos son control (S-10).
- **C** · 21, D-18 · `TheNoticesBecomeTheWarningOfUpdateAll`. Un rack, varios y ninguno. *S:* nulo.

### 4.3 WP-R — revisión, y WP-B — borrador y editor
`T/SelectiveChangeReviewTests.cs` (WP-R, sobre S)
- **C** · CD-83 · `LOS_BLOQUEOS_SE_PIDEN_SOLOS`. Los mismos que da `Of`, y ningún aviso. *S:* vacío.
- **C** · 47 · `CADA_LADO_SE_MIDE_CON_SUS_PRODUCTOS`. *S:* usa los del contexto en los dos.
- **C** · CD-82 · `MEDIR_QUE_LANZA_DA_LA_FRASE_SIN_COMPROBAR`. *S:* `Record.Exception` trae la excepción y la aserción falla.

`T/Workspace/SelectiveDraftValuesTests.cs` (WP-B)
- **C** · 01 · `TheDraftReadsAndWritesEveryRowOfItsContext`. Con la sintética de rack. *S:* no la conoce.
- **K** · 01 · `TheNamedPropertiesAreTheValuesOfTheirRows`. Las tres de hoy, leídas y escritas por los dos lados.
- **C** · 01 · `ALinkOfEveryRowIsAdmittedAndComposedIntoTheDesign`. *S:* rechaza la sintética.
- **C** · 41 · `TheSnapshotCarriesItsDocumentAndItsProducts`. *S:* nulos.
- **C** · 29 · `WithACarrierEveryRowHasAState`. *S:* falta el peralte.
- **C** · 21 · `AChangeThatMovesHeightsIsSaid`. Solo si alguna cabecera empeora. *S:* nulo.
- **C** · CD-82 · `AMeasureThatThrowsDoesNotStopTheDraft`. Sistema de antes mal formado: el cambio queda y dice `UnverifiedText`. *S:* nulo.

`TU/Workspace/SelectiveNewRackLinkedFieldsTests.cs` (WP-B)
- **C** · 30 · `ANewRackWithAReadOffersItsLinkableFields`. Los tres campos, con sus opciones. *S:* literales.
- **K** · 30 · `WithoutAReadTheFieldsAreLiteralWithTheirHint`. `LinkLaterText`.
- **C ×4** · 21 · `AHandChangeThatMovesHeightsSaysItInTheBar`. Nivel, peralte, vínculo y restaurar; el último conserva además su mensaje. *S:* sin aviso.
- **K** (control) · 21 · `WritingACabeceraByHandKeepsItsOwnNoticeOnce`. S-20.
- **C** · 29 · `ACopyTakesTheStatesOverALiteralBase`. Nace «Modificado»; «Descartar» la deja literal. *S:* no toma los estados.
- **C** · 29 · `LinkingAndUnlinkingLeavesTheDraftClean`. *S:* no hay vínculo que quitar.
- **C ×2** · 48 · `AVariableJustCreatedIsExplained`. Rack nuevo: texto nuevo y oferta. Rack del dibujo: el de hoy (control). *S:* cae el primero.
- **C ×4** · 46 · `ReopeningSaysWhyItCannot`. Texto vivo, tramos sin aplicar, cabecera con cambios, sin diseño válido. *S:* nulo.
- **C** · 46 · `TheOfferStaysAfterTheTextIsWithdrawn`. *S:* nunca se ofrece.
- **C** · 36 · `ARackPlacedWithAnOlderValueIsNotClean`. Insertado, sin confirmar, con su texto; **no** ofrece «Volver a abrir» (CD-L03-91). *S:* texto de hoy.
- **C** · 01 · `AFieldOfTheContextTakesItsPlaceOrTheDefaultGroup`. La sintética en el sitio del fondo y otra sin sitio, al final. *S:* ninguna aparece.

### 4.4 WP-C — ventana
Usan una puerta doble con Variables. `RackCadNewDraftsTests` solo cambia en los tres literales de A-2: su puerta no las tiene.

`TU/Workspace/RackCadDraftWaitTests.cs`
- **C** · 30 · `ANewSelectivoIsBornWithTheRead`. Nada hasta la respuesta; después, un borrador vinculable. *S:* nace en el acto.
- **C** · 44 · `ASecondClickWhileItWaitsIsRefused`. Una petición, texto ocupado, ningún encolado. *S:* nacen dos.
- **C** · 44 · `StopWaitingCreatesNothingAndALateAnswerIsIgnored`. *S:* ya nació.
- **C** · 44 · `AnotherDrawingInFrontCreatesNothingAndSaysIt`. *S:* ya nació.
- **C** · 44 · `TheLimitIsCheckedAtTheClickAndAtTheAnswer`. *S:* el segundo control no existe.
- **C ×3** · 30 · `WithoutAUsableRegisterItIsBornLiteralAndSaysWhy`. Fallo, ocupado, registro no usable; ofrece reabrir. *S:* nace callado.
- **C** · 44 · `TheVariablesPageDoesNotTakeTheWaitOfADraftAsItsOwn` (CD-L03-93). *S:* no hay espera que confundir.
- **K** · 44 · `TemplatesAndOtherSystemsAreBornAtOnce`. Sin petición a la puerta.
- **C\* ×3** · 44 · `TheCopyIsTheDraftAtTheClick`. Diseño, vínculo y filas de «Propiedades» cambiados durante la espera no entran. RED: S-09.

`TU/Workspace/RackCadDraftLinkedCopyTests.cs`
- **C** · 29 · `DuplicatingKeepsTheLinksWithItsOwnMap`. Cambiar uno no toca el otro; la copia no tiene nombre. *S:* literal.
- **C ×2** · 29 · `ACopyWithLinksIsNotBornWhenTheReadFails`. Fallo y registro no usable. *S:* nace literal.
- **C** · 29 · `UnlinkingInTheOriginalAllowsTheCopy`. El número se conserva. *S:* no hubo rechazo previo.
- **C\*** · 37 · `AHalfFrontThatStopsFittingIsNotDuplicated`. No nace y la ventana nombra cuál. RED: S-06.
- **C** · 29 · `DiscardingTheCopyGoesBackToTheLiteralBase`. *S:* no había vínculo que perder.

`TU/Workspace/RackCadDraftReopenTests.cs`
- **K** (control) · 46 · `ItIsNotOfferedWhenNothingAsksForIt`. Recién nacido, editado y tras un rechazo que no es anticuado. S-21.
- **C ×5** · 46 · `EachReasonOffersIt`. Valor, productos, variables escritas, variable desconocida, nacido literal. *S:* nunca.
- **C\* ×4** · AR-26 · `OnlyAWrittenRegisterOffersIt`. «Actualizar», «Actualizar todo» y variable sin consumidores, sí; solo propiedades, no. RED: S-10.
- **C** · 46 · `ReopeningKeepsItsPlaceAndItsIdentity`. Número, puesto, identidad, nombre, «Propiedades» y base. *S:* no hace nada.
- **C** · 46 · `TheLimitDoesNotCountWhenReopening`. Con ocho borradores. *S:* no hace nada.
- **C ×8** · 46 · `PendingWorkStopsIt`. Los cuatro motivos, al pulsar y al llegar. *S:* sin texto.
- **C** · 46 · `WhatWasEditedWhileItWaitedIsKept`. *S:* no hace nada.
- **C\*** · 37 · `ARefusalLeavesTheDraftAsItWas`. Mismo editor, mismos vínculos, y dice por qué. RED: S-06.
- **C** · 46 · `ItSaysTheValuesThatChangedAndTheNotices`. *S:* sin mensaje.

### 4.5 WP-D — unión
`T/LinkedPropertyContractTests.Drafts.cs`, por cada fila del catálogo y las sintéticas de rack
- **C** · 01 · `POR_LA_PUERTA_SE_ABRE_SE_VINCULA_SE_ESCRIBE_Y_SE_DESVINCULA`. *S:* la puerta no conoce la sintética.
- **C** · 01 · `SE_INSERTA_CON_SU_VINCULO`. *S:* `LinkedNewRackText`.
- **C** · 01 · `SE_DUPLICA_Y_SE_VUELVE_A_ABRIR_CON_SU_VINCULO`. *S:* copia literal.
- **K** (control) · 01 · `SIN_LA_FILA_LA_PUERTA_RECHAZA_SU_TOKEN`. S-16, parte b.

`T/SelectiveLinkedSourceGuardTests.cs`: cambian G-2 a G-5 (§4.6) y entran tres
- **K** · 47 · G-6 `LA_VENTANA_Y_LAS_ORDENES_CARGAN_LOS_PRODUCTOS_DEL_MISMO_PROVEEDOR`. `U/UiSupport.cs:84-94` y `P/RackCatalogLoader.cs:22` usan
  `JsonRackCatalogProvider.FromBaseDirectory()`, y `P/Drawing/LateralHeaderDrawService.cs:358` delega. S-18.
- **C** · 23 · G-7 `LA_ORDEN_DE_RACK_NUEVO_CARGA_UNA_VEZ_Y_SELLA_ANTES_DE_COLOCAR`. Una carga, nombre, registro, plan, colocación con sello, confirmación con
  el mismo contexto. *S:* ni registro antes ni sello.
- **C** · CD-82 · G-8 `UN_AVISO_SE_MIDE_SIEMPRE_CONTENIDO`. Fuera de `SelectiveChangeReview`, quien pide avisos es `NoticesOf` (con su captura),
  `SelectiveDraftEditor.HeightsNotice` y `PlanCopy` (por `Contained`); `PlanNewRack` no pide ninguno. *S:* faltan los dos últimos.

`TU/Workspace/RackCadLinkedInsertionTests.cs`: ventana real y reglas reales de la puerta, sin AutoCAD
- **C** · 23, 24 · `ALinkedRackIsInsertedConfirmedAndStaysLinkable`. *S:* rechazo.
- **C\*** · 36 · `AValueThatMovedBetweenPlacingAndReadingIsNotClean`. RED: S-04.
- **C ×2** · 23, 46, 47 · `ARefusedInsertionKeepsTheDraftAndReopeningLetsItIn`. Valor y productos. *S:* rechazo de siempre.
- **K ×2** · 26 · `WithoutLinksTheRequestIsTheSameFromTheWindowAndTheClassic`. JSON idéntico a la base, desde los dos.
- **C\*** · 22 · `ADiscardedPlanLeavesNoNoticeAndPlanningAgainMeasuresAgain`. RED: S-19.
- **K** (control) · 21 · `UpdateInsertViewAndNewDoNotRepeatTheNotice`. S-20.
- **K** (control) · AR-24 · `TheDraftAsksBeforeWritingOverWhatVariablesRedrew`. `UV/RackEditorDrawingChange.cs:88-93`. S-22.
- **C\*** · 41 · `UnknownDataSurvivesDuplicatingInsertingAndReopening`. RED: S-08.
- **C ×2** · 24 · `AnInterruptedPlacementIsReadBack`. Ninguna vista: sigue nuevo con vínculos. Algunas: confirmado. *S:* rechazo.

`TU/Workspace/RackCadUpdateAllTests.cs`
- **C** · 21, D-18 · `TheNoticesOfVariablesAreInItsSummary`. «Escrito, con avisos» y el texto. *S:* sin aviso.

`TU/Workspace/SelectiveSyntheticRowWindowTests.cs`, en la colección `RealFocusWindowCollection`
- **C** · 01 · `ASyntheticRackRowIsLinkedWrittenAndReopenedInTheWindow`. Fila `PalletDepth`, un solo fondo: escribir `=X`, elegir en la lista, escribir y
  reabrir. La única sustitución es `LinkedContextOf`. *S:* el campo es literal.
- **K** (control) · 01 · `WithoutTheRowTheFieldIsLiteralAndItsTokenIsRefused`. S-16, parte b.

### 4.6 Pines que cambian
Previstos por la Proposal:
- `T/Workspace/SelectiveDoorInsertionTests.cs:192-211` y `:215-241`: el rechazo de lo no literal pasa a acreditación.
- `:426-446`: el literal de `NewRackRequest(…, plan.Views)` gana sello y productos.
- `:548-563`: cambia el cierre de la confirmación; el orden «registro después de colocar» se conserva.
- `T/Workspace/SelectiveWriteConfirmationTests.cs:235-245`: un vínculo ya puede confirmar.
- `T/SelectiveLinkedSourceGuardTests.cs`: G-2 (`:96-122`) pierde `SelectiveEditorViewModel.cs`; G-3 (`:130-203`) vacía sus listas, suma las formas de §2.3 y
  deja la excepción de D-25; G-4 (`:208-225`) exige un solo nombre de productos por orden: en «Actualizar todo» se ata al contexto del plan de variables,
  porque la fase de racks gana el suyo; G-5 (`:230-241`) pasa de ningún uso de `Notices` en «Actualizar todo» a uno: `WarningOf(plan.Notices)`.

**Fuera de la lista de la Proposal (D-24):**

| Pin | Por qué cambia |
|---|---|
| `SelectiveDoorInsertionTests.cs:586`, `SelectiveRackDoorTests.cs:1291` | exigen `LoadCatalog()` dentro de `SelectiveReconciledSystem.For(…)`; la carga sube |
| `SelectiveRackDoorTests.cs:1232`, `SelectiveDoorInsertionTests.cs:524`, `UpdateAllRunTests.cs:923` | `ConfirmSelectiveWrite(…, registry)` gana contexto |
| `T/LinkedPropertyUndeclaredEditTests.cs:257-266` | censo cerrado de llamadores de `Reconcile(`; entra `SelectiveDoorInsertion.cs`, una vez |
| `SelectiveBatchInsertedViewDesignTests.cs:211` | `SelectiveNew` usa `sealedDesignJson ?? …Serialize(authored)` |

### 4.7 Pines que no cambian y condicionan
- **Firma con `catalog`:** `SelectiveRackDoorTests.cs:1256-1282` y `SelectiveDoorInsertionTests.cs:568-576` fijan cuatro llamadas
  `PlanSelectiveApply(embed?.Kind, embed?.Design, registry, …, catalog);` con la carga justo antes.
- **G10-Legacy:** `T/G10LegacyEditorCharacterizationTests.cs:200` fija `ForProperty(…SelectiveVerticalClearance, registry)` en el clásico (D-25). `:226`
  prohíbe al clásico nombrar la admisión y las etiquetas.
- **`authored.WithDesign(`** en `RackSelectivoCommands.cs`: `SelectiveEditorOpenTests.cs:525` y `SelectiveAuthoredCarrierAdoptionTests.cs:321` (D-26). El
  archivo tampoco puede nombrar `VariableId`, `PropertyValues` ni `SelectiveEffectiveDesignResolver`.
- **Clásico:** las llamadas a `InsertSelectiveViews(…)` y `ApplySelectiveEdit(…)` son literales: cada mitad carga sus productos dentro. Hay cinco `return -1;`
  exactos y un solo `Serialize` en la mitad de actualizar (`SelectiveDoorInsertionTests.cs:503, 598`).
- **RACKSELECTIVONUEVO** no puede contener `Serialize…(` ni `Reconcile…(` y llama una vez a `ConfirmSelectiveInsertion(` (`SelectiveDoorInsertionTests.cs:560,
  562`): el sello se hace en Application.
- **`LinkedPropertyUndeclaredEditTests.cs:270, 274, 295-300`:** el contexto va al **final** de `Reconcile`. Tres construcciones de `SelectiveDraftOutcome`.
- **`TU/Workspace/SelectiveDraftEditorEquivalenceTests.cs:158`:** un borrador sin portador tiene exactamente los estados del clásico. `:444-445` usa
  `VerticalClearanceIsLinked` y `PalletToleranceIsLinked`.
- **`SelectiveNew`:** la línea `var authored = …From(design, rackId, rackName);` se conserva (`SelectiveBatchInsertedViewDesignTests.cs:210`).
- **Nombres:** `T/I60BatchCreationNamingTests.cs` (un `RackNewRackName.Resolve(` en el caso del menú) y `PushBackEditAllNameWritersGuardTests.cs:177`.
- **`TU/Workspace/RackCadNewDraftsTests.cs`:** solo cambian tres literales esperados, por A-2 (`:602`, `:1096-1100`); ninguna otra aserción (D-35, CD-L03-95). `TU/…/SelectiveHolguraLinkTests.cs:815-831` y los otros pines de cuenta son de
  G3.
- **Guarda de constantes** sobre `SelectiveChangeReview` (`T/SelectiveChangeReviewTests.cs:205-216`): ningún número propio.
- **Ejecutor y lote:** `ProjectVariableMutationExecutorTests.cs:354-406`, `ProjectVariablesWorkspaceTests.cs:715-742`, `UpdateAllRunTests.cs:800-815`,
  `ProjectVariablesConformanceTests.cs:222-229`, `RegistryCommitAccreditationTests.cs:508-522`. 74 órdenes (`SelectiveEditorOpenTests.cs:662`).
- **Llamadas de pruebas:** ~220 usan las formas viejas, los constructores y los records. Todo lo nuevo entra como sobrecarga o como parámetro opcional al
  final.

### 4.8 Conteo
| Paquete | Métodos | C | C\* | K (de ellos, controles) |
|---|---|---|---|---|
| WP-0 | 5 | 2 | 0 | 3 (0) |
| WP-R | 3 | 3 | 0 | 0 (0) |
| WP-A | 33 | 25 | 6 | 2 (0) |
| WP-B | 18 | 15 | 0 | 3 (1) |
| WP-C | 23 | 17 | 4 | 2 (1) |
| WP-D | 19 | 10 | 3 | 6 (4) |
| **Total** | **101** | **72** | **13** | **16 (6)** |

Cobertura de la columna G = 2: 01, 08, 09, 10 (§5.2), 21, 22, 23, 24, 25, 26, 29, 30, 36, 37, 41, 44, 46, 47, 48 y 49.

## 5. Paquetes

| Paquete | Quién y cuándo | Entra | Sale |
|---|---|---|---|
| **WP-0 · A-1** | la sesión, primer commit de producto | cierre de G1 | commit propio, con RED antes y separable |
| **S · Superficie** | la sesión | A-1 | firmas de §3, internos, las tres líneas de D-22 |
| **WP-R · Revisión** | la sesión, tras S | S | `SelectiveChangeReview` terminado, con su RED: lo usan A y B |
| **WP-A · Puerta** | ola 1 | R | contexto, sello, copia, confirmaciones; solo Application |
| **WP-B · Borrador** | ola 1 | R | valores por fila, portador, campo genérico, alturas |
| **WP-C · Ventana** | ola 1 | R | espera, foto, copia, reapertura, botón |
| **WP-D · Une** | ola 2 | A, B y C integrados | todo el Plugin, guardas, batería, extremo a extremo |
| **WP-X · Sabotajes** | la sesión, al final | D | §5.3 con su evidencia |

- A y B son independientes entre sí: la revisión, que era lo que compartían, la cierra antes la sesión.
- C usa `PlanCopy` (A) y `SetCarrier`, `ForNewRack` y la oferta (B). **A entrega `PlanCopy` en su primer commit** y C lo integra por merge. Mientras, C hace
  la espera, la foto, el botón y las filas de «Propiedades», que no dependen de nadie.
- Los casos de C que miran vínculos u oferta quedan rojos en su rama hasta integrar B. C entrega su lista; ninguno se da por verde antes.
- Orden de integración: A, B, C. Después se miden los C\* que cruzan paquetes.

### 5.1 Propiedad exclusiva
En `src/`, la de §2.1. S toca además las firmas de los demás archivos, una sola vez, antes de la ola 1. En pruebas, los archivos de §4 de cada paquete, y:
- **WP-A:** las reglas puras de `SelectiveDoorInsertionTests.cs` (`:192-241`), `SelectiveWriteConfirmationTests.cs` y el censo de `Reconcile(`.
- **WP-D:** las guardas de fuente de `SelectiveDoorInsertionTests.cs` (`:426-586`), `SelectiveRackDoorTests.cs:1232, 1291`, `UpdateAllRunTests.cs:923` y
  `SelectiveBatchInsertedViewDesignTests.cs:211`.

**Aviso a Largueros (CD-I74-10), antes de S.** Dos archivos en común con `e05c21cf`. Líneas exactas de `2aefb463`:
- `UV/RackCadWindowView.xaml`: un botón nuevo después de `:502`, dentro de la franja `:493-507`.
- `UV/RackCadWindowViewModel.cs`: `:508` (cómo se construye el borrador de un rack del dibujo), `:580` (dos argumentos más en la petición) y `:909` (el
  rechazo lo dice el editor).

Quien llegue segundo integra la base por merge. `RackCadWindowView.xaml.cs` no está en común: un manejador después de `:137`.

### 5.2 Mecánica
- Cada paquete: RED medido en S y guardado, implementación, focales en verde, compilación **Debug y Release** de UI y Plugin con salida temporal, y revisión
  de advertencias `CS`, `MSB`, `NU` y `NETSDK`: el CI rechaza cualquiera.
- `dotnet` de usuario (SDK 8.0.423). Salidas fuera del checkout principal.
- Criterio 10 (clásico y portables sin cambio): no añade métodos. Lo cubren `SelectiveClassicLinked*`, `G8Legacy`, `G10Legacy` y `SelectiveLibraryExport`, en
  los focales.

Focales: `dotnet test` del proyecto con `--filter`, uniendo con `|` un `FullyQualifiedName~X` por cada X:
- **WP-0**, núcleo: `SelectiveAuthoredAuthority`, `SelectiveWriteConfirmation`, `Authority`.
- **WP-R**, núcleo: `SelectiveChangeReview`, `VariablesNotices`, `RegistryCommit`.
- **WP-A**, núcleo: `SelectiveNewRackLinked`, `SelectiveCopyPlan`, `SelectiveLinkedContextRoutes`, `LinkedProperty`, `SelectiveEditorOpen`,
  `SelectiveLibraryExport`, `SelectiveDoorInsertion`, `SelectiveRackDoor`, `SelectiveWriteConfirmation`, `SelectiveReconciledSystem`,
  `SelectiveBindingIntent`, `RackMetric`, `RegistryCommit`, `Variables`.
- **WP-B**, núcleo: `SelectiveDraft`, `SelectiveLinked`. UI: `SelectiveNewRackLinkedFields`, `SelectiveDraftEditor`, `SelectiveHolguraLink`,
  `SelectivePostPeralteLink`, `SelectiveRestorePanel`, `SelectiveSafety`, `RackCadSelective`.
- **WP-C**, UI: `RackCadDraft`, `RackCadNewDraft`, `RackCadVariablesPage`, `RackCadUpdateAll`, `RackCadDrawingChange`, `RackCadRackPropertiesTab`.
- **WP-D**, núcleo: `LinkedProperty`, `SelectiveLinkedSourceGuard`, `SelectiveDoorInsertion`, `SelectiveRackDoor`, `SelectiveBatchInsertedViewDesign`,
  `SelectiveInsertedViewDesign`, `SelectiveAuthoredCarrierAdoption`, `SelectiveEditorOpen`, `UpdateAllRun`, `I60`, `ProjectVariable`, `G8Legacy`, `G9`,
  `G10Legacy`, `WorkspaceHostHardening`, `PushBackEditAllNameWriters`. UI: `RackCadLinkedInsertion`, `SelectiveSyntheticRowWindow`, `RackCadUpdateAll`,
  `RackCadSelectiveInsert`, `SelectiveClassicLinked`, `SelectiveNewRackRequest`.

- `SelectiveSyntheticRowWindow` usa foco real: no se corre a la vez que otra suite de UI ni con AutoCAD por control de pantalla.
- **Costo de la lectura al crear (R-6), dos medidas, sin instrumentación nueva en el producto:**
  1. Parte pura: tiempo de `AnswerForSelectiveOpen` y `PlanCopy` con 30 frentes y dos fondos, desde un worktree desacoplado que se borra. Va a la evidencia
     del gate.
  2. Con AutoCAD: del clic al editor, en crear, duplicar y reabrir, contra abrir un rack del dibujo. Se mide en el smoke técnico, con OV-01, 02, 13, 14 y 15.
     Sin AutoCAD no se puede dar.
- Cierre del gate, en orden: GREEN focal, diff real contra el tope, builds Debug de UI y Plugin, sabotajes, commit, Core Full y UI Full, CI y revisión del
  Coordinador.

### 5.3 Sabotajes
Cada uno se aplica solo, se mide y se retira. Si no cae nada, es un hallazgo.

| ID | Qué se desconecta | Debe caer |
|---|---|---|
| S-01 | el conversor de A-1 | los dos C de §4.1 (5 casos) y `TwoSisters…` |
| S-02 | `PlanNewRack` no compara la instancia de productos | `TheSameEffectivesWithOtherProducts…` |
| S-03 | la confirmación no compara con el sello | `ALiteralAnotherVariable…` ×4, `TwoSisters…` |
| S-04 | la confirmación no compara la observación | `ALinkAccreditedInThree…`, `AValueThatMoved…` |
| S-05 | la orden no pasa el sello a `NewRackRequest` | G-7 |
| S-06 | `PlanCopy` sin guarda | los tres casos 37 de copia, ventana y reapertura |
| S-07 | la guarda usa el catálogo nuevo en los dos lados | `TheOriginalIsMeasuredWithItsProducts…` |
| S-08 | el documento se recrea desde el diseño, sin portador | los tres casos 41 de sello, copia y ventana |
| S-09 | la foto se toma al llegar | `TheCopyIsTheDraftAtTheClick` ×3 |
| S-10 | a) la oferta (b) no mira `RegistryWritten`; b) `ChangesRegistry` siempre verdadero | a) «solo propiedades»; b) `TheAnswerSays…`, dos casos |
| S-11 | reabrir no vuelve a mirar al llegar | `PendingWorkStopsIt`, cuatro casos |
| S-12 | `Contained` no captura | `MEDIR_QUE_LANZA…`, `AMeasureThatThrows…`, `TheNoticesOfACopy…` |
| S-13 | `RegistryCommit` vuelve a pedir `Of` | `EL_COMMIT_SOLO_PIDE_LOS_BLOQUEOS` |
| S-14 | `Apply` y `WriteLinked` sin aviso de alturas | `AHandChangeThatMovesHeights…` ×4 |
| S-15 | «Actualizar todo» sin `Warning` | `TheNoticesOfVariables…`, G-5 |
| S-16 | a) la ventana ignora `LinkedContextOf`; b) al control sin fila se le da la fila | a) `ASyntheticRackRow…`; b) los dos controles «sin la fila» |
| S-17 | un archivo de ruta vuelve a una forma vieja | G-3 |
| S-18 | la ventana carga los productos de otro proveedor | G-6 |
| S-19 | replanificar conserva el aviso del plan anterior | `ADiscardedPlan…` |
| S-20 | la cabecera a mano y la respuesta de rack nuevo añaden el aviso | `WritingACabecera…`, `UpdateInsertViewAndNew…` |
| S-21 | `OffersReopen` siempre verdadero | `ItIsNotOffered…`, `OnlyAWrittenRegister…` |
| S-22 | `AsksBeforeWrite` siempre falso | `TheDraftAsksBeforeWritingOver…` |

Fronteras obligatorias de la Proposal para G2: ventana y puerta (S-16, S-17) e inserción (S-02 a S-05).

## 6. Estimación
Líneas **añadidas**; el detalle por archivo está en §2.1. En G1 el mapa acertó `src` a un +1 % y sobrestimó las pruebas un 17 %.

Por dueño: WP-0 5 (real: 6) · S 23 · WP-R 35 · WP-A 299 · WP-B 208 · WP-C 287 · WP-D 78.

| | Proposal | Este mapa | Tope | Resultado |
|---|---|---|---|---|
| `src` | 800 | ~935 | 1.000 | cabe; +17 % y 65 de margen |
| Pruebas | 4.600 | ~3.650 | 5.750 | cabe; −21 % |

- Pruebas: 97 métodos a ~34 líneas, la media medida en G1, más las puertas dobles, los pines y las guardas.
- **S adelanta unas 170 líneas** de los demás paquetes. Están dentro de las filas de arriba: no se suman otra vez.
- **Control intermedio** al integrar la ola 1, con A-1, S y R ya contadas: **~857**. Si el diff real pasa de **920**, o la proyección del gate pasa de **1.000**, se
  para y se vuelve al Coordinador: faltan ~78 del Plugin.
- Los dos archivos que pueden crecer son `Window.Drafts` y `SelectiveDoorInsertion`: suman un 37 %. WP-A y WP-C dicen su diff al llegar a la mitad.
- Las correcciones que pida la revisión se cuentan aparte (CD-L03-80).

## 7. Discrepancias
Numeración seguida de G1. «A-n»: si hace falta una enmienda.

### 7.1 Necesitan decisión antes del RED
**D-22 · `RackCadWindowViewModel.cs` necesita tres líneas; §14 admite una.**
- `:580`: portador y productos en la petición. Es la prevista.
- `:508`: construye el borrador de un rack del dibujo con `_catalog()`. Sin el contexto de la ventana, la fila sintética no puede **reabrir**, que §13.1
  exige.
- `:909`: hoy el rechazo solo dice el mensaje. Sin esta línea la ventana no sabe que el rechazo se arregla volviendo a abrir (causa a).
- *Propuesta:* ampliar a tres líneas por decisión del Coordinador, como CD-L03-79, con aviso a Largueros. Sin A-n: no cambia ninguna conducta acordada.
- *Si se niega `:508`:* la sintética reabre por «Volver a abrir» y se pierde la prueba por el dibujo. La alternativa a `:909` es leer la marca en
  `PropertiesWritten` (`:911`), que ya recibe la respuesta, pero su archivo tampoco está en §14 y no es su asunto.

**D-23 · `VariablesDoorWritten` necesita decir si se escribió el registro.**
- AR-L03-26 lo exige. Hoy `Written` es verdadero también con solo propiedades (`RackCadVariablesDoor.cs:208` (778)). Proposal §6.5 dice que esa respuesta gana
  **un** miembro, y ya lo ganó en G1 (`Notices`).
- *Propuesta:* un segundo miembro opcional al final, `RegistryWritten = false`, y la regla en el plan (`ChangesRegistry`). Decisión del Coordinador, sin A-n:
  AR-L03-26 es posterior y manda.

**D-24 · Siete pines cambian y no están en la lista de la Proposal** (tabla de §4.6).
- Ninguno relaja una conducta. Cinco son literales que ganan el contexto o la carga que §2.3 de la Proposal manda subir; uno es un censo cerrado que gana un
  llamador; uno admite el texto sellado.
- *Propuesta:* autorizarlos en bloque, con la nueva forma igual de estricta. Sin A-n.

### 7.2 Confirmaciones que no frenan el RED
- **D-25 · G-3 no queda vacía del todo.** El clásico conserva `ForProperty` de dos argumentos en `EditSelective`, porque G10-Legacy fija esa línea (`:200`).
  Esa llamada solo lee la fila, no productos. *Propuesta:* única excepción de G-3, con su razón escrita, hasta G3.
- **D-26 · Código que nadie alcanza recibe contexto igual.** La rama `authored.WithDesign(` de `RackSelectivoCommands.cs:594` no se alcanza hoy, y dos pines
  exigen el texto. `Materialize` y `RecoveryAssessment.Assess` no tienen llamadores en `src/`. *Propuesta:* pasarles el contexto y no retirarlos aquí.
- **D-27 · G-2 mantiene `SelectiveDraftEditor.cs`.** Nombra las tres propiedades porque son públicas y delegan. No es una tabla de metadatos. *Propuesta:*
  dejarlo en la lista con esa razón; `SelectiveEditorViewModel.cs` sí sale.
- **D-28 · La forma de `SelectiveChangeState` ya cambió en `778fa6ed`.** `DeflectorPosts` es ahora `DeflectorPost`, una función. `Products` va después.
  *Propuesta:* partir del cierre de G1, no de `2aefb463`.
- **D-29 · El plan de la copia no tiene archivo en §14.** Va en `SelectiveDoorInsertion.cs`, con la inserción: comparten la reconciliación. El archivo pasa de
  139 a ~290 líneas. Sin archivo nuevo.
- **D-30 · La fila sintética de la ventana comparte campo con «Fondos».** `PalletDepth` también la escribe `SetPalletDepth` (`SelectiveDraftEditor.cs:606`).
  La prueba se limita a un solo fondo. Es una limitación de la sintética, no del producto.
- **D-31 · Estados iniciales.** Sin portador, un borrador tiene los dos estados de hoy, que fija `SelectiveDraftEditorEquivalenceTests.cs:158`. Con portador,
  uno por fila: si no, tras «Descartar» el peralte quedaría sin declarar. Todo borrador de la ventana lleva portador.
- **D-32 · Etiqueta y dominio de una fila sintética.** Las tablas públicas miran el catálogo de producción. La ventana los toma del campo del contexto y de
  sus opciones, que sí conocen la fila. Sin cambios en las tablas.
- **D-33 · `RackCadWindowViewModel.UpdateAll.cs` no se toca.** No está en §14 y no hace falta: ya enseña «Escrito, con avisos» y la causa (`:355-374`).
- **D-34 · Dos textos de plantilla quedan inexactos.** `LinkedHolgurasText` y `LinkedPeralteText` (`Window.Drafts:291-300`) dicen que un rack nuevo de la
  ventana no lleva vínculos. Desde G2 sí puede; lo cierto es que **la plantilla** nace sin ellos. La Proposal los conserva y tienen pines
  (`RackCadNewDraftsTests.cs:1096-1153, 1351-1352`). *Propuesta:* conservarlos y anotarlo para U3. Si se prefiere corregirlos, es un cambio de texto y de dos
  pines.
- **D-35 · `RackCadNewDraftsTests` no cambia,** salvo los tres literales de A-2 (CD-L03-95). La Proposal preveía cambios ahí. Su puerta no tiene Variables, así que sigue la creación síncrona y literal,
  que pasa a ser el caso «sin puerta» del criterio 30.
- **D-36 · Sin puerta de Variables no hay mensaje nuevo ni «Volver a abrir».** Lo dicen las pistas de los campos (`LinkLaterText`). En AutoCAD la puerta
  siempre existe.
- **D-37 · La inserción no pide avisos.** Proposal §6.5: no se repiten en un rack nuevo. La regla «un aviso nunca impide escribir» se cumple ahí por ausencia,
  y G-8 lo fija.
- **D-38 · Mismo proveedor, misma instancia.** La ventana y las órdenes leen la misma caché estática por carpeta
  (`A/Catalogs/JsonRackCatalogProvider.cs:51-52, 75-92`). Que compartan la instancia dentro de AutoCAD es INFERENCE. Si no fuera así, **toda** inserción con
  vínculos se rechazaría por productos: se comprueba en el primer smoke, antes de la OV.

### 7.3 Obligaciones fijadas, una a una
| Obligación | Dónde queda |
|---|---|
| Anterior con sus productos, candidato con los vigentes (AR-L03-25) | §3.2, §3.6; `TheOriginalIsMeasured…`; S-07 |
| Ventana y órdenes, mismo proveedor | G-6; S-18; D-38 |
| Costo de la lectura al crear | §5.2, dos medidas |
| «Volver a abrir» solo si se escribió el registro (AR-L03-26) | §3.4, §3.7 regla 11; `OnlyAWrittenRegister…`; S-10; D-23 |
| `WithDesign` con contexto en todas sus rutas | §2.3; G-3; S-17 |
| Aviso a Largueros con líneas | §5.1 |
| El commit pide solo los bloqueos (CD-L03-83) | §3.2; `EL_COMMIT_SOLO_PIDE…`; S-13 |
| `InternalsVisibleTo` (CD-L03-76) | §1.1, S |
| Avisos de «Actualizar todo» (D-18) | §3.4; `TheNoticesOfVariables…`; S-15 |
| A-1 primero, propio y separable | WP-0; S-01 |
| Un aviso nunca impide escribir (CD-L03-82) | §3.2; tres pruebas, G-8 y S-12 |
| La pregunta «¿Escribir el borrador encima…?» (AR-L03-24) | `TheDraftAsksBeforeWritingOver…`; S-22 |

### 7.4 Respuesta del Coordinador (ronda 13)
| | Decisión |
|---|---|
| D-22 · D-23 · D-24 | sí, sin A-n (CD-L03-86, 87, 88). Un octavo pin se consulta |
| D-25 | sí, con los límites de §2.3 (CD-L03-89) |
| D-34 | se corrige con la [enmienda A-2](../../initiatives/I-74-L03-A-2.md) (CD-L03-90): los dos finales pasan a «un diseño de la biblioteca se abre sin vínculos.». Entra en WP-C si está acordada antes de su GREEN; si no, pasa a U3 |
| D-26 a D-33, D-35 a D-38 | conformes |
| Correcciones al mapa | CD-L03-91 (no reabrir lo colocado), 92 (copia sin vínculos sin registro), 93 (la espera no es de la página Variables), 94 (catálogo vacío) |

## 8. Nota para G3 (sin desarrollar)
- **CD-L03-84** · `PV/ProjectVariablesWorkspace.cs:574-580`: un literal de familia vacío enseña 0 y debe enseñar el respaldo que gobernará. Con prueba.
- **CD-L03-85** · `SS/SelectiveChangeReview.cs:99`: el dominio de una fila de familia se juzga sobre el valor crudo. Es condición de entrada de G3, con RED.
