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

## 4. G1 — superficie S y ola 1

[Mapa](I-74-L03-g1-map.md) en `aa7cab01`. Cada paquete trabajó en un worktree desacoplado sobre S, con archivos exclusivos. RED medido con las pruebas
confirmadas antes que el código. MEASURED por cada autor; la sesión leyó los diffs completos.

| Paquete | RED | GREEN | Integrado en | `src` añadidas |
|---|---|---|---|---|
| S (firmas con la conducta de hoy) | — | `595fba53` | base | 582 |
| WP-A núcleo, resolutor, BOM, tablas derivadas | `0559ea0c` | `65e916e4` | `ab9c04b5` | 521 con su parte de S |
| WP-B validador y dueños de las reglas | `13bf7b2c` | `7113dab1` | `bcf8bf85` | 277 con su parte de S |
| WP-C1 reparaciones acreditadas, y RED de toda la ruta de Variables | `9ec5a4f2` | `60c18c3e` | `f4d76b6d` | 200 con su parte de S |

**S** (`595fba53`): solución compilada, 0 errores. Core focal 704/704, UI focal 161/161. Core sin Legacy: 20.991 superadas, 403 omitidas, 0 con error, antes de dos
retoques de comentarios. Ninguna prueba editada. CI en verde.

### 4.1 RED medido

**WP-A: 62 casos de 115, en los 24 métodos que debían caer.** Todos por aserción.

| Método | Caen | Por qué |
|---|---|---|
| `RESOLVER_…VARIABLE`, `RESOLVER_…FORMULA`, `IDA_Y_VUELTA…`, `EL_BOM_…` | 2 de 5 cada uno | las filas sintéticas no resuelven |
| `CONGELAR_…` | 2 de 5 | guarda el efectivo |
| `UN_VALOR_FUERA_DEL_DOMINIO_…` | 5 de 5 | producción: el detalle no dice el dominio; sintéticas: propiedad desconocida |
| `LOS_CUATRO_DESTINOS` | 7 de 7 | siempre presente, índice 0 |
| `EL_CRUDO_ADMITIDO_…` | 5 de 5 | 10.5 se admite; los otros cuatro no congelan el crudo |
| `CON_DOS_…_UN_LITERAL_…`, `DOCUMENTO_Y_DISENO_…` | 1, 3 | lee la selección 0 |
| `CON_DOS_…_UN_VINCULO_…` | 2 de 2 | propiedad desconocida |
| `ESCRIBIR_SIN_DESTINO_…` | 3 de 3 | escribe y devuelve `true` |
| los cinco C de `BindingInspectionTargetTests` | 4, 1, 4, 1, 3 | propiedad desconocida |
| `ENTERO_PAR_MAYOR_DE_8` | 5 de 14 | admite 8, 9, 10.5 y 10±2e-6 |
| `UN_DOMINIO_DESCONOCIDO_…`, `EL_MISMO_DOMINIO_…`, `UN_SOLO_TEXTO_…` | 1, 3 de 4, 1 | se juzga «mayor que cero» |
| los tres censos de tablas | 1 cada uno | filas sin metadatos |

**WP-B: 17 casos de 11 métodos.** Todos por aserción. El mensaje de `13bf7b2c` dice 10 métodos: es un error, corregido en `7113dab1`.

| Método | Caen |
|---|---|
| `UN_MEDIO_FRENTE_…`, `SIN_ANTERIOR_…`, `EL_AVISO_…`, `OfSystem_…`, `DescribeChanged_…`, `EmptyCells_…` | 1 cada uno |
| `UN_JUZGADO_…` · `LAS_ALTURAS_…` · `EL_CLARO_…` · `LAS_PARRILLAS_…` | 2 de 3 · 4 de 7 · 2 de 5 · 1 de 3 (el resto son controles) |
| `ElClaroMasCorto…` | 2 de 2 |

La caracterización de UI (2/2) se vio verde **antes** de mover ningún texto. **Cambio después del RED:** el caso «otro poste» de `EL_CLARO_…` comparaba en el sentido
que no vigilaba la regla; se le dio la vuelta en `7113dab1`. Es un caso de control.

**WP-C: 46 casos en Core y 3 en UI**, para C1 y C2 juntos.

| Grupo | Caen |
|---|---|
| reparaciones: `ASourceChanged…`, `ACauseThatChanged…`, `AnotherBrokenLink…` | 2 cada uno: escribe |
| `ARepairWithoutItsConfirmedSet…`, `TheBatchKeeps…`, `TheDecisionKeeps…` | 1 cada uno |
| `TwoSourcesAreTheSame…` | 4 de 5: solo mira la causa |
| `TheCommitChecksTheCause…` | 2 de 2 |
| **CD-L03-74 a y b** | 1 y 1: ninguna observación |
| aserción de `RegistryCommitAccreditationTests.cs:673` | 1 |
| avisos, batería de Variables y guardas G-1 a G-5 | 14, 9 y 5 |
| UI | 3: no avisa, no manda las reparaciones, escribe |

### 4.2 Cierre de cada paquete

| Paquete | Focal Core | Focal UI | Core sin Legacy |
|---|---|---|---|
| WP-A (`65e916e4`) | 421, 0 con error, justo antes del commit y con el mismo código | 102, 0 con error | 21.087 superadas, 403 omitidas, 0 con error |
| WP-B (`7113dab1`) | 70, 0 con error | 35, 0 con error | 21.019 superadas, 403 omitidas, 0 con error |
| WP-C1 (`60c18c3e`) | 592 superadas, 21 en rojo de la ola 2 | 53 superadas, 1 en rojo de la ola 2 | 21.050 superadas, 403 omitidas, 28 en rojo de la ola 2 |

**En rojo a propósito hasta la ola 2** (28 en Core y 1 en UI): batería de Variables, 9; guardas, 5; avisos, 14; y `TheWrittenPageNamesTheCabecera…`. El filtro focal de
§5.2 del mapa no recogía 7 de los 9 de la batería: se le añade `LinkedPropertyContract`.

### 4.3 Lo que decidieron los paquetes y el mapa no fijaba

- **Destino:** con dos piezas de la familia y además una desconocida, gana el texto de «dos». Un campo congelado vacío se escribe como su respaldo.
- **Claro:** «falta más» se compara en su dueño, con la tolerancia de 1e-6 que ya usaba.
- **Validador:** los bloqueos van antes que los avisos; una propiedad juzgada sin fila o sin valor bloquea. Quien trae un anterior comprueba antes `HasCatalog`.
- **`RegistryCommit`:** un solo camino. La rama `Replace` ya no repite la acreditación.
- **Comparación de reparaciones:** en el `PlanWrite` de cuatro argumentos; cubre las dos formas.

### 4.4 Para G2 y G3

- `WithDesign` sin contexto no congela filas de familia y no avisa: G2 pasa el contexto antes de que G3 añada esas filas.
- `SelectiveLinkedValues.Value` sobre un diseño devuelve el respaldo cuando el valor guardado está fuera de dominio. El validador no puede ver ese valor en una fila de
  familia. Se resuelve antes de G3.

### 4.5 Ola 2 y cierre (2026-12-12)

WP-C2 `122c279d`, integrado en `87a852c8`. Pone en verde los 27 de Core y el de UI que quedaban. Después del RED solo cambió `SelectiveLinkedSourceGuardTests.cs`
(+5), por CD-L03-79.

| Qué | SHA | Resultado |
|---|---|---|
| Core Full, con Legacy | `87a852c8` | 21.237 superadas, 403 omitidas, 0 con error |
| UI Full | `87a852c8` | 3.729 superadas, 48 omitidas, 0 con error |
| CI | `87a852c8` | **FAIL** en «Verify AutoCAD compile references»: CS8602 en una prueba, `RackCadVariablesPageTests.cs:531`. Los trabajos de pruebas, en verde |
| CI | `5bc8e076` | FAIL; es la ola 1, con las pruebas de la ola 2 en rojo a propósito |
| Core Full, con Legacy | `2aefb463` (quita la advertencia) | 21.237 superadas, 403 omitidas, 0 con error |
| UI Full | `2aefb463` | 3.729 superadas, 48 omitidas, 0 con error |
| CI | `2aefb463` | PASS, 4 de 4 trabajos |
| Focales de CD-L03-82 | `778fa6ed` | Core 733 y UI 65 superadas, 0 con error; Release sin advertencias `CS`, `MSB`, `NU` ni `NETSDK` |
| CI | `778fa6ed` | PASS, 4 de 4 trabajos |

Árbol limpio antes y después de las suites. Build Debug de la solución: 0 errores.

**Tamaño**, contra `aa7cab01`: `src` **+1.184 / −303** al llegar a GREEN, dentro de 1.250. Con CD-L03-82, que se cuenta aparte (+22 / −17), +1.189 / −303. Pruebas,
+2.890 / −18, dentro de 7.125.

**Lección:** el build Debug local no mira las advertencias que rechaza el CI. Desde aquí cada paquete compila también en Release.

### 4.6 Sabotajes (WP-X)

Uno a uno sobre `87a852c8`, con las focales de Core y, donde toca, las de la página; ninguno confirmado; árbol limpio al final. **12 de 12 detectados.**

| | Qué se rompe | Qué cae |
|---|---|---|
| S-1 | el mensaje escrito no añade los avisos | UI `TheWrittenPageNamesTheCabecera…` |
| S-2 | el validador no compara con el anterior | 6 métodos, 12 casos: alturas, claro, parrillas y avisos |
| S-3 | avisos aunque no se escribiera | `ARefusedWriteCarriesNoNotice` |
| S-4 | `PlanWrite` no compara las reparaciones | 4 métodos de acreditación y UI `ARepairWhoseSourceChanged…` |
| S-5 | `IsSameDecision` no mira la fuente | `ASourceChangedToAnotherBrokenOne…` y otros 2 |
| S-6 | con `Replace` no se comprueban las causas | `TheCommitChecksTheCauseAlsoWhenTheRegisterIsReplaced` |
| S-7 | el lote copia las «After» de cada reparación | los dos de CD-L03-74 y `TwoRepairedRacks…` |
| S-8 | el localizador acepta la primera de dos | 5 métodos de destinos |
| S-9 | el validador declara una constante numérica | su guarda de fuente |
| S-10 | el BOM vuelve a la forma sin contexto | G-3 y la guarda del BOM |
| S-11 | la página no manda las reparaciones confirmadas | UI `TheRepairThatWasConfirmed…` |
| S-12 | `ClearTolerance` a 0 (CD-L03-81) | el caso «otro poste con la misma falta» |

S-6 se adaptó: `RegistryCommit` tiene un solo camino, así que el sabotaje salta las causas cuando hay `Replace`.

### 4.7 CD-L03-82

RED `de3012f5`: 2 casos, los dos con `StructuralSeparatorException`. Corrección `778fa6ed`. El nombre del poste se pide solo con un claro corto; si medir un rack falla,
su aviso es el de «no se pudo comprobar», los demás racks conservan el suyo y la escritura sigue. Sabotajes: sin el `try` cae «a short clear»; con las filas siempre
construidas cae «no desviador». La firma `DeflectorPosts` de §3.4 del mapa pasa a `DeflectorPost`, una función.

**No verificado en G1:** nada en AutoCAD; es obligación del smoke técnico y de la Owner Validation.
