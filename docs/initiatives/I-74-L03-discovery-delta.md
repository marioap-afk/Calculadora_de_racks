# I-74-L03 — Discovery delta (Lote 03, cimientos del sistema paramétrico)

Base: `origin/main` `50bac487` (merge de I-74 Lote 01). MEASURED: `git diff --stat 50bac487 HEAD -- src` vacío en el worktree `D:/i74-l03`.
Referencia no integrada: el Candidato del Lote 02, `fb59d858`, marcado «L02, no integrado» donde se cita.
Etiquetas: `MEASURED` (leído en el código o medido), `RECONSTRUCTED` (de una lectura delegada con archivo y línea, sin repetir), `INFERENCE`,
`UNKNOWN`. Las lecturas delegadas fueron de solo lectura; la sesión comprobó a mano las afirmaciones marcadas MEASURED en
[evidencia](../automation/evidence/I-74-L03-evidence.md) §3.

Objetivo del lote (contrato §2): validación genérica antes y después, vínculos con lugar, borrador y ventana desde el catálogo, vincular desde
el borrador, pruebas y OV por catálogo.

## DC-01. Comportamiento observable

- **Ventana.** En la base solo «Peralte del poste» se vincula, y solo en un rack abierto del dibujo (`SelectiveEditorViewModel.cs:678-683,
  779-783`). Las holguras vinculadas abren de solo lectura («decisión 12» de I-64, `:606-610`; `SelectiveDraftEditor.cs:1225-1236`).
  RECONSTRUCTED. L02, no integrado: las tres son vinculables.
- **Editor clásico.** Vincula solo las dos holguras (`RackSelectiveWindow.xaml.cs:464-468`); con el peralte vinculado rechaza la escritura que lo
  cambie (`LinkedPropertyReconciler.cs:120-121, 239-263`). RECONSTRUCTED.
- **Propagación.** «Variables» redibuja el lote en una transacción, deshecha con un «U»; se bloquea con un borrador abierto modificado de un rack
  afectado (`VariablesPageViewModel.cs:360-361, 397, 1077-1088`). RECONSTRUCTED.
- **Guarda de medios frentes.** Una autoridad, `SelectiveSplitFitGuard`, que cuenta solo los medios frentes que cabían antes y dejan de caber
  (MEASURED en L02, `Broken`; en la base `:138-148`, RECONSTRUCTED). Corre en el borrador, en R3 de `PlanSelectiveApply` solo si el peralte se
  mueve, y en `RegistryCommit.AccreditRacksInScope`. Falla cerrada sin catálogo o con plan desactualizado.
- **Rack nuevo.** MEASURED: `PlanNewRack` rechaza todo estado final no literal con «El Selectivo nuevo tiene una propiedad vinculada … no se
  insertó nada.» (`SelectiveDoorInsertion.cs:104-106, 126-130`). INFERENCE: la ventana no llega a ese rechazo, porque un borrador nuevo no tiene
  campos vinculables.
- **«Duplicar» de la ventana.** Pierde los vínculos sin aviso: la copia se hace desde el diseño de dominio (`RackCadWindowViewModel.Drafts.cs:
  463-471`; `SelectiveDraftEditor.cs:1045-1057`). RECONSTRUCTED. `RACKDUPLICAR` del dibujo, en cambio, conserva el mapa
  (`RackEnvelopeRestamp.cs:52-78`).
- **Plantillas de biblioteca.** Se exportan sin mapa (`SelectiveLibraryExport.cs:91`, y sus pruebas lo fijan); al abrir una con vínculos, se
  abre con literales y un aviso (`RackCadWindowViewModel.Drafts.cs:237-240, 291-300`). RECONSTRUCTED.

## DC-02. Dueños y gobierno

| Regla o valor | Dueño | Gobierna |
|---|---|---|
| Catálogo de descriptores (identidad, tipo, cuatro accesores mecánicos) | `SelectiveLinkedProperties.cs` | ADR-0034 §2; Freeze de I-48 (V8 R-02, G4B); I-74 V5 |
| `PropertyId` (texto no vacío, comparación ordinal) | `PropertyId.cs:22-78` | I-47 §1-bis |
| Resolutor efectivo (único, falla cerrada) | `SelectiveEffectiveDesignResolver.cs:95-188` | I-47 D-04-bis, I-48 G4B, I-74 V5 §5.1 |
| Reconciliador | `LinkedPropertyReconciler.cs:143-331` | ADR-0034 §7-§8, I-48 G4C, I-74 V5 §3/§7.2 |
| Costura de escritura de variables | `RegistryCommit.cs:106-495` | I-48 V8 R-01, I-74 V5 §8, ADR-0043 D18 |
| Guarda de medios frentes | `SelectiveSplitFitGuard.cs` | I-74 V5 §8, ADR-0043 D18 |
| Peralte solo en poste formado | `SelectiveFormedOnlyBinding.cs:26-57` | I-74 V5 §5.1, ADR-0054 |
| Borrador de la ventana | `SelectiveDraftEditor*.cs` | I-74 V5 §4, §6.2 |
| Inserción de un rack nuevo | `SelectiveDoorInsertion.cs:117-137` | I-74 V5 §6.1 (R0), CD-I74-08 |
| Editor clásico sin funciones nuevas | — | ADR-0052, CD-I74-01 |

RECONSTRUCTED. ADR-0034, ADR-0043, ADR-0052 y ADR-0054 constan como aceptados.

## DC-03. Persistencia

- Los vínculos viven en `SelectivePalletDesignDocument.PropertyValues` (`Dictionary<string, SelectivePropertyValueDocument>`, omitido si es
  nulo; `:151-152`). Cada entrada: `Kind` (`projectVariable` | `expression`), `VariableId`, `Expression`, y `[JsonExtensionData]`. El valor
  literal congelado vive en el campo del documento, no en el mapa. RECONSTRUCTED.
- Desconocidos: `JsonExtensionData` en la raíz, en cada entrada y en el sobre `RackEmbedDocument`. `WithDesign` conserva mapa, entradas y
  extensiones y vuelve a congelar cada literal del catálogo; `From(design, id, name)` lo descarta todo. RECONSTRUCTED.
- Versión: un documento con vínculos pasa a la línea 2.0; `SelectiveDesignSchema.ResolveWriteVersion` es pegajosa y no baja; una versión mayor
  que la que el build lee se rechaza. RECONSTRUCTED.
- Dibujo: el diseño va en el Xrecord `RACKCAD_SELECTIVE` del diccionario de extensión de la definición de bloque, en trozos de 255 caracteres;
  el registro de variables, en `RACKCAD_PROJECT` del diccionario de objetos con nombre. RECONSTRUCTED.
- **Para los vínculos con lugar:** una clave con lugar cabe en el mapa sin cambiar el DTO, pero el resolutor busca la clave exacta y rechazaría
  una desconocida (`UnknownPropertyId`). Cambia el **significado** de lo guardado (M-02).

## DC-04. Caminos

- **(a) Campo vinculado y «Actualizar».** `SelectiveLinkedFieldItem` → `LinkedPropertyEditSession` → admisión en el borrador → «Actualizar»
  (`WriteSelective`, `SnapshotForWrite` con los estados finales y la observación de apertura) → Plugin `RACKSELECTIVOAPLICAR` →
  `PlanSelectiveApply` (R0, R1, reconciliar, R2, R3) → `ApplySelectiveEdit` → serializar y redibujar. RECONSTRUCTED.
- **(b) Variable desde «Variables».** `RACKVARIABLESAPLICAR` → `VariablesDoorRules.PlanWrite` → `ProjectVariablesBatch.Plan` (cada rack resuelto
  contra el registro) → `ProjectVariableMutationExecutor` → `RegistryCommit.RequiresReread`/`Prepare` → escritura del registro y de los racks en
  una transacción. RECONSTRUCTED.
- **(c) Rack nuevo.** `OpenAsNewDraft` → `SelectiveEditorViewModel.ForNewRack` → `RACKSELECTIVONUEVO` → `PlanNewRack` →
  `NewRackRequest(...)`, que solo lleva el diseño de dominio → el Plugin construye el documento con `From(design, id, name)`. RECONSTRUCTED; el
  último salto es INFERENCE.

## DC-05. Consumidores

- El mapa `PropertyValues` solo lo leen tipos de Application; una prueba de conformidad prohíbe nombrarlo en UI y Plugin
  (`ProjectVariablesConformanceTests.cs:223-228`). El catálogo es `internal` y solo lo ve el ensamblado de pruebas. RECONSTRUCTED.
- **Ramas por propiedad fuera del catálogo** (lo que este lote debe quitar), en la base: `SelectiveDraftEditor.cs:155-157`;
  `RackCadRackDoor.cs:317, 335, 428, 562-575`; `RegistryCommit.cs:330-339`; `SelectiveFormedOnlyBinding.cs:47`;
  `SelectiveEditorViewModel.cs:651-653, 781, 2508-2509, 2949-2952`; `RackCadWindowViewModel.Drafts.cs:240, 305`;
  `VariablesPageViewModel.cs:1156-1159` (el peralte sale como «Otra propiedad»; L02 lo corrige); `ProjectVariableRepairText.cs:216`; el clásico.
  RECONSTRUCTED. L02 sustituye varias por `Inputs` y una tabla de nombres, pero añade `ValueOf`/`PutValue` por propiedad (MEASURED).
- Fuera del núcleo: `RACKDUPLICAR` y `RACKLAYOUT` vía `RestampResult.cs:76`; proyección de variables en población, métricas, BOM, puerta y
  hermanas; `RackOutputVerdict.cs:170`. El BOM usa solo el diseño resuelto. RECONSTRUCTED.
- Hueco de búsqueda: comparadores de JSON crudo (`AuthoredCanonical`) que podrían llevar el mapa sin nombrarlo: UNKNOWN.

## DC-06. Pruebas y guardas

- **Pins del censo** (fallarían a propósito al añadir un descriptor): `LinkedPropertyFoundationTests.cs:151` (cuenta 3, y fija como
  desconocidos `selective.palletDepth` y `selective.floorBeamRise`), `LinkedPropertyKernelTests.cs:628-634`,
  `G10LegacyEditorCharacterizationTests.cs:102-105, 115`. RECONSTRUCTED.
- **Plantillas solo literales:** `SelectiveLibraryExportTests.cs:98, 116`, que fallarían a propósito con el objetivo 4. RECONSTRUCTED.
- Resolutor, reconciliador, `RegistryCommit`, guarda, campo de la ventana e inserción tienen sus clases de prueba (lista en las lecturas).
- **Huecos:** nada recorre el catálogo para comprobar que cada descriptor ida y vuelta, congela, resuelve y tiene campo; ninguna prueba con lugar;
  la gramática de `PropertyId` solo se prueba como no vacía; las etiquetas de «Variables» sin prueba. RECONSTRUCTED / INFERENCE.

## DC-07. Archivos calientes e intersecciones

Evidencia §2: el Lote 02 (28 archivos del área, base funcional de este lote) y Largueros (15). Archivo caliente propio: `docs/ROADMAP.md` (la fila
de este lote y la del Lote 02 se insertan en el mismo punto: conflicto trivial al integrar el segundo). EXP-07 activada.

## DC-08. Fundaciones consumidas

| Fundación | Autoridad | Código y pruebas en la base | Registro descriptivo |
|---|---|---|---|
| Variables de proyecto (I-47) | ADR-0034 | coinciden | FOUNDATIONS la lista |
| Propiedades vinculables (I-48) | Freeze de I-48 (`32e3750`) | coinciden; el descriptor sigue mecánico | FOUNDATIONS la lista, pero dice que el mapa guarda el valor, y no es así |
| Expresiones (I-49) | ADR-0043 | coinciden | FOUNDATIONS no tiene entrada propia; el contrato de I-49 dice `claimed` y el ROADMAP, integrada |
| I-74 Lote 01 | Proposal V5, Freeze `d598b519` | coinciden | FOUNDATIONS dice «pendiente de integración» |

RECONSTRUCTED. Además, `I-48-proposal-v8.md:292-298` dice «NOT CONSENSUS» mientras el contrato de I-48 registra el Freeze `32e3750`: UNKNOWN si es
solo el texto anterior al consenso.

## DC-09. Materialidad y arquetipo

| M | Estado | Evidencia |
|---|---|---|
| M-01 | activado (creador) | aparece una autoridad nueva y única de defectos del rack; las guardas por propiedad dejan de ser dueñas |
| M-02 | activado | claves con lugar en `PropertyValues`; plantillas que guardan vínculos |
| M-03 | activado | escrituras que hoy pasan y dejarán de pasar (defectos nuevos que no se comprobaban); plantillas y copias que conservan vínculos |
| M-04 | activado | ajustes silenciosos del resolutor que pasan a ser defectos visibles |
| M-05 | activado por duda | el mapa lo consumen `RACKDUPLICAR`, `RACKLAYOUT`, la proyección y el BOM; si el descriptor se independiza del sistema, también otros kinds |
| M-06 | activado | el catálogo de descriptores es el punto de extensión y cambia de forma |
| M-07 | activado | validador genérico y vínculos con lugar son mecanismos transversales nuevos |
| M-08 | activado | contradice a propósito CD-I74-08, I-47 G15, CD-I74-05 y la lectura estricta de I-48 G4B (abajo) |

**Arquetipo propuesto: NEW ARCHITECTURE** (M-07 y M-01 creador).

## Expansiones

| EXP | Evaluación |
|---|---|
| EXP-01 | **Activada.** (a) Contradicciones queridas, cada una con su autoridad: CD-I74-08 (rack nuevo literal) la revierte el Owner (CD-L03-01); I-47 G15 y V5 §71 (biblioteca solo literal) se siguen de CD-L03-01 y CD-L03-03 pero nadie las nombró: **D-L03-03**; I-48 G4B (descriptor mecánico) se estira con metadatos declarativos: **D-L03-04**; CD-I74-05 (guarda limitada al peralte) la sustituye el validador genérico. (b) Discrepancias del registro descriptivo: FOUNDATIONS (I-74 pendiente, I-49 sin entrada, el mapa «guarda el valor») y el contrato de I-49: clase B propuesta, porque el código y los ADR mandan y nada consumido cambia; necesitan Coordinator y Architect |
| EXP-02 | **Activada.** No hay autoridad única de validación: cada regla devuelve su primer mensaje y la revisión de alturas solo corre al editar una cabecera |
| EXP-03 | No activada: la persistencia se localiza desde el Core |
| EXP-04 | **Activada.** Consumidores a más de un salto (`RestampResult`, proyección, BOM, `RackOutputVerdict`) |
| EXP-05 | **Activada.** Invariantes candidatos sin prueba: ida y vuelta por descriptor, clave con lugar, gramática de `PropertyId` |
| EXP-06 | **Activada.** El resolutor geométrico ajusta en silencio (separación mínima, overrides `<= 0`, medio frente que no cabe dibujado entero) |
| EXP-07 | **Activada.** Lote 02 y Largueros |
| EXP-08 | **Activada.** INFERENCE: la holgura vertical que sube por variable puede dejar el nivel superior sobre una cabecera de alto fijo o una altura manual sin que nada lo compruebe (D-L02-05) |
| EXP-09 | No activada: M-05 se cuenta activado por la regla de duda |

## Decisiones propuestas

| ID | Pregunta | Recomendación de la sesión | Quién |
|---|---|---|---|
| D-L03-01 | Dirección de un vínculo con lugar | Clave = token + lugar por posición (fondo, frente, nivel, poste, cabecera), y el borrador reubica las claves en cada edición de estructura: hoy los elementos no tienen identidad estable. Alternativa: dar identidad estable a los elementos (M-02 mayor) | Architect |
| D-L03-02 | Validador genérico | Función pura sobre (sistema resuelto + catálogo) que devuelve defectos con tipo, lugar y severidad; rechaza solo los nuevos y solo los graves; los ajustes silenciosos del resolutor se reportan como defectos; corre en los dos puntos de paso (`PlanSelectiveApply`, `AccreditRacksInScope`) y en el borrador | Architect |
| D-L03-03 | Plantillas de biblioteca con vínculos | Guardar los vínculos en la plantilla (enmienda a I-47 G15 y V5 §71); al llegar a un dibujo sin la variable, número y aviso (CD-L03-03) | Owner (alcance) |
| D-L03-04 | Descriptor | Sigue sin comportamiento; gana metadatos declarativos (nombre, unidad, dominio, nota, forma del lugar). Enmienda explícita de la redacción de I-48 G4B | Architect |
| D-L03-05 | Primer consumidor | Una unidad solo de fundación se fusiona con su primer consumidor (LIFECYCLE §2). Propuesta: la profundidad de tarima por fondo, que ejerce lugar, borrador y validación, y el resto de medidas por rack de la tanda 1. Exige presentar al Owner la pregunta de CD-L02-19 | Owner y Coordinator |
| D-L03-06 | Agrupación | Un Discovery y un Freeze; implementación por gates (validador, catálogo y borrador, lugar, borrador vinculable, consumidor) y una sola OV | Coordinator |
| D-L03-07 | Censos y pins | Los tres pins de cuenta pasan a una prueba de contrato que recorre el catálogo; se cambian a propósito | Coordinator |
| D-L03-08 | Secuencia con el Lote 02 | El Freeze espera la integración del Lote 02 (Owner Validation pendiente) | Owner |

## Estado

DC-01..DC-09 completos con las etiquetas de arriba. Expansiones activadas: EXP-01, 02, 04, 05, 06, 07 y 08, que el Coordinator autoriza o
reduce. Ninguna clase A abierta: las contradicciones de EXP-01 (a) son cambios queridos con su autoridad nombrada, y las de (b) se proponen B.
Siguiente: revisión del Coordinator.

---

## Revisión 1 (CD-L03-07..13 y ronda al Owner, decisiones §§6-7) (2026-12-10)

Esta revisión **sustituye** lo de arriba donde lo contradice. Base `50bac487`, sin cambios en `src` (MEASURED). Las mediciones nuevas vienen de
una lectura delegada de solo lectura con archivo y línea, sobre la base; donde no se dice otra cosa son MEASURED en esa lectura.

### R1-0. Alcance: esta unidad es la U1

Por CD-L03-26: validador genérico, borrador y campos generados del catálogo, vincular desde el borrador (rack nuevo y «Duplicar» de la ventana),
y como primer consumidor las medidas por rack que faltan. Los vínculos por elemento (U2) y las plantillas con vínculos (U3, con su ADR) quedan
fuera de esta unidad. Lo que sigue se acota a eso.

### R1-1. DC-02, autoridades que faltaban

| Autoridad | Dónde | Qué dice | Efecto en U1 |
|---|---|---|---|
| ADR-0032 D9 | `docs/adr/0032-…md:138-149` | la altura de una cabecera personalizada que no cuadra se avisa, no se corrige (143-145) | CD-L03-23 la deja intacta: sigue siendo aviso |
| ADR-0032 D10 | `:151-164` | autoridad por fondo y por (fondo, frente); «0 = derivado» solo para la profundidad de cabecera (157); la herencia `<= 0` vive en el código (`SelectiveDraftEditor.cs:514, 544, 1124-1125`) | U2 |
| ADR-0043 D11 | `docs/adr/0043-…md:791-832`; P24.8-P24.10 en 825-828 | duplicar y restampar conservan `PropertyValues`; exportar a biblioteca lo quita y escribe solo literales en la línea 1.0; la autoridad multivista compara el mapa | P24.9 es U3. P24.8: INFERENCE, el «Duplicar» de la ventana que pierde el mapa no lo cumple hoy; U1 lo alinea |
| ADR-0054 D4 | `docs/adr/0054-…md:74-80` | `RackOutputVerdict` es la única composición del veredicto de salida (76) | ver R1-5 |
| Decisión 12 de I-64 | `docs/automation/evidence/I-64-pilot/VENTANA-RACKCAD/construido.md:421` (también 491, 1113, 1545); origen UNKNOWN (`I-74-discovery.md:16, 193`) | la ventana no ofrece vínculos | ya superada para el peralte (CD-I74-02) y para todo lo vinculable por CD-L03-01 |
| I-48 R-02 | `docs/initiatives/I-48-proposal-v2.md:120-151`, cerrada en `I-48-proposal-v3.md:37` | catálogo cerrado, inmutable, en Application; prohibiciones en 132-135 | corrige la cita «G4B» de arriba; ver R1-4 |
| `RackDesignValidation` | `src/RackCad.Application/Persistence/RackDesignValidation.cs:24` | un diseño sin frentes no se lee | una regla más del validador |

### R1-2. DC-03 y DC-04, lo que faltaba

- **Biblioteca.** `SelectiveLibraryExport.cs:84-93` quita el mapa y escribe la línea 1.0 (ADR-0043 P24.9). Abrir una plantilla como borrador:
  `RackCadWindowViewModel.Utilities.cs:122, 130` → `OpenDesignAsNewRack` (143-147) → `RackCadDrafts.cs:68` → `CreateSelectiveDraft`, con la
  regla de poste formado (`RackCadWindowViewModel.Drafts.cs:205-210`), `ToDomain` (221), `LoadFrom` con estados nulos (229) y los avisos (237,
  240). Es U3.
- **«Duplicar» de la ventana.** `RackCadWindowViewModel.Drafts.cs:354-370` → `CopyOf` (463-471) con `From(design, null, null)` (471); la
  instantánea también sale de `From(Design, null, null)` (`SelectiveDraftEditor.cs:1049`). Sigue por `RackCadDrafts.cs:77` →
  `CreateSelectiveDraft` → `LoadFrom` (229), que deja todo literal (`SelectiveDraftEditor.cs:898-906`). INFERENCE: los estados finales de la
  instantánea no se pasan.
- **Rack nuevo, cable de inserción.** `RACKSELECTIVONUEVO` (`RackCadRackDoorCommands.cs:536-580`) → `PlanNewRack` (rechazo en
  `SelectiveDoorInsertion.cs:126-130`) → `NewRackRequest` (`ISelectiveEditOutcome.cs:54-61`) y `SelectiveInsertionRequest`
  (`RackInsertionRequest.cs:263-271`), que llevan solo el diseño de dominio → `DispatchInsertion` (`RackMenuCommands.cs:153`, caso Selectivo
  209-221) → `RackViewBatchProducts.SelectiveNew` (`RackViewBatchProducts.cs:28-35`), que construye el documento con `From(design, rackId,
  rackName)` sin mapa. DC-04 (c) pasa a MEASURED (CD-L03-07). `DispatchInsertion` lo comparten la biblioteca clásica
  (`RackBibliotecaCommands.cs:47`) y el menú (`RackMenuCommands.cs:80, 114, 140`) (EXP-04).

### R1-3. DC-05, inventario medido

- **Lectores de `PropertyValues` en código: 16 archivos, todos en Application.** Persistencia: `SelectiveDesignSchema.cs`,
  `SelectivePalletDesignDocument.cs`, `SelectivePalletDesignStore.cs`. Variables: `LinkedPropertyReconciler.cs`,
  `ProjectVariableConsumerProbe.cs`, `ProjectVariableMutationPreflight.cs`, `ProjectVariablesBatch.cs`, `ProjectVariablesWorkspace.cs`,
  `RecoveryAssessment.cs`, `RegistryCommit.cs`, `SelectiveLinkedPropertyKernel.cs`. Selectivo: `SelectiveEditorOpen.cs`,
  `SelectiveEffectiveDesignResolver.cs`, `SelectiveFormedOnlyBinding.cs`, `SelectiveLibraryExport.cs`. Fuera de Application solo
  `RackCadWindowViewModel.Drafts.cs:240, 305`, con `HasBindingEntry`.
- **Corrección de DC-05:** el BOM sí compara el mapa. `BomAuthoredAuthority.Resolve` (`BomAuthoredAuthority.cs:84`) llama a
  `SelectiveAuthoredAuthority.IsSameAuthority` (`SelectiveAuthoredAuthority.cs:96`), que serializa el documento entero (`Canonical`, 159): el
  mapa entra por defecto. La sesión lo comprobó en el comentario de la clase (`BomAuthoredAuthority.cs:66-75`). `AuthoredCanonical` no cubre el
  Selectivo (`AuthoredCanonical.cs:29, 90, 161, 238`): el hueco de búsqueda de arriba se cierra. Otros llamadores de `IsSameAuthority`:
  `RackDuplicationPlan.cs:450`, `RegistryCommit.cs:396`, `RackCadRackDoor.cs:525`.

### R1-4. DC-06 y DC-08

- Pines que **no cambian**: `G10LegacyEditorCharacterizationTests` («el clásico no gana función») y
  `NADIE_FUERA_DE_APPLICATION_TOCA_EL_MAPA_DE_VINCULOS` (`ProjectVariablesConformanceTests.cs:223-228`). Los de cuenta del catálogo cambian a
  propósito, con la prueba de contrato y su RED (CD-L03-20).
- DC-08: la UNKNOWN sobre I-48 se cierra; V8 no cambió desde `32e3750` (CD-L03-07).

### R1-5. EXP-02, tabla de reglas (salida pedida por CD-L03-09)

| Regla | Dueño | Modo hoy | ¿Pura sobre sistema + catálogo? |
|---|---|---|---|
| Poste del catálogo; poste y peralte estructurales ajustados al catálogo | `SelectiveDraftEditor.cs:933-945` | bloquea; el ajuste es silencioso | sí |
| Peralte > 0; holgura >= 0 | `SelectiveDraftEditor.cs:947, 1225-1241` | bloquea | sí (valor) |
| Un solo tipo de cabecera por rack (ADR-0054 D7) | `SelectiveGeometryResolver.cs:39` | bloquea | sí |
| Tramos de medio frente que caben | `SelectiveSegmentFit.cs:82, 136` | bloquea | sí |
| Un medio frente que cabía sigue cabiendo, en toda edición | `SelectiveDraftEditor.Splits.cs:46-91` | bloquea y restaura | sí (antes y después) |
| Lo mismo ante un cambio del peralte, en escritura y propagación | `SelectiveSplitFitGuard.cs:107, 142, 174, 192` | bloquea | sí |
| Medios frentes que ya no caben al abrir | `SelectiveSegmentFit.cs:162` | avisa | sí |
| Larguero estructural conectado; separadores estructurales | `SelectiveStructuralBeams.cs:42`; `SelectiveCabeceraAuthority.cs:54` | bloquea la salida | sí |
| Altura de cabecera personalizada frente al último nivel | `SelectiveCabeceraHeightReview.cs:89, 187` | **avisa** (ADR-0032 D9); solo corre al escribir una cabecera | sí |
| Peralte vinculado solo en poste formado | `SelectiveFormedOnlyBinding.cs:38, 53` | bloquea | no (construcción y vínculo) |
| Diseño con frentes | `RackDesignValidation.cs:24` | bloquea al leer | documento |
| Veredicto de salida | `RackOutputVerdict.cs:86` | niega, solo línea estructural (ADR-0054 D4) | (json, catálogo) |
| Seguridad: saque > 0; desviador entero par > 8; parrillas que caben | `RackCadSafetyPanel.cs:752-755, 848-852, 795-814` | bloquea, **en la capa de UI** | sí (celdas) |
| Espacio del desviador; celdas sin parrilla | `RackCadSafetyPanel.cs:650-657, 817-818` | avisa, en la capa de UI | — |
| R0-R3 de la ventana; acreditación de la propagación | `RackCadRackDoor.cs:360-435`; `RegistryCommit.cs:360-469` | bloquea; la propagación solo comprueba el encaje si cambia el peralte (446) | no |

**Hallazgos para el diseño:**
1. **«Misma regla que a mano» (CD-L03-23) no se cumple hoy.** A mano, toda edición pasa la guarda de medios frentes; por variable, solo si
   cambia el peralte (`RegistryCommit.cs:446`). A mano una holgura acepta 0; por variable, no (`LinkedPropertyExpressionAuthoring.cs:153-157,
   175`; `BindingInspection.cs:493`). El Lote 02 corrige las dos cosas para las holguras (L02, no integrado); U1 las generaliza.
2. **Reglas en la capa de UI.** Las de seguridad viven en `RackCad.UI`; un validador de Application no las puede componer sin moverlas (M-01).
3. **Segunda composición.** INFERENCE: la puerta de salida de la ventana combina las reglas del larguero estructural y de los separadores sin
   pasar por `RackOutputVerdict`, frente a ADR-0054 D4 (que habla de una sola composición). EXP-01 a decidir por el Coordinator.
4. **La revisión de alturas no corre en ediciones de todo el rack** (una holgura vertical que sube). INFERENCE; con CD-L03-23 seguiría siendo
   aviso, pero debe correr.

### R1-6. EXP-06: ajustes silenciosos y centinelas

Ajustes silenciosos medidos: escala de anotación `<= 0` → 1 (`SelectiveDraftEditor.cs:1166, 1217`); separación `<= 0` → por defecto (1211);
número de fondos acotado (565); poste desconocido → el primero, con aviso (1390-1402); peralte de larguero → el primero permitido (663);
`FloorBeamRise < 0` → por defecto (1100); saque `<= 0` → por defecto (`SelectiveTopePlacement.cs:30`); desviador inválido → por defecto
(`SelectiveDesviadorPlan.cs:326`). Por CD-L03-10, un `<= 0` que significa «automático» o «heredado» es semántica decidida, no defecto. **Caso
nuevo que U1 debe cerrar:** un vínculo que da 0 donde 0 es centinela pasaría a «automático» sin aviso; el dominio del descriptor debe excluir el
centinela.

### R1-7. Primer consumidor: medidas por rack (condición 7, acotada a U1)

| Parámetro | Campo | Dominio a mano | Centinela | Edita | Puede mover encaje o alturas |
|---|---|---|---|---|---|
| Peralte del poste\* | `:63` | > 0 | — | ventana | sí |
| Holgura horizontal\* | `:64` | >= 0 (variable: > 0 en la base) | — | ventana | sí (encaje) |
| Holgura vertical\* | `:65` | >= 0 (variable: > 0 en la base) | — | ventana | alturas |
| Escala de texto | `:117` | > 0 | `<= 0` o vacío → 1 | ventana | no (INFERENCE) |
| Saque del tope | `:640` | > 0 | `<= 0` → por defecto | panel de seguridad | no (INFERENCE) |
| Longitud del desviador | `:644` | entero par > 8 | vacío o `<= 0` → por defecto | panel de seguridad | aviso de espacio |
| Primer nivel del desviador | `:645` | igual | igual | panel de seguridad | aviso de espacio |
| Ancho de cada parrilla | `:651` | vacío o > 0, que quepa | `<= 0` = ancho de la tarima | panel de seguridad | sí (cabe / no cabe) |
| Parrillas por nivel | `:652` | vacío o entero > 0, que quepa | `<= 0` = las que quepan | panel de seguridad | sí |

\* Ya vinculables. Campos en `SelectivePalletDesignDocument.cs`. Fuera del consumidor: el número de fondos (conteo que cambia la estructura,
CD-L03-02) y `FloorBeamRise` (legacy de solo lectura, ADR-0032 D8).

**Lo que este consumidor exige del diseño:**
- variables que no son longitudes (una escala, un conteo) y dominios con entero, par y exclusión del centinela;
- los campos de seguridad viven en la selección de su familia, que puede no estar: el descriptor necesita una regla de aplicabilidad, en tensión
  con CD-I74-04 («sin framework de aplicabilidad»).

### R1-8. EXP-01 reclasificada para U1

| Contradicción | Clase | Estado en U1 |
|---|---|---|
| CD-I74-08, no-objetivo de V5 §1, R0 de V5 §6.1, decisión 12 de I-64 (rack nuevo y ventana) | A | **cerrada** por el Owner (CD-L03-01) |
| ADR-0043 D11 P24.9 e I-47 G15 (biblioteca solo literal) | A | **fuera de U1**: U3, con un ADR que el Owner decidió hacer (CD-L03-25) |
| ADR-0032 D9-D10 y CD-L02-19 | A | D9 intacto (CD-L03-23); D10 y el vínculo por elemento, U2 (CD-L03-24) |
| ADR-0034 §4 frente a claves por posición | A (duda) | U2 |
| I-48 R-02 y CD-I74-04 (catálogo cerrado; sin aplicabilidad) | A | **abierta en U1**: metadatos declarativos, tipos no longitud y aplicabilidad por familia (R1-7). Deciden Coordinator y Architect |
| CD-I74-05 (guarda acotada al peralte) | A | **abierta en U1**: la sustituye el validador. Deciden Coordinator y Architect |
| ADR-0054 D4 frente a la puerta de salida de la ventana (R1-5, hallazgo 3) | por decidir | INFERENCE nueva; la clasifica el Coordinator |
| FOUNDATIONS y contrato de I-49 (registro descriptivo) | B | confirmada por el Coordinator; falta el Architect |

### R1-9. EXP y materialidad

- EXP-04 añade `DispatchInsertion` y sus llamadores; EXP-05 añade «un vínculo nunca pasa a otro elemento» (U2) y la equivalencia legacy (K);
  EXP-08 añade el «Duplicar» de la ventana que pierde vínculos sin aviso; **EXP-09 cerrada** con M-05 activado por evidencia
  (`RestampResult.cs:76`, `RackOutputVerdict.cs:170`, `BomAuthoredAuthority`).
- **Materialidad de U1:** M-01 creador (autoridad única de defectos; reglas de seguridad que pasan de UI a Application), M-02 (el cable de
  inserción lleva vínculos; un rack nuevo nace con mapa), M-03, M-04 (centinelas y «número y aviso»), M-05, M-06, M-07, M-08 (R1-8).
  **Arquetipo: NEW ARCHITECTURE** (CD-L03-13).

### R1-10. Decisiones para el Architect (nuevas o reformuladas)

| ID | Pregunta |
|---|---|
| D-L03-02 | Validador genérico con las condiciones de CD-L03-15 y CD-L03-23: compone sin quitar dueños, los centinelas no son defecto, corre también en la inserción vinculada, y bloquea por variable exactamente lo que bloquea la mano |
| D-L03-04 | Metadatos del descriptor como datos, catálogo cerrado y del Selectivo (CD-L03-17) |
| D-L03-09 | Variables que no son longitudes (escala, conteo) y dominios con entero, par y exclusión del centinela |
| D-L03-10 | Aplicabilidad de los descriptores de seguridad (la familia puede no estar), frente a CD-I74-04 |
| D-L03-11 | Mover a Application las reglas de seguridad que hoy viven en la capa de UI |

D-L03-01 (forma de la clave con lugar) pasa a U2.

### R1-11. Estado

Condiciones del Coordinator: 1 (esta revisión) y 2 (ronda al Owner, decisiones §7) cumplidas. **La 3 bloquea la Proposal V1**: se redacta
sobre una base con el Lote 02 integrado, repitiendo DC-01..06, y el Lote 02 espera la Owner Validation. Siguiente: ronda 2 del Coordinator
sobre esta revisión.

## Revisión 2 (condición 1 de la ronda 2; base apilada, decisiones §11) (2026-12-11)

Base: HEAD `01b0faf9`, que contiene `50bac487` (Lote 01) y el merge `8ba58229` de la punta del Lote 02 (`d8d83d14`, Candidato `fb59d858`).
MEASURED: `git diff fb59d858 HEAD -- src tests` vacío; en código, la base es el Candidato del Lote 02, que cambió 21 archivos de `src` respecto
a `50bac487`. El barrido de referencias fue una lectura delegada de solo lectura (RECONSTRUCTED); la sesión comprobó a mano lo marcado
MEASURED. Los archivos que el Lote 02 no tocó son idénticos byte a byte a la base de R1, así que sus referencias siguen exactas.

### R2-1. DC-01..06 sobre la base apilada

| Sección | Qué cambia respecto de R1 | Referencias en HEAD |
|---|---|---|
| DC-01 ventana | Las tres propiedades (peralte y dos holguras) son vinculables en un rack del dibujo; las holguras solo quedan de solo lectura si la lectura no trae opciones | `SelectiveEditorViewModel.cs:663-668, 706-711, 810-824, 2993-3010` |
| DC-01 rack nuevo | Igual que R1: sin lectura no hay campos vinculables; las tres propiedades dicen «Se vincula una vez insertado» | `SelectiveDoorInsertion.cs:104-130`; `SelectiveEditorViewModel.AllPosts.cs:135-136` |
| DC-01 guarda | Se dispara por `SelectiveSplitFitGuard.Inputs` (peralte y holgura horizontal), no solo por el peralte | `SelectiveSplitFitGuard.cs:105-119, 165-176` |
| DC-02 descriptor | Además de los accesores lleva `Domain` como dato | `SelectiveLinkedProperties.cs:37-59, 72-76` |
| DC-02 registro | MEASURED: el disparo compara cada propiedad de `Inputs` (`ChangedInputs`); el ámbito es por entrada de alguna `Inputs` | `RegistryCommit.cs:157-167, 338-342, 451-456, 482-495` |
| DC-03 | Igual: el Lote 02 no cambia la persistencia | `SelectivePalletDesignDocument.cs:63-67, 117, 151-152, 630-652` |
| DC-04 | La admisión y la escritura pasan por `AdmitLinked` y `SetLinkedSource`; la lectura lleva `LinkedOptions` por propiedad | `SelectiveDraftEditor.AllPosts.cs:200-232, 248-294`; `RackCadRackDoor.cs:139, 333-342, 364-449` |
| DC-05 | Varias ramas por propiedad pasaron a recorrer el catálogo, `Inputs` o `SelectiveLinkedPropertyLabels`. Persisten ramas en los sitios de abajo | `SelectiveDraftEditor.cs:155-157`; `RackCadRackDoor.cs:318`; `SelectiveEditorViewModel.cs:678-680, 2550-2551, 3007-3010`; `LinkedPropertyReconciler.cs:120-121`; `SelectiveEditorOpen.cs:152, 203`; `SelectiveEffectiveDesignResolver.cs:141-147`; `RackSelectivoCommands.cs:91` |
| DC-06 | El Lote 02 añadió censos que recorren el catálogo (etiquetas, `ValueOf`/`PutValue`, `LinkableFields`, `LinkedOptions`). Sin prueba por descriptor: la ida y vuelta y el congelado | `LinkedPropertyTablesCensusTests.cs:28-98`; `LinkedPropertyDomainTests.cs:26`; `SelectiveWriteConfirmationTests.cs:179`; `SelectiveHolguraLinkTests.cs:815-833` |

Comentarios obsoletos (`decision 12`) en `SelectiveEditorViewModel.cs:606-610, 2498-2500, 3005-3006`: clase B; U1 los corrige al tocar esas líneas.

### R2-2. Lo que el Discovery no tenía (del Lote 02)

- **Dominio como dato con solo dos formas.** `LinkedPropertyDomains.Accepts` (`LinkedPropertyDomains.cs:28-35`, MEASURED) admite `Positive` y
  `NonNegative`; lo aplican la inspección, la autoría, la sesión acreditada y `AdmitLinked`. Los textos de cada dominio están escritos a mano
  en cuatro sitios. «Entero par > 8» no cabe sin ampliar el enum y esos textos (M-06).
- **Tablas por propiedad que los campos generados de U1 deben sustituir**: `SelectiveLinkedPropertyLabels`, `ValueOf`/`PutValue`
  (`SelectiveDraftEditor.AllPosts.cs:163-180`), `LinkableFields` (`SelectiveEditorViewModel.cs:663-668`) e `Inputs` de la guarda.
- **Excepciones del peralte dentro del campo genérico**: `SelectiveLinkedFieldItem.cs:130, 138, 341`; `SelectiveDraftEditor.AllPosts.cs:208, 210, 217`.
- **Punto de extensión publicado en FOUNDATIONS** (entrada del Lote 02): hoy una propiedad nueva entra por descriptor, etiqueta,
  `ValueOf`/`PutValue`, `LinkableFields` e `Inputs`. U1 reemplaza ese punto (M-06) y reescribe la entrada antes de READY-04.
- **X-L02-1 (aceptada)**: el clásico escribe la holgura horizontal sin la guarda; por variable sí se bloquea. U1 no cambia el clásico (ADR-0052).

### R2-3. Correcciones del Coordinador verificadas en HEAD

- CD-L03-27 (a): exacta; la mención en comentario está ahora en `SelectiveLinkedProperties.cs:227` y el lector en `RackCadRackDoor.cs:574`.
- CD-L03-27 (b) y (c): exactas (`RackCadWindowViewModel.Drafts.cs:468-471`; `SelectiveEditorViewModel.cs:1858, 1862-1864`).
- CD-L03-32: exacta; las líneas `633-652` son de `SafetySelectionDocument` (clase en `:630`), no del documento raíz.

### R2-4. M-08: cláusulas congeladas que toca U1, sobre esta base

| Cláusula | Estado con el Lote 02 | Qué le pide U1 |
|---|---|---|
| I-48 R-02 (catálogo cerrado, accesores mecánicos, sin callbacks, servicios ni UI) | Se cumple; `Domain` es dato | Metadatos y clave de familia como datos (AR-L03-01) |
| CD-I74-04 (aplicabilidad solo en formado, sin framework) | Se cumple | Familia como clave de datos, sin predicado en el descriptor |
| CD-I74-05 | **Enmendada** por la V3 §11 del Lote 02: la guarda cubre `Inputs`; invariantes iguales (`SelectiveSegmentFit` dueño, anterior contra candidata, solo defectos nuevos, rechazo total) | El validador genérico absorbe la guarda sin debilitar los cuatro invariantes |
| CD-I74-08 (vincular solo tras la primera inserción) | Se cumple; la V3 §1 la reafirma | Se revierte para rack nuevo y «Duplicar» (CD-L03-23..26) |
| V5 §6.1 R0 (rack nuevo: solo literales) | Se cumple (`RackCadRackDoor.cs:390-393`; `PlanNewRack`) | Admite vínculos acreditados al insertar |
| Decisión 12 (la ventana no ofrece «=Variable») | Superada para las tres propiedades | Superada para el resto de U1 |

### R2-5. Primer consumidor de U1: medición en HEAD (MEASURED)

| Parámetro | Campo | Dominio | Centinela |
|---|---|---|---|
| `TopeSaque` | `SafetySelectionDocument:640` | `> 0` | vacío o `<= 0` → 3.0, al leer (`SafetySelectionDocuments.cs:71`) y al dibujar (`SelectiveTopePlacement.cs:30-31`) |
| `DesviadorLongitud` | `:644` | entero par `> 8` con tolerancia `1e-6` (`SelectiveDesviadorPlan.cs:123-132`) | al leer, vacío o `<= 0` → 18; al dibujar, **cualquier** valor que no cumpla → 18, sin aviso (`:325-326`) |
| `DesviadorPrimerNivelAltura` | `:645` | igual | igual |

- **El dominio vinculado del desviador excluye todo lo que el plano sustituiría**, no solo `<= 0`; si no, 10.5 se vincularía y se dibujaría 18
  sin decirlo.
- **La presencia del campo no indica la familia.** `SafetySelectionDocument.From` (`:748-750`) escribe `TopeSaque` y los `Desviador*` en toda
  selección, también en una bota. La familia la decide el catálogo de productos por `ElementId`; gana la primera selección guardada
  (`SelectiveSafetyFamilies.cs:37-61`).
- El formato del documento y `IsValidEvenAbove8` también los usan Dinámico y Push Back (`PushBackDiverterPlan.cs:258-261`). U1 solo añade lectores
  y dominio para el Selectivo: no cambia el predicado ni el DTO compartidos (M-05 acotado).

### R2-6. EXP-01: contradicciones nuevas

| # | Contradicción | Clase | Propuesta de la sesión |
|---|---|---|---|
| C-R2-1 | CD-L03-37 pide el aviso de alturas también por variable. La V3 §§4.6 y 8 del Lote 02 deja fuera de ámbito un rack con solo la holgura vertical, y lo fija `RegistryCommitAccreditationTests.cs:508` | **A, abierta: decide el Architect** | El aviso es una observación que no bloquea. El validador lo calcula en la vista previa del lote y de la ventana, desde el efectivo anterior y el candidato del plan, y no entra en el ámbito ni en el disparo de `RegistryCommit`. Así la V3 §8 queda intacta |
| C-R2-2 | AR-L03-01 exige un lector que devuelva «ausente» cuando la familia no está. Los accesores del descriptor son `Func<SelectivePalletDesignDocument, double>` (`SelectiveLinkedProperties.cs:61-64`) y seis consumidores recorren el catálogo suponiendo que toda propiedad aplica (`SelectiveEditorOpen.cs:213`, `SelectiveOpeningObservation.cs:60`, `RackCadRackDoor.cs:337`, `RegistryCommit.cs:500`, `SelectiveDraftEditor.cs:910`, `SelectiveReconciledSystem.cs:71`) | **A, abierta: decide el Architect** | El descriptor lleva una clave de familia (dato). Un lector de Application recibe el diseño y el catálogo de productos, busca la selección de esa familia con `SelectiveSafetyFamilies` y devuelve valor o «ausente»; el descriptor sigue sin callbacks ni servicios. Los seis consumidores pasan por el lector |
| C-R2-3 | R1-8 y AR-L03-02 citan CD-I74-05 como «guarda acotada al peralte»; la cláusula vigente es la V3 §11 del Lote 02 | B: cita | Corregir la cita en la Proposal V1 |
| C-R2-4 | FOUNDATIONS dice que I-74 y el Lote 02 están pendientes de integración | B (AR-L03-04) | Se corrige antes de READY-04 |

Ninguna otra conclusión de R1 ni de las decisiones §10 queda contradicha por lo medido.

### R2-7. Estado

DC-01..06 repetidos sobre la base apilada. Quedan abiertas dos contradicciones clase A (C-R2-1 y C-R2-2), que se llevan al Architect en una
consulta acotada, y la revisión del Coordinador de esta revisión y de las decisiones §11. Sin ellas el Discovery no cierra.

## Revisión 3 (addendum de cierre, CD-L03-41 y CD-L03-48) (2026-12-11)

Base: HEAD `f2cb60f1`. MEASURED: `git diff fb59d858 f2cb60f1 -- src tests` vacío. `origin/main` = `50bac487`. Todo lo de esta revisión es
MEASURED en HEAD por la sesión, salvo lo marcado. Rutas abreviadas: `A/` = `src/RackCad.Application/`, `U/` = `src/RackCad.UI/`,
`P/` = `src/RackCad.Plugin/`, `T/` = `tests/`. Donde contradice a lo de arriba, lo sustituye.

### R3-1. Inserción con vínculos y cláusulas que faltaban (CD-L03-41 (a) y (b))

**Recorrido de un rack nuevo de la ventana.**

| Paso | Dónde | Qué pasa con un vínculo |
|---|---|---|
| Decisión | `SelectiveDoorInsertion.PlanNewRack` (`A/VentanaRackCad/SelectiveDoorInsertion.cs:117-137`) | rechaza todo estado final no literal (`:126-130`, `LinkedNewRackText` `:104-106`) |
| Petición | `SelectiveDraftOutcome.NewRackRequest` (`U/Systems/Selective/ISelectiveEditOutcome.cs:54-61`) → `SelectiveInsertionRequest` (`U/Editor/RackInsertionRequest.cs:263`) | solo lleva el diseño de dominio: no hay sitio para un vínculo |
| Nombre | `RackNewRackName.Resolve` dentro de `DispatchInsertion` (`P/RackMenuCommands.cs:210-222`) | el nombre definitivo se conoce aquí, después del plan (I-60) |
| Documento | `RackViewBatchProducts.SelectiveNew` (`P/Views/RackViewBatchProducts.cs:28-48`) con `From(design, rackId, rackName)` | el mapa de vínculos no existe; un solo JSON para todas las vistas |
| Colocación | `RackViewBatchDriver.Place` (`P/Views/RackViewBatchDriver.cs:50-54`) | cada vista, con su propia transacción |
| Registro | se lee **después** de colocar (`P/VentanaRackCad/RackCadRackDoorCommands.cs:566-572`) | no hay acreditación previa |
| Confirmación | `RackDoorRules.ConfirmSelectiveInsertion` (`A/VentanaRackCad/RackCadRackDoor.cs:555-564`) | exige vista colocada, autoridad única, apertura y **todos los estados literales** |

Consecuencias para U1:
- Hoy un rack nuevo con vínculos se rechaza entero. Si solo se levantara el rechazo, el dibujo perdería el vínculo y, si lo conservara, la
  confirmación devolvería `null`: insertado y sin confirmar (CD-L03-41 (a)).
- La regla nueva no puede ser «todos literales» ni «cualquier cosa»: debe comparar lo releído con lo que se envió.
- El registro tiene que leerse **antes** de colocar, para acreditar, y también después, para confirmar.
- El clásico y la biblioteca clásica usan el mismo `DispatchInsertion` (R1-2). Su camino sin documento adjunto debe quedar idéntico.
- «Duplicar»: la copia sale de `From(selectiveCopy.Design, null, null)` (`U/VentanaRackCad/RackCadWindowViewModel.Drafts.cs:463-471`).
  Los estados finales existen en la instantánea (`SelectiveDraftEditor.FinalStatesFor`, `A/VentanaRackCad/SelectiveDraftEditor.cs:1246-1264`),
  pero no se pasan. La INFERENCE de R1-2 pasa a MEASURED.

**Cláusulas congeladas que R2-4 no traía.** Se suman a la tabla de R2-4. La sustitución literal va en el M-08 de la Proposal V1.

| Cláusula | Texto vigente (resumen) | Qué le pide U1 |
|---|---|---|
| V5 §6.3 (`I-74-proposal-v5.md:294, 333`) | la primera inserción se confirma con vista colocada, autoridad única, apertura y todos los estados literales | con vínculos, los estados leídos son los enviados |
| V5 §§3, 4 y 6.2 (`:74, 109-111, 263`) | «Duplicar» nace sin vínculo y con el efectivo como literal | la copia conserva sus vínculos (CD-L03-01; ADR-0043 P24.8) |
| V5 I-13 (`:522`) | un rack no insertado no se vincula; `PlanNewRack` rechaza lo no literal | se sustituye |
| V5 I-01 (`:510`) e I-10 (`:519`) | una sola entrada nueva en el catálogo; «Duplicar» de la ventana exporta el efectivo | tres filas más; «Duplicar» conserva la fuente |
| V3 del Lote 02 §1 (`I-74-L02-proposal-v3.md:45`) | no-objetivo: guarda de alturas para la holgura vertical | hay aviso, nunca guarda (CD-L03-37) |
| V3 §1 (`:46`) | no-objetivo: vincular un rack no insertado | se sustituye |
| V3 §4.2 (`:134-140`) | rack nuevo, «Duplicar» y plantilla: campo literal con «Se vincula una vez insertado el rack.» | solo queda para la plantilla (U3) y para un registro que no se pudo leer |
| V3 §4.6 (`:198`) | la holgura vertical no dispara nada | texto de AR-L03-05 |

Las cláusulas V5 §§3, 4, 6.2, I-01, I-10 e I-13 no las nombró el Coordinador: las encontró esta sesión al preparar el M-08.

### R3-2. DC-07..DC-09 sobre la base apilada (CD-L03-41 (c))

**DC-07. Archivos calientes e intersecciones activas.**

| Unidad | Rama y punta | Archivos de `src` que cruzan con U1 | Resultado |
|---|---|---|---|
| I-74 Lote 02 | `d8d83d14` (Candidato `fb59d858`) | todos los de su diff (21) | es la base; reglas (a)-(k) de decisiones §12 |
| I-75 | `origin/feature/selectivo-mezzanine` `a2a450cd` | ver R3-3 | `conflicts_with` en el contrato |
| Largueros | `origin/architecture/workspace-persistente-rackcad-t6-lg` `e05c21cf` | ninguno que U1 necesite tocar | U1 evita `RackCadWindowViewModel.cs`, `.Utilities.cs` y `RackCadRackDoorPort.cs`. En pruebas, los conteos de órdenes: U1 no añade órdenes |
| PR abiertos y otras ramas | `gh pr list` y ramas de `origin` sin fusionar, por archivos de la allowlist de la V1 (medido por la sesión) | sin PR abiertos. `portabilidad-coordinador-principal`, `rackmirror`, `selectivo-catalogo-componentes`, `placedclone-copia-anotaciones` y `push-back-dos-de-fondo`: ningún archivo en común. `workspace-persistente-rackcad-t6-lg`: solo los archivos que la V1 nombra para evitarlos (fila anterior) | MEASURED 2026-12-11; se repite al congelar |

**DC-08. Fundaciones consumidas, en HEAD.**

| Fundación | Estado | Nota para U1 |
|---|---|---|
| Linked Properties (I-47, I-48) | integrada | su entrada dice que `PropertyValues` guarda el literal y la referencia. El literal vive en su campo tipado y el mapa guarda solo la fuente (`VariableId` o expresión). Clase B, AR-L03-04: se corrige antes de READY-04 |
| Fórmulas (I-49, ADR-0043) | integrada | sin entrada propia en FOUNDATIONS (AR-L03-04) |
| Extensión I-74 Lote 01 | integrada en `50bac487` | su entrada dice «pendiente de integración» (C-R2-4) |
| Extensión I-74 Lote 02 | **no integrada** | consumida desde su rama por orden del Owner (§11). FOUNDATIONS no puede darla por integrada (CD-L03-43 (i)) |
| Vistas e inserción (I-55, ADR-0042, ADR-0044) | integrada | U1 consume su contrato de colocación sin cambiarlo: ver C-R3-1 |
| Nombre automático (I-60) | integrada | el nombre se decide dentro del despacho: el documento con vínculos se sella ahí |
| Veredicto de salida (ADR-0054 D4) | integrada | se consume sin cambio |

**DC-09. Materialidad y arquetipo.** Sin cambio: M-01..M-08 y NEW ARCHITECTURE (CD-L03-50). Evidencia que se suma: M-02 por el documento
adjunto a la petición de inserción; M-05 por el contexto que recibe el resolutor (R3-4) y por las respuestas de las puertas, que llevan aviso.

### R3-3. EXP-07: cruce con `feature/selectivo-mezzanine` (I-75)

`git diff origin/main...a2a450cd`: 36 archivos, +2506/−71, 5 commits; 28 de `src`. La fusión de prueba con `f95da012` solo da conflicto en
`docs/ROADMAP.md` (Coordinador, ronda 3). **Que Git no choque no significa que no haya cruce**: los tres primeros puntos son de significado.

| Autoridad o archivo | Qué hace I-75 | Qué debe cubrir cada unidad |
|---|---|---|
| Cabecera tipo: `SelectiveGeometryResolver` (`:61-70, 262, 284` en su rama) | pone una copia de la receta del rack en cada poste sin cabecera propia | **U1**: la revisión de alturas lee las cabeceras **efectivas del sistema resuelto** (`SelectiveCabeceraAuthority.UsableCustomAt`), no las del documento. Una receta compartida daría un aviso por poste: se agrupa por altura |
| `SelectiveDraftEditor.SetCabeceraType` (`:73-97` en su rama) | la altura severa **rechaza** su propio gesto | no contradice a U1. Aplicar una receta a mano no es «el mismo valor» que subir una holgura, que a mano avisa. Por variable rige ADR-0032 D9 |
| `P/RackSelectivoCabeceraTypeCommands.cs` (`:49, 84` en su rama) | abre y reescribe racks con `SelectiveEditorOpen.Resolve(documento, registro)`, sin catálogo, y con `ApplySelectiveEdit` | **la que integre segunda**: pasar el contexto con catálogo. Si no, un rack con vínculo de seguridad se salta con error (falla cerrado). La guarda de fuente de U1 lo detecta al fusionar |
| `SelectivePalletDesignDocument.cs` | añade `CabeceraType`, `PostFrontExtensions`, `PostBackExtensions` y `SelectiveCellDocument.BackBeamId` | U1 no añade campos al documento. Sin cruce de formato |
| `SelectiveDraftEditor.cs` (+105), `SelectiveEditorViewModel.cs` (+65), `SelectiveEditorView.xaml` | campos nuevos del borrador y de la ventana | la que integre segunda repite DC-01..06 en lo cruzado (contrato, condición 2) |
| Poste de barandal y larguero trasero | medidas nuevas por poste y por celda | no son por rack: candidatas a U2, fuera de U1 |
| Conteo de órdenes (`T/RackCad.Tests/SelectiveEditorOpenTests.cs:662`) | 74 → 75 | U1 no añade órdenes |

### R3-4. EXP-04: de dónde sale el catálogo de productos (CD-L03-46 y CD-L03-48)

**Confirmado: 18 llamadas al resolutor efectivo en 9 archivos.** «Sin catálogo hoy» dice qué hace ese consumidor si no lo tiene.

| Consumidor | Llamadas | ¿Le llega el catálogo hoy? | Sin catálogo hoy | Lo que U1 necesita |
|---|---|---|---|---|
| Métricas, `A/ComputedParameters/RackMetricRequest.cs` | `:87` | sí, pero lo comprueba **después** de resolver (`:93`) | `CatalogUnavailable` | pasarlo al resolutor; un rack con vínculo de familia y sin catálogo da `CatalogUnavailable`, no un fallo de efectivo |
| `A/ProjectVariables/LinkedPropertyReconciler.cs` | `:215` | no | no aplica | desde la puerta (`RackCadRackDoor.cs:413`, que lo recibe opcional) y el clásico (`P/RackSelectivoCommands.cs:168, 311`, que lo cargan en `:176, 320`, **después**) |
| `A/ProjectVariables/ProjectVariableMutationPreflight.cs` | `:248, 392, 424, 504, 560, 577, 687` | no | no aplica | desde `ProjectVariableIntent.cs:159-194` (ventana clásica de variables, que hoy no carga catálogo), `SelectiveBindingIntent.cs:156-157` y `ProjectVariablesBatch.cs:391` |
| `A/ProjectVariables/ProjectVariablesBatch.cs` | `:432, 490` | no | no aplica | desde `RackCadVariablesDoor.PlanWrite` (`:94-121`), llamada por `P/VentanaRackCad/RackCadVariablesDoorCommands.cs:87` y `RackCadUpdateAllCommands.cs:261`, y desde la vista previa (`U/VentanaRackCad/VariablesPageViewModel.cs:969`) |
| `A/ProjectVariables/RegistryCommit.cs` | `:412, 421, 440` | sí, del ejecutor (`P/ProjectVariableMutationExecutor.cs:144`) | si el rack está en ámbito, rechaza con `MissingCatalogText`; si no, escribe | pasarlo al resolutor |
| `A/Systems/Selective/SelectiveEditorOpen.cs` | `:194` | no | no aplica | desde `RackCadRackDoor.cs:315, 383` y `P/RackSelectivoCommands.cs:77` |
| `A/Systems/Selective/SelectiveLibraryExport.cs` | `:69` | no | no aplica | sin llamadores de producción (INFERENCE: solo pruebas); se adapta igual |
| BOM, `P/KindHandlers/SelectiveKindHandler.cs` | `:70` | sí | lo decide el BOM | pasarlo; un rack con vínculo de familia que no resuelve aborta el total (ADR-0034 §10) |
| Proyección de vistas, `P/Views/RackProjectionKindSessions.cs` | `:279` | sí (`facts.Catalog`) | lo decide la proyección | pasarlo |

**Recorridos del catálogo de propiedades (los ocho de CD-L03-46).**

| Sitio | Qué hace con cada propiedad | Catálogo de productos hoy | Si la familia no está |
|---|---|---|---|
| `WithDesign`, `A/Persistence/SelectivePalletDesignDocument.cs:387-393` | congela el literal de las vinculadas | no | no hay campo que congelar |
| `CheckUndeclared`, `LinkedPropertyReconciler.cs:246-254` | rechaza un cambio no declarado de una vinculada | no | compararía contra nada |
| `SameEffectives`, `RegistryCommit.cs:500` | compara efectivos del candidato y del plan | sí | ausente en ambos = igual |
| `SelectiveEditorOpen.cs:213` | estados de apertura | no | hay que observar «ausente» |
| `A/Systems/Selective/SelectiveOpeningObservation.cs:60` | observación R0..R3 | no | igual |
| `RackCadRackDoor.cs:337` | opciones por propiedad | no | opciones disponibles aunque la familia no esté |
| `A/VentanaRackCad/SelectiveDraftEditor.cs:910` | carga el borrador | no | campo no disponible hasta que haya familia |
| `A/VentanaRackCad/SelectiveReconciledSystem.cs:71` | compara borrador y reconciliado | no | ausente en ambos = igual |

**Accesos directos por accesor, sin recorrer.** Ninguno recibe hoy el catálogo, salvo `RegistryCommit`.

| Sitio | Para qué | Riesgo con una familia |
|---|---|---|
| `A/Systems/Selective/SelectiveEffectiveDesignResolver.cs:184` | escribe el efectivo | escribir en una selección que no gobierna, o en ninguna |
| `LinkedPropertyReconciler.cs:312` | escribe el literal comprometido que declara el editor | escribirlo en otra selección, o perder un literal crudo que nadie tocó |
| `ProjectVariableMutationPreflight.cs:420, 574, 663` | materializa al eliminar la variable, al desvincular y al reparar | fabricar una selección; en `:663` mostrar 0 donde el dibujo usa 3 o 18 |
| `ProjectVariablesBatch.cs:450` | materializa en el lote | igual |
| `A/ProjectVariables/ProjectVariablesWorkspace.cs:575` (`LiteralOf`) | nombra el literal de un vínculo roto | mostrar 0 donde gobierna el centinela |
| `RegistryCommit.cs:488` | lee efectivos para el disparo | solo propiedades de `Inputs` |
| `RackCadRackDoor.cs:421, 439-440` | pertinencia R2/R3 | comparar contra nada |
| `SelectiveDraftEditor.AllPosts.cs:223`; `SelectiveDraftEditor.cs:1258` | admisión y estados finales del borrador | crear familia sin querer |

**Hallazgos de EXP-04:**
- `SelectiveSafetyFamilies.SelectedOfType` (`:37-61`) devuelve `null` en dos casos distintos: no hay selección de la familia, o el catálogo no
  trae ninguna variante de ese tipo. El lector debe separarlos. Sin variantes no se puede afirmar «ausente»: es catálogo indisponible.
- `SelectiveSplitFitGuard.HasCatalog` (`A/VentanaRackCad/SelectiveSplitFitGuard.cs:125-129`) no mira los elementos de seguridad. Un catálogo
  que la satisface puede no servir para el lector.
- El orden importa en el clásico y en métricas: el catálogo se carga o se comprueba después de resolver.
- El efectivo **anterior** de un rack no viaja en el plan de Variables. Se obtiene del authored del consumidor contra el registro base
  (`ProjectVariablesBatch.cs:432` ya lo resuelve en un caso). Lo necesita el aviso de alturas.
- **Costo del cambio de firmas en pruebas** (conteo de texto): unas 500 llamadas en `tests/`, entre ellas 115 a
  `ProjectVariableMutationPreflight`, 72 a `Reconcile`, 60 al constructor del resolutor y 34 a `SelectiveEditorOpen.Resolve`. Romper las firmas
  de una vez no cabe en el presupuesto. La V1 conserva las actuales y prohíbe su uso en `src/` con una guarda.

### R3-5. EXP-01: contradicciones de este addendum

**C-R3-1, clase A por la regla de duda (LIFECYCLE §4, `INITIATIVE_LIFECYCLE.md:116, 134`). ABIERTA.**
- La condición 5 de la ronda 3 pide la inserción vinculada como «escritura acreditada en **una sola transacción**», por ADR-0034 §7.
- El Freeze de I-55 coloca **cada vista con su propia transacción**, elegida por el usuario en pantalla, y prohíbe una transacción externa
  abierta: `INV-TX-1` (`I-55-proposal-v5.md:557-560`) y `RackViewBatchDriver.cs:52-53`, que lanza `TOP_TRANSACTION_OPEN`. Esc a mitad deja las
  vistas ya colocadas.
- Cumplir la condición al pie de la letra obliga a sustituir la inserción de I-55, que es una fundación de otra iniciativa y queda fuera de U1.
- **Propuesta de la sesión:** una sola **acreditación** y un solo **documento**.
  - El documento se genera en Application contra el registro releído en la misma orden, antes de la primera colocación.
  - Todas las vistas llevan ese documento, byte a byte. La inserción no escribe el registro ni ningún otro rack.
  - Cada colocación conserva la transacción de I-55. La confirmación relee vistas y registro, y exige la misma autoridad que el documento.
  - ADR-0034 §7 sigue intacto para la propagación, que es su objeto. «Insertar vista…» de un rack ya vinculado funciona hoy así:
    reconcilia una vez, genera un JSON y después coloca (`P/RackSelectivoCommands.cs:168-186`).
- **Qué falta:** el acuerdo del Coordinator y del Architect sobre esa lectura.

**C-R3-2, clase A por la misma regla. ABIERTA, con salida de una línea.**
- CD-L03-20 y la condición 11 dicen que los pines G10-Legacy no cambian.
- `T/RackCad.Tests/G10LegacyEditorCharacterizationTests.cs:99-108` lleva el trait `G10-Legacy` y fija el catálogo en exactamente tres tokens.
  Añadir tope y desviador (CD-L03-36, del Owner) lo lleva a seis: esa prueba **no puede** quedar igual.
- Hay precedente: el Lote 01 ya cambió ese mismo pin de dos a tres, con otros seis, en un commit RED propio (`3401b3b0`, «los siete pines
  cuentan tres entradas»). La garantía del clásico es otra prueba, `:114-141`, que no cambia.
- **Propuesta:** en U1 cambian los mismos siete, de tres a seis, y nada más de ellos: este y los de `LinkedPropertyFoundationTests`,
  `LinkedPropertyKernelTests`, `MultiPropertyRealProofTests`, `PalletToleranceRealProofTests` y, en UI, `SelectiveDraftEditorEquivalenceTests`.
  Todo lo demás con el trait G10-Legacy queda intacto.
- **Qué falta:** que el Coordinator confirme esa lectura de su condición 11.

**Clase B, propuesta de la sesión (la confirman Coordinator y Architect):** los hallazgos de R3-4; las cláusulas V5 §§3, 4, 6.2, I-01, I-10 e
I-13 que faltaban en R2-4, porque las cubre la misma decisión del Owner (CD-L03-01); y la ventana clásica de variables, que deberá cargar el
catálogo sin ganar función (ADR-0052).

### R3-6. Estado

- Cumplidos: CD-L03-41 (a), (b) y (c); EXP-07 y EXP-04 con sus tablas.
- CD-L03-50 cierra el Discovery «salvo que el addendum descubra otra clase A». **Ha descubierto dos.** Por tanto el Discovery **no queda
  cerrado** con esta revisión: falta el acuerdo sobre C-R3-1 (Coordinator y Architect) y la confirmación de C-R3-2 (Coordinator).
- La Proposal V1 se escribe con las dos propuestas puestas y marcadas. Si alguna no se acepta, cambia la V1; no se congela antes.
