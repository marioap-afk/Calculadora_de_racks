# I-74-L03 — Evidencia de la unidad (Lote 03, cimientos del sistema paramétrico)

Unit / Initiative / Workflow: `I-74-L03` (Lote 03) / I-74 / V2. Claim-Id `2429adaf-b41d-4400-a6b0-db5b80884eb9`.
Reclamo `8df31cf3`, base `origin/main` `50bac487665e1ab00b82ea2f6fcbe1f0984ef03f` (merge de I-74 Lote 01).

Cada afirmación se etiqueta `MEASURED`, `RECONSTRUCTED`, `INFERENCE` o `UNKNOWN` (LIFECYCLE §4).

## 1. Reclamo y clasificación

- MEASURED: `git fetch` el 2026-12-11 (UTC); `origin/main` = `50bac487`.
- MEASURED: antes del reclamo no había rama remota con `l03`, `cimiento` ni `parametric`; la única rama `ampliacion-sistema-parametrico` viva
  era la del Lote 02.
- MEASURED: el push del reclamo fue aceptado sin force (`[new branch]`).
- MEASURED: `8a021fb6` (`WORKFLOW_V2_EFFECTIVE_SHA` de `integration/I-56`) es ancestro de la base.
- **Clasificación T4**: reclamo posterior a la activación, base que contiene el SHA efectivo, sin pausa. Unidad V2.

## 2. Ramas activas e intersecciones observadas en el reclamo (preliminar, no es DC-07)

MEASURED con el Git local (`git diff --name-only $(git merge-base origin/main origin/<rama>) origin/<rama>`). Filtro: `ProjectVariables/`,
`VentanaRackCad/`, `Systems/Selective/`, `LinkedProperty`, `RackDesignValidation`, `RackCadRackDoor`, `RegistryCommit`, `BindingInspection`,
`SelectivePalletDesign`, `RackSelectivoCommands`, `Persistence/Selective`.

| Rama | Unidad | Tip | Commits sobre `main` | Archivos en el filtro | Total |
|---|---|---|---|---|---|
| `architecture/ampliacion-sistema-parametrico-l02` | I-74-L02 (READY FOR OWNER VALIDATION) | `d8d83d14` | 64 | 28 | 115 |
| `architecture/workspace-persistente-rackcad-t6-lg` | Largueros (I-64 T6) | `e05c21cf` | 1 | 15 | 31 |
| `feature/selectivo-catalogo-componentes` | I-69 (fuera de la cuenta por orden del Owner) | `b8ee58fa` | 1 | 0 | 1 |
| `architecture/portabilidad-coordinador-principal` | I-62 | `a08afecc` | 267 | 0 | 3422 |
| `feature/rackmirror-espejo-semantico` | I-52 | `fb6b5648` | 161 | 0 | 626 |
| `fix/placedclone-copia-anotaciones` | I-66 | `5d52e5d8` | 16 | 0 | 37 |
| `fix/push-back-dos-de-fondo` | arreglo de Push Back | `a3fd6fe1` | 2 | 0 | 17 |

El Lote 02 y Largueros tocan el área. El Lote 02 es la base funcional de este lote (contrato §1). Si el lote necesitara archivos de Largueros,
se presenta la intersección antes de modificar, como en los Lotes 01 y 02 (CD-I74-10).

## 3. Diagnóstico previo (base del Discovery delta)

Lectura del código de producto del Candidato del Lote 02 (`fb59d858`; el worktree `D:/i74-l02` en `d8d83d14` tiene el mismo `src`), hecha el
2026-12-10 antes del reclamo por tres lecturas independientes de solo lectura, con archivo y línea. La sesión comprobó a mano tres de sus
afirmaciones (marcadas MEASURED); el resto queda como RECONSTRUCTED hasta que el Discovery delta lo verifique en la base con DC-01..DC-09.

### 3.1. Costo de los dos lotes anteriores

MEASURED con `git diff --shortstat`:

| Lote | Producto (`src`) | Pruebas (`tests`) | Documentos (`docs`) |
|---|---|---|---|
| 01, peralte del poste (`50bac487^1..50bac487`) | 34 archivos, +2485 / −214 | 52 archivos, +8540 / −75 | 26 archivos, +5933 |
| 02, las dos holguras (`50bac487..fb59d858`; docs hasta `d8d83d14`) | 21 archivos, +852 / −200 | 29 archivos, +4889 / −36 | 65 archivos, +6793 / −9 |

Los archivos de prueba más grandes del Lote 02 llevan el nombre de la propiedad: `SelectiveHolguraLinkTests.cs` (+835),
`SelectiveLinkedHolguraDraftTests.cs` (+620), `SelectiveHolguraLinkWindowTests.cs` (+552), `SelectiveClassicLinkedHolguraTests.cs` (+484).

### 3.2. Inventario de parámetros del Selectivo (RECONSTRUCTED)

94 parámetros autorados en `SelectivePalletDesignDocument` y sus tipos anidados (`src/RackCad.Application/Persistence/
SelectivePalletDesignDocument.cs`, `SafetySelectionDocuments.cs`, `RackFrameProjectDocument.cs`), sin contar infraestructura, campos legacy de
solo lectura ni valores derivados.

| Clase | Cantidad |
|---|---|
| Longitudes | 27 |
| Conteos | 14 |
| Elecciones (catálogo o lista) | 33 |
| Sí/no | 15 |
| Texto | 5 |

| Lugar | Cantidad (numéricos) |
|---|---|
| Rack | 16 (5) |
| Seguridad del rack | 17 (6) |
| Fondo o separación entre fondos | 4 (4) |
| Fondo × frente | 5 (4) |
| Tramo de medio frente | 2 (1) |
| Celda | 7 (5) |
| Poste | 3 (1) |
| Poste × nivel, frente × nivel, poste intermedio | 4 (0) |
| Cabecera | 13 (10) |
| Lado de cabecera (×2) | 10 (2) |
| Horizontal de cabecera | 7 (3) |
| Panel de cabecera | 6 (0) |

Vinculables hoy: 3 (`selective.postPeralte`, `selective.palletTolerance`, `selective.verticalClearance`), las tres por rack. Notas para el
diseño: el fondo 0 y los demás fondos se guardan en campos distintos y un fondo sin frentes propios hereda los del fondo 0; varias longitudes
son opcionales («vacío = automático»), que un vínculo debe poder expresar.

### 3.3. Qué es genérico y qué es por propiedad (RECONSTRUCTED salvo lo marcado)

- **Genérico.** El resolutor efectivo, la observación de apertura, el reconciliador salvo dos reglas, el preflight y el plan de variables,
  `RegistryCommit.Prepare`, las opciones por propiedad y el ejecutor recorren el catálogo de descriptores
  (`SelectiveLinkedProperties.cs:207-246`) sin nombrar propiedades.
- **Por propiedad.** Una cuarta propiedad escalar por rack toca unos cinco archivos: identificador (`ProjectPropertyIds`), descriptor, nombre
  (`SelectiveLinkedPropertyLabels`), las dos ramas del borrador y su campo en la ventana (`SelectiveEditorViewModel.LinkableFields`). Más, si
  aplica, reglas especiales (`SelectiveFormedOnlyBinding`, `SelectiveSplitFitGuard.InputEntries`, `LinkedPropertyReconciler.BoxValueProperties`).
- MEASURED: `SelectiveDraftEditor.ValueOf`/`PutValue` (`SelectiveDraftEditor.AllPosts.cs:163-178`) ramifican por las tres propiedades y lanzan
  para cualquier otra: duplican los accesores del descriptor.
- **Un vínculo es de todo el rack.** `PropertyValues` es un mapa de texto libre en el documento del rack: guardar una clave con lugar no cambia
  el formato, pero el resolutor busca la clave exacta y rechazaría una desconocida (`UnknownPropertyId`). Falta un descriptor con lugar.

### 3.4. Validación (RECONSTRUCTED salvo lo marcado)

- MEASURED: la guarda de medios frentes ya compara antes contra después y descarta los defectos previos
  (`SelectiveSplitFitGuard.Broken`, `SelectiveSplitFitGuard.cs:165-175`). Su lista `InputEntries` sirve para redactar el rechazo, decidir
  cuándo correr y qué racks entran en el alcance de la propagación.
- El borrador ya tiene una versión sin lista de propiedades (`GuardSplits`/`KeepTheSplits`, `SelectiveDraftEditor.Splits.cs:46-91`).
- No hay un validador único: cada regla devuelve su primer mensaje (`SelectiveStructuralBeams.BlockReason`,
  `SelectiveCabeceraAuthority.SeparatorBlockReason`), la revisión de alturas de cabecera solo corre al editar una cabecera, y el resolutor
  geométrico corrige en silencio algunos datos inválidos (separación mínima de un troquel, overrides `<= 0` ignorados, medio frente que no cabe
  dibujado entero).
- Hay dos puntos de paso para escribir el dibujo (`RackDoorRules.PlanSelectiveApply` y `RegistryCommit.AccreditRacksInScope`), los dos con el
  diseño de antes, el de después y el catálogo; el borrador es un tercero.
- INFERENCE: una holgura vertical que sube por variable puede dejar el nivel superior por encima de una cabecera personalizada de alto fijo o de
  una altura manual de frente, y ninguna ruta de propagación lo comprueba (fuera del Lote 02 por D-L02-05). Un validador genérico lo detectaría
  si la revisión de alturas corre sobre todo el rack.

### 3.5. Rack nuevo, copia y plantilla (RECONSTRUCTED salvo lo marcado)

- MEASURED: `SelectiveDoorInsertion.PlanNewRack` rechaza todo estado final que no sea literal (`SelectiveDoorInsertion.cs:126-130`).
- El editor de un rack nuevo no recibe opciones de vínculo, así que no crea campos vinculables; tras insertarlo los campos no cambian de tipo.
  «Duplicar» y las semillas de biblioteca pasan por el diseño de dominio y pierden los vínculos; las plantillas se exportan solo con literales.
- La petición de inserción lleva solo el diseño; el documento autorado se construye en el Plugin desde él. Vincular desde el borrador exige que
  la petición lleve los estados finales y que el Plugin reconcilie, compruebe y escriba al insertar.

### 3.6. Otros sistemas (RECONSTRUCTED)

Dinámico, Push Back, Cama y Cantilever no tienen vínculos (`PropertyValues`, `LinkedProperty`, `PropertyId` no aparecen en sus archivos), la
proyección de variables solo lee Selectivos y el descriptor está tipado sobre `SelectivePalletDesignDocument`/`SelectivePalletDesign`.
`SystemDescriptor` solo cubre persistencia, nombre de biblioteca y validación.
