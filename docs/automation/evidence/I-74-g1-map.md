# I-74 G1 — Mapa ejecutable de obligaciones de prueba (V5 §15, paso 1)

## 1. Cabecera

- **Base del mapa:** `c3fc7769` (worktree `architecture-ampliacion-sistema-parametrico`). Rutas, nombres y líneas medidos ahí.
- **Autoridad:** Proposal V5 congelada (`docs/initiatives/I-74-proposal-v5.md`), §§4-8, §12 y §13. Si una fila contradice la V5, manda la V5.
- **Leyenda de tipo:**
  - **C**: conductual. Mide su RED en **S** (la superficie de contratos, sin la entrada de catálogo).
  - **C\***: conductual. Mide su RED en **E** (con la entrada de catálogo), retirando la corrección.
  - **K**: caracterización. Verde y sin RED.
  - En P-02 el RED se mide en el commit **R-P02** del WP-0: los siete pines pasan de 2 a 3 entradas antes de E.
- **Reglas del RED** (comunes): falla por aserción, no por compilación ni por la excepción de un stub, y por la razón que vigila.
  - Una fila marcada **(control)** puede estar verde en el RED.
  - El RED de una identificación lo da al menos uno de sus métodos que no sea control.
- **Convenciones:**
  - Clases Core en `namespace RackCad.Tests`; UI en `RackCad.UI.Tests`. Filtro `FullyQualifiedName~Clase` o `~Clase.Metodo`.
  - Los nombres siguen la convención de la clase existente o, si es nueva, la de su vecina; se indica cuál.
  - «Theory» = `[Theory]` con los casos indicados; el resto, `[Fact]`.
- **Clases nuevas y sus vecinas de estilo:**

  | Clase nueva | Ruta | Estilo de nombres (vecina) |
  |---|---|---|
  | `PostPeralteRealProofTests` | `tests/RackCad.Tests/PostPeralteRealProofTests.cs` | MAYÚSCULAS_CON_GUIONES en español (`PalletToleranceRealProofTests`) |
  | `SelectivePostPeralteApplicabilityTests` | `tests/RackCad.Tests/SelectivePostPeralteApplicabilityTests.cs` | MAYÚSCULAS en español (`SelectiveDuplicationFailClosedTests`) |
  | `LinkedPropertyUndeclaredEditTests` | `tests/RackCad.Tests/LinkedPropertyUndeclaredEditTests.cs` | MAYÚSCULAS en español (`LinkedPropertyReconcilerTests`) |
  | `SelectiveAuthoredCarrierIsolationTests` | `tests/RackCad.Tests/SelectiveAuthoredCarrierIsolationTests.cs` | MAYÚSCULAS en español, con el nombre de la API en su caja (`SelectiveAuthoredCarrierAdoptionTests`) |
  | `SelectiveWriteConfirmationTests` | `tests/RackCad.Tests/Workspace/SelectiveWriteConfirmationTests.cs` | frase en inglés PascalCase (`SelectiveRackDoorTests`) |
  | `SelectiveReconciledSystemTests` | `tests/RackCad.Tests/Workspace/SelectiveReconciledSystemTests.cs` | inglés PascalCase (`SelectiveRackDoorTests`) |
  | `SelectiveLinkedPeralteDraftTests` | `tests/RackCad.Tests/Workspace/SelectiveLinkedPeralteDraftTests.cs` | inglés PascalCase (`SelectivePeralteForAllPostsTests`) |
  | `RackCadSelectiveWindowTests` (parcial `.I74`) | `tests/RackCad.UI.Tests/Workspace/RackCadSelectiveWindowTests.I74.cs` | inglés PascalCase (la propia clase). Exige `partial` en `RackCadSelectiveWindowTests.cs:26` (precedente `RackCadPushBackEditorTests.I73.cs`) |
  | `SelectivePostPeralteLinkTests` | `tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkTests.cs` | inglés PascalCase (`RackCadSelectiveEditorTests`) |
  | `SelectivePostPeralteLinkWindowTests` (V5: «…LinkWindowTests») | `tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkWindowTests.cs` | inglés PascalCase (`SelectiveSplitGuardWindowTests`) |
  | `SelectiveClassicLinkedPeralteTests` | `tests/RackCad.UI.Tests/SelectiveClassicLinkedPeralteTests.cs` | inglés PascalCase (`SelectiveClassicMedioFrenteFitTests`). Sin `Trait Legacy`: protege persistencia y reconciliación (AGENTS, «ante la duda, Habitual») |

- **Matriz de 9 casos de P-24 (SUPUESTO, ver §5 D-06):** `HeaderConstruction` × entrada de `selective.postPeralte`, por presencia.

  | Caso | Construcción | Entrada del peralte | Regla §5.1 |
  |---|---|---|---|
  | M1 | ausente (`null`, cuenta como formado) | sin entrada | compatible |
  | M2 | ausente | vínculo sano (`=X`) | compatible |
  | M3 | ausente | entrada presente no interpretable (nula o de clase desconocida) | compatible; falla después con su código vigente |
  | M4 | `Formed` explícito | sin entrada | compatible |
  | M5 | `Formed` explícito (también en 3.x) | vínculo sano | compatible |
  | M6 | `Formed` explícito | entrada no interpretable | compatible; código vigente |
  | M7 | `StructuralBolted` | sin entrada | compatible |
  | M8 | `StructuralBolted` | vínculo sano | **incompatible** |
  | M9 | `StructuralBolted` | entrada no interpretable | **incompatible** (por presencia, antes de inspeccionar) |

## 2. Tablas por WP

Columnas: P · tipo · proyecto · archivo (ruta; nueva / existente) · método (nombre exacto) · qué afirma.
Para una prueba existente que se modifica: «modifica», con el nombre actual y archivo:línea, y el nombre nuevo si cambia.

### WP-0 — esqueleto (P-02: los siete pines que cuentan dos entradas)

Renombres: precedente de I-48 G4E (`234f975f` renombró `…SIGUE_DECLARANDO_UNA_SOLA…` → `…LAS_DOS…`). Solo se renombra
un pin cuyo nombre dice el número.

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-02 | C | Core | `tests/RackCad.Tests/G10LegacyEditorCharacterizationTests.cs` (existente; modifica :95-102) | actual `LEGACY_EDITOR_STILL_SERVES_THE_TWO_PRODUCTIVE_LINKED_PROPERTIES` (:96) → `LEGACY_CATALOG_HAS_THE_THREE_PRODUCTIVE_LINKED_PROPERTIES` (conserva `[Trait("Gate","G10-Legacy")]`) | `SelectiveLinkedProperties.All.Count == 3`, y los tokens ordenados incluyen `selective.postPeralte` |
| P-02 | C | Core | `tests/RackCad.Tests/LinkedPropertyFoundationTests.cs` (existente; modifica :147-158) | actual `ElCatalogoProductivoDeclaraExactamenteLasDosPropiedadesDecididas` (:148) → `ElCatalogoProductivoDeclaraExactamenteLasTresPropiedadesDecididas` | Count 3; `IsKnown(selective.postPeralte)`; `palletDepth` y `floorBeamRise` siguen desconocidos |
| P-02 | C | Core | `tests/RackCad.Tests/LinkedPropertyKernelTests.cs` (existente; modifica :625-634) | actual `EL_CATALOGO_PRODUCTIVO_DECLARA_LAS_DOS_PROPIEDADES_EN_ORDEN_DETERMINISTA` (:626) → `EL_CATALOGO_PRODUCTIVO_DECLARA_LAS_TRES_PROPIEDADES_EN_ORDEN_DETERMINISTA` | `Ordered()` = `palletTolerance`, `postPeralte`, `verticalClearance` (Ordinal) |
| P-02 | C | Core | `tests/RackCad.Tests/MultiPropertyRealProofTests.cs` (existente; modifica :222-236) | actual `EL_CATALOGO_PRODUCTIVO_ES_EXACTAMENTE_LAS_DOS_PROPIEDADES` (:223) → `EL_CATALOGO_PRODUCTIVO_ES_EXACTAMENTE_LAS_TRES_PROPIEDADES` | Oráculo escrito a mano {Vc, Pt, `selective.postPeralte`} = los conocidos; `palletDepth` y `floorBeamRise` no |
| P-02 | C | Core | `tests/RackCad.Tests/MultiPropertyRealProofTests.cs` (existente; modifica :788) | actual `ABRIR_CON_LAS_DOS_VINCULADAS_ENTREGA_DOS_ESTADOS_COMPLETOS` (:781) → `ABRIR_CON_LAS_DOS_VINCULADAS_ENTREGA_TRES_ESTADOS_COMPLETOS` | `LinkedPropertyStates.Count == 3`; el del peralte es literal con su authored |
| P-02 | C | Core | `tests/RackCad.Tests/PalletToleranceRealProofTests.cs` (existente; modifica :156-166 y el helper `ProductionTokens` :494-506) | `EL_ORACLE_PRODUCTIVO_COINCIDE_EXACTAMENTE_CON_EL_CATALOGO` (:157), sin renombre | El oráculo añade `selective.postPeralte`; Count 3 |
| P-02 | C | UI | `tests/RackCad.UI.Tests/Workspace/SelectiveDraftEditorEquivalenceTests.cs` (existente; modifica :170) | `ARackOpenedAsRackEditarOpensItIsTheDesignOfTheClassicEditor` (:159), sin renombre | Los estados finales del borrador son los del clásico (las dos holguras) más `selective.postPeralte` literal |
| P-02 | C | UI | ídem (modifica :235) | `TheSameEditsOfCellsFrontsAndTheRackGiveTheSameDesignAsTheClassicEditor` (:182), sin renombre | Ídem, tras las ediciones |
| P-02 | C | UI | ídem (modifica :435) | `ABoundVerticalClearanceOpensWithItsVariableIsReadOnlyAndTheWriteKeepsItsBinding` (:422), sin renombre | Ídem, con la holgura vinculada |

### WP-A — carrier y reconciliador

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-03 | C | Core | `tests/RackCad.Tests/LinkedPropertyReconcilerTests.cs` (existente) | `EL_PERALTE_DE_LITERAL_A_REFERENCIA_CONGELA_SU_LITERAL_Y_APLICA_EL_VALOR_DE_LA_VARIABLE` | Un final `Reference` del peralte congela el literal comprometido, escribe la entrada y el efectivo es el de X |
| P-04 | C | Core | ídem | `EL_PERALTE_POR_FORMULA_GUARDA_LA_EXPRESION_Y_APLICA_SU_VALOR` | Un final `Expression` persiste la expresión y el efectivo es su valor |
| P-05 | C | Core | ídem | `DE_REFERENCIA_A_LITERAL_CON_EL_EFECTIVO_COMPLETO_QUITA_EL_VINCULO_Y_DEJA_EL_PERALTE_EXACTO` | Un final literal con `e` = 3.14159 quita la entrada y el authored es 3.14159 exacto |
| P-24 (sitio 6) | C\* | Core | ídem | `UN_ENTRANTE_ESTRUCTURAL_CON_LA_ENTRADA_DEL_PERALTE_SE_RECHAZA_SEA_CUAL_SEA_EL_FINAL` (Theory: final literal, mismo vínculo, sin final, propiedad desconocida) | `IncompatibleHeaderConstruction`, sin documento, entrada intacta |
| P-24 (sitio 6) | C\* | Core | ídem | `UN_REGISTRO_INUTILIZABLE_SE_RECHAZA_CON_RegistryNotUsable_ANTES_QUE_LA_APLICABILIDAD` | Estructural con la entrada y registro ilegible → `RegistryNotUsable` (la acreditación va primero) |
| P-24 (sitio 6) | C\* (control) | Core | ídem | `UN_FORMADO_VINCULADO_QUE_SE_DESVINCULA_Y_PASA_A_ESTRUCTURAL_EN_LA_MISMA_ESCRITURA_SE_RECONCILIA` | Compatible: éxito, sin entrada y estructural |
| P-24 (sitio 6) | C\* (control) | Core | ídem | `UN_ESTRUCTURAL_SIN_ENTRADA_QUE_PASA_A_FORMADO_Y_SE_VINCULA_SE_RECONCILIA` | Compatible: éxito, formado con la entrada |
| P-28 | C | Core | ídem | `UNA_DEPENDENCIA_NUEVA_SE_ACREDITA_CONTRA_EL_REGISTRO_VIGENTE` (Theory: resultado distinto, variable borrada, ciclo, ≤ 0) | Con resultado distinto, el efectivo reconciliado cambia; con borrada, ciclo o ≤ 0, falla sin documento |
| P-25 | C\* | Core | `tests/RackCad.Tests/LinkedPropertyUndeclaredEditTests.cs` (nueva) | `UN_EDITOR_QUE_NO_DECLARA_EL_PERALTE_Y_NO_LO_TOCA_CONSERVA_VINCULO_Y_LITERAL` | Finales con solo las dos holguras y diseño con `v = R(e)`: fuente y literal intactos, efectivo `e` |
| P-26 | C\* | Core | ídem | `UN_VALOR_INCOMPATIBLE_DEL_PERALTE_NO_DECLARADO_RECHAZA_LA_ESCRITURA_ENTERA_SIN_DOCUMENTO` | `v ∉ {e, R(e)}` → rechazo tipado, sin documento |
| P-26 | C\* (control) | Core | ídem | `EL_EFECTIVO_EXACTO_DEL_PERALTE_NO_DECLARADO_ES_COMPATIBLE` | `v == e` → éxito, fuente y literal intactos |
| P-26 | C\* (control) | Core | ídem | `EL_VALOR_DE_LA_CASILLA_DEL_CLASICO_ES_COMPATIBLE_SOLO_PARA_EL_PERALTE` | `v == R(e)` (3.142 con `e` = 3.14159) → éxito para `selective.postPeralte` |
| P-45 | K | Core | ídem | `GUARDA_EL_CENSO_DE_LLAMADORES_DE_PRODUCCION_DE_RECONCILE_Y_SU_CONJUNTO_DECLARADO` | Guarda de texto: lista cerrada de llamadores de producción de `Reconcile` y el conjunto que declara cada uno; el clásico es el único sin el peralte |
| P-45 | K | Core | ídem | `LA_TABLA_DEL_VALOR_DE_CASILLA_TIENE_UNA_SOLA_ENTRADA_Y_ES_EL_PERALTE` | La tabla `R` tiene exactamente `selective.postPeralte` |
| P-45 | C\* | Core | ídem | `OTRA_PROPIEDAD_NO_DECLARADA_CON_EL_VALOR_REDONDEADO_DISTINTO_DEL_EFECTIVO_SE_RECHAZA` | Una holgura vinculada no declarada con `v == R(e) ≠ e` → rechazo (solo regla general) |
| P-35 | C | Core | `tests/RackCad.Tests/SelectiveAuthoredCarrierIsolationTests.cs` (nueva) | `WithDesign_DEVUELVE_UN_DOCUMENTO_INDEPENDIENTE_DEL_DE_ENTRADA` | Mapa nuevo (mismo comparador y orden), entradas nuevas con `ExtensionData` copiado, `Expression` compartida, `ExtensionData` raíz copiado; mutar la salida no toca la entrada |
| P-35 | C | Core | ídem | `WithDesign_CONSERVA_EL_LITERAL_AUTHORED_DE_CADA_DESCRIPTOR_CON_ENTRADA_PRESENTE` | Por presencia (también entrada no interpretable), para los tres descriptores |
| P-35 | C | Core | ídem | `Reconcile_CON_EXITO_NO_MODIFICA_NADA_ALCANZABLE_DESDE_SU_ENTRADA` | Documento, diseño, finales y registro de entrada idénticos tras un éxito |
| P-35 | C | Core | ídem | `Reconcile_CON_RECHAZO_NO_MODIFICA_NADA_ALCANZABLE_DESDE_SU_ENTRADA` | Ídem tras un rechazo |
| P-35 | C | Core | ídem | `PlanSelectiveApply_Saved_ES_EL_DOCUMENTO_TAL_COMO_SE_LEYO` | `Saved` es el documento leído, sin la reconciliación aplicada |
| P-35 | C | Core | ídem | `UNA_ENTRADA_CON_LA_MISMA_FUENTE_FINAL_SE_CONSERVA_CON_SU_ExtensionData` | Misma fuente (`LinkedPropertySource.Equals`) → misma entrada con su `ExtensionData`; fuente distinta → sustituye; final literal → quita; sin final → intacta |
| P-35 | C | Core | ídem | `LA_LINEA_Y_EL_MINOR_SE_CONSERVAN_AL_RECONCILIAR` | 1.x con vínculo → 2.0; quitar el último deja 2.x; 3.x pegajosa; minor mayor de la misma línea preservado |
| P-36 | K | Core | ídem | `LA_TABLA_DE_DESCONOCIDOS_SE_PRESERVA_O_SE_RECHAZA_COMO_HOY` (Theory, tabla de §3 «Desconocidos») | Preservados: raíz, entrada `projectVariable` admitida, minor mayor; rechazados al leer: casos vigentes del store; token desconocido y entrada nula se admiten al leer |
| P-36 | K | Core | ídem | `EL_PREFLIGHT_NO_MUTA_EL_DOCUMENTO_CON_EL_PERALTE_VINCULADO` | Pin: el preflight deja su entrada bit a bit igual |
| P-27 | K | Core | `tests/RackCad.Tests/SelectiveAuthoredCarrierAdoptionTests.cs` (existente) | `GuardarConLasHOLGURAS_VINCULADAS_DA_EL_MISMO_DOCUMENTO_QUE_EN_LA_BASE` | Con las holguras vinculadas, el JSON guardado es el mismo que en la base |
| P-27 | C\* | Core | ídem | `GuardarUnPERALTE_VINCULADO_QUE_EL_EDITOR_NO_DECLARA_CONSERVA_EL_LITERAL_CONGELADO` | Peralte vinculado no declarado → literal congelado intacto |
| P-39 | K | Core | `tests/RackCad.Tests/LocalizedNumberParserTests.cs` (existente) | `TryDouble_ReadsTheBoxOfTheClassicPeralteAsTheRoundedEffectiveInEveryCulture` (Theory: invariante, en-US, es-MX, es-ES, de-DE, fr-FR) | `format(3.14159, "0.###")` invariante leído con `TryDouble` da 3.142 en cada cultura |
| P-40 | K | Core | `tests/RackCad.Tests/G10LegacyEditorCharacterizationTests.cs` (existente) | `LEGACY_EDITOR_GAINS_NO_FUNCTION_AND_DECLARES_ONLY_THE_TWO_HOLGURAS` (`[Trait("Gate","G10-Legacy")]`) | Sustituye el pin G10. Guarda de texto sobre `RackSelectiveWindow*`: el mapa de editores vinculables tiene solo las dos holguras y ninguna superficie del peralte. `PalletToleranceEditorTests:169-185, 253-261` sin cambio |

### WP-R — resolvedor y sitios 1-4

`SelectiveAuthoredRestamp` vive en `src/RackCad.Application/Persistence/RestampResult.cs:57` (mismo archivo que `RestampResult`).

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-03 | C | Core | `tests/RackCad.Tests/PostPeralteRealProofTests.cs` (nueva) | `EL_PERALTE_VINCULADO_A_UNA_VARIABLE_TOMA_SU_VALOR_Y_CONSERVA_SU_LITERAL` | Resolver: efectivo = X; literal authored intacto |
| P-04 | C | Core | ídem | `EL_PERALTE_VINCULADO_POR_FORMULA_TOMA_EL_VALOR_DE_LA_EXPRESION` | Efectivo = valor de la fórmula |
| P-05 | C | Core | ídem | `DESVINCULAR_EL_PERALTE_MATERIALIZA_EL_EFECTIVO_COMPLETO` | Preflight `Unlink`: literal = `e` exacto (3.14159), sin entrada, línea no baja |
| P-07 | C | Core | ídem | `LOS_POSTES_QUE_HEREDAN_SIGUEN_AL_PERALTE_EFECTIVO` | `PostPeraltes[i] <= 0` → peralte del poste = general efectivo |
| P-08 | C | Core | ídem | `LOS_PERALTES_PROPIOS_LAS_PLACAS_CON_PERALTE_PROPIO_Y_LAS_CABECERAS_PERSONALIZADAS_NO_CAMBIAN` | Propios, placas y personalizadas idénticos al mover X |
| P-09 | C | Core | ídem | `GEOMETRIA_VISTAS_Y_BOM_SALEN_DEL_MISMO_PERALTE_EFECTIVO` | Firma de geometría, vistas y BOM con el efectivo |
| P-18 | C | Core | ídem | `VINCULAR_EL_PERALTE_PROMUEVE_LA_LINEA_DE_FORMA_PEGAJOSA` | 1.x → 2.0 al vincular; 2.x al quitar; 3.x se queda |
| P-20 | C\* | Core | ídem | `RESOLVER_NO_REESCRIBE_EL_LITERAL_AUTHORED_DEL_PERALTE` | Tras resolver, el authored sigue con su literal |
| P-20 | C\* | Core | ídem | `GUARDAR_Y_REABRIR_CONSERVAN_EL_LITERAL_AUTHORED_DEL_PERALTE` | Ida y vuelta por el store y la apertura |
| P-20 | C\* | Core | ídem | `DUPLICAR_CONSERVA_EL_LITERAL_AUTHORED_DEL_PERALTE` | `SelectiveAuthoredRestamp.Restamp` conserva el literal |
| P-13 | C | Core | `tests/RackCad.Tests/SelectiveEffectiveDesignResolverTests.cs` (existente) | `UnPeralteVinculadoINVALIDO_DA_EL_CODIGO_DE_I49_Y_NO_SOLO_UN_FALLO` (Theory: ≤ 0, no finito, variable ausente, tipo incompatible, ciclo, `DependencyFailed`, expresión inválida, `Rack.*`) | `Outcome` y el código de I-49 de cada caso, nunca solo `!IsSuccess` |
| P-18 | K | Core | ídem | `UnBuildANTERIOR_A_I74_FALLA_CERRADO_CON_UnknownPropertyId` | `ResolveWith` con el catálogo sin la entrada → `UnknownPropertyId` |
| P-24 (sitio 1) | C\* | Core | ídem | `UnEstructuralConLaENTRADA_DEL_PERALTE_ES_IncompatibleHeaderConstruction_CON_PROPIEDAD_MOTIVO_Y_VARIABLE` | Outcome, `PropertyId`, motivo con el rack y `VariableId` persistida |
| P-24 (sitio 1) | C\* | Core | ídem | `LaAPLICABILIDAD_VA_ANTES_DE_INSPECCIONAR_UnEstructuralConLaEntradaROTA_SIGUE_SIENDO_IncompatibleHeaderConstruction` | Estructural con entrada rota o de clase desconocida → `IncompatibleHeaderConstruction`, no `Broken…`/`UnknownReferenceKind` |
| P-41 | C | Core | `tests/RackCad.Tests/StructuralRackEntryTests.cs` (existente) | `AStructuralRackWithTheEntryOfThePeralteIsDeniedAndItsHandlerIsBlockedWithTheSameReason` | `EvaluateStructural` → `Deny(motivo)`; `HandlerBlockedReason` devuelve ese motivo |
| P-41 | C (control) | Core | ídem | `AFormedRackOnTheStructuralLineWithThePeralteLinkedOrFormedExplicitIsAllowed` (Theory: formado 3.x vinculado, `Formed` explícito) | `Allow` |
| P-41 | C (control) | Core | ídem | `WithoutACatalogOrWithAMixedDesignAStructuralRackWithTheEntryKeepsItsTreatmentOfBefore` (Theory: catálogo ausente, mezcla) | Catálogo ausente → `Undetermined`; mezcla → ilegible, como hoy. El control «estructural válido» es el existente `AStructuralRackThatCanBeProducedIsAllowed` (:167) |
| P-10 | C\* | Core | `tests/RackCad.Tests/SelectiveDuplicationFailClosedTests.cs` (existente) | `UNA_COPIA_DE_UN_FORMADO_CON_EL_PERALTE_VINCULADO_CONSERVA_TOKEN_FUENTE_Y_LITERAL` | El reestampado de RACKDUPLICAR y RACKLAYOUT conserva token, fuente y literal |
| P-24 (sitio 4) | C\* | Core | ídem | `UN_ESTRUCTURAL_CON_LA_ENTRADA_DEL_PERALTE_NO_PRODUCE_COPIA_Y_DICE_POR_QUE` | `RestampResult.Failure` con «No se crea la copia: » + motivo de §5.1 |
| P-06 | C | Core | `tests/RackCad.Tests/ProjectVariableMutationPreflightTests.cs` (existente) | `ChangeDefinition_MUEVE_EL_PERALTE_EFECTIVO_DE_TODOS_LOS_RACKS_VINCULADOS_A_LA_VARIABLE` | El plan nombra cada rack con el peralte `=X` y su `EffectiveOutput` lleva el valor nuevo |
| P-24 (sitio 3) | C\* | Core | ídem | `RepairBrokenRack_DE_UN_ESTRUCTURAL_CON_LA_ENTRADA_DEL_PERALTE_ESTA_BLOQUEADO_Y_NO_REPARA` | `Assess` → `Blocked` con el motivo; no hay reparación |
| P-24 (sitio 3) | C\* | Core | ídem | `ChangeValue_DE_LA_VARIABLE_DE_UN_ESTRUCTURAL_VINCULADO_DEJA_EL_PLAN_VACIO` | La vista previa no ofrece el lote imposible: plan vacío con el motivo |
| P-19 | K | Core | `tests/RackCad.Tests/PalletToleranceRealProofTests.cs` (existente) | `LAS_HOLGURAS_RESUELVEN_Y_SE_RECONCILIAN_IGUAL_CON_EL_PERALTE_VINCULADO_AL_LADO` | Clearance y Tolerance dan el mismo efectivo y el mismo documento con o sin el peralte vinculado |

P-24, sitio 2 (puerta de salida): sin método propio en este WP. Lo cubren P-41 (arriba) y `SITIO_2_…` del WP-X.

### WP-B — propagación

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-23 | C\* | Core | `tests/RackCad.Tests/RegistryCommitAccreditationTests.cs` (existente; modifica el pin :218) | `EL_EXECUTOR_NO_APLICA_LA_MUTACION_SOBRE_EL_DOCUMENTO_CRUDO_DEL_RE_READ` (:207), sin renombre | La guarda exige la llamada a `Prepare` con el catálogo (4 argumentos), en lugar de `"RegistryCommit.Prepare(plan, lastRead, currentEntries)"` |
| P-23 (a) | C\* | Core | ídem | `UN_CAMBIO_QUE_DEJA_SIN_CABER_UN_MEDIO_FRENTE_QUE_CABIA_BLOQUEA_CON_PropagationRefusal` | `Blocked`, texto con el rack y el frente |
| P-23 (b) | C\* (control) | Core | ídem | `UN_MEDIO_FRENTE_QUE_YA_NO_CABIA_NO_BLOQUEA` | Defecto previo → `Ready` |
| P-23 (c) | C\* (control) | Core | ídem | `UN_CAMBIO_QUE_SOLO_MUEVE_LA_TOLERANCIA_NO_DISPARA_LA_GUARDA` | Sin disparo (EXP-08) → `Ready` |
| P-23 (d) | C\* | Core | ídem | `UN_AUTHORED_BASE_DESACTUALIZADO_ES_PLAN_DESACTUALIZADO` | El releído no es la misma autoridad → «plan desactualizado» |
| P-23 (e) | C\* | Core | ídem | `UN_CANDIDATO_DISTINTO_DEL_EFECTIVO_DEL_PLAN_ES_PLAN_DESACTUALIZADO` | `C ≠ E` en efectivos → «plan desactualizado» |
| P-23 (f) | C\* | Core | ídem | `LOS_RACKS_EN_AMBITO_SE_ACREDITAN_EN_ORDEN_DE_RackId_Y_EL_PRIMER_FALLO_BLOQUEA` | El texto nombra el primer `RackId` que falla |
| P-23 (g) | C\* | Core | ídem | `UN_EFECTIVO_CON_LOS_MISMOS_ESCALARES_Y_OTRO_AJUSTE_ES_PLAN_DESACTUALIZADO_EN_LOS_DOS_SENTIDOS` (Theory: tramos, `BeamLengthOverride`, `PostPeraltes[i]`; `E'` frente a `C` y al revés) | «plan desactualizado» |
| P-23 (g) | C\* (control) | Core | ídem | `UN_EFECTIVO_IGUAL_AL_CANDIDATO_ESTA_LISTO` | `E' = C` → `Ready` |
| P-23 (h) | C\* | Core | ídem | `UN_LOTE_QUE_SOLO_REPARA_UN_RACK_EN_AMBITO_EXIGE_RELECTURA_Y_UN_CAMBIO_CONCURRENTE_DE_X_BLOQUEA` | `RequiresReread` verdadero; cambio concurrente de X → `Blocked` |
| P-23 (i) | C\* | Core | ídem | `REPARAR_Y_CAMBIAR_X_EN_EL_MISMO_LOTE_SE_MIDE_CONTRA_A0_Y_ROMPER_ES_PropagationRefusal` | Anterior `A₀`; rompe → `PropagationRefusal` |
| P-23 (i) | C\* (control) | Core | ídem | `LA_MISMA_REPARACION_SIN_CAMBIAR_X_PASA` | `Ready` |
| P-23 (i2) | C\* | Core | ídem | `RECUPERAR_X_SIN_RETIRAR_EL_VINCULO_ESTA_LISTO_CON_FUENTE_Y_LITERAL_CONSERVADOS_Y_EL_EFECTIVO_RECUPERADO` | `ChangeDefinition` de X que recupera → `Ready`; el diagnóstico sigue ofreciendo la recuperación |
| P-23 (i2) | C\* | Core | ídem | `UNA_RECUPERACION_QUE_DEJA_SIN_CABER_UN_MEDIO_FRENTE_QUE_CABIA_CON_A0_ES_PropagationRefusal` | `PropagationRefusal` |
| P-23 | C\* (control) | Core | ídem | `VINCULAR_DESDE_EL_CLASICO_SOBRE_UNA_HOLGURA_ROTA_CON_EL_PERALTE_EN_AMBITO_PASA` | `A₀` resuelve, el peralte no cambia → pasa |
| P-23 | C\* | Core | ídem | `UN_RACK_EN_AMBITO_BLOQUEADO_POR_UN_FATAL_BLOQUEA_EL_COMMIT` | `Blocked` con el rack y la remisión a la reparación |
| P-23 | C\* | Core | ídem | `UN_CATALOGO_NULO_O_VACIO_CON_RACKS_EN_AMBITO_BLOQUEA` (Theory: nulo, vacío) | `Blocked` |
| P-23 | C\* | Core | ídem | `TODO_BLOQUEO_DE_LA_ACREDITACION_DEJA_CERO_ESCRITURAS_Y_EL_RELEIDO_Y_EL_PLAN_INTACTOS` (Theory sobre los bloqueos anteriores) | `IsBlocked`, `Changed == null`, `RegistryWrites == 0`, releído y plan iguales |
| P-06 | C | Core | `tests/RackCad.Tests/Workspace/ProjectVariablesBatchTests.cs` (existente) | `ChangingAValueMovesThePeralteOfEveryRackLinkedToItAndRedrawsThem` | `Batch.Plan` de un cambio de valor redibuja cada rack con el peralte `=X` con el efectivo nuevo |
| P-23 | C\* | Core | ídem | `AReplacementThatLeavesASplitThatFittedWithNoRoomIsRefusedWholeNamingTheRackAndTheFront` | Lote (`Replace`) que rompe → `Blocked`, sin variables ni vistas |
| P-23 | C\* | Core | ídem | `RepairingAndChangingXInTheSameBatchIsMeasuredAgainstTheFrozenLiteralsAndTheSameRepairAlonePasses` | Caso (i) por el lote |
| P-31 | C | Core | ídem | `OneInvalidConsumerAmongSeveralRefusesTheWholeBatchBeforeAnyWrite` | Un consumidor inválido entre varios → rechazo total, cero escrituras |
| P-23 | C\* | Core | `tests/RackCad.Tests/MultiPropertyRealProofTests.cs` (existente) | `UN_PLAN_N_A_1_CON_EL_PERALTE_EN_AMBITO_TAMPOCO_ESQUIVA_LA_GUARDA_DEL_COMMIT` | X gobierna las tres; el cambio rompe un medio frente → `Blocked`, cero escrituras |
| P-23 | C\* (control) | Core | ídem | `MOVER_SOLO_LA_TOLERANCIA_CON_EL_PERALTE_VINCULADO_A_OTRA_VARIABLE_NO_DISPARA_LA_GUARDA` | Caso (c) de prueba real → `Ready` |
| P-23j | C | Core | `tests/RackCad.Tests/ProjectVariableMutationExecutorTests.cs` (existente) | `LA_RELECTURA_LA_DECIDE_RequiresReread` | Guarda de fuente: la condición de relectura es `RegistryCommit.RequiresReread(plan)` |
| P-23j | C | Core | ídem | `EL_ORDEN_ES_PREPARE_CON_CATALOGO_BLOQUEO_ABORTO_REGISTRO_VISTAS_Y_COMMIT` | Orden en el texto: `Prepare(…, catalog)` < `IsBlocked` < `Aborted` < `TryWrite` < `destination.Write(` < `Commit()` |
| P-23j | C (control) | Core | ídem | `EL_EJECUTOR_SIGUE_SIN_REPLANIFICAR_NI_RESOLVER_NI_ACREDITAR_AUTORIDADES` | Sin `Batch.Plan`/preflight, `SelectiveEffectiveDesignResolver` ni `SelectiveAuthoredAuthority` en el ejecutor |

### WP-C — sesión

Controles sin cambio (P-42 «sin delegado: idéntica»): `LinkedPropertyEditSessionTests.cs:384-418`, `G10LegacyEditorCharacterizationTests.cs:67-93`
y UI `LinkedPropertyEditorControlTests.cs:191-224`. Nadie los modifica; el WP-C los corre.

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-42 | C | Core | `tests/RackCad.Tests/LinkedPropertyEditSessionTests.cs` (existente) | `CON_ADMISION_UN_LITERAL_SOBRE_UN_LITERAL_NO_SE_ESTACIONA_Y_APLICAR_NO_HACE_NADA` | `TryStage` → `Blocked` con «Confirma el valor con Enter o cancélalo con Escape»; `ApplyStaged` sin efecto ni consulta |
| P-42 | C | Core | ídem | `CON_ADMISION_UNA_CONFIRMACION_VALIDA_CONSULTA_UNA_VEZ_Y_COMPROMETE` (Theory: Enter literal, pérdida de foco literal, `TrySelect`, Enter con expresión, `TryUnlink`) | Una sola consulta y estado comprometido |
| P-42 | C | Core | ídem | `CON_ADMISION_UNA_CONFIRMACION_RECHAZADA_DEVUELVE_FALSE_CON_EL_MOTIVO_Y_NO_CAMBIA_NADA` (Theory: los mismos cinco gestos) | false con el motivo; `Committed` y `Text` iguales |
| P-42 | C | Core | ídem | `CON_ADMISION_LOSTFOCUS_SOBRE_UNA_REFERENCIA_Y_TRYSELECT_DE_LA_MISMA_NO_CONSULTAN` | Cero consultas |
| P-42 | C | Core | ídem | `CON_ADMISION_ESCAPE_TRAS_UN_RECHAZO_RESTAURA_SIN_CONSULTAR` | Texto comprometido restaurado, cero consultas |
| P-42 | C | Core | ídem | `TRYUNLINK_DE_UN_VINCULO_SANO_COMPROMETE_EL_EFECTIVO_EXACTO` | Literal = efectivo completo, sin fuente |
| P-42 | C | Core | ídem | `TRYUNLINK_DE_UN_VINCULO_ROTO_SE_RECHAZA_Y_REMITE_A_LA_REPARACION` | false con remisión; nada cambia |

### WP-D1 — puerta de la ventana

Helper que cambia: `WriteOf` en `SelectiveRackDoorTests.cs:79-88` adjunta `read.Opening` (V5 §13). Ver §5 D-05.

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-16 | C | Core | `tests/RackCad.Tests/Workspace/SelectiveRackDoorTests.cs` (existente) | `AWriteThatTurnsAFormedRackWithThePeralteLinkedStructuralIsRefused` | Transición a estructural con `Ref` (variable = ancho del canal) → `PlanSelectiveApply` rechaza (sitio 1 sobre la salida) |
| P-17 | C | Core | ídem | `TheRefusalsOfConcurrencyCallItThePeralteOfThePostAndJoinEveryRevaluedPropertyInOneMessage` | Etiqueta «el peralte del poste», nunca el token; un único mensaje con la unión de los revalued; textos vigentes intactos |
| P-22 | C | Core | ídem | `ARefToAnotherRefWithNothingChangedInTheDrawingIsWritten` | `Ref X → Ref Y` sin cambio en el dibujo → `CanWrite` |
| P-22 | C | Core | ídem | `AWriteIsRefusedWhenThePeralteWasReboundInTheDrawingSinceItOpened` | R1 rebound |
| P-22 | C | Core | ídem | `AWriteThatLinksThePeralteIsRefusedWhenTheLiteralItWouldFreezeChangedInTheDrawing` | R1 sobre el literal de apertura (P-22.3) |
| P-22 | C | Core | ídem | `TheObservationIsImmutableAndTheDoorKeepsItWithWith` | Observación inmutable en profundidad; `with` la conserva por `SelectiveDraftSnapshot` y `SelectiveDoorWrite` |
| P-22 | C | Core | ídem | `AWriteOfAnExistingRackWithoutItsOpeningIsRefused` | R0: `Opening` nulo → rechazo |
| P-24 (puerta) | C\* | Core | ídem | `APlanOverAStructuralRackWithTheEntryOfThePeralteIsRefusedWithTheReasonOfTheFormedOnlyRule` | Rechazo con el motivo de §5.1, sin `Saved` |
| P-28 | C | Core | ídem | `AWriteIsRefusedWhenANewDependencyOfThePeralteChangedSinceTheDraft` (Theory: resultado distinto, borrada, ciclo, ≤ 0) | R2 rechaza |
| P-29 | C | Core | ídem | `UnlinkingThePeralteIsRefusedWhenItsVariableWentFrom3To4` | Desvincular con X de 3 a 4 → rechazo |
| P-29 | C (control) | Core | ídem | `UnlinkingThePeralteIsWrittenWhenItsVariableIsStill3` | Con X = 3 → escribe |
| P-30 | C | Core | ídem | `AfterAConfirmedUpdateASecondEditWithAnExpressionHasNoFalseConflict` | Con `Confirmed.Opening`, la segunda edición con expresión → `CanWrite` |
| P-34l | C\* | Core | ídem | `AfterAConfirmedFirstInsertionTheNextUpdateCarriesItsOpeningAndR0AdmitsIt` | R0 admite la escritura con `Confirmed.Opening` |
| P-34l | C\* | Core | ídem | `AfterAnUnconfirmedFirstInsertionTheNextUpdateIsRefusedByR0WithTheReopenText` | Sin observación → R0 con el texto de reabrir; cero escrituras |
| P-46 | C\* | Core | ídem | `R3RefusesAWriteWhoseLinkedPeralteLeavesAMedioFrenteThatFittedWithNoRoomAndNamesIt` | Dibujo literal 3, F1 con tramos T que caben a 3 y no a 4, X = 4 → `CanWrite` falso, `Saved` nulo, motivo con F1 |
| P-46 | C\* (control) | Core | ídem | `R3DoesNotCountAMedioFrenteThatDidNotFitBefore` | T no cabía a 3 → escribe |
| P-46 | C\* (control) | Core | ídem | `R3WritesWhenTheVariableIsStillTheValueOfTheDrawing` | X = 3 → escribe |
| P-46 | C\* | Core | ídem | `R3RefusesWithANullOrEmptyCatalogWhenItTriggers` (Theory: nulo, vacío) | Con disparo → rechaza |
| P-46 | C\* (control) | Core | ídem | `R3IsNotEvaluatedForALiteralEditWithoutACatalog` | Literal en apertura, dibujo y final → escribe sin catálogo |
| P-46 | C\* | Core | ídem | `R3RefusesWhenTheSystemOfTheWriteIsNotTheOneTheDesignWouldDraw` | `write.System` distinto del diseño → rechaza |
| P-32 | C | Core | `tests/RackCad.Tests/Workspace/SelectiveDoorInsertionTests.cs` (existente) | `PlanNewRack_RefusesThePeralteLinkedOrAnyNonLiteralState_WithTheNeutralText` (Theory: `Reference` y `Expression` del peralte y de una holgura) | Rechazo con el texto neutro. El existente `PlanNewRack_RefusesAHolguraBoundToAVariable_BecauseTheDispatchOfNuevoWritesNoBinding` (:191) sigue verde: compara con la constante `LinkedNewRackText` |
| P-46 | C\* | Core | ídem | `InsertView_R3RefusesALinkedPeralteThatLeavesAMedioFrenteThatFittedWithNoRoom` | Mismo escenario por Insertar vista |
| P-30 | C | Core | `tests/RackCad.Tests/SelectiveEditorOpenTests.cs` (existente) | `Observe_DE_LA_RELECTURA_DE_LO_PERSISTIDO_ES_LA_DE_UNA_APERTURA_NUEVA_CON_EXPRESION` | `Observe` es la misma función pura en la apertura y en la relectura: mismos bits con un peralte por expresión, sin falso conflicto |
| P-34a | C | Core | `tests/RackCad.Tests/Workspace/SelectiveWriteConfirmationTests.cs` (nueva) | `ACoherentReReadOfThePreviousDocumentIsNotConfirmed` (Theory: 1 y 3 vistas) | Persistido NEW, releído OLD → null |
| P-34b | C | Core | ídem | `WithoutAConfirmedRedrawNothingIsConfirmed` (Theory: releído igual a lo persistido, releído OLD) | `redrawConfirmed = false` → null |
| P-34c | C | Core | ídem | `ALinkedConfirmationIsTheAnswerForSelectiveOpenOfWhatWasPersistedMemberByMember` | Igual a `AnswerForSelectiveOpen(persistido)` miembro a miembro, `Opening` incluido; `Name` sale de lo persistido |
| P-34d | K | Core | ídem | `DivergentViewsAnUnreadableViewOrAReReadThatDoesNotOpenAreNotConfirmed` (Theory) | null |
| P-34e | C | Core | ídem | `AFirstInsertionOfLiteralsWithTheAutomaticNameIsConfirmed` | `ConfirmSelectiveInsertion` → lectura con el nombre automático |
| P-34e | C | Core | ídem | `AFirstInsertionWithANonLiteralStateOrWithNoViewIsNotConfirmed` (Theory: estado no literal, 0 vistas) | null |
| P-37 | C | Core | `tests/RackCad.Tests/Workspace/SelectiveReconciledSystemTests.cs` (nueva) | `TheSystemDrawnIsDerivedFromTheReconciledEffectiveWhenItDiffersFromTheEditedDesign` | Peralte vinculado a `e ≠ R(e)` y otra edición legítima: sistema dibujado con `e` completo; dibujo = efectivo reconciliado = BOM |
| P-37 | C (control) | Core | ídem | `WhenTheReconciledEffectiveDoesNotDifferTheSystemOfTheEditorIsDrawn` | Sin diferencia, el sistema del editor tal cual |
| P-37 | C | Core | ídem | `ASystemThatCannotBeDerivedAgainIsRefusedWithoutWriting` | Rechazo sin escritura |
| P-47b | C\* | Core | ídem | `ACustomizedCabeceraOfAnInheritingPostIsDrawnWithTheFullEffectiveAndKeepsTheLinkAndTheLiteral` | Vínculo y literal conservados; el poste lleva `e` = 3.14159 en el sistema y en el peralte por poste del frontal (RED: 3.142) |

### WP-D2 — borrador

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-01 | C\* | Core | `tests/RackCad.Tests/Workspace/SelectiveLinkedPeralteDraftTests.cs` (nueva) | `ALiteralOfThePeralteCommittedInTheDraftReachesTheDocument` | Literal 3.5 comprometido → `FinalStatesFor` y el documento reconciliado llevan 3.5 |
| P-12 | C | Core | ídem | `WhileASourceGovernsThePeralteAllPostsAndSetRackPostPeralteWriteNothingAndSayWhy` | Escritores literales bloqueados con motivo |
| P-12 | C | Core | ídem | `RecomposeFailsClosedWhenALinkAndThePeralteOfTheDesignDiverge` | `Recompose` false con motivo |
| P-15 | C | Core | ídem | `ChangeHeaderTypeToStructuralWithThePeralteLinkedIsRefusedAndAsksToUnlinkFirst` | Transición rechazada; tras desvincular, se admite |
| P-24 (sitio 5) | C\* | Core | ídem | `ChangeHeaderTypeDecidesWithTheFormedOnlyRuleAndLeavesTheDraftUntouched` | Motivo = `SelectiveFormedOnlyBinding.Refusal(FrameConstruction, linked)`; construcción, poste, peralte y estados intactos |
| P-43 | C | Core | ídem | `SetPostPeralteSourceIsAtomicAndARefusalChangesNeitherSourceLiteralDesignNorSystem` | Atomicidad |
| P-43 | C | Core | ídem | `RestoreLastValidAlsoRestoresTheLinkedStatesOfTheLastValidRecomposition` | Estados vinculados restaurados |
| P-14 | C | Core | `tests/RackCad.Tests/Workspace/SelectivePeralteForAllPostsTests.cs` (existente) | `TheAdmissionOfThePeralteRefusesOneThatLeavesAMedioFrenteWithNoRoomAndChangesNothing` | La admisión atómica rechaza con `PeralteRefusal` y nombra el frente |
| P-14 | C (control) | Core | ídem | `TheAdmissionDoesNotCountAMedioFrenteThatDidNotFitBefore` | Defecto previo no cuenta |
| P-14 | C | Core | ídem | `TheAdmissionRefusesAPeralteThatIsNotAFiniteNumberGreaterThanZeroOrIsNotFormed` (Theory: ≤ 0, no finito, estructural) | Rechazo, nada cambia |

### WP-E — UI

Fixture: `tests/RackCad.UI.Tests/Workspace/SelectiveWindowFixtures.cs` (existente) gana el parámetro `linkable` (por defecto `false`) y
`Confirmed(write)`, construido con `AnswerForSelectiveOpen` sobre lo enviado (V5 §13).

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-01 | C\* | UI | `tests/RackCad.UI.Tests/Workspace/RackCadSelectiveWindowTests.I74.cs` (nueva, parcial) | `ALiteralOfThePeralteTypedWithEnterIsWrittenInTheDocument` | 3.5 + Enter → la escritura lleva 3.5 |
| P-30 | C | UI | ídem | `AfterAConfirmedUpdateASecondEditOfTheSourceIsWrittenWithoutAFalseConflict` | Actualizar confirmado y segunda edición con expresión → escribe |
| P-34m | C\* | UI | ídem | `DiscardAfterASecondEditGoesBackToTheLinkedConfirmation` | (1) C1 `=A`, literal 4, Descartar → `=A`, efectivo 3, «Limpio» |
| P-34m | C\* | UI | ídem | `DiscardGoesBackToTheExpressionOfTheLastConfirmedWrite` | (2) C1, `=A*1` escrito (C2), editar, Descartar → `=A*1` |
| P-34m | C\* | UI | ídem | `DiscardAfterAnUnconfirmedSecondWriteGoesBackToTheFirstConfirmation` | (3) segunda escritura sin `Confirmed`, Descartar → C1 |
| P-33 | C | UI | `tests/RackCad.UI.Tests/Workspace/RackCadSelectiveWindowTests.cs` (existente) | `AValidLiteralNotCommittedMakesUpdateSendNothingAndKeepsTheTextUntilEnter` | `Update()` hace 0 peticiones y conserva el texto; tras Enter escribe |
| P-33 | C | UI | ídem | `ClosingOrDiscardingWithOnlyLiveTextOfThePeralteAsks` | Cierre y Descartar preguntan |
| P-33 | C | UI | ídem | `TheListAndEditHereCountAChangeOfSourceWithTheSameGeometryAsModified` | La lista y «Editar aquí» lo tratan como «Modificado» |
| P-34h | C | UI | ídem | `AFullUpdateConfirmedWithAnotherNameIsCleanAndDiscardTakesTheNameAndStatesOfTheConfirmation` | `Confirmed.Name ≠ SentName` → «Limpio»; Descartar da nombre y estados de `Confirmed` |
| P-34i | C | UI | ídem | `AWrittenAnswerWithoutConfirmationStaysModifiedWithANoticeAndDiscardGoesToTheLastConfirmation` | «Modificado» con el aviso de §6.3 |
| P-34j | K | UI | ídem | `ALateAnswerOfAnotherNumberAfterStopWaitingOrNotWrittenChangesNothingEvenWithAConfirmation` (Theory) | Nada cambia |
| P-33 | C | UI | `tests/RackCad.UI.Tests/Workspace/RackCadSelectiveEditorTests.cs` (existente) | `ModifiedCountsAChangeOfSourceOrOfCommittedLiteralWithTheSameGeometry` (Theory: literal 3 → `=A` (3); A → B; expresiones canónicas; desvincular; reversión) | «Modificado» y, en la reversión, «Limpio» |
| P-33 | C | UI | ídem | `LiveTextOfThePeralteIsPendingForModifiedAndDiscardDropsIt` | Texto vivo = pendiente; Descartar lo retira |
| P-33 | C | UI | `tests/RackCad.UI.Tests/Workspace/RackCadUpdateAllTests.cs` (existente) | `UpdateAllNamesTheDraftWithLiveTextOfThePeralteAndSendsNothingForAnyDraft` | Nombra el borrador y hace 0 peticiones |
| P-33 | C | UI | ídem | `UpdateAllTakesADraftModifiedOnlyInTheSourceOfThePeralte` | Entra en Actualizar todo |
| P-34n | C | UI | ídem | `UpdateAllRenewsOnlyAnAppliedDraftWithItsConfirmedAndKeepsEveryOther` (Theory: `Applied` con y sin `Confirmed`, `Failed`, `NotApplied`, `Cancelled`, `Unknown`) | Solo `Applied` con `Confirmed` → «Limpio» |
| P-34k | C | UI | `tests/RackCad.UI.Tests/Workspace/RackCadSelectiveInsertTests.cs` (existente) | `InsertViewWithAConfirmedRedrawRenewsWithZeroOrOneOfTwoViewsPlaced` (Theory: k = 0, 1) | Renueva |
| P-34k | C | UI | ídem | `InsertViewWithoutAConfirmedRedrawIsNotWrittenAndKeepsTheDraft` | No escrita; conserva |
| P-34l | C\* | UI | ídem | `AConfirmedFirstInsertionIsCleanWithTheNameOfTheDrawingAndTheNextUpdateCarriesItsOpening` | «Selectivo 1», «Limpio», Descartar literal, la Actualizar siguiente lleva `Opening` |
| P-34l | C\* | UI | ídem | `AWrittenFirstInsertionWithoutConfirmationStaysModifiedWithANoticeAndTheNextUpdateIsRefusedByR0` | `IsNewRack` falso; nombre, `_baselineName` y Descartar sin cambio; 0 escrituras |
| P-34l | C\* (control) | UI | ídem | `TheFirstInsertionOfTheOtherSystemsIsAcknowledgedAsToday` | Dinámico: igual que hoy |
| P-11 | C | UI | `tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkTests.cs` (nueva) | `EnterCommitsALiteralAReferenceOrAFormulaAndTheFieldShowsSourceExpressionAndEffective` (Theory) | Confirmación por Enter; fuente, expresión y efectivo visibles |
| P-11 | C | UI | ídem | `AReferenceChosenInTheListIsCommittedByIdentityEvenWithTwoVariablesOfTheSameName` | Homónimos por identidad |
| P-11 | C | UI | ídem | `ARenameOfTheVariableKeepsTheLinkAndShowsTheNewName` | Renombre |
| P-11 | C | UI | ídem | `ARackReferenceIsNotAdmittedAndAFailedDependencyIsNamed` | `Rack.*` rechazado; `DependencyFailed` con nombre |
| P-11 | C | UI | ídem | `ACommaSaysToUseTheDecimalPoint` | «usa punto decimal» |
| P-11 | C | UI | ídem | `AValidLiteralCommittedWithEnterOrLostFocusIsCommitted` (Theory: Enter, pérdida de foco) | Comprometido |
| P-11 | C | UI | ídem | `ALiteralRefusedByTheAdmissionStaysLiveModifiedAndBlocksUpdateInsertViewAndTheHeaderChange` (Theory: Enter, pérdida de foco) | Texto vivo, «Modificado», `CanUpdate`/`CanInsertView` falsos con «Peralte del poste: », cambio de cabecera rechazado |
| P-11 | C | UI | ídem | `EscapeRestoresTheCommittedTextAndClearsThePendingWithoutAsking` | Escape restaura sin consultar la admisión |
| P-11 | C | UI | ídem | `UnlinkingAHealthyLinkKeepsTheFullEffectiveAndABrokenOneIsRefusedToTheRepair` | Desvincular |
| P-32 | C | UI | ídem | `ANewRackOffersOnlyALiteralAndSaysItIsLinkedOnceInserted` | «Se vincula una vez insertado el rack» |
| P-32 | C | UI | ídem | `AfterTheFirstInsertionTheSameEditorStaysLiteralAndSaysToReopen` | «Para vincularlo, ciérralo y vuelve a abrirlo»; el tipo del campo no cambia |
| P-32 | C | UI | ídem | `ADuplicateAndATemplateOfTheLibraryOfferOnlyALiteral` | Solo literal |
| P-11 | C | UI | `tests/RackCad.UI.Tests/Workspace/SelectivePostPeralteLinkWindowTests.cs` (nueva) | `EnterAndTabInTheFieldCommitAsTheViewModelDoes` | Teclado real sobre la vista |
| P-11 | C | UI | ídem | `AClickOnAReferenceOfTheListCommitsItWithoutException` | Ratón en el popup |
| P-11 | C | UI | ídem | `ARefusalOfTheAdmissionKeepsTheTextInTheFieldAndTheControlRaisesRefused` | El control emite `Refused` |
| P-11 | C | UI | ídem | `EscapeInTheFieldRestoresTheCommittedText` | Escape en la vista |
| P-14 | C | UI | ídem | `AReferenceChosenWithTheMouseThatLeavesAMedioFrenteWithNoRoomIsRefusedWithoutException` | Ratón en la lista, rechazo de la guarda, sin excepción |
| P-15 | C | UI | `tests/RackCad.UI.Tests/Workspace/HeaderTypeRoundTripUiTests.cs` (existente) | `TheLinkedPeralteOfAStructuralSelectivoIsReadOnlyAndSaysThePostGivesIt` | Solo lectura con «Lo da el poste seleccionado» |
| P-15 | C | UI | ídem | `ChoosingStructuralWithTheMouseWithThePeralteLinkedIsRefusedAndTheItemIsTheSame` | Transición rechazada con ratón; mismo ítem, sin aborto |
| P-10 | C (control) | UI | `tests/RackCad.UI.Tests/Workspace/RackCadNewDraftsTests.cs` (existente) | `OpenAsNewDraftOfALibraryTemplateWithThePeralteLinkedOpensItsLiteralWithItsOwnNotice` | Literal guardado y aviso propio; el aviso de holguras no cambia |
| P-10 | C | UI | ídem | `OpenAsNewDraftRefusesAStructuralSeedWithTheEntryOfThePeralteWithTheExactReasonAndNoDraft` | «No se pudo abrir el diseño como borrador: » + motivo; sin borradores |
| P-24 (sitio 7) | C\* | UI | ídem | `OpenAsNewDraftDecidesTheNineCasesOfTheFormedOnlyRuleAsTheOtherSites` (Theory M1..M9) | Abre en M1..M7, no abre en M8 y M9 con el motivo de la regla |
| P-44 | K | UI | ídem | `DuplicarOfADraftWithThePeralteLinkedCarriesTheFullEffectiveAndNoLink` | Duplicar → `e` sin vínculo |
| P-19 | K | UI | `tests/RackCad.UI.Tests/PalletToleranceEditorTests.cs` (existente) | `LAS_HOLGURAS_SE_ENSENAN_Y_SE_GUARDAN_IGUAL_CON_EL_PERALTE_VINCULADO` | Holguras idénticas en el clásico con el peralte vinculado al lado |
| P-25 | C\* | UI | `tests/RackCad.UI.Tests/SelectiveClassicLinkedPeralteTests.cs` (nueva) | `SavingWithoutTouchingTheBoxKeepsTheLinkAndTheLiteralAndTheBoxShowsTheEffectiveWithThreeDecimals` | Vínculo y literal conservados |
| P-26 | C\* | UI | ídem | `AnIncompatibleValueInTheBoxRefusesTheWholeWriteWithAReasonThatPointsToTheWindow` | Rechazo total |
| P-26 | C\* (control) | UI | ídem | `TheExactEffectiveOrTheValueOfTheBoxIsAcceptedAndKeepsTheLink` (Theory: `e`, `R(e)`) | Aceptado |
| P-38 | K | UI | ídem | `AnEffectiveBelowHalfAThousandthShowsZeroAndTheClassicRefusesBeforeReconciling` | E-1: «0» y «Peralte de poste inválido.»; nada escrito |
| P-44 | K | UI | ídem | `TheLibraryArtifactOfTheClassicCarriesTheValueOfTheBox` | `FromEffective(BuildDesignForTest(…))` → `PostPeralte == R(e)` y JSON con `R(e)` |
| P-44 | K | UI | ídem | `SaveToLibraryOfTheClassicStillComposesBuildDesignThenFromEffective` | Guarda de texto sobre `SaveToLibrary_Click` (X-1) |
| P-47 | K | UI | ídem | `CustomizingTheCabeceraOfAnInheritingPostSeedsTheValueOfTheBoxAndThePostKeepsInheriting` | Semilla `R(e)` = 3.142; `PostPeraltes[i]` = 0 |
| P-47b | C\* | UI | ídem | `AfterCustomizingTheCabeceraTheWriteKeepsTheLinkAndThatPostIsDrawnWithTheFullEffective` | Lo que entrega el clásico, reconciliado y re-derivado (§7.3), da `e` = 3.14159 en ese poste |
| P-37 | C | UI | ídem | `AnotherLegitimateEditOfTheClassicIsDrawnWithTheFullEffectiveOfTheLinkedPeralte` | Asignación propuesta (§5 D-08) |
| P-44 | K | UI | `tests/RackCad.UI.Tests/Workspace/RackCadUtilitiesTests.cs` (existente) | `SaveToLibraryOfASelectivoEditorWithThePeralteLinkedWritesTheFullEffectiveWithoutTheLink` | `BuildSelectiveProject` → `PostPeralte == e`; JSON con `e` y sin `PropertyValues` |

### WP-F — Plugin

| P | Tipo | Proy. | Archivo | Método | Afirma |
|---|---|---|---|---|---|
| P-31 | K | Core | `tests/RackCad.Tests/Workspace/UpdateAllRunTests.cs` (existente) | `AVariablesStepThatFailsCommitsNothingAndLeavesEveryOtherItemNotApplied` | Commit 0; «Variables» `Failed`; el resto «No aplicado» |
| P-34f | K | Core | ídem | `OnlyAnAppliedSelectivoKeepsItsConfirmedAndEveryOtherOutcomeOrTheImportPassDropsIt` | Solo `Applied` conserva `Confirmed` |
| P-34g | C | Core | ídem | `TheSelectivoCaseOfUpdateAllConfirmsInsideTheTransactionAfterReReadingWithTheRegisterOfVariables` | Guarda de texto: mitad → propiedades → relectura → `ConfirmSelectiveWrite` → respuesta, dentro de la transacción |
| P-34g | C | Core | `tests/RackCad.Tests/Workspace/SelectiveRackDoorTests.cs` (existente) | `TheSelectivoApplyAdapterConfirmsAfterTheHalfThePropertiesAndTheReReadWithoutSerializingOrReconciling` | Orden en `WriteSelectiveDesign`; sin `Serialize`/`Reconcile` |
| P-46 | C\* | Core | ídem | `EveryCallerOfPlanSelectiveApplyPassesTheCatalogAndCallsTheHalfOnlyIfThePlanCanWrite` | RACKSELECTIVOAPLICAR (`RackCadRackDoorCommands.cs:366`) y Actualizar todo antes y dentro (`RackCadUpdateAllCommands.cs:210, :307`) pasan `catalog`; `if (!plan.CanWrite)` precede a la mitad |
| P-37 | C | Core | ídem | `TheActualizarHalfDrawsTheSystemDerivedFromTheReconciledEffective` | `ApplySelectiveEdit` usa el helper de §7.3 sin resolver vínculos (respeta `SelectiveEditorOpenTests.cs:469-479`) |
| P-34g | C | Core | `tests/RackCad.Tests/Workspace/SelectiveDoorInsertionTests.cs` (existente) | `TheSelectivoInsertAdapterConfirmsAfterTheReReadAndUsesTheMeasuredRedraw` | Insertar vista: relectura → `Confirm…` → respuesta; sin `blocks.Count - erased` (hoy en `RackCadRackDoorCommands.cs:483`) |
| P-34g | C | Core | ídem | `TheNewSelectivoAdapterConfirmsTheInsertionAfterTheReReadOfTheDispatch` | Nuevo: `ConfirmSelectiveInsertion` tras la relectura posterior al despacho |
| P-46 | C\* | Core | ídem | `InsertarVistaPassesTheCatalogToItsPlanAndCallsTheHalfOnlyIfThePlanCanWrite` | RACKSELECTIVOINSERTAR (`RackCadRackDoorCommands.cs:454`) |
| P-37 | C | Core | ídem | `TheInsertarHalfDrawsTheSystemDerivedFromTheReconciledEffective` | `InsertSelectiveViews` usa el helper de §7.3 (ver §5 D-11: exactamente 5 `return -1;`) |

### WP-X — transversal (P-24)

Todas C\*, en `tests/RackCad.Tests/SelectivePostPeralteApplicabilityTests.cs` (nueva, Core). El sitio 7 no es alcanzable desde Core
(§5 D-07): su matriz es la Theory de WP-E en `RackCadNewDraftsTests`, y aquí solo se guarda su texto.

| P | Tipo | Proy. | Método | Afirma |
|---|---|---|---|---|
| P-24 | C\* | Core | `LA_REGLA_DECIDE_LOS_NUEVE_CASOS_DE_LA_MATRIZ` (Theory M1..M9) | `Refusal(document)` incompatible solo en M8 y M9; `Refusal(FrameConstruction, linked)` coincide |
| P-24 | C\* | Core | `SITIO_1_EL_RESOLVEDOR_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA` (Theory) | M8 y M9 → `IncompatibleHeaderConstruction` con el motivo de la regla; el resto, su resultado vigente |
| P-24 | C\* | Core | `SITIO_2_LA_PUERTA_DE_SALIDA_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA` (Theory) | `Deny(motivo)` en M8 y M9 |
| P-24 | C\* | Core | `SITIO_3_EL_NUCLEO_DE_REPARACION_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA` (Theory) | `Blocked` con el motivo en M8 y M9 |
| P-24 | C\* | Core | `SITIO_4_EL_REESTAMPADO_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA` (Theory) | `Failure("No se crea la copia: …")` en M8 y M9 |
| P-24 | C\* | Core | `SITIO_5_EL_CAMBIO_DE_TIPO_DEL_BORRADOR_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA` (Theory) | Transición rechazada en M8 (M9 no se construye en un borrador; ver D-06) |
| P-24 | C\* | Core | `SITIO_6_EL_RECONCILIADOR_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA` (Theory) | `IncompatibleHeaderConstruction` sin documento en M8 y M9 |
| P-24 | C\* | Core | `LA_APLICABILIDAD_SE_EVALUA_SOBRE_EL_ENTRANTE_ANTES_QUE_CUALQUIER_OTRO_FALLO` | Con entrada rota en M8/M9, el motivo es el de §5.1 en los seis sitios; donde hay registro, su acreditación va primero |
| P-24 | C\* | Core | `GUARDA_UN_SOLO_ARCHIVO_TIENE_EL_PREDICADO_Y_LOS_SIETE_SITIOS_LO_INVOCAN` | El predicado solo en `SelectiveFormedOnlyBinding.cs`; los siete sitios lo invocan, incluido `RackCadWindowViewModel.Drafts.cs`; la UI no nombra el mapa |

## 3. Pines existentes de V5 §13 (verificados en c3fc7769)

### 3.1 Los siete pines que cuentan dos entradas — dueño WP-0 (RED en R-P02, GREEN en E)

| # | Archivo:línea verificado | Método | Qué cambia |
|---|---|---|---|
| 1 | `tests/RackCad.Tests/G10LegacyEditorCharacterizationTests.cs:95-102` (aserción :98) | `LEGACY_EDITOR_STILL_SERVES_THE_TWO_PRODUCTIVE_LINKED_PROPERTIES` | 2 → 3, token añadido; renombre (§2 WP-0) |
| 2 | `tests/RackCad.Tests/LinkedPropertyFoundationTests.cs:147-158` (:150) | `ElCatalogoProductivoDeclaraExactamenteLasDosPropiedadesDecididas` | 2 → 3; `IsKnown(postPeralte)`; renombre |
| 3 | `tests/RackCad.Tests/LinkedPropertyKernelTests.cs:625-634` (:630) | `EL_CATALOGO_PRODUCTIVO_DECLARA_LAS_DOS_PROPIEDADES_EN_ORDEN_DETERMINISTA` | 2 → 3, orden Ordinal; renombre |
| 4 | `tests/RackCad.Tests/MultiPropertyRealProofTests.cs:222-236` (candidato `postPeralte` en :230) | `EL_CATALOGO_PRODUCTIVO_ES_EXACTAMENTE_LAS_DOS_PROPIEDADES` | Oráculo con tres; renombre |
| 5 | `tests/RackCad.Tests/MultiPropertyRealProofTests.cs:788` | `ABRIR_CON_LAS_DOS_VINCULADAS_ENTREGA_DOS_ESTADOS_COMPLETOS` (:781) | `LinkedPropertyStates.Count` 2 → 3; renombre |
| 6 | `tests/RackCad.Tests/PalletToleranceRealProofTests.cs:156-166` (:165) y `:494-506` (candidato en :502) | `EL_ORACLE_PRODUCTIVO_COINCIDE_EXACTAMENTE_CON_EL_CATALOGO` + helper `ProductionTokens` | Oráculo con tres; Count 3 |
| 7 | `tests/RackCad.UI.Tests/Workspace/SelectiveDraftEditorEquivalenceTests.cs:170, 235, 435` | tres métodos (§2 WP-0) | Estados del borrador = los del clásico + el peralte literal |

### 3.2 §6.3: pines que pasan a adjuntar `Confirmed` — dueño WP-E

| Archivo:línea verificado | Contexto | Qué cambia |
|---|---|---|
| `Workspace/RackCadSelectiveWindowTests.cs:356-368` | `UpdateSendsCopiesWithTheFinalLinkedStatesLocksTheEditorAndTheAnswerMakesItClean` (:323) | La respuesta Written adjunta `Confirmed` para seguir «Limpio» y para que Descartar vuelva a lo escrito |
| `Workspace/RackCadSelectiveWindowTests.cs:97-101` | doble `AnswerLastSelectiveWrite(bool, string)` | Adjunta `Confirmed(write)` cuando `written` es true. Llamadas con true en el archivo: :356, :405, :424, :508, :635; directas con true: :353 (otro número) y :555 (Dinámico). Ver D-03 |
| `Workspace/RackCadUpdateAllTests.cs:190-197` | doble `Apply`: `UpdateAllApplied(true, null, Answer: RackDoorRules.AnswerForApply(…))` | La respuesta del Selectivo lleva `Confirmed` |
| `Workspace/RackCadUpdateAllTests.cs:543` | `Assert.Equal("Limpio", StatusOf(editor))` | Sigue «Limpio» solo con `Confirmed` |
| `Workspace/RackCadUpdateAllTests.cs:611` | `Assert.All(editors, e => Assert.Equal("Limpio", …))` | Ídem |
| `Workspace/RackCadSelectiveInsertTests.cs:96` | doble `AnswerLastSelectiveWrite(bool, string, string? name)` | Adjunta `Confirmed` (llamadas con true: :492, :496, :564, :814, :984) |
| `Workspace/RackCadSelectiveWindowGapTests.cs:72` | doble (llamada con true: :150) | Adjunta `Confirmed` |
| `Workspace/RackViewInsertPanelTests.cs:112` | doble | Adjunta `Confirmed` |
| `Workspace/RackCadVariablesPageTests.cs:111` | doble `AnswerLastSelectiveWrite(bool)` | Adjunta `Confirmed` |
| `Workspace/SelectiveWindowFixtures.cs` | helpers `Read` (:118), `SelectiveEditor` (:127) | `linkable` (por defecto `false`) y `Confirmed(write)` |

### 3.3 Firma de las mitades: siguen verdes sin editarse — dueño WP-F (las respeta al cambiar las mitades)

| Archivo:línea verificado | Método | Qué fija |
|---|---|---|
| `tests/RackCad.Tests/Workspace/SelectiveRackDoorTests.cs:333-342` | `RackEditarAndTheWindowShareTheExtractedActualizarHalf` (:329) | `internal static (int Redrawn, int Erased) ApplySelectiveEdit(`; una sola `SelectivePalletDesignStore().Serialize` (:339); los dos `return` |
| `tests/RackCad.Tests/Workspace/SelectiveDoorInsertionTests.cs:339-368` | `RackEditarInsertsThroughTheExtractedHalfAsBefore` (:335) | `internal static int InsertSelectiveViews(`; orden de pasos; **exactamente 5** `return -1;` (:368) |
| `tests/RackCad.Tests/LegacyViewPayloadCompositionCharacterizationTests.cs:29-31` | `SelectiveSerializesAuthoredOnceAndWrapsEverySiblingFromThatJson` (:24) | Firma y llamada; además :32-34 fijan `var updateDesignJson = new SelectivePalletDesignStore().Serialize(reconciled.Authored)` y un solo `Serialize` |
| `tests/RackCad.Tests/Workspace/SelectiveBatchInsertedViewDesignTests.cs:198-199` | `InsertarVariasGoesThroughTheOnePortOfInsertarAndSelectiveNewOnlyCreatesARack` (:190) | Llamada de RACKEDITAR y firma de `InsertSelectiveViews` |
| `tests/RackCad.Tests/LinkedPropertyViewPayloadTests.cs:257` | helper `EditInsertStatement` (usado por `GUARDA_INSERTAR_DURANTE_UNA_EDICION_PORTA_EL_AUTHORED_RECONCILIADO`, :220) | Firma de `InsertSelectiveViews` |

### 3.4 Guardas de texto vigentes que se respetan — dueño WP-F (Plugin); nadie las edita

| Archivo:línea verificado | Qué fija |
|---|---|
| `Workspace/SelectiveRackDoorTests.cs:325` | `WriteSelectiveDesign` no construye `new RackDesignWritten(…, true, …)`: `Confirmed` se añade con `with` sobre la respuesta de la regla |
| `Workspace/SelectiveRackDoorTests.cs:336` | RACKEDITAR llama `ApplySelectiveEdit(document, blockId, embed, saved, registry, window);` sin el parámetro nuevo |
| `SelectiveEditorOpenTests.cs:469-479` | `GUARDA_NI_PLUGIN_NI_UI_RESUELVEN_VINCULOS`: `RackSelectivoCommands.cs` y `RackSelectiveWindow.xaml.cs` sin `PropertyValues`, `SelectivePropertyValueDocument`, `VariableId`, `ToProjectVariables` ni `SelectiveEffectiveDesignResolver` |
| `Workspace/SelectiveDoorInsertionTests.cs:347-349` | RACKEDITAR llama las dos mitades con sus argumentos de hoy |
| `Workspace/SelectiveDoorInsertionTests.cs:368` | Exactamente 5 `return -1;` en `InsertSelectiveViews` |

### 3.5 Otros pines que cita la V5

| Archivo:línea verificado | Dueño | Qué cambia |
|---|---|---|
| `tests/RackCad.Tests/RegistryCommitAccreditationTests.cs:218` | WP-B (P-23) | `"RegistryCommit.Prepare(plan, lastRead, currentEntries)"` pasa a la llamada con catálogo |
| `tests/RackCad.Tests/Workspace/SelectiveRackDoorTests.cs:79-88` (`WriteOf`) | WP-D1 | Adjunta `read.Opening` (y ver D-05) |
| `tests/RackCad.UI.Tests/PalletToleranceEditorTests.cs:169-185, 253-261` | P-40 (WP-A) | Nada: se conservan |
| `LinkedPropertyEditSessionTests.cs:384-418`, `G10LegacyEditorCharacterizationTests.cs:67-93`, UI `LinkedPropertyEditorControlTests.cs:191-224` | P-42 (WP-C) | Nada: controles «sin delegado» |
| `tests/RackCad.Tests/ProjectVariablesConformanceTests.cs:223` (`NADIE_FUERA_DE_APPLICATION_TOCA_EL_MAPA_DE_VINCULOS`) | WP-E (sitio 7) | Nada: sigue verde (§5.1, sitio 7) |

## 4. Verificación del conteo

- **Identificaciones:** 61. Son P-01..P-47 menos P-21 y P-34 (45), más P-34a..n (14), más P-23j y P-47b (2). P-21 queda «absorbida en P-26/P-27», sin método.
- **Por identificación, contando una vez en cada columna las filas mixtas (P-18, P-27, P-31, P-45):** 51 conductuales (C y C\*) y 14 caracterizaciones (K). 51 + 14 = 65 = 61 + 4.
  - **C (36):** P-02, P-03, P-04, P-05, P-06, P-07, P-08, P-09, P-11, P-12, P-13, P-14, P-15, P-16, P-17, P-22, P-23j, P-28, P-29, P-30,
    P-32, P-33, P-34a, P-34b, P-34c, P-34e, P-34g, P-34h, P-34i, P-34k, P-34n, P-35, P-37, P-41, P-42, P-43.
  - **C\* (10):** P-01, P-20, P-23, P-24, P-25, P-26, P-34l, P-34m, P-46, P-47b.
  - **C\* / C (1):** P-10 (Core C\*, UI C).
  - **Mixtas con K (4):** P-18 (K en el resolvedor, C en la prueba real), P-27 (K holguras, C\* peralte), P-31 (C lote, K `UpdateAllRun`),
    P-45 (K censo y tabla, C\* rechazo).
  - **K puras (10):** P-19, P-34d, P-34f, P-34j, P-36, P-38, P-39, P-40, P-44, P-47.
  - Conductuales: 36 + 10 + 1 + 4 = 51. K: 10 + 4 = 14.
- **Métodos del mapa:** 211 filas. De ellas, 10 son métodos existentes que se modifican (los 9 del WP-0 y el pin :218 del WP-B); el
  resto son métodos nuevos. Los dobles y aserciones de §3.2 y el helper `WriteOf` no son filas. Por WP y tipo:

  | WP | Métodos | C | C\* | K |
  |---|---|---|---|---|
  | WP-0 | 9 | 9 | 0 | 0 |
  | WP-A | 28 | 11 | 10 | 7 |
  | WP-R | 23 | 12 | 9 | 2 |
  | WP-B | 27 | 5 | 22 | 0 |
  | WP-C | 7 | 7 | 0 | 0 |
  | WP-D1 | 33 | 21 | 11 | 1 |
  | WP-D2 | 10 | 8 | 2 | 0 |
  | WP-E | 55 | 35 | 12 | 8 |
  | WP-F | 10 | 6 | 2 | 2 |
  | WP-X | 9 | 0 | 9 | 0 |
  | **Total** | **211** | **114** | **77** | **20** |

  Los métodos marcados «(control)» están dentro de su tipo.
- **Cobertura:** cada una de las 61 identificaciones tiene al menos un método (P-24 sitio 2 se cubre con P-41 y `SITIO_2_…`).

## 5. Discrepancias con c3fc7769

- **D-01. `SelectiveDraftEditor.ChangeHeaderType` no existe.**
  - Hoy el cambio de tipo vive en la UI: `SelectiveEditorViewModel.cs:2418` (`_headerTypes.Choose(…)`), con `RackHeaderTypeMemory`
    en `:688`.
  - No hay clase Core de `ChangeHeaderType` (V5 P-15 «Core `ChangeHeaderType`»; WPS «la clase Core de ChangeHeaderType»).
  - Este mapa lo coloca en `*SelectiveLinkedPeralteDraftTests`.
- **D-02. `RackCadSelectiveWindowTests` no es `partial`** (`RackCadSelectiveWindowTests.cs:26`). La parcial `.I74` exige añadirlo.
- **D-03. «11 llamadas con `written: true`»** (§13): en `RackCadSelectiveWindowTests.cs` hay 5 `AnswerLastSelectiveWrite(true, …)`
  (:356, :405, :424, :508, :635) y 2 directas (:353, :555, esta de Dinámico). 11 es la suma de tres archivos: Window 5, Insert 5
  (:492, :496, :564, :814, :984) y Gap 1 (:150).
- **D-04. Pines de §6.3 que §13 no lista.** Por lectura (no ejecutado), afirman «Limpio», `IsDirty` falso o el nombre automático tras
  un Written o una primera inserción de Selectivo sin `Confirmed`:
  - `RackCadDrawingChangeTests.cs:845-847` (`ActualizarWithChangesAsks…`, :821) y `:982-984` (`EveryEditorViewAsksInline…`, :957).
    Son Theory sobre `Kinds`, que incluye Selectivo (:194).
  - `RackCadNewDraftsTests.cs:410-411, 426-427` (`InsertingOneDraftLeavesTheOthersAndTakesTheAutomaticName`, :395): el nombre tras
    `AnswerForNewRack` sin `Confirmed`.
  - `RackCadRackPropertiesTabTests.cs:211-214` (:198).
  - `RackCadSafetyPanelTests.cs:1115` (doble `WrittenSelective`) y `:1169-1171` (:1146).
  - `RackCadNewDraftPropertiesTests.cs:276-280` (:258), `:352-355` (:344) y `:445-447` (:415). Son Theory sobre `Systems`, que incluye
    Selectivo; dobles `Placed`/`Written` en :100-113.
  - `RackCadSelectiveInsertTests.cs:517-520` (:504) y `RackViewInsertPanelTests.cs:508-513` (:477): construyen `RackDesignWritten`
    directamente, sin pasar por el doble citado.
  - Dueño natural: WP-E. Hay que decidir si entran en su alcance.
- **D-05. `WriteOf` asume dos entradas** (`SelectiveRackDoorTests.cs:83-86`): literal = `Clearance ? VerticalClearance : PalletTolerance`.
  - Con E, el peralte literal recibe `PalletTolerance` (4.0 en el fixture, :31) en lugar de `PostPeralte` (3.0, :30).
  - El reconciliador escribe `CommittedLiteral` para todo final (`LinkedPropertyReconciler.cs`, `Apply`).
  - Puede poner en rojo pruebas ajenas a P-02 en el commit E. Hay que decidir si lo corrige el WP-0 (E) o el WP-D1.
- **D-06. La V5 no enumera los «9 casos» de P-24.** Tampoco lo hacen V2-V4, Discovery ni las decisiones.
  - La matriz M1..M9 de §1 es un supuesto derivado de §5.1: construcción × presencia de la entrada.
  - El sitio 5 recibe `Refusal(FrameConstruction, linked)`: M9 (entrada no interpretable) no se construye en un borrador, que no abriría.
  - Hay que ratificarlo antes del RED del WP-X.
- **D-07. El sitio 7 no es alcanzable desde Core.** `RackCad.Tests.csproj` solo referencia Domain y Application, y `CreateSelectiveDraft`
  está en `RackCadWindowViewModel.Drafts.cs:198`. El WP-X (solo Core) cubre los sitios 1-6 más la guarda de texto del 7; la matriz del
  sitio 7 va en WP-E.
- **D-08. P-37 «UI» no tiene WP** en el reparto: la lista de WP-E no la incluye. Se propone WP-E, en `SelectiveClassicLinkedPeralteTests`.
- **D-09. Llamadores de P-46.** Los de Actualizar todo están en `RackCadUpdateAllCommands.cs:210, :307`, y la V5 solo nombra
  `SelectiveRackDoorTests` y `SelectiveDoorInsertionTests`. Su guarda va en `SelectiveRackDoorTests`, leyendo los dos archivos.
- **D-10. Clases UI sin nombre en la V5:** P-14, P-30, P-32 y P-37. Se asignan a `SelectivePostPeralteLinkWindowTests`,
  `RackCadSelectiveWindowTests.I74`, `SelectivePostPeralteLinkTests` y `SelectiveClassicLinkedPeralteTests`.
  «…LinkWindowTests» se expande a `SelectivePostPeralteLinkWindowTests`.
- **D-11. Riesgo en pines «que siguen verdes».**
  - `SelectiveDoorInsertionTests.cs:368` exige exactamente 5 `return -1;` en `InsertSelectiveViews`. El rechazo por no poder re-derivar
    (§7.3) no puede añadir un sexto.
  - `SelectiveRackDoorTests.cs:339` y `LegacyViewPayloadCompositionCharacterizationTests.cs:32-34` exigen una sola `Serialize` y la
    sentencia `updateDesignJson` literal. El JSON persistido del informe debe reutilizarla.
- **D-12. Texto neutro de `PlanNewRack`.** La V5 dice que «pasa a ser neutro», pero no da el texto. Hoy es
  `SelectiveDoorInsertion.cs:103-104` («…tiene una holgura vinculada…»).
- **D-13. `ProjectVariablesConformanceTests`.** Lo cita §5.1 (sitio 7), pero no §13. Su guarda `:223` sigue vigente.
- **D-14. «Siete pines».** §13 da 6 viñetas y 9 líneas o rangos. Aquí: 7 pines (Multi :222 y :788 por separado; PalletTolerance, método
  y helper, como uno; UI, tres líneas en un pin), que son 9 métodos.
- **D-15. Rutas del WPS.**
  - `ProjectVariableMutationExecutor.cs` está en `src/RackCad.Plugin/` (sin subcarpeta).
  - `SelectiveAuthoredRestamp` está en `RestampResult.cs:57`.
- **Verificado sin discrepancia:**
  - todas las rutas de producto de §13;
  - `RackSelectiveWindow.xaml.cs:1219-1220`;
  - `SelectiveHeaderBatchPlanner.cs:167`;
  - `RackCadWindowViewModel.cs:508-511, 576-579, 903`;
  - `RackCadWindowViewModel.UpdateAll.cs:516-524, 735`;
  - `RackCadWindowViewModel.Selective.cs:95`;
  - las líneas de los pines de §3.
