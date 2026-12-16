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

## 5. G2 — borrador, inserción y copia (2026-12-12)

[Mapa](I-74-L03-g2-map.md) en `b8fc7da7`; [A-2](../../initiatives/I-74-L03-A-2.md) acordada en `4afa7f2c`. Base del conteo: `274618d1`. Cada paquete trabajó en un
worktree desacoplado, con archivos exclusivos y sus pruebas confirmadas en rojo antes que el código. MEASURED por cada autor; la sesión leyó los diffs completos.

| Paquete | RED | GREEN | Integrado en | `src` añadidas | Pruebas añadidas |
|---|---|---|---|---|---|
| A-1, comparación de fórmulas | `8728b8fe` | `0671a06e` | rama | 6 | 154 |
| S, firmas con la conducta de hoy | — | `082a2e1f` | `df9a9554` | 183 | 0 |
| WP-R, revisión | `6c7eb002` | `7e0d8a64` | `9d12f51b` | 35 | 60 |
| WP-A, puerta y núcleo | `532e0135`, `8ed9b360`, `ec448c5f`, `80cc5116` | `ac81bb00`, `6181259f`, `c07f5cda` | `e1f8cdd5` | 242 | 928 |
| WP-B, borrador y campos | `8a13428f`, `ae86c601` | `65866819`, `83450648` | `0215f79a` | 172 | 602 |
| WP-C, ventana | `bf9796d8`, `ee5b2c63`, `ff84a5ec` | `3f1114a7`, `a1a60e6a` | `275e7898` | 238 | 923 |
| WP-D, Plugin y unión | `b0e9198b`, `0692bdb2` | `12946fa7`, `620e8bdd` | `b5ef9d9d` | 50 | 909 |
| Octavo pin (§5.4) | `2bdd677d` | `6721b1da` | `4d030d38` | 2 | 2 |

**Tamaño** contra `274618d1`: `src` **+863 / −357** en 46 archivos, tope 1.000; pruebas **+3.571 / −78** en 26, tope 5.750. Control de la ola 1: 816, límite 920. La
columna suma más que el total porque unos paquetes reescriben líneas de otros.

### 5.1 RED medido

Todos por aserción. El detalle, método a método, está en el mensaje de cada commit RED.

| Paquete | Caen | En verde a propósito |
|---|---|---|
| A-1 | 5 de 8 casos | controles de la misma fórmula |
| WP-R | 5 de 28 | lo de G1 |
| WP-A | copia 17 de 17; rutas 10 de 18; rack nuevo, respuesta y avisos 40 de 169 | `SIN_ENTRADAS_DE_FAMILIA_…` (8) y `ANewRackWithoutLinksKeepsThePathOfToday` |
| WP-B | borrador 7 de 11; campos 15 de 18 | los cuatro controles del mapa |
| WP-C | 43; más 1 de la colocación con valor anterior y 1 de «Descartar» tras reabrir | tres controles |
| WP-D | 18 de Core (cuatro guardas, ocho pines y seis filas de la batería) y 9 de UI | los controles por fila |

### 5.2 Cierre

| Qué | SHA | Resultado |
|---|---|---|
| UI Full | `275e7898` (ola 1) | 3.793 superadas, 48 omitidas, 0 con error |
| CI | `275e7898` | **FAIL** a propósito: G-2 y G-3, que cierra WP-D |
| Core Full, con Legacy | `b5ef9d9d` | 21.344 superadas, **1 con error**: el octavo pin, §5.4 |
| CI | `b5ef9d9d` | **FAIL** por la misma prueba |
| Core Full, con Legacy | `4d030d38` | **21.345 superadas, 403 omitidas, 0 con error** |
| UI Full | `4d030d38` | **3.808 superadas, 48 omitidas, 0 con error** |
| CI | `4d030d38` | **PASS**, corrida 48962927984 |

La UI Full de `b5ef9d9d` se detuvo al conocerse el fallo: no hay resultado suyo. Árbol limpio antes y después de las suites. Build Debug: 0 errores. Build Release de la
solución: sin advertencias `CS`, `MSB`, `NU` ni `NETSDK`.

### 5.3 Sabotajes (WP-X)

Uno a uno sobre `4d030d38` los que tocan la ventana, y sobre `b5ef9d9d` los que solo tocan el núcleo o el Plugin; entre los dos SHA solo cambia la expresión de la respuesta de
`RACKSELECTIVONUEVO`. Focales de §5.2 del mapa; ninguno confirmado; árbol limpio al final.

**Los 22 detectados**, en 25 ediciones. Sin ninguno: 751 superadas en Core y 193 en UI. Entre paréntesis, los casos.

| | Qué se rompe | Qué cae |
|---|---|---|
| S-01 | el conversor de A-1 | `TwoFormulasOfTheSameShape…` (3), `AViewWithAnotherFormula…` (2), `TwoSisters…` |
| S-02 | `PlanNewRack` no compara la instancia de productos | `TheSameEffectivesWithOtherProducts…`; UI `ARefusedInsertionKeepsTheDraft…` |
| S-03 | la confirmación no compara con el sello | `ALiteralAnotherVariable…`, **1 de 4 casos**: ver abajo |
| S-04 | la confirmación no compara la observación | `ALinkAccreditedInThree…`; UI `AValueThatMoved…` |
| S-05 | la orden no pasa el sello | G-7 y el pin del adaptador |
| S-06 | `PlanCopy` sin guarda | `AHalfFrontThatStopsFitting…`, `TheOriginalIsMeasured…`, `ACopyWithoutLinks…` (2); UI `AHalfFrontThatStopsFittingIsNotDuplicated`, `ARefusalLeavesTheDraft…` |
| S-07 | la guarda usa el catálogo nuevo en los dos lados | `TheOriginalIsMeasuredWithItsProducts…`, `ACopyWithoutLinks…` (2) |
| S-08 | el documento se recrea sin portador | `TheSealedDocumentKeeps…`, `TheCopyKeepsUnknownData…`, `ACopyWithoutLinks…` (2); UI `UnknownDataSurvives…` |
| S-09 | la foto se toma al llegar | UI `TheCopyIsTheDraftAtTheClick` (3) y `AHalfFront…` |
| S-10a | la oferta no mira `RegistryWritten` | UI `OnlyAWrittenRegisterOffersIt`, «solo propiedades» |
| S-10b | `ChangesRegistry` siempre verdadero | `TheAnswerSaysIfTheRegisterWasWritten` (2) |
| S-11 | reabrir no vuelve a mirar al llegar | UI `PendingWorkStopsIt` (4) |
| S-12 | `Contained` no captura | `MEDIR_QUE_LANZA…`, `AMeasureThatThrows…`, `TheNoticesOfACopy…` |
| S-13 | `RegistryCommit` vuelve a pedir `Of` | `EL_COMMIT_SOLO_PIDE_LOS_BLOQUEOS`, `UN_AVISO_SE_MIDE_SIEMPRE_CONTENIDO` |
| S-14 | el borrador no dice las alturas | UI `AHandChangeThatMovesHeights…` (4), `UpdateInsertViewAndNew…` |
| S-15a | la orden de «Actualizar todo» sin avisos | G-5 |
| S-15b | `WarningOf` no dice nada | `TheNoticesBecomeTheWarning…`; UI `TheNoticesOfVariablesAreInItsSummary` |
| S-16a | la ventana ignora `LinkedContextOf` | UI `ASyntheticRackRow…` |
| S-16b | a los controles «sin la fila» se les da la fila | `SIN_LA_FILA_LA_PUERTA…` (2); UI `WithoutTheRow…` |
| S-17 | una ruta vuelve a la forma sin contexto | G-3 |
| S-18 | la ventana carga los productos de otro proveedor | G-6 |
| S-19 | replanificar conserva el aviso anterior | UI `ADiscardedPlan…`; 9 métodos de avisos de Core |
| S-20 | la cabecera a mano y la respuesta de rack nuevo añaden el aviso | UI `WritingACabecera…`, `UpdateInsertViewAndNew…`, `TheAnswerToADraft…`; `AnswerForNewRack_…` (3) |
| S-21 | `OffersReopen` siempre verdadero | UI, 9 métodos (13 casos), entre ellos los dos previstos |
| S-22 | `AsksBeforeWrite` siempre falso | UI `TheDraftAsksBeforeWritingOver…` |

**S-03 cae menos de lo previsto.** El mapa esperaba los cuatro casos de `ALiteralAnotherVariable…` y `TwoSisters…`. Con la observación todavía puesta, un literal distinto, otra
variable u otra fórmula cambian también lo observado y siguen sin confirmar: las dos comparaciones se cubren entre sí. El caso que cae es el que solo el sello puede ver.
`TwoSisters…` cae con S-01.

### 5.4 El octavo pin

WP-D envolvió en `WithMovedValue` la respuesta de `RACKSELECTIVONUEVO`, y con eso dejó de empezar por las propiedades de su petición:
`NewRackPropertiesTests.EveryNuevoCommandWritesTheTab…`, un pin de otra iniciativa (I-64 T6) que ningún paquete tenía en sus focales. CD-L03-88 admite siete pines y pide consultar
el octavo. **No se cambió el pin:** se devolvió a su texto el de `SelectiveDoorInsertionTests` que WP-D había movido, y `WithMovedValue` se aplica después, sobre la respuesta
ya escrita. Los dos, en rojo por aserción antes; en verde después. La conducta es la misma.

**Lección:** las focales de un paquete que toca el Plugin deben incluir toda prueba que lea sus archivos, no solo las de su unidad.

### 5.5 Costo de leer las variables (R-6, parte pura)

MEASURED en Release con una prueba desechada, sobre `b5ef9d9d`: 20 muestras tras 5 de calentamiento, catálogo de las pruebas, dos vínculos de rack.

| Rack | Documento | Abrir o pedir variables (`AnswerForSelectiveOpen`) | Planificar la copia (`PlanCopy`) |
|---|---|---|---|
| 2 frentes, 1 fondo | 1 KB | 1,0 ms (máx. 4,1) | 2,2 ms (máx. 3,6) |
| 30 frentes, 2 fondos | 30 KB | 3,8 ms (máx. 10,0) | 9,5 ms (máx. 13,0) |

El cálculo no justifica otra estrategia. La espera real, con AutoCAD atendiendo la petición, se mide en el smoke técnico.

### 5.6 Para el smoke técnico y G3

- D-38: que la ventana y las órdenes reciben la **misma instancia** de productos en el AutoCAD real. La guarda G-6 lo vigila en el código, no en ejecución.
- `SayChange` en `.AllPosts`, `.Safety` y `.Seg` es solo defensivo: 448 gestos probados por WP-B no movieron ninguna altura.
- Los rechazos del resolutor nombran la propiedad por su identificador (`selective.palletTolerance`). Es texto compartido y anterior a U1; no se toca aquí.

**No verificado en G2:** nada en AutoCAD; es obligación del smoke técnico y de la Owner Validation.

## 6. G3 — las tres filas de seguridad (2026-12-12)

[Mapa](I-74-L03-g3-map.md); [A-3](../../initiatives/I-74-L03-A-3.md) acordada. Base del conteo: `31cacf4f`. Misma forma de trabajo que G2 (§5). MEASURED por cada autor; la
sesión leyó los diffs completos.

| Paquete | RED | GREEN | Integrado en | `src` añadidas | Pruebas añadidas |
|---|---|---|---|---|---|
| WP-0, condiciones de entrada | `804fe2ae` | `655005f7` | rama | 29 | 102 |
| S, firmas con la conducta de hoy | — | `9de16a46` | rama | 25 | 2 |
| WP-A, núcleo, puerta y borrador | `0884d2f5` | `4f560bb3`; caracterización `f985595c` | `76626be0`, `26725af7` | 171 | 908 |
| WP-B, ventana | `2e271618` | `88ff4882` | `0ef0e4c9` | 235 | 618 |
| WP-C, pines, casos reales, guía y catálogo | `2896c202`, `0cbd43d8`, `ced9984d` | `26731a8f`, **`9c600c3f`** | `f511b89d` | 50 | 837 |
| Revisión final (§6.4) | `796a909a`, `9dfbf36f`, `1661e2e3` | `70f3bfd3`, **`8a5fb2ab`** | rama | 57 | 98 |

**Tamaño** contra `31cacf4f`, con las correcciones de §6.4: `src` **+552 / −235** en 38 archivos, tope 550, ampliado a 570 por el Coordinador para AR-L03-30; pruebas **+2.558 / −98** en 38, tope 3.125. Control de la ola 1: 452, límite 495.

**La medida de los cimientos:** `9c600c3f` activa las tres propiedades tocando **un archivo** de `src`, `SelectiveLinkedProperties.cs`, **+49 / −0**.

### 6.1 RED medido

Todos por aserción. El detalle está en el mensaje de cada commit RED.

| Paquete | Caen | En verde a propósito |
|---|---|---|
| WP-0 | 10 de 125 | los dos valores válidos, el 24 y el registro ilegible |
| WP-A | 36 de 176 | quitar una pieza nunca vinculada, el congelado 24, descartar y volver atrás |
| WP-B | 17 de 24 | la fila que falta, «Lo esencial», Dinámico y Push Back |
| WP-C sobre la ola 1, con tres filas | 62 de 430 en Core y 11 de 29 en UI | el 10,5 heredado que dibuja 18 y el rack sin vínculos |
| WP-C, texto de «Editar seguridad…» | 1 | — |

### 6.2 Cierre

| Qué | SHA | Resultado |
|---|---|---|
| Core sin Legacy | `4f560bb3` (WP-A) | 21.373 superadas, 0 con error |
| Core sin Legacy | `9c600c3f` | 21.432 superadas, 403 omitidas, 0 con error |
| Core Full, con Legacy | `f511b89d` | **21.467 superadas, 403 omitidas, 0 con error** |
| UI Full | `f511b89d` | **3.844 superadas, 48 omitidas, 0 con error** |
| CI | `f511b89d` | **PASS**, corrida 48983694921 |

Árbol limpio antes y después de las suites. Build Debug: 0 errores. Build Release de la solución: sin advertencias `CS`, `MC`, `MSB`, `NU` ni `NETSDK`.

**Lo que destapó la unión:** seis pruebas de `SelectiveLinkedFamilyDraftTests` cayeron al entrar las filas reales, porque su fixture añadía filas sintéticas sobre los mismos
campos. Era de la prueba, no del producto: `900081ac` toma del catálogo solo las filas del rack, sin cambiar ninguna aserción (autorizado, decisiones §26).

### 6.3 Sabotajes (WP-X)

Uno a uno; ninguno confirmado; árbol limpio al final. Los midió el autor de cada paquete con su código ya en verde, y la sesión los que pedían el catálogo real.

**Los 22 detectados**; uno, S-20a, solo después de añadir el caso que faltaba.

| Sabotajes | Dónde se midieron | Qué cae |
|---|---|---|
| S-01, S-02 | sesión, `f511b89d` | lo previsto en el mapa §5.3, 1 caso cada uno |
| S-03 a S-11, S-19, S-21, S-22 | WP-A, `4f560bb3` | lo previsto, más dos ediciones de más que también caen |
| S-12 | sesión, `de8631b3` | `TheSafetyDialogAppliesNothingWhenItChangesALink` (2) |
| S-13, frontera obligatoria: el panel | sesión, `de8631b3` | 16 casos de UI, entre ellos `LinkingInThePanelGovernsTheDraftAndIsWritten` |
| S-14 | sesión, `de8631b3` | 11 casos de los paneles de los otros dos sistemas y de sus rejillas |
| S-15 | sesión, `de8631b3` | 7 casos, entre ellos `ChangingWhereTheTopeGoesKeepsTheLinkedFieldAndItsList` |
| S-16 | sesión, `de8631b3` | `RemovingTheElementDropsItsLiveTextAndTheWriteIsFree` (2) |
| S-17 | sesión, `f511b89d` | 30 casos; `UN_DESVIADOR_VINCULADO_A_10_5…` (2) entre ellos |
| S-18, respaldo y clave | sesión, `de8631b3` | `LAS_TRES_FILAS_DECLARAN_LO_DECIDIDO`; la clave, también en UI |
| S-20b, «ese campo» | sesión, `f511b89d` | 7 casos |
| **S-20a, la salida se ofrece siempre** | sesión, `f511b89d` | **nada: 998 en verde** |

**S-20a era un hueco de las pruebas, no del producto.** La condición solo importa con un vínculo que esta versión no conoce, y ningún caso lo tenía. `de8631b3` añade «a link of
a later version» a `WhatIsNotALinkOffersNoUnlinking`: con el sabotaje cae, sin él pasa.

### 6.4 Lo que encontró la revisión final

Coordinador, [ronda 17](I-74-L03-coordinator-r1.md), y Architect, [R10](I-74-L03-architect-r6.md), en paralelo sobre `de8631b3`. Los dos, `NON-CONFORMING`, por cosas distintas.
Cada una, reproducida antes de corregirla.

| ID | Qué pasaba | Medido en rojo | Corregido en `70f3bfd3` |
|---|---|---|---|
| CD-L03-124 | Un rack **sin vínculos**, con dos topes o con una pieza retirada del catálogo, ya no dejaba cambiar el saque a mano | `ARackThatCannotBeLinkedKeepsItsNumber`, 2 de 3 | El campo vinculable solo se ofrece donde hay una pieza única a la que seguir |
| AR-L03-30 | «Actualizar», «Insertar vistas» y «Actualizar todo» volvían a cargar los productos entre acreditar y escribir (U-18) | G-10, 1 | Las mitades reciben los del plan; RACKEDITAR carga los suyos |
| AR-L03-31 | Reparar un vínculo roto con un 10,5 guardado prometía 10,5 y dibujaba 18 | `UN_LITERAL_DE_FAMILIA_VACIO…(10.5)`, 1 de 3 | Se promete el número que gobernará; el guardado no se toca |
| CD-L03-125 | «Variables» decía que solo se vincula con RACKEDITAR; falso desde el Lote 01 | `ANewVariableFollowsTheOther…`, 1 | Texto nuevo |
| AR-L03-32 | FOUNDATIONS atribuía al motor un límite del registro | — | Corregido |

Cinco pines de texto del Lote 01 siguen el cambio de AR-L03-30, sin aflojarse (autorizados, decisiones §29).

**Segunda vuelta, sobre `8f052192`.** El Architect ([R11](I-74-L03-architect-r6.md)) no aceptó dejar fuera el dibujo de las vistas: con otro catálogo, la inserción podía clasificar mal una vista
y borrarla. También pidió que ningún texto llame «almacenado» al número que gobernará. 9 casos en rojo (`1661e2e3`), corregidos en `8a5fb2ab`: los productos de la orden llegan a la
clasificación, la preparación y los nueve redibujos del Selectivo. El Coordinador repitió S-13 en un clon propio sobre `8f052192`: caen 12 casos, y lo que ese sabotaje toca no ha
cambiado desde entonces.

### 6.5 No verificado

- **Nada en AutoCAD:** la instancia de productos que reciben la ventana y las órdenes (D-38), la espera real al abrir (R-6) y OV-01..15. Es del smoke técnico y de la Owner Validation.
- «Editar seguridad…» se prueba en la ventana de pruebas, no en el producto: su botón no se muestra (A-3).
- Una selección de seguridad con campos que esta versión no conoce los pierde al guardar. Es anterior a U1 y está en `docs/ideas-futuras.md`.

## 7. READY-01..09 y `FINAL_CANDIDATE_SHA` (2026-12-12)

Clasificación T4: `MEASURED`. Fetch de `origin` a las 16:02Z: `origin/main` = `50bac487`, ancestro de `cd50e3af`, y `merge-tree` sale limpio. Sin rebase.

| ID | Estado |
|---|---|
| READY-01 | Cumplido. Alcance de la Proposal V3-R1 completo, con A-1, A-2 y A-3. «Editar seguridad…» sigue sin mostrarse y OV-07 se prueba solo con RACKEDITAR: decisión del Owner (CD-L03-114) |
| READY-02 | Cumplido. G1, G2 y G3 aceptados (decisiones §§21, 23 y 31). Decisiones, enmiendas, mapas, FOUNDATIONS, guía de usuario e ideas futuras, versionados |
| READY-03 | Cumplido. CD-L03-124 a 127 y AR-L03-30 a 32, cerrados por los dos revisores. Sin discrepancia A ni decisión del Owner pendiente |
| READY-04 | Cumplido: lo de arriba. El lote va **apilado sobre el Lote 02**, que tampoco está integrado |
| READY-05 | Cumplido: focales en §6; CI del SHA exacto abajo |
| READY-06 | Cumplido: Architect `CONFORMING` ([R12](I-74-L03-architect-r6.md)) y Coordinador `CONFORMING` ([ronda 19](I-74-L03-coordinator-r1.md)), con las dos suites como condición, satisfecha abajo |
| READY-07 | Cumplido: árbol limpio antes y después de cada suite y de cada build. Los commits posteriores solo tocan documentos |
| READY-08 | Cumplido: OV-01 a OV-15 (V3-R1 §16.2 y A-3), todas asignadas a I-74-L03 para este SHA. Ninguna retirada. [Guía](I-74-L03-ov-guide.md), con el SHA y las dos rutas |
| READY-09 | Cumplido: Freeze `9b907794`, blob `3f579da0`, sin ningún commit desde entonces sobre V3-R1 ni sobre los ADR. Enmiendas A-1 `f6c1b808`, A-2 `183b3741` y A-3 `dcfc19c0`. 0 líneas borradas en `docs/automation` desde el Freeze |

```text
FINAL_CANDIDATE_SHA:   cd50e3af16f66ebd9f77c5a3c30b12f0e54ee08b
Owner validation:      required; pending
SDK resuelto:          8.0.423
Core Full (Legacy):    PASS  21471 superadas, 0 fallos, 403 omitidas, 21874 total (18 m 22 s, fin 15:51Z)
UI Full:               PASS  3847 superadas, 0 fallos, 48 omitidas, 3895 total (27 m 56 s, fin 16:00Z)
Builds:                PASS  Debug y Release de la solucion, 0 errores, sin advertencias CS, MC, MSB, NU ni NETSDK
CI exact SHA:          GREEN run 48991780253, event=push, ref=refs/heads/architecture/ampliacion-sistema-parametrico-l03,
                       4 jobs success (Tests, UI Tests, Build UI, Build Plugin)
DLL de la OV:          D:\i74-l03-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
                       InformationalVersion 1.0.0+cd50e3af16f66ebd9f77c5a3c30b12f0e54ee08b
                       503296 bytes, 2026-12-12 10:01:37 -06:00, worktree desacoplado y limpio
                       SHA-256 Plugin      8D309262B902566BA0768F7E1949B48BAA6BB9A647C15B0F79F65D07DDCB3F7E
                       SHA-256 UI          0648170A4788F3A016AA2EE8B6418639E37D5F182D8CA62108A88AB47CF5ABB7
                       SHA-256 Application B312D0EFAA6215180C5192378FF831EF92311EDD0116CA7D3D4F33A3072930BA
                       SHA-256 Domain      1996EFF479C539CF4E7AB18BF0EABA09157B8382A0BA315421CC66DC111A2FD1
DLL de la Parte A:     D:\i74-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
                       InformationalVersion 1.0.0+fb59d8588d61fcc764f775e21a3234e2e5fcd5a6
                       SHA-256 561DCF0287C5079240B4CE39CF6078748B2D871ABF4135EDF6821623DD80BF0C
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg
                       SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1
```

- **La guía no se ha recorrido en AutoCAD.** La sesión pidió permiso al Owner para un smoke técnico y, al cerrar este documento, no hay respuesta. Lo que solo se ve allí está en §6.5.
- La evidencia vale mientras no cambien el SDK, la versión de AutoCAD ni la biblioteca de bloques.
- **Si el Lote 02 no está integrado cuando se haga esta Owner Validation, habrá que repetirla** (CD-L03-43 y 44). La integración de los dos lotes sigue sin autorizar, el 02 antes que el 03.

## 8. Smoke técnico de la sesión: OV-01..OV-15 en AutoCAD sobre `cd50e3af` (2026-12-12)

Clasificación T4: `MEASURED`. **No es la Owner Validation.**

**Orden.** La sesión preguntó en el chat «¿Quieres que recorra yo antes los 15 casos en tu AutoCAD?» y el Owner respondió: «Sí, recórrelos». §7 dice que la guía no se
había recorrido: era cierto al cerrarlo, y esta sección lo añade después. El smoke no cambia `FINAL_CANDIDATE_SHA` ni READY-01..09. La Owner Validation sigue pendiente.

```text
Fecha y zona:          2026-12-12, 10:07-11:47 -06:00
Validador:             sesion Claude (smoke tecnico; no es la Owner Validation)
Commit (Candidato):    cd50e3af16f66ebd9f77c5a3c30b12f0e54ee08b
Worktree del DLL:      D:\i74-l03-ov en cd50e3af, limpio al terminar
SHA-256 del DLL:       8D309262B902566BA0768F7E1949B48BAA6BB9A647C15B0F79F65D07DDCB3F7E (= seccion 7; comprobado otra vez al terminar)
DLL de la Parte A:     D:\i74-l02-ov (fb59d858), SHA-256 561DCF0287C5079240B4CE39CF6078748B2D871ABF4135EDF6821623DD80BF0C (= seccion 7)
Version de AutoCAD:    AutoCAD 2025, acad.exe R25.0.171.0.0. Abierto por la sesion, un proceso por DLL: uno para la Parte A, otro para la B y la C
Biblioteca de bloques: SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1 (= seccion 7, sin cambio al terminar)
settings.json:         SHA-256 9E04B9647F4D33E19EF5661B04DC598AA5421AF9B691504DC3064CABDC28AA4A antes y despues (identico)
DWG / escenario:       Parte A: dibujo nuevo -> OV-08.dwg, SHA-256 B546306194E237819AEF6667FDB21F1186F3167B37DD520025ECBB35B14F94C8, sin cambio al
                       terminar. Parte B: dibujo nuevo (INSUNITS = 1), sin guardar. Parte C: copia de OV-08.dwg, cerrada sin guardar.
                       Todo en D:\l03-smoke, fuera del repositorio
Metodo:                clics y teclado por control de pantalla; puntos de insercion tecleados en la linea de ordenes. Las medidas del dibujo se leen por
                       COM (parametros y posicion de los bloques de cada vista), no a ojo. Capturas locales, no versionadas (repositorio publico)
```

| OV | Resultado | Lo medido, en breve |
|---|---|---|
| OV-01 | PASS | `A` entra con `=HOLG` y `=PER*1.5`. `HOLG` 3 → 3.5: largueros de 93 a 94.5 in en las dos vistas y en el BOM (×12) |
| OV-02 | PASS | La copia nace con los dos vínculos. `HOLG` 4: `A` y `B` 96, `C` 94.5. `PER` 3: peralte 4.5 en las seis vistas |
| OV-03 | PASS | Las tres vías con 7 y con 9 avisan una vez, con el texto de la guía, y escriben; con 8 y con 10, sin aviso |
| OV-04 | PASS | `SAQ`: solo cambia el saque de los 4 topes de la planta. `DESV`: solo la longitud de los 12 desviadores de la frontal. `PN`: solo el primero de cada poste, 6 in más arriba. El BOM solo cambia con `DESV` |
| OV-05 | PASS | 19 y 10.5 no se escriben y el dibujo queda idéntico; 20 sí |
| OV-06 | PASS | La pregunta nombra el vínculo; «Descartar» lo recupera; la otra variante lo conserva; al final no hay topes y `SAQ` queda sin racks |
| OV-07 | PASS | Sin tocar nada, el clásico reescribe un dibujo idéntico y los tres vínculos siguen. Con 7 y con «Ninguno» no escribe y lo dice |
| OV-08 | PASS | Las 8 vistas, idénticas a la Parte A al abrir; `L2`, idéntico a `L` tras reescribirlo. `HL`, `VL` y `PL` gobiernan; desviadores, siempre 18 |
| OV-09 | PASS | El motivo nombra F1; con el tramo en 90 entra; la copia se rechaza y no nace |
| OV-10 | PASS | `DIN` y `PB` idénticos. 18, 18 y saque 3, sin «Literal», «En vigor» ni «Desvincular» |
| OV-11 | PASS | Los dos avisos con el texto de la guía, y los dos cambios escritos |
| OV-12 | PASS | Ni copia ni inserción hasta desvincular; después queda 3, «Literal», y funcionan las dos (largueros 93) |
| OV-13 | PASS | Los dos se rechazan sin insertar nada. `E1` «pasó de 4 a 3.5 in» y conserva el nombre; `E2` entra con 4 |
| OV-14 | PASS | «Volver a abrir» ya está al volver; la variable nueva entra; la cabecera abierta conserva su 252 |
| OV-15 | PASS | Una sola vista, que sigue a `HOLG` (94.5) |

### 8.1 Lo que estaba pendiente de §6.5

- **D-38, confirmado por sus efectos.** Si la ventana y las órdenes no recibieran la misma instancia de productos, toda inserción con vínculos se rechazaría por productos.
  Entraron siete racks con vínculos (`A`, `B`, `C`, `E1`, `F`, `G`, `G2`) y ninguno se rechazó por eso. No se comparó la instancia en memoria.
- **R-6, sin cronómetro.** Crear, duplicar, volver a abrir y abrir un rack del dibujo estaban listos en la captura tomada entre 3 y 5 segundos después del clic. No hay una cifra más fina.
- **Guía manual §§5 a 7, cubierto:** carga del DLL, colocación, cola de vistas con Esc (OV-15), actualización en sitio, vistas ligadas, BOM, editor clásico, dibujo de la versión anterior,
  Dinámico y Push Back.
- **Guía manual, sin hacer:** guardar, cerrar y reabrir un dibujo que tenga los tres vínculos nuevos; `RACKDUPLICAR` de un rack con ellos; `RACKPROYECTAR`; exportar a Excel o CSV.

### 8.2 Observaciones

Ninguna es un FAIL. No se ha tocado el producto.

1. **«Racks que la usan» sin nombre de campo.** Si la variable entra por una fórmula (`=PER*1.5`), la fila dice «A ·» y nada más. El código solo mira el vínculo directo
   (`ProjectVariableMutationPreflight.Summarize`). Ya pasa en `main` (`50bac487`).
2. **Códigos internos en los motivos** (OV-05 y OV-12): el identificador del rack o de la variable y la clave de la propiedad. Ya estaba anotado en `docs/ideas-futuras.md`.
3. **El texto rojo de «Comprobar» se queda** después de corregir el valor (OV-05), hasta «Actualizar».
4. **Una pausa de AutoCAD** (OV-12). Al escribir `=HOLG` en un rack recién creado, Windows dio la ventana por ocupada y la herramienta no mandó el Enter. Ocho segundos después respondía y
   el Enter entró. No se repitió en los demás vínculos, y no se sabe la causa: la otra sesión de este equipo corría pruebas a la vez.

### 8.3 La guía, corregida

Los casos, los valores y los resultados esperados no cambian. La [guía](I-74-L03-ov-guide.md) dice ahora que, tras insertar, la ventana vuelve a «Nuevo»; cómo sacar de nuevo el editor para cerrarlo;
que el editor de cabecera abre en «Alzado» y «Alto» y «Plantilla» están en «Cabecera»; y que la ventana clásica se cierra sola.

**Incidencias del operador** (no del producto): algún clic cayó en la fila de al lado cuando la lista o los avisos movieron los renglones; se vio en la captura y se repitió. Ninguno escribió en el dibujo.
