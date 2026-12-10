# I-74 — Discovery (Lote 01: peralte general de poste formado vinculable en Selectivo)

Base `fb862336d2df84517ab4570c533ee3061a7b523e` (= `origin/main` del reclamo), rama `architecture/ampliacion-sistema-parametrico`, Claim-Id
`f08184d4-20d4-4dba-b62e-c5232a31b4fe`. Etiquetas de LIFECYCLE §4. Rutas relativas a `src/RackCad.*`. Discovery read-only: no hay código ni
pruebas en la rama. Pendiente de la revisión del Coordinador (LIFECYCLE §4) y de la revisión adversarial del Architect (§5).

## 1. Discovery Core

**DC-01 — Comportamiento actual.** MEASURED:
- El peralte general es un literal del rack. La ventana lo edita en «Lo esencial» (`UI/VentanaRackCad/SelectiveEditorViewModel.AllPosts.cs:111-117`)
  con `SetRackPostPeralte`, y en «Avanzado» con `SetPeralteForAllPosts` (`Application/VentanaRackCad/SelectiveDraftEditor.AllPosts.cs:121-155`).
  Ambas rechazan `!(v > 0)` e infinito y deshacen la escritura si un medio frente que cabía deja de caber (`KeepingTheSplits`, :158-176).
- En un rack estructural el campo es de solo lectura («Lo da el poste seleccionado», `...AllPosts.cs:112-114`). `SetPeralteForAllPosts` rechaza
  cambiarlo (:127-128). `SetRackPostPeralte` no lo comprueba.
- La ventana no ofrece «=Variable». Una holgura vinculada abre con su efectivo y es de solo lectura (`SelectiveDraftEditor.cs:137-140, 273-292`;
  `SelectiveEditorViewModel.cs:2845-2851`). Es la «decisión 12» de la construcción de la ventana (I-64, `construido.md:421`).
- Solo el editor clásico crea vínculos: `RACKEDITAR` aplica un `SelectiveBindingIntent` (`Plugin/RackSelectivoCommands.cs:104-110`). La página
  Variables cambia definiciones, pero no vincula racks.

**DC-02 — Dueños y gobierno.** MEASURED. Los PropertyIds viven en `ProjectPropertyIds` y el catálogo cerrado en `SelectiveLinkedProperties`
(`Application/ProjectVariables/SelectiveLinkedProperties.cs:150-215`); hay dos descriptores con accesores mecánicos (I-48 G4A/G4B, ADR-0034).
El efectivo lo da un único resolvedor, `SelectiveEffectiveDesignResolver.ResolveWith`, que escribe por descriptor después de `ToDomain()`
(:124-176). El dominio del consumidor es global, `value > 0` (`BindingInspection.cs:493`), y el contrato raíz Length es `> 0` (ADR-0043 D2).
La herencia vive en `SelectiveGeometryResolver.Resolve`: `PostPeraltes[i] > 0` o el general (:110-116). La autoridad estructural es
`RackHeaderPosts.Select`, que busca por id y, si no lo encuentra, **por ancho = peralte** (`Application/Catalogs/RackHeaderPosts.cs:26-40`); los
canales por poste salen de `SelectiveCabeceraAuthority.StructuralPostAt` (:43-48). Hay un solo tipo de cabecera por rack (`RequireOneHeaderType`,
`StructuralSystemSchema.CheckOneType`), así que en un rack formado el peralte nunca elige perfil.

**DC-03 — Persistencia.** MEASURED. `SelectivePalletDesignDocument.PostPeralte` (:63), `PostPeraltes` (:107, `<= 0` hereda), `PropertyValues`
(mapa genérico token → fuente) y `ExtensionData`. Un vínculo promueve la línea de esquema de forma pegajosa
(`SelectiveDesignSchema.ResolveWriteVersion(…, true)`, `LinkedPropertyReconciler.cs:205-208`) y no baja la línea estructural 3.0 (ADR-0054).
`WithDesign` conserva `PropertyValues` y `ExtensionData`, pero **solo conserva el literal congelado de `VerticalClearance`**
(`SelectivePalletDesignDocument.cs:363-380`). Un build anterior que lea el token nuevo falla cerrado: `UnknownPropertyId` en el resolvedor (:150-157).
No hace falta schema ni DTO nuevos (INFERENCE fuerte: el mapa ya es por token).

**DC-04 — Camino entrada → dibujo.** MEASURED. Apertura: `RackDoorRules.AnswerForSelectiveOpen` → `SelectiveEditorOpen.Resolve`, que recorre el
catálogo y da un estado por propiedad (`SelectiveEditorOpen.cs:200-235`) → `SelectiveDraftEditor.LoadFrom` (:829-866). Escritura: `SnapshotForWrite`
→ `SelectiveDoorWrite` → `PlanSelectiveApply` (`RackCadRackDoor.cs:313-368`) → `LinkedPropertyReconciler.Reconcile` → redibujo. Propagación:
`ProjectVariableMutationPreflight.ChangeDefinition` (:180-276), que solo resuelve el efectivo → `ProjectVariableMutationExecutor`
(`Plugin/ProjectVariableMutationExecutor.cs:144-300`), que resuelve la geometría y redibuja todas las vistas en una transacción. Ese ejecutor lo usan
RACKVARIABLES, la página Variables de la ventana, RACKEDITAR y Actualizar todo.

**DC-05 — Lectores y escritores.** MEASURED con `grep` sobre `src/`; el inventario completo está en el cuerpo del commit.
- Lectores del efectivo: geometría, cotas, vistas, conexiones y BOM leen `SelectiveRackSystem.PostPeralte/PostPeraltes` del sistema resuelto
  (`SelectivePostGeometry.PostPeralteAt`, `SelectiveFrontalBuilder`, `SelectivePlantaBuilder`, `SelectiveTopePlan`, `SelectiveDepthLayout`). Ninguno
  vuelve a resolver.
- Lectores del authored sin resolvedor:
  - `RackOutputVerdict.EvaluateStructural` (`ComputedParameters/RackOutputVerdict.cs:148-168`) solo en la línea estructural. Es una puerta de
    salida, no cantidades. INFERENCE: con la política estructural de D-04 no ve un peralte vinculado.
  - La apertura de un diseño de biblioteca en la ventana (`RackCadWindowViewModel.Drafts.cs:210`). La exportación a biblioteca materializa el
    efectivo y quita vínculos (`SelectiveLibraryExport.cs:36-91`).
- Escritores del general en la ventana: los dos de arriba, la recomposición estructural (`SelectiveDraftEditor.cs:877-883, 1003-1008`) y el cambio
  de construcción o perfil (`SelectiveEditorViewModel.cs:2412-2424`). El clásico escribe por su casilla.
- Código específico por propiedad fuera del catálogo:
  - `WithDesign` (arriba) y `SelectiveEditorOpen.BoundName` (solo la holgura vertical del clásico).
  - Los tratamientos de Clearance/Tolerance de `SelectiveDraftEditor` (:152-153, 846-854, 1155-1185) y de `SelectiveEditorViewModel` (:651-652).
  - Etiquetas: `RackCadRackDoor.cs:381-390` y `VariablesPageViewModel.cs:1157-1160` («Otra propiedad»).
  - Opciones: `LinkedPropertyOptions.ForProperty(VerticalClearance, …)` en la apertura (`RackCadRackDoor.cs:290`), que no se transportan.
  - `HasLinkedHolgura` (`RackCadWindowViewModel.Drafts.cs:282-283`).
- Hueco declarado: no se midió `RackCad.Plugin/RackSelectivoCommands` más allá de la apertura y el vínculo.

**DC-06 — Pruebas.**
- Existentes: `LinkedPropertyReconcilerTests`, `MultiPropertyRealProofTests`, `PalletToleranceRealProofTests`, `LinkedPropertyKernelTests`,
  `LinkedPropertyFoundationTests`, `SelectiveEditorOpenTests`, `Workspace/SelectivePeralteForAllPostsTests`, `Workspace/SelectiveRackDoorTests`,
  `Workspace/UpdateAllRunTests`, `Workspace/SelectiveDoorInsertionTests`, `G10VariablesContractTests` y `ProjectVariablesConformanceTests`.
- Dos fijan el catálogo en 2: `LinkedPropertyFoundationTests.cs:150` y `G10LegacyEditorCharacterizationTests.cs:96-102`,
  `LEGACY_EDITOR_STILL_SERVES_THE_TWO_PRODUCTIVE_LINKED_PROPERTIES`, del gate G10-Legacy de I-49, que corre en Habitual.
- Huecos: no hay prueba de medio frente en la propagación, de vínculo en rack estructural ni de propiedad vinculada que un editor no declara.

**DC-07 — Intersecciones.** MEASURED con el Git local ([evidencia](../automation/evidence/I-74-evidence.md) §2).
- Largueros (`architecture/workspace-persistente-rackcad-t6-lg`) toca `RackCadWindowViewModel.cs`, `RackCadWindowView.xaml`,
  `RackCadRackDoorPort.cs`, `RackDesignValidation.cs` y `SelectiveEditorOpenTests.cs`.
- I-69 no tiene código en su punta. Su contrato abarca el catálogo de largueros (`BeamId`/`BeamPeralte`).
- I-52, I-62 e I-66 no tienen intersección de producto.

**DC-08 — Fundaciones.** MEASURED en la base:
- I-47 (ADR-0034): authored/efectivo y resolvedor único.
- I-48: catálogo cerrado, descriptor mecánico y reconciliador por estado final.
- I-49 (ADR-0043): expresiones, causas raíz, dominio y preflight de cierre.
- ADR-0049: `Rack.*` no entra en propiedades de diseño. Sin cambio.
- I-64/ADR-0052: la ventana es la soportada; el clásico es legacy, sin funciones ni arreglos.
- I-72 (ADR-0053/0054): construcción estructural por catálogo, línea 3.0 pegajosa.
- Coinciden fuente, símbolos y pruebas, salvo EXP-01 (§2).

**DC-09 — Materialidad.** §3.

## 2. Expansiones

| EXP | Resultado |
|---|---|
| EXP-01 | **Positiva**. (a) ADR-0043 D2: «el dominio del consumidor lo declara el descriptor como dato»; el código usa `> 0` global (`BindingInspection.cs:493`). Para el lote coincide con la regla literal (`> 0`, finito), así que se propone **clase B**; necesita confirmación del Coordinador y del Architect. (b) El pin G10-Legacy (DC-06) dice que el clásico sirve todas las propiedades productivas; el lote lo contradice. Es **clase A** mientras el Freeze no lo resuelva: D-01 |
| EXP-02 | **Positiva**. Dos autoridades candidatas para el peralte estructural: el perfil y un vínculo. Se resuelve con D-04 |
| EXP-03 | Negativa: persistencia y fallback legacy localizados (DC-03) |
| EXP-04 | **Positiva**. `SelectiveDoorWrite`/`SelectiveDesignRead` los consumen el Plugin y la UI; el catálogo lo consume el clásico (D-01, D-03) |
| EXP-05 | **Positiva**. Sin prueba para medio frente en propagación, vínculo estructural y propiedad no declarada (DC-06) |
| EXP-06 | **Positiva**. Fallos silenciosos: un medio frente que deja de caber en la propagación se dibuja entero (DG-10); en el clásico, una edición del peralte vinculado se ignora y el literal congelado se pierde (D-01) |
| EXP-07 | Negativa sobre la autoridad: Largueros solo toca archivos de la ventana, no el mecanismo vinculable. Coordinación de archivos en D-03 |
| EXP-08 | **Positiva** (INFERENCE, sin medir): la holgura horizontal vinculada cambia el largo de los frentes y podría romper hoy un medio frente en silencio por la misma vía. Se registra; no se arregla sin decisión (D-05) |
| EXP-09 | M-06 UNKNOWN: depende de dónde viva la regla «solo formado» de D-04 |

## 3. Materialidad y arquetipo

| M | Estado | Evidencia |
|---|---|---|
| M-01 | Activado | El general gana una fuente que lo gobierna; riesgo de segunda autoridad frente al perfil estructural (D-04) |
| M-02 | Activado | Token persistido nuevo y literal congelado de un campo nuevo; `WithDesign` hoy congela solo la holgura vertical |
| M-03 | Activado | La ventana pasa a editar vínculos (supera la decisión 12) y cambia lo que hace el clásico con un rack vinculado (D-01) |
| M-04 | Activado | Fallos nuevos y visibles: medio frente en propagación, estructural con vínculo, propiedad no declarada |
| M-05 | Activado | Contratos de puerta (`SelectiveDoorWrite`, `SelectiveDesignRead`) y semántica de `PlanSelectiveApply` |
| M-06 | UNKNOWN → EXP-09 | Una entrada de catálogo consume el punto de extensión de I-48. Una aplicabilidad por construcción declarada en el descriptor lo cambia |
| M-07 | No | Sin registro, kernel ni mecanismo transversal nuevo; reusa `LinkedPropertyEditSession` |
| M-08 | Activado | Contradice el pin G10-Legacy de I-49 y la decisión 12 de I-64; además EXP-01(a) |

**Arquetipo propuesto: FOUNDATION EVOLUTION** (confirma el preliminar). No es NEW ARCHITECTURE: M-07 no se activa y M-01/M-02 modifican, no
crean. Tampoco es EXTENSION. Exige una revisión adversarial del Architect antes del Freeze (LIFECYCLE §5).

## 4. Corrección de la delimitación del Coordinador

Se confirman: el objetivo, la propiedad única, el token candidato `selective.postPeralte` (VariableType.Length, `> 0`), los no-objetivos y que
geometría, conexiones, vistas y BOM no se tocan (consumen el sistema resuelto).

Se corrige:
1. **La allowlist no basta.** Hacen falta archivos fuera de ella, dos de ellos compartidos con Largueros (§5).
2. **F-04 no se cumple con la autoridad de la edición literal.** `KeepingTheSplits` vive en el borrador. La propagación necesita la misma
   comprobación (`SelectiveSegmentFit`) en el camino del ejecutor, todo o nada.
3. **F-06 choca con la frontera de escritura.** `PlanSelectiveApply` trata cualquier estado final distinto del dibujo como «cambió en el dibujo»;
   un vínculo editado en la ventana siempre se rechazaría (D-03).
4. **F-05 es obligatoria, no opcional.** En estructural un vínculo cambiaría el perfil por una longitud (condición de STOP del mandato).
5. **El clásico y la clase A.** Sin tocar sus archivos, añadir la propiedad al catálogo compartido cambia lo que hace el clásico con un rack
   vinculado (D-01).

## 5. Superficie de escritura propuesta e intersecciones

- Allowlist del Coordinador:
  - `ProjectPropertyIds.cs` y `SelectiveLinkedProperties.cs`: token y descriptor.
  - `SelectiveEffectiveDesignResolver.cs`: estructural con vínculo, fallo cerrado.
  - `SelectiveDraftEditor.cs` y `SelectiveDraftEditor.AllPosts.cs`: estado vinculado del general; los literales y «Aplicar a todos» se rechazan
    mientras gobierna una fuente.
  - `RackCadRackDoor.cs`: estado de apertura en la escritura, opciones en la lectura y etiqueta.
  - `SelectiveEditorViewModel.cs`: el campo.
- Fuera de ella y sin intersección (piden autorización):
  - `SelectiveEditorViewModel.AllPosts.cs` (`RackPeralteEssential`) y `SelectiveEditorView.xaml` (plantilla del editor vinculado).
  - `RackCadWindowViewModel.Drafts.cs` (opciones al abrir) y `RackCadWindowViewModel.UpdateAll.cs:524` (estado de apertura).
  - `VariablesPageViewModel.cs` (etiqueta), `SelectivePalletDesignDocument.cs` (`WithDesign` genérico por descriptor) y `LinkedPropertyReconciler.cs`
    (propiedad vinculada no declarada).
  - `Plugin/ProjectVariableMutationExecutor.cs` y una guarda pura nueva en Application (medios frentes en propagación).
  - `SelectiveDoorInsertion.cs` si D-08 lo pide.
- **Intersección con Largueros** (presentada antes de modificar, según el mandato §8): `RackCadWindowViewModel.cs:577`, donde se construye
  `SelectiveDoorWrite`, y opcionalmente `RackCadRackDoorPort.cs:109-117` y `RackCadRackDoorPort.UpdateAll.cs` (copia defensiva). La alternativa
  B de D-03 los evita a cambio de otra superficie.
- Pruebas: Core focales nuevas y las dos que fijan el catálogo en 2 (solo con D-01 resuelta), y UI focales de la ventana en Habitual.
- Fuera: CSV, catálogos, `RackSelectiveWindow*`, comandos y builders.

## 6. Contrato preparado para el Freeze (sobre F-01..F-10)

Invariantes, cada uno con su prueba conductual (RED esperado con la corrección retirada):
- **I-01**: una sola entrada nueva en el catálogo cerrado; sin reflexión ni registro dinámico. P-02, P-18, conformidad.
- **I-02**: el general efectivo lo da solo el resolvedor; el literal authored no se reescribe al evaluar, ni en un editor que no declara la
  propiedad (D-01). P-02..P-05, P-20, P-21.
- **I-03**: los postes heredados siguen al efectivo, los propios no cambian y las placas con peralte propio y las cabeceras personalizadas
  conservan su autoridad; una variable nunca ejecuta `SetPeralteForAllPosts`. P-07, P-08.
- **I-04**: un efectivo `<= 0`, no finito, ausente, con ciclo, de tipo incompatible o con dependencia fallida no resuelve y no escribe nada.
  P-13.
- **I-05**: un medio frente que cabía y deja de caber por el efectivo rechaza la operación entera: edición en la ventana, cambio de variable,
  Actualizar y Actualizar todo. P-14, P-23.
- **I-06**: en estructural el peralte lo da el perfil; no se admite el vínculo, el cambio a estructural con vínculo se rechaza ofreciendo
  desvincular, y un rack estructural vinculado falla cerrado. P-15, P-16, P-24.
- **I-07**: la ventana distingue literal, referencia y fórmula; Enter confirma, Escape cancela y nada escribe el DWG antes de Actualizar.
  P-11.
- **I-08**: la escritura compara el dibujo con el estado de apertura, no con el final; un cambio concurrente se rechaza entero. P-17, P-22.
- **I-09**: geometría, conexiones, vistas y BOM salen del mismo sistema resuelto; ningún builder evalúa. P-09.
- **I-10**: guardar, reabrir y duplicar conservan el token, la fuente y el literal congelado; la biblioteca exporta el efectivo sin vínculo;
  los documentos anteriores no cambian; el esquema solo se promueve de forma pegajosa. P-10, P-18, P-20.
- **I-11**: Clearance y Tolerance se comportan igual que antes en la ventana y en el clásico. P-19.

Pruebas nuevas además de P-01..P-20:
- P-21: propiedad vinculada que el editor no declara.
- P-22: `PlanSelectiveApply` con estado de apertura.
- P-23: guarda de medios frentes en la propagación, todo o nada.
- P-24: rack estructural con vínculo, fallo cerrado.

OV-01..OV-05 se mantienen. OV-04 aplica la política de D-04. En OV-05, el borrador cuyo efectivo cambió se rechaza y pide reabrir (D-07).

## 7. Decisiones pendientes (para el Coordinador; Owner donde se indica)

- **D-01 (clase A, Owner/Coordinador)**: qué hace el clásico con un peralte vinculado. Hoy (`RackSelectiveWindow.xaml.cs:464`) declara solo dos
  estados. El reconciliador, vía `WithDesign`, reescribe el literal congelado con la casilla del clásico y conserva el vínculo: la edición se
  ignora en silencio.
  - **(a) Recomendada.** Regla compartida en Application, sin tocar archivos del clásico: una propiedad vinculada no declarada conserva literal
    y vínculo, y la escritura se rechaza si su valor editado difiere del efectivo. Retira el pin G10-Legacy mediante el Freeze.
  - (b) `RACKEDITAR` no abre racks con un vínculo que el clásico no muestra.
  - (c) STOP.
- **D-02 (Owner si la decisión 12 fue suya; origen UNKNOWN)**: superar la decisión 12 solo para este campo.
- **D-03 (Coordinador)**: aceptar un vínculo editado en la ventana.
  - **(a) Recomendada.** Estado de apertura en `SelectiveDraftSnapshot`/`SelectiveDoorWrite` y comparación dibujo↔apertura; toca
    `RackCadWindowViewModel.cs` (Largueros).
  - (b) Acción explícita «Vincular/Desvincular» que ejecuta `SelectiveBindingIntent` por un comando nuevo; escribe fuera de Actualizar,
    contra F-08 tal como está redactada.
- **D-04 (Coordinador + Architect)**: dónde vive «solo formado», en el resolvedor o como dato del descriptor (EXP-09/M-06). La política F-05
  propuesta pasa a obligatoria.
- **D-05 (Coordinador)**: alcance de la guarda de propagación: solo `selective.postPeralte` (mínimo) o también la holgura horizontal (EXP-08;
  cambia el comportamiento de documentos existentes).
- **D-06 (Coordinador + Architect)**: EXP-01(a) como clase B.
- **D-07 (Coordinador)**: con borradores abiertos se mantiene «rechazar y reabrir»; sin refresco automático.
- **D-08 (Coordinador)**: igual que A2-01, un rack nuevo no nace vinculado; se vincula una vez en el dibujo.
- **D-09 (Coordinador)**: identificador de la unidad y rama de los lotes siguientes.

Corte menor posible si D-01 o D-03 no se aprueban: no hay lote útil sin el editor de la ventana, porque la ventana es la única superficie
soportada que podría crear el vínculo. El corte mínimo sería registrar la propiedad con D-01(a), D-04 y D-05, sin edición en la ventana. Así
no la vincula nadie, salvo el clásico, que no debe ganar funciones (ADR-0052). Se desaconseja.

## 8. Caracterización sin implementar y huecos para lotes posteriores

- **Peralte de larguero**:
  - Selectivo: por celda (`SelectiveCell.BeamPeralte` + `BeamId`, ámbito fondo × frente × nivel, `SelectivePalletDesign.cs:752-764`). Valores
    discretos del catálogo del larguero; un vínculo Length elegiría pieza por longitud, igual que el riesgo de D-04. Choca con I-69, que da de
    alta largueros con sus peraltes (`BeamId`/`BeamPeralte` = identidad), así que conviene secuenciarlo después de I-69.
  - Push Back: `HighEndBeamPeraltes` nulable por frente y nivel, más un general legacy.
  - Dinámico: no medido.
- **Otros sistemas**: el mecanismo vinculable está tipado para `SelectivePalletDesignDocument`/`SelectivePalletDesign`. Dinámico (su
  `PostPeralte` está en `DynamicRackSystemDocument`), Push Back y el resto necesitarían otra familia de descriptor y de resolvedor (M-06/M-07
  probables), que es Discovery de sus unidades.
- La matriz preliminar 10 × 7 del Coordinador no está entre las entradas de esta sesión: solo se cerraron los UNKNOWN que condicionan este lote.
