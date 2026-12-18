# FOUNDATIONS — registro descriptivo de fundaciones

## Estado normativo

Este registro es metadata **descriptiva** materializada por I-56 y no crea politica. Workflow V2 esta
efectivo desde el 2026-09-17 ([WORKFLOW §11](WORKFLOW.md)). Nunca prevalece sobre los hechos del codigo
ni sobre un ADR aceptado o un Freeze integrado y sus enmiendas aplicables.

Quien consuma o extienda una entrada debe volver a verificarla en su base actual mediante
[DC-08](INITIATIVE_LIFECYCLE.md#4-discovery-core-y-expansiones). Todo desacuerdo activa
[EXP-01](INITIATIVE_LIFECYCLE.md#4-discovery-core-y-expansiones); el tratamiento completo de consumo,
discrepancias y cambios materiales vive en
[INITIATIVE_LIFECYCLE](INITIATIVE_LIFECYCLE.md#41-interaccion-con-foundations).

## Esquema de entrada

Cada entrada usa: `Name`, `Status`, `Authority`, `Persistence`, `Mutation contract`, `Extension point`,
`Decision source`, `Protecting tests`, `Known limitations` y `Last changed by`. `Status` es `STABLE` o
`SUPERSEDED -> <entry>`.

Una entrada solo puede ser `STABLE` cuando su fuente es un ADR aceptado o un Freeze integrado; el codigo
relevante existe; hay pruebas o guardas identificables; autoridad, persistencia, mutacion y extension
coinciden con el codigo actual; no queda una discrepancia de clase A abierta; y existe un punto de
extension declarado o un consumidor ajeno a la iniciativa que la introdujo.

## Entradas

Name: Rack Identity
Status: STABLE
Authority: `RackEmbedDocument.Id` es el GUID del rack logico; `Name`, nombre de bloque y `ObjectId` no lo sustituyen.
Persistence: `RackEmbedStore` serializa el sobre y `RackBlockData` lo guarda en el Xrecord de cada definicion; las vistas hermanas comparten `Id`.
Mutation contract: actualizar y agregar vistas conserva `Id`; crear o duplicar un rack independiente asigna uno nuevo.
Extension point: toda operacion que cree o relacione representaciones usa `RackEmbedComposer` y conserva o renueva `Id` segun la identidad resultante.
Decision source: [ADR-0009](adr/0009-identidad-guid-embebida-en-dwg.md).
Protecting tests: `RackEmbedDocumentTests`, `RackListBuilderTests`, `RackDuplicationPlanTests`, `SelectiveDuplicationFailClosedTests`.
Known limitations: un sobre legacy sin `Id` no permite inferir hermanas por nombre, geometria ni contenido.
Last changed by: I-51

Name: View Identity
Status: STABLE
Authority: una representacion se distingue por la definicion de bloque y su sobre `(Id, View, Section)`; la referencia solo la coloca.
Persistence: `RackEmbedDocument.View` y `Section` viajan con cada definicion junto al `Id` compartido y el diseño requerido para reabrirla.
Mutation contract: Actualizar redefine representaciones existentes; Insertar agrega una representacion ligada con el mismo `Id` y una vista/seccion propia.
Extension point: cada editor declara sus vistas admitidas y materializa una vista nueva desde un rack existente mediante el flujo de composicion y colocacion.
Decision source: [ADR-0010](adr/0010-actualizar-redibuja-insertar-liga-vistas.md), con identidad de [ADR-0009](adr/0009-identidad-guid-embebida-en-dwg.md).
Protecting tests: `RackEmbedDocumentTests`, `PersistenceReopenPreservationTests`, `SelectiveAuthoredBindingTests`, `DimensionViewsRestampTests`.
Known limitations: las capacidades multivista y el significado de `Section` dependen del sistema; varias referencias pueden compartir una definicion.
Last changed by: I-07

Name: RACKDUPLICAR / Restamp Identity
Status: STABLE
Authority: `RackDuplicationPlan` decide grupos e identidades nuevas; `RackEnvelopeRestamp.RestampEnvelope` aplica el mismo GUID al sobre y al diseño interior.
Persistence: el restamp conserva `View`, `Section`, `SchemaVersion`, `ExtensionData`, authored y bindings de cada sobre y cambia su `Id` y nombre logico.
Mutation contract: preflight y restamps se completan antes de escribir; cada destino usa una transaccion y falla cerrado sin identidad parcial.
Extension point: un nuevo kind implementa su restamp en `IRackKindHandler`; los comandos consumen el registro y el plan sin ramas paralelas por kind.
Decision source: Freeze integrado [I-51](initiatives/I-51-rackduplicar-multiples-origenes.md), apoyado por [ADR-0009](adr/0009-identidad-guid-embebida-en-dwg.md).
Protecting tests: `RackDuplicationPlanTests`, `SelectiveDuplicationFailClosedTests`, `DimensionViewsRestampTests`, `CustomPropertiesEnvelopeTests`.
Known limitations: selecciona solo referencias fisicas de Model Space; la atomicidad entre destinos es por destino, no por el comando completo.
Last changed by: I-51

Name: Project Variables
Status: STABLE
Authority: un `ProjectVariablesDocument` por DWG es la autoridad; `VariableId` identifica y `Name` solo presenta.
Persistence: `ProjectVariablesData` guarda `RACKCAD_PROJECT` como Xrecord del NOD; `ProjectVariablesStore` gobierna schema, lectura y JSON con extension data.
Mutation contract: `ProjectVariablesWorkspace` y el preflight acreditan registro y consumidores antes de una escritura confirmada; estados desconocidos o ambiguos fallan cerrado.
Extension point: nuevos tipos extienden `VariableTypes` y nuevas propiedades usan `PropertyId` y el descriptor vinculable, sin resolver referencias fuera de Application.
Decision source: [ADR-0034](adr/0034-project-variables-autoridad-drawing-level.md), enmendado por Freeze integrado [I-48](initiatives/I-48-generic-linked-property-editing.md).
Protecting tests: `ProjectVariablesDocumentTests`, `ProjectVariablesWorkspaceTests`, `ProjectVariablesConformanceTests`, `RegistryCommitAccreditationTests`.
Known limitations: el registro no ofrece control general de concurrencia entre preflight y commit; una relectura debe acreditarse por si misma.
Last changed by: I-48

Name: Shared View Foundation — AUTH-13 Authored Comparators
Status: STABLE
Authority: `RackAuthoredComparatorPorts` conserva AUTH-13 neutral. Selective delega a `SelectiveAuthoredAuthority.Resolve`; Dynamic, PushBack, Cantilever y Cabecera acreditan todas las hermanas raw antes de comparar y materializar. Los outcomes son `Single`, `Divergent` y `Unreadable`; Cama y factories genericas arbitrarias permanecen unsupported/fail-closed.
Persistence: no cambia formatos, DTOs, serializers ni stores. `RackAuthoredInput` transporta pertenencia exterior, snapshot completo, source y raw original de envelope/Design; el reader local cierra forma, schema y unknowns antes de cualquier mapper. Selective conserva su contrato historico; los otros Singles publican `DynamicRackDesign`, `PushBackDesign`, `CantileverLineDesign` y `RackFrameConfiguration`.
Mutation contract: la igualdad es tipada y no llama resolver ni catalogo; cada Single nuevo es profundo e independiente. AUTH-09 opera sobre una copia de trabajo y llama una vez a la autoridad vigente; AUTH-10 prepara el effective tipado sin re-resolver, y el effective nunca sustituye authored.
Extension point: consumidores usan el puerto concreto por kind y las seams AUTH-09/10 existentes, acreditan captura completa y conservan metadata del envelope y sus gates propios. No existe registry o conversor universal.
Decision source: Consensus Freeze V3 [I-58](initiatives/I-58-freeze-draft.md), Characterization V3 y [ADR-0044](adr/0044-hechos-neutrales-de-vistas-compartidas.md), sobre AUTH-13 de I-57.
Protecting tests: `I58F1CharacterizationTests`, `I58F1OracleChecks`, `I58F2ReaderTests`, `I58F2BoundaryTests`, `I58F2MaterializationTests`, `I58F3SeamTests`, `I58Conf58SchemaWhitespaceTests`, `SharedViewFoundationF5Tests`, `SharedViewFoundationF6Tests` y `SelectiveAuthored*`.
Known limitations: con PostPeralte global 0 conserva y compara cada Header persistible completo por orden, modulo y provenance, lo que puede producir Divergent conservador aunque el peralte efectivo coincida. CustomProperties mantiene autoridad separada. En Cantilever, membership exterior y `Line.Id` interior son distintos y no se corrige D58-CANT-ID/I-37. Cama, AUTH-15, captura AutoCAD, remedios de divergence y consumo I-55 G12 quedan fuera; G12 sigue bloqueado hasta integracion completa y tag `integration/I-58` valido.
Last changed by: I-58

Name: Shared View Foundation — AUTH-08 Placement Facts and AUTH-12 Block Requirements
Status: STABLE
Authority: `RackSourcePlacementCaptureAdapter` copia los valores AutoCAD a `RackSourcePlacementInput`; `RackSourceTransformClassifier` publica hechos neutrales AUTH-08. `RackViewPreparationAdapter.PrepareV2`, `RackHeaderPieceRequirementExtractorV2` y `RackHeaderBlockRequirementRoleClassifier` conservan la address tipada y producen requirements AUTH-12 por instancia. `AutoCadExternalLibraryBlockQuery` observa la biblioteca externa; `AutoCadLibraryBlockQuery` conserva la presencia V1 del dibujo activo.
Persistence: NONE. No hay schema, DTO persistido, serializer, store, Xrecord ni migracion nuevos; los carriers y facts viven solo durante preparacion, consulta y consumo.
Mutation contract: captura, clasificacion, extraccion, proyeccion y consulta son neutrales; no aceptan, rechazan, remedian ni colocan. Query e import permanecen ports separados; el importador V1 puede mutar el dibujo solo cuando su caller lo solicita, y la query V1 posterior sigue siendo la autoridad de presencia final en el dibujo.
Extension point: consumidores clasifican `RackSourcePlacementInput` con tolerancias explicitas, usan `PrepareV2`/`IRackPieceRequirementExtractor<TPayload>` para identidad por pieza/vista, y consumen `ILibraryPieceAvailabilityQuery` mas `LibraryPieceAvailabilityFlowV2` sin reconstruir desde strings, payloads o presencia del dibujo.
Decision source: Consensus Freeze V3 de [I-59](initiatives/I-59-proposal-v3.md), A-1, [ADR-0044](adr/0044-hechos-neutrales-de-vistas-compartidas.md), y las autoridades Shared View Foundation previas de I-57 para `RackViewAddress`, `RackViewPreparationAdapter`, `Transform2D`, `Point3D`, `Vector3D`, query/import V1 y `LibraryBlockRequirement`.
Protecting tests: `I59F2ContractTests`, `I59F2BoundaryGuardTests`, `I59F3ConsumerIntegrationTests`, `I59F3CorrectionTests`, `I59F4ConformanceTests`, `SharedViewFoundationF1CharacterizationTests`, `SharedViewFoundationF5Tests` y `SharedViewFoundationF6Tests`.
Known limitations: consumer policy queda fuera, incluidos Rigid, Orthographic, Relative Frame Window, accept/reject, remedy, anchor/placement, mensajes y transacciones. I-55 G14 no queda desbloqueado hasta integrar I-59, completar CI post-merge y verificar el receipt valido `integration/I-59`. AUTH-15 queda fuera. No existe persistencia I-59. V1 sigue coexistiendo. Presencia en el dibujo activo y presencia en la biblioteca externa son hechos distintos.
Last changed by: I-59

Name: Authored vs Effective
Status: STABLE
Authority: `SelectiveAuthoredAuthority` obtiene un authored logico por RackId; `SelectiveEffectiveDesignResolver` es el punto unico de authored + variables a effective.
Persistence: `SelectivePalletDesignDocument` conserva literales authored y `PropertyValues`; el diseño effective no reemplaza esos valores persistidos.
Mutation contract: hermanas ilegibles o divergentes y bindings rotos fallan cerrado; dibujo, preview y BOM reciben el effective resuelto.
Extension point: una propiedad nueva se registra mediante un descriptor y `PropertyId`; ningun consumidor calcula su effective por su cuenta.
Decision source: [ADR-0034](adr/0034-project-variables-autoridad-drawing-level.md), enmendado por Freeze integrado [I-48](initiatives/I-48-generic-linked-property-editing.md).
Protecting tests: `SelectiveAuthoredBindingTests`, `SelectiveEffectiveDesignResolverTests`, `SelectiveBomAuthorityTests`, `LinkedPropertyKernelTests`.
Known limitations: la autoridad authored estricta entre vistas esta implementada para Selectivo; no es una garantia general de todos los sistemas.
Last changed by: I-48

Name: Custom Properties
Status: STABLE
Authority: `CustomPropertiesDocument` identifica entradas por GUID; `RackCustomPropertiesAuthority` exige una coleccion coherente entre vistas hermanas.
Persistence: proyecto usa el Xrecord NOD `RACKCAD_CUSTOM_PROPERTIES`; rack usa JSON crudo en `RackEmbedDocument.CustomProperties`; ambos documentos versionan y preservan extension data.
Mutation contract: `CustomPropertiesMutations` produce documentos nuevos y `CustomPropertiesExecutor` preflights autoridad/estado fisico antes de confirmar escrituras.
Extension point: agregar metadata consume `CustomPropertiesWorkspace` y las mutaciones por `CustomPropertyId`; el sobre sigue sin interpretar el contenido.
Decision source: [ADR-0039](adr/0039-custom-properties-persistencia-autoridad.md).
Protecting tests: `CustomPropertiesStoreTests`, `CustomPropertiesMutationTests`, `CustomPropertiesAuthorityTests`, `CustomPropertiesCommitTests`, `CustomPropertiesEnvelopeTests`.
Known limitations: V1 admite solo valores string literales; identidad y nombres son locales a cada coleccion y no enlazan proyecto con rack.
Last changed by: I-54

Name: DimensionViews
Status: STABLE
Authority: `DimensionViewPolicy.EffectiveDetail` decide en Application si el detalle global aplica a Frontal, Lateral o Planta.
Persistence: `int? DimensionViews` vive en el diseño Selectivo, Dinamico y Push Back; ausencia/null conserva el comportamiento legacy y cualquier `int` presente vuelve exacto.
Mutation contract: editores, copias y restamps trasladan la politica; `Dimensions = None` siempre produce cero cotas y bits ajenos se preservan.
Extension point: un emisor de cotas consulta la regla pura con su `DimensionViewKind`; un tipo de vista nuevo debe definir su fallback legacy.
Decision source: [ADR-0035](adr/0035-visibilidad-de-cotas-por-tipo-de-vista.md).
Protecting tests: `DimensionViewPolicyTests`, `DimensionViewsLegacyJsonTests`, `DimensionViewsCopySitesTests`, `DimensionViewsPhysicalAndBomInvarianceTests`, `DimensionViewsRestampTests`.
Known limitations: no hay control por copia o seccion; builds anteriores pueden volver a mostrar cotas y algunos pierden el campo al re-guardar.
Last changed by: I-50

Name: Header Mutation / Reconciliation
Status: STABLE
Authority: `HeaderConfigurationSnapshot` captura authored; los planners Selectivo/Dinamico aplican taxonomias propias sobre `HeaderBatchPlan` y `HeaderBatchOutcome`.
Persistence: la configuracion copiada queda en los diseños de cada sistema; `RackModuleReconciliation` reconcilia overrides dinamicos por `ModuleId + Kind` tras reconstruir.
Mutation contract: preparar resuelve, normaliza y valida sin escribir; una firma stale rechaza antes de la primera asignacion y solo `Committed` permite un recompute.
Extension point: cada sistema aporta direcciones, planner, normalizacion y mutador propios; comparte snapshot, plan, outcome y codigos sin crear un ejecutor universal.
Decision source: [ADR-0037](adr/0037-reutilizacion-de-cabecera-por-copia-y-distribucion-por-lotes.md).
Protecting tests: `HeaderConfigurationSnapshotTests`, `HeaderBatchContractTests`, `SelectiveHeaderBatchPrepareTests`, `SelectiveHeaderBatchMutateTests`, `DynamicHeaderBatchPrepareTests`, `DynamicHeaderBatchReconciliationTests`.
Known limitations: Push Back conserva el contrato anterior de I-40 y no consume el lote comun; la reconciliacion dinamica depende de identificadores posicionales.
Last changed by: I-53

Name: Unknown-field Preservation in Persisted Envelopes
Status: STABLE
Authority: cada DTO participante conserva sus miembros JSON desconocidos mediante `[JsonExtensionData]`; el store o composer propietario decide su acarreo.
Persistence: `ExtensionData` existe en `RackEmbedDocument`, `RackProjectDocument`, `FlowBedDocument` y `LargueroDocument`, y en documentos posteriores que declaran el mismo contrato.
Mutation contract: rutas de re-guardado y `RackEmbedComposer` parten del documento fuente, conservan campos desconocidos y rechazan colisiones con miembros declarados.
Extension point: un DTO persistido nuevo declara schema, fallback legacy, extension data y pruebas de round-trip; toda reconstruccion acepta el documento fuente.
Decision source: Freeze integrado [I-11](initiatives/I-11-persistencia-uniforme.md), con reglas del miembro tipado de [ADR-0039](adr/0039-custom-properties-persistencia-autoridad.md).
Protecting tests: `PersistenceUniformityTests`, `PersistenceReopenPreservationTests`, `RackEmbedDocumentTests`, `CustomPropertiesEnvelopeTests`.
Known limitations: solo se preservan limites que declaran y acarrean extension data; un miembro conocido conserva su validacion tipada y no se degrada a metadata desconocida.
Last changed by: I-54

Name: Linked Properties
Status: STABLE
Authority: `SelectiveLinkedProperties` registra descriptores por `PropertyId`; `SelectiveLinkedPropertyKernel` comparte inspeccion, lookup y resolucion.
Persistence: el literal authored vive en su campo tipado del documento; `SelectivePalletDesignDocument.PropertyValues` guarda solo la fuente de cada propiedad vinculada, una referencia a `VariableId` o una expresion (I-49), con extension data por entrada.
Mutation contract: `LinkedPropertyEditSession` escenifica la edicion y `LinkedPropertyReconciler` aplica todos los estados sobre una copia y devuelve authored + effective o fallo sin resultado parcial.
Extension point: una propiedad Selectiva nueva agrega un `PropertyId` y un descriptor con lectura/escritura authored; UI y mutaciones consumen el mecanismo generico.
Decision source: Freeze integrado [I-48](initiatives/I-48-generic-linked-property-editing.md), sobre [ADR-0034](adr/0034-project-variables-autoridad-drawing-level.md).
Protecting tests: `LinkedPropertyFoundationTests`, `LinkedPropertyKernelTests`, `LinkedPropertyEditSessionTests`, `LinkedPropertyReconcilerTests`, `MultiPropertyRealProofTests`.
Known limitations: el catalogo actual contiene propiedades Selectivas; la concurrencia general entre preflight y commit queda fuera del contrato.
Last changed by: I-48

Name: Expressions
Status: STABLE
Authority: el motor de `src/RackCad.Application/Expressions` es el unico que analiza, enlaza, evalua y formatea expresiones. `BoundExpression` refiere simbolos por `SymbolId`, nunca por nombre; `RegistryEvaluation` evalua el registro de variables y conserva todas las causas de un fallo.
Persistence: no posee almacen. Una variable guarda su definicion en el registro del dibujo (`ProjectVariablesDocument`) y una propiedad vinculada guarda su expresion en su entrada de `PropertyValues`, las dos como arbol enlazado.
Mutation contract: el motor es puro. Una expresion que no se puede evaluar es un diagnostico y no un numero; escribir exige la acreditacion de quien la guarda.
Extension point: funciones por `FunctionRegistry`. Sintaxis, operadores e identidad textual solo cambian por Proposal.
Decision source: [ADR-0043](adr/0043-motor-expresiones-parametricas-causas-multiples-y-recuperacion-segura.md), aceptado por el Owner sobre Proposal V6 y sus enmiendas A1, A2 y A3-R2 (consenso correctivo) de [I-49](initiatives/I-49-motor-expresiones-parametricas.md); reemplaza a ADR-0041.
Protecting tests: `ExpressionSyntaxGrammarTests`, `ExpressionBinderTests`, `ExpressionEvaluatorTests`, `ExpressionRoundTripTests`, `ExpressionCoreGuardTests`, `LinkedPropertyExpressionAuthoringTests`.
Known limitations: `Length` es el unico tipo de variable; una escala, un conteo o un si/no no lo tienen. El motor si admite numeros sin unidad dentro de una formula.
Last changed by: I-49

Name: Agent Execution Protocol
Status: STABLE
Authority: `AUTOMATION_PLAN.md` §16 fija la ejecucion delegada (participantes, relevo, aceptacion A1-A8, identidad, conteo, verificacion de 14 comprobaciones y STOP); WORKFLOW §3 rige el relevo entre sesiones y AGENTS.md la evidencia.
Persistence: trafico transitorio en `artifacts/orchestration/` (ignorado por Git); custodia de JSON y MD en `docs/automation/evidence/<unit>-pilot/`; esquemas `rackcad-*/v1` en `docs/automation/agent-execution/schemas/`.
Mutation contract: las reglas cambian solo en AUTOMATION_PLAN §16 con sus autoridades; un esquema cambia por version nueva (`/v2`) con ADR o A-n; el catalogo de modelos es mutable con fuente y fecha, sin Freeze.
Extension point: entrada de catalogo; clase de tarea o perfil nuevo en `routing.md` o PROMPT_TEMPLATES §G, revisado por el Coordinator contra el Freeze §§4 y 7; version nueva de esquema; regla de §16 (Freeze de I-61 §15).
Decision source: [ADR-0046](adr/0046-protocolo-de-ejecucion-delegada-de-agentes.md) (aceptado) y Freeze de I-61 ([Proposal V9](initiatives/I-61-proposal-v9.md)).
Protecting tests: `AgentExecutionProtocolTests` (OBL-01..06 y OBL-11); `I61EditedRackNameTests`, `I61CamaEditWiringGuardTests` y `FlowBedEditorWindowTests.I61_P3` (piloto); controles nc1..nc4, OBL-08 y OBL-09 del piloto de G3.
Known limitations: independencia parcial de la verificacion con un Worker subagente; efecto de consumo del `service_tier` heredado UNKNOWN; Worker Codex con escritura UNKNOWN; recetas dependientes de Windows y del sandbox unelevated; nivel A, sin scripts; la medicion de procesos da falsos positivos por apps del host y otras sesiones; sin clase de routing para la sesion principal (seguimiento en ideas-futuras).
Last changed by: I-61

Name: Computed Parameters & Project Summary
Status: STABLE
Authority: `RackMetricIds` declara el catalogo cerrado de `MetricId` `(MetricScope, token)`; `RackMetricRequest` calcula las metricas `(Rack, *)` de UN RackId, y `ProjectPopulation.Evaluate` y `ProjectSummary.Evaluate` dan la poblacion cotizable (E1..E6) y el resumen `Full`, todos con la MISMA tabla de precedencia D-28 de `RackMetricOrchestrator`. `RackMetricProviderRegistry.Default` es el registro cerrado de providers de los seis kinds; solo el Selectivo declara `Supported`, sobre el fondo 0 del sistema resuelto. `RackOutputVerdict` compone la puerta de salida del Push Back, y `Rack.*` solo enlaza en `RackComputedExpressionContext`.
Persistence: NONE. No hay schema, DTO persistido, serializer, store, Xrecord ni migracion nuevos: resultados, poblacion, resumen y provenance viven solo en memoria. La tabla de namespaces persistidos de `PersistedBoundExpressionJson` sigue siendo solo `projectVariable`; leer `"Namespace":"rack"` da `PresentButUnreadable` y escribir un arbol con una referencia `rack` es un error de programacion que no escribe nada.
Mutation contract: read-only. Las peticiones son puras e inmutables y no escriben en el dibujo, el registro ni los racks; ningun consumidor escribe un rack a partir de un valor calculado. `Computed` es hoja y `RegistryEvaluation` y `DependencyGraph` la rechazan; el contexto calculado se construye con resultados terminados y evaluar nunca resuelve. Una referencia `rack` que no esta `Available` devuelve `ComputedReferencesNotAvailable` sin evaluar ni valor parcial, y un agregado es `Available` solo con la cobertura acreditada y todos sus miembros `Available`.
Extension point: una metrica nueva entra por el catalogo cerrado (`RackMetricIds`, token explicito) y por la declaracion de soporte y fase de cada provider del registro cerrado, con su propia autoridad. ID23 es la via por rack: `RackMetricRequest` y despues `RackComputedExpressionContext`, cuya construccion es hoy una costura interna que solo usan las pruebas. Los consumidores presentan `ProjectSummary` sin recalcular. Ofrecer `Rack.*` en otro consumidor exige demostrar una fase anterior e independiente, con prueba y una enmienda aprobada por Architect y Coordinator (D-14).
Decision source: [ADR-0049](adr/0049-parametros-calculados-namespace-rack-y-resumen-de-proyecto.md) (aceptado), sucesor parcial de [ADR-0043](adr/0043-motor-expresiones-parametricas-causas-multiples-y-recuperacion-segura.md), con el Freeze de I-63 ([Proposal V3](initiatives/I-63-proposal-v3.md), `f61d0aca`, blob `4d5dedce`) y sus enmiendas A-1..A-4.
Protecting tests: `ComputedParametersRackMetricIdsTests`, `ComputedParametersRackMetricRequestTests`, `ComputedParametersRackMetricProviderPurityTests`, `ComputedParametersPopulationTests`, `ComputedParametersPopulationGuardTests`, `ComputedParametersSymbols*Tests`, `ComputedParametersSummaryTests`, `ComputedParametersSummaryContextTests`, `ComputedParametersSummaryGuardTests`, `ComputedParametersSummaryPerformanceTests`, `ExpressionSymbolModelTests` y `PushBackBomCommandGuardTests`.
Known limitations: `Project.*` sigue reservado y no hay simbolos `project`. No hay adaptador productivo de AutoCAD ni de UI que capture la entrada o consuma el resumen; hoy el contrato de entrada lo construyen las pruebas, y el unico consumidor productivo es la puerta de salida del Push Back. El primer consumidor de `RackComputedExpressionContext` hereda O-G3-4: la procedencia del registro y la variable de proyecto fallida. R-14: en `Full`, los Selectivos excluidos o no colocados tambien reciben sus metricas D-28. Las opcionales O-G3-1..5 quedan diferidas en `docs/ideas-futuras.md`.
Last changed by: I-63

Name: Structural Analysis Model
Status: STABLE
Authority: `StructuralModelBuilder.BuildStructuralModel(source, scope, loads, profile, catalog)` es el unico productor del `StructuralModel` neutral en el codigo de producto y solo expone el modelo cuando el resultado es `Valid` (`Valid | Unsupported | Invalid | Unavailable`, `StructuralExportOutcome`); el tipo tiene constructor publico y `StructuralModelResult.Create` es publico (los usan pruebas y fixtures), y esa exclusividad no esta protegida por una guarda.
Persistence: ninguna; el modelo es derivado y regenerable desde el sobre del rack, el archivo de cargas, el perfil de materiales y el catalogo; nunca se guarda en el DWG ni es autoridad de producto.
Mutation contract: entradas de solo lectura; cualquier diagnostico bloqueante impide el modelo y el paquete; supuestos (`AnalysisAssumption`) con identificador y cargas solo desde el canal explicito `rackcad-structural-loads/v1` (`StructuralLoadFileReader`); huellas de fuente y de entrada (`StructuralFingerprints.Source`, `StructuralFingerprints.AnalysisInput`) deterministas.
Extension point: un sistema nuevo implementa `IStructuralModelSource` (precedente: `CantileverStructuralModelSource`, entrada `CantileverStructuralExport.Build`); `StructuralReadbackComparison.CompareReadbacks` compara lecturas de vuelta y volcados con su contrato; consumidor previsto fuera de I-65: la capacidad de ID30 (Freeze D-13).
Decision source: [ADR-0050](adr/0050-interoperabilidad-analisis-estructural.md) Decisiones 1, 2, 5, 6 y 8; Freeze integrado de I-65 (Proposal V3.1 D-02, D-05, D-10, D-10b, D-11, D-12, D-13).
Protecting tests: `StructuralAnalysisModelBuilderTests`, `StructuralAnalysisModelTests`, `StructuralAnalysisCantileverGoldenTests`, `StructuralAnalysisCantileverIdealisationTests`, `StructuralAnalysisCantileverBoundaryTests`, `StructuralAnalysisLoadFileReaderTests`, `StructuralAnalysisFingerprintTests`, `StructuralAnalysisCanonicalizerTests`, `StructuralAnalysisOutcomeTests`, `StructuralAnalysisSourceEntryTests`, `StructuralAnalysisComparisonVerdictTests`, `StructuralAnalysisComparisonRowTests`.
Known limitations: V1 cubre una estacion Cantilever de una cara (sin doble cara, `NegativeY`, inclinacion > 10 grados, C/L ni canales pareados); sin peso propio, combinaciones, momentos ni cargas distribuidas; equivalencia de transferencia, no validacion estructural (ADR-0050 D5, Q-O3); sin analisis ni resultados (D-14); la exclusividad de `BuildStructuralModel` como productor no esta guardada (una guarda seria seguimiento).
Last changed by: I-65

Name: Structural Analysis Units Boundary
Status: STABLE
Authority: el modelo de analisis guarda longitudes en pulgadas y fuerzas en libras-fuerza como cantidades tipadas (`StructuralLength`, `StructuralArea`, `StructuralForce`, `StructuralMomentOfInertia`); `ForceUnits` es el unico propietario de las unidades de fuerza y de la gravedad estandar; `MassUnits` es el unico propietario de la masa de libra.
Persistence: ninguna propia; la pulgada sigue canonica en producto, DWG, catalogos y persistencia (ADR-0005).
Mutation contract: cada proveedor convierte en un solo punto; una unidad desconocida falla cerrado; `StructuralSectionUnits` consume `MassUnits` con API y valores identicos bit a bit (Extends de ADR-0021 §10).
Extension point: una unidad de fuerza nueva se agrega solo en `ForceUnits` (simbolo, conversion y prueba); las longitudes siguen por `LengthUnits` (ADR-0040 D3).
Decision source: [ADR-0050](adr/0050-interoperabilidad-analisis-estructural.md) Decision 3; Freeze integrado de I-65 (D-03, A65-V2-07).
Protecting tests: `StructuralAnalysisUnitTests`, `StructuralAnalysisSourceGuardTests` (G4 sin literales de conversion; INV-16 propietario unico de lb y gn), `LengthUnitsAuthorityGuardTests`, `StructuralAnalysisLoadFileReaderTests`, `StructuralAnalysisRamElementsTranslationTests`.
Known limitations: el canal de cargas admite N, kN, lbf, kip y kgf; el modelo no representa masas ni momentos.
Last changed by: I-65

Name: Structural Analysis Provider Boundary
Status: STABLE
Authority: cada proveedor vive en `RackCad.Application/StructuralAnalysis/Providers/<Proveedor>/`; ningun tipo, identificador ni convencion de proveedor aparece fuera de esa carpeta en el producto, salvo el unico comando del Plugin que lo invoca (`RackRamElementsCommands`, lista de permiso de la guarda); el primer proveedor es RAM Elements (`RamBuildPackageFactory.CreateRamBuildPackage`, `RamDumpReader`, `RamTransferReaders`, `RamSectionMapReader`).
Persistence: el paquete de construccion (manifiesto, script de plantilla fija y archivo de cargas) se publica de forma atomica en una carpeta nueva (`StructuralPackagePublisher`); la tabla `assets/structural-analysis/ram-elements/section-material-map.json` es la unica fuente de nombres y perfiles del proveedor y una fila no verificada bloquea la exportacion; la tabla viaja junto al DLL del Plugin en la salida de compilacion (`Content` de `RackCad.Plugin.csproj`) y en el bundle del Autoloader (`Contents/structural-analysis/ram-elements/`, copiada por el target `AssembleAutoloaderBundle` y exigida por `deploy/verify-bundle.ps1` con igualdad SHA-256 frente a la fuente; R-D11, que revierte CD-I65-F4-10).
Mutation contract: sin exportacion parcial; nada se sobrescribe; el script de RAM no escribe antes de sus puertas de capacidad, modelo vacio y carga util, construye en `LB_IN`, lee de vuelta y escribe una sola lectura de vuelta por carpeta; no analiza ni guarda el modelo.
Extension point: un proveedor nuevo agrega su carpeta con traductor, fabrica de paquete y lectores, su comando en la lista de permiso y su propia guarda de identificadores (la guarda G1 vigente es especifica de RAM); un ensamblado propio solo si trae una dependencia binaria (ADR-0050 D4).
Decision source: [ADR-0050](adr/0050-interoperabilidad-analisis-estructural.md) Decisiones 4, 6 y 7; Freeze integrado de I-65 (D-01, D-06, D-07, D-08, D-09, D-13).
Protecting tests: `StructuralAnalysisSourceGuardTests`, `StructuralAnalysisPluginCommandGuardTests`, `StructuralAnalysisPluginCommandProductTableTests`, `StructuralAnalysisRamElementsGuardTests`, `StructuralAnalysisRamElementsHardeningGuardTests`, `StructuralAnalysisRamElementsPackageGoldenTests`, `StructuralAnalysisRamElementsPackageManifestTests`, `StructuralAnalysisRamElementsPackagePayloadTests`, `StructuralAnalysisRamElementsPackageTemplateTests`, `StructuralAnalysisRamElementsPackageValidationTests`, `StructuralAnalysisRamElementsPackageWriterTests`, `StructuralAnalysisRamElementsDumpReaderTests`, `StructuralAnalysisRamElementsDumpTemplateTests`, `StructuralAnalysisRamElementsMapReaderTests`, `StructuralAnalysisSectionMapVerifiedTests`, `StructuralAnalysisRamElementsAxesTests`.
Known limitations: la tabla no tiene atributo `-text`, asi que en un checkout de Windows con conversion de fin de linea la copia junto al DLL y la del bundle llevan CRLF (el contenido del blob aprobado salvo el fin de linea; el verificador del bundle compara con la fuente del checkout de compilacion; las huellas se calculan sobre filas canonicas; RD11-OBS-01, aceptada por el Owner con A65-RD11-01 = A); API `ramelements` 0.1.0 (puerta de capacidad); propiedades de seccion y material no legibles por la API (NOT_EVALUATED; dependen de la firma de ingenieria D-09 de F4-D); edicion formal del catalogo de RAM desconocida; el paso dentro de RAM es manual; la relacion volcado-sesion es operativa, no criptografica (A65-F4F-04).
Last changed by: I-65

Name: XLSX Native Table and PivotTable
Status: STABLE
Authority: `XlsxWriter.Build` es el unico escritor de los paquetes XLSX del producto; `XlsxPivotLayout` calcula las celdas previas de una tabla dinamica y `XlsxPivotParts` escribe su definicion.
Persistence: ninguna; el XLSX se escribe y ningun codigo de producto lo relee.
Mutation contract: puro y sin Excel. Una tabla sin datos conserva una fila en blanco; encabezados vacios o repetidos, una dinamica sobre una tabla inexistente o un campo inexistente lanzan `InvalidOperationException` y no se escribe archivo. La definicion de la dinamica no lista valores; Excel la reconstruye al abrir (`refreshOnLoad`). Misma entrada, mismos bytes.
Extension point: `XlsxSheet(name, rows, XlsxTableDefinition)` y `XlsxSheet(name, XlsxPivotDefinition)`. Consumidor: `ConsolidatedBomXlsxExporter`.
Decision source: [ADR-0051](adr/0051-exportacion-excel-nativa-sobre-la-plataforma.md); Freeze integrado de I-68 (Proposal V6).
Protecting tests: `ConsolidatedBomXlsxDetailTests`, `BomExcelPivotTests`, `BomExcelSystemMatrixTests`, `BomExcelCharacterizationTests`, `XlsxWriterTests`; humo en Excel real `docs/automation/evidence/I-68-smoke/Invoke-I68Smoke.ps1`, fuera de CI.
Known limitations: un campo de valor y disposicion compacta de dos columnas. Medido solo en Excel 16.0 build 20527. El refresco de apertura es asincrono, medido con Excel oculto: hasta que ocurre, los filtros no tienen valores. Validez real comprobable solo con Excel, fuera de CI.
Last changed by: I-68

Name: Linked Properties — extension de I-74 (`selective.postPeralte`)
Status: STABLE
Authority: extiende la entrada `Linked Properties` de I-48. El catalogo cerrado `SelectiveLinkedProperties.All` (`src/RackCad.Application/ProjectVariables/SelectiveLinkedProperties.cs`) gana una tercera entrada mecanica, `ProjectPropertyIds.SelectivePostPeralte` (`selective.postPeralte`, `VariableType.Length`), sobre `SelectivePalletDesignDocument.PostPeralte` (authored) y `SelectivePalletDesign.PostPeralte` (effective). El descriptor no decide la aplicabilidad: la decide la regla pura `SelectiveFormedOnlyBinding.Refusal` (`src/RackCad.Application/Systems/Selective/SelectiveFormedOnlyBinding.cs`), incompatible cuando la construccion es estructural (la ausencia cuenta como formado) y la entrada del peralte esta presente. Que un medio frente quepa lo decide `SelectiveSplitFitGuard` (`src/RackCad.Application/VentanaRackCad/SelectiveSplitFitGuard.cs`) sobre `SelectiveSegmentFit`.
Persistence: sin schema ni DTO nuevos; el vinculo es una entrada de `PropertyValues` con el token (V5 §3). `SelectivePalletDesignDocument.WithDesign` (`src/RackCad.Application/Persistence/SelectivePalletDesignDocument.cs`) devuelve un documento independiente del de entrada: mapa nuevo con el mismo comparador y orden, entradas nuevas con su `ExtensionData` copiado, `Expression` compartida por inmutable y `ExtensionData` raiz copiado. Conserva el literal authored de cada descriptor del catalogo con entrada presente, por presencia (`HasBindingEntry`), sin nombrar ninguna propiedad.
Mutation contract: `LinkedPropertyReconciler.Reconcile` (`src/RackCad.Application/ProjectVariables/LinkedPropertyReconciler.cs`) es puro: acredita el registro; aplica `SelectiveFormedOnlyBinding` al documento entrante antes de `WithDesign` y de los finales (`LinkedPropertyReconcileOutcome.IncompatibleHeaderConstruction`); aplica los finales declarados y resuelve. Regla de propiedad no declarada: una propiedad vinculada que el editor no declara es compatible solo con `v == e` exacto; la tabla `BoxValueProperties` tiene una sola entrada, `selective.postPeralte`, que admite tambien `v == R(e)` (`"0.###"` invariante leido con `LocalizedNumberParser`); otro `v` da `IncompatibleUndeclaredEdit` sin documento. `SelectiveFormedOnlyBinding` se invoca en el resolvedor (`SelectiveEffectiveDesignResolver.cs`), `RackOutputVerdict.cs`, `SelectiveLinkedPropertyKernel.cs`, `RestampResult.cs` (`SelectiveAuthoredRestamp`), `SelectiveDraftEditor.cs` (`ChangeHeaderType`) y el reconciliador, todos en `src/RackCad.Application`; la admision del borrador usa su forma para borrador (`SelectiveDraftEditor.AllPosts.cs`). El septimo sitio de V5 §5.1 es la apertura como borrador de una plantilla de biblioteca, en la UI (`src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Drafts.cs`), que invoca `SelectiveFormedOnlyBinding.Refusal(document)`. `SelectiveSplitFitGuard` la comparten el borrador (`SelectiveDraftEditor.AllPosts.cs`), R3 de `PlanSelectiveApply` (`RackCadRackDoor.cs`) y la propagacion (`RegistryCommit.Prepare`, `RegistryCommit.cs`).
Extension point: `LinkedPropertyEditSession` (`src/RackCad.Application/ProjectVariables/LinkedPropertyEditSession.cs`) gana una admision opcional, `Admission` (delegado `LinkedPropertyAdmission`), punto de extension M-06 (V5 §10): con admision se consulta una vez por cada confirmacion que llega a `CommitState`, y `TryStage` no devuelve `Ready`; sin admision la sesion no cambia, y asi la usa el clasico; desde el Lote 02 una sesion acreditada (tambien la del clasico con proyeccion) aplica el dominio de su propiedad (entrada siguiente), y solo la sesion sin acreditacion queda intacta. `TryUnlink` materializa el efectivo completo de una fuente sana y rechaza una rota o un literal. Una propiedad nueva sigue entrando por una entrada de catalogo; la tabla `R` solo crece si la Proposal de esa propiedad lo decide (V5 §7.2).
Decision source: Freeze integrado de I-74 Lote 01 ([Proposal V5](initiatives/I-74-proposal-v5.md), blob `69994eb2`), con E-1 y X-1 aceptadas en las [decisiones](automation/decisions/I-74.md) §11; extiende el Freeze integrado [I-48](initiatives/I-48-generic-linked-property-editing.md). Sin ADR nuevo (V5 §10).
Protecting tests: `PostPeralteRealProofTests`, `SelectiveAuthoredCarrierIsolationTests`, `LinkedPropertyUndeclaredEditTests`, `LinkedPropertyReconcilerTests`, `LinkedPropertyEditSessionTests`, `RegistryCommitAccreditationTests`, `MultiPropertyRealProofTests`, `StructuralRackEntryTests`, `SelectiveLinkedPeralteDraftTests`, `SelectivePeralteForAllPostsTests`, `SelectiveReconciledSystemTests` y `SelectiveWriteConfirmationTests`. La matriz M1..M9 de la regla en los siete sitios: `SelectivePostPeralteApplicabilityTests` (Core, con la guarda de fuente) y la Theory de `RackCadNewDraftsTests` (UI, sitio 7). UI: `SelectivePostPeralteLinkTests`, `SelectivePostPeralteLinkWindowTests`, `RackCadSelectiveWindowTests` (parcial `RackCadSelectiveWindowTests.I74.cs`), `SelectiveClassicLinkedPeralteTests` y los pines de §6.3 de `RackCadSelectiveInsertTests` y `RackCadUpdateAllTests`.
Known limitations: H-1, un estructural con el vinculo sano, es un estado terminal en la app (V5 §5.1). El clasico conserva el vinculo pero no lo crea, cambia ni quita; E-1 y X-1 son sus dos excepciones aceptadas (V5 §§7.4 y 7.6). Retecleando el valor mostrado se pierde precision (R-4). Un rack nuevo o duplicado solo admite literal (CD-I74-08) hasta el Lote 03 (entrada propia). La guarda no cubria `PalletTolerance` (EXP-08); lo corrige la extension del Lote 02 (entrada siguiente). Seguimientos H-1, R-6, EXP-08, el mapa vacio `{}`, la creacion parametrica y el hueco de la reparacion en lote en `docs/ideas-futuras.md`.
Last changed by: I-74 Lote 01 (`50bac487`)

Name: Linked Properties — extension de I-74 Lote 02 (holguras en la ventana; dominio como dato)
Status: I-74 Lote 02, pendiente de integracion. No es `STABLE`: su fuente es un Freeze que aun no esta integrado. Extiende la entrada anterior (I-74) y la de I-48 sin entradas nuevas de catalogo.
Authority: el dominio de cada propiedad es un dato de su descriptor, `SelectiveLinkedPropertyDescriptor.Domain` (`Positive` el peralte, `NonNegative` las dos holguras), y el juicio es la funcion pura `LinkedPropertyDomains.Accepts(dominio, valor)` = finito y (`> 0` o `>= 0`) (`src/RackCad.Application/ProjectVariables/LinkedPropertyDomains.cs`); el descriptor sigue sin reglas (ADR-0043 D2). Las etiquetas de una propiedad (titulo, forma con articulo, posesiva, indefinida y orden) salen de una sola tabla, `SelectiveLinkedPropertyLabels`. Que propiedades entran en el encaje de los medios frentes lo decide `SelectiveSplitFitGuard.Inputs` (`selective.postPeralte`, `selective.palletTolerance`). El valor de una propiedad en el borrador lo da el par `SelectiveDraftEditor.ValueOf`/`PutValue`.
Persistence: sin schema, DTO, tokens ni campos nuevos (V3 §3). Cambia la lectura: una holgura cuyo efectivo da 0 pasa de `RepairableDomain` a sana.
Mutation contract: el dominio viaja con la acreditacion (`LinkedPropertyOptions.ForProperty` y `LinkedPropertyAuthoringContext.Domain`) y lo aplican la inspeccion (`BindingInspection.cs`), la autoria (`LinkedPropertyExpressionAuthoring.cs`), la sesion acreditada (`LinkedPropertyEditSession`: efectivo de una referencia y `TrySelect`) y la admision del borrador (`SelectiveDraftEditor.AdmitLinked`); una sesion sin acreditacion no cambia. `SetLinkedSource` es atomica por propiedad. R3 (`RackCadRackDoor.PlanSelectiveApply`) y la propagacion (`RegistryCommit`: ambito por presencia de una entrada de `Inputs` en todo plan, disparo por el efectivo exacto de alguna de `Inputs`) recorren `Inputs`. `SelectiveDesignRead.LinkedOptions` (mapa por `PropertyId`) sustituye a `PostPeralteOptions`.
Extension point: lo reemplaza el Lote 03 (entrada siguiente): una propiedad nueva es una fila de `SelectiveLinkedProperties`, con su dominio, sus textos, su campo y, si entra en el encaje, su dato `Fit`. `SelectiveLinkedPropertyLabels`, `ValueOf`/`PutValue`, `LinkableFields` e `Inputs` se derivan de ella.
Decision source: Freeze de I-74-L02 ([Proposal V3](initiatives/I-74-L02-proposal-v3.md), Freeze `7e138a66`, blob acordado `4c7052b3`), con X-L02-1 aceptado en las [decisiones](automation/decisions/I-74-L02.md) §13. Sin ADR nuevo (V3 §10, ADR-0043 D2).
Protecting tests: `LinkedPropertyDomainTests`, `BindingInspectionDomainTests`, `LinkedPropertyExpressionAuthoringTests`, `LinkedPropertyTablesCensusTests`, `LinkedPropertyEditSessionTests`, `SelectiveLinkedHolguraDraftTests`, `SelectiveRackDoorTests`, `RegistryCommitAccreditationTests`, `MultiPropertyRealProofTests`, `ProjectVariablesBatchTests`, `UpdateAllRunTests`, `SelectiveWriteConfirmationTests`; UI: `SelectiveHolguraLinkTests`, `SelectiveHolguraLinkWindowTests`, `SelectiveClassicLinkedHolguraTests` y `RackCadVariablesPageTests`.
Known limitations: X-L02-1, el clasico escribe la holgura horizontal sin la guarda (V3 §7). Un rack nuevo o duplicado solo admite literal en las holguras (V3 §4.2) hasta el Lote 03. Seguimiento en `docs/ideas-futuras.md`.
Last changed by: I-74 Lote 02, pendiente de integracion

Name: Linked Properties — extension de I-74 Lote 03 (una fila por propiedad, familias de seguridad, rack nuevo)
Status: I-74 Lote 03, pendiente de integracion. No es `STABLE`: su fuente es un Freeze que aun no esta integrado. Extiende las dos entradas anteriores y reemplaza el punto de extension del Lote 02.
Authority: una propiedad vinculable es UNA fila de `SelectiveLinkedProperties`: identidad, tipo, dominio, destino (`SelectiveLinkedTarget.Rack` o `.Family`, union cerrada), textos, campo de la ventana y, si entra en el encaje, `Fit`. Todo son datos. `SelectiveLinkedValues` es el unico que localiza el destino y llama a los accesores. Las filas y los productos viajan juntos en `SelectiveLinkedContext`; sin productos, un vinculo de familia falla cerrado.
Persistence: sin schema ni DTO nuevos; tres tokens en `PropertyValues`: `selective.safety.topeSaque`, `selective.safety.desviadorLongitud` y `selective.safety.desviadorPrimerNivel`. Un rack nuevo con vinculos se inserta con su documento sellado.
Mutation contract: `LinkedPropertyReconciler` retira el elemento y su vinculo a la vez, solo con el final `LinkedPropertyEditState.Absent`; una mitad suelta se rechaza, tambien desde el clasico. `SelectiveOpeningObservation` da una entrada por fila con su destino, y R1 rechaza un elemento sustituido. `SelectiveDoorInsertion.PlanNewRack` y `PlanCopy` acreditan antes de insertar o duplicar, y la confirmacion compara el documento sellado y lo observado (`SelectiveAuthoredAuthority`).
Extension point: un parametro mas del rack, o de una pieza de seguridad unica de su familia, es una fila del catalogo y su caso en `LinkedPropertyContractCases`. Un tercer destino (por frente, fondo, nivel o poste) exige Proposal.
Decision source: Freeze de I-74-L03 ([Proposal V3-R1](initiatives/I-74-L03-proposal-v3.md), `9b907794`) con sus enmiendas [A-1](initiatives/I-74-L03-A-1.md), [A-2](initiatives/I-74-L03-A-2.md) y [A-3](initiatives/I-74-L03-A-3.md), y [ADR-0055](adr/0055-propiedades-vinculables-una-fila-validador-unico-e-insercion-acreditada.md).
Protecting tests: `LinkedPropertyContractTests` (la bateria: cada ruta, una vez por fila), `LinkedPropertyTablesCensusTests`, `SelectiveLinkedSourceGuardTests`, `SelectiveLinkedValuesTests`, `SelectiveLinkedRetirementTests`, `SelectiveTargetIdentityTests`, `SelectiveSafetyRowsRealTests`, `SelectiveLinkedFamilyDraftTests`, `SelectiveNewRackLinkedTests`, `SelectiveCopyPlanTests`, `SelectiveAuthoredAuthorityFormulaTests`; UI: `SelectiveLinkedSafetyPanelTests`, `SelectiveLinkedSafetyWindowTests`, `SelectiveClassicLinkedSafetyTests`, `RackCadLinkedInsertionTests`, `RackCadDraftReopenTests`.
Known limitations: una familia con dos piezas, o una pieza que el catalogo no conoce donde podria gobernar, no admite vinculo. Las plantillas de biblioteca se abren sin vinculos. Dinamico y Push Back siguen literales. El clasico conserva los vinculos de seguridad, sin crearlos, cambiarlos ni quitarlos.
Last changed by: I-74 Lote 03, pendiente de integracion

Name: Selectivo Change Review
Status: I-74 Lote 03, pendiente de integracion. No es `STABLE`: su fuente es un Freeze que aun no esta integrado.
Authority: `SelectiveChangeReview` (`src/RackCad.Application/Systems/Selective/SelectiveChangeReview.cs`) es el unico que compara un Selectivo antes y despues de un cambio y dice que es nuevo o ha empeorado. No tiene criterio numerico propio: compone el de cada dueno (`SelectiveSplitFitGuard`, `LinkedPropertyDomains`, `SelectiveCabeceraHeightReview`, `SelectiveDesviadorPlan`, `SelectiveParrillaPlan`).
Persistence: ninguna.
Mutation contract: es puro. Bloquean el encaje de los medios frentes y el dominio; las alturas, el claro de los desviadores y las parrillas solo avisan. Un aviso que no se puede medir lo dice y nunca impide escribir (CD-L03-82). Decide si un cambio se ESCRIBE; si un rack puede salir del programa lo decide `RackOutputVerdict`.
Extension point: una regla nueva es un valor de `SelectiveChangeRule` con su dueno y su severidad en la tabla de la Proposal §8.1; quien llama nunca elige la severidad.
Decision source: las mismas de la entrada anterior, §8 de la Proposal.
Protecting tests: `SelectiveChangeReviewTests`, `VariablesNoticesTests`, `RegistryCommitAccreditationTests`, `SelectiveCopyPlanTests`.
Known limitations: solo Selectivo (CD-L03-17). El editor clasico no lo usa (X-L02-1).
Last changed by: I-74 Lote 03, pendiente de integracion
