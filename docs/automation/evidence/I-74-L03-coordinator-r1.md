# I-74-L03 — Revisión del Coordinador del Discovery delta, ronda 1 (literal)

Transporte: subagente de Claude (`general-purpose`) con contexto propio, lanzado por la sesión del Implementador por orden del Owner
(«Sí, igual», decisiones §5). No escribió el Discovery. Encargo: actuar como Coordinator de Workflow V2 para la revisión de LIFECYCLE §4
(DC-01..09, EXP-01..09 incluidos los negativos, materialidad, arquetipo, D-L03-01..08 y la fidelidad de CD-L03-01..06), en solo lectura sobre
`D:/i74-l03` en `b10e5f34`, con el Lote 02 (`D:/i74-l02`) solo como referencia, verificando contra el código cada afirmación que sostiene algo.
Fin 2026-12-11 (UTC), sin escrituras. Lo que sigue es su respuesta final, sin cambios salvo `&lt;`/`&gt;` del transporte, restituidos como
`<`/`>`.

---

**Veredicto:** `CHANGES REQUIRED`. El Discovery no puede cerrar todavía (LIFECYCLE §4). En EXP-01 quedan abiertas contradicciones clase A que el delta da por cerradas. EXP-09 debió activarse. Faltan autoridades en DC-02 y lectores en DC-05. Y la unidad, tal como está agrupada, no cabe en 1-3 sesiones.

| ID | Disposición |
|---|---|
| CD-L03-07 | **DC-01..09.** DC-01, DC-03 y DC-04 se confirman en el código. El último salto de DC-04(c) pasa a MEASURED. **DC-02** omite cinco autoridades: ADR-0032 D9-D10 (autoridad por fondo y por (fondo, frente); herencia `<= 0`; `Height` se avisa y no se corrige), que es la misma omisión que CD-L02-01; ADR-0043 D11 (P24.9); ADR-0054 D4 (`RackOutputVerdict` es la única composición); `RackDesignValidation`; y la decisión 12 de I-64. La regla del descriptor es I-48 R-02, no G4B. **DC-03** omite el artefacto de biblioteca (línea 1.0, sin mapa), el cable de inserción (`NewRackRequest` lleva solo el diseño) y los respaldos legacy por fondo. **DC-04** omite exportar, abrir una plantilla y «Duplicar». **DC-05** no es un inventario: 16 archivos de Application leen `PropertyValues`. Entre ellos, `BomAuthoredAuthority` compara el mapa entre vistas, así que «el BOM usa solo el resuelto» es falso. El hueco `AuthoredCanonical` se cierra: la comparación es estructural e incluye el mapa por defecto. **DC-06** omite dos pines que deben quedar intactos: G10-Legacy («el clásico no gana función») y `NADIE_FUERA_DE_APPLICATION_TOCA_EL_MAPA_DE_VINCULOS`. **DC-08**: la UNKNOWN de I-48 se cierra. V8 no cambió desde `32e3750`, y el contrato registra el consenso y la aprobación del Owner sobre ese SHA |
| CD-L03-08 | **EXP-01: clase A, abierta.** Una contradicción querida que afecta algo consumido es A (precedente CD-L02-02); nombrar quién decide no la cierra. El Owner ya cerró con CD-L03-01: CD-I74-08, el no-objetivo «vincular un rack no insertado» (V5 §1), R0 de V5 §6.1 y la decisión 12 de I-64 para la ventana. **Siguen abiertas:** (1) ADR-0043 D11/P24.9, I-47 G15 y V5 §3 (la cita «V5 §71» es la línea 71 de §3): un ADR aceptado solo lo reemplaza otro ADR que acepte el Owner. (2) I-48 R-02 (catálogo cerrado, enumerable, del Selectivo, un campo por accesor) y CD-I74-04 (sin «framework de aplicabilidad»): decide Coordinator + Architect; el Owner, si el descriptor cruza sistemas. (3) CD-I74-05: Coordinator + Architect. (4) ADR-0032 D9-D10 y la preferencia CD-L02-19: Owner. (5) ADR-0034 §4 («`PropertyId` estable») frente a claves por posición que se reubican: la duda cuenta como A. **Clase B, confirmada por el Coordinator; falta el Architect:** FOUNDATIONS (I-74 «pendiente», I-49 sin entrada, `FOUNDATIONS.md:152`) y el estado del contrato de I-49 |
| CD-L03-09 | **EXP-02**: se mantiene, reformulada. Hoy cada regla tiene dueño; la ambigüedad la crea D-L03-02 al poner un «dueño de defectos» junto a `RackOutputVerdict` y `RackDesignValidation`. Salida: una tabla regla → dueño → llamadores → modo de fallo |
| CD-L03-10 | **EXP-03**: la negativa vale solo si DC-03 se completa. **EXP-04**: confirmada; se añaden los lectores de CD-L03-07 y `DispatchInsertion`, que comparten RACKNUEVO y RACKBIBLIOTECA. **EXP-05**: confirmada; se añaden «un vínculo nunca pasa a otro elemento» y la equivalencia legacy (K). **EXP-06**: confirmada. Pero los `<= 0` que significan automático o heredado son semántica decidida, no ajustes silenciosos. Además falta un caso: un vínculo que da 0 donde 0 es centinela pasa a «automático» sin aviso. **EXP-07**: confirmada; rige CD-I74-10. **EXP-08**: confirmada; se añade «Duplicar», que pierde los vínculos sin avisar |
| CD-L03-11 | **EXP-09 debió activarse.** M-05 «por duda» cuenta como UNKNOWN (precedente CD-L02-10). La cierro aquí: M-05 queda activado por evidencia (`RestampResult.cs:76`, `RackOutputVerdict.cs:170`, `BomAuthoredAuthority`) |
| CD-L03-12 | **Agrupación**: dentro de I-74, confirmada. **Unidad: corregida.** Cinco objetivos más un consumidor, con límites de rollback distintos (persistencia con lugar, inserción vinculada, cambio de ADR), no caben en 1-3 sesiones (WORKFLOW §2). Como referencia, el Lote 02 llevó dos propiedades y 21 archivos de `src`, y ocupó una noche. Hay que partirlo en unidades, cada una con su primer consumidor; la de lugar, después de la decisión del Owner |
| CD-L03-13 | **NEW ARCHITECTURE confirmado** (M-07, M-01 creador), con M-01..M-08 activados. M-02 añade el cable de inserción y la línea de las plantillas. M-03 añade «Duplicar» y los racks nuevos con vínculos. M-04 añade «número y aviso» y la severidad. M-08 añade ADR-0043 D11, ADR-0032 D9-D10, ADR-0034 §4, I-48 R-02, CD-I74-04 y V5 §§1, 3 y 6.1 |
| CD-L03-14 | **D-L03-01: ARCHITECT, con una parte OWNER-RESERVED.** La forma de la clave es técnica. Qué gobierna un vínculo por fondo («todos», cada fondo o solo los que heredan) y qué pasa al quitar o reordenar elementos es alcance (CD-L02-19) |
| CD-L03-15 | **D-L03-02: aceptada con condiciones (ARCHITECT).** El validador compone las reglas sin quitarles el dueño. Un centinela no es defecto. Corre también en la inserción vinculada. Ningún aviso pasa a bloqueo cuando un ADR dice avisar (ADR-0032 D9). Los bloqueos nuevos van al Owner |
| CD-L03-16 | **D-L03-03: OWNER-RESERVED**, mediante un ADR que reemplace en parte ADR-0043 D11. Debe decir qué literal viaja y qué hace un build anterior |
| CD-L03-17 | **D-L03-04: aceptada con condiciones (Architect + Coordinator).** Metadatos solo como datos; catálogo cerrado, fijado al compilar y del Selectivo; sin tipos de UI (precedente CD-L02-12). Un descriptor entre sistemas es OWNER-RESERVED |
| CD-L03-18 | **D-L03-05: OWNER-RESERVED.** Además contradice el contrato §1 y las decisiones §3, que mandan el fondo de tarima a la tanda 2. Recomiendo como primer consumidor propiedades por rack de la tanda 1 |
| CD-L03-19 | **D-L03-06: rechazada** tal como está (una unidad, una sola OV); ver CD-L03-12 |
| CD-L03-20 | **D-L03-07: aceptada con condiciones.** La prueba de contrato fija la lista exacta de tokens y muestra su RED. Los pines G10-Legacy y de conformidad no cambian. Los de plantillas cambian solo con el ADR de CD-L03-16 |
| CD-L03-21 | **D-L03-08: aceptada como regla** (LIFECYCLE §2), no como decisión del Owner. Tras integrar el Lote 02 se hace rebase y se repite DC-01..06. Consumir antes el Lote 02 sería un cambio de política: OWNER-RESERVED |
| CD-L03-22 | **CD-L03-01..06.** 01: fiel. 02: sostenida; acota el alcance y su consecuencia se mostró. 03: no cerrada, porque la pregunta no dijo que cambia un ADR aceptado; queda como preferencia. 04: preferencia; solo cubre altas, depende de CD-L03-14 y choca con «todos» (CD-L02-19). 05 y 06: bien dejadas abiertas; 05 es política de WORKFLOW, fuera de I-74. El supuesto de §3 cambia una preferencia del Owner: se le confirma |

**Condiciones para la Proposal V1:**
1. Revisar el Discovery delta según CD-L03-07..13, con EXP-01 reclasificada.
2. Hacer una sola ronda al Owner, con las consecuencias de cada opción: CD-L03-14, 15 (bloqueos), 16 y 18, el supuesto de §3 y la partición de CD-L03-12. Registrar las respuestas literales.
3. Redactar la V1 sobre una base con el Lote 02 integrado y con DC-01..06 repetidos. Hasta entonces, solo el Discovery y la ronda al Owner.
4. Preparar un ADR propuesto: autoridad del validador, vínculos con lugar y, si el Owner lo quiere, biblioteca con vínculos. El Owner lo acepta antes del Freeze.
5. La inserción vinculada es una escritura acreditada: preflight, re-acreditación en el commit (I-48 V8-R01) y una sola transacción (ADR-0034 §7). El documento se genera en Application y el clásico no gana funciones.
6. En el contrato: `consumes` con el Lote 02, y `extends` e `introduces` declarados (LIFECYCLE §4.1).
7. Medir el inventario de parámetros, con lugar, dominio y centinela de cada uno.
8. Ninguna contradicción A abierta; cada M-08 registrado en el Freeze.

**Verificado contra el código:**
- `SelectiveLinkedProperties.cs:23-56, 190, 218`: tres descriptores con accesores `double` por rack.
- `SelectiveEffectiveDesignResolver.cs:156-165`: un token desconocido da `UnknownPropertyId`.
- `SelectiveDoorInsertion.cs:117-129`, `RackCadRackDoorCommands.cs:556-567`, `RackViewBatchProducts.cs:35`: la petición lleva solo el diseño y el Plugin construye el documento con `From(design, rackId, rackName)`.
- `RackCadWindowViewModel.Drafts.cs:237-240, 471`: la copia se construye sin mapa, así que el aviso nunca se dispara.
- `SelectiveLibraryExport.cs:91`, `SelectiveLibraryExportTests.cs:110-112`: confirmado.
- `SelectiveSplitFitGuard.cs:142-153`: confirmado; el delta citaba 138-148.
- `LinkedPropertyReconciler.cs:120-121, 255`, `RegistryCommit.cs:333-339`: confirmado; `CheckUndeclared` compara un escalar.
- `SelectiveEditorViewModel.cs:606-610, 651-653, 779-783`, `RackSelectiveWindow.xaml.cs:464-468`, `VariablesPageViewModel.cs:1157-1160`, `RackCadRackDoor.cs:562-575`: confirmados.
- Pines `LinkedPropertyFoundationTests.cs:151`, `LinkedPropertyKernelTests.cs:631`, `G10LegacyEditorCharacterizationTests.cs:102-105`, `ProjectVariablesConformanceTests.cs:223-228`: confirmados.
- `SelectiveGeometryResolver.cs:75, 79, 115, 376`, `SelectivePalletDesignDocument.cs:75-76, 459`: los respaldos `<= 0`.
- `BomAuthoredAuthority.cs:72-75`; `RackDesignValidation.cs`.
- ADR-0043:826, ADR-0034:83, ADR-0032:144, ADR-0054:76; `I-48-proposal-v1.md:126-135`, `I-48-proposal-v2.md:122`.
- `git diff 32e3750 HEAD -- docs/initiatives/I-48-proposal-v8.md`: vacío.

## Ronda 2 (literal)

Transporte: subagente de Claude (`general-purpose`) nuevo, con contexto propio, mismas reglas (solo lectura); no escribió el Discovery ni su
revisión. Encargo: revisar la revisión 1 del Discovery delta (`5f812140`), la disposición de la ronda 1 y la ronda al Owner (decisiones §§6-7,
`552aae75`) y el contrato; verificar contra la base las tablas nuevas; decidir lo que la revisión le dejaba (ADR-0054 D4; I-48 R-02, CD-I74-04,
CD-I74-05); revisar la partición contra LIFECYCLE §2 y si el Discovery cierra. Fin 2026-12-11 (UTC), sin escrituras. Respuesta final, sin
cambios.

**Veredicto:** `ACCEPTED WITH CONDITIONS`. Acepto la revisión 1 como Discovery delta de U1 sobre `50bac487`, con las correcciones de abajo. El Discovery **no** se declara cerrado: quedan dos clases A que solo puede cerrar el Architect, la condición 3 y un toque al Owner.

| ID | Disposición |
|---|---|
| CD-L03-27 | **Condición 1 y CD-L03-07, 10, 11, 13: cumplidas, con correcciones.** R1-1, R1-2, R1-4, R1-6 y R1-9 coinciden con el código. **(a) R1-3.** El grep da 16 archivos, pero en dos el mapa solo aparece en un comentario (`BomAuthoredAuthority.cs:74`, `SelectiveLinkedProperties.cs:206`). `SelectiveFormedOnlyBinding` lo lee por `HasBindingEntry` (:47), y la lista nombra 15. Faltan los lectores que serializan el documento completo: `SelectiveAuthoredAuthority.Resolve` y sus llamadores (`ProjectVariableConsumerDiscovery.cs:150, 185`, `RackAuthoredComparator.cs:102`, `RackCadRackDoor.cs:555`, `ProjectVariablesWorkspace.cs:492`, `RecoveryAssessment.cs:101, 261, 308`). El BOM entra por `BomAuthoredAuthority.cs:112` → `SelectiveAuthoredAuthority.cs:152`, no por `:84`. La conclusión no cambia. **(b) R1-2.** La INFERENCE sobre «Duplicar» pasa a MEASURED. La copia usa solo `.Design` (`RackCadWindowViewModel.Drafts.cs:468-471`), la base también sale sin mapa (`SelectiveEditorViewModel.cs:1816, 1820-1822`) y se pierden los estados finales de la instantánea (`SelectiveDraftEditor.cs:1057`). **(c)** La petición de inserción es un tipo de UI (`ISelectiveEditOutcome.cs:54-61`, `RackInsertionRequest.cs:263-271`), y el pin de conformidad prohíbe nombrar el mapa fuera de Application. Por eso el cable lleva un documento opaco generado en Application; el Dinámico ya lo hace así con `SourceDesignJson` (`RackCadRackDoorCommands.cs:241-242`) |
| CD-L03-28 | **CD-L03-09 (R1-5): cumplida.** Verifiqué la tabla fila por fila. **Hallazgo 1:** confirmado (`RegistryCommit.cs:333-339, 446`; `LinkedPropertyExpressionAuthoring.cs:155, 175`; `BindingInspection.cs:493`). **Hallazgo 2: corregido.** Los predicados ya viven en Application (`SelectiveTopePlacement.cs:30`, `SelectiveDesviadorPlan.cs:123`, `SelectiveParrillaPlan.cs:126, 150`). En UI solo están la composición y el bloqueo (`RackCadSafetyPanel.cs:752-755, 821-828, 848-852`). Por tanto, D-L03-11 mueve composición (M-01), no predicados. **Hallazgo 4: pasa a MEASURED**, porque solo lo llaman `SelectiveDraftEditor.Cabecera.cs:129` y `SelectiveHeaderBatchPlanner.cs:188`. Pero «debe correr» no se sigue de CD-L03-23: subir una holgura a mano tampoco avisa hoy. Paridad estricta significa no avisar en ninguno de los dos caminos. Avisar en ambos es M-03, y la pregunta al Owner usó ese ejemplo como si ya avisara: **OWNER-RESERVED** |
| CD-L03-29 | **ADR-0054 D4 (hallazgo 3): clase B, confirmada por el Coordinator; falta el Architect.** La puerta de la ventana (`SelectiveDraftEditor.cs:1000-1001`) solo habilita «Actualizar» e «Insertar» (`SelectiveEditorViewModel.cs:858, 872`; `SelectiveEditorViewModel.Insert.cs:108`); no decide si el rack se cotiza. La puerta de D4 es la del BOM y la población (ADR-0053, alternativas y vigilancia, INV-27). La consumen `ProjectPopulation.cs:402` y los cuatro `KindHandler`. Ambas puertas llaman al mismo dueño de la regla (`SelectiveStructuralBeams.cs:42, 66-72`). Nacieron en I-72 junto con ADR-0054 (`d1d5c339`, `d7a91f8d`), y Dinámico y Push Back siguen el mismo patrón (`DynamicDraftEditor.cs:262`, `PushBackDraftEditor.cs:114`). **Regla para U1:** el validador llama a los dueños de cada regla y nunca compone un `RackOutputDecision` |
| CD-L03-30 | **I-48 R-02 y CD-I74-04: el Coordinator no puede cerrarlas solo.** Son cláusulas de Freezes acordados con el Architect (`I-48-proposal-v3.md:37`; V5 de I-74), y LIFECYCLE §6 exige Architect + Coordinator. Mi posición: los metadatos como datos inmutables (nombre, unidad, dominio, nota) no chocan con ninguna prohibición de R-02 (`I-48-proposal-v2.md:132-135`). En cambio, una aplicabilidad que sea un predicado sobre el diseño es un callback de negocio y choca con CD-I74-04: **A, abierta, decide el Architect.** Solo se activa si la seguridad sigue en U1. El Owner no hace falta mientras el descriptor sea solo del Selectivo y solo de longitudes |
| CD-L03-31 | **CD-I74-05: clase A.** El qué ya lo decidió el Owner (CD-L03-23); el cómo es del Architect. Siguen como invariantes del validador: `SelectiveSegmentFit` como dueño, comparación de la geometría anterior con la candidata, solo defectos nuevos y rechazo de toda la operación. Sustituir el disparador (`RegistryCommit.cs:446`, que el Lote 02 pasa a `Inputs`) cambia una cláusula congelada. Deciden Architect + Coordinator, sobre la base con el Lote 02 |
| CD-L03-32 | **Condición 7 (R1-7): cumplida para U1, con huecos.** Las líneas son exactas (`SelectivePalletDesignDocument.cs:63-65, 117, 640, 644-645, 651-652`). Faltan `PalletDepth` (:67, profundidad del fondo 0, que es U2) y `Quantity` (:633, un conteo). **La escala y las parrillas por nivel no son «medidas»**, y el contrato §3 excluye las variables que no son longitudes. D-L03-09 se reduce a formas de dominio sobre `Length` (entero, par, exclusión del centinela), expresadas como datos. Un segundo `VariableType` (`VariableType.cs:19-23`) queda fuera de U1; incluirlo es OWNER-RESERVED |
| CD-L03-33 | **Partición (CD-L03-26): con R1-7 completo, U1 no cabe en 1-3 sesiones.** Son tres fundaciones con límites de rollback distintos. El validador es M-01 sobre `RegistryCommit`, `RackCadRackDoor` y el borrador. Los campos generados tocan dos superficies (`SelectiveLinkedFieldItem` y el `DynamicFieldItem` del panel de seguridad). El cable de inserción es M-02. Como referencia, el Lote 02 llevó dos propiedades ya modeladas, 21 archivos y una noche, y D-L03-09..11 lo agravan. **Propuesta:** (a) sacar la escala y la cantidad, sin pasar por el Owner (CD-L03-32). (b) Primer consumidor: el saque del tope más la longitud y el primer nivel del desviador, que ejercen el centinela, el dominio entero y par, y la aplicabilidad. El ancho de parrilla, con su regla cruzada `TooMany`, pasa a la tanda 1: **OWNER-RESERVED**, porque reduce lo que decidió en CD-L03-26. (c) No partir más las fundaciones, porque cambiaría las tres unidades que eligió el Owner (OWNER-RESERVED) |
| CD-L03-34 | **Condiciones 6 y 8: no cumplidas.** El contrato sigue igual: `consumes` solo con el Lote 01; `extends`, `introduces`, arquetipo y materialidad vacíos. Su §3 no refleja la partición, y su §5 conserva como tanda 1 lo que ahora es el consumidor de U1. Siguen abiertas las A de CD-L03-30 y CD-L03-31 |
| CD-L03-35 | **R1-11: el Discovery no se cierra en esta ronda.** Además de la condición 3 (LIFECYCLE §2: tras integrar el Lote 02 se repiten DC-01..06 sobre la base nueva), quedan pendientes: las A de CD-L03-30 y 31 y las B de CD-L03-29 y de FOUNDATIONS/I-49, que esperan al Architect; y el toque al Owner de CD-L03-28 y 33. CD-L03-05 no bloquea U1. Confirmo para U1 el arquetipo NEW ARCHITECTURE y M-01..M-08 |

**Condiciones para la Proposal V1:**
1. Integrado el Lote 02, actualizar la base según WORKFLOW y repetir DC-01..06. Escribir la revisión 2 del Discovery con CD-L03-27..32.
2. Hacer ya, sin esperar al Lote 02, una consulta acotada al Architect: las A de CD-L03-30 (si la seguridad sigue en U1) y CD-L03-31, y las B de CD-L03-29 y de FOUNDATIONS/I-49. El Discovery cierra solo con su respuesta y sin ninguna A abierta.
3. Hacer una ronda al Owner, con las consecuencias de cada opción y sus respuestas literales: el consumidor acotado (CD-L03-33 b) y el aviso de alturas (CD-L03-28).
4. Poner al día el contrato: condición 6, §3, §5, arquetipo y materialidad.
5. Preparar el ADR propuesto (condición 4 de la ronda 1), reducido a U1: la autoridad del validador y el descriptor con metadatos. El Owner lo acepta antes del Freeze.
6. Mantener la condición 5 de la ronda 1, y añadir CD-L03-27 (c) y la regla de CD-L03-29.
7. Incluir un plan de gates con presupuesto por sesión. Más de tres sesiones es CHANGES REQUIRED.
8. Mantener la condición 8 de la ronda 1, con el M-08 de I-48 R-02, CD-I74-04, CD-I74-05, CD-I74-08, V5 §6.1 R0 y la decisión 12.

**Verificado contra el código (base `50bac487`), además de lo citado arriba:**
- Cable de inserción: `SelectiveDoorInsertion.cs:117-130`, `RackMenuCommands.cs:153, 210-215`, `RackViewBatchProducts.cs:28-35`, `RackBibliotecaCommands.cs:47`. Hay otro llamador, `RackCadRackDoorCommands.cs:240` (Dinámico), que no afecta al mapa del Selectivo.
- Biblioteca: `SelectiveLibraryExport.cs:84-93`; abrir una plantilla: `RackCadWindowViewModel.Utilities.cs:130-147`, `RackCadDrafts.cs:68, 77`, `RackCadWindowViewModel.Drafts.cs:205-240`.
- `AuthoredCanonical.cs` no tiene entrada para el Selectivo (Dynamic :29, Header :90, PushBack :161, Cantilever :238).
- Filas de R1-5: `SelectiveDraftEditor.cs:933-950, 1225-1241`, `SelectiveGeometryResolver.cs:39`, `SelectiveSegmentFit.cs:82, 136, 162`, `SelectiveDraftEditor.Splits.cs:46`, `SelectiveSplitFitGuard.cs:107, 142, 174, 192`, `SelectiveCabeceraAuthority.cs:54`, `SelectiveCabeceraHeightReview.cs:89, 187`, `RackOutputVerdict.cs:86, 170`, `RackCadRackDoor.cs:360-435`.
- R1-6: `SelectiveDraftEditor.cs:565, 663, 1100, 1166, 1211, 1217, 1390-1402`, `SelectiveDesviadorPlan.cs:326`.
- Normas: ADR-0032:138-145, 151, 157; ADR-0043:791, 825-828; ADR-0054:76; `RackDesignValidation.cs:24`; `ProjectVariablesConformanceTests.cs:223-227`; `construido.md:421`.
- El Lote 02 no es alcanzable desde `origin/main` (ref local). En `fb59d858`, `RegistryCommit` dispara por `Inputs` y la autoría usa `LinkedPropertyDomains.Accepts`.

## Ronda 3 (literal)

Transporte: subagente de Claude (`general-purpose`) nuevo, con contexto propio y solo lectura; no escribió el Discovery ni las decisiones.
Encargo: revisar la revisión 2 del Discovery delta y las decisiones §11 sobre `f95da012`, clasificar C-R2-1..C-R2-4, la pregunta expresa de
expansiones omitidas y si el Discovery puede cerrar. Corrió en paralelo con la consulta 2 del Architect, sin verla. Fin 2026-12-12 (UTC), sin
escrituras. Respuesta final, sin cambios.

**Veredicto:** ACCEPTED WITH CONDITIONS

| ID | Disposición |
|---|---|
| CD-L03-41 | **Condición 1 y CD-L03-27..32: cumplidas, con correcciones.** R2-1, R2-3 y R2-5 coinciden con el código en la muestra de abajo. Faltan tres cosas. **(a)** `ConfirmSelectiveInsertion` solo confirma la primera inserción si todos los estados son literales. Un rack nuevo con vínculos quedaría insertado pero sin confirmar. R2 no lo nombra, y V5 §6.3 falta en R2-4. **(b)** R2-4 omite tres cláusulas de la V3 del Lote 02: el no-objetivo «guarda de alturas» (§1), el rack nuevo solo literal (§4.2) y «la holgura vertical… no dispara nada» (§4.6). **(c)** R2 repite DC-01..06, pero LIFECYCLE §2 pide DC-07..09 siempre actuales |
| CD-L03-42 | **CD-L03-38: aceptada.** Es un cambio de política que podía decidir el Owner (CD-L03-21). El registro debe citar también LIFECYCLE §4.1 (una fundación solo es reutilizable si está integrada en `main`) y el Freeze que se consume: `7e138a66`, blob `4c7052b3` |
| CD-L03-43 | **CD-L03-39: correcta, pero incompleta.** Faltan cinco consecuencias. **(e)** Al integrarse el Lote 02, `main` avanza. READY, conformidad, Full, CI y OV del Lote 03 se repiten sobre el SHA nuevo (LIFECYCLE §9, WORKFLOW §§6 y 11.5). El diff de (c) informa, pero no traslada evidencia. **(f)** El Lote 03 contiene al Lote 02: integrarlo antes metería el Lote 02 en `main` sin su OV, y cualquier «otra orden» debe decírselo al Owner. Si el Lote 02 se retira, el Lote 03 se rehace sobre `main`. **(g)** Tras el Freeze, un cambio del Lote 02 que toque algo consumido exige una A-n y repetir los gates afectados, no solo DC-01..06. **(h)** Un defecto del Lote 02 hallado aquí se corrige en la rama del Lote 02. **(i)** FOUNDATIONS no puede dar por integrado el Lote 02 hasta que lo esté |
| CD-L03-44 | **CD-L03-40: lectura correcta, con límites.** Cubre solo esta unidad (U1), no U2, U3 ni las tandas. La implementación empieza tras el Freeze. Si se llega a READY FOR OWNER VALIDATION antes de integrar el Lote 02, hay que avisar al Owner de que esa OV se repetirá por (e) |
| CD-L03-45 | **C-R2-1: clase A.** Acepto que el aviso no entre en el ámbito ni en el disparo de `RegistryCommit`. La V3 §8 y la prueba `:508` quedan intactas, pero §§1 y 4.6 cambian y van al M-08. **«Solo en vista previa» no basta:** la huella de `PlanWrite` cubre el registro, no los racks, que se releen al escribir. Una función pura de Application calcula el aviso sobre el plan que se va a escribir. La vista previa usa la misma función, y la respuesta de la orden lo lleva (ventana, inserción, «Variables», «Actualizar todo»). Hoy ni la página Variables ni `PlanWrite` reciben el catálogo de productos. Sin catálogo se dice «no se pudo comprobar», sin bloquear. «A mano» es la ventana; el clásico no cambia (ADR-0052) |
| CD-L03-46 | **C-R2-2: clase A.** Acepto la clave de familia como dato y el lector de Application con el catálogo como argumento. **El censo está incompleto.** Son ocho recorridos del catálogo, no seis: faltan `WithDesign`, que congela el literal, y `CheckUndeclared`. También usan los accesores, sin recorrer, el resolutor, `Preflight`, `ProjectVariablesBatch`, `ProjectVariablesWorkspace`, la puerta y el borrador. **El costo no está medido:** el resolutor efectivo no recibe catálogo y tiene 18 llamadas en 9 archivos, dos de ellos del Plugin (BOM y proyección). **«Ausente» debe ser un estado observado, no una entrada omitida.** Si se omite, R0 rechaza vincular el saque de un tope añadido en el mismo borrador |
| CD-L03-47 | **C-R2-3: B confirmada. C-R2-4: B confirmada**, con el límite de CD-L03-43 (i) |
| CD-L03-48 | **EXP que debieron activarse (LIFECYCLE §4).** **EXP-07:** `feature/selectivo-mezzanine` (I-75, reclamada el 2026-12-11) no consta en la evidencia §2, en el contrato ni en R2. Toca `SelectivePalletDesignDocument`, `SelectiveDraftEditor`, `SelectiveEditorViewModel`, `SelectiveStructuralBeams` y los dos llamadores de la revisión de alturas. Añade además una «cabecera tipo» que esa revisión tendría que cubrir. **EXP-04, reabierta:** el lector con catálogo cambia el contrato del resolutor, que consumen BOM, métricas y proyección. Salida: tabla consumidor → de dónde sale el catálogo → qué hace sin él. Autorizo ambas, acotadas a eso |
| CD-L03-49 | **Dominio nuevo: riesgo de fallo silencioso (M-04).** `Accepts` termina en un ternario: un tercer valor del enum se juzgaría como `> 0`. Tres textos tienen la misma forma binaria. La V1 exige una decisión exhaustiva que falle cerrada |
| CD-L03-50 | **Cierre: sí, el Discovery puede cerrarse** cuando el Architect cierre C-R2-1 y C-R2-2 y un addendum breve registre CD-L03-41 (a)-(c) y CD-L03-48. No pido otra ronda: lo comprobaré al revisar la V1, salvo que el addendum descubra otra clase A. **Confirmo NEW ARCHITECTURE y M-01..M-08.** M-05 no queda acotado al predicado del desviador: incluye el resolutor |

**Condiciones para la Proposal V1:**
1. Cerrar el Discovery según CD-L03-50 y completar las decisiones §11 con CD-L03-42..44.
2. Actualizar el contrato: `extends` con la extensión del Lote 02, que U1 reemplaza, y `conflicts_with` con I-75. La unidad que integre segunda repite DC-01..06 en lo que se cruza.
3. Incluir la tabla de EXP-04. Para cada lector y escritor, distinguir familia ausente, catálogo indisponible, centinela y vínculo inválido (AR-L03-01). Sin catálogo, un rack con vínculo de seguridad falla cerrado.
4. Especificar el aviso de alturas: función única, portador en cada camino, comparación antes y después, y si cubre solo la severidad `Severe` o también `Informative`. Mantener las obligaciones de AR-L03-02.
5. Inserción vinculada: escritura acreditada en una sola transacción, documento opaco generado en Application y nueva regla de `ConfirmSelectiveInsertion`.
6. M-08 completo: I-48 R-02, CD-I74-04, CD-I74-05 (según la V3 §11), CD-I74-08, V5 §§1, 6.1 y 6.3, V3 §§1, 4.2 y 4.6, y la decisión 12.
7. El validador llama a los dueños de cada regla, nunca compone un `RackOutputDecision` y no crea bloqueos que la mano no tenga.
8. Dominio exhaustivo (CD-L03-49), con su RED, y el mismo predicado manual del desviador.
9. Plan de gates de **tres sesiones como máximo**, con presupuesto por sesión que incluya el paso del catálogo. Si no cabe, es CHANGES REQUIRED; reducir el consumidor es OWNER-RESERVED.
10. ADR propuesto (autoridad del validador y descriptor con metadatos y familia), aceptado por el Owner **antes** del Freeze.
11. Ninguna clase A abierta. Los pines G10-Legacy, el de conformidad del mapa y `RegistryCommitAccreditationTests:508` no cambian.

**Verificado contra el código** (`f95da012`; `git diff fb59d858 f95da012 -- src tests` vacío; 21 archivos de `src` sobre `50bac487`):
- Ámbito y disparo: `RegistryCommit.cs:157-167, 336-342, 372-383, 451-456, 482-509`; `SelectiveSplitFitGuard.cs:105-119, 169-175`; `RegistryCommitAccreditationTests.cs:508-522`; V3 §§1, 4.2, 4.6, 8 y 11.
- Dominios: `LinkedPropertyDomains.cs:28-45`; textos binarios en `LinkedPropertyEditSession.cs:597`, `SelectiveDraftEditor.AllPosts.cs:237`, `SelectiveLinkedFieldItem.cs:372`.
- Centinelas: `SafetySelectionDocuments.cs:71, 124-127`; `SelectiveTopePlacement.cs:30-31`; `SelectiveDesviadorPlan.cs:123-131, 145-146, 325-326`; `SelectiveRackDefaults.cs:98-104`; `PushBackDiverterPlan.cs:258-263`.
- Familia: `SelectiveSafetyFamilies.cs:37-61`; `SelectivePalletDesignDocument.cs:630-652, 748-749`. `SafetyElements` no aparece en `ProjectVariables/` ni en `Persistence/`.
- Recorridos del catálogo: los seis de C-R2-2, más `SelectivePalletDesignDocument.cs:387-393` y `LinkedPropertyReconciler.cs:246-254`.
- Otros accesos: `SelectiveEffectiveDesignResolver.cs:95-97, 184`; `LinkedPropertyReconciler.cs:312`; `ProjectVariableMutationPreflight.cs:420, 574, 663`; `ProjectVariablesBatch.cs:450`; `ProjectVariablesWorkspace.cs:575`; `RackCadRackDoor.cs:421, 439`; `SelectiveDraftEditor.cs:1258`.
- Resolutor sin catálogo: `RackMetricRequest.cs:87` (resuelve antes de comprobar el catálogo, `:93`), `SelectiveKindHandler.cs:70`, `RackProjectionKindSessions.cs:279`.
- Puerta: R0 y pertinencia, `RackCadRackDoor.cs:390-393, 464-478`; confirmación de inserción, `:555-564`, llamada en `RackCadRackDoorCommands.cs:566-580`; `SelectiveDoorInsertion.cs:126-130`.
- Aviso: `SelectiveCabeceraHeightReview.cs:89-129`, con llamadores `SelectiveDraftEditor.Cabecera.cs:129` y `SelectiveHeaderBatchPlanner.cs:188`; `RackCadVariablesDoor.cs:84-85, 94-118`; `VariablesPageViewModel.cs:960-972`; `RackCadUpdateAll.cs:241` (ya tiene `Warning`).
- «Duplicar»: `RackCadWindowViewModel.Drafts.cs:468-471`; `SelectiveEditorViewModel.cs:1858-1864`.
- I-75: `git diff origin/main...origin/feature/selectivo-mezzanine` (`a2a450cd`). La fusión de prueba con `f95da012` solo da conflicto en `docs/ROADMAP.md`.

## Ronda 4 (literal)

Transporte: subagente de Claude (`general-purpose`) nuevo, con contexto propio y solo lectura; no escribió la Proposal. Encargo: revisar la
Proposal V1 (blob `b83facc2`), el ADR-0055 propuesto y la revisión 3 del Discovery sobre `486893b5`; comprobar las once condiciones de la
ronda 3; cerrar o no C-R3-1 y C-R3-2; alcance y materias del Owner; gates y OV. Corrió en paralelo con la R1 del Architect, sin verla. Fin
2026-12-12 (UTC), sin escrituras. Respuesta final, sin cambios.

**Veredicto:** ACCEPTED WITH CONDITIONS

La arquitectura se sostiene, pero la V1 no se congela: faltan una V2 con estas correcciones, el Architect `AGREED` y la respuesta del Owner.

| ID | Severidad | Disposición |
|---|---|---|
| CD-L03-51 | Alta | **C-R3-1: cerrada por mi parte; falta el Architect.** Mi condición 5 pedía «una sola transacción» y eso no vale para insertar: ADR-0034 §7 rige el cambio de una variable e I-55 prohíbe una transacción externa. Queda así: una acreditación y un documento sellado, en la misma orden y antes de la primera vista; todas las vistas lo llevan y la confirmación lo relee. La V2 dirá cómo llega el sello a la confirmación: `DispatchInsertion` no devuelve nada y resuelve el nombre dentro |
| CD-L03-52 | Media | **C-R3-2: cerrada, con una corrección.** Autorizo pasar los pines de cuenta de tres a seis en un commit RED propio. No son siete: el Lote 02 añadió tres que §13 no lista (`LinkedPropertyDomainTests:26`, `SelectiveWriteConfirmationTests:179`, `SelectiveHolguraLinkTests:820-831`). En el G10-Legacy cambian solo la cuenta y la lista, y sigue contando; `:113-141` queda intacto |
| CD-L03-53 | Alta, **OWNER** | «Duplicar» e insertar se niegan si un vínculo no se puede acreditar. El Owner decidió «número y aviso» para la «plantilla o copia» que llega a un dibujo sin la variable (CD-L03-03, CD-L03-25). La plantilla es de U3; para la copia, la V1 hace lo contrario sin decirlo. Pregunta 1 |
| CD-L03-54 | Alta | **Paridad de §4.5 incompleta**; U-09 y P-L03-17 no se cumplirían. La holgura vertical también mueve el claro entre desviadores, y la horizontal puede dejar celdas sin parrilla, que el panel avisa. Añadir ambos avisos; omitir el de parrillas recorta CD-L03-23 y sería del Owner |
| CD-L03-55 | Media, **OWNER** | El aviso de alturas corre ante **cualquier** edición a mano que cambie el sistema resuelto; CD-L03-37 solo habló de la holgura vertical. Incluir `Informative` es fiel a D9, pero §4.1 dice solo «baja»: unificar con §8.3. Pregunta 2 |
| CD-L03-56 | Media | **M-08 incompleto.** §6.3 renueva las opciones del editor de un rack nuevo y CD-I74-07 dice «sin refresco ni rebase semántico». Acepto la excepción solo para racks nuevos: no se pueden reabrir y nada se escribe solo. Añadir esa fila y la de CD-L03-03 |
| CD-L03-57 | Media | Crear un borrador es hoy síncrono y «Duplicar» usa el resultado al momento; la V1 lo hace esperar una orden de AutoCAD. Definir la espera: segundo clic, cambio de dibujo, cancelar. Prueba en G2 |
| CD-L03-58 | Media | **Allowlist.** El inspector de seguridad es otra vista, y su confirmación solo conoce `DynamicFieldItem`. Añadir `RackCadSafetyInspectorView.xaml`, su `.cs` y `SelectiveEditorView.xaml.cs`, o explicar por qué no hacen falta |
| CD-L03-59 | Media | **Gates: acepto tres sesiones, con reserva.** El Lote 02 midió 5,7 líneas de prueba por línea de `src`; la V1 estima entre 2,4 y 3,3 sin justificarlo. El mapa ejecutable de G1 traerá la estimación revisada, y la regla de corte contará las pruebas. G3 medirá también la UI: P-L03-01 solo lleva por la ventana la fila de rack |
| CD-L03-60 | Baja | **OV.** Añadir: claro del desviador por variable; copia cuya variable ya no existe; aviso informativo |
| CD-L03-61 | Media | **ADR-0055: entendible y casi fiel; aún no se presenta.** (a) «Un defecto que ya estaba no bloquea» no vale para el dominio, que bloquea siempre. (b) «Las medidas de rack que faltan se activan con una fila» es falso para el ancho de parrilla, con reglas cruzadas. (c) Faltan: qué hace «Duplicar» sin acreditar, el aviso informativo, que quitar el elemento quita el vínculo y que el clásico rechaza esos cambios. (d) Retirar «Pendiente antes de aceptar» tras el acuerdo del Architect |
| CD-L03-62 | — | **Dentro del alcance, sin Owner:** claro por variable (CD-L03-23), quitar un elemento se lleva su vínculo (CD-L03-24), rechazo del clásico (V5 I-15, ADR-0052). Los no-objetivos respetan el contrato §3 |
| CD-L03-63 | — | **Discovery: puede cerrar** cuando el Architect acepte C-R3-1 y las clases B de R3-5, que confirmo. CD-L03-53 y 55 son de alcance: bloquean el Freeze, no el Discovery |
| CD-L03-64 | Baja | **Decisiones §12: fieles.** El «Estado» del contrato está atrasado: aún anuncia la revisión 2 |

**Condiciones de la ronda 3**

| # | Estado | Evidencia |
|---|---|---|
| 1 | Parcial | §12 completa §11; el Discovery espera al Architect |
| 2 | Cumplida | `extends` y `conflicts_with` del contrato; V1 §15 |
| 3 | Cumplida | V1 §§2.2, 2.3 y 5; R3-4 coincide con el código |
| 4 | Parcial | falta CD-L03-55 |
| 5 | Cumplida, según CD-L03-51 | V1 §6.3 |
| 6 | Parcial | falta CD-L03-56 |
| 7 | Parcial | falta CD-L03-54 |
| 8 | Cumplida | V1 §4.4; P-L03-11..14 |
| 9 | Cumplida con reserva | CD-L03-59 |
| 10 | Parcial | CD-L03-61 y aceptación del Owner |
| 11 | Parcial | conformidad y `:508` intactos; CD-L03-51 y 52 |

**Ronda 2:** la 1 la sustituyó la orden del Owner (§11); 2 a 4, 6 y 7, cumplidas; la 5 sigue a la 10, y la 8 a la 6 y la 11.

**Para el Owner** (una sola ronda, con el ADR corregido)

1. *Duplicas un rack nuevo que usa una variable, y esa variable ya no existe o no se pudo leer. ¿Qué hace RackCad?*
   - **No seguir y decir por qué (recomendado).** Nunca pierdes un vínculo sin saberlo. Para continuar, desvinculas ese campo. Cambia, solo para estas copias, lo que dijiste antes.
   - **Entrar con el número y avisar.** Es lo que dijiste antes. La copia queda sin vínculo y hay que ponerlo otra vez a mano. El ADR tendría que recogerlo como excepción: hoy un vínculo roto nunca cae solo al número.

2. *Pediste el aviso de altura de cabeceras al cambiar la holgura vertical. ¿También con otros cambios a mano que muevan las alturas, como añadir un nivel?*
   - **Con cualquier cambio que las mueva (recomendado).** Una sola regla: avisa solo de lo nuevo o peor, nunca bloquea, e incluye cabeceras que quedan distintas sin quedar cortas. Verás avisos en ediciones hoy silenciosas.
   - **Solo con la holgura vertical.** Menos avisos, pero añadir un nivel puede dejar corta una cabecera sin decirlo.

**Condiciones para el Freeze**
1. V2 con CD-L03-51, 52, 54 y 56 a 61.
2. Respuestas literales del Owner, llevadas a la V2 y al ADR.
3. ADR-0055 aceptado por el Owner y Architect `AGREED` sobre el mismo blob.
4. Revisión mía solo del delta, salvo una clase A nueva.

**Verificado contra el código** (`486893b5`; `src` y `tests` iguales a `fb59d858`; no ejecuté pruebas)
- Resolutor, 18 llamadas en 9 archivos: `RackMetricRequest.cs:87` (catálogo después, `:93`), `LinkedPropertyReconciler.cs:215`, `ProjectVariableMutationPreflight.cs:248, 392, 424, 504, 560, 577, 687`, `ProjectVariablesBatch.cs:432, 490`, `RegistryCommit.cs:412, 421, 440`, `SelectiveEditorOpen.cs:194`, `SelectiveLibraryExport.cs:69`, `SelectiveKindHandler.cs:70`, `RackProjectionKindSessions.cs:279`.
- Accesores: 13 archivos, todos de Application. Clásico: `RackSelectivoCommands.cs:168, 311` reconcilia antes de cargar el catálogo (`:176, 320`).
- Inserción: `SelectiveDoorInsertion.cs:126-130`; `RackCadRackDoorCommands.cs:556-582`; `RackMenuCommands.cs:153, 212`; `RackViewBatchProducts.cs:35, 47`; `RackViewBatchDriver.cs:52-53`; `RackCadRackDoor.cs:555-564`; `I-55-proposal-v5.md:557-560`.
- Familia y dominio: `SelectiveSafetyFamilies.cs:37-61`; `LinkedPropertyDomains.cs:35, 42-45`; `SelectiveDesviadorPlan.cs:123-131, 325-326`.
- Paridad: `SelectiveDesviadorPlan.cs:319-322`; `SelectiveParrillaPlan.cs:107`; `SelectiveGeometryResolver.cs:119-120`; `RackCadSafetyPanel.cs:795-805, 817-818`.
- Alturas y ámbito: `SelectiveCabeceraHeightReview.cs:54, 115-125`; `RegistryCommit.cs:336-342, 482-495`.
- Panel y borradores: `RackCadSafetyInspectorView.xaml:33` y `.xaml.cs:72-75`; `RackCadWindowViewModel.Drafts.cs:108-145, 361-370`.
- Pines: `G10LegacyEditorCharacterizationTests.cs:98-106, 113-141`; commit `3401b3b0`. CD-I74-07: `decisions/I-74.md:46`.
- I-75 (`a2a450cd`): RACKCABECERATIPO llama a `SelectiveEditorOpen.Resolve` sin catálogo (`RackSelectivoCabeceraTypeCommands.cs:49, 84`); cruce confirmado.
- No comprobado: las cerca de 500 llamadas en pruebas ni los cruces con las demás ramas.

## Ronda 5 (literal)

Transporte: subagente de Claude (`general-purpose`) nuevo, con contexto propio y solo lectura; no escribió la Proposal. Encargo: revisar la
Proposal V2 (blob `f7cc5421`) y el ADR-0055 propuesto sobre `09b501e2`; disposición de CD-L03-51..64; decisiones nuevas del autor; gates;
redacción final de las preguntas al Owner. Corrió en paralelo con la R2 del Architect, sin verla. Fin 2026-12-12 (UTC), sin escrituras.
Respuesta final, sin cambios.

**Veredicto:** ACCEPTED WITH CONDITIONS

La V2 cumple la ronda 4. No se congela todavía: faltan las respuestas del Owner, el ADR aceptado, el Architect `AGREED` y los ajustes de abajo. Ninguno cambia la arquitectura.

| ID | Estado | Evidencia |
|---|---|---|
| CD-L03-51 | Cumplida | §6.3, pasos 2 a 6: nombre antes, sello dentro de la orden. Falta el cierre formal del Architect |
| CD-L03-52 | Cumplida | Son diez pines, comprobados; commit RED propio en G3 |
| CD-L03-53 | Parcial | La pregunta solo habla de duplicar; U-13 aplica lo mismo al insertar (CD-L03-69) |
| CD-L03-54 | Cumplida | §§4.5 y 8.1; P-L03-17 y 43; OV-11 |
| CD-L03-55 | Cumplida, pendiente del Owner | §§4.1 y 8.3 ya dicen lo mismo |
| CD-L03-56 | Cumplida | Las dos filas están en §11. Retiro mi excepción |
| CD-L03-57 | Cumplida | §4.2; P-L03-44 |
| CD-L03-58 | Cumplida | §14 |
| CD-L03-59 | Cumplida | Calibración repetida por mí: coincide |
| CD-L03-60 | Cumplida | OV-03, 11 y 12 |
| CD-L03-61 | Cumplida | Las cuatro correcciones; hay otras nuevas (CD-L03-66 y 69) |
| CD-L03-62, 63 | Conformes | El Discovery cierra cuando el Architect cierre C-R3-1 |
| CD-L03-64 | Cumplida | «Estado» del contrato |

| ID | Severidad | Disposición |
|---|---|---|
| CD-L03-65 | Media | **(a) Ningún borrador se refresca: aceptada.** No es del Owner: es CD-I74-07 con menos código. Falta el caso más natural: con un rack nuevo abierto, creas la variable, vuelves, y el campo dice que «no existe», lo cual es falso. El texto dirá «si la acabas de crear, duplica el borrador» y que la copia nace sin nombre. OV-13 añade ese caso y recorre las dos salidas hasta insertar |
| CD-L03-66 | Alta | **(b) Variante retirada: aceptada; el Owner la decide al aceptar el ADR**, que hoy la cuenta a medias. Ese rack, además de no abrir, deja sin BOM total al dibujo e impide cambiar el valor de las variables que usa, también para otros racks. El ADR debe decirlo. Además, si el catálogo se leyó pero no trae variantes de ese tipo, el texto no puede ser «No se pudo leer el catálogo» |
| CD-L03-67 | Media | **(d) Reparación «sin destino»: nadie la pidió; quitarla.** AR-L03-06 exige diagnóstico, no reparación. U-20 garantiza que ninguna escritura deja ese estado; solo lo veo posible si una pieza cambia de tipo en el catálogo, y se arregla devolviéndola. Sobran el delta de D18, la decisión 8 del ADR, P-L03-40 y la razón nueva. Quedan el diagnóstico y el fallo cerrado. Si alguien muestra una escritura de U1 que lo produzca, se queda. La identidad de familia en G3 está bien: ninguna fila real la usa antes |
| CD-L03-68 | Media | **Avisos repetidos: quitarlos** de Actualizar, Insertar vista, rack nuevo y la fase de racks de «Actualizar todo». R1 y R2 rechazan todo efectivo que cambió, así que esas rutas solo escriben lo que la barra ya avisó. En un rack nuevo repetirían todo, contra «solo lo nuevo o peor». Quedan la barra, la respuesta de Variables y la fase de Variables de «Actualizar todo»: se cumplen CD-L03-37 y AR-L03-05. El aviso en la vista previa también puede salir, y con él R-12 |
| CD-L03-69 | Alta, **OWNER** | La pregunta 1 debe cubrir **duplicar e insertar**. Con la otra opción cambian también §6.3, U-13 y P-L03-23. En la 2, el Owner no «pidió» el aviso: aceptó una recomendación. Redacción final abajo |
| CD-L03-70 | Media | **(c) La espera al crear: aceptada.** No es del Owner: cuesta lo que abrir un rack, y el ADR lo dice. **Gates: autorizaría G1 tras el Freeze**, con su mapa ejecutable. La regla de corte sirve con tres añadidos: medir también el diff real al llegar a GREEN focal; «sesión» es una noche como las medidas, de 7 a 8 horas; las ~13.100 líneas de prueba son techo, no meta |

**Alcance.** Fuera de CD-L03-67 y 68, no sobra nada. La fila sintética, el control compartido y el portador sostienen garantías pedidas.

**Para el Owner**

El ADR está casi listo. Frases que cambian:
- **Lo que notará**, añadir: «Si creas o cambias una variable con un rack nuevo abierto, ese rack no la ve: se duplica para seguir».
- **Decisión 2**, último punto: «Si RackCad no puede leer el catálogo de productos, o falta en él una pieza del rack y no se sabe cuál manda, no abre un rack con estos vínculos. Los demás siguen igual».
- **Decisión 3**, título: «Cada medida tiene una sola regla de qué números valen. Si un número nuevo no cumple, no entra».
- **Decisión 6**, tercer punto: «Después se relee el dibujo. Si algo no coincide con lo comprobado, el rack queda dibujado y la ventana dice qué hacer».
- **Consecuencias**, variante retirada: «Si quitas del catálogo una pieza que usa un rack con estos vínculos, ese rack puede no abrir, no sale el BOM total del dibujo y no se puede cambiar el valor de las variables que usa. Se arregla devolviendo la pieza».

Se le pide que acepte el ADR y que responda dos preguntas. No hace falta una tercera.

1. *Vas a duplicar o a insertar un rack nuevo que usa una variable, y esa variable ya no existe o no se pudo leer. ¿Qué hace RackCad?*
   - **No seguir y decir por qué (recomendado).** Nunca pierdes un vínculo sin saberlo. Para continuar, desvinculas ese campo y se queda con el número que mostraba. Cambia lo que aceptaste antes para las copias; las plantillas de la biblioteca siguen igual.
   - **Seguir con el número y avisar.** Es lo que aceptaste antes. No te detiene, pero ese rack queda sin vínculo y hay que ponerlo otra vez a mano.

2. *Aceptaste que RackCad avise cuando la holgura vertical deja mal la altura de una cabecera de alto fijo. ¿Avisa también con otros cambios a mano que mueven las alturas, como añadir un nivel?*
   - **Sí, con cualquier cambio que las mueva (recomendado).** No se te pasa una cabecera corta. Verás avisos en cambios que hoy no dicen nada, también si la cabecera queda distinta sin quedar corta. Avisa solo de lo nuevo o peor y nunca bloquea.
   - **Solo con la holgura vertical.** Menos avisos. Añadir un nivel puede dejar corta una cabecera sin decirlo, como hoy.

**Condiciones para el Freeze**
1. Versión final con CD-L03-65, 66, 69 y 70.
2. CD-L03-67 y 68 aplicadas, con el acuerdo del Architect, o la garantía concreta que se perdería.
3. ADR corregido **antes** de presentarlo. Después, respuestas literales del Owner, llevadas a la Proposal y al ADR sin ningún «pendiente», y aceptación explícita.
4. Architect `AGREED` sobre ese mismo blob, con C-R3-1 cerrada; con eso cierra el Discovery.
5. Revisión mía solo del delta.

**Verificado contra el código** (`09b501e2`; no ejecuté pruebas)
- Calibración: Lote 01 +2485/−214 y +8540/−75; Lote 02 +852/−200 y +4889/−36. Las sumas de §16.1 cuadran.
- R1 y R2: `RackCadRackDoor.cs:386-425`. Fase de racks replanificada: `RackCadUpdateAllCommands.cs:302-312`.
- Un rack sin resolver bloquea el lote: `ProjectVariablesBatch.cs:487-506`. Aborta el BOM: `SelectiveKindHandler.cs:70-78`; ADR-0034 §10.
- Texto «no existe»: `SelectiveLinkedFieldItem.cs:397`. Desvincular deja el efectivo: `LinkedPropertyEditSession.cs:463-482`.
- Abrir ya hace la lectura completa: `RackSelectivoCommands.cs:496-517`; `RackCadRackDoorCommands.cs:304`.
- Nombre: `RackNewRackName.cs:17-25`. Registro leído tras colocar: `RackCadRackDoorCommands.cs:566-572`.
- La copia nace sin nombre: `RackCadWindowViewModel.Drafts.cs:347-370`.
- Catálogo ilegible da uno vacío, sin excepción: `RackCatalogLoader.cs:17-43`. Hay dos variantes de tope en `seguridad.csv`.
- Claro más corto: `SelectiveSafetyView.cs:363`. Textos en el panel: `RackCadSafetyPanel.cs:650-657, 817-818`. El BOM usa la longitud del desviador: `SelectiveBomBuilder.cs:236`.
- Pines: `G10LegacyEditorCharacterizationTests.cs:102`, `LinkedPropertyDomainTests.cs:26`, `SelectiveWriteConfirmationTests.cs:179`, `SelectiveHolguraLinkTests.cs:820`; los seis del Lote 01, en `3401b3b0`.
- Largueros (`e05c21cf`) toca `RackCadWindowViewModel.cs`: cruce confirmado.

## Ronda 6 (literal)

Transporte: el mismo subagente de la ronda 5, con su contexto y solo lectura; no escribió la Proposal. Encargo: el delta de la V3 (blob
`d61c94e4`) respecto de la V2 y el ADR-0055, sobre `e3174b54`; los cuatro puntos de decisiones §14; autorización de G1. Corrió en paralelo con la
R3 del Architect, sin verla. Fin 2026-12-12 (UTC), sin escrituras. Respuesta final, sin cambios.

**Veredicto:** ACCEPTED WITH CONDITIONS

Revisé la V3 (blob `d61c94e4`) y el ADR-0055 (blob `48337167`) en `e3174b54`. El commit posterior `021bc0c4` solo añade decisiones §15: las dos respuestas del Owner y la aceptación del ADR.

## CD-L03-65..70

| ID | Estado | Evidencia |
|---|---|---|
| 65 | Cumplida | V3 §4.2; P-L03-46, 48; OV-13, 14. «Volver a abrir» mejora lo que pedí |
| 66 | Cumplida | §§2.2, 4.6, 5; R-9; ADR, «Consecuencias» |
| 67 | Cumplida | Fuera de §§5, 9 y 11; P-L03-40 y la decisión 8 del ADR, retirados |
| 68 | Cumplida | §§6.5, 8.3; P-L03-21; R-12 retirado |
| 69 | Cumplida | Las dos preguntas, con la redacción acordada; respondidas (§15) |
| 70 | Cumplida | §16.1: dos medidas, sesión de 7 a 8 horas, pruebas como techo |

## Los cuatro puntos de §14

Los acepto todos.
- **Reparar «sin destino»:** quitarla.
- **Observaciones de una reparación:** conservarlas y acreditarlas. El hueco existe hoy: el plan del lote descarta el `PlanReadSet`, y con `Replace` la ruta termina antes de mirar las reparaciones. Cuesta poco y debe ir en G1.
- **«Volver a abrir»:** correcto. Es un gesto del usuario, con la misma guarda y en el mismo puesto. CD-I74-07 no cambia. Le faltan CD-L03-71 y 72.
- **Avisos repetidos:** quitarlos.

## Nuevo

| ID | Clase | Hallazgo | Salida |
|---|---|---|---|
| CD-L03-71 | REQUIRED | «Volver a abrir» puede perder trabajo. V3 §4.2 solo lo detiene con «texto vivo», que es el de los campos vinculables. La copia sale del último diseño válido, así que no lleva los tramos escritos sin aplicar, una cabecera abierta con cambios ni un borrador con error. En «Duplicar» no importa, porque el original sigue ahí; aquí se sustituye. El ADR promete «sin perder nada de lo que llevas» | No actúa si hay **cualquier** cambio pendiente que la copia no llevaría, y dice cuál. Se mira al pulsar y al llegar la lectura. Reutilizar las comprobaciones de «Insertar» y añadir la cabecera abierta. Ampliar P-L03-46 |
| CD-L03-72 | REQUIRED | El botón aparece menos de lo que promete el ADR («si creas o cambias una variable con un rack nuevo abierto… un botón lo hace»). Quien elige de la lista no ve la variable nueva ni el botón: tendría que escribir un nombre que la lista no ofrece. Un borrador que nació literal porque AutoCAD estaba ocupado tampoco lo tiene | Ofrecerlo también cuando la ventana escribió variables con ese borrador abierto, y cuando el borrador nació literal por fallar la lectura. El punto de enganche ya existe (`VariablesWrittenFor`). OV-14: mirar el botón **antes** de escribir `=NUEVA` |

Ninguno cambia lo que dice el ADR; los dos hacen que la V3 lo cumpla.

## ADR-0055

La redacción sirve para el Owner: es clara, dice los costos y las frases de la ronda 5 están corregidas. Ya lo aceptó, y esta revisión **no obliga a volver a preguntarle**. El aviso que da la copia al abrirse sale en la barra del editor, como dice la decisión 5. En el commit del Freeze solo cambian el estado y las marcas de «pendiente».

## Presupuesto

Las sumas y proporciones cuadran. **Autorizo G1 tras el Freeze**, con su mapa ejecutable versionado y la regla de corte: parar por encima de ~1.250 líneas de `src` o ~7.125 de pruebas. G2 y G3 se abren cada uno con la revisión del gate anterior.

## **Condiciones para el Freeze**

1. Versión final con CD-L03-71 y 72, y con las respuestas del Owner en lugar de los «pendiente».
2. Architect `AGREED` sobre ese mismo blob.
3. ADR-0055 en `aceptado`, sin cambiar su contenido. Si alguna revisión lo cambia, se vuelve a preguntar al Owner.
4. Revisión mía solo de ese delta.

**Pueden fijarse en el mapa de cada gate:**
- **G1:** la fuente de una reparación se compara por contenido canónico, incluidos los datos desconocidos. `SelectivePropertyValueDocument` no define igualdad por valor.
- **G2:** guarda de fuente de que ventana y órdenes cargan los productos del mismo proveedor; medida del costo de la lectura; aviso previo a Largueros.
- **G3:** lo ya escrito en §16.1.

## **Verificado contra el código**

Lectura, sin ejecutar pruebas. `src` y `tests` son idénticos a los de `09b501e2`.

- **Misma instancia de productos:** confirmada. La caché es estática, por carpeta, y entrega el mismo objeto mientras no cambien los archivos (`JsonRackCatalogProvider.cs:51-52, 75-92`). La usan la ventana (`UiSupport.cs:84-94`) y las órdenes (`RackCatalogLoader.cs:22`). Si la carga falla, cada lado recibe un catálogo vacío distinto, y lo rechaza antes `HasCatalog`.
- **Hueco de las reparaciones:** `ProjectVariablesBatch.cs:389-403, 505`; `RegistryCommit.cs:157-166, 204-229, 252-267`; `PlanReadSet.cs:295-298`. «Actualizar todo» usa la misma petición (`RackCadUpdateAllCommands.cs:257-263`).
- **CD-L03-71:** `RackCadWindowViewModel.Drafts.cs:351-352, 464-469`; `SelectiveDraftEditor.cs:1045-1057`; `SelectiveEditorViewModel.cs:1925-1929`; `.Insert.cs:103-107`; `.Cabecera.cs:127`.
- **CD-L03-72:** las opciones del campo son las de su apertura (`SelectiveLinkedFieldItem.cs:71, 160`); enganche en `RackCadWindowViewModel.Variables.cs:184-202`.
- **Una selección por familia:** tope y desviador son familias exclusivas (`SelectiveSafetyFamilies.cs:18-24`), y el panel cambia la variante sin crear otra (`RackCadSafetyEdit.cs:92-101`).
- **Fila sintética:** `SelectivePalletDesign.cs:38`; `SelectiveEditorViewModel.cs:2531`.

## Ronda 7 (literal)

Transporte: el mismo subagente de las rondas 5 y 6, con su contexto y solo lectura; no escribió la Proposal. Encargo: el delta de la V3 a la
V3-R1 (blob `11c3b193`) sobre `74869f76`, el ADR-0055 aceptado y la autorización del Freeze y de G1. Corrió en paralelo con la R4 del Architect,
sin verla. Fin 2026-12-12 (UTC), sin escrituras. Respuesta final, sin cambios.

**Veredicto:** ACCEPTED WITH CONDITIONS

La conducta es correcta. Quedan dos frases que corregir antes de que el texto sea inmutable.

**1. CD-L03-71 y 72: cumplidas** (§4.2, P-L03-46, OV-14, R-13).

**2. AR-L03-22, 23 y 24: la salida es correcta.**
- **22 y 23.** La orden lee, planifica y ejecuta en la misma llamada, sin gesto ni diálogo (`RackCadVariablesDoorCommands.cs:85-98`). «Actualizar todo» lo hace en una transacción y vuelve a comprobar en cada pasada.
  - Una causa fatal bloquea el rack entero, y el documento reparado es un clon de esa lectura (`ProjectVariableMutationPreflight.cs:635-645, 679-685`): un vínculo sano nuevo no se pierde.
  - D19 excluye el authored de los racks (ADR-0043:1803-1811). No hay delta para el Owner.
- **24.** Una orden ajena que cambia el dibujo marca el editor (`RackCadWindowViewModel.DrawingChange.cs:55, 78-84`). «Actualizar» pregunta antes de escribir (`SelectiveEditorViewModel.cs:1707`) y «Actualizar todo» también (`RackCadWindowViewModel.UpdateAll.cs:61, 517`). No hace falta portador.

**3. ADR-0055 (`f01725e7`).** Solo cambiaron el estado, los decisores, las marcas de «pendiente», las respuestas y la frase sobre cuándo empieza la implementación. No hay que volver a preguntar al Owner.

**4. Nuevo**

| ID | Clase | Hallazgo |
|---|---|---|
| CD-L03-73 | REQUIRED | §9 (línea 607) aún dice «`RegistryCommit` compara también la fuente». Contradice §8.2 y reabre AR-L03-22 |
| CD-L03-74 | REQUIRED | §8.2, paso 3, perdió «uno por símbolo». Conservar tal cual el `PlanReadSet` de cada reparación falla en dos casos. Dos reparaciones que leen la misma variable lanzan una excepción (`PlanReadSet.cs:317-320`). Y una reparación combinada con un cambio de una variable que el rack sigue usando se rechazaría sin motivo, porque sus resultados se midieron con el registro anterior (`ProjectVariableMutationPreflight.cs:691-693`) |

Texto exacto para §8.2, paso 3:

```
3. **El plan del lote conserva las observaciones** de cada reparación: todas sus decisiones y, de los vínculos que quedan, un resultado por símbolo,
   medido contra el registro que el lote dejará. `RegistryCommit` las comprueba también cuando el registro se reemplaza. Es la comprobación de hoy,
   la de la causa (D20), que el lote se saltaba.
```

Y para §9:

```
- `VariablesDoorWrite`: reparaciones confirmadas, opcional; la orden las compara, fuente incluida (§8.2). `RegistryCommit` no compara fuentes.
```

Con solo esos dos reemplazos, el blob resultante es **`a98a7b20dc4a384c182ac7318c6e2a79ca25b148`** (calculado sin escribir nada).

**Al mapa de G1:** una prueba con RED para cada caso de CD-L03-74.

**5. Freeze y G1**
- **No autorizo el Freeze sobre `11c3b193`. Sí sobre `a98a7b20`**, sin otra ronda mía, si el Architect da `AGREED` sobre ese mismo blob. Cualquier otro cambio vuelve a mí, solo como delta.
- El commit del Freeze cambia **solo la línea 3**, que queda así; la 4 no se toca:

```
Estado: **FROZEN** — Consensus Freeze de la V3-R1, sobre el blob acordado `a98a7b20`. IMPLEMENTATION AUTHORIZATION = G1 (decisiones §17). Sustituye a la [V2](I-74-L03-proposal-v2.md) (blob
```

- **Autorizo G1 a continuación**, con su mapa ejecutable versionado y la regla de corte de §16.1. G2 y G3 se abren cada uno con la revisión del gate anterior.

Solo lectura, sin ejecutar pruebas. `src` y `tests` no cambian desde la ronda 6.

---

# Ronda 8 — mapa ejecutable de G1 (`aa7cab01`)

Subagente de Claude en rol Coordinador, el mismo de las rondas 5 a 7. Texto literal.

**Dictamen:** G1 PUEDE EMPEZAR

| Punto | ID | Decisión |
|---|---|---|
| 1. D-01 | CD-L03-75 | **Autorizado sin A-n.** §8.2 paso 3 está congelado y manda sobre esa aserción. Hay precedente: D-17 del Lote 02 (`decisions/I-74-L02.md:225`). Se cambia solo `:673`. «After» pasa detrás del ámbito en las dos ramas y siempre antes de escribir, así que D20 se respeta. En un rack en ámbito puede cambiar el texto del rechazo, no el rechazo. Si cae cualquier otro pin, se para y vuelve a mí |
| 2. D-03 | CD-L03-76 | **Basta el mapa de G2, sin A-n.** La Proposal declara orientativos los archivos, y la línea no cambia conducta ni contrato. No veo vía más simple: hacer públicos esos tipos ampliaría la API solo para una prueba, y la reflexión es frágil. `RackCad.UI.csproj:13-15` ya hace lo mismo |
| 3. D-04 | CD-L03-77 | **Cierto; lo ejecuté.** Con la DLL del Candidato del Lote 02, cuyo `src` es idéntico al de aquí, `IsSameAuthority` da `True` para `=A+1` y `=B+2`, aunque su JSON persistido es distinto. Con otra forma de árbol da `False`. **A-n dentro de U1 (A-1), antes del RED de G2**: sin el arreglo, U-14 y P-L03-25 no se cumplen con fórmulas. Aparte costaría otra integración, y el caso exige vistas escritas a medias: no es urgente en `main` |
| 4. Resto | — | **Nada impide el RED.** La estimación cabe en el tope. El control de 980 líneas incluye S |

**Qué debe llevar A-1**
- Es M-04: exige al Architect y a mí. No es OWNER-RESERVED: restaura la regla vigente de que las vistas divergentes fallan cerrado.
- Los consumidores son más de tres. `Resolve` también pasa por ahí (`SelectiveAuthoredAuthority.cs:152`): BOM (`BomAuthoredAuthority.cs:112`), descubrimiento de consumidores (`ProjectVariableConsumerDiscovery.cs:150, 185`), página Variables (`ProjectVariablesWorkspace.cs:492`) y `RackAuthoredComparator.cs:102`.
- Efecto que hay que declarar: un rack cuyas vistas guarden fórmulas distintas pasará a rechazarse en esas rutas, donde hoy se toma la primera vista.
- Pruebas: misma forma con otra variable, con otro número y con otro operador; la misma fórmula en memoria y releída sigue siendo igual.
- Va en un commit propio, separable, por si hubiera que llevarlo a `main` antes.

G1 no toca ese archivo. La fuente de las reparaciones se compara con su propia serialización (D-05), así que el defecto no la alcanza.

No modifiqué el repositorio ni ejecuté sus pruebas. La comprobación del punto 3 se hizo con copias temporales, ya borradas.

---

# Ronda 9 — enmienda A-1 (blob `30af29a9`) y control intermedio de G1

Subagente de Claude en rol Coordinador, el mismo de las rondas 5 a 8. Texto literal.

**Dictamen:** A-1 CON CAMBIOS

**Conforme:** Freeze (`9b907794`, blob `3f579da0`), cláusulas anteriores, autoridad y alcance (no se amplía; no es OWNER-RESERVED). Las rutas y los llamadores de §4 existen.

**Cambios literales** (cada texto aparece una sola vez):

1. **P-L03-49.** El último caso no puede dar RED: `ConfirmSelectiveInsertion` ya rechaza hoy todo vínculo (`RackCadRackDoor.cs:563`).
   - «y la confirmación de una inserción no confirma» → «y `ConfirmSelectiveWrite` no confirma si lo releído lleva otra fórmula que lo guardado»
2. **§1.** `:544` confirma una escritura, no una inserción.
   - «la confirmación de una inserción usa esta comparación (`RackCadRackDoor.cs:544`)» → «la confirmación de una inserción comparará así lo releído con el documento sellado (§6.3, paso 6), como ya hace la de una escritura (`RackCadRackDoor.cs:544`)»
3. **Materialidad.** BOM, Variables y Duplicar cambian su trato de documentos existentes: M-03 también cuenta.
   - «M-04 activado: dos vistas» → «M-03 y M-04 activados: dos vistas»
   - «M-01, M-02, M-03, M-05 a M-08, no activados» → «M-01, M-02, M-05 a M-08, no activados»
   - «por M-04 (» → «por M-03 y M-04 (»
4. **§4.** Faltan la puerta y «Actualizar todo» (`RackSiblingDesigns.cs:97`, `RackCadUpdateAllCommands.cs:249`).
   - «| Vistas y propiedades compartidas |» → «| Vistas, propiedades compartidas, abrir y aplicar en la ventana, «Actualizar todo» |»

Con solo estos cambios, el blob es `6d3b895c6fa1f0f02ff07eaeac249a305b2b507f`. **Sobre ese blob, A-1 queda ACORDADA por mi parte sin otra ronda.** Si el Architect pide algo más, vuelve a mí solo ese delta.

**Control intermedio de G1 (CD-L03-78):** conforme; 980 no cambia. El mapa esperaba ~910; con ~100 líneas adelantadas, pasar de 980 es probable y no es un fallo. Si pasa, se para antes de la ola 2 y vuelve a mí con:
- líneas de la ola 1 y líneas adelantadas, por separado;
- lo que falta, por archivo;
- la proyección total.

Si la proyección no pasa de 1.250, la ola 2 sigue. El tope no cambia.

---

# Ronda 10 — enmienda A-1, delta sobre `f6c1b808`

Subagente de Claude en rol Coordinador, el mismo de las rondas 5 a 9. Texto literal.

**Dictamen:** A-1 ACORDADA sobre el blob f6c1b808

Revisé el delta completo desde `30af29a9`:

- **Mis cuatro cambios** están aplicados.
- **P-L03-49 ya puede dar RED.** En la base, `ConfirmSelectiveWrite` confirma tanto si solo la segunda hermana trae otra fórmula (`RackCadRackDoor.cs:574`) como si la trae todo lo releído (`:544`).
- **Los controles de la releída y del reordenado** son caracterización correcta: la comparación ignora el orden de los miembros.
- **Las filas añadidas** coinciden con el código: `RackProjectionKindSessions.cs:276`, `RackSelectivoInsertIntegration.cs:65` y `ProjectVariableConsumerDiscovery.cs:135-155`.
- **Alcance, Freeze y autoridad** no cambian.

El Architect declaró solo M-04. Mantener también M-03 es lo prudente y no cambia quién decide.

A-1 rige cuando el Architect la acuerde sobre este mismo blob. No condiciona G1; debe regir antes del RED de G2. CD-L03-78 sigue igual.

---

# Ronda 11 — control intermedio de G1 (`f4d76b6d`)

Subagente de Claude en rol Coordinador, el mismo de las rondas 5 a 10. Texto literal.

**Dictamen:** LA OLA 2 SIGUE

Medí lo mismo en `f4d76b6d`: +998/−181 en `src` (521 + 277 + 200) y +2.830 en pruebas. La proyección de ~1.210 cabe en 1.250. El exceso viene casi todo de WP-C, que acabaría en ~410 contra 373.

- **CD-L03-79 (D-21): sin A-n.** `IsKnown` ya se deriva del catálogo de producción (`ProjectPropertyIds.cs`), así que la conducta no cambia. Los archivos son orientativos (Proposal `:22`) y estos dos no están en «Fuera» de §14. Condición: G-3 añade las formas sin contexto de `DiscoverConsumers` y `Probe` a `FormasViejas` (`SelectiveLinkedSourceGuardTests.cs`). Hasta G2 solo se admite `RecoveryAssessment.cs`, que no tiene llamadores. Sin eso, un llamador olvidado usaría el catálogo de producción sin que nada lo avise.

- **CD-L03-80 (tope):** 1.250 se mide al llegar a GREEN focal, como dice §16.1. Si se pasa, se para y vuelve a mí. Las correcciones posteriores de mi revisión se informan aparte y no se recortan para caber.

- **`RegistryCommit`:** sin objeción. `Replace` sigue exigiendo primero el registro esperado (`:215-224`), y «After» va detrás del ámbito, según CD-L03-75.

- **CD-L03-81 (`EL_CLARO_…`):** acepto el cambio. Ese caso espera «no avisa» y no puede dar RED: su prueba es un sabotaje. WP-X pone `ClearTolerance` a 0 en `LacksMore` (`SelectiveDesviadorPlan.cs`) y el caso debe caer. Si no cae, vuelve a mí.

La suite Core del integrado debe dar solo los rojos previstos en el mapa. Cualquier otro se resuelve antes de la ola 2.

---

# Ronda 12 — cierre de G1 (`2aefb463`)

Subagente de Claude en rol Coordinador, el mismo de las rondas 5 a 11. Texto literal.

**Dictamen:** G1 ACEPTADO CON CONDICIONES

Revisado desde `2aefb463`. Comprobé por mi cuenta que su CI está en verde (4 de 4 trabajos). `src` queda en +1.184, dentro del tope.

**Condiciones de cierre**
1. Core Full y UI Full limpios sobre `2aefb463`.
2. CD-L03-82 corregido, con focales y CI en verde. No hace falta repetir las suites completas ni abrir otra ronda: basta informarme del SHA.

**CD-L03-82 · corrige · `RackCadVariablesDoor.cs:149, 177-182`**

Un aviso puede impedir escribir. §8.3 dice «Nunca bloquean».
- **Causa:** `NoticesOf` corre antes de escribir y construye siempre las filas de seguridad, que calculan la planta y los cortes. Si eso lanza, la orden responde «No se pudo escribir».
- **EJECUTADO:** rack estructural de dos fondos, sin desviadores, con un catálogo sin el perfil del separador. El frontal se construye, el lote planea y el commit da `Ready`, pero `PlanWrite` lanza `StructuralSeparatorException`.
- **Alcance:** es un caso raro, porque pide un catálogo incompleto. «Actualizar todo» planifica por el mismo camino.

Cambio:
- Construir las filas solo si hay hallazgo de claro, como dice D-14 del mapa.
- Si medir un rack falla, su aviso es `UnverifiedText` y la escritura sigue.
- RED primero, con dos casos sobre ese catálogo: sin desviador (se escribe y avisa de la cabecera baja) y con claro corto (se escribe con `UnverifiedText`).
- Estas líneas se cuentan aparte (CD-L03-80).

**CD-L03-83 · nota para G2 · `RegistryCommit.cs:437`**

El commit calcula avisos que no usa. Hoy no encontré ningún `throw` propio en los planes de desviador y parrilla ni en la revisión de alturas. El mapa de G2 debe hacer que el commit pida solo los bloqueos, para que un aviso futuro no pueda frenarlo.

**CD-L03-84 · nota para G3 · `ProjectVariablesWorkspace.cs:574-580`**

Con un literal de familia vacío, la página enseñaría 0. Debe enseñar el respaldo que gobernará. Va en el mapa de G3, con prueba.

**CD-L03-85 · nota para G3 · `SelectiveChangeReview.cs:99`**

De acuerdo con §4.4: el dominio de una fila de familia debe juzgarse sobre el valor crudo. Es condición de entrada de G3, con RED. El contexto de `WithDesign` es condición de G2.

**Conforme**
- **`RegistryCommit`:** orden, textos y `PreviousOf` iguales a la base. Todo rechazo sale sin documento. La causa se relee y la fuente no se compara (D19, D20).
- **ARQ-43-10, EJECUTADO:** una cabecera de 30 in de fondo sigue en 30 en el diseño que se dibuja, después de calcular los avisos.
- **`Locate` y `WithDesign`:** conformes con §§2.2 y 3. Las pruebas cubren los cuatro destinos, el crudo y el centinela.
- **Primera variable sin registro, EJECUTADO:** planifica bien.
- **Coste, EJECUTADO:** unos 17 ms con 30 frentes y dos fondos.
- **Guardas:** G-3 incluye `DiscoverConsumers` y `Probe`, con solo `RecoveryAssessment.cs`. CD-L03-79 y CD-L03-81, cumplidos.
- **Ramas sin prueba directa:** aceptadas. No encontré forma de llegar a ellas desde un lote, y las dos fallan cerrado.
- **D-18:** aceptado hasta G2.

**G2:** se abre. El mapa puede empezar ya. Su primer commit de producto es A-1, después de cumplirse las dos condiciones. El mapa debe traer el `InternalsVisibleTo` (CD-L03-76), el contexto en `WithDesign`, CD-L03-83 y los avisos de «Actualizar todo».

Las ejecuciones se hicieron en un worktree desacoplado propio, ya borrado.

---

# Ronda 13 — mapa de G2 (`c8d69e54`)

Subagente de Claude en rol Coordinador, el mismo de las rondas 5 a 12. Texto literal. Entre la 12 y esta respondió «Conforme» al aviso de cierre de G1.

**Dictamen:** MAPA DE G2 ACEPTADO CON CONDICIONES

Revisado por lectura en `c8d69e54`; no ejecuté nada.

**A-1:** conforme. La precisión de P-L03-49 también: la entrada de un vínculo a variable cumple «en la entrada». Si cae un pin en Core sin Legacy, se para, como dice A-1 §4.

**Decisiones**
- **CD-L03-86 (D-22):** sí, las tres líneas, sin A-n.
- **CD-L03-87 (D-23):** sí, sin A-n. Lo exige AR-L03-26.
- **CD-L03-88 (D-24):** sí, en bloque. Si hace falta un octavo pin, se consulta.
- **CD-L03-89 (D-25):** sí, pero no «hasta G3»: la Proposal tampoco deja cambiar ese pin en G3. Dura mientras viva el pin. G-3 la limita a un archivo, una llamada y `SelectiveVerticalClearance`.
- **CD-L03-90 (D-34):** se corrige, con **A-2**. No cabe por decisión mía: la Proposal fija esos avisos (`:233`) y sus pines (`:837`). Activa M-03, así que piden Architect y Coordinador. Texto que acepto para los dos finales: «un diseño de la biblioteca se abre sin vínculos.» No frena nada: entra en WP-C si está acordada antes de su GREEN; si no, pasa a U3.
- **D-26 a D-33 y D-35 a D-38:** conformes.

**Correcciones al mapa, antes del RED del paquete que toque**
- **CD-L03-91 · corrige · §3.7 regla 11(a) y §4.3 `ARackPlacedWithAnOlderValue…`:** ofrecen «Volver a abrir» en un rack **ya colocado**. Proposal §6.3 manda cerrarlo y usar RACKEDITAR. `OffersReopen` exige rack nuevo; la prueba debe afirmar que, colocado, no se ofrece.
- **CD-L03-92 · corrige · §3.6 paso 1 y §3.7 regla 3:** la copia **sin** vínculos debe nacer aunque el registro no sirva, pero `Reconcile` lo rechaza siempre (`RegistryNotUsable`). `PlanCopy` sin vínculos no debe pedir registro, y sí conservar el portador y pasar la guarda. Añadir su caso, con fallo de lectura y con registro no usable.
- **CD-L03-93 · corrige · `RackCadWindowViewModel.Variables.cs:278`:** la espera de un borrador va con `IsVariables`, y la página Variables la tomaría por suya. Debe contar como petición ajena. Un caso en `RackCadDraftWaitTests`.

**Tus añadidos**
- **CD-L03-94 · catálogo vacío:** sí. `HasCatalog` va antes de comparar instancias, con `MissingCatalogText` y sin `StaleDraft`. Lo mismo en `PlanCopy` con los productos vigentes: sin catálogo, `Fit` no se consulta (`SelectiveSplitFitGuard.cs:114`). Una prueba en cada uno.
- **Mismo proveedor:** conforme. La ventana vuelve a pedir el catálogo en cada borrador, así que «Volver a abrir» toma el vigente. Quedan G-6 y el smoke.

**Presupuesto:** acepto ~935 y parar en 920. Se para también si, al integrar la ola 1, la proyección pasa de 1.000.

**Orden:** WP-0 → S → WP-R → A/B/C → D, conforme.

**El RED puede empezar con S** cuando:
1. Core sin Legacy de A-1 salga limpio.
2. Largueros tenga el aviso con las líneas exactas.
3. CD-L03-89 y 91 a 94 estén en el mapa.

No hace falta otra ronda: basta el SHA.

---

# Ronda 14 — enmienda A-2 (blob `a53c6013`, commit `b8fc7da7`)

Subagente de Claude en rol Coordinador, el mismo de las rondas 5 a 13. Texto literal.

**Dictamen:** A-2 CON CAMBIOS, sobre el blob `a53c6013e4fdfa62ffe7b8e1c41d0b7331e1c2c8`

Los dos textos, el motivo, M-03 y la autoridad están bien. Falta un pin.

**CD-L03-95 · corrige · A-2 §3:** `RackCadNewDraftsTests.cs:602` repite a mano el texto completo de las holguras, sin usar la constante. Con A-2 caería, y la enmienda dice que solo cambian las dos constantes. Busqué en `src` y `tests`: no hay más.

Reemplazos literales en §3:
1. «cambian **solo** las dos constantes esperadas de `RackCadNewDraftsTests.cs:1096-1100`, con esos textos. Sus aserciones no cambian.» → «cambian **solo** tres literales esperados de `RackCadNewDraftsTests.cs`: las dos constantes de `:1096-1100` y el texto de `:602`. Lo que afirma cada prueba no cambia.»
2. «con las dos constantes en su commit RED» → «con los tres literales en su commit RED».

Si el blob nuevo difiere solo en eso, **lo acuerdo**: registra su SHA, sin otra ronda.

**Mapa:** CD-L03-89 y 91 a 94, bien aplicadas. Ajusta §4.7 y D-35: `RackCadNewDraftsTests` sí cambia en esos tres literales.

S sigue.

---

# Ronda 15 — gate G2 (código `4d030d38`, documental `7bee293c`)

Subagente de Claude en rol Coordinador, el mismo de las rondas 5 a 14. Texto literal.

**Veredicto G2:** ACEPTADO CON CONDICIONES

El código de `4d030d38` cumple el contrato congelado con A-1 y A-2 y las condiciones CD-L03-82 a 95 que tocan a G2. No hay hallazgos que bloqueen ni correcciones pendientes en G2. Las condiciones van a G3, salvo una pregunta que es del Owner (CD-L03-105).

## Qué comprobé

**MEASURED por mí**
- **Código:** leí entero el diff de `src`, 46 archivos, +863 / −357. Coincide con la evidencia §5 y está bajo el tope de 1.000. En pruebas, +3.571, bajo el tope de 5.750.
- **Pines:** revisé los siete de D-24, los literales de A-2, los dos de CD-L03-96, el octavo y las guardas G-2 a G-8.
- **CI:** la corrida 48962927984 terminó en success sobre `4d030d38` exacto, con sus cuatro jobs. La del documental `7bee293c` (48967935677) también.
- **Once casos desechables en `D:/l03-wb`**, todos en verde:
  - Una fórmula con mm, in o ft explícitos se sella y se confirma.
  - Un borrador formado que el usuario pasa a estructural se copia y se sella.
  - Tras un rechazo, desvincular deja insertar con el número que se mostraba, con la variable borrada y con la variable cambiada.
  - Un nombre vaciado sobrevive a «Volver a abrir».
  - Escribir sin confirmar no ofrece reabrir.
  - Dejar de esperar no deja el borrador atascado.
- **Limpieza:** borré esos casos. `D:/l03-wb`, `D:/l03-wc` y `D:/i74-l03` están limpios y sin commits míos.

**No comprobado por mí**
- No repetí Core Full, UI Full ni los 22 sabotajes: son mediciones de la sesión.
- No leí en detalle siete archivos de prueba: `RackCadDraftWaitTests`, `SelectiveSyntheticRowWindowTests`, `SelectiveNewRackLinkedFieldsTests`, `LinkedPropertyContractTests.Drafts`, `SelectiveLinkedContextRoutesTests`, `SelectiveDraftValuesTests` y el diff de `SelectiveDoorInsertionTests`.
- Nada se ha probado en AutoCAD.

## 1. Contrato y condiciones

| Punto | Resultado |
|---|---|
| Inserción sin vínculos (§6.3) | Cumple. Es el camino de hoy: sin documento sellado, con el registro leído después y el mismo JSON |
| Inserción con vínculos (§6.3) | Cumple. Acredita antes de planificar, exige la misma instancia de productos y el valor exacto, y sella un solo documento que no sale de la orden. Confirma con autoridad y observación |
| Copia y «Volver a abrir» (§6.4, A-2) | Cumple. Usa el mismo reconciliador, cada lado se mide con sus productos, no adopta nada antes de la guarda y conserva los datos desconocidos |
| A-1 | Cumple. Dos fórmulas distintas con el mismo valor ya no se confunden |
| CD-L03-82, 83 | Cumple. Los avisos están contenidos. Un bloqueo que no se puede medir rechaza. El commit solo pide `Blocks` |
| CD-L03-84, 85 | Son de G3 y siguen abiertas |
| CD-L03-86 a 95 | Cumple. La única excepción es el procedimiento de CD-L03-88 (ver CD-L03-106) |

## 2. CD-L03-96 a 103

| ID | Dictamen |
|---|---|
| 96 | **Ratificada.** Los dos pines solo añaden el tercer miembro esperado (`NameA`). El texto y las demás aserciones no cambian, así que no se debilita nada |
| 97 | **Ratificada** |
| 98 | **Ratificada.** Rechazar lo que no se pudo medir es lo que pide CD-L03-82 para un bloqueo |
| 99 | **Ratificada la salida**, no la redacción (ver CD-L03-104) |
| 100 | **Ratificada** |
| 101 | **Ratificada.** Sin vínculos, los productos que pasan son los que `SelectiveNew` ya cargaba |
| 102 | **Ratificada.** Es mecánica interna, sin A-n |
| 103 | **Ratificada.** Es la dirección correcta: el pin es de otra iniciativa y la conducta es la misma |

## 3. S-03

**No hace falta una prueba más fuerte.** El sello y la observación son dos defensas que se solapan, y cada una tiene un caso que solo ella ve:
- **Solo el sello:** «another design» (`SelectiveNewRackLinkedTests.cs:275`). Cae con S-03.
- **Solo la observación:** `ALinkAccreditedInThree…` (`:292`) y, en UI, `AValueThatMoved…` (`RackCadLinkedInsertionTests.cs:144`). Caen con S-04.

Los otros tres casos cambian también lo observado, por eso siguen sin confirmarse. `TwoSisters…` (`:355`) depende de A-1 y cae con S-01. Lo equivocado era la previsión del mapa, no la cobertura, y la evidencia §5.3 ya lo explica bien. No añadáis nada.

## Hallazgos

**CD-L03-104 · menor · `src/RackCad.Application/VentanaRackCad/SelectiveDoorInsertion.cs:150` y `:195`**
- **Escenario:** rack nuevo con `=HOLG`; se borra HOLG y se pulsa «Insertar». El texto medido es: «El rack (Selectivo 1), propiedad 'selective.palletTolerance': la variable de proyecto '1111…' no existe en este dibujo. […] Para insertarlo, desvincula ese campo.»
- **Por qué importa:** quien lo lee no programa, y «ese campo» solo aparece con su identificador interno. Con seis filas habrá que adivinar cuál es. La copia (`:195`) da el mismo error y ni siquiera dice la salida. Ninguna prueba fija hoy esa frase.
- **No bloquea:** no se inserta nada, el motivo se dice y la salida funciona.
- **Cierra, en G3:**
  - La inserción y la copia nombran el campo con `TitleOf`, por ejemplo «desvincula «Holgura horizontal»».
  - La salida se ofrece solo cuando lo que falla es ese vínculo.
  - Lleva RED para variable borrada y para valor fuera de dominio, en las dos rutas.
  - El texto compartido del resolutor no se toca.

**CD-L03-105 · media, OWNER-RESERVED · `docs/initiatives/I-74-L03-proposal-v3.md` §16.2**
- **Hecho:** la matriz congelada marca «Hito intermedio adicional: G2» en OV-01, 02, 13, 14 y 15. Según INITIATIVE_LIFECYCLE, un hito así necesita su propio Candidato completo y no sustituye al final. No se ha hecho ni está autorizado, y ni la evidencia §5 ni las decisiones §23 lo mencionan.
- **Riesgo:** llegar a READY-08 con una obligación congelada sin ejecutar ni retirar.
- **No impide abrir G3:** el cierre de gate de §16.1 no incluye Owner Validation.
- **Cierra:** una pregunta al Owner: ¿prueba ahora estos cinco casos, o todo junto al final?
  - Si elige al final, se registra y una A-n corrige esa columna. Los cinco escenarios siguen en la matriz final.
  - Si elige ahora, hace falta preparar un Candidato propio.
  - Recomiendo al final: encaja con su petición de velocidad y no retira ningún escenario.

**CD-L03-106 · proceso, sin acción en G2 · `tests/RackCad.Tests/Workspace/VariablesNoticesTests.cs:338` y `:485`**
- **Hecho:** CD-L03-88 pedía consultar cualquier pin fuera de los siete, y estos dos se cambiaron sin consulta. El octavo sí siguió la regla.
- **Cierra:** la ratificación de arriba. En G3, todo pin que no esté en la lista del mapa se consulta antes de tocarlo, aunque sea propio.

## 4. G3

**Puede abrirse el trabajo de mapa ya.** El código de producto espera a que yo revise el mapa confirmado. Condiciones:

1. **CD-L03-84 y 85 entran primero**, cada una con su RED, antes de añadir filas reales.
2. **Dos commits de producto**, como fija §16.1: primero la maquinaria de familias y después las tres filas. El segundo toca en `src/` solo el catálogo. Cualquier otro archivo se explica como fallo de U-01.
3. **Los diez pines de cuenta** van en un commit RED propio y solo cambian cuenta y lista. `G10LegacyEditorCharacterizationTests.cs:113-141` no cambia.
4. **CD-L03-104** se cierra dentro de G3.
5. **Focales:** cada paquete incluye toda prueba que lea los archivos que toca. Es la lección de la evidencia §5.4 hecha regla.
6. **Regla de corte:** si la estimación del mapa o el diff real pasan de unas 550 líneas de `src` o 3.125 de pruebas, se para y vuelve al Coordinador.
7. **Smoke técnico antes de READY**, cuando esté autorizado el uso de AutoCAD. Lo primero es D-38, la misma instancia de productos en la ventana y en las órdenes: si fallara, se rechazaría toda inserción con vínculos. Después, la espera real al crear, duplicar y reabrir.

**Sigue reservado al Owner y sin autorizar:** la Owner Validation, el hito de CD-L03-105 y la integración.

---

# Ronda 16 — mapa de G3 (blob `e55ced4b`, commit `3eb90850`)

Subagente de Claude en rol Coordinador, el mismo de las rondas 5 a 15. Texto literal.

**Veredicto del mapa de G3: ACEPTADO CON CONDICIONES**

Objeto revisado: `docs/automation/evidence/I-74-L03-g3-map.md`, blob `e55ced4b`, commit `3eb90850`. `src` y `tests` no cambian desde `4d030d38`.

El diseño es correcto y la parte 2 puede quedarse en un archivo de `src/`. Hay un hueco de conducta en el borrador (CD-L03-107), un pin que falta (CD-L03-109) y dos problemas de orden de las pruebas (CD-L03-108 y 110). Todo se cierra en el propio mapa. **WP-0 y S pueden empezar ya.**

## Qué se midió

En una copia desechable en `4d030d38`, ya limpia y sin commits, añadí las tres filas al catálogo sin tocar nada más de `src/`.

| Prueba | Resultado |
|---|---|
| Núcleo completo | 21.335 pasan y 10 caen. Las diez están previstas en §4.5: pines 1, 2, 3, 8 y 9, cuatro del censo de tablas y la lista de la batería |
| UI, sin las cuatro clases de foco real | 3.764 pasan y 1 cae: el pin 10 |
| Batería con seis filas y sus tres casos (focal) | 19 casos caen. Todos están previstos menos tres (CD-L03-109) |
| Borrador con portador vinculado | confirma CD-L03-107 |

No corrí las cuatro clases de ventana con foco real. La parte 1 no existe todavía, así que lo que digo de ella es lectura.

## 1. Respuestas a D-39 a D-45 y D-53

- **D-39: aceptada.** Se protege el puente dormido por la costura `SafetyEditor` y no se vuelve a mostrar el botón. P-L03-42 sigue en el gate. Recortar OV-07 es **OWNER-RESERVED** (CD-L03-114). Hasta que el Owner conteste, OV-07 rige como está escrito.
- **D-40: aceptada.** Vale la marca `IsAbsent`, con CD-L03-112.
- **D-41: aceptada.** Manda la Proposal. Autorizo cambiar `T/SelectiveLinkedValuesTests.cs:102` en el RED de WP-A.
- **D-42: autorizada en bloque.** Cubre la segunda tabla de §4.5 más lo que añade CD-L03-109. Cualquier otro pin se consulta.
- **D-43: aceptada.** La apertura omite y la observación completa. Los pines 5, 7 y 10 quedan como control. Medido: con solo las tres filas, el 5 y el 7 no caen. El 10 cae tal como está hoy, y por eso hay que reescribirlo.
- **D-44: aceptada**, con el texto propuesto.
- **D-45: aceptada.** Es orden de commits y no pide enmienda. Se completa con CD-L03-108.
- **D-53: sí, en WP-0.**
- **Resto de §7.2:** sin objeciones. D-47 se deja sin tocar.

## 2. La parte 2 toca solo el catálogo

**Se sostiene.** Busqué en todo `src/` quién recorre las filas, quién llama a sus accesores, quién nombra un token y quién usa las etiquetas o el mapa de vínculos. Todos derivan de la tabla o toleran una familia sin elemento.

No encontré ningún sitio que el mapa no vea. D-47 y D-48 ya estaban recogidos. Las claves `saque`, `length` y `first` del panel coinciden con las de las filas.

La prueba definitiva sigue siendo el `git diff --stat` de §5.2.

## 3. Hallazgos

**CD-L03-107 · Medio · antes de escribir el borrador de WP-A.** En una copia descartada sobrevive el vínculo de familia.
- **Dónde:** `SelectiveDraftEditor.cs:1243-1246` declara solo filas de rack. El mapa lo mantiene: §3.1-3 dice que una fila sin estado no se declara.
- **Camino:** rack nuevo con saque vinculado → «Duplicar» → «Descartar» en la copia. La base es literal, pero el portador conserva la entrada (`Window.Drafts:353-362`).
- **Medido:**
  - Si además se vincula otra medida y se inserta, el rack entra **con el saque vinculado en silencio**, mientras el borrador no declara ese vínculo.
  - «Duplicar» esa copia se rechaza con «la variable no existe en este dibujo», y la variable sí existe.
  - Sin tope en la base, insertar se rechaza. Con §3.4-2 remitiría a la ventana RackCad, donde el usuario ya está.
- **Se cierra así:**
  - Con portador, el borrador declara también cada fila de familia **cuya entrada esté en el portador**: `Literal(Value)` si hay elemento, `Absent` si no.
  - Los racks sin esa entrada siguen sin declarar nada, y `WithACarrierEveryRowHasAState` no cambia.
  - Prueba C: copiar, descartar e insertar, y copiar, descartar y duplicar, con y sin tope en la base.

**CD-L03-108 · Medio · antes del commit del catálogo.** Los casos reales nacerían en verde.
- **Dónde:** §4.4 los pone después del catálogo, pero marca como C los de producción, P-L03-17, P-L03-43 y los del clásico. En ese orden nunca se verían en rojo.
- **Se cierra así:** se escriben y se miden en rojo con el catálogo en tres filas y la ola 1 integrada. Pueden ir en el commit RED de los pines o en otro de solo pruebas. Después va el catálogo.

**CD-L03-109 · Medio · en el commit RED de pines.** Falta un pin.
- **Dónde:** `T/BindingInspectionTargetTests.cs:155-157`, `UnRackSinVinculosDeFamiliaResuelveIgualConYSinProductos`. Recorre `LinkedPropertyContractCases.Production`, y al pasar la batería a seis filas caen sus tres casos de familia (medido).
- **Se cierra así:** se añade a la tabla de D-42 y pasa a recorrer solo filas de rack. Queda autorizado.
- **De paso:** `LinkedPropertyContractCases.RackRows` (`:157`) deriva de esa lista. Se corrige, o se retira si nadie la usa ya.

**CD-L03-110 · Medio · antes del primer commit de WP-0.** Hay filas sintéticas que llevan tokens reales.
- **Dónde:** `SelectiveLinkedFamilyFixture` usa `selective.safety.topeSaque` y `.desviadorLongitud` (`T/SelectiveLinkedValuesTests.cs:209-222`).
- **Primer efecto:** la prueba de CD-L03-85 afirmaría que el sitio sale como token. `SelectiveChangeReview.cs:134` lee la tabla de producción, así que en la parte 2 saldrá el título y la prueba caerá. Lo mismo pasa con todo texto de `Label` en las pruebas nuevas del reconciliador.
- **Segundo efecto:** una fila sintética de tope con ese token, añadida a `SelectiveLinkedProperties.All`, sería un duplicado. El conjunto no admite duplicados (`LinkedPropertyFoundationTests.cs:101-112`).
- **Se cierra así:** ninguna prueba de la parte 1 afirma un texto que cambie al entrar las filas, ni añade a `All` un token o una clave reales. Se usan un contexto propio de una fila o un token que no exista.

**CD-L03-111 · Menor · en la lista de RED de cada paquete.** Estos casos anunciados como C no darán rojo y van como control:
- `WhatIsNotALinkOffersNoUnlinking`, «registro ilegible»: hoy ya no ofrece desvincular (`SelectiveDoorInsertion.cs:144`). El otro caso sí da RED (`:150`).
- `ESCRIBIR_SIN_TOCAR…`, caso 24.
- `TheSafetyDialogCannotChange…`, los tres casos que esperan nulo.
- `UNA_FILA_DE_FAMILIA…`, los casos «18» y «sin juzgar».
- `TheObservationHasOneEntry…`, caso rack.
- `ChangingTheVariantKeepsTheLink` (WP-A), si el vínculo llega por `LoadFrom`. Solo es C si vincula con `SetLinkedSource`.

Los demás RED son posibles por aserción, con CD-L03-108 aplicada.

**CD-L03-112 · Menor · en WP-A.** «Ausente» tiene que llegar vivo a la escritura.
- **Dónde:** `SelectiveDraftEditor.cs:1262-1276` rehace todo estado literal como `Literal(value)` y perdería la marca. §3.5 no lo dice.
- **Se cierra así:**
  - `FinalStatesFor` conserva `Absent`.
  - §3.4 dice que «ausente», sin entrada y sin elemento, no hace nada. Es el caso más común: quitar un tope que nunca estuvo vinculado.
  - Ese caso se suma a `QUITAR_EL_ELEMENTO_CON_FINAL_AUSENTE…`.

**CD-L03-113 · Menor · en WP-A.** P-L03-33 no tiene prueba desde la ventana. Las del mapa son del reconciliador y del clásico. **Se cierra** con un caso borrador → puerta → reconciliación, con congelado 10.5 y vacío.

**CD-L03-114 · OWNER-RESERVED.** Contenido y plazo de A-3: ver el punto 6.

## 4. Pines

Los diez son correctos. A los de D-42 solo les falta el de CD-L03-109.

El resto de la segunda tabla queda confirmado por medida. La excepción es `SelectiveLinkedValuesTests.cs:102`, que depende de D-41 y no de las filas.

## 5. CD-L03-104

**Bien cerrada con lo escrito en §4.1:**
- El resolutor ya devuelve la propiedad que falla, así que no hace falta otro archivo.
- Cubre la inserción, la copia y volver a abrir.
- Solo ofrece la salida cuando el problema es ese vínculo.
- No cambia el texto del resolutor.

Queda aplicar el matiz de CD-L03-111.

## 6. La enmienda A-3

**Acepto una A-3 única, y no tiene que ir antes del RED ni del código.** Corrijo el plazo: debe estar decidida y versionada **antes de declarar READY-01**, no READY-04. READY-01 y READY-02 piden las enmiendas versionadas, y READY-03 no admite una decisión del Owner pendiente.

- **OWNER-RESERVED:** quitar «Editar seguridad…» de OV-07 recorta un escenario congelado, y CD-L03-105 también es del Owner.
- **Texto del delta:** lo reviso yo. Solo necesita al Architect si activa alguna materialidad M.

Pregunta sugerida para el Owner, en un solo mensaje junto con la de CD-L03-105:

> «La ventana RackCad ya no tiene el botón "Editar seguridad…"; la seguridad se edita en su panel. ¿Te parece bien que la prueba OV-07 se haga solo con RACKEDITAR?»

Si dice que no, se vuelve al Coordinador: mostrar otra vez el botón sería un cambio de alcance.

## 7. Arranque

| Trabajo | Cuándo |
|---|---|
| WP-0 | ya, con CD-L03-110 aplicada en su primera prueba |
| S | ya, detrás de WP-0 |
| WP-A y WP-B | detrás de S, con CD-L03-107, 110, 111, 112 y 113 incorporadas al mapa |
| Pines de WP-C | ya, en su rama, con CD-L03-109 |
| Catálogo | con la ola 1 integrada y CD-L03-108 cumplida |

No hace falta otra ronda si las condiciones se aplican como están escritas. Se registran en decisiones y las compruebo contra el diff al cerrar el gate.

El tope de 550 líneas y el control en 495 se mantienen. Lo que añade esta ronda en `src` son unas pocas líneas del borrador.

La ejecución de Owner Validation y la integración siguen **sin autorizar**.

---

# Revisión de A-3 (blob `9de2d626`, commit `2fe63464`)

Subagente de Claude en rol Coordinador, el mismo de las rondas 5 a 16. Texto literal.

**A-3: dos cambios exactos de texto; con ellos queda ACORDADA.** El delta de §3 es correcto y no cambia: recoge las dos respuestas del Owner y no toca nada más de §16.2.

1. **Cabecera, línea «Sin cambio».** Contradice el delta, porque cinco de esos catorce escenarios sí cambian de columna.
   - Antes: «los otros catorce escenarios, ADR-0055»
   - Queda: «el escenario y el resultado esperado de los otros catorce, ADR-0055»
2. **§2, «El hito».** El motivo atribuye al Owner algo que no encuentro registrado en el repositorio. Lo que consta es que esa sesión no se hizo ni estaba autorizada (ronda 15, CD-L03-105).
   - Antes: «porque el Owner no podía⏎  probar; separarlos»
   - Queda: «que no estaba autorizada⏎  (CD-L03-105); separarlos»

(⏎ es el salto de línea que ya tiene el archivo, con sus dos espacios.)

Aplicando solo esos dos cambios, el blob resultante es **`dcfc19c04365177c2d327310a19b0a4b877d97a8`**. Lo calculé fuera del repositorio. **Sobre ese blob, A-3 queda ACORDADA** sin otra ronda. Si sale otro distinto, me lo devuelves.

**Comprobado:**
- El blob revisado es `9de2d626`, y el commit `2fe63464` solo toca documentos.
- El commit y el blob del Freeze son los correctos.
- Las celdas «Antes» coinciden con la Proposal.
- El botón salió de la ventana en `7223d558`, del 2026-11-26.
- No activa ninguna M, así que no hace falta el Architect.

Las respuestas del Owner las tomo de decisiones §27; no he visto ese chat. CD-L03-105 y CD-L03-114 quedan cerradas cuando entre ese blob. **La Owner Validation y la integración siguen sin autorizar.**

---

# Ronda 17 — cierre de G3 y conformidad READY-06 (`de8631b3`)

Subagente de Claude en rol Coordinador, el mismo de las rondas 5 a 16. Texto literal.

Veredicto: G3 **ACEPTADO CON UNA CORRECCIÓN** (CD-L03-124). READY-06 **NON-CONFORMING** sobre `de8631b30c0afac7fa4aa483ecafb5e69e7ee55b`, solo por ella. La consulta del texto de Variables queda **AUTORIZADA**.

El resto del diff cumple el Freeze, A-1 a A-3, ADR-0055 y el mapa. Como ya va a haber un SHA nuevo, la corrección entra en él.

## 1. Hallazgos

| ID | Grado | Dónde | Caso concreto | Corrección mínima |
|---|---|---|---|---|
| CD-L03-124 | **BLOQUEA** | `SelectiveEditorViewModel.Seg.cs:103` | Rack **sin ningún vínculo** con una pieza retirada del catálogo delante del tope, o con dos topes: el saque ya no se puede cambiar a mano en la ventana. Contradice V3 §2.2 (`:137`, «lo de hoy: gana la primera») y U-05 (`:712`) | Si el destino de la fila no está «presente», no dar el campo vinculable: se queda el literal |
| CD-L03-125 | Autorizado | `VariablesPageViewModel.cs:484` | El texto es falso desde el Lote 01 | El texto propuesto, tal cual, con su RED. Ninguna prueba fija hoy el antiguo |
| CD-L03-126 | Antes de READY-08 | Guía OV, `7bf46631` | Cuatro huecos (§4) | Solo documento |
| CD-L03-127 | NOTA | Decisiones §28 | Cita la evidencia §6, que no existe en este SHA | Versionar §6 en el SHA nuevo. Los resultados de ese mismo SHA van después, como en el Lote 02 |

**CD-L03-124, medido por el panel, escribiendo 5 en «Saque»:**

| Rack sin vínculos | Base `31cacf4f` | `de8631b3` |
|---|---|---|
| Un tope | entra | entra |
| Pieza desconocida y tope | entra | rechazado: «El catálogo de productos no conoce la pieza…» |
| Dos topes | entra en el primero | rechazado: «El rack guarda dos topes…» |

- No daña ningún dibujo, pero quita una función a racks que no usan vínculos.
- El rechazo del escritor es correcto. El fallo es ofrecer el campo vinculable donde no se puede vincular.
- Probé la corrección en un clon: un método en `SelectiveDraftEditor.cs` que pregunta a `Locate` y una condición en `Seg.cs:103`, +5/−1. Los tres casos vuelven a la conducta de la base y pasan las 109 pruebas focales de UI.
- RED: los dos casos que fallan, con el de un solo tope como control.
- Es `BEHAVIORAL-WITHIN-FREEZE`: no necesita enmienda.

## 2. Decisiones de la sesión

CD-L03-115 a 123: **ratificadas las nueve, sin cambios.**

Precisión sobre la 115: la excepción del catálogo sin productos está en `LinkedPropertyReconciler.cs:260`, no en el borrador, que sí marca «ausente». El resultado es el bueno: medí que sin productos la escritura falla cerrada (`NotResolvable`).

## 3. READY sobre `de8631b3`

| Condición | Estado | Falta en el SHA nuevo |
|---|---|---|
| READY-01 | Cumplida | — |
| READY-02 | Pendiente | Cerrar G3 con CD-L03-124 y versionar la evidencia §6 |
| READY-03 | Pendiente | CD-L03-124 |
| READY-04 | Cumplida: `origin/main` sigue en `50bac487`, ya contenido en la rama; contiene también la punta del Lote 02 | Repetir el fetch |
| READY-05 | Cumplida: CI propio verde, corrida 48985869330 | CI propio y focales |
| READY-06 | **NON-CONFORMING** por CD-L03-124 | Mi conformidad sobre ese SHA |

- **Para cerrar:** si el SHA nuevo solo trae CD-L03-124 a 127, sus pruebas y lo que pida el Architect, me basta leer el diff contra `de8631b3`. No hace falta otra ronda completa.
- **Suites:** Core Full y UI Full, una sola vez, sobre ese SHA.
- **Sabotajes:** valen los ya medidos. Repite solo S-13, que vive en el método que cambia.

## 4. Guía de OV-01 a OV-15

Los quince escenarios están. Acepto los dos avisos del autor:

- **OV-08:** el desviador 18/18 cumple «literal heredado». Los valores raros los cubren P-L03-13 y P-L03-33.
- **OV-05:** leer el motivo en «Comprobar» cumple el resultado esperado.

| Falta | Por qué | Arreglo |
|---|---|---|
| OV-10 usa borradores nuevos | La matriz pide datos **Legacy** | En la Parte A, insertar también un Dinámico y un Push Back con desviador en `OV-08.dwg`, y mirarlos en la Parte C |
| OV-07, paso 1, no abre «Elementos de seguridad…» | Ese diálogo es el que podría alterar la medida | Añadir: abrirlo y «Aceptar» sin tocar nada |
| El aviso de que esta validación se repetirá al integrarse el Lote 02 | V3 §16.2 y CD-L03-44 (k) | Una frase al principio |
| El checklist de la guía manual §§5 a 7 | La matriz es aditiva y no lo sustituye (§7.2); la guía del Lote 02 sí lo citaba | Una línea |

Ninguno cambia la matriz, así que no hace falta enmienda. No comprobé los números de la guía.

## 5. Qué revisé

| Cómo | Qué |
|---|---|
| Ejecutado por mí | En un clon propio, ya borrado: 778 focales de Core sobre `de8631b3`, 0 con error; las medidas de §1 y §2 |
| Leído | Todo el diff de `src`; los pines cambiados, que son los de §4.5 más los autorizados; FOUNDATIONS, `ideas-futuras.md`, guía de variables, contrato y decisiones §§26 a 28. Todos los archivos de `src` están en la allowlist o autorizados en el mapa |
| Comprobado | `9c600c3f` solo toca el catálogo en `src` (U-01). El tamaño quedaría en unas 507 líneas, con tope 550 |
| Datos de la sesión, no repetidos | Core Full, UI Full y sabotajes |
| Sin verificar | Nada en AutoCAD; no ejecuté las pruebas de ventana con foco real |

Dos avisos sobre lo que toqué:

- Hice `git fetch` desde `D:/i74-l03-arch`. Sus archivos no cambiaron.
- Antes de clonar borré `c17` en el scratchpad compartido sin mirar si ya existía. Si alguien tenía una carpeta con ese nombre, la perdió.

**Reservado al Owner, sin autorizar:** la Owner Validation de los dos lotes y la integración, con el Lote 02 antes que el 03.

---

# Ronda 18 — sobre `8f052192` y la corrección ampliada de AR-L03-30

Mismo subagente. Texto literal de la respuesta final.

**Puntos 1 a 4: AUTORIZADOS.** Dentro del Freeze (U-18).

1. **Productos:** retiro mi aceptación del límite: no vi que `SelectiveInsertPort` clasifica borrados. Condición: G-10 cubre los nueve redibujos y el puerto, o el parámetro es obligatorio en los servicios del Selectivo. El ejecutor ya está en §14.
2. **Textos:** autorizo también `ProjectVariableRepairText.cs` y `RackProjectVariablesWindow.xaml`, fuera de §14. Corrige además `variables-y-formulas.md:56`.
3. **Pines:** falta `ProjectVariablesWorkspaceTests.cs:353`.
4. **Tope:** hasta 570 sin consultarme, solo por esto.

**Cerrado sobre `8f052192`:**
- CD-L03-124 a 127, AR-L03-32 y los cinco pines.
- Medido en clon propio: 429 focales de Core y 69 de UI, 0 con error.
- S-13 repetido: caen 12. Vale mientras no cambien `CanLink` ni `Seg.cs:103`.
- Guía: contenido aceptado. READY-08 solo espera el SHA y las rutas de los DLL.

**Falta para READY-06:** SHA nuevo, Core Full, UI Full y CI. Revisaré solo el diff contra `8f052192`.

Owner Validation e integración siguen reservadas al Owner.

---

# Ronda 19 — G3 y conformidad final (READY-06) sobre `cd50e3af`

Mismo subagente. Texto literal.

Veredicto: **G3 ACCEPTED** y **CONFORMING** (READY-06) sobre `cd50e3af16f66ebd9f77c5a3c30b12f0e54ee08b`, con una condición: Core Full y UI Full con 0 errores sobre este SHA. El CI ya está en verde (corrida 48991780253).

Sin hallazgos nuevos. AR-L03-30 y AR-L03-31 quedan cerrados por mi parte.

**Medido en clon propio, ya borrado:**
- El Plugin compila con 0 errores.
- 440 focales de Core, 0 con error.

**Leído:**
- El diff completo contra `8f052192`; todo está dentro de lo autorizado.
- `origin/main` sigue en `50bac487`, contenido en la rama.

**Sin verificar:** nada en AutoCAD.

**Aviso:** una corrida mía demasiado amplia compitió unos 10 minutos con vuestras suites. La paré. Si algo falla solo por tiempo, repetid ese caso aislado.

**Falta, todo en documentos:**
1. Versionar los resultados de las suites y del CI.
2. Poner en la guía el SHA y las rutas de los dos DLL (READY-08).

Si una suite falla o cambia `src` o `tests`, esta conformidad decae.

**Reservado al Owner:** la Owner Validation y la integración.
