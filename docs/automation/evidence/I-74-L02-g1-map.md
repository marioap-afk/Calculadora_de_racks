# I-74-L02 G1 — Mapa ejecutable de obligaciones de prueba (Proposal V3 §13, paso 1)

## 1. Cabecera

- **Base del mapa:** HEAD `78ab53b9` de la rama `architecture/ampliacion-sistema-parametrico-l02` (worktree `D:/i74-l02`; Freeze
  `7e138a66`). Rutas, nombres y líneas medidos ahí con `git show` / `git archive`, **no** sobre el árbol de trabajo, que durante la medición
  tenía cambios sin confirmar de otra sesión (ver §5 D-19).
- **Autoridad:** Proposal V3 congelada (`docs/initiatives/I-74-L02-proposal-v3.md`): §§4-8 conducta, §12 invariantes L-01..L-08, §13
  obligaciones P-L02-01..22 y P-L02-15b con sus «Pines que cambian», §14 allowlist. Si una fila contradice la V3, manda la V3. Los nombres
  orientativos de la V3 se usan tal cual: `SelectiveLinkedPropertyDescriptor.Domain` (`Positive` / `NonNegative`),
  `LinkedPropertyDomains.Accepts(dominio, valor)`, `SelectiveLinkedPropertyLabels`, `SelectiveDesignRead.LinkedOptions`
  (`PropertyId` → `LinkedPropertyOptionsResult`, sustituye `PostPeralteOptions`), `SelectiveDraftEditor.AdmitLinked`, `SetLinkedSource`,
  `ValueOf`, `PutValue`, `SelectiveSplitFitGuard.Inputs` y `LinkableFields` del ViewModel del Selectivo.
- **Leyenda de tipo** (V3 §13 → V5 §12):
  - **C**: conductual. Mide su RED en **S**: la rama con las APIs nuevas como esqueleto y el comportamiento de la base (los tres
    descriptores declaran `Positive`, `Inputs` = {peralte}, las holguras de la ventana siguen siendo campos literales, `PendingFieldError`
    no ve los ítems, `LinkedOptions` solo con la entrada del peralte, textos de hoy).
  - **C\***: conductual. Mide su RED retirando la corrección sobre la implementación terminada (sabotaje; protocolo en WP-X).
  - **K**: caracterización. Verde y sin RED.
- **Reglas del RED** (comunes):
  - Falla por aserción, no por compilación ni por la excepción de un stub, y por la razón que vigila.
  - Una fila marcada **(control)** puede estar verde en el RED.
  - El RED de una identificación lo da al menos uno de sus métodos que no sea control.
  - Una fila de ventana que localiza un ítem de holgura lo hace con un ayudante que **afirma** su tipo
    (`Assert.IsType<SelectiveLinkedFieldItem>` con mensaje), nunca con un cast: en S el ítem no existe y la fila debe caer por aserción.
- **Convenciones:**
  - Clases Core en `namespace RackCad.Tests`; UI en `RackCad.UI.Tests`. Filtro `FullyQualifiedName~Clase` o `~Clase.Metodo`.
  - Los nombres siguen la convención de la clase existente o, si es nueva, la de su vecina; se indica cuál.
  - «Theory» = `[Theory]` con los casos indicados; el resto, `[Fact]`. «×2» = un caso por holgura (`tolerance` / `palletTolerance` y
    `clearance` / `verticalClearance`), que es como se cumple «por las dos holguras» (V3 §13).
  - Las pruebas de ventana mostrada usan la colección de foco real de `RealFocusWindowCollection`
    (`tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkWindowTests.cs:29`), sin paralelismo.
  - Ayudantes nuevos de la UI en `SelectiveWindowFixtures.cs` (WP-E): `HolguraItem(editor, key)` (análogo a `PeralteItem`, por clave),
    `LiteralHolgura(editor, key)` y un registro con variables de las holguras. No son filas.
- **Clases nuevas y sus vecinas de estilo:**

  | Clase nueva | Ruta | Estilo de nombres (vecina) | WP |
  |---|---|---|---|
  | `LinkedPropertyDomainTests` | `tests/RackCad.Tests/LinkedPropertyDomainTests.cs` | MAYÚSCULAS en español (`LinkedPropertyKernelTests`) | WP-A |
  | `BindingInspectionDomainTests` | `tests/RackCad.Tests/BindingInspectionDomainTests.cs` | PascalCase en español (`LinkedPropertyFoundationTests`, sección `InspectBinding`, :280-380) | WP-A |
  | `LinkedPropertyExpressionAuthoringTests` | `tests/RackCad.Tests/LinkedPropertyExpressionAuthoringTests.cs` | MAYÚSCULAS en español (`LinkedPropertyEditSessionTests`). La autoría es `internal`: la alcanza `InternalsVisibleTo RackCad.Tests` (`RackCad.Application.csproj:11`) | WP-A |
  | `LinkedPropertyTablesCensusTests` | `tests/RackCad.Tests/LinkedPropertyTablesCensusTests.cs` | MAYÚSCULAS en español (`LinkedPropertyKernelTests`) | WP-A |
  | `SelectiveLinkedHolguraDraftTests` | `tests/RackCad.Tests/Workspace/SelectiveLinkedHolguraDraftTests.cs` | inglés PascalCase, namespace de archivo (`SelectiveLinkedPeralteDraftTests`) | WP-D |
  | `SelectiveHolguraLinkTests` | `tests/RackCad.UI.Tests/Workspace/SelectiveHolguraLinkTests.cs` | inglés PascalCase (`SelectivePostPeralteLinkTests`) | WP-E |
  | `SelectiveHolguraLinkWindowTests` | `tests/RackCad.UI.Tests/Workspace/SelectiveHolguraLinkWindowTests.cs` | inglés PascalCase (`SelectivePostPeralteLinkWindowTests`); colección de foco real | WP-E |
  | `SelectiveClassicLinkedHolguraTests` | `tests/RackCad.UI.Tests/SelectiveClassicLinkedHolguraTests.cs` | inglés PascalCase (`SelectiveClassicLinkedPeralteTests`). Sin `Trait Legacy`: protege persistencia y reconciliación, como su vecina | WP-E |

## 2. Tablas por WP

Columnas: P · tipo · proyecto · archivo (ruta; nueva / existente) · método (nombre exacto) · qué afirma.
Para una prueba existente que se modifica: «modifica», con el nombre actual y archivo:línea, y el nombre nuevo si cambia. Solo se renombra
un método cuyo nombre afirma lo contrario de la conducta nueva. Las filas «existente, sin cambio» son pines que la obligación exige verdes;
nadie edita su archivo por ellas.

### WP-A — dominio, autoría, sesión, etiquetas, `RegistryCommit` y guarda

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-L02-01 | C | Core | `tests/RackCad.Tests/LinkedPropertyDomainTests.cs` (nueva) | `EL_PERALTE_DECLARA_POSITIVE_Y_LAS_DOS_HOLGURAS_NONNEGATIVE` | Los tres descriptores de `SelectiveLinkedProperties.All`, y solo ellos: `selective.postPeralte` → `Positive`; `selective.palletTolerance` y `selective.verticalClearance` → `NonNegative` (el dominio de su literal en la ventana) |
| P-L02-01 | C | Core | ídem | `ACCEPTS_DECIDE_CERO_MENOS_CERO_NEGATIVO_NAN_E_INFINITOS_SEGUN_EL_DOMINIO` (Theory: 2 dominios × {0, -0, -1, NaN, +∞, -∞, 0.5}) | `Positive`: solo 0.5. `NonNegative`: 0, -0 y 0.5. NaN y ±∞ nunca |
| P-L02-02 | C | Core | `tests/RackCad.Tests/BindingInspectionDomainTests.cs` (nueva) | `UnaHolguraCuyaFormulaDaCeroEsSanaConEfectivoCero` (Theory ×2) | `=X-3` con X = 3 → `Healthy`, efectivo 0 (`LinkedPropertyInspection.InspectBinding`, sitio `BindingInspection.cs:441`) |
| P-L02-02 | C | Core | ídem | `UnaHolguraVinculadaAUnaVariableHistoricaQueValeCeroEsSana` (Theory ×2) | `=X` con X histórica = 0 → `Healthy`, efectivo 0 (sitio `:324`) |
| P-L02-02 | C (control) | Core | ídem | `UnaHolguraVinculadaAUnaVariableHistoricaNegativaEsRepairableDomain` (Theory ×2) | X = -1 → `RepairableDomain` |
| P-L02-02 | C (control) | Core | ídem | `ElPeralteVinculadoAUnValorCeroONegativoEsRepairableDomain` (Theory: `=X` con X = 0; `=X` con X = -1; `=X-3` con X = 3) | `RepairableDomain` en los tres |
| P-L02-02 | C (control) | Core | ídem | `ElPeralteConXMasTresYXCeroEsSanoPorqueXEsSoloUnOperando` | `=X+3` con X = 0 → `Healthy`, efectivo 3 |
| P-L02-03 | C | Core | `tests/RackCad.Tests/LinkedPropertyExpressionAuthoringTests.cs` (nueva) | `LA_AUTORIA_POR_CONTEXTO_EVALUA_CON_EL_DOMINIO_DEL_DESCRIPTOR` (Theory: holgura `=X-3`, X = 3 ×2; holgura `=X`, X = 0; holgura `=X`, X = -1; peralte `=X`, X = 0; peralte `=X-3`, X = 3; peralte `=X+3`, X = 0) | Contexto de `LinkedPropertyOptions.ForProperty(p, registro).AuthoringContext`: holgura con 0 → éxito, valor 0; holgura -1 → `Domain`; peralte 0 → `Domain`; peralte `=X+3` → éxito, 3 (`Run`, sitio `:153-158`) |
| P-L02-03 | C | Core | ídem | `LA_AUTORIA_POR_OPCIONES_EVALUA_CON_EL_MISMO_DOMINIO` (Theory: los mismos casos) | Lo mismo, construida con `ForProperty(p, registro).Options` |
| P-L02-03 | C | Core | ídem | `IGUAL_CERO_ES_UN_LITERAL_CERO_ADMITIDO_EN_UNA_HOLGURA_Y_RECHAZADO_EN_EL_PERALTE` (Theory: las tres propiedades) | `Run("=0")`: holgura → éxito con forma literal y valor 0; peralte → `Domain` |
| P-L02-03 | C | Core | ídem | `TRYEVALUATE_APLICA_EL_DOMINIO_DEL_DESCRIPTOR` (Theory: holgura 0 ×2, holgura -1, peralte 0) | `TryEvaluate` (sitio `:175`): holgura 0 → true, 0; -1 → false; peralte 0 → false |
| P-L02-03 | C (control) | Core | ídem | `SIN_ACREDITACION_LA_AUTORIA_SIGUE_EXIGIENDO_MAYOR_QUE_CERO` | Opciones del constructor público de 4 argumentos (sin acreditación): `=0` → `Domain`; `=X-3` con X = 3 → `Domain` (V3 §11, I-07) |
| P-L02-04 | C | Core | `tests/RackCad.Tests/LinkedPropertyEditSessionTests.cs` (existente) | `TRYSELECT_DE_UNA_REFERENCIA_FUERA_DEL_DOMINIO_SE_RECHAZA_CON_MOTIVO_Y_NO_CAMBIA_NADA` (Theory: holgura X = -1 ×2; peralte X = 0; peralte X = -1) | Sesión con opciones acreditadas: `TrySelect` → false, error no vacío; comprometido, borrador y literal congelado iguales |
| P-L02-04 | C (control) | Core | ídem | `TRYSELECT_DE_UNA_VARIABLE_QUE_VALE_CERO_SE_ADMITE_EN_UNA_HOLGURA` (Theory ×2) | true; la referencia queda comprometida y su efectivo es 0 |
| P-L02-04 | C | Core | ídem | `TRYGETEFFECTIVEVALUE_DE_UNA_REFERENCIA_COMPROMETIDA_FUERA_DEL_DOMINIO_ES_FALSE` (Theory: holgura -1 ×2; peralte 0) | `TryGetEffectiveValue` → false (hoy true; sitio `:260-286`) |
| P-L02-04 | C (control) | Core | ídem | `TRYGETEFFECTIVEVALUE_DENTRO_DEL_DOMINIO_DA_EL_VALOR` (Theory: holgura 0 ×2; peralte 3) | true y el valor |
| P-L02-04 | C (control) | Core | ídem | `LA_LISTA_DE_OPCIONES_NO_SE_FILTRA_POR_EL_DOMINIO` (Theory: las tres propiedades) | `ForProperty(p, {X = 0, Y = -1, Z = 4})` ofrece las tres variables |
| P-L02-04 | C (control) | Core | ídem | `UNA_SESION_SIN_ACREDITACION_NO_APLICA_NINGUN_DOMINIO` | Opciones de 4 argumentos: `TrySelect` de -1 → true y `TryGetEffectiveValue` → true, -1, como hoy |
| P-L02-05 | K | Core | `tests/RackCad.Tests/ProjectVariableMutationPreflightTests.cs` (existente) | `Create_DE_LONGITUD_CERO_SIGUE_FALLANDO_POR_DOMINIO` (Theory: 0, -0) | `Create(…, Length, Literal(v))` → `Failed` «El valor resultante de la nueva variable tiene que ser mayor que cero.», código `Domain` (`ProjectVariableMutationPreflight.cs:87`) |
| P-L02-14 | C\* | Core | `tests/RackCad.Tests/RegistryCommitAccreditationTests.cs` (existente; modifica :432-448) | actual `UN_CAMBIO_QUE_SOLO_MUEVE_LA_TOLERANCIA_NO_DISPARA_LA_GUARDA` (:432) → `UN_CAMBIO_QUE_SOLO_MUEVE_LA_TOLERANCIA_DISPARA_LA_GUARDA` | `Blocked`; el error empieza por «El rack …», contiene «con la holgura horizontal que le daría» y «porque el largo del larguero depende de la holgura horizontal»; `Changed` nulo; `RegistryWrites` 0 |
| P-L02-14 | C\* | Core | ídem | `UN_RACK_SOLO_CON_LA_ENTRADA_DE_LA_TOLERANCIA_ESTA_EN_AMBITO_Y_SE_BLOQUEA` | Rack con `(ToleranceToken, Y)` y sin peralte; bajar Y rompe F1 → `Blocked` con `PropagationRefusal`; cero escrituras |
| P-L02-14 | C\* (control) | Core | ídem | `UN_RACK_SOLO_CON_LA_HOLGURA_VERTICAL_QUEDA_FUERA_DE_AMBITO` | Rack con `(ClearanceToken, H)`; cambiar H con catálogo nulo → no `MissingCatalogText`; `Ready` |
| P-L02-14 | C\* | Core | ídem | `REPARAR_LA_TOLERANCIA_ROTA_Y_CAMBIAR_X_SE_MIDE_CONTRA_A0_Y_EL_RECORDATORIO_NOMBRA_SU_HOLGURA_HORIZONTAL` | Entrada de la tolerancia rota (`Missing`) y peralte en X; reparar y cambiar X rompe → `Blocked`; termina en « Reparar el rack deja gobernar el valor congelado de su holgura horizontal.» |
| P-L02-14 | C\* | Core | ídem | `UN_PLAN_DE_SOLO_RACK_QUE_VINCULA_LA_TOLERANCIA_A_UNA_VARIABLE_QUE_ROMPE_EL_ENCAJE_SE_BLOQUEA` | `ProjectVariableMutationPreflight.Link` (`RegistryMutation.None`) de la tolerancia a Y que rompe F1 → `RequiresReread`; `Blocked` con `PropagationRefusal`; cero escrituras |
| P-L02-14 | C\* (control) | Core | ídem | `EL_MISMO_PLAN_DE_SOLO_RACK_CON_UNA_VARIABLE_QUE_CABE_PASA` | Con Y que cabe → no bloquea |
| P-L02-14 | C\* | Core | ídem | `UN_CAMBIO_QUE_MUEVE_EL_PERALTE_Y_LA_TOLERANCIA_A_LA_VEZ_NOMBRA_LOS_DOS` | X gobierna peralte y tolerancia; el cambio rompe → contiene «con el peralte del poste y la holgura horizontal que le daría» y las dos causas |
| P-L02-14 | C\* | Core | ídem | `UN_CATALOGO_NULO_O_VACIO_CON_UN_RACK_SOLO_DE_TOLERANCIA_SIN_CAMBIO_EFECTIVO_BLOQUEA_SIN_ESCRITURAS` (Theory: nulo, vacío) | Plan cuyo `RackMutation` lleva la entrada de la tolerancia y no cambia su efectivo → `Blocked` con `SelectiveSplitFitGuard.MissingCatalogText`; `Changed` nulo; `RegistryWrites` 0. El `Aborted` del ejecutor: §5 D-16 |
| P-L02-14 | C\* | Core | `tests/RackCad.Tests/MultiPropertyRealProofTests.cs` (existente; modifica :1121-1137) | actual `MOVER_SOLO_LA_TOLERANCIA_CON_EL_PERALTE_VINCULADO_A_OTRA_VARIABLE_NO_DISPARA_LA_GUARDA` (:1121) → `MOVER_SOLO_LA_TOLERANCIA_CON_EL_PERALTE_VINCULADO_A_OTRA_VARIABLE_DISPARA_LA_GUARDA` | `commit.IsBlocked`; contiene «con la holgura horizontal que le daría»; `Changed` nulo |
| P-L02-14 | C\* | Core | `tests/RackCad.Tests/Workspace/ProjectVariablesBatchTests.cs` (existente) | `AReplacementThatMovesTheToleranceAndLeavesASplitThatFittedWithNoRoomIsRefusedWholeNamingTheHorizontalHolgura` | Lote de la página sobre un rack solo con la entrada de la tolerancia → `Blocked`; nombra rack, F1 y «la holgura horizontal»; ni variables ni vistas |
| P-L02-14 | K | Core | `RegistryCommitAccreditationTests.cs` (existente, sin cambio) | `EL_EXECUTOR_NO_APLICA_LA_MUTACION_SOBRE_EL_DOCUMENTO_CRUDO_DEL_RE_READ` (:215) | El ejecutor llama `Prepare` con el catálogo y comprueba `commit.IsBlocked` |
| P-L02-14 | K | Core | ídem (existente, sin cambio) | `VINCULAR_DESDE_EL_CLASICO_SOBRE_UNA_HOLGURA_ROTA_CON_EL_PERALTE_EN_AMBITO_PASA` (:576) | Para la holgura vertical sigue pasando (V3 §11) |
| P-L02-15b | C | Core | `RegistryCommitAccreditationTests.cs` (existente; modifica :529) | `REPARAR_Y_CAMBIAR_X_EN_EL_MISMO_LOTE_SE_MIDE_CONTRA_A0_Y_ROMPER_ES_PropagationRefusal` (:522), sin renombre | Holgura vertical rota + peralte en X: termina en « Reparar el rack deja gobernar el valor congelado de su holgura vertical.» (hoy «de su peralte.») |
| P-L02-15b | C | Core | ídem | `REPARAR_LAS_DOS_HOLGURAS_ROTAS_Y_CAMBIAR_X_NOMBRA_LAS_DOS_FUENTES_RETIRADAS` | Las dos holguras rotas + peralte en X: termina en «… de su holgura vertical y su holgura horizontal.» |
| P-L02-15b | C | Core | `tests/RackCad.Tests/Workspace/ProjectVariablesBatchTests.cs` (existente; modifica :344) | `RepairingAndChangingXInTheSameBatchIsMeasuredAgainstTheFrozenLiteralsAndTheSameRepairAlonePasses` (:325), sin renombre | Lo mismo por el lote: «… de su holgura vertical.» |
| P-L02-15 | K | Core | `RegistryCommitAccreditationTests.cs` (existente, sin cambio) | `UN_CAMBIO_QUE_DEJA_SIN_CABER_UN_MEDIO_FRENTE_QUE_CABIA_BLOQUEA_CON_PropagationRefusal` (:405; :410-412) | Solo el peralte: textos de hoy, sin recordatorio |
| P-L02-15 | K | Core | ídem (existente, sin cambio) | `UNA_RECUPERACION_QUE_DEJA_SIN_CABER_UN_MEDIO_FRENTE_QUE_CABIA_CON_A0_ES_PropagationRefusal` (:565; :571-572) | Fuente retirada = peralte: «… de su peralte.» |
| P-L02-15 | K | Core | `MultiPropertyRealProofTests.cs` (existente, sin cambio) | `UN_PLAN_N_A_1_CON_EL_PERALTE_EN_AMBITO_TAMPOCO_ESQUIVA_LA_GUARDA_DEL_COMMIT` (:1093; :1113) | Sigue bloqueando (solo afirma `StartsWith`/`Contains`) |
| P-L02-15 | K | Core | `ProjectVariablesBatchTests.cs` (existente, sin cambio) | `AReplacementThatLeavesASplitThatFittedWithNoRoomIsRefusedWholeNamingTheRackAndTheFront` (:304; :321) | Ídem por el lote |
| P-L02-15 | K | Core/UI | archivos de WP-D (6) y de WP-E (3) (existentes, sin cambio) | los 9 métodos de §3.4 que no son de WP-A | Textos de la guarda del borrador, R3 y `StaleDraftText` con solo el peralte; sus dueños no los editan |
| P-L02-18 | K | Core | `tests/RackCad.Tests/LinkedPropertyTablesCensusTests.cs` (nueva) | `LAS_ETIQUETAS_CUBREN_EXACTAMENTE_EL_CATALOGO` | Claves de `SelectiveLinkedPropertyLabels` = `SelectiveLinkedProperties.All` |
| P-L02-18 | K | Core | ídem | `VALUEOF_Y_PUTVALUE_CUBREN_EL_CATALOGO_Y_SOLO_TOCAN_SU_PROPIEDAD` | Para cada descriptor: `PutValue` y luego `ValueOf` dan el valor; las otras dos no cambian; `ValueOf` = `descriptor.ReadEffective` |
| P-L02-18 | C | Core | ídem | `INPUTS_ESTA_EN_EL_CATALOGO_Y_ES_EL_PERALTE_Y_LA_TOLERANCIA` | `SelectiveSplitFitGuard.Inputs` ⊂ catálogo y = {`postPeralte`, `palletTolerance`} (en S, {peralte}) |
| P-L02-19 | C | Core | ídem | `LA_TABLA_DA_TITULO_ARTICULO_Y_POSESIVO_Y_EL_ORDEN_DE_ENUMERACION` | «Holgura vertical» / «la holgura vertical» / «su holgura vertical»; «Holgura horizontal» / «la holgura horizontal» / «su holgura horizontal»; «Peralte del poste» / «el peralte del poste» / «su peralte»; orden vertical, horizontal, peralte |
| P-L02-19 | C | Core | `tests/RackCad.Tests/LinkedPropertyReconcilerTests.cs` (existente) | `UNA_PROPIEDAD_NO_DECLARADA_SE_NOMBRA_CON_LA_TABLA_UNICA` (Theory: tolerancia; holgura vertical (control); peralte (control)) | `CheckUndeclared`: «La holgura horizontal tiene en el dibujo un vínculo que este editor no gestiona, …» (hoy «La tolerancia horizontal», `LinkedPropertyReconciler.cs:278-282`); «La holgura vertical …»; «El peralte del poste …» |
| P-L02-22 | K | Core | `tests/RackCad.Tests/ProjectVariableMutationExecutorTests.cs` (existente, sin cambio) | `LA_RELECTURA_LA_DECIDE_RequiresReread` (:354) | Guarda V5 P-23j |
| P-L02-22 | K | Core | ídem | `EL_ORDEN_ES_PREPARE_CON_CATALOGO_BLOQUEO_ABORTO_REGISTRO_VISTAS_Y_COMMIT` (:369) | Guarda V5 P-23j (y el `Aborted` de P-L02-14) |
| P-L02-22 | K | Core | ídem | `EL_EJECUTOR_SIGUE_SIN_REPLANIFICAR_NI_RESOLVER_NI_ACREDITAR_AUTORIDADES` (:389) | Guarda V5 P-23j |

### WP-D — borrador y puerta de la ventana

`UpdateAllRunTests.cs` es de WP-D (P-L02-13); la fila de P-L02-14 que vive en ese archivo es de WP-D aunque el producto que mide
(`RegistryCommit`) sea de WP-A (§5 D-09). `SelectiveDraftEditorGapTests.cs` está en el proyecto UI pero es de WP-D (P-L02-21; §5 D-08).

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-L02-08 | C | Core | `tests/RackCad.Tests/Workspace/SelectiveLinkedHolguraDraftTests.cs` (nueva) | `ALiteralOfAHolguraCommittedInTheDraftReachesTheDocument` (Theory ×2) | `SetLinkedSource(p, Literal(2.5), 2.5)` → diseño 2.5 y estado final literal 2.5 en `SnapshotForWrite` |
| P-L02-08 | C | Core | ídem | `AReferenceOrAFormulaOfAHolguraCommittedInTheDraftKeepsItsSourceAndDrawsItsEffective` (Theory: ×2 × {referencia, fórmula}) | Fuente, literal congelado y nombre mostrado en el estado; el diseño y el sistema llevan el efectivo |
| P-L02-08 | C | Core | `tests/RackCad.Tests/Workspace/SelectiveRackDoorTests.cs` (existente) | `AWriteThatLinksAHolguraIsPlannedOnTheRackReadAgainAndTheSavedDocumentCarriesItsSource` (Theory ×2) | `PlanSelectiveApply` → `CanWrite`; `Saved` lleva la entrada de la holgura con su fuente |
| P-L02-08 | C | Core | ídem | `AfterAConfirmedUpdateASecondEditOfTheSourceOfAHolguraHasNoFalseConflict` (Theory ×2) | Como `AfterAConfirmedUpdateASecondEditWithAnExpressionHasNoFalseConflict` (:631) con la holgura: observación de la confirmación → la segunda escritura pasa R0..R3 |
| P-L02-11 | C | Core | `SelectiveLinkedHolguraDraftTests.cs` (nueva) | `AdmitLinkedRefusesAValueOutOfTheDomainOfTheDescriptorWithItsText` (Theory: tolerancia -1; holgura vertical -1; peralte 0) | «Holgura horizontal: debe ser un número mayor o igual que cero.»; «Holgura vertical: …»; peralte: `InvalidAllPostsPeralteText`; nada cambia |
| P-L02-11 | C | Core | ídem | `AdmitLinkedAdmitsZeroInEitherHolguraAndRefusesItInThePeralte` (Theory: las tres propiedades) | 0 admitido en las holguras; rechazado en el peralte |
| P-L02-11 | C | Core | ídem | `AdmitLinkedRefusesAToleranceThatLeavesAMedioFrenteThatFittedWithNoRoomAndNothingChanges` | Rechazo que nombra F1 y contiene «porque el largo del larguero depende de la holgura horizontal»; diseño, sistema y estados intactos |
| P-L02-11 | C | Core | ídem | `AdmitLinkedRefusesTheSameToleranceInAStructuralRack` | Ídem con `HeaderConstruction = StructuralBolted` |
| P-L02-11 | C (control) | Core | ídem | `AdmitLinkedAdmitsAVerticalClearanceWithoutTheGuard` (Theory: 0, 12) | Sin guarda para la holgura vertical (no está en `Inputs`) |
| P-L02-11 | C (control) | Core | ídem | `AdmitPostPeralteAnswersAsAdmitLinkedOfThePeralteWithItsTextsOfToday` | Misma respuesta por las dos vías; textos del Lote 01 |
| P-L02-12 | C | Core | ídem | `SetLinkedSourceIsAtomicForEachHolguraAndARefusalChangesNeitherSourceLiteralDesignNorSystem` (Theory ×2) | Como `SetPostPeralteSourceIsAtomic…` (`SelectiveLinkedPeralteDraftTests.cs:348`) para cada holgura |
| P-L02-12 | C | Core | ídem | `SetLinkedSourceOfOnePropertyLeavesTheStatesAndValuesOfTheOtherTwoAsTheyWere` (Theory: las tres, con las otras dos vinculadas) | Las otras dos propiedades no cambian de estado, literal ni valor |
| P-L02-12 | C | Core | ídem | `SetLinkedSourceChangesTheDisplayedNameOfAHolguraTogetherWithItsSource` (Theory ×2) | El nombre mostrado cambia con la fuente, o nada cambia |
| P-L02-13 | C\* | Core | `SelectiveRackDoorTests.cs` (existente) | `R3RefusesAWriteWhoseLinkedToleranceLeavesAMedioFrenteThatFittedWithNoRoomAndNamesIt` | Dibujo literal; F1 cabe con 2 y no con 1.5; X = 1.5; borrador vinculado a X → `CanWrite` falso, motivo con F1 |
| P-L02-13 | C\* (control) | Core | ídem | `R3DoesNotCountAMedioFrenteThatDidNotFitBeforeTheToleranceMoved` | Defecto previo → escribe |
| P-L02-13 | C\* (control) | Core | ídem | `R3WritesWhenTheVariableOfTheToleranceStillLetsEveryMedioFrenteFit` | X = 2 → escribe |
| P-L02-13 | C\* | Core | ídem | `R3RefusesWithANullOrEmptyCatalogWhenTheToleranceTriggersIt` (Theory: nulo, vacío) | Rechaza |
| P-L02-13 | C\* (control) | Core | ídem | `R3WritesWhenOnlyTheVerticalClearanceMoves` | Solo la holgura vertical se mueve, sin catálogo → escribe |
| P-L02-13 | K | Core | ídem | `R3RefusesANewTramoThatDoesNotFitBecauseItCountsAsNotSplitBefore` | Tramo nuevo que no cabe → rechaza (`Broken`, sin cambio) |
| P-L02-13 | C\* | Core | ídem | `R3MeasuresAToleranceUnlinkedAndThenEditedAsALiteralThatBreaksAMedioFrente` | Vinculada en la apertura, final literal que rompe → pertinente por la apertura → rechaza |
| P-L02-13 | C\* (control) | Core | ídem | `R3IsNotEvaluatedForAToleranceLiteralAtTheOpeningInTheDrawingAndInTheFinal` | Literal en las tres, sin catálogo → escribe |
| P-L02-13 | C\* | Core | ídem | `R3RefusesAStaleDraftNamingWhatChanged` (Theory: solo tolerancia; peralte y tolerancia) | «El borrador no coincide con lo que se dibujaría con la holgura horizontal vigente. No se escribió nada.»; «… con el peralte del poste y la holgura horizontal vigentes. …» (plantilla de V3 §6) |
| P-L02-13 | C\* | Core | `tests/RackCad.Tests/Workspace/SelectiveDoorInsertionTests.cs` (existente) | `InsertView_R3RefusesALinkedToleranceThatLeavesAMedioFrenteThatFittedWithNoRoom` | Insertar vista: mismo rechazo |
| P-L02-13 | C\* | Core | `tests/RackCad.Tests/Workspace/UpdateAllRunTests.cs` (existente) | `TheRefusalOfR3OfASelectivoComesFromItsPlanInEachPhaseAndTheSetWritesNothing` (Theory: comprobación previa, aplicación) | Doble nuevo del host cuyo `Preflight` y `Apply` del Selectivo llaman `RackDoorRules.PlanSelectiveApply(…, catalog)` (no `Refuse`/`Fail` del arnés, :108-133); en cada fase el rechazo de R3 rechaza el conjunto: cero commits, el Selectivo con el motivo de F1 y el resto «No aplicado» |
| P-L02-14 | C\* | Core | `UpdateAllRunTests.cs` (existente) | `AVariablesStepThatTheGuardOfTheToleranceBlocksFailsAndLeavesEveryOtherItemNotApplied` | El `Apply` de «Variables» responde con `RegistryCommit.Prepare` real sobre un rack solo de tolerancia: `Failed` con su texto; el resto «No aplicado»; commit 0 |
| P-L02-13 | K | Core | `SelectiveRackDoorTests.cs` (existente, sin cambio) | `EveryCallerOfPlanSelectiveApplyPassesTheCatalogAndCallsTheHalfOnlyIfThePlanCanWrite` (:920) | Llamadores de Actualizar y Actualizar todo pasan el catálogo |
| P-L02-13 | K | Core | `SelectiveDoorInsertionTests.cs` (existente, sin cambio) | `InsertarVistaPassesTheCatalogToItsPlanAndCallsTheHalfOnlyIfThePlanCanWrite` (:513) | Insertar vista pasa el catálogo |
| P-L02-18 | C | Core | `tests/RackCad.Tests/Workspace/SelectiveWriteConfirmationTests.cs` (existente; modifica :146-150) | `ALinkedConfirmationIsTheAnswerForSelectiveOpenOfWhatWasPersistedMemberByMember` (:128), sin renombre | Compara `LinkedOptions` (claves = catálogo; por entrada `IsUsable`, `Error`, `(VariableId, Name, LiteralValue)` y dominio) en lugar de `PostPeralteOptions` |
| P-L02-18 | C | Core | ídem | `TheReadOfASelectivoOfTheDrawingCarriesLinkedOptionsWithTheThreePropertiesOfTheCatalog` | `AnswerForSelectiveOpen` y `ConfirmSelectiveWrite`: tres entradas, cada una la de `ForProperty(p, registro)` |
| P-L02-19 | C | Core | `SelectiveRackDoorTests.cs` (existente; modifica :234, :243) | `ARefusalNamesBothHolgurasWhenBothChanged` (:226), sin renombre | «Los vínculos de la holgura vertical y de la holgura horizontal …»; «Los valores de lo que gobierna la holgura vertical y la holgura horizontal …» |
| P-L02-19 | C | Core | ídem | `ARefusalOfTheHorizontalHolguraAloneCallsItLaHolguraHorizontal` (Theory: R1, R2) | «El vínculo de la holgura horizontal cambió en el dibujo …»; «El valor de lo que gobierna la holgura horizontal cambió …» |
| P-L02-21 | K | UI | `tests/RackCad.UI.Tests/Workspace/SelectiveDraftEditorGapTests.cs` (existente, sin cambio) | `ALinkedToleranceIsReadOnlyAndItsBindingIsKeptWhileALiteralOneIsWrittenAsItIsNow` (:523; pin :537) | «Tolerancia horizontal: La gobierna una variable de proyecto…» |
| P-L02-21 | K | UI | ídem | `ALinkedVerticalClearanceThatDivergesFailsClosedWithItsTextOfToday` | `Recompose` falso; «Holgura vertical: La gobierna una variable de proyecto…» |
| P-L02-21 | K | UI | ídem | `AHolguraLoadedWithAnInvalidLiteralIsRefusedWithTheTextOfToday` (Theory: tolerancia -1; holgura vertical -1; NaN) | `LoadFrom` falso; «Tolerancia horizontal inválida.» / «Holgura vertical inválida.» (`CheckHolgura`, `SelectiveDraftEditor.cs:1225-1241`) |
| P-L02-22 | K | Core | `UpdateAllRunTests.cs` (existente, sin cambio) | `TheSelectivoCaseOfUpdateAllConfirmsInsideTheTransactionAfterReReadingWithTheRegisterOfVariables` (:699) | Guarda V5 P-34g (y las de fuente de :699-713, AR-L02-16) |
| P-L02-22 | K | Core | `SelectiveRackDoorTests.cs` (existente, sin cambio) | `TheSelectivoApplyAdapterConfirmsAfterTheHalfThePropertiesAndTheReReadWithoutSerializingOrReconciling` (:884) | Guarda V5 P-34g |
| P-L02-22 | K | Core | `SelectiveDoorInsertionTests.cs` (existente, sin cambio) | `TheSelectivoInsertAdapterConfirmsAfterTheReReadAndUsesTheMeasuredRedraw` (:458) | Guarda V5 P-34g |
| P-L02-22 | K | Core | ídem | `TheNewSelectivoAdapterConfirmsTheInsertionAfterTheReReadOfTheDispatch` (:493) | Guarda V5 P-34g |

### WP-E — UI

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-L02-06 | C | UI | `tests/RackCad.UI.Tests/Workspace/SelectiveHolguraLinkTests.cs` (nueva) | `ZeroIsAdmittedInTheItemOfEachHolguraAndRefusedInThePeralteWithItsTextOfToday` (Theory: las tres) | «0» + Enter: holgura → documento 0; peralte → rechazo con `InvalidAllPostsPeralteText`, texto vivo |
| P-L02-06 | C | UI | ídem | `ANegativeValueIsRefusedInTheItemOfEachHolguraWithTheTextOfItsDomain` (Theory ×2) | «Holgura horizontal: debe ser un número mayor o igual que cero.» / «Holgura vertical: …»; nada cambia |
| P-L02-06 | C | UI | ídem | `AFormulaOutOfTheDomainSaysItWithTheTitleOfTheField` (Theory: ×2; peralte (control)) | «La fórmula no da una holgura horizontal válida: debe ser un número mayor o igual que cero.» / «… una holgura vertical válida: …»; peralte: el texto de hoy (`SelectiveLinkedFieldItem.cs:318`) |
| P-L02-06 | C (control) | UI | ídem | `ZeroInTheLiteralFieldOfANewRackIsAdmittedForEachHolgura` (Theory ×2) | Campo de respaldo: `>= 0` como hoy |
| P-L02-07 | C | UI | ídem | `TheItemOfAHolguraTakesAPointAndSaysToUseTheDecimalPointBeforeAComma` (Theory ×2) | «2.5» admitido; «2,5» → ««2,5» no es un número válido: usa punto decimal.» |
| P-L02-07 | K | UI | ídem | `TheLiteralFieldOfANewRackKeepsReadingTheNumberAsToday` (Theory ×2) | El campo de respaldo da lo mismo que `UiSupport.TryNum` |
| P-L02-08 | C | UI | ídem | `EnterCommitsALiteralAReferenceOrAFormulaInAHolguraAndTheFieldShowsSourceExpressionAndEffective` (Theory: ×2 × {«2.5», «=A», «=A * 1»}) | Literal 2.5 + Enter → documento 2.5; referencia y fórmula con fuente, expresión y efectivo |
| P-L02-08 | C | UI | ídem | `AChangeOfSourceOfAHolguraWithTheSameEffectiveIsModified` (Theory ×2) | Literal 3 → `=A` (A = 3): misma geometría y «Modificado» |
| P-L02-08 | C | UI | ídem | `UnlinkingAHolguraMaterializesItsFullEffective` (Theory ×2) | Desvincular → literal con el efectivo completo |
| P-L02-08 | C | UI | ídem | `AfterAConfirmedUpdateEachHolguraTakesTheOptionsOfTheConfirmationAndASecondEditHasNoFalseConflict` (Theory ×2) | Con `Confirmed`: `Reset(estado, opciones)` (variable renombrada con su nombre nuevo) y segunda edición sin conflicto; sin `Confirmed`, conserva sus opciones |
| P-L02-08 | C | UI | ídem | `SavingAndReopeningKeepTheSourceOfEachHolgura` (Theory ×2) | Lo persistido, releído, abre con la misma fuente y el mismo efectivo |
| P-L02-08 | C | UI | `tests/RackCad.UI.Tests/Workspace/SelectiveHolguraLinkWindowTests.cs` (nueva) | `EnterAndTabInTheFieldOfAHolguraCommitAsTheViewModelDoes` (Theory ×2) | Ventana mostrada: Enter y Tab comprometen como el ViewModel |
| P-L02-09 | C | UI | ídem | `LiveTextInAHolguraIsModifiedAndBlocksUpdateInsertViewAndTheHeaderChangeWithItsTitle` (Theory ×2) | «Modificado»; Actualizar, Insertar vista y el cambio de cabecera bloqueados con «Holgura horizontal: » / «Holgura vertical: » + el error de `TryStage` |
| P-L02-09 | C | UI | ídem | `WithBothHolgurasPendingTheTextNamesTheFirstInTheOrderOfTheWindow` | Con las dos (y el peralte) pendientes, nombra la holgura horizontal |
| P-L02-09 | C | UI | ídem | `EscapeInTheFieldOfAHolguraRestoresTheCommittedText` (Theory ×2) | Escape restaura sin preguntar |
| P-L02-09 | C | UI | ídem | `EscapeAfterRetypingTheCommittedTextOfAHolguraClearsThePendingAndModified` (Theory ×2) | Reteclear lo comprometido y Escape → sin pendiente ni «Modificado» |
| P-L02-09 | C | UI | ídem | `DescartarWithLiveTextInAHolguraGoesBackToWhatWasCommitted` (Theory ×2) | Descartar vuelve a lo comprometido |
| P-L02-09 | C | UI | ídem | `ClosingWithLiveTextInAHolguraAsks` (Theory ×2) | El cierre pregunta |
| P-L02-09 | C | UI | `tests/RackCad.UI.Tests/Workspace/RackCadUpdateAllTests.cs` (existente) | `UpdateAllNamesTheDraftWithLiveTextOfAHolguraAndSendsNothingForAnyDraft` (Theory ×2) | Como :943 con la holgura: `CanUpdateAll` falso, texto «Holgura …: …», nada enviado (§5 D-15) |
| P-L02-10 | C | UI | `tests/RackCad.UI.Tests/Workspace/RackCadUtilitiesTests.cs` (existente) | `GuardarWithATextStillPendingInALinkableFieldIsRefusedAndSavesNothing` (Theory: {tolerance, clearance, peralte} × {«=A», «2,5»}, tecleado y con pérdida de foco) | «No se puede guardar en la biblioteca: «<Título>» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.»; sin archivo; la línea sigue (RED del peralte: hoy guarda) |
| P-L02-10 | C | UI | ídem | `ReemplazarWithATextStillPendingInALinkableFieldIsRefusedAndReplacesNothing` (Theory: los mismos) | Mismo texto; el archivo de la biblioteca no cambia |
| P-L02-10 | C | UI | `tests/RackCad.UI.Tests/Workspace/SelectiveRestorePanelTests.cs` (existente) | `ATextStillPendingInALinkableFieldStopsTheRestoreAndTheEditorNamesIt` (Theory: los mismos) | `OpenRestore` y `ConfirmRestore`: «No se puede restaurar el layout: «<Título>» tiene un valor sin confirmar: …»; nada restaurado |
| P-L02-10 | C | UI | `tests/RackCad.UI.Tests/Workspace/SelectiveSafetyTabTests.cs` (existente) | `Edit_safety_does_not_open_with_a_text_still_pending_in_a_linkable_field` (Theory: los mismos) | «No se puede abrir «Editar seguridad…»: «<Título>» tiene un valor sin confirmar: …»; `SafetyEditor` no se llama |
| P-L02-10 | K | UI | `tests/RackCad.UI.Tests/Workspace/RackCadNewDraftsTests.cs` (existente) | `DuplicarWithLiveTextInALinkableFieldCopiesWhatIsCommitted` (Theory: las tres) | La copia nace literal con el efectivo comprometido; el texto vivo no viaja |
| P-L02-16 | K | UI | `tests/RackCad.UI.Tests/SelectiveClassicLinkedHolguraTests.cs` (nueva) | `OpeningAndSavingWithoutTouchingKeepBothLinkedHolgurasAndTheirLiteralsAsInTheBase` | Abrir y «Actualizar» sin tocar: vínculos y literales congelados como en la base |
| P-L02-16 | K | UI | ídem | `AnotherEditOfTheClassicKeepsBothLinksAndDrawsTheirEffectiveAsInTheBase` | Otra propiedad editada: igual que la base |
| P-L02-16 | K | UI | ídem | `InsertarWithBothHolgurasLinkedCarriesThemAsInTheBase` | «Insertar»: igual que la base |
| P-L02-16 | C | UI | ídem | `AFormulaOrAHistoricReferenceThatGivesZeroIsHealthyAndDrawnWithZero` (Theory: ×2 × {fórmula, referencia}) | Antes rota, ahora sana y dibujada con 0 |
| P-L02-16 | C | UI | ídem | `AReferenceToAHistoricNegativeVariableIsRefusedWhenChosenInTheList` (Theory ×2) | Rechazada al elegirla (hoy la acepta y el guardado dice «… inválida.») |
| P-L02-16 | C | UI | ídem | `TheSharedContextAppliesNonNegativeToBothHolguras` | Las dos sesiones (opciones de `ForProperty(VerticalClearance)`) admiten `=X-3` con X = 3 |
| P-L02-16 | K | UI | ídem | `LinkingTheToleranceSoThatAMedioFrenteNoLongerFitsIsWrittenAsItsLiteral` | X-L02-1: se escribe, como su literal |
| P-L02-16 | K | UI | ídem | `WithoutAProjectionOfVariablesTheClassicAdmitsALiteralZeroRefusesEqualsZeroAndStagesAsToday` (Theory ×2) | Ventana sin `SetProjectVariables`: literal 0 admitido; `=0` rechazado; `TryStage` → `Ready`; `ApplyStaged` como hoy |
| P-L02-16 | K | Core | `tests/RackCad.Tests/G10LegacyEditorCharacterizationTests.cs` (existente; §5 D-18) | `LEGACY_SESSION_WITHOUT_ACCREDITATION_ADMITS_LITERAL_ZERO_REFUSES_EQUALS_ZERO_AND_STAGES_AS_TODAY` | Sesión con opciones de 4 argumentos: lo mismo a nivel de sesión |
| P-L02-16 | K | Core | ídem | `THE_THREE_CLASSIC_ENTRIES_WITHOUT_PROJECTION_BUILD_THE_SAME_EDITOR_WITHOUT_OPTIONS` | Guarda de fuente: `RackSelectivoCommands.cs:39` y `EditorModules.cs:39, 46` construyen `new RackSelectiveWindow(` sin `SetProjectVariables`; RACKEDITAR (:85-100) la llama con `ForProperty(SelectiveVerticalClearance, …)` |
| P-L02-16 | K | Core | ídem | `LEGACY_EDITOR_NAMES_NO_SURFACE_OF_THE_LINKABLE_HOLGURAS` | Los archivos `RackSelectiveWindow*` no contienen `AdmitLinked`, `SetLinkedSource`, `LinkableFields`, `SelectiveLinkedPropertyLabels` ni `LinkedPropertyDomains` (L-05) |
| P-L02-16 | K | Core | ídem (existente, sin cambio) | `LEGACY_EDITOR_GAINS_NO_FUNCTION_AND_DECLARES_ONLY_THE_TWO_HOLGURAS` (:114) | Sigue verde (su lista de :136 sigue prohibiendo `PostPeralteOptions`) |
| P-L02-17 | C | UI | `SelectiveHolguraLinkWindowTests.cs` (nueva) | `AClickOnAReferenceOfTheListOfAHolguraCommitsItWithoutException` (Theory ×2) | Ventana mostrada, lista abierta, mouse-up: sin excepción (I-73) |
| P-L02-17 | C | UI | ídem | `AReferenceOfTheToleranceChosenWithTheMouseThatLeavesAMedioFrenteWithNoRoomIsRefusedWithoutException` | Rechazo de la guarda sin excepción; el control levanta `Refused` |
| P-L02-18 | C | UI | `SelectiveHolguraLinkTests.cs` (nueva) | `LinkableFieldsCoverTheCatalogWithTheTitleOfTheTableOfLabels` | `LinkableFields` ↔ catálogo; cada título = el de `SelectiveLinkedPropertyLabels`; un rack del dibujo tiene tres `SelectiveLinkedFieldItem` (`tolerance`, `clearance`, `peralte`) (§5 D-11) |
| P-L02-19 | C | UI | `tests/RackCad.UI.Tests/Workspace/RackCadVariablesPageTests.cs` (existente) | `ALinkOfThePeralteOrOfTheHorizontalHolguraIsNamedWithTheTitleOfTheTableInEveryPlaceOfThePage` (Theory: peralte; holgura horizontal; holgura vertical (control)) | `Consumers` «Selectivo A · <Título>», `UnlinkText` «(<título>)» y `Broken` «<Título>»: «Peralte del poste» (hoy «Otra propiedad»), «Holgura horizontal» (hoy «Tolerancia horizontal») |
| P-L02-20 | C | UI | `RackCadNewDraftsTests.cs` (existente) | `ANewSelectivoOffersTheHolgurasAsALiteralThatSaysItIsLinkedOnceInserted` (Theory ×2) | Campo literal (no `SelectiveLinkedFieldItem`); la pista termina en « Se vincula una vez insertado el rack.» |
| P-L02-20 | C | UI | ídem | `ADuplicateAndATemplateOfTheLibraryOfferTheHolgurasOnlyAsALiteral` (Theory: {duplicado, plantilla} ×2) | Ídem |
| P-L02-20 | K | UI | ídem | `ATemplateWithLinkedHolgurasOpensWithItsLiteralAndTheNoticeOfToday` | Literal y el aviso de hoy (`LinkedHolgurasText`, :1099) |
| P-L02-20 | C | UI | `tests/RackCad.UI.Tests/Workspace/RackCadSelectiveInsertTests.cs` (existente) | `AfterTheFirstInsertionTheHolgurasOfTheSameEditorStayLiteralAndSayToReopen` (Theory ×2) | La pista termina en « Para vincularlo, ciérralo y vuelve a abrirlo.» |

**Pines medidos que cambian sin P propio (adaptación, K)** — dueño WP-E:

| Tipo | Proy. | Archivo | Método | Qué cambia |
|---|---|---|---|---|
| K | UI | `tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkWindowTests.cs` (modifica :142) | `EnterAndTabInTheFieldCommitAsTheViewModelDoes` (:117), sin renombre | `Assert.Single(Descendants<LinkedPropertyEditor>(view))` → el editor cuya `Session` es la del ítem del peralte (§5 D-17) |
| K | UI | ídem (modifica :162) | `AClickOnAReferenceOfTheListCommitsItWithoutException` (:147), sin renombre | Ídem |
| K | UI | ídem (modifica :222) | `AReferenceChosenWithTheMouseThatLeavesAMedioFrenteWithNoRoomIsRefusedWithoutException` (:207), sin renombre | Ídem |
| K | UI | `tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkTests.cs` (modifica :329-330) | `UnlinkingAHealthyLinkKeepsTheFullEffectiveAndABrokenOneIsRefusedToTheRepair` (:311), sin renombre | `read with { PostPeralteOptions = … }` → la entrada del peralte de `LinkedOptions` |

### WP-X — sabotaje de las C\*

Sin métodos propios. Protocolo para medir el RED de las filas C\* sobre la implementación terminada (P-L02-13 y P-L02-14):
- R3: `PlanSelectiveApply` vuelve a disparar solo por el peralte (`Inputs` tratado como {peralte} en R3) → deben caer las filas C\* no
  control de P-L02-13 (WP-D).
- Propagación: `IsInScope`/`RequiresReread` y el paso 5 de `AccreditRacksInScope` vuelven a mirar solo la entrada y el efectivo del peralte
  → deben caer las filas C\* no control de P-L02-14 (WP-A y la de WP-D en `UpdateAllRunTests`).
- Cada sabotaje se revierte antes del siguiente; ninguno se confirma.

## 3. Pines existentes (verificados en `78ab53b9`)

### 3.1 «Pines que cambian» de V3 §13

| Archivo:línea verificado | Método o ayudante | Qué cambia | Dueño |
|---|---|---|---|
| `tests/RackCad.UI.Tests/Workspace/SelectiveWindowFixtures.cs:155-156` (V3 «:156») | ayudante `PeralteItem` | `Assert.Single(editor.Essentials, f => f is SelectiveLinkedFieldItem \|\| f is DynamicFieldItem { Key: "peralte" })` falla con tres ítems; pasa a buscar por la clave `peralte`. 34 usos en 7 archivos | WP-E |
| `…/SelectiveWindowFixtures.cs:159-163` (aserción :161; V3 «:161») | ayudante `LiteralPeralte` | `Assert.Empty(…OfType<SelectiveLinkedFieldItem>())`: sigue verde por lectura (§5 D-02); pasa a la clave por defensa | WP-E |
| `tests/RackCad.Tests/RegistryCommitAccreditationTests.cs:432-448` | `UN_CAMBIO_QUE_SOLO_MUEVE_LA_TOLERANCIA_NO_DISPARA_LA_GUARDA` (:432) | Se invierte y se renombra (§2 WP-A) | WP-A |
| `tests/RackCad.Tests/MultiPropertyRealProofTests.cs:1121-1137` | `MOVER_SOLO_LA_TOLERANCIA_…_NO_DISPARA_LA_GUARDA` (:1121) | Ídem | WP-A |
| `RegistryCommitAccreditationTests.cs:347-348, 368-374` | ayudantes `BrokenClearanceRack` (:347), `RepairAndChangeX` (:368) | Nada (§5 D-01) | WP-A |
| `RegistryCommitAccreditationTests.cs:522-529` (aserción :529) | `REPARAR_Y_CAMBIAR_X_…` (:522) | «… de su peralte.» → «… de su holgura vertical.» | WP-A |
| `tests/RackCad.Tests/Workspace/ProjectVariablesBatchTests.cs:325-344` (aserción :344) | `RepairingAndChangingXInTheSameBatch…` (:325) | Ídem | WP-A |
| `tests/RackCad.Tests/Workspace/SelectiveRackDoorTests.cs:234, :243` | `ARefusalNamesBothHolgurasWhenBothChanged` (:226) | «tolerancia horizontal» → «holgura horizontal» | WP-D |
| `tests/RackCad.Tests/Workspace/SelectiveWriteConfirmationTests.cs:146-150` | `ALinkedConfirmation…MemberByMember` (:128) | `PostPeralteOptions` → `LinkedOptions` | WP-D |
| `SelectiveWindowFixtures.cs:227, :267` | ayudantes `Read` y `Confirmed` | `read with { PostPeralteOptions = null }` → `LinkedOptions = null` | WP-E |
| `tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkTests.cs:329-330` | ver §2 WP-E | `LinkedOptions` | WP-E |

### 3.2 Búsquedas exigidas

- **«tolerancia horizontal» en `tests/` (sin distinguir mayúsculas):** 6 líneas.
  - Cambian: `RackCad.Tests/Workspace/SelectiveRackDoorTests.cs:234` y `:243`.
  - Siguen (rótulo propio del clásico o de `CheckHolgura`): `RackCad.UI.Tests/MultiPropertySessionTests.cs:330`,
    `PalletToleranceEditorTests.cs:294` (`UN_BORRADOR_DE_LA_TOLERANCIA_QUE_CAMBIA_LA_FUENTE_BLOQUEA_LA_FRONTERA`),
    `SelectiveBindingUiTests.cs:278` (`Trait Legacy`) y `Workspace/SelectiveDraftEditorGapTests.cs:537` (P-L02-21).
  - Ningún pin de la etiqueta del reconciliador «La tolerancia horizontal».
- **`PostPeralteOptions`:** producto `RackCadRackDoor.cs:122, 138, 339`, `SelectiveEditorViewModel.cs:779, 781, 1783`; pruebas
  `SelectiveWriteConfirmationTests.cs:146-150`, `SelectivePostPeralteLinkTests.cs:330`, `SelectiveWindowFixtures.cs:227, 267` y
  `G10LegacyEditorCharacterizationTests.cs:136` (lista de superficies prohibidas en el clásico: sigue verde sin tocarla). Ningún
  `new SelectiveDesignRead(` en pruebas.
- **Ítem único o editor único:** además de `SelectiveWindowFixtures.cs:156`, `SelectivePostPeralteLinkWindowTests.cs:105` (ayudante
  `InTheWindow`), `:142`, `:162`, `:222` (§5 D-17). `RackCadSelectiveEditorTests.cs:677` (`Assert.Empty(…LinkedPropertyEditor…)`) usa un
  fixture no vinculable: sigue.

### 3.3 Pines que siguen verdes y condicionan la implementación — dueño WP-E (nadie los edita)

Fixtures con `linkable: false` (`LinkedOptions = null`): la holgura sigue siendo el campo de hoy, de solo lectura si está vinculada.

| Archivo:línea verificado | Método | Qué fija |
|---|---|---|
| `Workspace/RackCadSelectiveEditorTests.cs:330-351` | `ALinkedHolguraShowsItsEffectiveValueReadOnlyWithItsVariableAndWithNoEquals` (:326) | `Field(vm.Essentials, "clearance")` de solo lectura con su pista; `tolerance` escribible |
| `Workspace/RackCadSelectiveEditorTests.cs:677` | `TheViewIsBuiltWithItsThreeTabsWithNoBindingErrorAndPaintsTheMatrix` (:638) | Ningún `LinkedPropertyEditor` |
| `Workspace/RackCadSelectiveFidelityTests.cs:154-155` | `TheEssentialsAreTheGroupsOfTheDraftWithThePeralteOfThePostAndThePostIsInPostAndAnnotations` (:140) | Pistas «A los lados de cada tarima.» / «Sobre cada tarima.» (rack del dibujo no nuevo: `LinkLaterText` vacío); etiquetas del grupo leídas como `DynamicFieldItem` |
| `Workspace/RackCadSelectiveFidelityTests.cs:352-355` | `ReadingCalculatedChangesNothingOfTheDraftAndOnTheRackTabAChangeUndoneIsCleanAgain` (:333) | `Write(Field(…, "tolerance"), …)` |
| `Workspace/SelectiveSplitGuardWindowTests.cs:84` | `ANarrowerPalletOrALessHorizontalHolguraThatLeavesASplitWithNoRoomIsRefusedInTheField` | Campo `tolerance` con `KeepTheSplits` |

### 3.4 Pines de P-L02-15 (solo el peralte; textos de hoy) — nadie los edita

| Archivo:línea verificado | Método | Dueño del archivo |
|---|---|---|
| `RackCad.Tests/RegistryCommitAccreditationTests.cs:410-412` | `UN_CAMBIO_QUE_DEJA_SIN_CABER…` (:405) | WP-A |
| `RackCad.Tests/RegistryCommitAccreditationTests.cs:571-572` | `UNA_RECUPERACION_…_CON_A0_ES_PropagationRefusal` (:565) | WP-A |
| `RackCad.Tests/MultiPropertyRealProofTests.cs:1113` | `UN_PLAN_N_A_1_…` (:1093) | WP-A |
| `RackCad.Tests/Workspace/ProjectVariablesBatchTests.cs:321` | `AReplacementThatLeavesASplit…` (:304) | WP-A |
| `RackCad.Tests/Workspace/SelectiveRackDoorTests.cs:715` | `R3RefusesAWriteWhoseLinkedPeralteLeavesAMedioFrente…` (:705) | WP-D |
| `RackCad.Tests/Workspace/SelectiveRackDoorTests.cs:797` | `R3RefusesWhenTheSystemOfTheWriteIsNotTheOneTheDesignWouldDraw` (:784), `StaleDraftText` | WP-D |
| `RackCad.Tests/Workspace/SelectiveDoorInsertionTests.cs:289` | `InsertView_R3RefusesALinkedPeralte…` (:247) | WP-D |
| `RackCad.Tests/Workspace/SelectivePeralteForAllPostsTests.cs:149, :160` | `APeralteThatAMedioFrenteNoLongerFitsIsRefusedWholeAndNamesTheFront` (:138) | WP-D |
| `RackCad.Tests/Workspace/SelectivePeralteForAllPostsTests.cs:209` | `TheAdmissionOfThePeralteRefusesOneThatLeavesAMedioFrenteWithNoRoomAndChangesNothing` (:196) | WP-D |
| `RackCad.Tests/Workspace/SelectiveLinkedPeralteDraftTests.cs:367` | `SetPostPeralteSourceIsAtomicAndARefusalChangesNeitherSourceLiteralDesignNorSystem` (:348) | WP-D |
| `RackCad.UI.Tests/Workspace/PostPeralteForAllPostsTests.cs:276` | `APeralteThatAMedioFrenteNoLongerFitsIsRefusedInTheRowAndInTheEssentials` (:270) | WP-E |
| `RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkTests.cs:32` (uso :261) | `ALiteralRefusedByTheAdmissionStaysLiveModifiedAndBlocksUpdateInsertViewAndTheHeaderChange` (:250) | WP-E |
| `RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkWindowTests.cs:42` | `ARefusalOfTheAdmissionKeepsTheTextInTheFieldAndTheControlRaisesRefused` (:167) | WP-E |

Los textos genéricos de `KeepTheSplits` («No se aplicó el cambio: …», `SelectiveSplitGuardTests.cs:67, 102, 121`,
`SelectiveSplitGuardWindowTests.cs:19, 144`) no son de esta guarda y no cambian.

### 3.5 Guardas de V5 P-23j y P-34g (P-L02-22) — nadie las edita

`ProjectVariableMutationExecutorTests.cs:354, 369, 389`; `UpdateAllRunTests.cs:699` (región :699-713); `SelectiveRackDoorTests.cs:884`;
`SelectiveDoorInsertionTests.cs:458, 493`. Además, P-46 de V5: `SelectiveRackDoorTests.cs:920` y `SelectiveDoorInsertionTests.cs:513`.

## 4. Verificación del conteo

- **Identificaciones:** 23 (P-L02-01..22 y P-L02-15b). Todas tienen al menos un método:
  - **C puras (12):** P-L02-01, 02, 03, 04, 06, 08, 09, 11, 12, 15b, 17, 19.
  - **C\* (1):** P-L02-14.
  - **Mixtas (6):** P-L02-07 (C ítem / K respaldo), P-L02-10 (C fronteras / K Duplicar), P-L02-13 (C\* / K), P-L02-16 (K / C), P-L02-18
    (K tablas / C `Inputs`, `LinkedOptions`, `LinkableFields`), P-L02-20 (C / K).
  - **K puras (4):** P-L02-05, P-L02-15, P-L02-21, P-L02-22.
- **Métodos del mapa:** 115 filas nuevas o modificadas. De ellas, 10 son métodos existentes que se modifican (WP-A 4: :432, :1121, :529
  y :344; WP-D 2: :128 y :226; WP-E 4 adaptaciones); el resto, 105, son nuevos. Los ayudantes de `SelectiveWindowFixtures.cs` y el doble
  nuevo de `UpdateAllRunTests` no son filas. Una Theory cuenta como un método. Por WP y tipo:

  | WP | Métodos | C | C\* | K |
  |---|---|---|---|---|
  | WP-A | 37 | 24 | 10 | 3 |
  | WP-D | 31 | 17 | 11 | 3 |
  | WP-E | 47 | 32 | 0 | 15 |
  | WP-X | 0 | 0 | 0 | 0 |
  | **Total** | **115** | **73** | **21** | **21** |

  - WP-A: C = 2 (01) + 5 (02) + 5 (03) + 6 (04) + 3 (15b) + 1 (18) + 2 (19); C\* = 10 (14); K = 1 (05) + 2 (18).
  - WP-D: C = 4 (08) + 6 (11) + 3 (12) + 2 (18) + 2 (19); C\* = 10 (13) + 1 (14); K = 1 (13) + 2 (21).
  - WP-E: C = 4 (06) + 1 (07) + 6 (08) + 7 (09) + 4 (10) + 3 (16) + 2 (17) + 1 (18) + 1 (19) + 3 (20); K = 1 (07) + 1 (10) + 8 (16: 5 UI
    y 3 Core) + 1 (20) + 4 (adaptaciones).
  - Los métodos marcados «(control)» están dentro de su tipo.
- **Filas «existente, sin cambio»:** 26 métodos, fuera de la tabla. WP-A remite 18 (P-L02-14 :215 y :576; P-L02-15: los 4 de WP-A y los 9
  de WP-D y WP-E de §3.4; P-L02-22: tres); WP-D, 7 (P-L02-13 :920 y :513; P-L02-21 :523; P-L02-22: cuatro); WP-E, 1 (G10 :114).
- **Cobertura:** cada una de las 23 identificaciones tiene al menos un método nuevo o modificado, salvo P-L02-15 y P-L02-22, que la V3
  cubre con pines existentes («pines de Δ-1», «existentes»).

## 5. Discrepancias con `78ab53b9`

- **D-01. P-L02-15b: `RegistryCommitAccreditationTests.cs:347-348` y `:368-374` son ayudantes, no aserciones.**
  - `:347` es `BrokenClearanceRack` (holgura vertical `Missing` + peralte en X) y `:368` es `RepairAndChangeX`. No cambian.
  - La única aserción que cambia en ese archivo es `:529`, dentro de `REPARAR_Y_CAMBIAR_X_…` (:522). En `ProjectVariablesBatchTests.cs:325-344`
    solo cambia `:344`.
  - `:572` (en `UNA_RECUPERACION_…`, :565, peralte en X roto) sigue «de su peralte.»: la fuente retirada es el peralte (P-L02-15).
- **D-02. `SelectiveWindowFixtures.cs:161` sigue verde por lectura.**
  - Sus usos (`RackCadNewDraftsTests.cs:1147, 1209`; `SelectivePostPeralteLinkTests.cs:348, 360, 370, 385, 391`) son rack nuevo, plantilla,
    duplicado o tras la primera inserción: ninguno tiene ítems vinculables.
  - Se cambia por defensa a la clave `peralte` (la V3 lo lista); no da RED. `:156` sí cae con tres ítems.
- **D-03. Sitios de `PostPeralteOptions` que la V3 no enumera** («los que construyen `SelectiveDesignRead` con `PostPeralteOptions`»):
  `SelectiveWindowFixtures.cs:227, 267` y `SelectivePostPeralteLinkTests.cs:330` (WP-E). `G10LegacyEditorCharacterizationTests.cs:136` nombra
  `PostPeralteOptions` como superficie prohibida en el clásico: sigue verde sin tocarla.
- **D-04. Constructor del descriptor.** La V3 §9 hace de `Domain` un parámetro del constructor. Tres descriptores sintéticos usan hoy el
  de 6 argumentos: `LinkedPropertyFoundationTests.cs:58`, `LinkedPropertyKernelTests.cs:79` y `:89`.
  - Propuesta: conservar una sobrecarga de 6 argumentos con `Positive` por defecto (como hace hoy el árbol de trabajo de S, ver D-19).
  - Si se elige editarlos, son pines que cambian de WP-A y deben añadirse antes del RED.
- **D-05. Constructor público de `LinkedPropertyOption` (4 argumentos).** Lo usan `G10EditorContractTests.cs:92-109, 288-289`,
  `G10LegacyEditorCharacterizationTests.cs:158`, `LinkedPropertyEditSessionTests.cs:39`, `ComputedParametersSymbolsConsumersTests.cs:30-31` y,
  en UI, `G10LegacyEditorControlCharacterizationTests.cs:48` y `LinkedPropertyEditorControlTests.cs:31-32`. V3 §9: «ninguna firma vigente
  cambia». Estas opciones no llevan acreditación: el mapa fija que no aplican dominio en la lectura y exigen `> 0` en la autoría
  (`SIN_ACREDITACION_…`, `UNA_SESION_SIN_ACREDITACION_…`).
- **D-06. No hay clase vigente de la autoría ni de `BindingInspection`.**
  - `LinkedPropertyExpressionAuthoring` es `internal`; solo la nombra `ComputedParametersSymbolsConsumersTests.cs`.
  - La inspección se prueba por `LinkedPropertyInspection.InspectBinding` en `LinkedPropertyFoundationTests.cs:280-380` y
    `G9ConformanceFixTests.cs:177`.
  - El mapa crea `LinkedPropertyExpressionAuthoringTests` y `BindingInspectionDomainTests` (la V3 admite «vigente o nueva»).
- **D-07. `VariablesPageViewModel.PropertyLabel`** (`:1157-1160`) se usa en `:532` (`UnlinkText`, en minúscula), `:649` (`Broken`) y `:1101`
  (`Consumers`). La V3 cita `:1158-1159` y `:649`. La fila de P-L02-19 de WP-E afirma los tres sitios.
- **D-08. `SelectiveDraftEditorGapTests` está en `tests/RackCad.UI.Tests/Workspace/`**, pero P-L02-21 es de WP-D. WP-D edita ese archivo
  del proyecto UI; ningún otro WP lo toca.
- **D-09. `UpdateAllRunTests.cs` lo comparten P-L02-13 y P-L02-14.** Se asigna entero a WP-D. La fila de P-L02-14
  (`AVariablesStepThatTheGuardOfTheToleranceBlocks…`) es de WP-D aunque mida `RegistryCommit` (WP-A).
- **D-10. Líneas de `CheckHolgura`.** Llamadas en `SelectiveDraftEditor.cs:961-962`; método en `:1225-1241`; `LoadFrom` en `:883` (estados
  `:901-910`). La V3 cita `:955-964`, `:1225-1238` y `:894-917`. Sin efecto en el mapa.
- **D-11. `LinkableFields` no es alcanzable desde Core.** Vive en el ViewModel (`RackCad.UI`), y `RackCad.Tests.csproj:23-31` solo referencia
  Domain, Application y herramientas. La parte de `LinkableFields` de P-L02-18 va a `SelectiveHolguraLinkTests` (UI, WP-E), no a
  `LinkedPropertyTablesCensusTests`.
- **D-12. Pines «Tolerancia horizontal» de la UI que no cambian** (rótulos propios del clásico y de `CheckHolgura`): §3.2. Solo cambian
  `SelectiveRackDoorTests.cs:234, 243`.
- **D-13. Censo de `> 0` (V3 §4.4).** En Application, fuera de los sitios de la V3, solo `ProjectVariableMutationPreflight.cs:87` y
  `ProjectVariablesBatch.cs:375, 533`: son el dominio de una **definición** de variable, no de un efectivo vinculado (P-L02-05 lo
  caracteriza en el preflight). Ninguno en el resolvedor, el núcleo ni `RecoveryAssessment`. En la UI, `SelectiveLinkedFieldItem.cs:318`
  (texto de la fórmula, cubierto por P-L02-06) y ver D-14.
- **D-14. Texto de «Rack.…» del ítem.** `SelectiveLinkedFieldItem.cs:301` dice «Las referencias «Rack.…» no se admiten: el peralte del poste
  solo se vincula a variables de proyecto.». Con los ítems de las holguras nombraría el peralte. La V3 §4.1 solo generaliza el texto de la
  fórmula. Propuesta: generalizarlo con la tabla de etiquetas («<el título> solo se vincula …»). Lo decide el Coordinator; sin fila hasta
  entonces.
- **D-15. Clases UI sin nombre o sin rig en la V3.**
  - P-L02-17 («UI») se asigna a `SelectiveHolguraLinkWindowTests`.
  - El caso «Actualizar todo» de P-L02-09 va a `RackCadUpdateAllTests` (WP-E, :943 es su análogo del peralte), porque la clase de ventana
    no tiene el rig de `RackCadWindowViewModel`. `RackCadUpdateAllTests` no está en V3 §13.
- **D-16. El ejecutor no es ejercitable desde Core** (`src/RackCad.Plugin/ProjectVariableMutationExecutor.cs`). El «`Aborted`» y el «cero
  escrituras» de P-L02-14 se cubren con `Prepare` `Blocked`, `Changed` nulo y `RegistryWrites` 0, más la guarda de orden existente
  `EL_ORDEN_ES_PREPARE_CON_CATALOGO_BLOQUEO_ABORTO_REGISTRO_VISTAS_Y_COMMIT` (:369). «Actualizar todo `Failed`/«No aplicado»» se cubre en
  `UpdateAllRunTests` con un doble que responde con `RegistryCommit.Prepare` real.
- **D-17. Pines medidos que la V3 no enumera: editor único en la ventana.** `SelectivePostPeralteLinkWindowTests.cs:105` (ayudante
  `InTheWindow`), `:142`, `:162` y `:222` afirman `Assert.Single(Descendants<LinkedPropertyEditor>(view))`. Con los tres ítems en la pestaña
  Rack habrá tres editores. Por lectura, no ejecutado. Se adaptan en WP-E (§2, adaptaciones K).
- **D-18. P-L02-16 tiene parte Core.** `G10LegacyEditorCharacterizationTests` es Core y P-L02-16 es de WP-E (UI). El mapa se lo asigna a WP-E;
  ningún otro WP lo toca. Alternativa: WP-A (dueño de la sesión). Lo decide el Coordinator.
- **D-19. Árbol de trabajo modificado durante la medición.** `git status` de `D:/i74-l02` mostró cambios sin confirmar de otra sesión (la
  superficie S): `LinkedPropertyAuthoringContext.cs`, `LinkedPropertyOptions.cs`, `SelectiveLinkedProperties.cs`, `RackCadRackDoor.cs`,
  `SelectiveDraftEditor.AllPosts.cs`, `SelectiveSplitFitGuard.cs`, `SelectiveEditorViewModel.cs` y tres archivos de prueba con pines de
  §3.1 (`SelectiveWriteConfirmationTests.cs`, `SelectivePostPeralteLinkTests.cs`, `SelectiveWindowFixtures.cs`), más
  `LinkedPropertyDomains.cs` y `SelectiveLinkedPropertyLabels.cs` sin seguimiento. Este mapa mide `78ab53b9`. Si S confirma esos pines ya
  editados, su RED de pin se pierde y hay que declararlo.
- **D-20. «Pines de Δ-1» (P-L02-15).** La V3 no los enumera. §3.4 los obtiene por búsqueda de los textos de la guarda, de R3 y de
  `StaleDraftText` en `tests/`.
- **D-21. Fixtures no vinculables.** `linkable: false` deja `LinkedOptions = null`. Los pines de §3.3 solo siguen verdes si el ViewModel
  conserva, sin opciones, el campo de hoy (de solo lectura si la holgura está vinculada). La V3 §13 lo afirma; es una restricción para WP-E.
- **D-22. Ámbito por presencia de la tolerancia (V3 §11, «Coherencia»).** Medidos los `RegistryCommit.Prepare` sin catálogo de las pruebas:
  - `G9BehavioralContractSupport.cs:168`: sus racks solo llevan la holgura vertical (`G9ContractTestSupport.cs:67`).
  - `G9ConformanceFixTests.cs:29` lleva tolerancia, pero se bloquea antes por la observación de reparación, que `Prepare` comprueba antes
    de `AccreditRacksInScope`: sigue verde mientras se conserve ese orden.
  - `G9ConformanceFixTests.cs:65`, `ProjectVariablesBatchTests.cs:260, 264` y `G12A1CreateExpressionHotfixTests.cs`: sin racks o solo con
    la vertical. `MultiPropertyRealProofTests.cs:1075` y `G9LegacyMutationCharacterizationTests.cs:98`: sobrecarga de `RegistryMutation`.
  - Ningún pin adicional cae por el ámbito nuevo.
- **Verificado sin discrepancia:**
  - los llamadores de `PlanSelectiveApply` de V3 §6 (`RackCadRackDoorCommands.cs:367, 470`; `RackCadUpdateAllCommands.cs:211, 311`) y
    `PlanNewRack` (`RackCadRackDoorCommands.cs:556`);
  - `RackSelectivoCommands.cs:90-100` (opciones de `ForProperty(SelectiveVerticalClearance)` compartidas por las dos holguras del clásico);
  - `UpdateAllRunTests.cs:108-133` (inyección del arnés) y `:699-713`;
  - `SelectiveRackDoorTests.cs:234-244`; `SelectiveWriteConfirmationTests.cs:128-150`; `SelectiveDraftEditorGapTests.cs:537`;
    `MultiPropertyRealProofTests.cs:1121-1137`; `RegistryCommitAccreditationTests.cs:432-448, 522-529`;
  - las clases de Restaurar (`SelectiveRestorePanelTests`, :359) y de Seguridad (`SelectiveSafetyTabTests`, :531) y `RackCadVariablesPageTests`.

### Riesgos para el RED

- **R-1.** En S las holguras de la ventana son campos literales: las filas UI de holgura (P-L02-06..10, 17, 18 UI) caen en la precondición
  (`HolguraItem` no encuentra un `SelectiveLinkedFieldItem`). Es una aserción, pero no la razón vigilada. En P-L02-10 el RED de la razón
  vigilada lo dan los casos del peralte (hoy guarda, restaura y abre); en P-L02-20, la pista sin `LinkLaterText`.
- **R-2.** En este lote S coincide con el sabotaje de las C\*: con `Inputs` = {peralte} y el ámbito por el peralte, las filas C\* de
  P-L02-13 y P-L02-14 ya caen en S. El protocolo de WP-X sigue siendo el que registra su RED sobre la implementación terminada.
- **R-3.** Si `LinkedPropertyDomains.cs` y `SelectiveLinkedPropertyLabels.cs` de S ya traen sus valores finales, `ACCEPTS_…` y
  `LA_TABLA_DA_TITULO_…` estarán verdes en S. El RED de P-L02-01 lo da entonces el censo de descriptores, y el de P-L02-19 el reconciliador,
  la puerta y la página.
- **R-4.** S ya editó pines de §3.1 en el árbol de trabajo (D-19). El RED se debe medir con las pruebas de este mapa sobre S tal como se
  confirme, declarando qué pines llegan ya cambiados.
- **R-5.** Las adaptaciones de D-17 y `PeralteItem` no caen en S (allí no hay ítems de holguras); caen en GREEN si no se adaptan en el mismo
  commit de WP-E.
- **R-6.** Las pruebas de ventana mostrada dependen del foco real y del STA compartido: van en `RealFocusWindowCollection`, sin
  paralelismo y sin control de pantalla durante la suite.
- **R-7.** `TheRefusalOfR3OfASelectivoComesFromItsPlanInEachPhase…` y `AVariablesStepThatTheGuardOfTheToleranceBlocks…` solo vigilan si su
  doble llama a las reglas reales (`PlanSelectiveApply`, `RegistryCommit.Prepare`). Con `Refuse`/`Fail` del arnés, retirar la corrección no
  haría fallar el oráculo (AR-L02-16).
- **R-8.** Los textos compuestos que la V3 da como plantilla (`StaleDraftText` en plural, unión de las dos causas, «una holgura horizontal
  válida») se afirman por plantilla. La unión exacta de las dos causas no es literal en la V3: las filas afirman cada causa con `Contains`,
  no la frase completa.
- **R-9.** `G9ConformanceFixTests.cs:18` depende de que `Prepare` compruebe las observaciones antes que el ámbito (D-22). Si WP-A adelanta la
  comprobación de ámbito o de catálogo, cae con `MissingCatalogText`.

## 6. Disposición de la sesión antes del RED (2026-12-10)

Decisiones en [decisiones](../decisions/I-74-L02.md) §14. Cambios a este mapa:

- **Fila añadida (D-14), WP-E:**

  | P | Tipo | Proy. | Archivo | Método | Afirma |
  |---|---|---|---|---|---|
  | P-L02-06 | C | UI | `SelectiveHolguraLinkTests.cs` (nueva) | `ARackReferenceInTheItemOfAHolguraIsRefusedNamingTheHolgura` (Theory: ×2; peralte (control)) | «=Rack.Frentes» + Enter en el ítem: «Las referencias «Rack.…» no se admiten: la holgura horizontal solo se vincula a variables de proyecto.» / «… la holgura vertical …»; peralte: el texto de hoy; nada cambia |

- **Fila movida (D-15):** `UpdateAllNamesTheDraftWithLiveTextOfAHolguraAndSendsNothingForAnyDraft` pasa de `RackCadUpdateAllTests.cs` a
  `SelectiveHolguraLinkWindowTests.cs` (WP-E), con su rig en esa clase.
- **Pines añadidos (D-17):** `SelectivePostPeralteLinkWindowTests.cs:105, 142, 162, 222`, de WP-E.
- **Superficie S:** es `ba4af9fc`. El RED de las filas C se mide sobre S con los pines de D-19 ya renombrados (sin conducta).
- **Total:** 116 métodos: 74 C, 21 C\*, 21 K.

## 7. Filas de la ronda de correcciones de G1 (2026-12-10)

Pedidas por las revisiones de G1 sobre `dedf286e` (decisiones §16). Todas en archivos de §13 que ya estaban en el diff del gate. Los diffs
de sabotaje están versionados en [I-74-L02-g1-sabotage/](I-74-L02-g1-sabotage/).

| Hallazgo | P | Tipo | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| AR-L02-22 | P-L02-03 | C | `tests/RackCad.Tests/LinkedPropertyExpressionAuthoringTests.cs` | `CON_EL_REGISTRO_VACIO_LA_AUTORIA_POR_OPCIONES_CONSERVA_EL_DOMINIO_DEL_DESCRIPTOR` (×2 holguras) | con la acreditación utilizable y sin variables, `=0` se admite por opciones |
| AR-L02-22 | P-L02-03 | K (control) | ídem | `CON_EL_REGISTRO_VACIO_LA_AUTORIA_POR_CONTEXTO_JUZGA_IGUAL_CERO_CON_EL_DOMINIO_DEL_DESCRIPTOR` (×3) | por contexto, cada propiedad con su dominio |
| AR-L02-22 | P-L02-03 | K (control) | ídem | `SIN_ACREDITACION_Y_SIN_OPCIONES_LA_AUTORIA_SIGUE_EXIGIENDO_MAYOR_QUE_CERO` | sin acreditación, la conducta de hoy |
| AR-L02-22 | P-L02-04 | C | `tests/RackCad.Tests/LinkedPropertyEditSessionTests.cs` | `CON_EL_REGISTRO_VACIO_UNA_SESION_ACREDITADA_JUZGA_IGUAL_CERO_CON_EL_DOMINIO_DE_SU_PROPIEDAD` (apertura «opciones» ×2 holguras; «contexto» y peralte como control) | la sesión abierta solo con opciones vacías aplica el dominio |
| AR-L02-22 | P-L02-04 | K (control) | ídem | `UNA_SESION_SIN_ACREDITACION_Y_SIN_OPCIONES_SIGUE_RECHAZANDO_IGUAL_CERO` | sin acreditación, la conducta de hoy |
| CG1-01 | P-L02-14 | C\* | `tests/RackCad.Tests/RegistryCommitAccreditationTests.cs` | `VINCULAR_LA_TOLERANCIA_ROTA_A_UNA_VARIABLE_DISTINTA_DE_SU_LITERAL_CONGELADO_SE_MIDE_CONTRA_A0_Y_SE_BLOQUEA` | la horizontal es el disparo frente a `A₀`: bloqueo con el texto de V3 §8 y el recordatorio de su holgura horizontal; cae con S-PROP |
| CG1-01 | P-L02-14 | K (control) | ídem | `EL_MISMO_VINCULO_CON_UNA_VARIABLE_IGUAL_AL_LITERAL_CONGELADO_PASA` | sin diferencia con el literal congelado, pasa (con y sin S-PROP) |
| AR-L02-23 a | P-L02-12 | C\* | `tests/RackCad.Tests/Workspace/SelectiveLinkedHolguraDraftTests.cs` | `SetLinkedSourceOfAHolguraWhoseRecompositionFailsAfterTheAdmissionPutsBackSourceLiteralEffectiveAndName` (×2) | un candidato admitido cuya recomposición falla deja fuente, literal, efectivo, nombre, valor, `Design`, `System` y error como estaban; cae con S-REST |
| AR-L02-23 a | P-L02-12 | C\* | ídem | `SetLinkedSourceOfTheToleranceThatTheGuardRefusesAfterTheRecompositionPutsBackSourceLiteralEffectiveNameDesignAndSystem` | ídem cuando la guarda rechaza tras recomponer (misma instancia de `Design` y `System`); cae con S-REST |
| AR-L02-21 | P-L02-04/06 | C | `tests/RackCad.UI.Tests/Workspace/SelectiveHolguraLinkTests.cs` | `AVariableOfTheListOutOfTheDomainOfAHolguraIsRefusedWithTheReasonOfThatChoiceEvenAfterARefusedEnter` | la elección por el ViewModel dice el motivo de esa selección, no el diagnóstico de un Enter anterior |
| AR-L02-21 | P-L02-04/06 | C | ídem | `AChoiceOfTheToleranceThatTheGuardRefusesSaysTheReasonOfTheGuardEvenAfterARefusedEnter` | el rechazo de la admisión en ese gesto se dice tal cual |
| AR-L02-21 | P-L02-04/06 | C | `tests/RackCad.UI.Tests/Workspace/SelectiveHolguraLinkWindowTests.cs` | `AVariableOutOfTheDomainOfAHolguraChosenWithTheMouseSaysTheReasonOfThatChoiceEvenAfterARefusedEnter` | ídem con el ratón en la ventana mostrada |
| AR-L02-21 | P-L02-04/06 | C | ídem | `AReferenceOfTheToleranceChosenWithTheMouseAfterARefusedEnterSaysTheReasonOfTheGuard` | ídem para el rechazo de la guarda |
| AR-L02-21 | P-L02-15 (L-06) | C | `tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkTests.cs` | `AVariableOfTheListThatIsNotAValidPeralteIsRefusedWithTheTextOfTodayEvenAfterARefusedEnter` | el peralte dice `InvalidAllPostsPeralteText`, con y sin Enter previo |
| AR-L02-21 | P-L02-15 (L-06) | C | `tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkWindowTests.cs` | `AVariableThatIsNotAValidPeralteChosenWithTheMouseSaysTheTextOfTodayEvenAfterARefusedEnter` | ídem con el ratón |
| AR-L02-23 b | P-L02-10 | C\* | `tests/RackCad.UI.Tests/Workspace/RackCadUtilitiesTests.cs` | `GuardarEnBibliotecaDoesNotOpenWithATextStillPendingInALinkableField` (3 propiedades × {«=A», «2,5»}) | el intento inicial de abrir «Guardar en biblioteca» con texto vivo se bloquea; cae con S-pfe-abrir-guardar (holguras) y S-pfe-todos (todas) |

Recuento de la ronda: 16 métodos nuevos (C 8, C\* 4, K 4; las teorías llevan además sus casos de control). Ninguna prueba existente se modificó
ni se borró (`git diff dedf286e..<cierre> -- tests`: solo adiciones, salvo la firma de `F1FitsAt` en `SelectiveLinkedHolguraDraftTests`,
que gana un peralte opcional).

## 8. Filas de la corrección de AR-L02-25 (2026-12-10)

| Hallazgo | P | Tipo | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| AR-L02-25 | P-L02-04/06 | C | `tests/RackCad.UI.Tests/Workspace/SelectiveHolguraLinkTests.cs` | `TellingARefusalOpensNoSessionForEachVariableOutOfTheDomain` | con 2000 variables fuera de dominio, decir un rechazo (Enter, admisión, elección directa, clics) no abre una sesión por variable; el índice se construye una vez por conjunto de opciones y se rehace al cambiar las opciones |
| D-20 (recomendación del Coordinator) | P-L02-15 (L-06) | K | `tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkTests.cs` | `AChoiceOfThePeralteThatTheGuardRefusesSaysTheTextOfTheGuardEvenAfterARefusedEnter` (Enter previo ∈ {"", "=A +", "3,5"} × ViewModel / control) | la elección del peralte que la guarda rechaza dice el texto de la guarda, no el diagnóstico del Enter anterior; cae con S-admision (por el control) y S-admision-y-eleccion |

## 9. Filas de AR-L02-25, R3 (2026-12-10)

| Hallazgo | P | Tipo | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| AR-L02-25 | P-L02-04/06 | C (modifica) | `tests/RackCad.UI.Tests/Workspace/SelectiveHolguraLinkTests.cs` | `TellingARefusalOpensNoSessionForEachVariableOutOfTheDomain` | endurecida: también el primer clic de cada conjunto de opciones cabe en media sesión |
| AR-L02-25 | P-L02-04/06 | K (guarda de fuente) | ídem | `OnlyTheChoiceOutOfTheDomainOfTheSessionGivesAReasonThatStartsWithLaVariable` | el principio «La variable «» solo lo da `OutOfDomainMessage`, y esta solo se llama desde `TrySelect`; cae con `wpe2-S-guarda-literal` y `wpe2-S-guarda-llamada` |

## 10. Fila de AR-L02-26 (2026-12-10)

| Hallazgo | P | Tipo | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| AR-L02-26 | P-L02-04/06 | K (guarda de fuente, modifica) | `tests/RackCad.UI.Tests/Workspace/SelectiveHolguraLinkTests.cs` | `OnlyTheChoiceOutOfTheDomainOfTheSessionGivesAReasonThatStartsWithLaVariable` | el prefijo, escrito con el carácter o con cualquiera de sus escapes, aparece una sola vez en Application, dentro de `OutOfDomainMessage`; cae con `wpe2-S-guarda-escape`, que la guarda anterior dejaba pasar |

## 11. Filas de L02-OVP-01 (2026-12-10)

| Hallazgo | P | Tipo | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| L02-OVP-01 | P-L02-09 (L-03, §4.5) | C | `tests/RackCad.UI.Tests/Workspace/SelectiveHolguraLinkWindowTests.cs` | `TheButtonDesvincularOfALinkedHolguraNamesThatHolgura` (horizontal) | con la ventana mostrada y la holgura vinculada, el botón «Desvincular» se llama «Desvincular la holgura horizontal» y su ayuda es «La holgura horizontal queda como un número: el valor en vigor, completo.» |
| L02-OVP-01 | P-L02-09 (L-03, §4.5) | C | ídem | `TheButtonDesvincularOfALinkedHolguraNamesThatHolgura` (vertical) | ídem con «la holgura vertical» |
| L02-OVP-01 | P-L02-15 (L-06) | K | `tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkWindowTests.cs` | `TheButtonDesvincularOfTheLinkedPeralteKeepsItsTextsOfTheLote01` | el botón del peralte conserva «Desvincular el peralte del poste» y «El peralte queda como un número: el valor en vigor, completo.» |

Recuento: 2 métodos nuevos, uno de ellos una Theory de dos casos (C 2, K 1). Ninguna prueba existente se modificó ni se borró.
