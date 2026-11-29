# I-72 — Evidencia de la unidad (cabecera estructural atornillada)

Unit / Initiative / Workflow: `I-72` / I-72 / V2. Claim-Id `35247a67-2e2f-4082-9742-98474ede1679`.
Reclamo `f3bd52fdf4dd79c07616559277a43ae37bc710c1`, base `origin/main` `a0e12832f636eebf8787171d81db420641a67561`.

Cada afirmación se etiqueta `MEASURED`, `RECONSTRUCTED`, `INFERENCE` o `UNKNOWN` (LIFECYCLE §4).

## 1. Reclamo y clasificación

- MEASURED: `git fetch` el 2026-11-29; `origin/main` = `a0e12832` (merge de I-71).
- MEASURED: antes del reclamo, `I-72` no tenía rama, contrato, evidencia ni tag en `origin`. La búsqueda de `I-72` como palabra dio
  cero resultados en `origin/main` y uno en las cinco ramas remotas: una fila de tabla ficticia dentro de una prueba de la herramienta
  de I-62 (`architecture/portabilidad-coordinador-principal`, `test_bmin_facts.py`), que no reclama nada.
- MEASURED: el push del reclamo fue aceptado sin force (`[new branch]`).
- MEASURED: `integration/I-56` es un tag anotado con `WORKFLOW_V2_EFFECTIVE_SHA` y la pausa terminada (`end=2026-09-17T22:30:00Z`);
  `8a021fb6` es ancestro de la base.
- **Clasificación T4**: reclamo posterior a la activación, base que contiene el SHA efectivo, sin pausa. Si el Discovery muestra que
  la unidad consume un diseño V1 integrado, pasa a T7; en los dos casos es V2.
- Sesión: `claude-fable-5-2`, effort `xhigh` (observado con `get_session("self")`; ver [decisiones](../decisions/I-72.md) §2).

## 2. Ramas activas e intersecciones observadas en G0 (preliminar, no es DC-07)

MEASURED sobre `origin` el 2026-11-29, con `git diff --name-only origin/main...origin/<rama>`:

| Rama | Unidad | Toca `assets/catalogs/` | Otras intersecciones con el alcance de I-72 |
|---|---|---|---|
| `feature/selectivo-catalogo-componentes` | I-69 | no en su punta (solo su evidencia) | su alcance pendiente (seguridad y renombres) usa los mismos catálogos |
| `architecture/workspace-persistente-rackcad-t6-lg` | Largueros (I-64 T6) | no | ventana RackCad (`RackCadWindowView.xaml`, `RackCadWindowViewModel*.cs`, `RackCadLibraryViewModel.cs`) y `Plugin/Drawing/StructuralSections/LargueroPieceMaterializer.cs` |
| `architecture/portabilidad-coordinador-principal` | I-62 | no | `docs/ROADMAP.md` |
| `feature/rackmirror-espejo-semantico` | I-52 | no | `docs/ROADMAP.md`, `docs/HANDOFF.md` |
| `fix/placedclone-copia-anotaciones` | I-66 | no | `docs/ROADMAP.md` |

Ninguna rama activa lleva cambios sin integrar en `assets/catalogs/`. La intersección con Largueros es de producto y se resuelve
antes de implementar, no en G0.

I-69 y I-72 añaden filas al final de los mismos CSV. Quien integre en segundo lugar encontrará un conflicto textual al final de
`blocks.csv` y `connection-layout.csv`, que se resuelve conservando los dos grupos de filas (INFERENCE).

## 3. Preparación de catálogos y biblioteca DWG (G0)

MEASURED sobre la base `a0e12832`, leyendo código y datos. No es Discovery y no decide diseño.

### 3.1 Dónde se editan y desde dónde se consumen los catálogos

- **Fuente editable:** `assets/catalogs/` del worktree de esta rama. Es lo único que se edita.
- **Consumo:** `CatalogDirectory.Resolve()` devuelve la carpeta `catalogs/` que está junto a `RackCad.Application.dll`. Para el DLL
  de NETLOAD es `src/RackCad.Plugin/bin/Debug/net8.0-windows/catalogs/`; el build del Plugin la copia en cada compilación
  (`CopyToOutputDirectory=Always`). Las suites tienen la suya en `tests/RackCad.Tests/bin/Debug/net8.0/catalogs/` y
  `tests/RackCad.UI.Tests/bin/Debug/net8.0-windows/catalogs/` (`PreserveNewest`).
- Esas copias no se editan a mano (`AGENTS.md`): el siguiente build las pisa. El worktree recién creado todavía no tiene `bin/`.
- En esta máquina no hay bundle del Autoloader instalado (`ApplicationPlugins` de usuario y de equipo, sin RackCad).

### 3.2 Qué catálogo interviene

| Archivo de `assets/catalogs/` | ¿Interviene? | Motivo |
|---|---|---|
| `blocks.csv` | **Sí** | una fila por pieza y vista para toda pieza que se dibuje con un bloque de la biblioteca; `blockName` exacto al DWG |
| `connection-points.csv` | **Sí**, si hace falta un punto con nombre nuevo | define el punto (`id`, `displayName`, `description`, `role`); hoy tiene 15 filas |
| `connection-layout.csv` | **Sí** | posición de cada punto por pieza y vista, con sus pendientes por parámetro |
| `base-plates.csv` | **Sí**, si el poste estructural lleva una placa base nueva | hoy solo existe la placa de la cabecera de poste omega |
| `structural-sections-c.csv`, `structural-sections-l.csv` | No se editan | generados desde AISC v16.0 y con SHA-256 en el manifiesto; ya traen 32 canales C y 137 ángulos L |
| `structural-section-status.csv` | Solo para deshabilitar una sección | único archivo editable del catálogo neutral; hoy está vacío |
| `structural-sections-w/hss-rect/s.csv`, `structural-section-sources.csv`, `structural-sections-manifest.json` | No | generados |
| `secciones.csv` | No, salvo decisión de diseño | catálogo legado por rol; una fila nueva cambia conteos que una prueba fija |
| `views.csv` | No | `FRONTAL`, `LATERAL` y `PLANTA` ya existen |
| `header-templates.json`, `defaults.json` | No en G0 | recetas de la cabecera de poste omega; su papel en la categoría nueva es de diseño |
| `mensulas.csv`, `flow-bed-profiles.csv`, `seguridad.csv` | No | otras familias |

Los perfiles del catálogo neutral no se dibujan con bloques: `StructuralSectionMaterializer` crea la definición a partir de la
geometría derivada, sin `blocks-library.dwg` ni fila en `blocks.csv` (ADR-0022; mismo precedente en Cantilever). No están en el
catálogo neutral los canales `MC` ni los ángulos dobles `2L`.

### 3.3 Qué exigen hoy el validador y las pruebas a una fila nueva

- `CatalogValidator`: una fila de `connection-layout.csv` cuyo `pieceId` no esté en una de las ocho listas de piezas (postes,
  celosía, separadores y largueros de `secciones.csv`; `base-plates.csv`; `mensulas.csv`; `flow-bed-profiles.csv`; `seguridad.csv`)
  es **error** `INVALID_LAYOUT_PIECE_REF`. Un punto que no esté en `connection-points.csv` es error
  `INVALID_CONNECTION_POINT_REF`. Una fila de `blocks.csv` cuya pieza no esté en esas listas es **advertencia**
  `UNRESOLVED_BLOCK_PIECE`. Un id de sección del catálogo neutral (`AISC-C-…`) no cuenta como pieza.
- `ShippedCatalogIntegrityTests` fija la línea base del catálogo distribuido: un error (`DUPLICATE_ID` de `TROQUEL_TOPE`), dos
  advertencias `UNRESOLVED_BLOCK_PIECE`, y el reparto de `secciones.csv` (1 poste, 1 celosía, 8 largueros, 1 separador; 11 filas).
- `CatalogManifestGuardTests` compara los parámetros dinámicos que Application aplica a cada bloque con el manifiesto esperado.

Consecuencia: dos preguntas quedan abiertas para el Coordinador antes de que existan filas de conexión (UNKNOWN, no se resuelven
en G0):

1. **En qué catálogo vive como pieza una placa de unión atornillada.** Hoy el único catálogo de placas es `base-plates.csv`, y G0
   prohíbe crear catálogos paralelos.
2. **Con qué `pieceId` se declaran los puntos de conexión de un poste o una celosía que salen del catálogo neutral.**

### 3.4 Biblioteca DWG

- Ruta resuelta en esta máquina: `D:\Base_de_datos_AutoCAD_V.0.dwg`, por `BlockLibraryPath` de `%APPDATA%\RackCad\settings.json`
  (`BlockLibraryLocator.ResolvePath`). Sin ese ajuste sería `catalogs/blocks-library.dwg` junto al DLL.
- Identidad antes de que el Owner la modifique: 482 316 bytes, modificada el 2026-11-26, SHA-256
  `68fe02c3c1a59ff69af10e2719ad81199613852b25143d6700336d247c09e029`.
- El ajuste es por usuario: la misma biblioteca sirve a todos los worktrees y a cualquier DLL de RackCad de la máquina. No se versiona.
- `BlockLibraryImporter` lee el archivo de disco en una base lateral, sin necesidad de tenerlo abierto, y clona **solo las
  definiciones que al dibujo activo le faltan** (`DuplicateRecordCloning.Ignore`). `BlockLibraryDatabaseCache` invalida por ruta,
  fecha y tamaño: un guardado se ve en el siguiente comando, sin reiniciar AutoCAD. Un bloque que el dibujo ya tiene **no** se
  actualiza desde la biblioteca.
- `.gitignore` no excluye `assets/catalogs/*.dwg`, y el build del Plugin copia `*.dwg` de esa carpeta: una biblioteca dejada ahí
  entraría en un `git add` de la carpeta.
- Cambiar la biblioteca invalida la reutilización de una validación del Owner hecha con la anterior (`AGENTS.md`, «Reutilización de
  evidencia»).

## 4. Datos preparados por el Owner (2026-11-29, sin commit)

Lo que dictó y decidió el Owner está en [decisiones](../decisions/I-72.md) §3. Aquí, solo lo medido.

- MEASURED: el Owner editó cinco CSV en el worktree de la rama: `base-plates.csv`, `blocks.csv`, `connection-layout.csv`,
  `connection-points.csv` y `secciones.csv`. El Ejecutor completó, por dictado, las definiciones de `FIN_ALMA` y `FIN_PATIN`, el paso
  de los dos troqueles de `PLACA_CELOSIA_M` de FRONTAL a LATERAL, el punto `CELOSIA` del ángulo, el `MONTAJE_POSTE` de la placa base
  soldada, la fila de `secciones.csv` del ángulo y el peso por metro de los dos postes CPS.
- MEASURED: el diff contra `eb73b75b` son 39 líneas añadidas y 2 quitadas en esos cinco archivos. **No está commiteado**, por orden
  del Owner.
- MEASURED: la biblioteca `D:\Base_de_datos_AutoCAD_V.0.dwg` cambió respecto de §3.4 y sigue en edición. Al escribir esto: 542 812
  bytes, SHA-256 `b56d4a219dba69c9eee558446e8010eb3f757e5f8ac857ec0f86ce358a65501d`. No se abrió ni se inspeccionó.
- RECONSTRUCTED: las reglas de `CatalogValidator` se replicaron con un script sobre los CSV editados; **no se ejecutó el validador real
  ni ninguna suite**, por orden del Owner. Resultado del script: los tres registros de `PLACA_CELOSIA_M` en `connection-layout.csv`
  dan `INVALID_LAYOUT_PIECE_REF`, y sus tres filas de `blocks.csv`, `UNRESOLVED_BLOCK_PIECE`. No hay puntos ni vistas inexistentes ni
  claves duplicadas nuevas.
- INFERENCE, por lectura del código de las pruebas: al subir estos CSV cambian `ShippedCatalogIntegrityTests` (fija 1 poste, 1 celosía,
  11 filas, 1 error y 2 advertencias; pasan a ser 3 postes, 2 celosías y 14 filas) y `CatalogBackedStandardServiceTests` (espera
  «Poste Omega 3x3 calibre 14»).
- MEASURED: `catalog.PostProfiles` y `catalog.TrussProfiles` alimentan, sin filtro por tipo de pieza, los selectores de poste y
  celosía: `SelectiveDraftEditor.PostChoices`, `PushBackEditorViewModel.BuildPostChoices` y `CabeceraEditorViewModel` en la ventana
  RackCad; `RackSelectiveWindow`, `RackDynamicSystemWindow.BuildPostOptions`, `RackPushBackSystemWindow` y
  `RackFrameConfiguratorViewModel` en el editor clásico. Las piezas nuevas aparecerán ahí.
- La pregunta 2 de §3.3 deja de aplicar: el Owner declaró los puntos sobre piezas del catálogo legado. La pregunta 1 sigue abierta.

## 5. Respaldo de los datos del Owner (2026-11-29)

Orden de Discovery §1. MEASURED. El respaldo está **fuera del árbol versionado**, en `D:\i72-respaldo\20261129\`.

| Contenido | Identidad (SHA-256) |
|---|---|
| `i72-owner-csv.patch`: `git diff --binary HEAD -- assets/catalogs` contra `76e67bd7` | `38a05cb7bb0b415fd76280f9fbe2d939dc4238002482e9b999c0347cc86d732f` |
| `csv-owner/base-plates.csv` | `cdefb8bd5527784236e8a0213e6b757e2b11247acb5823413b9c9093bc7f845e` |
| `csv-owner/blocks.csv` | `5ab6beb5901ac0c4890173308873b1b6df21fe04ffb35f58238d8405f728d7c4` |
| `csv-owner/connection-layout.csv` | `c52a2c92533b18cfffa5a5a3a73e4087b239c45c6e4c8f1ee89a3012d68d3343` |
| `csv-owner/connection-points.csv` | `c1af67c1d6225bc413a69a7b8fce88b74574ab9fe04f7b8b734e22464dfa44b8` |
| `csv-owner/secciones.csv` | `e8c93adc7bc0dbedf8032649def614202f6e613944da901992164f8d886f0997` |
| `csv-i72-sin-omega/secciones.csv`: el del Owner con la fila del poste omega como en `HEAD` (D-03) | `fc86120c9689c1fda3934f123b3e3bfe883e06a3df5f3b6b7ae6400590f9ef13` |
| `omega-rename.txt`: la fila del poste omega antes y después | `17de0e72fddff804a58463dc8711e35200a03986fbe4b012c8e2d1b05bead581` |
| `biblioteca/Base_de_datos_AutoCAD_V.0.dwg`: los bloques aportados, 542 812 bytes | `b56d4a219dba69c9eee558446e8010eb3f757e5f8ac857ec0f86ce358a65501d` |
| `biblioteca/Base_de_datos_AutoCAD_V.0.bak`: el guardado anterior, 541 178 bytes | `202a1fbb8296f12672309f2ed8eda6e3afca71934d33dbf94efd442d8409f5d0` |

- **Recuperación verificada:** el patch se aplicó sobre copias de los cinco archivos de `HEAD` en una carpeta aparte y el resultado
  coincide, archivo por archivo, con el respaldo y con el worktree. `git apply --check -R` del patch sobre el worktree pasa.
- `csv-i72-sin-omega/secciones.csv` difiere del archivo del Owner solo en la fila del poste omega.
- Los cinco CSV siguen modificados y sin commit en el worktree. No se aislaron: los commits de documentos añaden rutas explícitas.
- La biblioteca anterior a los cambios del Owner (SHA `68fe02c3…e029`, §3.4) ya no existe en disco: AutoCAD reescribió el `.bak`.

## 6. Medición de los bloques (2026-11-29)

- MEASURED con `accoreconsole.exe` de AutoCAD 2025, opción `/readonly`, sobre una copia de `biblioteca/Base_de_datos_AutoCAD_V.0.dwg`
  del respaldo (SHA `b56d4a21…501d`). Un guion leyó la tabla de bloques y los parámetros dinámicos; no se guardó nada.
- Resultados: [Discovery](../../initiatives/I-72-discovery.md) §12.
- Limitación: las extensiones se calcularon con líneas, polilíneas y círculos; arcos, splines y sombreados no cuentan.
- No se ejecutó ninguna suite ni el validador real de catálogos en esta orden.

## 7. Revisión del diseño y Freeze (2026-11-29)

- MEASURED: cuatro rondas del Architect sobre las Proposals V3 a V6; commits, blobs y resultados en [decisiones](../decisions/I-72.md)
  §8.6. Resultado final: `AGREED` sobre `43afd8ae6572f8dab1c7e7476debf8f6e040ba07`,
  `docs/initiatives/I-72-proposal-v6.md`, blob `a43e4dc197cee86cfd3f8ed01f57ff90c0c7783a`.
- Modo: subagente de contexto limpio y solo lectura, lanzado por la sesión autora y con su mismo modelo; el mismo en las cuatro
  rondas. No es una sesión de otra persona ni de otro proveedor.
- Hallazgos: 12 REQUIRED y 10 OPTIONAL en total; los 12 REQUIRED y 9 OPTIONAL, cerrados por el Architect; 1 OPTIONAL sin aplicar.
- El Ejecutor comprobó en el código los REQUIRED de persistencia, entradas de sistemas, plantillas, editor, canal de fallo,
  población, comparador y puerta de salida antes de aceptarlos.
- Rondas del Discovery: una, más la adenda §15 tras la ronda 1. Expansiones: EXP-01 (clase A resuelta por decisión), EXP-06 y EXP-08.
- **Freeze:** commit `8f20352f676751c9e3dfc82c67e3c2283af0c6f1`, `docs/initiatives/I-72-proposal-v6.md`, blob congelado
  `09268af19cb6adefc80bbb72a4d6893f55770c44`. Diff respecto de la versión acordada: solo la línea `Frozen`. Trailers `Freeze`,
  `Initiative-Id`, `Unit` y `Claim-Id` en el commit. Acuerdo del Coordinador transmitido por el Owner (decisiones §8.7).
- Sin Candidato. Ninguna suite ejecutada: todo el trabajo hasta aquí es documental.
- CI de `push` de la rama, verde en los commits que terminaron: `f3bd52fd`, `3eb42ad2`, `eb73b75b`, `76e67bd7`, `7731625c`,
  `99a4d2c1`, `9e9da7d1`, `4222242c`, `84f0a38f`, `bd39d69a`, `7b871c19`. Esas corridas no acreditan nada del producto: los
  commits solo tocan documentos.

## 8. Apertura de G1 (2026-11-29)

- Autorización de G1 y lectura del Ejecutor: [decisiones](../decisions/I-72.md) §9.1.
- MEASURED al abrir: `HEAD` = `origin/feature/cabecera-estructural-atornillada` = `a65e39a3a75925be9e9c8a264c27187f4bff92dd`;
  `origin/main` = `a0e12832f636eebf8787171d81db420641a67561`, sin cambio desde el reclamo. El worktree solo tiene modificados los
  cinco CSV del Owner.
- MEASURED: sesión con modelo `claude-fable-5-2` y effort `xhigh`.
- MEASURED: el último ADR de `main` es el 0052 y ninguna rama, local o remota, tiene un archivo `docs/adr/0053-*` ni más alto.
  El ADR de I-72 toma el 0053.
- ADR-0053 redactado en estado `propuesto`. Ningún código, prueba ni dato en este paso; ninguna suite ejecutada.
- El Owner concedió a la sesión el control de pantalla de AutoCAD 2025 para el smoke de G2. No se usó en este paso.
- MEASURED, CI de `push` de los commits del Freeze: `43afd8ae`, `be3c5508` y `8f20352f`, verde. **`a65e39a3`, rojo** (corrida
  `46311965331`): el job de pruebas de UI falló 6 de 3465; los jobs de Core, build de UI y build del Plugin, verdes.
  - Las seis: `RackCadSafetyPanelTests` (Selectivo y Dinámico), `RackCadPushBackEditorTests` (tres) y `SelectiveSafetyTabTests`
    (una), todas con «BindingExpression path error: 'Error' property not found».
  - MEASURED: `a65e39a3` solo toca tres documentos, y la rama no toca `src`, `tests` ni `assets` respecto de su base.
  - Son las mismas seis pruebas y el mismo mensaje del modo de fallo intermitente visto en I-70 y en I-71. **No se clasifica ni se
    acepta por analogía:** se devuelve al Coordinador y al Owner. No se relanzó la corrida.
- MEASURED: CI de `push` de `2fd9e555` (ADR propuesto), verde. Respecto de `a65e39a3` ese commit solo cambia documentos.
- ADR-0053 `aceptado` por el Owner sobre el blob `4f61d6936f74a7d9d868b4e1fd1cad1418117e04` de `2fd9e555`
  ([decisiones](../decisions/I-72.md) §9.5). Filas de datos del caso inicial dictadas (decisiones §10).

## 9. G1 — caracterización de la cabecera formada (INV-01, 2026-11-29)

Prueba: `tests/RackCad.Tests/FormedHeaderCharacterizationTests.cs`, commit `364406bd846c2e8947f17dab1e9a31ad3793c5f4`. Solo pruebas.

- **Base de los pines.** MEASURED: `git diff a0e12832..93554bb7 -- src tests assets` no lista nada. Los pines se capturaron con el
  código de producto y los catálogos de `93554bb7`, que son los de `main`.
- **Árbol limpio para capturarlos.** Los cinco CSV del Owner se devolvieron a `HEAD` después de comprobar que el respaldo
  (`csv-owner/`, §5) coincide byte a byte con lo que había en el worktree (SHA-256 iguales en los cinco) y que `csv-head/` coincide
  con `HEAD`. Sus filas vuelven a la rama en el commit de datos (decisiones §10).
- **Corpus:** 20 escenarios. Estándar a 96, 132, 180 y 240 in; compacta y alta en X; refuerzo en un lado, en los dos y más alto
  que el poste; cantidad 2; diagonal doble, X y K; direcciones explícitas, sin celosía y `Custom`; caras posterior y ambas;
  peraltes de diseño; parámetros avanzados de celosía; elevaciones fuera de la retícula; y poste y placa distintos por lado, con un
  catálogo propio porque el distribuido trae un solo poste y una sola placa.
- **Qué fija cada pin:** las instancias del lateral y de la planta en su orden de producción, los totales del layout, los miembros
  físicos, las líneas del BOM y los componentes. Los 20 pines son distintos entre sí.

MEASURED antes del commit, con `--filter "FullyQualifiedName~FormedHeaderCharacterizationTests"` (42 pruebas seleccionadas en
todas las corridas). Cada sabotaje es una línea cambiada en un constructor, medida y revertida con `git checkout`:

| Corrida | Fallan | Pasan |
|---|---|---|
| Sin sabotaje | 0 | 42 |
| `LateralHeaderLayoutBuilder`: `LONGITUD` del poste + 1 | 20 | 22 |
| `PlantaHeaderLayoutBuilder`: `LONGITUD` de la celosía + 1 | 20 | 22 |
| `BomBuilder.Build`: largo del poste + 1 | 20 | 22 |
| `BracingPanelMemberBuilder`: largo del travesaño + 1 | 20 | 22 |
| `RackFrameConfigurationFactory`: tope de las elevaciones − 2 | 19 | 23 |
| Tras revertir | 0 | 42 |

El sabotaje de la fábrica deja en pie el escenario de lados distintos, que no la usa. Las 22 que pasan en cada sabotaje son las que
no miran pines: cobertura del corpus, correspondencia pin–escenario y «regenerar el modelo físico no cambia las vistas».

MEASURED después del commit, sobre `364406bd` con el árbol limpio: la caracterización más las pruebas existentes de la cabecera
(`LateralHeaderLayoutBuilderTests`, `PlantaHeaderLayoutBuilderTests`, `BomBuilderTests`, `BracingPanelMemberBuilderTests` y
`RackFrameConfigurationFactoryTests`): 124 seleccionadas, 124 pasan. SDK 8.0.423.

MEASURED: CI de `push` de `c0cfcd7e` (la caracterización y esta evidencia), corrida `46316888192`, los cuatro jobs en verde. Los pines
valen también en el job de Core del CI, que corre en otro sistema operativo.

## 10. G1 — catálogo estructural (INV-02, INV-04, INV-23, 2026-11-29)

Decisiones 2 y 3 del ADR-0053. Datos: decisiones §10. Commits: `bac9f42b` (rojo: datos, superficie y pruebas) y
`1ae6c6eba44e83c6fa34e6bd6c7d38fe72577bd8` (verde). Se empujan juntos: el rojo no tiene corrida propia de CI.

- **Datos.** Generados desde `HEAD` más el respaldo del Owner (§5), tomando solo las filas de las cuatro piezas del caso inicial y
  de sus cinco puntos. MEASURED en el diff: `secciones.csv` +2 columnas y +2 filas; `base-plates.csv` +1 columna y +1 fila;
  `blocks.csv` +12; `connection-layout.csv` +16 (14 del Owner y las dos de PLANTA dictadas en decisiones §10);
  `connection-points.csv` +5; `lattice-plates.csv` y `structural-header-templates.json`, nuevos. Ninguna fila existente cambia. No
  entran el renombre del poste omega ni el poste de 4 in.
- **RED**, MEASURED con el árbol de `bac9f42b` antes de crearlo: fallan 39 pruebas.
  - INV-02: con los CSV del Owner y sin el reparto, las piezas estructurales entran en `PostProfiles`, `TrussProfiles` y
    `BasePlates`, y las listas estructurales están vacías.
  - INV-04: fallan tres pruebas **existentes** de `ShippedCatalogIntegrityTests` (línea base, referencias colgantes y reparto por
    rol): sin la colección de placas, la placa M no es una pieza conocida.
  - INV-23: el validador no conoce las reglas de `construccion` ni las de plantillas.
- **GREEN**, MEASURED con el árbol de `1ae6c6eb` antes de crearlo: 403 seleccionadas, 403 pasan (catálogo, validador, plantillas,
  guardas de carpeta y espacio de nombres, BOM, lateral, planta y la caracterización de INV-01, que no se mueve).
- **Línea base de INV-04 sin tocar:** `ShippedCatalog_ValidatorReportsOnlyTheKnownBaseline` sigue exigiendo 1 error y 2 advertencias y
  `ShippedSecciones_SplitByRoleIsUnchanged` sigue exigiendo 1 poste, 1 celosía, 8 largueros y 1 separador. Solo cambió, a
  conciencia, el conteo de filas crudas de `secciones.csv`: 11 → 13.
- **Core Full local**, MEASURED sobre `1ae6c6eb` con el árbol limpio: 20191 pruebas, 19788 pasan, 0 fallan, 403 omitidas; 375 s.
  No es el cierre del gate: es una comprobación intermedia porque el reparto toca la carga del catálogo de todos los sistemas.

Pendiente de INV-03 en G1: la identidad de los selectores en la interfaz. La parte de plantillas está cubierta
(`TheFormedTemplateListIsExactlyTheOneOfMain`).

## 11. G1 — frontera de persistencia (INV-11, INV-12, INV-16a, INV-22, INV-28, 2026-11-29)

Decisión 4 del ADR-0053. Commits: `c03ba843` (caracterización), `1051a441` (rojo), `763260f6` (verde) y `fdfc7923` (censos).

- **Caracterización de INV-22**, `FormedPersistenceCharacterizationTests`, capturada sobre `b168f39b`. MEASURED: `git diff
  a0e12832 HEAD -- src/RackCad.Application/Persistence src/RackCad.Application/Systems/Shared` no listaba nada, así que el código
  de persistencia era el de `main`. Seis pines SHA-256 de lo que el almacén escribe y de lo que reescribe tras leerlo: cabecera
  suelta y cabecera desnuda (estándar y con refuerzo, peraltes, caras y arreglos), un Selectivo con cabeceras anidadas en dos
  fondos y un Dinámico con las cabeceras de sus módulos. Deterministas en dos procesos distintos. Verde 14/14.
- **RED**, MEASURED con el árbol de `1051a441` antes de crearlo: fallan 26 de 81. Los seis pines de INV-22 se mueven, porque la
  superficie escribe los campos nuevos en toda cabecera; las lecturas por defecto aceptan una estructural; el JSON no tiene la
  ranura; la entrada suelta no exige que ranura y campo coincidan; los constructores de la formada la dibujan y la cuentan.
- **GREEN**, MEASURED con el árbol de `763260f6` antes de crearlo: 81 de 81, con los pines de INV-22 y de INV-01 en su sitio.
- **Core Full local sobre `763260f6`**, árbol limpio: 20230 pruebas, **2 fallan**, 19825 pasan, 403 omitidas. Los dos fallos son
  censos que obligan a clasificar cada miembro nuevo: `RackFrameConfigurationDeepCopyTests` (propiedades de la cabecera) y
  `PushBackFullDraftClassifierTests` (miembros del envoltorio). Corregidos en `fdfc7923`.
- **Desviación a informar en la revisión del gate:** `fdfc7923` toca
  `src/RackCad.Application/Systems/PushBack/PushBackEditableStateOwnership.cs`, que no figura en la escritura prevista de la Proposal
  §10. Es una fila de datos: la ranura `StructuralHeader` clasificada como las demás ranuras inactivas de un proyecto Push Back.

## 12. G1 — AUTH-13 y lector de la población (INV-13, INV-25, 2026-11-29)

Commit `113f54cd80bfb675001ba8c6238d80c505496e92`.

- **RED**, MEASURED retirando la implementación con `git stash` de sus seis archivos y dejando las pruebas: fallan 8 de 19. Sin
  ella una cabecera estructural es ilegible para el comparador («unknown member»): dos vistas iguales no dan valor único, dos que
  difieren en un campo nuevo no dan `Divergent`, y el lector de la población no la cuenta. Las 11 que pasan sin implementación
  esperan `Unreadable`, que el vocabulario cerrado ya daba por otro motivo.
- **GREEN**, MEASURED con la implementación restaurada: 19 de 19; con los dos censos, 32 de 32.
- **Core Full local sobre `113f54cd`**, árbol limpio: 20249 pruebas, 19846 pasan, 0 fallan, 403 omitidas; 376 s.
- Pendiente de INV-25: la mitad del handler. La equivalencia lector–handler se cierra cuando exista la función de Application
  con la que el handler arma el BOM.

## 13. G1 — elevaciones, fábrica y regla «Auto» (INV-18, A-5, A-8, 2026-11-29)

Commit `09078b68`. MEASURED con su árbol antes de crearlo: 90 de 90 (30 propias, más fábrica de la formada, INV-01 y guardas).

MEASURED después del commit, sobre `09078b68` con el árbol limpio, filtro `StructuralElevationsTests` (30 seleccionadas). Cada
sabotaje es un cambio de una línea, medido y revertido con `git checkout`:

| Corrida | Fallan | Pasan |
|---|---|---|
| Sin sabotaje | 0 | 30 |
| Cierre a 0 in del tope en vez de 1 | 6 | 24 |
| El arreglo deja placas que sobresalen | 2 | 28 |
| Cierre aunque se encime | 2 | 28 |
| Intermedia sin redondear hacia abajo | 3 | 27 |
| Sin placa intermedia | 3 | 27 |
| Diagonal también en los paneles de cierre | 2 | 28 |
| «Auto» arranca en el poste izquierdo | 3 | 27 |
| Tras revertir | 0 | 30 |

Las cinco filas de la tabla de la Proposal §3.6 son casos de prueba (132, 120, 104, 101 y 100 in). Con el alto de 240 in de la
plantilla salen placas en 8, 52, 96, 140, 184, 228 y 234 in: entre las dos últimas queda 1 in (decisiones §10).

## 14. G1 — resolvedor, BOM, cabecera suelta y puerta de salida (2026-11-29)

Commit `ee4724a4`. INV-05, 06a, 07, 08, 09, 10, 14, 19, 20, 21, 25, 26 y 27.

- **Orden real de esta pieza:** el código se escribió antes que sus pruebas. El RED no se observó primero: se midió después, por
  sabotaje sobre el commit, regla por regla (tabla de abajo). Es la diferencia con las piezas de §10 a §12, que sí tienen commit
  rojo previo.
- MEASURED con el árbol de `ee4724a4` antes de crearlo: 100 de 100 (resolvedor, cabecera suelta, guardas del manifiesto y
  parámetros). Build Debug de `RackCad.UI` y de `RackCad.Plugin`: 0 errores y 0 advertencias, con AutoCAD cerrado.
- MEASURED después del commit, árbol limpio, filtro de las clases `StructuralCabeceraResolverTests`, `StructuralLooseCabeceraTests`
  y `CatalogManifestGuardTests` (92 seleccionadas). Cada sabotaje cambia una línea, se mide y se revierte con `git checkout`:

| Sabotaje | Invariante | Fallan | Pasan |
|---|---|---|---|
| Sin sabotaje | — | 0 | 92 |
| Placa M en la cara del poste, no en `FIN_ALMA` | INV-05 | 6 | 86 |
| La diagonal termina en el troquel 2 | INV-05 | 4 | 88 |
| El travesaño va al troquel 2 | INV-05 | 1 | 91 |
| Largo de corte sin sobrante | INV-07 | 4 | 88 |
| `LONGITUD` con el largo de corte | INV-07 | 1 | 91 |
| «Ambos» cuenta una pieza | INV-08 | 2 | 90 |
| Conexión ausente cae al origen sin motivo | INV-09 | 10 | 82 |
| Bloque ausente sin motivo | INV-09 | 8 | 84 |
| Cantidad distinta de 1 aceptada | INV-10 | 3 | 89 |
| Placas encimadas aceptadas | INV-10 | 1 | 91 |
| Placa por encima del tope aceptada | INV-10 | 1 | 91 |
| Arreglo doble dibujado como simple | INV-10 | 4 | 88 |
| La placa reforzada se queda en el alma | INV-19 | 4 | 88 |
| Placa a caballo aceptada | INV-19 | 1 | 91 |
| Planta sin colapsar tramos iguales | INV-20 | 4 | 88 |
| Planta: lado B sin espejear | INV-20 | 3 | 89 |
| X de planta distinta aceptada | INV-26 | 1 | 91 |
| La puerta permite una estructural que no resuelve | INV-27 | 1 | 91 |
| Reestampado por la lectura por defecto | INV-14 | 1 | 91 |
| Tras revertir | — | 0 | 92 |

Valores de referencia de la Proposal §3.3, calculados desde las filas del catálogo: travesaño 32.632 in entre barrenos y 34.132 de
corte; diagonal 51.622 y 53.122. Poste reforzado de 3 in: troquel a 7.32 in de la cara exterior (§3.5).

## 15. G1 — selectores y entradas de sistemas (INV-03, INV-15, 2026-11-29)

- **INV-03**, commit `9abfada8`, solo pruebas. MEASURED antes del commit: Core 14 de 14; UI focal
  (`FormedSelectorIdentityUiTests` y `RackFrameConfiguratorViewModelTests`) 15 de 15.
  MEASURED después del commit, por sabotaje del reparto del catálogo, filtro de 70 pruebas:

| Sabotaje | Fallan | Pasan |
|---|---|---|
| Sin sabotaje | 0 | 70 |
| Postes estructurales a la lista legada | 10 | 60 |
| Celosías estructurales a la lista legada | 7 | 63 |
| Placas base estructurales a la lista legada | 6 | 64 |
| Poste estructural con `LONGITUD` también en planta (INV-21) | 2 | 68 |
| Tras revertir | 0 | 70 |

- **INV-15**, commit `ce8d25c0`, solo pruebas: una por fila de la tabla de la Proposal §6. MEASURED antes del commit: 9 de 9.
  La fila de `RACKEDITAR` queda cubierta en G1 por la lectura por defecto (INV-16a); su aviso es de G2 (INV-16b).

## 16. G1 — invariante → prueba, y lo que el Coordinador debe revisar

| Invariante | Clase de prueba |
|---|---|
| INV-01 | `FormedHeaderCharacterizationTests` |
| INV-02, INV-04, INV-23 | `StructuralCatalogTests`, `ShippedCatalogIntegrityTests` |
| INV-03 | `FormedSelectorIdentityTests`, `FormedSelectorIdentityUiTests` (UI) |
| INV-05, 06a, 07, 08, 09, 10, 19, 20, 21, 26 | `StructuralCabeceraResolverTests`, `CatalogManifestGuardTests` |
| INV-06a, INV-18 | `StructuralElevationsTests` |
| INV-11, 12, 16a, 28 | `StructuralHeaderPersistenceTests` |
| INV-13 | `StructuralHeaderAuthoredTests` |
| INV-14, 25, 27 | `StructuralLooseCabeceraTests`, `StructuralHeaderAuthoredTests` |
| INV-15 | `StructuralSystemEntriesTests`, `StructuralHeaderPersistenceTests` |
| INV-22 | `FormedPersistenceCharacterizationTests` |

Quedan para G2 por el Freeze: INV-06b, INV-16b, INV-17, INV-24 y la matriz OV.

Decisiones de implementación dentro del Freeze, para la revisión del Coordinador:

1. **BOM «por lado».** La Proposal §3.8 dice «horizontal y diagonal por largo de corte y por lado». `BomLine` no tiene lado, así
   que el BOM cuenta piezas físicas por lado («Ambos» son dos) y las agrupa por categoría, perfil y largo de corte. No hay una línea
   por lado.
2. **Categoría nueva del BOM:** «Placa de celosía», entre «Placa base» y «Horizontal».
3. **`PushBackEditableStateOwnership.cs`** (§11): archivo fuera de la escritura prevista de la Proposal §10.
4. **Cabecera desnuda estructural.** La entrada de cabecera suelta y el comparador aceptan también una cabecera estructural sin
   envoltorio. No hay ranura con la que deba coincidir; ningún escritor del producto la produce.
5. **Selectivo.** Su almacén no convierte las cabeceras anidadas, así que rechaza una estructural con una comprobación explícita.
6. **Catálogo nulo en la vía del handler.** `HandlerBlockedReason` normaliza un catálogo nulo a uno vacío, como ya hacía para Push
   Back; con un catálogo vacío una estructural no resuelve y se bloquea con su motivo.
7. **Texto de la placa a caballo.** El motivo es «Una placa M queda a caballo del final del refuerzo (…): modifica la altura del
   refuerzo o el claro entre placas M.», con las palabras del Owner literales al final.
8. **Paneles de cierre.** Llevan diagonal los paneles entre placas del arreglo; los que acaban en la placa intermedia o en la de
   cierre, no (Proposal §3.6).
9. **Plantilla de 240 in.** Con la regla congelada salen placas en 228 y 234 in, a 1 in una de otra (decisiones §10). Avisado al
   Owner; sin respuesta todavía.
10. **`DeepCopy`.** Lee su propia ida y vuelta por la lectura de cabecera suelta, que es la que conserva la construcción.
11. **Guías.** No se tocó ninguna guía: la Proposal §11 las asigna a G2.

Pendientes ajenos a G1 que siguen abiertos: el CI rojo de `a65e39a3` (§8) y el punto (4) de AR-22 (decisiones §8.7).

## 17. G1 — evidencia sobre el commit de cierre candidato (2026-11-29)

Commit `7962cb8f20d6342e87ecb9c7a3416c579d826f0b`. Orden seguido: commit, árbol limpio, evidencia local, push de la punta y CI
([INITIATIVE_LIFECYCLE](../../INITIATIVE_LIFECYCLE.md) §7, punto 6). Estos hechos son posteriores a ese commit y por eso se registran
en el siguiente.

- MEASURED, **Core Full local**: 20392 pruebas, 19989 pasan, 0 fallan, 403 omitidas; 347 s; SDK 8.0.423. Árbol limpio al empezar y
  al terminar.
- MEASURED, **build Debug** de `RackCad.UI` y de `RackCad.Plugin`: 0 errores y 0 advertencias, con AutoCAD cerrado.
- MEASURED, **UI focal** (`FormedSelectorIdentityUiTests`, `RackFrameConfiguratorViewModelTests` y las clases con «Cabecera» en
  su nombre): 121 seleccionadas, 121 pasan. La suite completa de UI no se corrió en local (LC-UI): la corre el CI.
- MEASURED: `origin/main` sigue en `a0e12832`, la base del reclamo. No hubo rebase.
- MEASURED, archivos tocados desde la base: 33 de `src/RackCad.Application`, 4 de `src/RackCad.Domain`, 1 de `src/RackCad.Plugin`
  (`KindHandlers/CabeceraKindHandler.cs`), 15 de `tests/RackCad.Tests`, 1 de `tests/RackCad.UI.Tests` y 7 de `assets/catalogs`. De
  la lista de parada de la Proposal §10 no se tocó ninguno; de los archivos calientes, solo los catálogos y la fila propia del
  ROADMAP.
- **CI de `push` de `7962cb8f`**, rama `feature/cabecera-estructural-atornillada`, corrida `46324389387`: terminada en verde, con evento push y sus cuatro jobs requeridos en success: Tests (Domain + Application), UI Tests, Build UI y Build Plugin without AutoCAD.

**Estado del gate.** G1 está implementado y con su evidencia. **No está cerrado:** el punto 5 de LIFECYCLE §7 pide que el
Coordinador revise el diff contra el Freeze, los hallazgos y las desviaciones (§16). G2 no está autorizado.
