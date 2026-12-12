# I-74-L03 G1 — Mapa ejecutable: núcleo y ruta de Variables (Proposal V3-R1 §16.1)

**Estimación revisada: ~1.170 líneas de `src` y ~3.400 de pruebas.** No pasa la regla de corte (estimado 1.000 / 5.700; tope 1.250 / 7.125). En `src`
queda un 17 % por encima de lo estimado, con un margen de unas 80 líneas: por eso §6 fija un control intermedio al cerrar la ola 1.

**Antes del RED hace falta una decisión: D-01** (una aserción de una prueba del Lote 01 contradice §8.2). D-03 y D-04 pueden esperar a G2.

## 1. Cabecera

- **Base del mapa:** HEAD `48172882` de `architecture/ampliacion-sistema-parametrico-l03`. `src/` y `tests/` son los de `f2cb60f1`. Rutas y líneas,
  medidas ahí por lectura. Nada se compiló ni se ejecutó para escribir este mapa: los «RED esperado» son predicciones y hay que medirlos.
- **Autoridad:** Proposal V3-R1 congelada (`docs/initiatives/I-74-L03-proposal-v3.md`, blob `3f579da0`; contenido acordado `a98a7b20`) y decisiones
  §§15-17. Si una fila de este mapa contradice la Proposal, manda la Proposal, salvo lo que §7 someta y se acepte.
- **Alcance de G1:** el catálogo sigue con **tres** filas. Ninguna fila real usa una familia. El borrador, la puerta del rack, la inserción, el
  clásico y el panel no cambian de conducta.
- **Abreviaturas:** `A/` = `src/RackCad.Application/`, `P/` = `src/RackCad.Plugin/`, `U/` = `src/RackCad.UI/`, `T/` = `tests/RackCad.Tests/`, `TU/` =
  `tests/RackCad.UI.Tests/`. `PV/` = `A/ProjectVariables/`, `SS/` = `A/Systems/Selective/`, `VR/` = `A/VentanaRackCad/`.
- **Vocabulario** (Proposal §2): *fila* = descriptor de una propiedad; *productos* = `RackCatalog`; *contexto* = filas + productos; *destino* = dónde
  vive el valor; `A` = estado anterior, `A₀` = el anterior sin sus fuentes rotas, `C` = candidato, `E` = efectivo del plan.

**Tipos de prueba.** **C**: conductual, su RED se mide sobre **S**. **C\***: conductual, su RED se mide retirando la corrección (WP-X). **K**:
caracterización, verde en la base y verde al final. **(control)**: caso de una C que puede estar verde en S.

**Reglas del RED**
- Cae por aserción y por la razón que vigila. Nunca por compilación ni por la excepción de un stub.
- Cada identificación tiene al menos un método que no es control y cae.
- Orden dentro de cada paquete: escribir las pruebas sobre S → medir el RED y guardar la lista → implementar → GREEN focal.
- Las pruebas son un techo, no una meta. Lo que ya cubre la batería por catálogo no se repite en otra clase.

**Superficie S** (un commit de la sesión, antes de los paquetes). Compila con **todas** las firmas de §3 y conserva la conducta de la base:

| API nueva | Qué hace en S |
|---|---|
| Formas con `SelectiveLinkedContext` | delegan en la forma de hoy e **ignoran** el contexto |
| Filas de `SelectiveLinkedProperties` | sin texto, campo ni encaje (nulos). `Labels`, `Inputs` y `LinkableFields` siguen con sus tablas. `Fields` vacío |
| `SelectiveLinkedContext` | completo: es un dato |
| `SelectiveLinkedValues` | fila de rack: completo. Fila de familia: `Locate` da siempre «presente» con índice 0; `Value` y `TryWrite` usan la selección 0; si no la hay, `TryWrite` devuelve `true` y no hace nada. Nunca lanza |
| `LinkedPropertyDomains` | el valor nuevo del enum existe y se juzga `> 0`, como cae hoy el ternario; `Of` sigue dando `Positive` sin fila; `Requirement` solo distingue `NonNegative` |
| Resultado «destino no utilizable» (9 y 7) | el valor existe y nadie lo produce |
| `SelectiveChangeReview` | sin hallazgos; `NoticeText()` nulo. Las funciones nuevas de los dueños devuelven vacío |
| `IsSameDecision` | compara rack, propiedad y causa; **no** la fuente. `SourceText` nulo |
| Puerta de Variables y página | miembros nuevos en nulo; `PlanWrite` con contexto no compara reparaciones ni calcula avisos |

El Plugin no se toca en S. S cierra con build de la solución y con las clases focales existentes en verde, sin editar ninguna prueba.

**Convenciones.** `T/` raíz: `namespace RackCad.Tests`; `TU/`: `RackCad.UI.Tests`. Los nombres siguen la vecina: MAYÚSCULAS en español en las clases
de núcleo y de commit; PascalCase en español en `BindingInspection*`; inglés PascalCase en `Workspace/`. «Theory ×n» = n casos; el resto, `[Fact]`.

**Clases y archivos de prueba nuevos**

| Archivo | Contenido | Vecina de estilo | Dueño |
|---|---|---|---|
| `T/LinkedPropertyContractCases.cs` | datos de la batería: filas, valores, racks y los dos contextos sintéticos. Sin pruebas | `PostPeralteCommitFixture` | S |
| `T/LinkedPropertyContractTests.cs` (parcial) | batería: resolver, fórmula, dominio, congelar, ida y vuelta, BOM | `LinkedPropertyKernelTests` | WP-A |
| `T/LinkedPropertyContractTests.Variables.cs` (parcial) | batería: propagar, eliminar, reparar, desvincular | ídem | WP-C |
| `T/SelectiveLinkedValuesTests.cs` | lector y escritor | `LinkedPropertyKernelTests` | WP-A |
| `T/BindingInspectionTargetTests.cs` | destino no utilizable, con y sin productos | `BindingInspectionDomainTests` | WP-A |
| `T/SelectiveChangeReviewTests.cs` | validador | `RegistryCommitAccreditationTests` | WP-B |
| `T/SelectiveLinkedSourceGuardTests.cs` | guardas de fuente | `WorkspaceHostSourceGuardTests` | WP-C |
| `T/Workspace/VariablesRepairAccreditationTests.cs` | reparaciones confirmadas | `ProjectVariablesBatchReviewTests` | WP-C |
| `T/Workspace/VariablesNoticesTests.cs` | avisos por variable y paridad | `ProjectVariablesBatchTests` | WP-C |

## 2. Superficie de `src/` en G1

### 2.1 Archivos que cambian

| Archivo | Qué cambia | Dueño |
|---|---|---|
| `PV/SelectiveLinkedProperties.cs` | la fila gana destino, texto, campo y encaje; las tres filas, completas. Siguen los ctores de 6 y 7 argumentos (`:26, 37`) y los cuatro accesores: los usan las pruebas sintéticas | WP-A |
| `PV/SelectiveLinkedPropertyLabels.cs` | se deriva de las filas (la tabla `:16-24` desaparece); gana `Fields` | WP-A |
| `PV/SelectiveLinkedContext.cs` | **nuevo**: contexto | WP-A |
| `PV/SelectiveLinkedValues.cs` | **nuevo**: lector y escritor, único que llama a los accesores | WP-A |
| `PV/LinkedPropertyDomains.cs` | tercer dominio, juicio exhaustivo, `Of` nulo sin fila (hoy cae a `Positive`, `:42-45`), tabla de textos | WP-A |
| `PV/LinkedPropertyEditSession.cs` | `OutOfDomainMessage` (`:593-597`) pide el texto a la tabla | WP-A |
| `PV/LinkedPropertyReconciler.cs` | accesores `:253, 254, 312` → lector, sin productos (G2 pasa el contexto) | WP-A |
| `PV/BindingInspection.cs` | forma con documento y contexto; resultado 9; el texto del dominio dentro del detalle | WP-A |
| `PV/SelectiveLinkedPropertyKernel.cs` | `InspectBindings` (`:138`) y `Assess` (`:178`) con contexto | WP-A |
| `SS/SelectiveEffectiveDesignResolver.cs`, `SS/SelectiveEffectiveResolution.cs` | formas con contexto; resultado 7; escribe con el escritor (hoy `:184`) | WP-A |
| `SS/SelectiveEditorOpen.cs`, `SS/SelectiveOpeningObservation.cs` | accesores `:215` y `:68` → lector, sin productos | WP-A |
| `A/Persistence/SelectivePalletDesignDocument.cs` | `WithDesign` con contexto; accesores `:391` → lector y escritor | WP-A |
| `VR/SelectiveSplitFitGuard.cs` | `InputEntries` (`:105-111`) se deriva de las filas con encaje; `Inputs` igual | WP-A |
| `VR/SelectiveDraftEditor.AllPosts.cs`, `VR/SelectiveDraftEditor.cs`, `VR/SelectiveReconciledSystem.cs`, `VR/RackCadRackDoor.cs` | accesores (`:223`; `:1258`; `:73`; `:421, 439, 440`) → lector y escritor, sin productos; `DomainText` (`AllPosts.cs:235-237`) pide el texto a la tabla | WP-A |
| `U/VentanaRackCad/SelectiveEditorViewModel.cs` | `LinkableFields` (`:663-668`) se deriva de `SelectiveLinkedPropertyLabels.Fields`. El record `LinkableField` y sus usos (`:671, 813, 2995`; `.AllPosts.cs:148`) no cambian | WP-A |
| `U/VentanaRackCad/SelectiveLinkedFieldItem.cs` | `OutOfDomainText` (`:368-374`) pide el texto a la tabla | WP-A |
| `P/KindHandlers/SelectiveKindHandler.cs` | `:70` pasa el contexto de su catálogo | WP-A |
| `SS/SelectiveChangeReview.cs` | **nuevo**: validador antes/después | WP-B |
| `SS/SelectiveCabeceraHeightReview.cs` | lectura de todo el sistema, comparación «peor» y texto agrupado | WP-B |
| `SS/SelectiveDesviadorPlan.cs`, `SS/SelectiveParrillaPlan.cs` | hallazgo agregado y su texto | WP-B |
| `VR/SelectiveSafetyView.cs`, `U/VentanaRackCad/RackCadSafetyPanel.cs` | `:363` y `:650-657, 817-818` piden el hallazgo y el texto a su dueño | WP-B |
| `PV/PlanReadSet.cs` | `SourceText` e `IsSameDecision` en `RepairDecisionObservation` | WP-C |
| `PV/ProjectVariableMutationPreflight.cs` | formas internas con contexto; `ReadSymbols` (`:706`) pasa a interno | WP-C |
| `PV/ProjectVariableIntent.cs` | `Run` con contexto (`:146`) | WP-C |
| `PV/ProjectVariablesBatch.cs` | `Plan` con contexto; el plan lleva las observaciones de las reparaciones | WP-C |
| `PV/ProjectVariablesWorkspace.cs` | `Build` con contexto; `LiteralOf` (`:570-576`) con el lector | WP-C |
| `PV/RegistryCommit.cs` | un solo contexto; causas también con `Replace`; validador; estado anterior compartido con los avisos | WP-C |
| `VR/RackCadVariablesDoor.cs` | reparaciones confirmadas y avisos | WP-C |
| `U/VentanaRackCad/VariablesPageViewModel.cs`, `U/VentanaRackCad/RackCadWindowViewModel.Variables.cs` | productos de la ventana, petición y texto final | WP-C |
| `P/ProjectVariableMutationExecutor.cs`, `P/RackVariablesCommands.cs`, `P/VentanaRackCad/RackCadVariablesDoorCommands.cs`, `P/VentanaRackCad/RackCadUpdateAllCommands.cs` | una carga de productos por orden, pasada al plan y al ejecutor | WP-C |

**De la allowlist, no cambian en G1:** `LinkedPropertyOptions.cs`, `LinkedPropertyEditState.cs`, `ProjectPropertyIds.cs`, `SelectiveBindingIntent.cs`,
`RecoveryAssessment.cs`, `SelectiveLibraryExport.cs`, `RackMetricRequest.cs`, `SelectiveDoorInsertion.cs`, `SelectiveDraftEditor.Splits.cs`,
`RackCadUpdateAll.cs` (D-16).

### 2.2 Las 13 llamadas al resolutor que reciben contexto

| Archivo | Líneas | De dónde sale el contexto |
|---|---|---|
| `PV/ProjectVariableMutationPreflight.cs` | `:248, 392, 424, 504, 560, 577, 687` (7) | parámetro |
| `PV/ProjectVariablesBatch.cs` | `:432, 490` (2) | parámetro |
| `PV/RegistryCommit.cs` | `:412, 421, 440` (3) | `SelectiveLinkedContext.Of(catalog)`, una vez por commit |
| `P/KindHandlers/SelectiveKindHandler.cs` | `:70` (1) | el catálogo que ya recibe |

Reciben también el contexto, en esos archivos, la inspección (`Preflight :745, 767`; `RegistryCommit :261`), `Assess` (`Preflight :640`;
`RegistryCommit :428`; `Workspace :508`) y los usos de `SelectiveLinkedProperties.All` (`Preflight :385, 474, 544, 639`; `Batch :449`;
`Workspace :488`; `RegistryCommit :487, 500`).

### 2.3 Formas viejas que siguen, y para quién, hasta G2

Cada una queda como sobrecarga de una línea que pasa `SelectiveLinkedContext.WithoutProducts`.

| Forma sin contexto | Quién la usa en `src/` después de G1 |
|---|---|
| `Resolve(authored, projectVariables)` | `SS/SelectiveLibraryExport.cs:69` |
| `ResolveAccredited(authored, read)` | `A/ComputedParameters/RackMetricRequest.cs:87`, `P/Views/RackProjectionKindSessions.cs:279` |
| `ResolveAgainst(authored, registry)` | `PV/LinkedPropertyReconciler.cs:215`, `SS/SelectiveEditorOpen.cs:194` |
| `WithDesign(design, id, name)` | `PV/LinkedPropertyReconciler.cs:187`, `P/RackSelectivoCommands.cs:594` |
| `Link` y `Unlink` del preflight | `PV/SelectiveBindingIntent.cs:157-158`, por `P/RackSelectivoCommands.cs:531` |
| `ProjectVariableMutationExecutor.Execute(document, plan)` | `P/RackSelectivoCommands.cs:539` |
| `InspectBinding` sin documento | `PV/RecoveryAssessment.cs:185` (sin llamadores en `src/`) |
| Las demás: `Batch.Plan`, `PlanWrite`, `Workspace.Build`, `Workspace()`, `ProjectVariableIntentPreflight.Run`, el resto del preflight, `Assess`, `InspectBindings`, `ResolveWith` | **nadie**: solo las pruebas |

Además, ocho archivos llaman al lector con `WithoutProducts` hasta que G2 les pase el suyo (D-07). Las dos listas son la **lista cerrada** de la
guarda G-3 (§4.3).

## 3. Contratos entre paquetes

Las firmas son literales. S las deja compilando. Cambiar una exige avisar a la sesión antes.

### 3.1 La fila (WP-A)

```csharp
internal sealed record SelectiveLinkedText(string Title, string WithArticle, string Possessive, string Indefinite, bool Feminine, int Order);
internal sealed record SelectiveLinkedFit(int Order, string DraftName, string Cause);

// Público: RackCad.UI no ve los internos de Application. ShortLabel es nulo en las tres filas de hoy.
public sealed record SelectiveLinkedField(PropertyId Property, string Key, string ShortLabel, string Unit, string Hint, int Order);

// Unión cerrada de dos casos.
internal abstract record SelectiveLinkedTarget
{
    private SelectiveLinkedTarget() { }

    internal sealed record Rack(
        Func<SelectivePalletDesignDocument, double> ReadAuthored, Action<SelectivePalletDesignDocument, double> WriteAuthored,
        Func<SelectivePalletDesign, double> ReadEffective, Action<SelectivePalletDesign, double> WriteEffective) : SelectiveLinkedTarget;

    internal sealed record Family(
        string Type, string Noun, string Plural, bool Feminine, double Fallback,
        Func<SafetySelectionDocument, double?> ReadAuthored, Action<SafetySelectionDocument, double> WriteAuthored,
        Func<SelectiveSafetySelection, double> ReadEffective, Action<SelectiveSafetySelection, double> WriteEffective) : SelectiveLinkedTarget;
}

// Ctor nuevo de SelectiveLinkedPropertyDescriptor. Los de 6 y 7 argumentos delegan en él con un destino Rack y sin metadatos.
// Propiedades nuevas: Target, Text, Field y Fit. ReadAuthored, WriteAuthored, ReadEffective y WriteEffective siguen, para las filas de rack.
internal SelectiveLinkedPropertyDescriptor(PropertyId propertyId, VariableType variableType, LinkedPropertyDomain domain,
    SelectiveLinkedTarget target, SelectiveLinkedText text = null, SelectiveLinkedField field = null, SelectiveLinkedFit fit = null)

// SelectiveLinkedPropertyLabels (pública): en el orden de la ventana.
public static IReadOnlyList<SelectiveLinkedField> Fields { get; }
```

Contenido de las tres filas, igual al de hoy (la prueba censal lo fija):

| Token | Texto (título / artículo / posesivo / indefinido / género / orden) | Campo (clave, unidad, nota, orden) | Dominio | Encaje |
|---|---|---|---|---|
| `selective.verticalClearance` | Holgura vertical / la holgura vertical / su holgura vertical / una holgura vertical / f. / 0 | `clearance`, in, «Sobre cada tarima.», 1 | `NonNegative` | — |
| `selective.palletTolerance` | Holgura horizontal / la holgura horizontal / su holgura horizontal / una holgura horizontal / f. / 1 | `tolerance`, in, «A los lados de cada tarima.», 0 | `NonNegative` | orden 1, sin nombre corto, «porque el largo del larguero depende de la holgura horizontal» |
| `selective.postPeralte` | Peralte del poste / el peralte del poste / su peralte / un peralte / m. / 2 | `peralte`, in, sin nota, 2 | `Positive` | orden 0, «el peralte», «porque cada poste intermedio ocupa más con más peralte» |

### 3.2 Contexto, lector y escritor (WP-A → WP-C)

```csharp
public sealed class SelectiveLinkedContext
{
    internal SelectiveLinkedContext(LinkedPropertyDescriptorSet properties, RackCatalog products);   // solo pruebas
    public static SelectiveLinkedContext WithoutProducts { get; }                                   // filas de producción, sin productos
    public static SelectiveLinkedContext Of(RackCatalog products);                                  // filas de producción; nulo = sin productos
    internal LinkedPropertyDescriptorSet Properties { get; }
    public RackCatalog Products { get; }
    public bool HasProducts { get; }                                                                // alguna pieza en SafetyElements
}

internal enum SelectiveLinkedTargetState { Present = 1, Absent = 2, Undetermined = 3, NoProducts = 4 }

/// Index: la selección que gobierna un LITERAL (la primera de la familia), o -1. Problem: el texto de Proposal §5; nulo si está presente.
internal readonly record struct SelectiveLinkedLocation(SelectiveLinkedTargetState State, int Index, string ElementId, string Problem);

internal static class SelectiveLinkedValues
{
    internal static SelectiveLinkedLocation Locate(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context);
    internal static SelectiveLinkedLocation Locate(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context);
    internal static double? Raw(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context);
    internal static double? Value(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context);
    internal static double? Value(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context);
    internal static bool TryWrite(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, double value, SelectiveLinkedContext context, out string problem);
    internal static bool TryWrite(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, double value, SelectiveLinkedContext context, out string problem);
}
```

- **Fila de rack:** siempre presente, índice -1; `Raw` y `Value` dan el campo tal cual, también fuera de dominio. Nunca nulos.
- **Fila de familia:** `Value` aplica la regla del centinela (§2.2): si el dominio admite el crudo, el crudo; si no, `Fallback`. Nulo si no hay
  selección que gobierne. Sin vínculo gobierna la primera de la familia aunque el destino sea «indeterminado».
- `Locate` salta las mismas selecciones que `ToDomain` (nulas y con `ElementId` en blanco, `SelectivePalletDesignDocument.cs:522-527`) y compara ids
  sin distinguir mayúsculas, con `SelectiveSafetyFamilies.VariantsOfType` (sin editar ese archivo).
- `TryWrite` escribe solo con destino presente. Si no, `false`, `problem` = el texto de `Locate` y ningún cambio.
- El texto de «dos o más» dice el número: «dos topes»; con más, «3 topes».

### 3.3 Dominio e inspección (WP-A → WP-C)

```csharp
public enum LinkedPropertyDomain { /* los dos de hoy, sin moverse */ EvenIntegerAbove8 }

public static bool Accepts(LinkedPropertyDomain domain, double value);          // exhaustivo; un valor fuera del enum no admite nada
public static LinkedPropertyDomain? Of(PropertyId propertyId);                  // nulo sin fila
public static string Requirement(LinkedPropertyDomain? domain);                 // el fragmento común de los tres sitios
```

| Dominio | `Requirement` |
|---|---|
| `Positive` | «debe ser un número mayor que cero.» |
| `NonNegative` | «debe ser un número mayor o igual que cero.» |
| `EvenIntegerAbove8` | «debe ser un entero par mayor de 8.» |
| nulo o desconocido | «no se puede comprobar en esta versión.» |

```csharp
internal static BindingInspection InspectBinding(string rawPropertyToken, SelectivePropertyValueDocument rawReference,
    SelectivePalletDesignDocument authored, SelectiveLinkedContext context, UsableProjectVariablesRegistry registry, RegistryEvaluation evaluation);

BindingInspectionOutcome.FatalUnusableTarget = 9      // entra en IsFatal; nunca se ofrece para reparar
SelectiveEffectiveOutcome.UnusableTarget = 7          // lo da OutcomeOf (SelectiveEffectiveDesignResolver.cs:200)

// SelectiveLinkedPropertyKernel
internal static IReadOnlyList<BindingInspection> InspectBindings(SelectivePalletDesignDocument authored, SelectiveLinkedContext context, UsableProjectVariablesRegistry registry);
internal static RackRepairabilityAssessment Assess(SelectivePalletDesignDocument authored, SelectiveLinkedContext context, UsableProjectVariablesRegistry registry);

// SelectiveEffectiveDesignResolver: el contexto, siempre el último
public SelectiveEffectiveResolution Resolve(SelectivePalletDesignDocument authored, ProjectVariablesDocument projectVariables, SelectiveLinkedContext context);
public SelectiveEffectiveResolution ResolveAccredited(SelectivePalletDesignDocument authored, ProjectVariablesReadResult read, SelectiveLinkedContext context);
internal SelectiveEffectiveResolution ResolveAgainst(SelectivePalletDesignDocument authored, UsableProjectVariablesRegistry registry, SelectiveLinkedContext context);

// SelectivePalletDesignDocument
public SelectivePalletDesignDocument WithDesign(SelectivePalletDesign design, string id, string name, SelectiveLinkedContext context);
```

- Orden de la inspección: token → fila → **destino** → fuente → registro → dominio. El destino va antes que la fuente: sin destino, el rack no se
  puede reparar.
- Detalle del destino: «propiedad '…': » + `Problem` + «.». Detalle del dominio: «propiedad '…': el valor queda fuera de dominio: » +
  `Requirement`. En los dos, «…» es el token. La parte «fuera de dominio» se conserva: la fija `T/SelectiveEffectiveDesignResolverTests.cs:378`.
- Las formas viejas de `InspectBinding` (`:211, 223`) pasan `authored: null`. Con un documento nulo, una fila de familia da «sin productos».

### 3.4 Validador y dueños (WP-B → WP-C)

```csharp
internal enum SelectiveChangeRule { SplitFit = 1, Domain = 2, HeaderHeight = 3, DeflectorClearance = 4, EmptyParrilla = 5 }
internal enum SelectiveChangeSeverity { Block = 1, Notice = 2 }

internal sealed record SelectiveChangeFinding(SelectiveChangeRule Rule, SelectiveChangeSeverity Severity, string Place, bool IsWorse, string Text,
    SelectiveSplitKey? Split = null);

/// Un lado de la comparación. Judged: las propiedades vinculadas o recién escritas, las únicas que juzga el dominio.
/// DeflectorPosts: nombre del poste por DeflectorKey (SelectiveSafetyRows); sin él, «P<n+1>».
internal sealed record SelectiveChangeState(SelectivePalletDesign Design, SelectiveRackSystem System,
    IReadOnlyCollection<PropertyId> Judged = null, IReadOnlyDictionary<int, string> DeflectorPosts = null);

internal sealed class SelectiveChangeReview
{
    internal const string UnverifiedText = "No se pudo comprobar la altura de las cabeceras, el claro de los desviadores ni las parrillas.";
    internal static SelectiveChangeReview Of(SelectiveChangeState previous, SelectiveChangeState candidate, SelectiveLinkedContext context);
    internal IReadOnlyList<SelectiveChangeFinding> Findings { get; }
    internal string NoticeText();      // un texto por rack, solo con los avisos; nulo si no hay
}

// SelectiveCabeceraHeightReview
public static IReadOnlyList<SelectiveCabeceraHeightDestinationFinding> OfSystem(SelectiveRackSystem system);   // UsableCustomAt en todos los fondos y postes
internal static bool IsWorse(SelectiveCabeceraHeightDestinationFinding before, SelectiveCabeceraHeightDestinationFinding after);
internal static string DescribeChanged(IReadOnlyList<SelectiveCabeceraHeightDestinationFinding> findings, int maximum);

// SelectiveDesviadorPlan
public ClearanceIssue NarrowestClearance { get; }                                                   // en Result: el de menor Clear; nulo sin ninguno
public static string ClearanceText(ClearanceIssue issue, double longitud, string post);

// SelectiveParrillaPlan
public static IReadOnlyList<Cell> EmptyCells(IReadOnlyList<Cell> cells, SelectiveSafetySelection selection);   // encendidas y sin ninguna parrilla
public static string EmptyText(IReadOnlyList<Cell> cells, int maximum = 4);                                   // nulo sin celdas
```

- `previous` nulo: solo se juzga el dominio (D-11). Las reglas que comparan no dan nada.
- Orden de `Findings` y de `NoticeText()`: alturas severas, alturas informativas, claro, parrillas. Máximo de seis lugares por regla y « y N más».
- **Alturas.** Nuevo: ese (fondo, poste) no tenía hallazgo. Peor: pasa a `Severe`, o sigue `Severe` y le falta más, con la tolerancia de 0.5 in que ya
  tiene la revisión (`:54`). Textos de `DescribeChanged`:
  - «Cabeceras por debajo del nivel de carga superior: F1, Poste 2 (120 in; nivel a 130 in). El larguero o la tarima superiores sobresaldrían por
    encima del poste.»
  - «Cabeceras que difieren del alto resuelto: F1, Poste 2 (120 in; resuelto 126 in). El corte lateral y el frontal pueden dejar de coincidir.»
- **Claro.** `ClearanceText` es **tal cual** el de hoy: «Nota: el claro mínimo entre niveles con desviador es de … in en P2, menor que la
  longitud de … in. Prueba … in o menos, o quita ese nivel en la tabla.», o «… Quita ese nivel en la tabla.» cuando no hay un par mayor de 8 que quepa
  (`RackCadSafetyPanel.cs:650-657`).
- **Parrillas.** `EmptyText` es **tal cual** el de hoy: «No cabe ninguna parrilla en F1 · larguero 2: ahí no se dibuja ninguna.» (`:817-818`). El
  panel usa 4; el aviso, 6.
- El validador no declara constantes numéricas propias ni nombra `RackOutputDecision` o `RackOutputVerdict`. El máximo de lugares entra en
  `NoticeText` desde `SelectiveCabeceraHeightReview.NoticePlaces` (constante del dueño, 6).

### 3.5 Variables (WP-C, para la sesión y G2)

```csharp
// RepairDecisionObservation (Capture no cambia de firma; toma el texto en ese momento)
internal string SourceText { get; }
public bool IsSameDecision(RepairDecisionObservation other);      // rack, propiedad, SourceText y causa

// ProjectVariableMutationPreflight: INTERNAS (D-02). El contexto, el último
internal static VariableMutationPreflightResult ChangeValue(ProjectVariablesDocument registry, VariableId variableId, VariableDefinition definition, IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context);
internal static VariableMutationPreflightResult ChangeDefinition(/* igual */ SelectiveLinkedContext context);
internal static VariableMutationPreflightResult UnlinkAllAndDelete(ProjectVariablesDocument registry, VariableId variableId, IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context);
internal static VariableMutationPreflightResult Link(ProjectVariablesDocument registry, string rackId, PropertyId propertyId, VariableId variableId, IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context);
internal static VariableMutationPreflightResult Unlink(ProjectVariablesDocument registry, string rackId, PropertyId propertyId, IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context);
internal static VariableMutationPreflightResult RepairBrokenRack(ProjectVariablesDocument registry, string rackId, IReadOnlyList<ProjectVariableScanEntry> entries, bool confirmed, SelectiveLinkedContext context);

public static VariableMutationPreflightResult Run(ProjectVariableIntent intent, ProjectVariablesDocument registry, IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context);
public static ProjectVariablesBatchResult Plan(ProjectVariablesReadResult registry, IReadOnlyList<ProjectVariableScanEntry> entries, ProjectVariablesBatchRequest request, SelectiveLinkedContext context);
public static ProjectVariablesWorkspace Build(ProjectVariablesReadResult registry, IReadOnlyList<ProjectVariableScanEntry> entries, SelectiveLinkedContext context);

// RegistryCommit: Prepare(plan, lastRead, currentRacks, catalog) no cambia de firma y delega en
internal static RegistryCommitPreparation PrepareWith(MutationPlan plan, ProjectVariablesReadResult lastRead, IReadOnlyList<ProjectVariableScanEntry> currentRacks, SelectiveLinkedContext context);
internal static SelectivePalletDesign PreviousOf(SelectivePalletDesignDocument drawn, UsableProjectVariablesRegistry registry, SelectiveLinkedContext context,
    out IReadOnlyList<PropertyId> retired, out string reason);    // A, o A₀ si se puede reparar; nulo con su razón si no

// Puerta de Variables. Todo lo nuevo, opcional y al final
public sealed record VariablesRackNotice(string RackId, string Text);                                // RackId nulo: vale para todo el lote
VariablesDoorWrite(…, IReadOnlyList<RepairDecisionObservation> ConfirmedRepairs = null)
VariablesDoorWritten(…, IReadOnlyList<VariablesRackNotice> Notices = null)
VariablesWritePlan(…, IReadOnlyList<VariablesRackNotice> Notices = null)
public ProjectVariablesWorkspace Workspace(SelectiveLinkedContext context);
public static VariablesWritePlan PlanWrite(ProjectVariablesReadResult registry, IReadOnlyList<ProjectVariableScanEntry> entries, CustomPropertiesReadResult projectProperties, VariablesDoorWrite write, SelectiveLinkedContext context);
public static VariablesDoorWritten AnswerForWrite(long requestId, bool variablesWritten, IReadOnlyList<string> redrawnRacks, int viewsRedrawn, bool propertiesWritten, string propertiesError, IReadOnlyList<VariablesRackNotice> notices = null);

// Página y ejecutor
public VariablesPageViewModel(SessionId session, Func<IReadOnlyList<string>, IReadOnlyList<(string RackId, string Name)>> conflictsOf = null, Func<RackCatalog> products = null);
internal static MutationExecutionResult Execute(Document document, MutationPlan plan, RackCatalog catalog);
```

### 3.6 Reglas de la ruta de Variables (las cumple WP-C)

1. **La página** fija su contexto al cargar (`Load`, `:631`), con los productos de la ventana (`_catalog`, `RackCadWindowViewModel.cs:68`), y lo usa
   en `Workspace(context)` y en `ProjectVariablesBatch.Plan` (`:969`). `BuildWrite` (`:672`) manda como `ConfirmedRepairs` las decisiones de
   `_analysis.Plan.PlanReadSet`. «Actualizar todo» usa el mismo `BuildWrite` (`RackCadWindowViewModel.UpdateAll.cs:504`): no necesita cambio.
2. **El lote** (`ProjectVariablesBatch.cs:389-403, 488-505`):
   - guarda las `RepairDecisionObservations` de cada `RepairBrokenRack`, que hoy descarta;
   - **no** copia sus observaciones «After»: están medidas con el registro base (`ProjectVariableMutationPreflight.cs:691-693`);
   - al final, para los racks reparados, junta `ReadSymbols(authored[rack])` **sin repetir** y los mide con `finalEvaluation`. Así un símbolo aparece
     una vez, aunque lo usen dos racks (el ctor de `PlanReadSet` lanza si se repite en una fase, `PlanReadSet.cs:316-319`), y una variable que el
     mismo lote elimina no se observa.
3. **La orden** (`PlanWrite`) planifica con lo que acaba de leer y compara las decisiones nuevas con `ConfirmedRepairs`: mismo número y
   `IsSameDecision` una a una (las dos listas salen ordenadas del ctor). Si no, `Refused` con «Los vínculos por reparar» + `ChangedSinceRead` en
   plural, como ya hace con las propiedades del proyecto. `ConfirmedRepairs` nulo vale por «ninguna»: con reparaciones en el plan, se rechaza.
4. **El commit.** Orden en las dos ramas: registro esperado o definición esperada → **causas** de las reparaciones, contra el registro releído →
   «Before» → `AccreditRacksInScope` → «After», contra el registro que se escribirá. La causa va antes del ámbito (lo fijan
   `G9ConformanceFixTests.cs:35, 71`). «After» pasa detrás del ámbito (D-01). No se compara la fuente (D19, D20). El ámbito, el disparo, `SameFit` y
   los textos no cambian.
5. **Encaje en el commit:** el paso 6 de `AccreditRacksInScope` pide al validador los hallazgos `SplitFit` y sigue componiendo `PropagationRefusal`
   con sus claves.
6. **Avisos.** Los calcula `PlanWrite`, una vez, cuando el plan se puede escribir. Nunca `Batch.Plan`, que es también la vista previa. Por cada rack
   del plan:
   - anterior: `PreviousOf` sobre `Destinations[0].Authored` con el registro base; candidato: `AuthoredOutput` resuelto con el registro que quedará;
   - si ningún efectivo de ninguna fila cambia exactamente, nada;
   - los dos sistemas se resuelven de nuevo **desde los documentos**. Nunca sobre `RackMutation.EffectiveOutput`: las filas del panel imponen
     profundidad en las cabeceras del sistema que reciben (ARQ-43-10, `RackCadSafetyRows.cs:78-81`);
   - sin `HasProducts` o sin `SelectiveSplitFitGuard.HasCatalog`: una sola entrada con `RackId` nulo y `UnverifiedText`. Anterior no acreditable: esa
     frase en su rack.
7. **`AnswerForWrite`** pone los avisos en la respuesta solo si `variablesWritten`. `Message` no cambia.
8. **`EndWriting`** (`:699-731`) añade al final de su texto, por cada aviso, el nombre del rack, que la página ya conoce, «: » y el texto. No es
   un error.
9. **El Plugin:** cada orden carga los productos una vez (`RackCatalogLoader.Load()`), hace con ellos `SelectiveLinkedContext.Of(products)` y pasa el
   mismo objeto al ejecutor.
   - `RACKVARIABLES`, la ventana clásica, lo hace en cada vuelta de su bucle, porque en cada vuelta relee el dibujo.
   - «Actualizar todo» planifica en `PreflightVariables` (`:257-263`) y escribe en `ApplyVariables` (`:395-419`): guarda en un campo los productos de
     la primera, con su cargador (`LateralHeaderDrawService.LoadCatalog()`, que reenvía al mismo), y usa ese objeto en la segunda. No pasa los avisos
     (D-18). Sus cargas del Selectivo (`:210, 310`) no cambian. `Execute(document, plan)` conserva el literal
     `var catalog = RackCatalogLoader.Load();` y delega.

## 4. Pruebas

Columnas: P · Tipo · Método · Afirma · RED esperado en S. Todas son Core salvo donde dice UI.

### 4.1 WP-A — núcleo

**Batería.** `T/LinkedPropertyContractCases.cs` da cinco filas: las tres de producción y dos sintéticas, cada una con su contexto, un valor válido,
otro válido, uno fuera de dominio, un literal congelado y cómo preparar el rack. Sintética de rack: `selective.palletDepth` sobre `PalletDepth`, un
fondo, `Positive`. Sintética de familia: `selective.safety.parrillaFrente` sobre `ParrillaFrente`, tipo `PARRILLA`, `Positive`, respaldo 0 (= el ancho
de la tarima, como hoy el campo vacío). La lista exacta de tokens va escrita ahí.

| P | Tipo | Método (`LinkedPropertyContractTests.cs`) | Afirma | RED en S |
|---|---|---|---|---|
| 01 | C (control) | `LA_BATERIA_RECORRE_EXACTAMENTE_ESTAS_FILAS` | las filas de producción son las tres de la lista; las sintéticas no están en `SelectiveLinkedProperties.All` | verde |
| 01 | C | `RESOLVER_APLICA_LA_VARIABLE_SOLO_A_SU_PROPIEDAD` (Theory ×5) | efectivo = variable; el resto del diseño serializado, igual que sin vínculo | las sintéticas dan `UnknownPropertyId` |
| 01 | C | `RESOLVER_APLICA_LA_FORMULA` (×5) | `=X*2` → el doble | ídem |
| 01, 12 | C | `UN_VALOR_FUERA_DEL_DOMINIO_FALLA_CON_SU_TEXTO_Y_NO_APLICA_NADA` (×5) | falla; el error contiene `Requirement` de su dominio | el detalle no dice el dominio |
| 01 | C | `CONGELAR_CONSERVA_EL_LITERAL_DETRAS_DEL_VINCULO` (×5) | `WithDesign` con contexto: el campo congelado no toma el efectivo | las sintéticas guardan el efectivo |
| 01 | C | `IDA_Y_VUELTA_CONSERVA_FUENTE_LITERAL_Y_DATOS_DESCONOCIDOS` (×5) | store → documento → resolver: igual | las sintéticas no resuelven |
| 01 | C | `EL_BOM_RECIBE_EL_EFECTIVO_DE_LA_FILA` (×5) | los tres pasos de `BuildBom` con contexto dan el mismo BOM que un rack con ese literal | las sintéticas no resuelven |
| 01 | C (control) | `SIN_LA_FILA_EL_TOKEN_SE_RECHAZA` (×2) | con el contexto de producción, `UnknownPropertyId` | verde |

| P | Tipo | Método (`SelectiveLinkedValuesTests.cs`) | Afirma | RED en S |
|---|---|---|---|---|
| 04 | C | `LOS_CUATRO_DESTINOS` (Theory ×7) | una → presente con su `ElementId`; ninguna → ausente; dos → indeterminado; desconocida antes → indeterminado; desconocida después → presente; desconocida y ninguna de la familia → indeterminado; catálogo sin piezas → sin productos | `Locate` da siempre presente, 0 |
| 04 | K | `UNA_FILA_DE_RACK_SIEMPRE_ESTA_PRESENTE` | con y sin productos | verde |
| 04 | C | `EL_CRUDO_ADMITIDO_GOBIERNA_Y_EL_CENTINELA_DA_EL_RESPALDO` (Theory ×5: vacío, 0, -1, 10.5, 10) | fila de prueba `DESVIADOR`, `EvenIntegerAbove8`, respaldo 18: solo 10 gobierna | 10.5 se admite como `> 0` |
| 06 | C | `CON_DOS_DE_LA_FAMILIA_UN_LITERAL_LO_GOBIERNA_LA_PRIMERA_Y_EL_RESTO_DEL_JSON_NO_CAMBIA` | bota con `TopeSaque` escrito y dos topes: lee el primer tope; documento intacto | lee la bota, índice 0 |
| 06 | C | `CON_DOS_DE_LA_FAMILIA_UN_VINCULO_FALLA_CERRADO` (Theory ×2: `ElementId` distinto y el mismo) | resolver → 7 con «El rack guarda dos topes…» | `UnknownPropertyId` |
| 06 | C | `DOCUMENTO_Y_DISENO_ELIGEN_LA_MISMA_SELECCION` (Theory ×3: nula, en blanco, otra familia delante) | el `ElementId` del elemento de la familia, por los dos caminos | el índice 0 es otro |
| 07 | C | `ESCRIBIR_SIN_DESTINO_PRESENTE_SE_RECHAZA_Y_EL_DOCUMENTO_QUEDA_IGUAL` (Theory ×3) | `false`, texto de §5, JSON igual | `TryWrite` devuelve `true` |

| P | Tipo | Método (`BindingInspectionTargetTests.cs`) | Afirma | RED en S |
|---|---|---|---|---|
| 05 | C | `LosCuatroDestinosNoUtilizablesSonUnDiagnosticoConCuatroTextos` (Theory ×4) | `FatalUnusableTarget`; los cuatro textos de §5, enteros, dentro del detalle | `FatalUnknownProperty` |
| 05 | C | `FueraDelDominioYFuenteRotaSonOtrosDiagnosticos` | `RepairableDomain` y `RepairableMissingTarget`, con su texto | ídem |
| 05 | C | `NingunDestinoNoUtilizableSeOfreceParaReparar` (×4) | `Assess`: bloqueado, `CanRepair` falso, con su causa | la causa es otra |
| 05 | C | `UnCatalogoVacioYUnoSinEseTipoDanTextosDistintos` | «sin productos» y «ausente» | ídem |
| 08 | C | `SinProductosUnVinculoDeFamiliaNoResuelveYDiceLaCausa` (Theory ×3: `Resolve`, `ResolveAccredited`, `ResolveAgainst`) | resultado 7 y su texto | resultado 3 |
| 09 | K | `UnRackSinVinculosDeFamiliaResuelveIgualConYSinProductos` (×3 filas de producción) | mismo diseño serializado | verde |
| — | K | `LosValoresDeLosDosEnumsNoSeMueven` | 1 a 8 y 9; 1 a 6 y 7 | verde |

| P | Tipo | Método | Archivo | Afirma | RED en S |
|---|---|---|---|---|---|
| 11 | C | `ENTERO_PAR_MAYOR_DE_8` (Theory ×14: 0, 8, 10, 18, 9, 10.5, 10±5e-7, 10±2e-6, NaN, ±∞, -10) | `LinkedPropertyDomainTests.cs` | 10, 18 y 10±5e-7, sí; el resto, no | 8, 9, 10.5 y 10±2e-6 se admiten |
| 11 | C | `UN_DOMINIO_DESCONOCIDO_NO_ADMITE_NADA_Y_UNA_PROPIEDAD_SIN_FILA_NO_TIENE_DOMINIO` | ídem | `Accepts((LinkedPropertyDomain)99, 5)` falso; `Of` nulo | se juzga `> 0`; `Of` da `Positive` |
| 12 | C | `EL_MISMO_DOMINIO_EN_LITERAL_REFERENCIA_FORMULA_Y_VINCULO_PERSISTIDO` (Theory ×4: 19, 10.5, 8, 12) | ídem | las cuatro rutas coinciden: autoría `=v`, sesión `=X`, fórmula y vínculo guardado | 19, 10.5 y 8 entran |
| 12 | C (control) | `UN_OPERANDO_FUERA_DEL_DOMINIO_SIGUE_VALIDO_Y_NADA_SE_REDONDEA` | ídem | `=X+10` con X = 2 → 12 exacto | verde |
| 14 | C | `UN_SOLO_TEXTO_POR_DOMINIO` | ídem | sesión acreditada con el tercer dominio: «… debe ser un entero par mayor de 8.» | dice «mayor que cero» |
| 14 | K | `LOS_TEXTOS_DE_LOS_DOS_DOMINIOS_DE_HOY_NO_CAMBIAN` (Theory ×2) | ídem | los de la sesión y los del borrador, enteros | verde |
| 02 | C | `CADA_FILA_DECLARA_SU_TEXTO_SU_CAMPO_Y_SU_DESTINO` | `LinkedPropertyTablesCensusTests.cs` | ningún dato de §3.1 falta | filas sin metadatos |
| 02 | C | `LOS_CAMPOS_DE_LA_VENTANA_SALEN_DE_LAS_FILAS` | ídem | `Fields`, exacto: clave, unidad, nota y orden | `Fields` vacío |
| 02 | C | `LAS_ETIQUETAS_Y_LOS_INPUTS_SON_LOS_DE_LAS_FILAS` | ídem; sustituye a `LAS_ETIQUETAS_CUBREN_…` (`:28`) e `INPUTS_ESTA_…` (`:69`) | cada texto es el de su fila; `Inputs` = filas con encaje, por orden = {peralte, horizontal} | los de la fila son nulos |

Se quedan sin tocar en esa clase `VALUEOF_Y_PUTVALUE_…` (`:45`) y `LA_TABLA_DA_TITULO_…` (`:78`), que fijan el contenido literal. En UI,
`SelectiveHolguraLinkTests.cs:815-831` ya prueba que `LinkableFields` sale bien: no se edita.

### 4.2 WP-B — validador y dueños

| P | Tipo | Método | Archivo | Afirma | RED en S |
|---|---|---|---|---|---|
| 15 | C | `UN_MEDIO_FRENTE_QUE_DEJA_DE_CABER_BLOQUEA_Y_EL_QUE_YA_NO_CABIA_NO` | `SelectiveChangeReviewTests.cs` | hallazgo `SplitFit`, `Block`, con su clave; el histórico, nada | sin hallazgos |
| 15 | C | `UN_JUZGADO_FUERA_DEL_DOMINIO_BLOQUEA_Y_UN_LITERAL_HEREDADO_NO` (Theory ×3) | ídem | solo lo que está en `Judged`; también sin anterior | ídem |
| 15, 20 | C | `LAS_ALTURAS_SOLO_AVISAN_DE_LO_NUEVO_O_PEOR` (Theory ×7) | ídem | nueva informativa, nueva severa, informativa → severa, severa y falta más: aviso. Igual, mejora y desaparece: nada | ídem |
| 15, 43 | C | `EL_CLARO_ES_UNO_POR_RACK_Y_CAMBIAR_DE_POSTE_SIN_FALTAR_MAS_NO_AVISA` (Theory ×5) | ídem | nuevo y agravado: aviso. Igual, mejor y otro poste con la misma falta: nada | ídem |
| 15, 43 | C | `LAS_PARRILLAS_AVISAN_DE_LA_CELDA_QUE_NO_ESTABA` (Theory ×3) | ídem | celda nueva: aviso; la misma y mejora: nada | ídem |
| 15 | C | `SIN_ANTERIOR_SOLO_SE_JUZGA_EL_DOMINIO` | ídem | D-11; junto al control con anterior | el caso de dominio no da hallazgo |
| 15 | C | `EL_AVISO_ES_UN_TEXTO_POR_RACK_CON_LAS_SEVERAS_PRIMERO_Y_SEIS_LUGARES` | ídem | orden de §3.4 y « y N más» | nulo |
| 15 | K | `REVISAR_NO_CAMBIA_NINGUNO_DE_LOS_DOS_LADOS` | ídem | diseños serializados iguales antes y después | verde |
| 16 | C\* | `EL_VALIDADOR_NO_NOMBRA_EL_VEREDICTO_NI_TIENE_CONSTANTES_NUMERICAS` | ídem | guarda de fuente sobre `SelectiveChangeReview.cs` | sabotaje S-9 |
| 15 | C | `OfSystem_LeeLasPersonalizadasDeTodosLosFondos` | `SelectiveCabeceraHeightReviewTests.cs` | dos fondos, una baja y una distinta: dos hallazgos, iguales a los de `OfDestinations` | vacío |
| 15 | C | `DescribeChanged_AgrupaPorReglaYCortaAlMaximo` | ídem | los dos textos de §3.4, enteros | vacío |
| 15 | C | `ElClaroMasCortoYSuTextoSonLosDelPlan` (Theory ×2: con y sin par que quepa) | `SelectiveDesviadorTests.cs` | `NarrowestClearance` y `ClearanceText`, exactos | nulo |
| 15 | C | `EmptyCells_SonLasEncendidasSinNingunaParrilla_YElTextoCortaAlMaximo` | `SelectiveParrillaPlacementTests.cs` | celda apagada fuera; texto con 4 y con 6 | vacío |
| 15 | K | **UI** `TheNotesOfTheClearanceAndOfTheEmptyParrillasKeepTheirText` (Theory ×2) | `TU/Workspace/RackCadSafetyPanelTests.cs` | el panel, con el texto entero de hoy. Hoy ninguna prueba los fija: se escribe y se ve verde **antes** de mover el texto | verde |

### 4.3 WP-C — ruta de Variables

| P | Tipo | Método (`LinkedPropertyContractTests.Variables.cs`) | Afirma | RED en S |
|---|---|---|---|---|
| 01 | C | `PROPAGAR_DESDE_VARIABLES_ESCRIBE_EL_EFECTIVO_NUEVO` (×5) | `PlanWrite` + `PrepareWith` con el contexto de la fila: listo, con el valor nuevo | las sintéticas no planifican |
| 01, 34 | C | `ELIMINAR_LA_VARIABLE_DEJA_EL_VALOR_DE_AHORA_EN_LA_SELECCION_QUE_GOBIERNA` (×5) | el literal toma el efectivo, sin entrada; el resto igual | ídem |
| 34 | C | `DESVINCULAR_ESCRIBE_EN_LA_SELECCION_QUE_GOBIERNA` (×5) | `Unlink` con contexto | ídem |
| 01 | C | `REPARAR_DEJA_GOBERNAR_EL_LITERAL_CONGELADO` (×5) | con su confirmación; literal intacto | ídem |
| 01, 08 | C | `SIN_PRODUCTOS_O_SIN_LA_FILA_LA_PAGINA_LISTA_EL_RACK_BLOQUEADO_CON_SU_CAUSA` (×2) | `Workspace.Build`: sin reparación, con el texto de §5 o «no conoce» | la causa es otra |

`T/Workspace/VariablesRepairAccreditationTests.cs` (P-L03-45, CD-L03-74 y la comparación canónica). «×2» = la reparación **sola** y **combinada** con
un cambio de otra variable. El rack está fuera de `Inputs`: solo holgura vertical.

| P | Tipo | Método | Afirma | RED en S |
|---|---|---|---|---|
| 45 | C | `TheBatchKeepsEveryRepairDecisionOfTheRack` | el plan lleva las decisiones, con su fuente | `PlanReadSet` vacío |
| 45 | C | `ASourceChangedToAnotherBrokenOneWithTheSameCauseWritesNothing` (×2) | `=X` confirmada, `=X+1` en el dibujo, X ausente: rechazo con «Los vínculos por reparar cambiaron en el dibujo…»; plan vacío | repara la otra |
| 45 | C | `ACauseThatChangedWritesNothing` (×2) | otra fuente rota por otra causa | ídem |
| 45 | C | `AnotherBrokenLinkThatAppearedWritesNothing` (×2) | aparece una segunda reparación | repara las dos |
| 45 | C (control) | `AFatalLinkThatAppearedBlocksTheWholeRack` (×2) | cero escrituras, variables incluidas | verde |
| 45 | C (control) | `AHealthyLinkThatAppearedStaysInTheWrittenDocument` (×2) | se repara y el vínculo sano queda | verde |
| 45 | C (control) | `WithoutChangesTheConfirmedRepairIsWritten` (×2) | listo hasta `Prepare` | verde |
| 45 | C | `ARepairWithoutItsConfirmedSetIsRefused` | `ConfirmedRepairs` nulo con una reparación: rechazo | escribe |
| 45 | C | `TwoSourcesAreTheSameOnlyWhenTheirPersistedContentIs` (Theory ×5) | iguales: la misma leída dos veces. Distintas: `=X` y `=X+1`; `=A+1` y `=B+2` (misma forma de árbol); mismo id con otro dato desconocido; referencia y fórmula | `IsSameDecision` solo mira la causa |
| 45 | C | `TheDecisionKeepsTheSourceItSaw` | cambiar el documento después no cambia `SourceText` | nulo |
| 45 | C | `TheCommitChecksTheCauseAlsoWhenTheRegisterIsReplaced` (×2: con `Replace` y sin él) | la causa del plan no es la que da la relectura: bloqueado, «La razon de reparacion cambio…». Sin `Replace`, cambia el registro. Con él, el plan se arma con una observación tomada con otro registro (D-20) | con `Replace`, listo: no las mira. Sin él, el plan del lote no las lleva |
| **74 a** | C | `TwoRepairedRacksThatKeepTheSameVariableObserveItOnce` | dos racks rotos en la vertical y sanos en la horizontal con la misma Y: el plan existe, hay **una** «After» de Y y `Prepare` da listo | ninguna observación |
| **74 b** | C | `ARepairCombinedWithAChangeOfAVariableTheRackKeepsIsMeasuredOverTheRegisterItLeaves` | Y pasa de 3 a 3.5 en el mismo lote: la «After» vale 3.5 y `Prepare` da listo | ninguna observación |
| 74 | C (control) | `ARepairCombinedWithTheRemovalOfTheVariableTheRackKeptDoesNotObserveIt` | «Desvincular todos y eliminar» de Y en el mismo lote: listo | verde |

`T/Workspace/VariablesNoticesTests.cs`:

| P | Tipo | Método | Afirma | RED en S |
|---|---|---|---|---|
| 19 | C | `RaisingTheVerticalClearanceWritesAndNamesTheLowCabecera` | `PlanWrite` + `Prepare` + `AnswerForWrite`: escrito, un aviso, su rack, «F1, Poste 2» | `Notices` nulo |
| 20 | C\* | `OnlyWhatIsNewOrWorseIsNoticed` (Theory ×4: mismo efectivo, defecto previo igual, informativa nueva, informativa → severa) | nada, nada, aviso, aviso | en S caen los dos avisos; los «nada», sabotaje S-2 |
| 20, 43 | C | `WithoutProductsItWritesAndSaysOnceThatItCouldNotCheck` (Theory ×2: productos vacíos con dos racks; anterior no acreditable) | se puede escribir; una frase | `Notices` nulo |
| 20 | C | `ARepairIsMeasuredAgainstTheFrozenLiterals` | anterior = `A₀` | ídem |
| 43 | C | `TheClearanceOfTheDeflectorsAndTheEmptyParrillasAreNoticedToo` (Theory ×4: claro nuevo, claro agravado, claro previo, celda nueva) | con el nombre de poste del panel | ídem |
| 22 | C\* | `ARefusedWriteCarriesNoNotice` (Theory ×3: registro cambiado, medio frente que no cabe en otro rack del lote, `variablesWritten` falso) | cero escrituras; la respuesta no lleva avisos | sabotaje S-3 |
| 22 | C | `PlanningAgainMeasuresAgain` | con otra cabecera en el dibujo, el segundo plan avisa de la de ahora | nulo |
| 17 | K | `WhatBlocksByHandBlocksByVariable` (Theory: 3 filas × {0, -1, 0.5, 3.5, 4}) | `AdmitLinked` y `PlanWrite` + `Prepare` coinciden. La variable no baja de cero: el rack usa `=X-100` | verde: el Lote 02 ya lo cumple |
| 17 | C | `WhatIsNoticedByVariableIsWhatTheReviewSaysOfTheSameValue` (Theory ×3: altura, claro, parrilla) | los avisos son los de `SelectiveChangeReview.Of` con el valor puesto a mano | nulo |

`T/SelectiveLinkedSourceGuardTests.cs`. WP-C la escribe y mide en la ola 1; queda verde al cerrar la ola 2:

| Guarda | P | Método | Afirma | RED en S |
|---|---|---|---|---|
| G-1 | 03 | `NADIE_LLAMA_A_LOS_ACCESORES_FUERA_DEL_LECTOR` | `.ReadAuthored(`, `.WriteAuthored(`, `.ReadEffective(`, `.WriteEffective(` solo en `SelectiveLinkedProperties.cs` y `SelectiveLinkedValues.cs` | 13 archivos |
| G-2 | 03 | `NINGUNA_TABLA_DE_METADATOS_FUERA_DEL_CATALOGO` | los archivos de `src/` que nombran dos o más `ProjectPropertyIds.Selective*` (sin contar `…Token`) son los cinco de D-08, y `SelectiveEditorViewModel.cs` nombra cada una una sola vez; la fila no nombra `RackCatalog`, resolutores ni `System.Windows` | sobran `Labels` y `SelectiveSplitFitGuard`; el editor las nombra dos veces |
| G-3 | 08, 10 | `LA_FORMA_SIN_CONTEXTO_SOLO_LA_USA_LA_LISTA_CERRADA` | `WithoutProducts` y las formas viejas, solo en §2.3. G2 vacía la lista | los archivos de Variables |
| G-4 | 08 | `EL_BOM_Y_LAS_ORDENES_DE_VARIABLES_PASAN_SU_CATALOGO` | `SelectiveKindHandler.cs`: `.Resolve(authored, projectVariables, SelectiveLinkedContext.Of(catalog))`. Las tres órdenes: el mismo objeto va al plan y al ejecutor | ninguna lo hace |
| G-5 | 19, 22 | `LA_ORDEN_PASA_LOS_AVISOS_DEL_PLAN_SOLO_CON_LO_ESCRITO` | `RackCadVariablesDoorCommands.cs`: `plan.Notices` solo como argumento de `AnswerForWrite(`; `RackCadUpdateAllCommands.cs` no lo nombra en G1 | falta |

**UI** — `TU/Workspace/RackCadVariablesPageTests.cs`, con su `FullDoor` respondiendo con las funciones reales (`PlanWrite`, `RegistryCommit.Prepare`,
`AnswerForWrite`):

| P | Tipo | Método | Afirma | RED en S |
|---|---|---|---|---|
| 19, 21 | C | `TheWrittenPageNamesTheCabeceraThatRanShortAndThePreviewDoesNot` | con el borrador puesto, ni cambios ni textos hablan de cabeceras; al escribir, el mensaje acaba con «Selectivo A: Cabeceras por debajo…», una vez | el mensaje no lo dice |
| 22 | C (control) | `ARefusedWriteKeepsTheDraftAndSaysNoNotice` | sigue «Modificado», sin aviso | verde |
| 45 | C | `TheRepairThatWasConfirmedTravelsInTheRequest` | tras `ConfirmRepair`, `BuildWrite` lleva rack, propiedad, fuente y causa; sin reparaciones, vacío | nulo |
| 45 | C | `ARepairWhoseSourceChangedIsRefusedAndTheDraftStays` | de la pregunta a la respuesta, con la fuente cambiada en medio: no escrito, con su causa | escribe |

### 4.4 Pines

**Cambian:**

| Pin | Cambio | Quién | Autoridad |
|---|---|---|---|
| `T/LinkedPropertyTablesCensusTests.cs:28, 69` | comprueban lo derivado | WP-A | Proposal §13.2 |
| `T/RegistryCommitAccreditationTests.cs:673` | `Assert.True(repair.Plan.PlanReadSet.IsEmpty)` → una decisión de la holgura vertical y una «After» de X. **Nada más** de esa prueba cambia: `:679` sigue pidiendo `StalePlanText` | WP-C | **D-01** |

**No cambian, y condicionan la implementación:**

| Pin | Qué obliga |
|---|---|
| `T/RegistryCommitAccreditationTests.cs`, el resto, con `:508-522` | ámbito, disparo, `A₀` y textos (P-L03-18) |
| `T/G9ConformanceFixTests.cs:35, 71` | la causa, antes del ámbito y de «Before» |
| `T/G12A1CreateExpressionHotfixTests.cs:145`; `T/G9MutationPropagationContractTests.cs:254` | «El estado semantico observado cambio…» con un plan sin racks; `SemanticReads` 0 sin observaciones |
| `T/G9BehavioralContractSupport.cs:90`; `T/G9ContractTestSupport.cs:136` | un solo `ChangeDefinition` **público** de cuatro parámetros (D-02) |
| `T/ProjectVariableMutationExecutorTests.cs:354-406` | el literal `var catalog = RackCatalogLoader.Load();` una vez y antes de `StartTransaction()`; `RegistryCommit.Prepare(plan, lastRead, currentEntries, catalog)` (D-06) |
| `T/SharedViewFoundationF1CharacterizationTests.cs` (`CTRES_…`) y `T/SelectiveBomAuthorityTests.cs` | un solo `new SelectiveEffectiveDesignResolver().Resolve(` en el BOM: se añade un argumento, no se cambia el nombre |
| `T/ProjectVariablesWorkspaceTests.cs:715-742`; `T/Workspace/UpdateAllRunTests.cs:800-815`; `T/Workspace/ProjectVariablesBatchReviewTests.cs:149-160` | guardas de las tres órdenes: mismas llamadas, un solo `Execute(` en «Actualizar todo», propiedades después de las variables |
| `T/LinkedPropertyDomainTests.cs:26` y los otros nueve de cuenta | son de G3 |
| `T/ProjectVariablesConformanceTests.cs:222-229`; el trait `G10-Legacy`; `T/G10LegacyEditorCharacterizationTests.cs:226`; `T/SelectiveEditorOpenTests.cs:662` | mapa, clásico y órdenes, sin cambio. El clásico no nombra `LinkableFields`, `LinkedPropertyDomains` ni `SelectiveLinkedPropertyLabels` |

### 4.5 Conteo

- **Identificaciones de G1 (23):** 01 a 09, 11, 12, 14 a 22, 34, 43 y 45. Veintidós tienen método nuevo; la 18 la cubren los pines. De la 10, que es
  de G2, solo entra su lista cerrada (G-3).
- Los dos casos de CD-L03-74 y la comparación canónica de la fuente tienen método propio.

| Paquete | Métodos | C | C (control) | C\* | K | Guardas |
|---|---|---|---|---|---|---|
| WP-A | 31 | 24 | 3 | 0 | 4 | 0 |
| WP-B | 14 | 11 | 0 | 1 | 2 | 0 |
| WP-C | 37 | 24 | 5 | 2 | 1 | 5 |
| **Total** | 82 | 59 | 8 | 3 | 7 | 5 |

Una Theory cuenta como un método. Dos de WP-A sustituyen a métodos que ya existen.

## 5. Paquetes

| | Quién y cuándo | Entra cuando | Sale cuando |
|---|---|---|---|
| **S** | la sesión, un commit | D-01 resuelta | build de la solución; focales existentes verdes; ninguna prueba editada |
| **WP-A** núcleo | ola 1 | S | RED medido → GREEN de sus clases |
| **WP-B** validador y dueños | ola 1 | S | ídem |
| **WP-C1** reparaciones acreditadas | ola 1 | S | RED medido de **todo** WP-C; GREEN de `VariablesRepairAccreditationTests` |
| **WP-C2** contexto, avisos, página y Plugin | ola 2, el mismo autor | A, B y C1 integrados | GREEN de todo WP-C y de las guardas G-1 a G-5 |
| **WP-X** sabotajes | la sesión, al final | GREEN focal y diff medido | §5.3: cada uno cae y se revierte |

### 5.1 Propiedad de archivos

- `src/`: la columna «Dueño» de §2.1. WP-C1 toca solo `PlanReadSet.cs`, `ProjectVariablesBatch.cs`, `RegistryCommit.cs`, `RackCadVariablesDoor.cs`,
  `VariablesPageViewModel.cs` y, en `ProjectVariableMutationPreflight.cs`, la visibilidad de `ReadSymbols`.
- `tests/`:
  - WP-A: las de §4.1;
  - WP-B: las de §4.2 (`RackCadSafetyPanelTests.cs`, `SelectiveCabeceraHeightReviewTests.cs`, `SelectiveDesviadorTests.cs`,
    `SelectiveParrillaPlacementTests.cs`);
  - WP-C: las de §4.3 y `RegistryCommitAccreditationTests.cs:673`.
- `LinkedPropertyContractCases.cs` es de S. Si a un paquete le falta un dato ahí, lo pide a la sesión.
- Nadie edita un archivo de otro. Si hace falta, se para y se dice.

### 5.2 Mecánica

- Cada paquete trabaja en su worktree desacoplado sobre el commit de S. La sesión integra con `merge --no-ff <SHA medido>`, en el orden A, B, C1.
- Dependencias reales: C2 necesita el lector, la inspección y el resolutor de A, y el validador de B. C1 no necesita a ninguno.
- Al integrar la ola 1 se esperan en rojo, y se listan: `LinkedPropertyContractTests.Variables`, `VariablesNoticesTests`,
  `SelectiveLinkedSourceGuardTests` y `TheWrittenPageNamesTheCabecera…`. Cualquier otro rojo es un fallo.
- Focales: `dotnet test tests/RackCad.Tests/RackCad.Tests.csproj --filter "…"` con `FullyQualifiedName~`:
  - **WP-A:** `LinkedProperty`, `SelectiveLinkedValues`, `BindingInspection`, `SelectiveEffectiveDesignResolver`, `SelectiveEditorOpen`,
    `SelectiveBomAuthority`; en UI, `SelectiveHolguraLink` y `SelectivePostPeralteLink`;
  - **WP-B:** `SelectiveChangeReview`, `SelectiveCabeceraHeightReview`, `SelectiveDesviador`, `SelectiveParrilla`; en UI, `RackCadSafetyPanel`;
  - **WP-C:** `Variables`, `RegistryCommit`, `G9`, `G12A1`, `ProjectVariable`, `SelectiveLinkedSourceGuard`, `UpdateAllRun`; en UI,
    `RackCadVariablesPage` y `RackCadUpdateAll`.
- Después de la ola 2: build Debug de UI y Plugin, diff contra la regla de corte, WP-X, commit con árbol limpio, Core Full y UI Full sobre ese SHA, CI
  y revisión.

### 5.3 WP-X — sabotajes

Uno a la vez, sobre la implementación terminada. Se revierte antes del siguiente y ninguno se confirma. La frontera de G1 es la **página Variables**
(§13.1).

| | Qué se desconecta | Debe caer |
|---|---|---|
| S-1 | `EndWriting` no añade los avisos | `TheWrittenPageNamesTheCabecera…` (UI) |
| S-2 | el validador no compara con el anterior: todo hallazgo es nuevo | `OnlyWhatIsNewOrWorseIsNoticed`, `LAS_ALTURAS_…`, `EL_CLARO_…`, `LAS_PARRILLAS_…` |
| S-3 | `AnswerForWrite` pone los avisos aunque no se escribiera | `ARefusedWriteCarriesNoNotice` |
| S-4 | `PlanWrite` no compara `ConfirmedRepairs` | `ASourceChanged…`, `AnotherBrokenLink…`, `ARepairWithoutItsConfirmedSet…`, `ARepairWhoseSourceChanged…` (UI) |
| S-5 | `IsSameDecision` no mira `SourceText` | `TwoSourcesAreTheSame…`, `ASourceChanged…` |
| S-6 | la rama `Replace` de `RegistryCommit` no comprueba las causas | `TheCommitChecksTheCause…`, el caso con `Replace` |
| S-7 | el lote copia las «After» de cada reparación en vez de medirlas al final | los dos casos de CD-L03-74 |
| S-8 | `Locate` acepta la primera de dos | `LOS_CUATRO_DESTINOS`, `CON_DOS_DE_LA_FAMILIA_UN_VINCULO_…` |
| S-9 | el validador declara una constante numérica propia | `EL_VALIDADOR_NO_NOMBRA_…` |
| S-10 | `SelectiveKindHandler.cs:70` vuelve a la forma sin contexto | G-3 y G-4 |
| S-11 | `BuildWrite` no manda las reparaciones confirmadas | `TheRepairThatWasConfirmed…` (UI) |

## 6. Estimación revisada

Líneas **añadidas**, con comentarios, como las midió §16.1. INFERENCE: sale de leer el código y escribir las firmas, no de programar.

| `src/` | + | `src/` | + |
|---|---|---|---|
| `SelectiveLinkedProperties.cs` | 110 | `SelectiveChangeReview.cs` (nuevo) | 160 |
| `SelectiveLinkedPropertyLabels.cs` | 18 | `SelectiveCabeceraHeightReview.cs` | 50 |
| `SelectiveLinkedContext.cs` (nuevo) | 40 | `SelectiveDesviadorPlan.cs` | 25 |
| `SelectiveLinkedValues.cs` (nuevo) | 150 | `SelectiveParrillaPlan.cs` | 30 |
| `LinkedPropertyDomains.cs` | 30 | `SelectiveSafetyView.cs`, `RackCadSafetyPanel.cs` | 7 |
| `LinkedPropertyEditSession.cs`, `LinkedPropertyReconciler.cs` | 9 | **Suma WP-B** | **272** |
| `BindingInspection.cs` | 45 | `PlanReadSet.cs` | 28 |
| `SelectiveLinkedPropertyKernel.cs` | 22 | `ProjectVariableMutationPreflight.cs` | 50 |
| `SelectiveEffectiveDesignResolver.cs`, `…Resolution.cs` | 46 | `ProjectVariableIntent.cs` | 10 |
| `SelectiveEditorOpen.cs`, `SelectiveOpeningObservation.cs` | 5 | `ProjectVariablesBatch.cs` | 40 |
| `SelectivePalletDesignDocument.cs` | 8 | `ProjectVariablesWorkspace.cs` | 14 |
| `SelectiveSplitFitGuard.cs` | 10 | `RegistryCommit.cs` | 76 |
| `SelectiveDraftEditor*.cs`, `SelectiveReconciledSystem.cs`, `RackCadRackDoor.cs` | 16 | `RackCadVariablesDoor.cs` | 95 |
| `SelectiveEditorViewModel.cs`, `SelectiveLinkedFieldItem.cs` | 12 | `VariablesPageViewModel.cs`, `RackCadWindowViewModel.Variables.cs` | 29 |
| `SelectiveKindHandler.cs` | 2 | ejecutor y tres órdenes | 31 |
| **Suma WP-A** | **523** | **Suma WP-C** | **373** |

| Pruebas | + | Pruebas | + |
|---|---|---|---|
| `LinkedPropertyContractCases.cs` | 190 | `SelectiveChangeReviewTests.cs` | 420 |
| `LinkedPropertyContractTests.cs` | 260 | los tres de los dueños | 160 |
| `LinkedPropertyContractTests.Variables.cs` | 170 | `RackCadSafetyPanelTests.cs` (UI) | 70 |
| `SelectiveLinkedValuesTests.cs` | 320 | `VariablesRepairAccreditationTests.cs` | 440 |
| `BindingInspectionTargetTests.cs` | 220 | `VariablesNoticesTests.cs` | 430 |
| `LinkedPropertyDomainTests.cs` | 170 | `SelectiveLinkedSourceGuardTests.cs` | 230 |
| `LinkedPropertyTablesCensusTests.cs` | 80 | `RegistryCommitAccreditationTests.cs` | 5 |
| | | `RackCadVariablesPageTests.cs` (UI) | 230 |

| | Mapa | Estimado en §16.1 | Tope (+25 %) | Resultado |
|---|---|---|---|---|
| `src` | **~1.170** (523 + 272 + 373) | 1.000 | 1.250 | dentro, +17 % |
| pruebas | **~3.400** | 5.700 | 7.125 | dentro, −40 % |

- **De dónde salen los +170 de `src`.** Validador y dueños con sus textos ya costaban 190 + 100 en la Proposal y salen 272. Lo que sube es el núcleo:
  la unión de destinos con los nombres de la familia, los cuatro textos, y las sobrecargas que conservan más de 400 llamadas de las pruebas.
- **Qué se quitó para no pasarse**, sin quitar conducta: un solo tipo para la reparación confirmada (la observación que ya existe); la serialización
  persistida como forma canónica (D-19); records en la unión de destinos; nada en `RecoveryAssessment.cs` ni en `SelectiveBindingIntent.cs` (D-16).
  Con el diseño anterior salían ~1.290.
- **Control intermedio.** Al integrar la ola 1 se mide el diff de `src/`. Se esperan ~910 (A 523, B 272, C1 ~115). **Si pasa de 980, se para antes de
  la ola 2** y vuelve al Coordinador: lo que falta son ~260 y ya no cabría en 1.250.
- Las pruebas bajan porque la batería recorre las filas una vez y porque las ayudas ya existen: `PostPeralteCommitFixture`,
  `G8`/`G9ContractTestSupport`, `FullDoor` y `Rig`, `SelectiveWindowFixtures`, `WorkspaceHostSource`. Las correcciones de la revisión pueden sumar: en
  el Lote 02 hubo cinco (su evidencia, §§7, 9, 11, 13 y 15).

## 7. Discrepancias entre la Proposal y el código

«Mapa» = cabe aquí, sin tocar la Proposal.

| ID | Qué | Evidencia | Propuesta | ¿A-n? |
|---|---|---|---|---|
| **D-01** | **Necesita decisión antes del RED.** §8.2 (3) pide que el plan del lote conserve sus observaciones; una prueba del Lote 01 afirma que no tiene ninguna, y P-L03-18 dice «sin editar» | `T/RegistryCommitAccreditationTests.cs:673`, `PlanReadSet.IsEmpty`. Es la única prueba que lo fija | Cambiar **solo** `:673` y añadirlo a los pines que cambian, como se hizo con D-17 del Lote 02. Para que `:679` siga pidiendo `StalePlanText`, «After» se comprueba detrás de `AccreditRacksInScope`. Efecto visible: ante un cambio concurrente en un rack en ámbito, gana el texto «El dibujo cambió desde que se planeó…». Cero escrituras en los dos casos | No: manda §8.2. Pide el visto bueno del Coordinador |
| D-02 | Las formas con contexto del preflight no pueden ser públicas | `T/G9BehavioralContractSupport.cs:90` y `T/G9ContractTestSupport.cs:136` buscan **un** `ChangeDefinition` público con `SingleOrDefault` y lo invocan con cuatro argumentos | Internas. Solo las llaman el lote y los intents, en Application | Mapa |
| **D-03** | **Necesita decisión antes de G2.** La fila sintética de rack debe pasar por la ventana WPF (§13.1), y el ctor del contexto sintético es interno. `RackCad.UI.Tests` no ve los internos de Application | `src/RackCad.Application/RackCad.Application.csproj:11`: solo `RackCad.Tests` | En G1 no hace falta: las sintéticas van en Core. Para G2, una línea `InternalsVisibleTo` en ese proyecto, que no está en la allowlist | **Sí, A-n de allowlist**, al abrir G2 |
| **D-04** | **Necesita decisión antes de G2.** Defecto que ya existe: `IsSameAuthority` no distingue dos fórmulas con la misma forma de árbol. Leído en el código, **no ejecutado** | `PV/SelectiveAuthoredAuthority.cs:86-90` serializa sin el conversor de `PersistedBoundExpressionJson`, que sí añaden `MutationPlan.cs:293` y `SelectivePalletDesignStore.cs:165`. De `BoundExpression` (abstracta) quedan solo `Kind`, `NodeCount` y `Depth` (`A/Expressions/BoundExpression.cs:61-67`): `=A+1` y `=B+2` salen iguales | G1 no lo usa para comparar fuentes. En G2 sí importa: la confirmación de la inserción pasa por ahí (`VR/RackCadRackDoor.cs:544`) y P-L03-25 pide que «otra variable» no confirme. El arreglo es una línea, con su prueba, fuera de la allowlist. También afecta a vistas divergentes en el BOM | **Sí**, o corrección aparte. Lo decide el Coordinador |
| D-05 | El clon canónico de hoy vive en un archivo fuera de la allowlist | `ProjectVariableCloning`, `PV/MutationPlan.cs:283-315` | La serialización de la fuente va en `PlanReadSet.cs`, con sus propias opciones y el conversor | Mapa |
| D-06 | El ejecutor tiene un cuarto llamador, que es de G2, y un pin literal de su carga de productos | `P/RackSelectivoCommands.cs:539`; `T/ProjectVariableMutationExecutorTests.cs:373-374` | Dos sobrecargas, no un parámetro opcional | Mapa |
| D-07 | La guarda de accesores es de G1, pero 8 de los 13 archivos reciben su contexto en G2 | `SelectivePalletDesignDocument`, `LinkedPropertyReconciler`, `SelectiveEditorOpen`, `SelectiveOpeningObservation`, `RackCadRackDoor`, `SelectiveDraftEditor` y su `.AllPosts`, `SelectiveReconciledSystem` | Llaman al lector «sin productos»: para una fila de rack da lo mismo. Quedan en la lista cerrada de G-3 hasta G2 | Mapa |
| D-08 | §2.1 quita `ValueOf`/`PutValue`, y §16.1 los pone en G2 | `VR/SelectiveDraftEditor.AllPosts.cs:163-180`; constantes en `SelectiveDraftEditor.cs:155-157` y `SelectiveEditorViewModel.cs:678-680` | Lista cerrada de G-2, cinco archivos: el catálogo; esos dos, hasta G2; `RackCadWindowViewModel.Drafts.cs` y el clásico `RackSelectiveWindow.xaml.cs`, que no son tablas de metadatos | Mapa |
| D-09 | `LinkedPropertyDomains.Of` cambia de tipo, y hay otros dos `?? Positive` | `PV/LinkedPropertyOptions.cs:237`, `PV/LinkedPropertyExpressionAuthoring.cs:72` | `Of` tiene un solo llamador, que se adapta. Los otros dos se quedan: son «sin acreditación, al autorar se exige `> 0`» (decisiones del Lote 02, §14) | Mapa |
| D-10 | La observación guarda una referencia viva a la fuente | `PV/ProjectVariableMutationPreflight.cs:689-690` | `Capture` toma `SourceText` en ese momento | Mapa |
| D-11 | §8.1 no dice qué da una regla que compara cuando no hay anterior | «anterior opcional»; y §13.2, P-L03-23: un medio frente que ya no cabía no bloquea un rack nuevo | Sin anterior, solo el dominio | Mapa |
| D-12 | La firma de §8.1 no dice qué valores juzga el dominio, y un literal heredado no se juzga (§3) | §8.1 y §3 | El candidato lleva `Judged` | Mapa |
| D-13 | El aviso corta a seis lugares (§8.3) y el texto de las parrillas corta hoy a cuatro (§8.1, «tal cual») | `U/VentanaRackCad/RackCadSafetyPanel.cs`, `Join` con `Take(4)` | El máximo es un parámetro: el panel, 4; el aviso, 6 | Mapa |
| D-14 | El nombre del poste del claro sale de las filas del panel, que cambian las cabeceras del sistema que reciben | `VR/RackCadSafetyRows.cs:78-81` (ARQ-43-10) | Se resuelven sistemas propios desde los documentos. Las filas solo se construyen si hay un hallazgo de claro | Mapa |
| D-15 | La allowlist da a `SelectiveCabeceraHeightReview.cs` «solo una lectura y su comparación», y el texto agrupado necesita sus ayudas privadas | `SS/SelectiveCabeceraHeightReview.cs:165-176`: `Where`, `One`, `Post`, `Inches` | El texto va en ese archivo: es su dueño (§8.3: «los nombres y su presentación son del dueño de la regla») | Mapa |
| D-16 | Dos archivos de la allowlist no tienen a quién servir en G1 | `RecoveryAssessment.Assess` no tiene llamadores en `src/`; `SelectiveBindingIntentPreflight.Run` solo lo llama el clásico, que es de G2 | No se tocan en G1. El segundo, en G2 | Mapa |
| D-17 | `RegistryCommit.Prepare` construye el contexto de producción: las filas sintéticas no pasarían por el commit | firma fijada por `T/ProjectVariableMutationExecutorTests.cs:376` | `PrepareWith` interno, como `ResolveWith`; `Prepare` delega | Mapa |
| D-18 | Entre G1 y G2, la fase de Variables de «Actualizar todo» escribe sin avisar | §16.1 deja `UpdateAllApplied.Warning` para G2 | Se acepta: es la conducta de hoy. Pasar los avisos ya en G1 los diría dos veces en G2 | Mapa |
| D-19 | «Contenido canónico» no está definido | §8.2 (1), §16.1 | La forma persistida, con el conversor y los datos desconocidos, en su orden. Si otra herramienta reordena datos desconocidos, se trata como cambio: se rechaza y se vuelve a leer | Mapa |
| D-20 | Entre la página y la orden, la causa no puede cambiar sola: depende de la fuente y del registro, y el registro ya se compara antes | `VR/RackCadVariablesDoor.cs:101-102` | El caso «cambia la causa» de P-L03-45 se prueba con otra fuente rota por otra causa. En el commit puede cambiar sola si no hay `Replace`; con `Replace` el registro es el mismo (`PV/RegistryCommit.cs:204-212`) y solo podría cambiar por los productos, así que el caso se arma a mano | Mapa |

**Contado y sin discrepancia:** las llamadas al resolutor que entran en G1 son 12 en la ruta de Variables y 1 en el BOM, como dice §16.1 (13 de 18).
