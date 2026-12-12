# I-74-L03 G3 — Mapa ejecutable: familias, tres filas y el clásico (Proposal V3-R1 §16.1)

**Estimación: ~512 líneas de `src` y ~2.700 de pruebas.** Cabe en el tope (550 / 3.125). `src` queda un 16 % por encima de lo estimado (440), con 38 líneas de
margen; ~125 de ellas se mueven de archivo, no son conducta nueva. §6 fija un control intermedio.

**ACEPTADO CON CONDICIONES** por el Coordinador (ronda 16, decisiones §25). Sus condiciones, CD-L03-107 a 113, ya están incorporadas; §7.4 resume sus respuestas. WP-0 y S
pueden empezar.

## 1. Cabecera
- **Base del mapa:** `4d030d38` de `architecture/ampliacion-sistema-parametrico-l03` (G2 integrado). Todas las líneas se leyeron ahí.
  `7bee293c`, que le sigue, cambia solo documentos.
- **Base del conteo:** el commit que abra G3. Se cuentan líneas añadidas, también las movidas.
- Nada se compiló ni se ejecutó para este mapa. Los «RED en S» son predicciones por lectura: hay que medirlos.
- **Autoridad:** Proposal V3-R1 congelada, enmiendas A-1 y A-2, ADR-0052, ADR-0055 y decisiones hasta §23. Si una línea de aquí contradice la Proposal, manda la
  Proposal, salvo lo que §7 someta y se acepte.
- **Alcance de G3:** saque del tope, longitud del desviador y primer nivel del desviador, vinculables solo en el Selectivo. Dinámico y Push Back no cambian.
- **Condición central (§16.1):** dos partes en orden. **Parte 1, la maquinaria:** observación con destino, retirada, panel, inspector, control compartido y
  «Editar seguridad…»; el catálogo sigue en **tres** filas. **Parte 2, las tres filas:** un commit que en `src/` toca **solo**
  `PV/SelectiveLinkedProperties.cs`. §2.3 lo comprueba lugar por lugar.
- **Condición de entrada:** CD-L03-85, con su RED antes que nada; después CD-L03-84 y CD-L03-104 (§4.1).
- **Regla de las filas sintéticas (CD-L03-110):** ninguna prueba de la parte 1 afirma un texto que cambie al entrar las filas reales, ni añade a `All` un token o una clave
  reales. `SelectiveLinkedFamilyFixture` usa los tokens de producción del saque y la longitud: quien necesite una fila junto a las de `All` lleva un contexto propio de una
  sola fila, o un token que no exista.
- **Regla de pines (CD-L03-106):** todo pin que no esté en §4.5 se consulta antes de tocarlo, aunque sea de esta unidad.

**Abreviaturas.** `A/`=`src/RackCad.Application/`, `P/`=`src/RackCad.Plugin/`, `U/`=`src/RackCad.UI/`, `T/`=`tests/RackCad.Tests/`, `TU/`=`tests/RackCad.UI.Tests/`;
`PV/`=`A/ProjectVariables/`, `SS/`=`A/Systems/Selective/`, `VR/`=`A/VentanaRackCad/`, `UV/`=`U/VentanaRackCad/`. «Window.X» = `UV/RackCadWindowViewModel.X.cs`;
«Editor.X» = `UV/SelectiveEditorViewModel.X.cs`.

**Vocabulario.** *Fila*: una propiedad vinculable del catálogo. *Fila de rack* y *fila de familia*: su valor vive en el rack o en la pieza de seguridad de una familia.
*Contexto*: `SelectiveLinkedContext` (filas + productos). *Destino*: a qué se aplica la fila en un rack concreto. *Crudo*: lo guardado, admitido o no. *Respaldo*: lo
que gobierna si el crudo no se admite. *Congelado*: el literal detrás de un vínculo. *Ausente*: el final de una fila cuyo elemento se quitó.

**Tipos de prueba.** **C**: RED en S, por una aserción. **C\***: pasa o no existe en S; su RED se mide retirando la corrección (§5.3). **K**: caracterización, verde
antes y después. **(control)**: no puede dar RED; lleva su sabotaje.

**Reglas del RED.** Nunca por compilación ni por una excepción de S. Lo que puede lanzar se envuelve en `Record.Exception` y se afirma sobre el resultado: en S,
`SetLinkedSource` sobre una fila de familia **lanza** (`VR/SelectiveDraftEditor.AllPosts.cs:162-170`). Una teoría cuenta como un método; «×n» son sus casos.

### 1.1 Superficie S: firmas nuevas con la conducta de hoy
Es pequeña. Existe para que WP-A y WP-B puedan ir a la vez. S compila, pasa todas las pruebas existentes y no toca el Plugin.

| API nueva | Qué hace en S |
|---|---|
| `LinkedPropertyEditState.Absent` / `IsAbsent` | un literal 0 / `false` |
| `SelectiveObservedProperty.Effective` como `double?`, y `Target` interno | nadie rellena `Target`: vale lo de una fila de rack |
| `SelectiveDraftEditor.FamilyFields(type)` | lista vacía |
| `SelectiveDraftEditor.EffectiveOf(property)` | `ValueOf` en una fila de rack; nulo en una de familia |
| `SelectiveDraftEditor.SafetyEditRefusal(result)` | nulo |
| `IRackCadSafetyPanelHost.SafetyLinkedFields(type)` | implementación por defecto: lista vacía. Nadie la pide |
| `SelectiveLinkedFieldItem.LossText` | nulo |

`Raw(…, SelectivePalletDesign, …)` no está en S: entra con WP-0. Convenciones que siguen: pruebas del núcleo en español y mayúsculas; `Workspace/` y UI en PascalCase
inglés; comentarios en inglés y cortos; `\r\n` según `.gitattributes`.

### 1.2 Clases de prueba
Ocho archivos nuevos, con su dueño en §4: cuatro en `T/` y cuatro en `TU/`. Se amplían nueve: `T/SelectiveChangeReviewTests.cs`, `T/ProjectVariablesWorkspaceTests.cs`
(WP-0), `T/LinkedPropertyContractTests.Drafts.cs`, `T/LinkedPropertyReconcilerTests.cs` (WP-A), `T/LinkedPropertyContractCases.cs`, `T/LinkedPropertyContractTests.cs`,
`T/SelectiveLinkedSourceGuardTests.cs`, `T/RegistryCommitAccreditationTests.cs` y `T/Workspace/VariablesNoticesTests.cs` (WP-C).

## 2. Superficie de `src`
### 2.1 Archivos, cambio, dueño y líneas
«L»: líneas añadidas estimadas. INFERENCE: sale de leer el código, no de escribirlo. «§14»: si está en la allowlist.

| Archivo | Qué cambia | Dueño | L | §14 |
|---|---|---|---|---|
| `PV/SelectiveLinkedValues.cs` | `Raw` sobre un diseño (hoy solo sobre documento, `:49-57`) | WP-0 | 10 | sí (a) |
| `SS/SelectiveChangeReview.cs` | `:132`: juzga `Raw`, no `Value` (CD-L03-85) | WP-0 | 3 | sí |
| `PV/ProjectVariablesWorkspace.cs` | `:579`: `Raw ?? Value ?? 0.0` (CD-L03-84) | WP-0 | 2 | sí |
| `PV/LinkedPropertyReconciler.cs` | la propiedad cuyo vínculo falla viaja con el error (CD-L03-104) | WP-0 | 4 | sí |
| `VR/SelectiveDoorInsertion.cs` | `:150`, `:195`: la salida nombra el campo, en las dos rutas (CD-L03-104) | WP-0 | 7 | sí |
| `PV/ProjectVariableMutationPreflight.cs` | `:709`: la misma corrección que CD-L03-84 (D-53) | WP-0 | 1 | sí |
| `PV/LinkedPropertyEditState.cs` | `Absent`, `IsAbsent`, igualdad | S → WP-A | 14 | sí |
| `SS/SelectiveOpeningObservation.cs` | `:14` destino y efectivo opcional; `:49-75` una entrada por **cada** fila | S → WP-A | 34 | sí |
| `PV/LinkedPropertyReconciler.cs` | retirada, dos rechazos, no reescribir lo que no cambió, texto del clásico (`:192-241`, `:303-346`) | WP-A | 44 | sí |
| `A/Persistence/SelectivePalletDesignDocument.cs` | `:394-401`: el congelado vacío sigue vacío | WP-A | 3 | sí |
| `PV/SelectiveLinkedProperties.cs` | `:52`: `Family.WriteAuthored` recibe `double?` | WP-A | 1 | sí |
| `PV/SelectiveLinkedValues.cs` | `:81-91`: `TryWrite` sobre documento recibe `double?` | WP-A | 4 | sí (a) |
| `VR/RackCadRackDoor.cs` | R1 compara el destino (`:404-412`) | WP-A | 8 | sí |
| `VR/SelectiveDoorInsertion.cs` | `:138-177`, `:242-247`: efectivo `double?` | WP-A | 4 | sí |
| `VR/SelectiveDraftEditor.cs` | familia en carga, recomposición, finales y `ReplaceSafety`; `FamilyFields`, `EffectiveOf`, `SafetyEditRefusal` | WP-A | 56 | sí |
| `VR/SelectiveDraftEditor.AllPosts.cs` | `SetLinkedSource` (`:243-289`) escribe y deshace en una familia | WP-A | 22 | sí |
| `UV/SelectiveLinkedFieldControl.xaml` (nuevo) | la plantilla de `SelectiveEditorView.xaml:117-146`, sin ancho fijo | WP-B | 36 | sí (b) |
| `UV/SelectiveLinkedFieldControl.xaml.cs` (nuevo) | el cableado de `SelectiveEditorView.xaml.cs:84-172` y un suceso `Failed` | WP-B | 104 | sí (b) |
| `UV/SelectiveEditorView.xaml`, `.xaml.cs` | usan el control; pierden ~110 líneas | WP-B | 4 + 4 | sí |
| `UV/RackCadSafetyInspectorView.xaml`, `.xaml.cs` | plantilla del campo vinculable; el fallo va a `Inspector.SayAction` | WP-B | 6 + 5 | sí |
| `UV/RackCadSafetyPanel.cs` | miembro del anfitrión (`:18-71`); `KeyOf`/`Refresh` (`:170-230`); sustitución por clave; la pérdida nombra el vínculo (`:739-742`) | WP-B | 40 | sí |
| `UV/SelectiveLinkedFieldItem.cs` | `LossText` | WP-B | 5 | sí |
| `UV/SelectiveEditorViewModel.cs` | `:808`: campos también de las familias; «Lo esencial» sigue con los de rack (`:2573`) | WP-B | 5 | sí |
| `Editor.AllPosts` | `LinkedState` y `LinkedItemsInOrder` con familias (`:141-150`) | WP-B | 6 | sí |
| `Editor.Seg` | `SafetyLinkedFields`; el campo vuelve a su estado al quitar o reponer (`:81-94`) | WP-B | 12 | sí |
| `Editor.Safety` | `EditSafety` (`:429-452`) pregunta antes de aplicar | WP-B | 8 | sí |
| `PV/SelectiveLinkedProperties.cs` | **las tres filas**, después de `:336` | WP-C | 51 | sí |
| **Total** | | | **~503** | |

Más ~9 de holgura por los dos `using` y documentación del control nuevo: se trabaja con **~512**.

(a) `SelectiveLinkedValues.cs` es el lector y escritor del contexto que §14 admite en `PV/`. (b) «Control propio nuevo» de la vista, admitido en §14.

**De la allowlist, no cambian:** `PV/` `SelectiveLinkedPropertyLabels`, `SelectiveLinkedPropertyKernel`, `LinkedPropertyDomains`, `LinkedPropertyOptions`,
`LinkedPropertyEditSession`, `BindingInspection`, `PlanReadSet`, `ProjectPropertyIds`, `RecoveryAssessment`, `RegistryCommit`; `SS/` `SelectiveEffectiveDesignResolver`,
`SelectiveEditorOpen` (D-43), `SelectiveLibraryExport`, `CabeceraHeightReview`, `SelectiveDesviadorPlan`, `SelectiveParrillaPlan`; `VR/` `SelectiveReconciledSystem`,
`SelectiveSplitFitGuard`, `UpdateAll`; `Window.*`; `VariablesPageViewModel`; y **todo el Plugin**: abre, escribe, inserta y despieza ya con el contexto de las filas que
haya.

**Fuera de la allowlist, y no hacen falta:** `U/Systems/Selective/RackSelectiveWindow*`, `U/SelectiveSafetyWindow.cs`, `U/SafetyTopeGridWindow.cs`,
`U/SafetyDesviadorGridWindow.cs`, `U/Controls/LinkedPropertyEditor.cs`, `SelectiveTopePlacement.cs`, `SafetySelectionDocuments.cs`, `SelectiveSafetyFamilies.cs`,
`VR/RackCadSafetyEdit.cs`, `UV/RackCadSafetyPanel.PushBack.cs`, `UV/RackCadSafetyPanelItems.cs`. Sus operaciones (`SetVariant`, `Remove`, `Fresh`) se envuelven, no se
tocan.

### 2.2 La familia, ruta a ruta

| Ruta | Hoy | Con G3 |
|---|---|---|
| Abrir | `SelectiveEditorOpen` omite la fila sin valor (`:219`) | igual; la observación es la que la completa |
| Observar | omite la fila sin estado o sin valor (`:64-68`) | una entrada por fila, con destino |
| Vincular | `ValueOf`/`PutValue` lanzan para una familia | rama de familia sobre `_safety`, con vuelta atrás |
| Cambiar de variante | `RackCadSafetyEdit.SetVariant` conserva las medidas | el vínculo se conserva: el destino es la familia, no la pieza |
| Quitar | `ReplaceSafety` reemplaza la lista (`VR/SelectiveDraftEditor.cs:856-861`) | en el mismo sitio, el estado pasa a «ausente» |
| Escribir | R1 compara estado y número | compara también el destino |
| Reconciliar | congela, y después aplica los finales (`:189-213`) | «ausente» quita la entrada; las dos mitades sueltas se rechazan |

### 2.3 U-01: qué archivos podrían pedir cambio en la parte 2
Los sitios de `src/` que nombran una propiedad concreta (`ProjectPropertyIds.Selective*`) y los que listan campos de seguridad:

| Sitio | ¿Cambia con las tres filas? |
|---|---|
| `LinkedPropertyReconciler.cs:125` (`BoxValueProperties`) | no: el clásico enseña las tres medidas completas (INFERENCE que cierra P-L03-27) |
| `SelectiveFormedOnlyBinding`, `SelectiveSplitFitGuard`, `SelectiveEffectiveDesignResolver.cs:162` | no: reglas del peralte; las filas nuevas van con `Fit` nulo |
| `SelectiveEditorOpen.cs:152, 207`, `RackCadRackDoor.cs:320`, `RackSelectivoCommands.cs:92`, `RackSelectiveWindow.xaml.cs` | no: holgura vertical, por el clásico |
| `SelectiveLinkedFieldItem.cs:138, 146, 349` | no: excepción del peralte; las demás salen de la tabla |
| `VR/SelectiveDraftEditor.cs:309-316` («La gobierna…») | **sí, por género.** Se arregla en la parte 1 (D-48) |
| `Window.Drafts:318-321, 425-426` (aviso de plantilla) | no, con una condición (D-47) |
| `RackCadSafetyPanel.cs` (`saque`, `length`, `first`) | no: la parte 1 sustituye por clave, y la clave está en la fila |

Con la parte 1 hecha así, **ningún otro archivo de `src/` cambia en la parte 2**. Si aparece uno, se para y se explica como fallo de U-01.

## 3. Contratos entre paquetes
Lo marcado **(S)** lo crea la sesión y lo termina su dueño.

### 3.1 Estado final «ausente» (S → WP-A; lo usa WP-B)
```csharp
// PV/LinkedPropertyEditState.cs
/// <summary>The element of the row is not in the rack: its link, if any, goes with it.</summary>
public static LinkedPropertyEditState Absent { get; }
public bool IsAbsent { get; }
```
1. `Absent` tiene `Source` literal y `CommittedLiteral` 0. Los lectores que preguntan `Source.Kind != Literal` (`RackCadRackDoor.cs:429, 490`,
   `SelectiveDoorInsertion.cs:228`, `SelectiveLinkedFieldItem.cs:113, 129`) no cambian.
2. `Equals` y `GetHashCode` lo distinguen de un literal 0. Nadie lee su número.
3. Solo lo produce el borrador, para una fila que **tenía estado** y cuyo elemento ya no está, o **cuya entrada está en el portador** y no tiene elemento (§3.5-7). Las demás
   filas sin elemento no se declaran: lo fijan
   `T/Workspace/SelectiveDraftValuesTests.cs:180-200` y `TU/Workspace/SelectiveDraftEditorEquivalenceTests.cs:158`.

### 3.2 Observación con destino (S → WP-A)
```csharp
// SS/SelectiveOpeningObservation.cs
public sealed record SelectiveObservedProperty(LinkedPropertyEditState State, double? Effective)
{
    /// <summary>What the row applies to: the rack, one element, none, or it cannot be known.</summary>
    internal (SelectiveLinkedTargetState State, string ElementId) Target { get; init; } = (SelectiveLinkedTargetState.Present, null);
}
```
1. `Observe(open, context)` da **una entrada por cada fila del contexto**. Sin elemento: `State = Absent`, `Effective = null`, `Target = (Absent, null)`. Indeterminado o
   sin productos: lo mismo con su estado de destino.
2. `Target` sale de `SelectiveLinkedValues.Locate` sobre el diseño abierto. No lleva el índice: insertar otra pieza delante no es un cambio de destino.
3. La igualdad del record incluye `Target`. El constructor de dos argumentos sigue: lo usa `T/Workspace/SelectiveLinkedPeralteDraftTests.cs:309`.
4. Efectivos, por valor exacto. Ningún redondeo.

### 3.3 Puerta (WP-A)
Sin firmas nuevas. En `PlanSelectiveApply`:
1. R1: `State` **o `Target`** distintos es «el vínculo cambió»; igual estado y destino con otro efectivo es «el valor cambió», como hoy.
2. R0 sigue, pero ya no salta por una fila ausente: la observación la trae. Es lo que permite vincular un elemento añadido en el borrador.
3. Solo se miran las filas pertinentes (`:474-488`, sin cambio).

### 3.4 Reconciliador (WP-A)
Sin firmas nuevas. `Reconcile`, por orden:
1. `WithDesign` congela el crudo de cada fila con entrada. Vacío sigue vacío (D-41).
2. **Antes de aplicar nada**, por cada fila de familia con entrada guardada y sin elemento en el diseño editado:
   - final `Absent` → se quita la entrada. Sin entrada guardada y sin elemento, «ausente» no hace nada: es el caso más común, quitar un tope que nunca se vinculó
     (CD-L03-112);
   - final declarado y no ausente → rechazo, con el texto de `Locate`;
   - sin final (el clásico) → rechazo que remite a la ventana RackCad (D-44).
3. Final `Absent` con el elemento puesto → rechazo `InvalidFinalState`. En los tres rechazos no se escribe nada: se devuelve el error y el documento leído no se tocó.
4. `Apply` **no reescribe** el literal si la fuente final es la guardada y lo que ya gobierna es el literal final:
   `Value(row, authored, context) == state.CommittedLiteral`. Así 10.5 y vacío sobreviven y un literal de rack queda como hoy.
5. `CheckUndeclared` (`:241-268`) no llega a ver una familia sin elemento: el paso 2 la rechazó. Sus `.Value.Value` de `:255-256` dejan de poder lanzar.

### 3.5 Borrador (S → WP-A; lo usa WP-B)
```csharp
// VR/SelectiveDraftEditor.cs
public IReadOnlyList<SelectiveLinkedField> FamilyFields(string type);          // the rows of a family, in the order of their fields
public double? EffectiveOf(PropertyId property);                               // what governs now; null when there is no element
public string SafetyEditRefusal(IEnumerable<SelectiveSafetySelection> result); // null, or why the dialog cannot be applied
```
1. El valor de una familia vive en `_safety` y en ningún otro sitio. Se lee y escribe con `SelectiveLinkedValues` sobre un `SelectivePalletDesign` ligero con esas
   mismas selecciones. `ValueOf` y `PutValue` siguen siendo solo de rack y siguen lanzando (`SelectiveDraftValuesTests.cs:83-84`).
2. `SetLinkedSource` de una familia: admite (`AdmitLinked`, ya genérico), escribe en `_safety`, recompone y, si falla, deja la lista como estaba. Sin elemento se rechaza
   con el texto de `Locate`.
3. `ReplaceSafety` es **el único sitio** de la retirada. Tras reemplazar, por cada fila de familia con estado:
   - sin elemento → `Absent`, sin efectivo ni nombre de variable;
   - estaba ausente y vuelve a haberlo → `Literal(Value)`, sin vínculo;
   - si no, el estado no se toca: cambiar de variante lo conserva.
4. `LoadFrom` llama a `ReplaceSafety` antes de cargar los estados (`:910-921`): abrir no retira nada. «Descartar» y la vuelta atrás recuperan el vínculo por
   `LoadFrom` y `_validLinked`.
5. `Recompose` falla cerrado si una fila de familia vinculada no tiene elemento o su valor no es el efectivo. Cubre también una selección que `Draws` (`:1428-1431`)
   descarte.
6. `SafetyEditRefusal` compara, para cada fila de familia **vinculada**, el valor de `result` con el que está en vigor, exacto. Elemento quitado o valor distinto → el
   texto dice qué medida, que no se aplicó nada y que se cambia en «Extremos y seguridad», el nombre de la pestaña. Sin vínculos, nulo.
7. **Con portador (CD-L03-107)**, los finales declaran también cada fila de familia cuya entrada esté en él: `Literal(Value)` si hay elemento, `Absent` si no. Sin esto, la
   entrada de una copia descartada sobrevive en el documento y el rack entra vinculado en silencio. Los racks sin esa entrada siguen sin declarar nada, y
   `WithACarrierEveryRowHasAState` no cambia.
8. `FinalStatesFor` (`:1262-1276`) rehace cada literal como `Literal(value)`: **conserva `Absent`** tal cual, o la marca se perdería antes de escribir (CD-L03-112).

### 3.6 Panel, inspector y control (WP-B)
```csharp
// UV/RackCadSafetyPanel.cs, IRackCadSafetyPanelHost — Dinámico y Push Back no lo implementan
IReadOnlyList<SelectiveLinkedFieldItem> SafetyLinkedFields(string type) => Array.Empty<SelectiveLinkedFieldItem>();

// UV/SelectiveLinkedFieldItem.cs
/// <summary>«el vínculo del saque del tope a «X»», for the question of «Sin variante»; null when it is not linked.</summary>
internal string LossText { get; }

// UV/SelectiveLinkedFieldControl.xaml.cs
public partial class SelectiveLinkedFieldControl : UserControl { public event EventHandler<Exception> Failed; }
```
1. Tras construir los campos de una familia **con** elemento, el panel sustituye por clave el campo literal por el vinculable del anfitrión, en su sitio. Sin sitio, al
   final de los campos de su familia.
2. El campo vinculable es **siempre la misma instancia**: `Refresh` sobre ella no hace nada. La lista de campos del tope se sigue fundiendo por partes (I-73, `:188-208`).
3. Un campo sin opciones no tiene instancia: se queda el literal de hoy, con sus notas y sus textos.
4. La pérdida de «Sin variante» suma `LossText` de cada campo vinculado de esa familia.
5. El control no enlaza `DataContext` y otra propiedad en el mismo elemento (`TU/TemplateDataContextBindingGuardTests`). Cada vista dirige `Failed` a su línea de
   mensajes, como hoy su `Contained`.
6. Tras `WriteSafety`, el editor vuelve a poner en cada campo de familia cuyo estado cambió el estado del borrador: un texto vivo de un elemento quitado no deja
   bloqueada la escritura.

### 3.7 «Editar seguridad…» (WP-B)
`EditSafety` queda: pendientes → diálogo → `SafetyEditRefusal(result)` → si hay texto, se dice como error y **no se aplica nada**; si no, lo de hoy. El clásico
`RACKEDITAR` no pasa por aquí: lo cubre §3.4.

## 4. Pruebas
Formato: **tipo** · criterio · `método`. Qué afirma. *S:* qué se ve en S.

### 4.1 WP-0 — condición de entrada
**CD-L03-85**, en `T/SelectiveChangeReviewTests.cs`. Es el **primer commit** de G3 y no necesita S: `Of` ya existe.
- **C** · CD-85 · `UNA_FILA_DE_FAMILIA_SE_JUZGA_POR_SU_VALOR_CRUDO` ×3. Longitud 10.5 juzgada → un bloqueo con el texto del dominio; 18 → nada; 10.5 **sin** juzgar
  → nada. Fila sintética `SelectiveLinkedFamilyFixture.Longitud`; el sitio **no se afirma** (CD-L03-110): hoy sale como token y en la parte 2, como título. Se afirma en WP-C.
  *S:* el primer caso da `Findings` vacío, porque `:132` lee el respaldo; los otros dos son control (CD-L03-111).

**CD-L03-84**, en `T/ProjectVariablesWorkspaceTests.cs`.
- **C** · CD-84 · `UN_LITERAL_DE_FAMILIA_VACIO_ENSENA_EL_RESPALDO` ×2. Vínculo roto con el congelado vacío → la reparación ofrece 18; con 24 → 24. *S:* el vacío enseña 0
  (`:579`).

**CD-L03-104**, en `T/Workspace/SelectiveNewRackLinkedTests.cs` y `T/Workspace/SelectiveCopyPlanTests.cs`. `LinkedPropertyReconciliation` gana
`internal PropertyId? Property`: la fila cuyo vínculo no se pudo resolver, o nulo si lo que falla es otra cosa. La puerta añade la salida solo con esa fila, si está vinculada:
«Para insertarlo, desvincula «Holgura horizontal».» y, en la copia y al reabrir, «Para seguir, desvincula «Holgura horizontal».». El texto del resolutor no se toca.
- **C** · CD-104 · `ARefusedLinkNamesTheFieldToUnlink` ×2 (variable borrada; valor fuera de dominio). *S:* dice «ese campo».
- **C** · CD-104 · `ARefusedLinkOfACopyNamesTheFieldToUnlink` ×2. *S:* no da salida.
- **C** · CD-104 · `WhatIsNotALinkOffersNoUnlinking` ×2. Otro rechazo del reconciliador: *S:* ofrece desvincular por cualquier causa. Registro ilegible: control, hoy ya no
  lo ofrece (CD-L03-111).

**D-53**, en `T/ProjectVariablesWorkspaceTests.cs`: el caso de varios racks se añade a la teoría de CD-L03-84.

### 4.2 WP-A — núcleo
**Archivo nuevo `T/SelectiveLinkedRetirementTests.cs`** (reconciliador; filas sintéticas de saque y longitud).
- **C** · P-L03-39 · `QUITAR_EL_ELEMENTO_CON_FINAL_AUSENTE_ENTRA_ENTERO` ×2 (vinculado; nunca vinculado, CD-L03-112). Sin elemento y sin entrada; el resto del documento,
  igual byte a byte. *S:* `Absent` es un literal con entrada y sin destino: se rechaza.
- **C** · P-L03-39 · `AUSENTE_CON_EL_ELEMENTO_PUESTO_SE_RECHAZA`. *S:* entra, y escribe un 0.
- **K** · P-L03-39 · `QUITARLO_SIN_DECLARARLO_AUSENTE_SE_RECHAZA`. Cero cambios en el documento leído.
- **C** · P-L03-27 · `UN_EDITOR_QUE_NO_DECLARA_LA_FILA_NO_PUEDE_QUITAR_SU_ELEMENTO`. El texto remite a la ventana RackCad. *S:* se rechaza, pero con el texto del resolutor.
- **C** · P-L03-33 · `ESCRIBIR_SIN_TOCAR_CONSERVA_EL_CONGELADO` ×3 (vacío, 10.5, 24). *S:* 10.5 y vacío pasan a 18 por `Apply` (`:314`); 24 es control.
- **C** · P-L03-13 · `UN_LITERAL_HEREDADO_FUERA_DEL_DOMINIO_SE_CONSERVA`. 10.5 sin vínculo, escrito sin tocar, sigue en 10.5 y dibuja 18. *S:* pasa a 18.
- **K** · P-L03-33 · `SIN_VINCULO_EL_VACIO_SE_NORMALIZA_COMO_HOY`.
- **K** · P-L03-33 · `LOS_DATOS_DESCONOCIDOS_DE_LA_ENTRADA_Y_DE_LA_PIEZA_SE_CONSERVAN`.

**Archivo nuevo `T/Workspace/SelectiveTargetIdentityTests.cs`** (observación y puerta; P-L03-38).
- **C** · `TheObservationHasOneEntryPerRowWithItsTarget` ×5 (rack, presente, ausente, indeterminado, sin productos). *S:* falta la entrada de las tres últimas; rack es
  control.
- **C** · `AnElementAddedInTheDraftIsLinkedAndWritten`. *S:* R0 rechaza con «No se puede comprobar…».
- **K** · `ReplacingTheVariantInTheDraftWritesAndKeepsTheLink`.
- **C** · `ReplacingTheElementInTheDrawingIsRefused`. A → B con el mismo efectivo. *S:* se escribe.
- **C** · `AnElementLinkedInTheDrawingMeanwhileIsNamed`. El borrador sin tope; en el dibujo aparece uno vinculado. *S:* rechaza con el texto de R0, no con el del vínculo.
- **K** · `ASecondElementInTheDrawingIsRefused`.
- **C** · `AProductThatLeftTheCatalogueIsRefusedAndDoesNotOpen`. El catálogo pierde A y queda B, con literal a la apertura y vínculo en el final. *S:* el plan se acepta o
  rechaza por otra causa: medir. Abrir con vínculo ya se rechaza hoy (mitad K).
- **(control)** · `AChangeThatIsNotOfALinkedRowDoesNotRefuse`. Otro elemento, sin vínculo, cambia de pieza en el dibujo: se escribe. Cuida la regla de pertinencia.

**Archivo nuevo `T/Workspace/SelectiveLinkedFamilyDraftTests.cs`** (borrador; P-L03-31, 13, 42, núcleo).
- **C** · P-31 · `AFamilyRowIsLinkedInTheDraftAndGovernsItsElement`. Vincular un tope añadido: valor, sistema y final. *S:* `Record.Exception` trae `ArgumentException`.
- **C** · P-31 · `ARefusedSourceLeavesTheElementAsItWas` ×2 (fuera del dominio; recomposición que falla).
- **C** · P-31 · `ChangingTheVariantKeepsTheLink`. El vínculo se hace con `SetLinkedSource`; si llegara por `LoadFrom` sería control (CD-L03-111).
- **C** · CD-L03-107 · `ADiscardedCopyDoesNotKeepAHiddenLink` ×4: copiar, descartar e **insertar**, y copiar, descartar y **duplicar**, con y sin tope en la base. El documento
  sellado o copiado no lleva la entrada. *S:* entra con el saque vinculado sin declararlo, o se rechaza con «la variable no existe».
- **C** · P-L03-33, CD-L03-113 · `WritingWithoutTouchingKeepsTheFrozenValueFromTheWindow` ×2 (10.5, vacío): borrador → puerta → reconciliación.
- **C** · P-39 · `RemovingTheElementRetiresItsLinkAtOnce`. Final ausente, sin nombre de variable. *S:* el estado vinculado sobrevive.
- **C** · P-31 · `PuttingItBackGivesTheDefaultsWithoutALink`.
- **C\*** · P-31 · `DiscardingOrRollingBackBringsTheLinkBack` ×2.
- **C** · P-31 · `ALinkedElementThatDoesNotDrawFailsClosed`. INFERENCE: `Draws` la descarta; si al medirlo no ocurre, queda K.
- **C** · P-42 · `TheSafetyDialogCannotChangeWhatALinkGoverns` ×5 (igual, otra cosa, variante → nulo, control; medida, quitar → texto que nombra la medida).
  *S:* siempre nulo.
- **(control)** · P-42 · `AnEffectiveOfManyDecimalsIsNotAChange`. Su sabotaje: S-11.
- **K** · U-17 · `ARackThatNeverHadTheElementDeclaresNothing`.

**Batería.** `T/LinkedPropertyContractTests.Drafts.cs`: las tres teorías que hoy recorren `RackRows` pasan a `All`, y entra la fila sintética del ancho de la parrilla.
- **C** · P-L03-01 · `POR_LA_PUERTA_…`, `SE_INSERTA_…`, `SE_DUPLICA_…`, caso `selective.safety.parrillaFrente`. Su vinculación va en `Record.Exception`. *S:* lanza.

### 4.3 WP-B — panel, inspector y control
**Archivo nuevo `TU/Workspace/SelectiveLinkedSafetyPanelTests.cs`** (view model, sin ventana; fila sintética con clave `width` sobre la parrilla).
- **C** · P-L03-01, 31 · `TheFieldOfAFamilyRowTakesThePlaceOfTheLiteralOne`. Orden `frontal, lateral, width, count`; el campo es vinculable. *S:* `DynamicFieldItem`.
- **C** · P-31 · `AFieldWithNoPlaceGoesAtTheEndOfItsFamily`.
- **(control)** · P-01 · `WithoutTheRowTheFieldIsLiteralAndItsTokenIsRefused`.
- **C** · P-31 · `LinkingInThePanelGovernsTheDraftAndIsWritten`.
- **C** · P-31 · `TheQuestionOfRemovingNamesTheLink`. Con la fila sintética, por su etiqueta corta; con el nombre de la tabla, en WP-C.
- **C** · P-31 · `RemovingTheElementDropsItsLiveTextAndTheWriteIsFree`.
- **C** · P-31 · `ALiveTextOfAFamilyFieldStopsTheWriteAndNamesIt`.
- **C** · P-31 · `DiscardBringsTheLinkAndTheFieldBack`.
- **C\*** · P-42 · `TheSafetyDialogAppliesNothingWhenItChangesALink` ×3, por la costura `SafetyEditor` (D-39).
- **K** · P-42 · `WithALiveTextTheSafetyDialogDoesNotOpen`.
- **K** · P-L03-32 · `DynamicAndPushBackKeepTheirLiteralFields` ×2. Mismas claves, tipos, textos y notas que hoy.

**Archivo nuevo `TU/Workspace/SelectiveLinkedSafetyWindowTests.cs`** (ventana mostrada, `[Collection(RealFocusWindowCollection.Name)]`; modelo:
`SelectiveTopeWhereMouseTests` y `SelectiveSyntheticRowWindowTests`).
- **C** · P-L03-01 · `ASyntheticFamilyRowIsLinkedWrittenAndReopenedInTheWindow`. *S:* no hay `LinkedPropertyEditor` en el inspector.
- **C\*** · P-L03-35 · `ChoosingAVariableWithTheMouseKeepsTheWindowAlive`. Lista abierta, clic real. Filas sintéticas de tope y parrilla.
- **C\*** · P-L03-35 · `ChangingWhereTheTopeGoesKeepsTheLinkedFieldAndItsList`. La regla de I-73 con el campo vinculable dentro.
- **K** · P-35 · `TheFieldsOfLoEsencialStillWorkWithTheSharedControl` (vincular, Escape, Desvincular, confirmar y volver a adjuntar).
- **K** · P-35 · `AFailureOfTheControlIsSaidInItsOwnView` ×2.

### 4.4 WP-C — las tres filas y el clásico
**Orden (CD-L03-108):** 1) commit RED propio de los pines (§4.5); 2) commit RED de los **casos reales** de esta sección, medidos con el catálogo en tres filas y la ola 1
integrada; 3) el commit del catálogo. Los dos primeros, solo de pruebas. Ningún caso real nace en verde salvo los marcados K.

**Archivo nuevo `T/SelectiveSafetyRowsRealTests.cs`** (catálogo de producción).
- **C** · P-L03-02 · `LAS_TRES_FILAS_DECLARAN_LO_DECIDIDO` ×3. Token, dominio, respaldo de `SelectiveSafetyDefaults`, clave, etiqueta y títulos, escritos a mano. *S:* el token no
  es conocido.
- **C** · P-L03-13 · `UN_DESVIADOR_VINCULADO_A_10_5_ES_UN_DIAGNOSTICO_Y_NO_DIBUJA_18` ×2 (longitud, primer nivel). *S:* otro desenlace: el token no es vinculable.
- **K** · P-L03-13 · `EL_LITERAL_HEREDADO_10_5_DIBUJA_18_Y_SE_CONSERVA`.
- **C** · P-L03-04 · `LAS_TRES_MUEVEN_LO_QUE_DICEN`. Saque, longitud y altura en el sistema; en el despiece, **solo la longitud**.

Se amplían:
- **C** · P-L03-17 · `T/RegistryCommitAccreditationTests.cs`: paridad a mano / por variable para las tres filas, con una tabla de valores por dominio. Un método ×3.
- **C** · P-L03-43 · `T/Workspace/VariablesNoticesTests.cs`: claro y parrillas por variable: nuevo, agravado, previo que no se repite, imposible de comprobar, y el claro más
  corto que cambia de poste sin faltar más. Un método ×5. La revisión ya existe desde G1; faltaba la variable que la mueve.
- **K** · P-L03-28 · `T/SelectiveLinkedSourceGuardTests.cs`, guarda G-9: `RackSelectiveWindow*`, `SelectiveSafetyWindow.cs` y las dos rejillas no nombran los tres tokens, ni
  `SelectiveLinkedContext`, ni el panel.

**Archivo nuevo `TU/SelectiveClassicLinkedSafetyTests.cs`** (ventana y diálogo clásicos reales; P-L03-27 y mitad clásica de P-33).
- **C** · `OpensWithTheEffectivesAndSavingUntouchedKeepsEverything` ×3 (valores normales; efectivo con muchos decimales; congelados vacío y 10.5). *S:* el rack no abre.
- **C** · `ChangingTheVariantKeepsTheLinks`.
- **C** · `ChangingALinkedMeasureIsRefusedAndPointsToTheWindow` ×3.
- **C** · `RemovingTheElementIsRefusedAndPointsToTheWindow` ×2 (tope, desviador).
- **C** · `WithoutProductsItDoesNotOpen`.
- **K** · `ARackWithoutSafetyLinksIsWrittenAsToday`.

### 4.5 Los diez pines de cuenta y su commit RED
**Qué significa «dejar de contar».** Los nueve pierden el 3 y comparan con `LinkedPropertyContractCases.ProductionTokens` (`T/LinkedPropertyContractCases.cs:79-84`) o, en
UI.Tests, que no ve esa clase, con `SelectiveLinkedProperties.All`. En el commit RED la batería ya tiene seis tokens: fallan hoy por aserción y la siguiente fila no los
vuelve a tocar. Solo quedan **dos** listas a mano: la batería y el clásico.

| # | Pin | Línea del 3 | Qué pasa a afirmar | RED hoy |
|---|---|---|---|---|
| 1 | `T/G10LegacyEditorCharacterizationTests.cs:98-108` | `:102` | seis tokens, y el clásico sigue sirviendo dos (`:103-105`). **Es el que sigue contando** | sí: 3 ≠ 6 |
| 2 | `T/LinkedPropertyFoundationTests.cs:147-161` | `:151` | los tokens declarados son los de la batería | sí |
| 3 | `T/LinkedPropertyKernelTests.cs:626-637` | `:631` | el orden es el ordinal de los de la batería | sí |
| 4 | `T/MultiPropertyRealProofTests.cs:219-238` | lista `:226-232` | cada token de la batería es conocido; los dos de control, no | sí |
| 5 | `T/MultiPropertyRealProofTests.cs:782-800` | `:790` | un estado por fila de rack: su rack no lleva seguridad | **no** (D-43) |
| 6 | `T/PalletToleranceRealProofTests.cs:157-167`, ayudante `:564-576` | `:166` | oráculo y candidatos salen de la batería | sí |
| 7 | `TU/Workspace/SelectiveDraftEditorEquivalenceTests.cs:126-130, 158` | no cuenta | ya compara dos editores: no se toca | **no** (D-43) |
| 8 | `T/LinkedPropertyDomainTests.cs:26-38` | `:33` | el dominio de cada fila es el de su caso de la batería | sí |
| 9 | `T/Workspace/SelectiveWriteConfirmationTests.cs:166-179` | `:179` | las opciones son de las filas de la batería | sí |
| 10 | `TU/Workspace/SelectiveHolguraLinkTests.cs:814-832` | `:820` | los campos son los de las filas, con su título; los estados, los de las de rack | **no**: deriva de `All` |

**En el mismo commit, fuera de los diez (D-42):**

| Archivo | Por qué cae con seis filas | Qué pasa a afirmar |
|---|---|---|
| `T/LinkedPropertyTablesCensusTests.cs:48` | `IsType<Rack>`: lo dice el propio comentario | rack o familia; la familia declara tipo, nombres y respaldo |
| el mismo, `:59-70` | lista exacta de tres campos | los de las filas, en su orden |
| el mismo, `:97-118` | `ValueOf` y `ReadEffective` **lanzan** para una familia | solo filas de rack |
| el mismo, `:121-` | títulos de tres y orden de enumeración | las tres nuevas, al final |
| `T/LinkedPropertyContractCases.cs:79-84, 108-145` | la lista y los casos | tres tokens y tres casos con su elemento |
| `T/LinkedPropertyContractTests.cs:127-137` | exige que el despiece **cambie**; saque y primer nivel no entran en el despiece | dato por caso `EntraEnElDespiece`; si es falso, exige igualdad |
| `T/Workspace/SelectiveDraftValuesTests.cs:25` | sus filas de rack salen de `ProductionTokens` | filas con destino de rack |
| `T/BindingInspectionTargetTests.cs:155-157` (CD-L03-109) | recorre toda la lista de producción: caen sus tres casos de familia (medido) | solo filas con destino de rack |
| `T/LinkedPropertyContractCases.cs:157`, `RackRows` | deriva de esa lista | filas de rack de verdad, o se retira si nadie la usa |
| `T/Workspace/SelectiveCopyPlanTests.cs:146`, ×3 (autorizado aparte por CD-L03-106) | exige la causa exacta, y CD-L03-104 le añade la salida | la misma causa exacta más « Para seguir, desvincula «Holgura horizontal».». **Va en el RED de WP-0** |
| `T/SelectiveEditorOpenTests.cs:395-396` (autorizado aparte por CD-L03-106) | no compila con `Effective` como `double?` | los tres usos con `.Value`; ninguna aserción cambia. **Va en S** |
| `T/Workspace/SelectiveTargetIdentityTests.cs:231`, fixture de WP-A (autorizado aparte por CD-L03-106) | suma sus filas sintéticas a `All`, que ya trae las reales sobre los mismos campos | toma de `All` solo las filas de rack; ninguna aserción cambia. **Va antes del catálogo** |
| `T/Workspace/SelectiveLinkedFamilyDraftTests.cs:359` (autorizado aparte por CD-L03-106) | el texto nombraba una pestaña que no existe | «Eso se hace en «Extremos y seguridad».». **RED propio, antes del catálogo** |
| `T/SelectiveLinkedValuesTests.cs:102` | fija que un congelado vacío se guarda como 18 | vacío sigue vacío (D-41). **Este va en el RED de WP-A**, no en el de los pines |

Para que las teorías de la batería fallen por aserción y no por la excepción de una fila desconocida, cada una empieza afirmando que su token está en el contexto del caso:
un ayudante de una línea.

### 4.6 Pines que no cambian y condicionan
- `T/ProjectVariablesConformanceTests.cs:222-229`, `T/RegistryCommitAccreditationTests.cs:508-522`, resto de `G10-Legacy` (`:113-141`, `:215-231`) y 74 órdenes
  (`T/SelectiveEditorOpenTests.cs:662`).
- `T/LinkedPropertyUndeclaredEditTests.cs:305-309`: abrir un rack sin seguridad da **exactamente** tres estados. Es lo que cae si la apertura informara de las ausentes
  (D-43). `:187-195`: `BoxValueProperties` es solo el peralte. `:257-309`: censo de `Reconcile(` y texto `write.LinkedPropertyFinalStates` en la puerta.
- `T/LinkedPropertyReconcilerTests.cs:607-652`: ya salta las demás filas; no cae.
- `T/SelectiveLinkedSourceGuardTests.cs`: G-1 (los accesores solo se llaman desde el catálogo y `SelectiveLinkedValues.cs`: el borrador y el reconciliador pasan por él), G-2
  (ningún archivo nuevo con dos constantes de propiedad), G-3 (formas sin contexto), G-8 (avisos contenidos).
- `T/SelectivePostPeralteApplicabilityTests.cs:515-630`: siete sitios leídos como texto en `LinkedPropertyReconciler.cs`, `SelectiveDraftEditor.cs` y `Window.Drafts`.
- `TU/Workspace/SelectiveHolguraLinkTests.cs:465-490`: «La variable «» se escribe una sola vez en `src/RackCad.Application`. El texto de `SafetyEditRefusal` no puede empezar
  así.
- `TU/Workspace/SelectiveSafetyTabTests.cs:500-529` y `RackCadSafetyPanelTests.cs:1399`: «Editar seguridad…» no se ofrece (D-39).
- **Textos y claves del panel** con campos literales, en `TU/Workspace/RackCadSafetyPanelTests.cs:143, 181-183, 424-465, 566, 615, 646, 663, 682` y
  `RackCadPushBackEditorTests.Seg.cs:230`: sus editores no llevan opciones, así que siguen literales.
- `TU/Workspace/SelectiveSyntheticRowWindowTests.cs:106`: tres `LinkedPropertyEditor` en la pestaña Rack. El control nuevo no añade ninguno ahí.
- `T/Workspace/RackCadWindowListTests.cs:264-285, 436-447`, `T/StructuralSelectiveTopeTests.cs:281-305`, `T/FormedSelectorIdentityTests.cs`,
  `TU/UiSystemBoundaryGuardTests.cs`: leen como texto la vista, el panel o el borrador.

### 4.7 Cada obligación de G3 y su prueba

| Obligación | Clase | Dónde | Paquete |
|---|---|---|---|
| P-L03-01 (panel, familia) | C | batería `.Drafts`; `ASyntheticFamilyRow…`; `WithoutTheRow…` | A, B |
| P-L03-02 | C/K | pines de §4.5; `LAS_TRES_FILAS_DECLARAN_LO_DECIDIDO` | C |
| P-L03-13 | C\*/K | `UN_DESVIADOR_VINCULADO_A_10_5…`, `EL_LITERAL_HEREDADO…`, `UN_LITERAL_HEREDADO_FUERA…` | A, C |
| P-L03-17, 43 | C | `RegistryCommitAccreditation`, `VariablesNotices` | C |
| P-L03-27 | C | `SelectiveClassicLinkedSafetyTests`; `UN_EDITOR_QUE_NO_DECLARA…` | A, C |
| P-L03-28 | K | guarda G-9 | C |
| P-L03-31 | C | `SelectiveLinkedFamilyDraftTests`, `SelectiveLinkedSafetyPanelTests` | A, B |
| P-L03-32 | K | `DynamicAndPushBackKeep…` | B |
| P-L03-33 | C\*/K | `ESCRIBIR_SIN_TOCAR…` y vecinas; `OpensWithTheEffectives…` | A, C |
| P-L03-35 | C\* | `SelectiveLinkedSafetyWindowTests` | B |
| P-L03-38 | C\* | `SelectiveTargetIdentityTests` | A |
| P-L03-39 | C | `SelectiveLinkedRetirementTests`; `RemovingTheElementRetires…` | A |
| P-L03-42 | C\* | `TheSafetyDialogCannotChange…`, `TheSafetyDialogAppliesNothing…` | A, B |
| CD-L03-84, 85, 104 | C | §4.1 | 0 |

La columna «Clase» es la de la Proposal. Donde S ya da RED por aserción, la prueba queda como C, que es más fuerte.

### 4.8 Conteo

| Paquete | Métodos | C | C\* | K o control |
|---|---|---|---|---|
| WP-0 | 5 | 5 | 0 | 0 |
| WP-A | 29 | 20 | 1 | 8 |
| WP-B | 16 | 8 | 3 | 5 |
| WP-C | 13 | 10 | 0 | 3 |
| **Total** | **63** | **43** | **4** | **16** |

Aparte: nueve pines reescritos (los diez menos el 7), diez sitios fuera de los diez, tres casos nuevos en ~12 teorías de la batería y
tres teorías que pasan de `RackRows` a `All`.

## 5. Paquetes

| Paquete | Quién y cuándo | Entra | Sale |
|---|---|---|---|
| **WP-0 · Entrada** | la sesión, primer commit | mapa revisado | CD-85, CD-84 y CD-104, cada una RED y después GREEN |
| **S · Superficie** | la sesión | WP-0 | §1.1 |
| **WP-A · Núcleo** | ola 1 | S | observación, retirada, reconciliador, puerta, borrador; solo Application |
| **WP-B · Ventana** | ola 1 | S | control, panel, inspector, «Editar seguridad…» |
| **WP-C · Filas** | pines en su rama desde el principio; filas tras la ola 1 | A y B integrados | commit RED de pines, **commit del catálogo**, casos reales, guías |
| **WP-X · Sabotajes** | la sesión, al final | C | §5.3 con su evidencia |

- A y B son independientes salvo §3.5 y §3.6. Los casos de B que escriben, quitan o descartan de verdad quedan rojos en su rama hasta integrar A: B entrega su lista y
  ninguno se da por verde antes.
- Orden: A, B, medida del diff, C. **La parte 1 termina al integrar B, con el catálogo en tres filas y todo en verde.**
- El commit RED de los pines se escribe el primer día en la rama de C y entra en la del gate justo antes que las filas (D-45).

### 5.1 Propiedad exclusiva
En `src/`, la de §2.1. Cuatro archivos tienen dos dueños en momentos distintos, nunca a la vez: `PV/SelectiveLinkedProperties.cs` (A: una firma, `:52`; C: las filas) y
`PV/SelectiveLinkedValues.cs` (WP-0: `Raw`; A: `TryWrite`). Lo mismo vale para `LinkedPropertyReconciler.cs` y `SelectiveDoorInsertion.cs`: WP-0 termina antes de que A empiece. En pruebas, cada paquete los archivos de §4 con su nombre, y:
- **WP-A:** `T/SelectiveLinkedValuesTests.cs:102`.
- **WP-B:** si el control extraído obliga a tocar una prueba existente de vista, se para y se consulta: no debería.
- **WP-C:** todos los pines de §4.5.

**Archivos en común con Largueros (CD-I74-10):** ninguno de §2.1, comprobado el 2026-12-12 contra su cabeza `e05c21cf` (`git diff` desde la base común). No hace falta
aviso nuevo.

### 5.2 Mecánica
- Cada paquete: RED medido en S y guardado, implementación, focales en verde, compilación **Debug y Release** de UI y Plugin con salida temporal, y revisión de
  advertencias `CS`, `MSB`, `NU` y `NETSDK`.
- `dotnet` de usuario (SDK 8.0.423). Salidas fuera del checkout principal.
- Tras el commit del catálogo: `git diff --stat <padre> -- src/` debe dar **un archivo**. Va a la evidencia como prueba de U-01.

Focales: `dotnet test` del proyecto con `--filter`, uniendo con `|` un `FullyQualifiedName~X` por cada X. Salen de buscar, para cada archivo de §2.1, las pruebas que lo leen
como texto o fijan su conducta. **`NewRackProperties` va en A y en C**: fue la que se escapó en G2.
- **WP-0**, núcleo: `SelectiveChangeReview`, `ProjectVariablesWorkspace`, `VariablesNotices`, `VariablesRepairAccreditation`, `RegistryCommit`, `SelectiveLinkedValues`,
  `SelectiveLinkedSourceGuard`, `LinkedProperty`, `SelectiveNewRackLinked`, `SelectiveCopyPlan`, `SelectiveDoorInsertion`, `ProjectVariable`.
- **WP-A**, núcleo: `LinkedProperty`, `SelectiveLinked`, `SelectiveTargetIdentity`, `BindingInspectionTarget`, `SelectiveDraft`, `SelectiveRackDoor`, `SelectiveDoorInsertion`,
  `SelectiveNewRackLinked`, `SelectiveCopyPlan`, `SelectiveReconciledSystem`, `SelectiveWriteConfirmation`, `SelectiveEditorOpen`, `SelectiveEffectiveDesignResolver`,
  `SelectiveLibraryExport`, `SelectiveAuthored`, `SelectivePostPeralteApplicability`, `PostPeralteRealProof`, `MultiPropertyRealProof`, `PalletToleranceRealProof`, `NewRackProperties`,
  `UpdateAllRun`, `ProjectVariable`, `RegistryCommit`, `G8Legacy`, `G9`, `G10Legacy`, `FormedSelectorIdentity`, `HeaderConstructionDispatchGuard`, `NamespaceFolderGuard`,
  `LengthUnitsAuthorityGuard`, `CustomProperties`, `ElevationOverrideSourceGuard`, `SelectiveBomAuthority`. UI, por la conducta del borrador: `SelectiveDraftEditor`,
  `SelectiveClassicLinked`, `SelectiveBinding`, `SelectiveEditorBinding`, `MultiPropertySession`, `PalletToleranceEditor`.
- **WP-B**, UI: `RackCadSafetyPanel`, `SelectiveLinkedSafety`, `SelectiveSafety`, `SelectiveTopeWhereMouse`, `StructuralSelectiveTope`, `ClassicSafetyAccept`, `DynamicSafetyTab`,
  `RackCadDynamicEditor`, `RackCadPushBackEditor`, `RackCadSelective`, `SelectiveHolguraLink`, `SelectivePostPeralteLink`, `SelectiveSyntheticRowWindow`,
  `SelectiveNewRackLinkedFields`, `SelectiveRestorePanel`, `SelectiveCalculatedTramoWindow`, `SelectiveHalfFrontIns`, `SelectiveSplitGuardWindow`, `SelectiveStructuralBeam`,
  `CabeceraEditor`, `HeaderTypeRoundTrip`, `PostPeralteForAllPosts`, `RackHeaderTypeSelector`, `RackCadDraft`, `RackCadDrawingChange`, `RackCadEditorHead`, `RackCadLinkedInsertion`,
  `RackCadNewDraft`, `RackCadRackPropertiesTab`, `RackCadUpdateAll`, `RackCadUtilities`, `RackCadVariablesPage`, `RackViewInsertPanel`, `TemplateDataContextBindingGuard`,
  `UiSystemBoundaryGuard`, `SelectiveWindowConstructionGuard`. Núcleo, por las que leen la UI como texto: `RackCadWindowList`, `StructuralSelectiveTope`,
  `SelectiveMedioFrenteA12`, `PushBack`, `SelectiveLinkedSourceGuard`, `NamespaceFolderGuard`.
- **WP-C**, núcleo y UI: todas las anteriores que deriven del catálogo, más `SelectiveSafetyRowsReal` y `SelectiveClassicLinkedSafety`. En la práctica, Core Full antes de
  entregar.

- Las pruebas de ventana con foco real no se corren a la vez que otra suite de UI ni con AutoCAD por control de pantalla.
- **Guías, en WP-C:** `docs/guias/variables-y-formulas.md` gana las tres propiedades y la retirada, y corrige lo que dice de «Editar seguridad…» (`:135`, D-39).
- Cierre del gate: GREEN focal, diff real contra el tope, builds Debug, sabotajes, commit, Core Full y UI Full, CI, revisión del Coordinador. Como último gate añade
  FOUNDATIONS (§9 de la Proposal), READY-01 a 05, la medida del costo en todo `src/` y la guía de OV-01 a 15 (en G3 nacen OV-04, 05, 06, 07, 08 y 10).

### 5.3 Sabotajes
Cada uno se aplica solo, se mide y se retira. Si no cae nada, es un hallazgo.

| ID | Qué se desconecta | Debe caer |
|---|---|---|
| S-01 | `AddDomains` vuelve a `Value` | `UNA_FILA_DE_FAMILIA_SE_JUZGA…` |
| S-02 | `LiteralOf` vuelve a `?? 0.0` | `UN_LITERAL_DE_FAMILIA_VACIO…` |
| S-03 | R1 no compara el destino | `ReplacingTheElementInTheDrawing…`, `AProductThatLeft…` |
| S-04 | la observación vuelve a omitir las ausentes | `TheObservationHasOneEntry…`, `AnElementAddedInTheDraft…` |
| S-05 | «ausente» no quita la entrada | `QUITAR_EL_ELEMENTO_CON_FINAL_AUSENTE…` |
| S-06 | «ausente» se acepta con el elemento puesto | `AUSENTE_CON_EL_ELEMENTO_PUESTO…` |
| S-07 | `Apply` escribe siempre el literal declarado | `ESCRIBIR_SIN_TOCAR…` (10.5, vacío), `UN_LITERAL_HEREDADO_FUERA…`, `OpensWithTheEffectives…` |
| S-08 | `WithDesign` congela el respaldo en vez del vacío | `ESCRIBIR_SIN_TOCAR…` (vacío) y `SelectiveLinkedValuesTests:102` |
| S-09 | `ReplaceSafety` no retira | `RemovingTheElementRetires…`, `RemovingTheElementDrops…` |
| S-10 | `SetLinkedSource` no deshace la lista | `ARefusedSourceLeaves…` |
| S-11 | `SafetyEditRefusal` siempre nulo, o compara redondeando | `TheSafetyDialogCannotChange…`; `AnEffectiveOfManyDecimals…` |
| S-12 | `EditSafety` no pregunta | `TheSafetyDialogAppliesNothing…` |
| S-13 | **panel**: el anfitrión del Selectivo no da campos | `TheFieldOfAFamilyRow…`, `ASyntheticFamilyRow…` |
| S-14 | el anfitrión por defecto ofrece campos | `DynamicAndPushBackKeep…` |
| S-15 | el inspector reemplaza la lista entera en el tope | `ChangingWhereTheTopeGoes…` y las de `SelectiveTopeWhereMouse` |
| S-16 | el campo no vuelve a su estado al quitar el elemento | `RemovingTheElementDrops…` |
| S-17 | sin la comprobación de dominio del núcleo | `UN_DESVIADOR_VINCULADO_A_10_5…`: dibuja 18 |
| S-18 | una fila nueva con otro respaldo o clave | `LAS_TRES_FILAS_DECLARAN…` |
| S-19 | el paso 2 de §3.4 sin el caso del clásico | `UN_EDITOR_QUE_NO_DECLARA…`, `RemovingTheElementIsRefused…` |
| S-21 | los finales no declaran las entradas del portador | `ADiscardedCopyDoesNotKeep…` |
| S-22 | `FinalStatesFor` rehace «ausente» como literal | `QUITAR…` por la puerta, `RemovingTheElementRetires…` |
| S-20 | la salida se ofrece siempre, o con «ese campo» | `WhatIsNotALink…`; los dos `ARefusedLink…` |

Frontera obligatoria de la Proposal para G3: **panel** (S-13).

## 6. Estimación
Líneas **añadidas**. G1 acertó `src` a un +1 %; G2 estimó ~935 y midió 863 (−8 %). Las dos veces las pruebas salieron por debajo.

Por dueño en `src`: WP-0 27 (CD-L03-104 y D-53 suman 12) · WP-A 190 (S incluida) · WP-B 235 · WP-C 51 · holgura 9.

| Bloque de la Proposal | Estimaba | Este mapa |
|---|---|---|
| tres filas | 30 | 51: ~17 por fila, como las de hoy |
| observación con destino y retirada | 120 | ~112, sin el borrador |
| panel, inspector y control compartido | 220 | ~305: 227 de UI y 78 del borrador |
| «Editar seguridad…» | 30 | 8 en la UI; la comparación va en el borrador |
| clásico y textos | 40 | ~15: CD-84 y CD-85; el texto del clásico va en el reconciliador |
| CD-L03-104 y D-53, condiciones de la revisión de G2 | 0 | 12 |
| **`src`** | **440** | **~512** (+16 %; tope 550) |

- El exceso viene de extraer el control: ~125 de sus 140 líneas ya existen en `SelectiveEditorView` y salen de ahí (~110 borradas). **Netas, el gate añade ~400.**
- Pruebas: 63 métodos a ~34 líneas son ~2.140; pines, batería y guardas ~240; ventanas con ratón, ~300 más. Total **~2.700** (tope 3.125).
- **Control intermedio** al integrar la ola 1: ~452. Si el diff real pasa de **495**, se para y se vuelve al Coordinador: faltan ~51 del catálogo y el tope es 550.
- Lo más incierto es `SelectiveDraftEditor` (78 en dos archivos) y el control (140). A y B dicen su diff a mitad de camino.

## 7. Discrepancias
Numeradas desde donde acabó G2 (D-38).

### 7.1 Necesitan decisión antes del RED
- **D-39 · «Editar seguridad…» no se ofrece en la ventana.** §4.3 y OV-07 lo tratan como un camino del usuario, pero la ventana no se lo da a nadie: `Window.Selective:79` no pasa
  diálogo y el botón se retiró (`UV/SelectiveEditorView.xaml:960`, `.xaml.cs:228`, SG-01). Lo fijan `SelectiveSafetyTabTests.cs:500-529` y `RackCadSafetyPanelTests.cs:1399`.
  **Recomiendo** proteger igual el puente dormido, que cuesta ~8 líneas y se prueba por la costura `SafetyEditor`, sin volver a mostrar el botón, y que **OV-07 quede solo con
  RACKEDITAR clásico**. Alternativa: sacar P-L03-42 del gate y dejarlo escrito.
- **D-40 · Forma del final «ausente».** §6.1 pide un valor propio, ni nulo ni literal. **Recomiendo** una marca (`IsAbsent`) con fuente literal por dentro: la docena de sitios
  que preguntan si `Source.Kind` es literal sigue valiendo. Un `LinkedPropertySourceKind` nuevo es más puro, pero obliga a revisarlos todos y el documento no lo guarda nunca.
- **D-41 · El congelado vacío.** §3 y P-L03-33 piden que un vacío detrás de un vínculo siga vacío. G1 lo guarda como 18 (`SelectivePalletDesignDocument.cs:394-401`) y lo fija en
  `T/SelectiveLinkedValuesTests.cs:102`. **Recomiendo** seguir la Proposal: cambia una firma interna y esa línea de prueba. Dibuja lo mismo en los dos casos.
- **D-42 · Pines fuera de los diez.** Con seis filas caen también los de la segunda tabla de §4.5: cuatro métodos de `LinkedPropertyTablesCensusTests`, la batería, una línea de
  `SelectiveDraftValuesTests` y la aserción del despiece, que no vale para saque ni primer nivel (la Proposal ya dice en OV-04 que solo DESV cambia el BOM). **Pido** autorización
  en bloque, en el mismo commit RED; otro más se consulta.
- **D-43 · Tres de los diez no dan RED.** Los pines 5 y 7 usan racks sin seguridad, y la apertura omite la fila sin elemento; el 10 deriva del catálogo. **Recomiendo** que la
  apertura siga omitiéndola y que solo la observación la complete: si la apertura la informara, caería además `LinkedPropertyUndeclaredEditTests.cs:305-309` y el clásico recibiría
  estados que no entiende. Los tres quedan como control, y «dejar de contar» se lee como en §4.5.
- **D-44 · El clásico que quita el tope o el desviador.** §7 pide el rechazo «igual», remitiendo a la ventana. Hoy rechazaría el resolutor con «no tiene a qué aplicarse», sin
  decir qué hacer. **Recomiendo** un texto propio en el reconciliador, con el final de `:264`: «El rack del dibujo tiene vinculado el saque del tope y el diseño editado ya no
  tiene ningún tope. Para quitarlo, edita el rack en la ventana RackCad.»
- **D-45 · Cuándo entra el commit RED de los pines.** §13.2 dice «al abrir G3». Integrado ese día, la rama del gate estaría en rojo toda la parte 1 y cada paquete mediría sobre
  suelo rojo. **Recomiendo** escribirlo y medirlo el primer día en la rama de WP-C, e integrarlo justo antes que las filas. Sigue siendo un commit propio y solo de pruebas.

### 7.2 No frenan el RED
- **D-46 · `Judged` no tiene quien lo llene.** Nadie en `src/` pasa las propiedades juzgadas a `SelectiveChangeReview` (`RegistryCommit:428`, `VariablesDoor:183-184`,
  `SelectiveDoorInsertion:205, 210`). CD-L03-85 se observa solo en pruebas: hoy el dominio lo corta antes el resolutor, sobre el crudo. Se corrige igual.
- **D-47 · Aviso de plantilla (U-01).** `Window.Drafts:318-321, 425-426` nombra las tres propiedades de hoy. Un archivo con una entrada de familia abriría literal **sin avisar**. La
  exportación nunca escribe el mapa, así que haría falta un archivo hecho a mano. **Recomiendo** no tocarlo. Si se quiere cubrir, tiene que ir en la parte 1 con una regla
  genérica (~6 líneas): en la parte 2 sería un fallo de U-01.
- **D-48 · Género.** `LinkedReadOnlyReason` dice siempre «La gobierna…» (`VR/SelectiveDraftEditor.cs:309-316`), mal para «el saque». Se arregla en la parte 1 con el género de la
  fila (~2 líneas, ya contadas). Las pruebas que fijan ese texto son de las dos holguras, femeninas; el peralte tiene el suyo (`LinkedPeralteReason`). No cae ninguna.
- **D-49 · «el vínculo del saque a «X»».** La Proposal abrevia; la tabla de etiquetas da «del saque del tope». Uso la tabla: una sola fuente de nombres.
- **D-50 · Textos de dominio en el panel.** El campo vinculable dice «Longitud del desviador: debe ser un entero par mayor de 8.»; el literal de hoy, «La longitud debe ser un entero
  par mayor de 8.». Cambia solo en el Selectivo con opciones. Dinámico, Push Back y los campos sin opciones conservan el suyo.
- **D-51 · Vincular o desvincular sobre un 10.5 heredado guarda 18.** El campo enseña 18 y eso es lo que el usuario compromete. Solo **no tocar** conserva 10.5, como pide §3.
- **D-52 · Destino interno.** `SelectiveObservedProperty` es público y el estado del destino, interno. `Target` va como miembro interno: entra en la igualdad y no abre API.
- **D-53 · Reparación de varios racks.** `PV/ProjectVariableMutationPreflight.cs:709` enseña «?» donde CD-84 enseñaba 0. No miente, pero la misma corrección cabe en una línea, dentro
  de §14. Va en WP-0 si el Coordinador quiere.
- **D-54 · El «no cabe» de la parrilla.** El campo literal del ancho comprueba a mano si cabe (`UV/RackCadSafetyPanel.cs:793-802`). Un campo vinculable no pasa por ahí. No afecta a
  las tres filas, que no tienen reglas cruzadas, pero una futura fila real del ancho de la parrilla sí pediría código: U-01 ya la excluye («sin reglas cruzadas nuevas»). La fila
  sintética solo prueba el camino.
- **D-55 · Selección que no dibuja.** `Draws` descarta al reemplazar una selección sin cantidad, lado ni postes. Si estuviera vinculada se trataría como quitada en la ventana, y
  la recomposición falla cerrada al abrir. No encontré en el panel un gesto que la produzca.
- **D-56 · `LinkableFields`** (`UV/SelectiveEditorViewModel.cs:666`) solo lo usan pruebas. Ya recorre todas las filas: no se toca.

### 7.3 Obligaciones fijadas, una a una

| Obligación | Dónde queda |
|---|---|
| Final igual al guardado no reescribe | §3.4-4; S-07 |
| Quitar es una operación, con el vínculo dentro | §3.5-3; P-L03-39; S-05, S-06, S-09 |
| La pregunta nombra el vínculo; «Descartar» lo recupera | §3.6-4; `TheQuestionOfRemoving…`, `DiscardBrings…` |
| Reponer da valores por defecto, sin vínculo | §3.5-3; `PuttingItBack…` |
| Dinámico y Push Back, literales | miembro por defecto del anfitrión; P-L03-32; S-14 |
| El clásico no cambia de archivos | §2.1; guarda G-9 |
| El segundo commit toca solo el catálogo | §2.3; `git diff --stat` en la evidencia |
| CD-L03-85 antes que nada | WP-0, primer commit |
| CD-L03-84 con prueba | WP-0 |
| Regla de I-73 con listas abiertas | §3.6-2; P-L03-35; S-15 |

### 7.4 Respuesta del Coordinador (ronda 16)
- **Aceptadas:** D-39 (el puente se protege; el botón no vuelve), D-40, D-41, D-42 en bloque más CD-L03-109, D-43, D-44, D-45 y D-53. El resto de §7.2, sin objeción.
- **MEASURED por él** en una copia desechable de `4d030d38` con las tres filas puestas sin nada más: en Core caen 10, todas previstas en §4.5; en UI, sin las clases de foco
  real, una, el pin 10. No encontró ningún sitio de `src/` que la parte 2 tenga que tocar además del catálogo.
- **OV-07** sin «Editar seguridad…» y el hito de OV-01, 02, 13, 14 y 15 son del Owner (CD-L03-105, 114). Van juntos en una A-3 antes de **READY-01**. Hasta entonces, OV-07
  rige como está escrito.
- **Arranque:** WP-0 y S, ya; WP-A y WP-B, detrás de S; los pines de WP-C, ya en su rama; el catálogo, con la ola 1 integrada y los casos reales medidos en rojo.
