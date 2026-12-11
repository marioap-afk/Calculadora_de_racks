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
