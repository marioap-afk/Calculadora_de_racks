# I-74-L02 — Discovery delta (Lote 02)

Base: `origin/main` `50bac487` (merge de I-74 Lote 01). El código de producto de la base es el del Candidato del Lote 01, `f8ef8d45`:
`git diff --name-only f8ef8d45 50bac487` solo lista `docs/` (MEASURED). Cada afirmación se etiqueta `MEASURED`, `RECONSTRUCTED`,
`INFERENCE` o `UNKNOWN` (LIFECYCLE §4). Las rutas son de `src/` salvo que digan otra cosa.

Alcance propuesto en el [contrato](I-74-L02-holguras-y-medidas-vinculables.md) §2:
1. las dos holguras editables en la ventana como literal, vínculo o fórmula, con la guarda de medios frentes extendida a la holgura horizontal;
2. el fondo de tarima;
3. la altura del larguero de piso.

## Δ-0 — Estabilidad de lo que consume del Lote 01 (DC-01..06)

- MEASURED: la base no cambia producto respecto de `f8ef8d45`. El inventario y las pruebas del Lote 01 ([Discovery](I-74-discovery.md),
  [delta](I-74-discovery-delta.md), [Proposal V5](I-74-proposal-v5.md) §§4-13) siguen válidos en la base sin re-medir: igualdad de código por
  diff, no por igualdad de árbol de una rama ajena.
- MEASURED: la CI de push del merge corre sobre `50bac487` (se registra en el tag `integration/I-74`).

## Δ-1 — Holguras (`selective.verticalClearance`, `selective.palletTolerance`)

**DC-01, comportamiento actual.**
- MEASURED: en la ventana, una holgura vinculada es de solo lectura; una literal es un número `>= 0`
  (`RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.cs:2949-2958`, llamado en `:2508-2509`).
- MEASURED: el editor clásico declara y edita los vínculos de las dos holguras
  (`RackCad.UI/.../RackSelectiveWindow.xaml.cs:464-468`).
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
  encaje de los medios frentes.
- INFERENCE: la holgura vertical solo mueve la altura de los niveles y del vano (`SelectiveGeometryResolver.cs` 350-454); no entra en el
  encaje.

**DC-06, pruebas y guardas.**
- MEASURED: la guarda de propagación solo considera racks con entrada del peralte (`RegistryCommit.cs:333-339`) y solo se dispara si cambia el
  peralte efectivo (`:445-449`).
- MEASURED: en la ventana, R3 solo se dispara si el peralte es pertinente y se mueve (`RackCadRackDoor.cs:427-432`).
- MEASURED: la prueba `RegistryCommitAccreditationTests.UN_CAMBIO_QUE_SOLO_MUEVE_LA_TOLERANCIA_NO_DISPARA_LA_GUARDA` (`tests/RackCad.Tests`,
  línea 432) afirma que bajar la tolerancia por una variable deja de hacer caber el F1 y que el commit queda `IsReady`.
  **EXP-08 del Lote 01 queda MEDIDO**: hoy, un cambio de la holgura horizontal por variable rompe un medio frente en silencio.
- MEASURED: el camino literal de la ventana sí protege los medios frentes al cambiar la tolerancia (`SelectiveEditorViewModel.cs:1939-1945`).

**Lo que está atado al peralte y habría que generalizar.** INFERENCE de una lectura completa, a fijar en la Proposal:
- el campo único `_peralteItem`, el estado pendiente y la escritura del view-model (`SelectiveEditorViewModel.cs` y `.AllPosts.cs`);
- `AdmitPostPeralte` y `SetPostPeralteSource` (`SelectiveDraftEditor.AllPosts.cs:168-247`);
- `SelectiveDesignRead.PostPeralteOptions` (`RackCadRackDoor.cs:138, 339`);
- los textos fijos de `SelectiveLinkedFieldItem` y del XAML;
- el disparo R3 y los textos de `SelectiveSplitFitGuard`.

Lo genérico ya existe: el ítem `SelectiveLinkedFieldItem`, su plantilla, la sesión `LinkedPropertyEditSession`, los estados por propiedad, la
observación de apertura y R0..R2, que ya recorren todo el catálogo.

## Δ-2 — Fondo de tarima (`PalletDepth`)

**DC-01/04, comportamiento y camino.**
- MEASURED: el fondo `k` toma `ExtraFondoDepths[k-1]` si es `> 0`; si no, `PalletDepth` (`SelectiveGeometryResolver.cs:75-79`).
- MEASURED: al cargar, el editor rellena cada fondo extra con su valor o con el del fondo 0 (`SelectiveDraftEditor.cs:1120-1126`).
- MEASURED: al guardar, `PalletDepth` es el fondo 0 y cada fondo extra escribe su propio fondo (`SelectiveEditorState.cs:1343, 1365`).
- **Consecuencia (RECONSTRUCTED):** después de un guardado, todos los fondos extra tienen valor propio. Vincular `PalletDepth` gobernaría
  solo el fondo 0 de un rack de varios fondos. En un rack de un fondo gobierna todo.
- MEASURED: en la ventana, «Profundidad» escribe todos los fondos (`SelectiveEditorViewModel.cs:2463, 2489`).

**DC-05, consumidores.** Lateral, planta, frontal (guarda lateral y cabecera estructural), BOM, separadores, desviadores, topes, marcos de
cotas y celosía de las cabeceras personalizadas, todos por `SelectiveDepthLayout.DepthOfFondo` y `CabeceraDepthOfFondo` (INFERENCE de una
lectura del código, sin medir). No cambia el número de postes, frentes ni fondos.

**Dominio.** `> 0`; un valor `<= 0` se normaliza a 48 (MEASURED en el resolutor, `:75`). Coincide con la regla global de los vínculos.

## Δ-3 — Altura del larguero de piso (`FloorBeamRise`)

- MEASURED: la autoridad es el valor por frente, `FloorBeamRiseOverride`. El general «ya no es autoridad de escritura: solo compatibilidad de
  lectura» (`RackCad.Domain/Systems/Selective/SelectivePalletDesign.cs:706-722`). El resolutor hace `override ?? general`
  (`SelectiveGeometryResolver.cs:329`).
- MEASURED: los editores materializan todos los nulos al cargar (`SelectiveEditorState.MaterializeFloorBeamRises`, `:958-982`).
- **Consecuencia (RECONSTRUCTED):** vincular el valor general no cambiaría el dibujo de ningún rack guardado por los editores actuales.
- MEASURED: el dominio es `>= 0`, y `0` es un valor explícito («ninguna elevación»). En la ventana se edita por frente, con el inspector
  (`SelectiveEditorViewModel.cs:2742-2748`).

## Δ-4 — EXP-01: dominio del consumidor

- MEASURED: ADR-0043 D2 dice que el dominio del consumidor «lo declara el descriptor como dato» y se aplica al efectivo «con el comportamiento
  heredado de los literales».
- MEASURED: el código aplica `> 0` a toda propiedad vinculada (`BindingInspection.cs:493`, usado en `:324` y `:441`;
  `LinkedPropertyExpressionAuthoring.cs:153-158`). El descriptor no tiene dominio.
- Para el peralte coincide (`> 0`), por eso el Lote 01 lo clasificó B.
- Para las holguras no coincide: un literal admite `0` y un efectivo vinculado no. La regla de la variable `Length` (`> 0`,
  `ProjectVariableMutationPreflight.cs:87`) impide `0` por referencia directa, pero no por fórmula.
- **Clasificación: A** (afecta a algo que el lote consume; ante duda, A). Es previa a I-74: existe desde I-49 para las holguras del clásico.
  El lote la haría visible en la ventana.

## DC-07 — Intersecciones

Las de la [evidencia](../automation/evidence/I-74-L02-evidence.md) §2. Largueros (`e05c21cf`) toca `RackCadWindowViewModel*.cs`,
`RackCadWindowView.xaml`, `RackCadRackDoorPort*.cs` y `RackDesignValidation.cs`. Lo que este lote tocaría probablemente
(`SelectiveEditorViewModel*`, `SelectiveDraftEditor*`, `RackCadRackDoor.cs`, `SelectiveSplitFitGuard.cs`, `RegistryCommit.cs`,
`SelectiveLinkedProperties.cs`, `BindingInspection.cs`) no está en esa rama (INFERENCE hasta la Proposal). EXP-07: negativo razonado.

## DC-08 — Fundaciones consumidas

I-74 Lote 01 (Proposal V5, Freeze `d598b519`), integrado en `50bac487`; ADR-0034 (I-47), ADR-0043 (I-49) y la sesión de edición de I-48. Se
verifican en la base por igualdad de código con `f8ef8d45` (Δ-0).

## DC-09 — Materialidad (preliminar)

| M | Estado | Motivo |
|---|---|---|
| M-01 | Activado si se adopta D-L02-02 (b) o D-L02-03 (b) | El valor vinculado pasa a gobernar todos los fondos o frentes mientras está vinculado |
| M-02 | Activado | Tokens persistidos nuevos para el fondo de tarima y la altura del larguero de piso, si entran |
| M-03 | Activado | Los racks con holgura horizontal vinculada pasan a rechazar cambios de variable que rompen un medio frente |
| M-04 | Activado | La guarda cambia qué falla y cómo falla al propagar la holgura horizontal |
| M-05 | No activado | Solo Selectivo |
| M-06 | Activado si se adopta D-L02-01 (a) | Dominio por descriptor, como dato |
| M-07 | No activado | Sin framework ni registro nuevo |
| M-08 | No activado con D-L02-01 (a), que alinea el código con ADR-0043 D2; activado con (b) | — |

Arquetipo propuesto: **FOUNDATION EVOLUTION**.

## Disposición EXP

| EXP | Estado |
|---|---|
| EXP-01 | **Activada, clase A** (Δ-4). Se cierra con D-L02-01 |
| EXP-02 | **Activada**: el valor general del fondo de tarima y de la altura del larguero de piso no es la autoridad del dibujo de un rack guardado (Δ-2, Δ-3). Se cierra con D-L02-02 y D-L02-03 |
| EXP-03 | Negativa: la persistencia de las cuatro propiedades está localizada (DC-03) |
| EXP-04 | Negativa: los consumidores del fondo de tarima pasan por `DepthOfFondo`; ningún contrato entre sistemas |
| EXP-05 | Negativa: los invariantes candidatos (guarda de la tolerancia, gobierno de fondos o frentes) se pueden probar con las herramientas del Lote 01 |
| EXP-06 | **Activada y medida**: la rotura silenciosa de un medio frente por la holgura horizontal (Δ-1, DC-06) |
| EXP-07 | Negativa razonada (DC-07) |
| EXP-08 | **Activada**: la rotura silenciosa (EXP-06) y la diferencia de dominio (Δ-4) son deudas previas que el lote haría visibles |
| EXP-09 | Negativa: DC-09 sin UNKNOWN; depende solo de las decisiones de abajo |

## Decisiones propuestas

- **D-L02-01 (Coordinador + Architect): dominio.**
  - **(a) Recomendada:** el descriptor declara su dominio como dato (ADR-0043 D2): `> 0` para el peralte y el fondo de tarima, `>= 0` para
    las holguras y la altura del larguero de piso. `BindingInspection` y `LinkedPropertyExpressionAuthoring` lo leen del descriptor. Una
    variable `Length` sigue siendo `> 0`, así que `0` solo llega por literal o por fórmula.
  - (b) Mantener `> 0` global y declarar la diferencia. Contradice D2 (M-08) y exige ADR.
- **D-L02-02 (Coordinador + Architect): fondo de tarima.**
  - **(b) Recomendada:** mientras está vinculado, el valor gobierna **todos** los fondos del rack, igual que el campo «Profundidad» de la
    ventana. Los fondos no se editan aparte mientras haya vínculo, y la escritura y la propagación igualan `ExtraFondoDepths` al efectivo.
  - (a) Gobernar solo el fondo 0. Es exacto pero sorprende en racks de varios fondos.
  - (c) Sacarlo del lote. Es un cambio de alcance: OWNER-RESERVED.
- **D-L02-03 (Coordinador + Architect): altura del larguero de piso.**
  - **(b) Recomendada:** mientras está vinculado, el valor gobierna **todos** los frentes (los `FloorBeamRiseOverride`), igual que una
    edición con todos los frentes seleccionados. Los frentes no se editan aparte mientras haya vínculo.
  - (a) Vincular el general: no tiene efecto en racks guardados (Δ-3). Se desaconseja.
  - (c) Sacarlo del lote: OWNER-RESERVED.
- **D-L02-04 (Coordinador): guarda de la holgura horizontal.** Extender la guarda de medios frentes a la holgura horizontal, en la ventana
  (R3) y en la propagación (`RegistryCommit`): ámbito = racks con entrada del peralte o de la tolerancia, y disparo = cambia el peralte o la
  tolerancia efectivos. Como en el Lote 01, sin rechazar defectos históricos ajenos (CD-I74-05).
- **D-L02-05 (Coordinador): holgura vertical.** Sin guarda nueva. No entra en el encaje, y la comprobación de alturas no existe hoy en el
  Selectivo; se registra como seguimiento.
- **D-L02-06 (Coordinador): identidad.** Unidad `I-74-L02`, rama `architecture/ampliacion-sistema-parametrico-l02`, tag
  `integration/I-74-L02`.

Con (b) en D-L02-02 y D-L02-03 el alcance del contrato se mantiene, y no hay decisión OWNER-RESERVED. Si el Coordinador eligiera (c),
volvería al Owner.

## Siguiente paso

Revisión del Coordinador de DC-01..09, EXP y D-L02-01..06 (LIFECYCLE §4). Después, Proposal V1 para el Architect. Sin Freeze ni código.
