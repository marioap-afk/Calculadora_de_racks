# I-74-L02 — Discovery delta (Lote 02)

**Revisión 1 (2026-12-10).** Incorpora la disposición del Coordinador, ronda 1
([literal](../automation/evidence/I-74-L02-coordinator-r1.md), resumen en las [decisiones](../automation/decisions/I-74-L02.md) §4):
CD-L02-01 (Δ-2, Δ-3, DC-02/03/05/06/07), CD-L02-03 (EXP-02), CD-L02-07 (EXP-06), CD-L02-10 (EXP-09) y CD-L02-11 (DC-09). Δ-0, Δ-1 y Δ-4 se
aceptaron; en ellos solo cambian citas que el Coordinador corrigió. La versión anterior es `af76b63e`.

Base: `origin/main` `50bac487` (merge de I-74 Lote 01). El código de producto de la base es el del Candidato del Lote 01, `f8ef8d45`:
`git diff --name-only f8ef8d45 50bac487` solo lista `docs/` (MEASURED; confirmado por el Coordinador). Cada afirmación se etiqueta `MEASURED`,
`RECONSTRUCTED`, `INFERENCE` o `UNKNOWN` (LIFECYCLE §4). Las rutas son de `src/` salvo que digan otra cosa. «VM» es
`RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.cs`, «Draft» `RackCad.Application/VentanaRackCad/SelectiveDraftEditor.cs`, «State»
`RackCad.Application/Systems/Selective/SelectiveEditorState.cs` y «clásico» `RackCad.UI/Systems/Selective/RackSelectiveWindow.xaml.cs`.

Alcance propuesto en el [contrato](I-74-L02-holguras-y-medidas-vinculables.md) §2:
1. las dos holguras editables en la ventana como literal, vínculo o fórmula, con la guarda de medios frentes extendida a la holgura horizontal;
2. el fondo de tarima;
3. la altura del larguero de piso.

Los puntos 2 y 3 quedaron pendientes de la decisión del Owner (CD-L02-13 y CD-L02-14, OWNER-RESERVED). **Adenda (2026-12-10):** el Owner
los llevó a un Lote 03 con la regla «todos» ([decisiones](../automation/decisions/I-74-L02.md) §5). Δ-2 y Δ-3 quedan como inventario para
ese lote. En este lote: M-02 no se activa, M-08 no incluye la contradicción con ADR-0032, la activación de EXP-06 para la opción (b) pasa
al Lote 03 y EXP-09 queda cerrada. Las tablas de DC-09, EXP y Decisiones siguen nombrando los puntos 2 y 3: manda esta adenda
(CD-L02-18), y la Proposal toma el alcance del contrato §2 y de las decisiones §5.

## Δ-0 — Estabilidad de lo que consume del Lote 01 (DC-01..06)

- MEASURED: la base no cambia producto respecto de `f8ef8d45`. El inventario y las pruebas del Lote 01 ([Discovery](I-74-discovery.md),
  [delta](I-74-discovery-delta.md), [Proposal V5](I-74-proposal-v5.md) §§4-13) siguen válidos en la base sin re-medir: igualdad de código por
  diff, no por igualdad de árbol de una rama ajena.
- MEASURED: la CI de push del merge corrió sobre `50bac487` (run 48444468085, 4/4; registrada en el tag `integration/I-74`).

## Δ-1 — Holguras (`selective.verticalClearance`, `selective.palletTolerance`)

**DC-01, comportamiento actual.**
- MEASURED: en la ventana, una holgura vinculada es de solo lectura; una literal es un número `>= 0` (VM:2949-2958, el `>= 0` en `:2954`;
  llamado en `:2508-2509`).
- MEASURED: el editor clásico declara y edita los vínculos de las dos holguras (clásico:461-465).
- MEASURED: `RACKVARIABLES` propaga los tres tokens por `ProjectVariablesBatch` y `RegistryCommit`.

**DC-02, autoridad.** Catálogo `RackCad.Application/ProjectVariables/SelectiveLinkedProperties.cs:186-224`, con los tres tokens
`VariableType.Length` (MEASURED). Decisiones vigentes: ADR-0034 (I-47) y ADR-0043 (I-49). El Freeze del Lote 01 fija el campo vinculable, la
observación de apertura y la guarda para `selective.postPeralte`.

**DC-03, persistencia.** Literal en `SelectivePalletDesignDocument.PalletTolerance` / `.VerticalClearance` y entradas en `PropertyValues`, ya
existentes (MEASURED). No hace falta schema ni campo nuevo.

**DC-04, camino.** Campo de la ventana → `SelectiveDraftEditor` → `RackCadRackDoor.PlanSelectiveApply` (R0..R3) → escritura → dibujo; y
`RACKVARIABLES` → `ProjectVariablesBatch.Plan` → ejecutor → `RegistryCommit.Prepare` (RECONSTRUCTED del código; el Lote 01 lo midió para el
peralte).

**DC-05, consumidores.**
- MEASURED: la holgura horizontal entra en el largo automático del larguero,
  `AutoBeamLength = frente·n + tolerancia·(n+1)` (`RackCad.Application/Systems/Selective/SelectiveGeometryResolver.cs:428-433`), y de ahí en el
  encaje de los medios frentes. Solo aplica sin `BeamLengthOverride` (`:417`).
- INFERENCE: la holgura vertical solo mueve la altura de los niveles y del vano (`SelectiveGeometryResolver.cs` 350-454); no entra en el
  encaje.

**DC-06, pruebas y guardas.**
- MEASURED: la guarda de propagación solo considera racks con entrada del peralte (`RegistryCommit.cs:333-339`) y solo se dispara si cambia el
  peralte efectivo (`:445-449`).
- MEASURED: en la ventana, R3 solo se dispara si el peralte es pertinente y se mueve (`RackCadRackDoor.cs:427-432`).
- MEASURED: la prueba `RegistryCommitAccreditationTests.UN_CAMBIO_QUE_SOLO_MUEVE_LA_TOLERANCIA_NO_DISPARA_LA_GUARDA` (`tests/RackCad.Tests`,
  línea 432) afirma que bajar la tolerancia por una variable deja de hacer caber el F1 y que el commit queda `IsReady`. El rack del caso
  también tiene la entrada del peralte; sin ella ni siquiera estaría en ámbito. **EXP-08 del Lote 01 queda MEDIDO**: hoy, un cambio de la
  holgura horizontal por variable rompe un medio frente en silencio.
- MEASURED: el camino literal de la ventana sí protege los medios frentes al cambiar la tolerancia (VM:1939-1945).
- MEASURED (añadido en la revisión 1): la regla de propiedad no declarada del reconciliador, `CheckUndeclared`
  (`LinkedPropertyReconciler.cs:246-262`), compara solo el escalar `descriptor.ReadEffective` del diseño editado con el efectivo
  (`:253-254`). El mismo punto ciego escalar está en `SelectiveReconciledSystem.DiffersInALinkedProperty` (`:69-77`),
  `RegistryCommit.SameEffectives` (`:472-483`) y la comprobación de escritura de la ventana (`RackCadRackDoor.cs:412-417`). Para las holguras
  no importa, porque son escalares únicos del diseño. Importa para Δ-2 y Δ-3.

**Lo que está atado al peralte y habría que generalizar** (MEASURED, inventario de la revisión 1):
- el campo único `_peralteItem`, el estado pendiente y la escritura del view-model (VM y `SelectiveEditorViewModel.AllPosts.cs:114-158`); el
  ítem solo existe si `PostPeralteOptions.IsUsable` (VM:779-783);
- `AdmitPostPeralte` y `SetPostPeralteSource` (`SelectiveDraftEditor.AllPosts.cs:168-240`);
- `SelectiveDesignRead.PostPeralteOptions` (`RackCadRackDoor.cs:138, 339`);
- el disparo R3 (`RackCadRackDoor.cs:428`) y el ámbito y el disparo del commit (`RegistryCommit.cs:332-339, 445`);
- los textos de `SelectiveSplitFitGuard` (`:174-205`; `StalePlanText` y `MissingCatalogText`, `:87-92`, son genéricos) y `StaleDraftText`;
- tablas escritas a mano por propiedad: etiquetas (`LinkedPropertyReconciler.cs:278-282`, `RackCadRackDoor.cs:566-574`,
  `VariablesPageViewModel.cs:1158`), estado del borrador (Draft:155-157, 199-200, 901-910, 1259-1261), ventana (VM:651-653) y avisos de
  plantilla (`RackCadWindowViewModel.Drafts.cs:240, 291-305`).

Lo genérico ya existe: el ítem `SelectiveLinkedFieldItem`, su plantilla, la sesión `LinkedPropertyEditSession`, los estados por propiedad, la
observación de apertura y R0..R2, que ya recorren todo el catálogo.

**Pines que cambiarían** (MEASURED): los textos de la guarda (`RegistryCommitAccreditationTests.cs:410-411, 528, 571`; los de `:456, 465,
490, 518` son textos genéricos y no cambian;
`ProjectVariablesBatchTests.cs:320-321, 343`; `MultiPropertyRealProofTests.cs:1113`; `SelectiveDoorInsertionTests.cs:289`;
`SelectiveLinkedPeralteDraftTests.cs:367`; `SelectivePeralteForAllPostsTests.cs:149, 160, 209`; `SelectiveRackDoorTests.cs:715`; UI
`PostPeralteForAllPostsTests.cs:276`, `SelectivePostPeralteLinkTests.cs:32`, `SelectivePostPeralteLinkWindowTests.cs:42`); los textos de
solo lectura de las holguras (`RackCadSelectiveEditorTests.cs:333`, `SelectiveDraftEditorEquivalenceTests.cs:446, 462`,
`SelectiveDraftEditorGapTests.cs:531-537`, `RackCadSelectiveFidelityTests.cs:154-155`); los pines de un solo ítem vinculado
(`SelectiveWindowFixtures.cs:156, 161`); y la guía `docs/guias/variables-y-formulas.md` (:61-109).

## Δ-2 — Fondo de tarima (`PalletDepth`) — revisado

**DC-02, autoridad.** ADR-0032 (aceptado por el Owner, inmutable), D10: la autoridad comprometida de «Fondo de tarima» es
`FondoMatrices[k].Depth`, por fondo; el editor pendiente es `FondoBox` y la escritura `ApplyPalletDepthToTargets` vía commit. D9: la
profundidad de una cabecera personalizada la impone el fondo (`CabeceraFondoOverride`, si no `tarima − 6"`), no la receta (MEASURED).

**DC-03, persistencia.** `PalletDepth` guarda el fondo 0 y `ExtraFondoDepths[k-1]` cada fondo extra; un valor `<= 0` se normaliza a 48
(`SelectivePalletDesignDocument.cs:240-244, 458-470`; resolutor `SelectiveGeometryResolver.cs:75-79`) (MEASURED).

**DC-04/05, escritores** (MEASURED):
- Ventana, «Lo esencial › Profundidad» (`WholeNumber`, VM:2489): `SetPalletDepth` (Draft:604-611) → `ApplyPalletDepthToTargets`
  (State:1099) sobre todos los fondos; muestra «Varía» si difieren.
- Ventana, tabla «Fondos» (VM:2547-2550, solo con dos o más fondos): un fondo cada vez, con `WithinScope(fondo)`.
- Alta de un fondo (Draft:574): copia la profundidad del fondo 0 (`CloneAligned`, State:219, 227).
- Carga (Draft:1097-1135) y rack nuevo (Draft:190-192): cada fondo toma su valor o el del fondo 0 (Draft:1120-1126).
- Ensamblado compartido (`BuildDesign`, State:1342-1365): `PalletDepth` = fondo 0 y `ExtraFondoDepths` = el valor explícito de cada fondo.
  **Tras cualquier guardado, todos los fondos extra tienen valor propio** (RECONSTRUCTED).
- Clásico: `FondoBox` → `ApplyPalletDepthToTargets` sobre los fondos destino (clásico:429-436, 532-537, 2367-2454); altas (clásico:497);
  carga (clásico:3204-3246).
- No escriben: RACKDUPLICAR copia el payload tal cual (`RackCloner.cs:29-49`); `SelectiveHeaderBatchPlanner.cs:144` y
  `SelectiveCabeceraAuthority.cs:152` solo leen la profundidad del fondo para imponerla a la cabecera.

**DC-05, lectores** (MEASURED los citados; el resto INFERENCE): resolutor (`:75-79`), `SelectiveDepthLayout.DepthOfFondo` y
`CabeceraDepthOfFondo` (`SelectiveDepthLayout.cs:158, 174`), y desde ellos lateral, planta, frontal, BOM, separadores, desviadores, topes,
cotas y la profundidad impuesta a las cabeceras personalizadas (D9). No cambia el número de postes, frentes ni fondos.

**DC-06, el descriptor escalar** (MEASURED): un descriptor lee y escribe un solo `double`. Un descriptor de `PalletDepth` gobierna solo el
fondo 0, y la regla de propiedad no declarada no vería un cambio del clásico en los fondos 2 a 4 (Δ-1, DC-06).

**Opciones de semántica** (la elección es del Owner, CD-L02-13):
- **(a) Solo el fondo 1** (índice 0): coherente con D10; los demás fondos conservan su valor propio; en un rack de un fondo gobierna todo.
- **(b) Todos los fondos**, como «Profundidad» de la ventana: crea una segunda autoridad sobre `FondoMatrices[k].Depth` frente a D10, quita la
  edición por fondo mientras haya vínculo y aplana los fondos distintos al vincular. Exige un ADR que supere D10 en parte, y el
  reconciliador, la observación, la acreditación, las altas, desvincular y reparar tienen que cubrir todos los fondos (condición 5 del
  Coordinador).
- **(d) Solo los fondos que heredan** (`<= 0`), como los postes heredados del Lote 01: hoy el ensamblado materializa todos los fondos, así que
  en racks guardados equivale a (a) salvo que se deje de materializar, lo que también toca D10 (INFERENCE).
- **(c) Fuera de este lote**: cambio de alcance.

## Δ-3 — Altura del larguero de piso (`FloorBeamRise`) — revisado

**DC-02, autoridad.** ADR-0032 D8: la elevación es directa por `(fondo, frente)`; todo frente tiene valor tras crearse, cargarse o
redimensionarse; el global persistido queda **solo como compatibilidad de lectura** («deja de ser una autoridad de escritura»). D10: autoridad
«fila directa por `(k, f)`», editor `FrontRiseBox`, escritura `ApplyFloorBeamRiseToTargets` (MEASURED).

**DC-03, persistencia.** `FloorBeamRiseOverride` por frente en `Bays` y en `ExtraFondoBays` (por `(fondo, frente)`); el global
`FloorBeamRise` es el valor legacy que ningún editor edita (Draft:1206, clásico:2874) (MEASURED).

**DC-04/05, escritores** (MEASURED):
- Ventana, inspector de frente «Elevación del larguero a piso» (VM:2742-2749, pestaña Matriz): `SetFloorBeamRise(fronts, value)`
  (Draft:701-704) escribe cada frente seleccionado en los fondos del ámbito (State:796-798); `>= 0`; solo con «Larguero a piso».
- Alta de frentes (Draft:592-597): el frente nuevo copia la elevación del último, o 4 por defecto (State:340, 348, 924, 932), y se
  materializa (Draft:597).
- Carga: `MaterializeFloorBeamRises` (State:958-982) da valor a todo frente nulo.
- Ensamblado: la elevación se copia por frente (State:257).
- Clásico: `ApplyFrontRise_Click` (clásico:2304-2313) con alcance frente, seleccionados o todos (`FrontScopeBox`, :2270-2272), en los fondos
  destino.

**DC-05, lector.** El resolutor hace `override ?? global` (`SelectiveGeometryResolver.cs:329`). **Vincular el global no cambia el dibujo de
ningún rack guardado por los editores actuales** (RECONSTRUCTED).

**Opciones de semántica** (la elección es del Owner, CD-L02-14):
- **(b) Todos los frentes de todos los fondos**: devuelve al global la autoridad de escritura que D8 le quitó; exige un ADR que supere D8 en
  parte, y las mismas coberturas que Δ-2 (b). Con (b), la reparación (ADR-0034 §11) dejaría gobernar un literal global que no gobierna nada
  si no se cubre.
- **(a) Vincular el global**: sin efecto en racks guardados; equivale a sacarlo.
- **(c) Fuera de este lote**: cambio de alcance.

## Δ-4 — EXP-01: dominio del consumidor

- MEASURED: ADR-0043 D2 dice que el dominio del consumidor «lo declara el descriptor como dato» y se aplica al efectivo «con el comportamiento
  heredado de los literales».
- MEASURED: el código aplica `> 0` a toda propiedad vinculada (`BindingInspection.cs:493`, usado en `:324` y `:441`;
  `LinkedPropertyExpressionAuthoring.cs:153-158` y `:175`). El descriptor no tiene dominio (`SelectiveLinkedProperties.cs:23-69`).
- Para el peralte coincide (`> 0`), por eso el Lote 01 lo clasificó B.
- Para las holguras no coincide: un literal admite `0` y un efectivo vinculado no. La regla de la variable `Length` (`> 0`,
  `ProjectVariableMutationPreflight.cs:87`, solo para variables nuevas) impide `0` por referencia directa, pero no por fórmula.
- **Clasificación: A** (confirmada, CD-L02-02). Es previa a I-74: existe desde I-49 para las holguras del clásico. Se cierra por autoridad
  con D-L02-01 (a), aceptada (CD-L02-12).

## DC-07 — Intersecciones

Las de la [evidencia](../automation/evidence/I-74-L02-evidence.md) §2. Largueros (`e05c21cf`) toca `RackCadWindowViewModel*.cs`,
`RackCadWindowView.xaml`, `RackCadRackDoorPort*.cs`, `RackDesignValidation.cs` y `SelectiveEditorOpenTests.cs` (pin de comandos 70→71; no
afecta si el lote no añade comandos). Lo que este lote tocaría probablemente (`SelectiveEditorViewModel*`, `SelectiveDraftEditor*`,
`RackCadRackDoor.cs`, `SelectiveSplitFitGuard.cs`, `RegistryCommit.cs`, `SelectiveLinkedProperties.cs`, `BindingInspection.cs`) no está en esa
rama; `RackCadWindowViewModel.Drafts.cs` es de la familia `RackCadWindowViewModel*` pero no está en esa rama (medido por el Coordinador,
CD-L02-18). EXP-07:
negativa razonada (CD-L02-08); si se toca un archivo de Largueros, rige CD-I74-10.

## DC-08 — Fundaciones consumidas

I-74 Lote 01 (Proposal V5, Freeze `d598b519`), integrado en `50bac487`; ADR-0032 (I-43); ADR-0034 (I-47); ADR-0043 (I-49) y la sesión de
edición de I-48. Se verifican en la base por igualdad de código con `f8ef8d45` (Δ-0).

## DC-09 — Materialidad (corregida, CD-L02-11)

| M | Estado | Motivo |
|---|---|---|
| M-01 | Sí | D-L02-01 (a) traslada la regla de dominio al descriptor; con (b) de los puntos 2 o 3, además, el vínculo gobierna todos los fondos o frentes |
| M-02 | Sí si entran los puntos 2 o 3 | Tokens persistidos nuevos (depende del Owner) |
| M-03 | Sí | Los racks con holgura horizontal vinculada pasan a rechazar cambios que rompen un medio frente; una fórmula de holgura que dé 0 pasa de rota a sana en documentos existentes y en el clásico |
| M-04 | Sí | La guarda cambia qué falla y cómo al propagar la holgura horizontal |
| M-05 | Sí | Cambian miembros de contratos, como en V5 §9 |
| M-06 | Sí | Dominio por descriptor, como dato |
| M-07 | No | Sin framework ni registro nuevo |
| M-08 | Sí | Modifica I-05 e I-11 del Freeze del Lote 01 y CD-I74-05; amplía la superación de la decisión 12 de I-64 más allá de «solo ese campo» (CD-I74-02), dentro del alcance aceptado para las holguras; con (b) de los puntos 2 o 3, contradice ADR-0032 y exige un ADR nuevo |

Arquetipo: **FOUNDATION EVOLUTION** (confirmado). Agrupación dentro de I-74: confirmada.

## Disposición EXP (corregida)

| EXP | Estado |
|---|---|
| EXP-01 | **Activada, clase A** (Δ-4). Cerrada por autoridad con D-L02-01 (a) (CD-L02-02, CD-L02-12) |
| EXP-02 | **Revocada como expansión** (CD-L02-03): la autoridad la fija ADR-0032 D8/D10. Lo abierto es qué quiso el Owner con los puntos 2 y 3: decisión de alcance, CD-L02-13 y CD-L02-14 |
| EXP-03 | Negativa (confirmada): los fallbacks legacy están localizados |
| EXP-04 | Negativa, condicionada (CD-L02-05): el efectivo sale del resolvedor único y la propagación no reescribe el authored. Si el diseño lo reescribiera, se reabre |
| EXP-05 | Negativa (confirmada) |
| EXP-06 | **Activada y medida** para la holgura horizontal (DC-06). **Activada también para (b)** de los puntos 2 y 3 (CD-L02-07): el clásico cambiaría `ExtraFondoDepths` o `FloorBeamRiseOverride` de un rack vinculado sin que `CheckUndeclared` lo vea, y la reparación restituye solo el literal del descriptor (INFERENCE) |
| EXP-07 | Negativa razonada (confirmada, DC-07) |
| EXP-08 | **Activada** (confirmada): la rotura silenciosa y la diferencia de dominio son deudas previas que el lote haría visibles |
| EXP-09 | Cerrada por DC-09 corregida, **salvo M-02 y M-08 de los puntos 2 y 3**, que dependen del Owner (CD-L02-10) |

## Decisiones

| D | Estado |
|---|---|
| D-L02-01, dominio | **Aceptada (a)** (CD-L02-12): el dominio es dato del descriptor (`> 0` peralte y fondo de tarima; `>= 0` holguras y larguero de piso) y el valor exige siempre ser finito |
| D-L02-02, fondo de tarima | OWNER-RESERVED (CD-L02-13). **Resuelta por el Owner: «Todos, en un Lote 03»** (decisiones §5) |
| D-L02-03, larguero de piso | OWNER-RESERVED (CD-L02-14). **Resuelta por el Owner: «Todos, en un Lote 03»** (decisiones §5) |
| D-L02-04, guarda de la holgura horizontal | **Aceptada con condiciones** (CD-L02-15): ámbito peralte o tolerancia, disparo por cambio exacto de cualquiera de los dos; invertir la prueba de la tolerancia con RED; cubrir `A₀`, Actualizar todo e Insertar vista. UNKNOWN: si vincular la tolerancia desde el clásico (plan `None`) entra en el ámbito; lo deciden Coordinador y Architect |
| D-L02-05, holgura vertical | **Aceptada** (CD-L02-16): sin guarda nueva; seguimiento en `ideas-futuras.md` |
| D-L02-06, identidad | **Aceptada** (CD-L02-17): `I-74-L02`, su rama y el tag `integration/I-74-L02` |

## Siguiente paso

Respuesta del Owner registrada (decisiones §5). Siguiente: Proposal V1 con las condiciones del Coordinador (decisiones §4) para el
Architect. Sin Freeze ni código.
