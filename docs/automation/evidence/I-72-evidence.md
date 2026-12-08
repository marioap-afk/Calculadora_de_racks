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

## 18. G2 — apertura y aviso de `RACKEDITAR` (INV-16b, 2026-11-29)

- Apertura: [decisiones](../decisions/I-72.md) §11, commit `ed8f5de8` (solo documentos). Sesión medida con `get_session("self")`:
  modelo `claude-fable-5-2`, effort `xhigh`.
- **RED**, commit `0faa283b`: superficie sin comportamiento (`LooseCabecera.ClassicEditNotice` devuelve nulo) y pruebas. MEASURED,
  clase `StructuralLooseCabeceraTests`: 37 seleccionadas, 4 fallan (los tres casos del predicado y la guarda del handler) y 33
  pasan.
- **GREEN**, commit `339ef3c0`: el predicado da el aviso cuando el diseño se lee por la entrada de cabecera suelta como
  estructural; `CabeceraKindHandler.Edit` lo escribe en la línea de comandos y sale antes de `EditCabecera`. MEASURED: 46
  seleccionadas, 46 pasan (cabecera suelta, guarda de la población y guardas del kind handler). Build Debug del Plugin: 0 errores
  y 0 advertencias.
- Texto del aviso: «Esta cabecera es estructural atornillada: se edita en la ventana RackCad (comando RACKCAD), no en el editor
  clásico.» Con una formada, o con un diseño que no se puede leer, no hay aviso y el camino clásico sigue como antes.

## 19. G2 — reglas del editor (INV-24, Application, 2026-11-29)

- **RED**, commit `bade9a14`: superficie sin comportamiento en `CabeceraDraftEditor` y la clase `StructuralCabeceraEditorTests`.
  MEASURED: 54 seleccionadas, 51 fallan y 3 pasan (los controles de la formada).
- **GREEN**, commit `1100b6aa`. MEASURED: `StructuralCabeceraEditorTests` 54 de 54; Core focal (clases `Structural*`,
  `FormedSelector*`, `CabeceraDoor*`, `FormedHeader*` y `FormedPersistence*`) 2694 de 2694; UI focal de cabecera 121 de 121, las
  mismas que en el cierre de G1: el editor de la formada no cambió.
- Lo que fijan las pruebas, con el marco de referencia de 132 in (placas en 8, 52, 96, 110 y 126; placa de 5 in):

| Regla de la Proposal §5.1 | Prueba |
|---|---|
| El alto no se recalcula al abrir, al descartar ni tras una escritura | `OpeningAStructuralCabeceraDoesNotRecalculateItsHeight`, `NoWriteThatMovesAddsOrRemovesAHorizontalChangesTheHeight`, `TheHeightSurvivesDiscardAndTheWrittenBaseline` |
| Escribir otro alto regenera con la regla de la estructural (120, 104 y 100 in de la tabla del §3.6) | `WritingAnotherHeightRegeneratesFromTheTemplateWithTheRuleOfTheStructural` |
| Una placa por encima del tope: «Elevación», «Desplazar», «Claro», «Agregar panel arriba» y «Duplicar arriba» se rechazan y no cambian nada | `AnOperationThatLeavesAPlateAboveTheTopIsRefusedAndChangesNothing`, 5 casos |
| Dos placas a menos de `h`: las cinco anteriores y «Dividir en dos» | `AnOperationThatLeavesTwoPlatesCloserThanAPlateHeightIsRefusedAndChangesNothing`, 6 casos |
| El claro mínimo es el alto de la placa; exactamente `h` se acepta | `TheMinimumClearIsTheHeightOfTheLatticePlateAndExactlyThatMuchIsAccepted` |
| El cambio de tipo deja las piezas de la plantilla y conserva alto, profundidad y nombre | `ChangingTheTypeToStructural…`, `ChangingTheTypeBackToFormed…` |
| El tipo solo existe en la cabecera suelta | `InsideARackTheTypeDoesNotExistAndAStructuralCabeceraIsNotOpened` |
| «Comprobación» muestra los motivos del resolvedor y no los avisos de troquel | `ComprobacionIsEmpty…`, `ComprobacionShowsTheReasonsOfTheResolverAndTheyBlockTheOutput`, `APlateStraddling…` |
| Lo no soportado se rechaza al escribir (§6) | `AWriteTheStructuralDoesNotSupportIsRefusedAndChangesNothing`, 19 casos |

## 20. G2 — puerta de la ventana (2026-11-29)

- **RED**, commit `62f55964`: clase `StructuralCabeceraDoorTests`. MEASURED: 6 seleccionadas, 4 fallan y 2 pasan (ranura y
  construcción que no coinciden, y la formada con los mismos bytes).
- **GREEN**, commit `1e8566a0`: `AnswerForOpen`, `PlanApply` y `CabeceraDesignRead.Header` leen por la entrada de cabecera
  suelta. MEASURED: 71 seleccionadas, 71 pasan (puerta, entradas de sistemas y frontera de persistencia).

## 21. G2 — campos y alzado de la ventana (INV-06b, INV-17, INV-24 UI, 2026-11-29)

- **RED**, commit `7b3cdf01`: clase `StructuralCabeceraEditorUiTests` y la propiedad `CabeceraElevationRow.HasPlates` sin valor.
  MEASURED: 13 seleccionadas, 11 fallan y 2 pasan (el contexto embebido y la escritura de una que resuelve).
- **GREEN**, commit `7875e224`. MEASURED: `StructuralCabeceraEditorUiTests` 14 de 14, con una prueba más de la vista con WPF real;
  antes de añadirla, UI focal de cabecera 174 de 174.
- INV-06b: `TheAlzadoDrawsTheDiagonalFromTheRightPostAndAlternatesAsTheResolverDoes` compara lo que dibuja el alzado con el
  miembro del modelo resuelto, panel por panel, y con una formada como control.
- INV-17: `AFormedCabeceraOfItsOwnOffersTheTypeAndNoneOfTheStructuralFields`, `InsideARackThereIsNoTypeAndNoStructuralField` y
  `AStructuralCabeceraShowsItsFieldsInEveryTab`. En una formada y dentro de un rack las claves, las listas y los textos son los
  de antes.
- Las cinco notas fijas del XAML que explican una regla pasan a enlazarse; para una formada devuelven el mismo literal, y la
  prueba de la vista lo compara.
- La suite completa de UI no se corrió en local (LC-UI): la corre el CI.

## 22. G2 — cableado del dibujo y canal de fallo (2026-11-29)

Commit `4b57bbdb`. AutoCAD no corre en las pruebas: lo que se fija es el texto del Plugin, y el comportamiento se observa en el
smoke.

- **Orden real de esta pieza:** el código se escribió antes que sus guardas, como el resolvedor en §14. El RED se midió después,
  con las guardas puestas y los cambios del Plugin retirados con `git stash`: 37 seleccionadas, 9 fallan y 28 pasan. Con los
  cambios de vuelta: 37 de 37.
- MEASURED: guardas de fuente del repositorio (clases `*GuardTests`, `*SourceGuard*`, `CabeceraDoor*`, `UpdateAllRunTests` y las
  de la población y de unidades): 2643 seleccionadas, 2608 pasan, 35 omitidas y 0 fallan. Build Debug del Plugin: 0 errores y 0
  advertencias, con AutoCAD cerrado.
- **Guarda actualizada a conciencia** (Proposal §10): `CabeceraDoorTests`, mitad de «Insertar». Pasa de tres paradas a cuatro y
  de cuatro `return` a cinco; el primer redibujo es ahora el primero de cualquiera de las dos construcciones. La prueba conserva
  su control positivo y gana uno para la parada nueva.
- Guardas nuevas, `StructuralCabeceraDrawingGuardTests`: la compuerta va después del preflight y antes de cualquier redibujo y de
  la cola de vistas; una sola autoridad del Plugin llama al resolvedor; la compuerta escribe el motivo; el lote de vistas se
  bloquea en su puerto de resolución; la proyección tiene bloqueo de salida; los métodos de los servicios de dibujo que usan
  Selectivo y el clásico no despachan; y `RackCabeceraCommands.cs` no conoce la estructural.

## 23. G2 — guías (2026-11-29)

Commit `4bd979ad`, solo documentos: guía nueva [cabecera-estructural-atornillada.md](../../guias/cabecera-estructural-atornillada.md)
y secciones o enlaces en `generacion-cabecera-lateral.md`, `catalogos-y-plantillas.md`, `modelo-de-datos.md`, `glosario.md` y
`validacion-manual-autocad.md`.

## 24. G2 — ronda del Candidato sobre `9fbdce93f27c86e2ca9d89f96024d2b8c8bce8a0` (2026-11-29)

`9fbdce93` es el último commit que toca producto o pruebas. Lo que la rama lleva después es documental y no cambia el binario.
Base `origin/main` `a0e12832`, sin avance (fetch del 2026-11-30T03:14Z): no hubo rebase.

```text
Candidate SHA:        9fbdce93f27c86e2ca9d89f96024d2b8c8bce8a0   (CANDIDATE-READY; FINAL_CANDIDATE_SHA no declarado, ver §27)
Arbol limpio:         SI   (git status --porcelain = 0 antes y despues de cada corrida contada)
SDK resuelto:         8.0.423 (%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe)
Core Full local:      PASS  20076 superadas, 0 fallos, 403 omitidas, 20479 total (5 m 40 s; termina 2026-11-30T02:20:40Z)
UI Full local:        PASS  3432 superadas, 0 fallos, 48 omitidas, 3480 total (2026-11-30T02:52:33Z-03:06:54Z, 862 s)
Debug UI build:       PASS  0 errores, 0 avisos
Debug Plugin build:   PASS  0 errores, 0 avisos (DLL de 2026-11-30T02:22:51Z)
CI exact SHA:         GREEN  run 46340470024, event=push, ref=refs/heads/feature/cabecera-estructural-atornillada,
                      head_sha=9fbdce93, attempt 1: Tests (Domain + Application), UI Tests (WPF controls, net8.0-windows),
                      Build UI y Build Plugin without AutoCAD en success
Owner validation:     required; pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json)
                      SHA-256 B56D4A219DBA69C9EEE558446E8010EB3F757E5F8AC857EC0F86CE358A65501D
```

- La biblioteca es la misma de §4: mismo SHA-256, modificada por última vez el 2026-11-29 13:08:45 (hora local).
- Una Core Full anterior, sobre `4b57bbdb`, **no cuenta**: dio 1 fallo, `PushBackCabeceraInsertedViewDesignTests`, una guarda que
  fijaba dos llamadas a `BuildCabeceraPayload` en la mitad de «Insertar», que ahora tiene cuatro (dos por vista, una por
  construcción). Se actualizó a conciencia en `9fbdce93`, con una afirmación más: los dos redibujos de la estructural.
- **Error de operación del Ejecutor:** mientras esa corrida seguía en marcha se lanzó por error un segundo `dotnet test`. Se
  detuvieron sus procesos en el momento. La corrida contada, la de `9fbdce93`, corrió sola.
- MEASURED, archivos tocados desde la base (`a0e12832..9fbdce93`): 35 de `src/RackCad.Application`, 4 de `src/RackCad.Domain`, 6
  de `src/RackCad.Plugin`, 3 de `src/RackCad.UI`, 20 de `tests/RackCad.Tests`, 2 de `tests/RackCad.UI.Tests`, 7 de
  `assets/catalogs` y 21 documentos. En G2 (`7962cb8f..9fbdce93`): 3 de Application, 6 del Plugin, 3 de UI, 6 y 1 de pruebas y 9
  documentos.
- MEASURED: de la lista de parada de la Proposal §10 no se tocó ninguno. De los archivos calientes, los catálogos (G1), la fila
  propia del ROADMAP (G0) y `RackCabeceraCommands.Door.cs` (G2, un solo agente).

Identidad de lo que se entrega para validar:

```text
DLL Debug:             <worktree>\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
InformationalVersion:  1.0.0+9fbdce93f27c86e2ca9d89f96024d2b8c8bce8a0
SHA-256 del DLL:       F1A657550BC15FB5F510799EC5EB3BBB144FEDCF9BC39BFCA438BBCE4A288234   (498176 bytes)
RackCad.UI.dll:        1.0.0+9fbdce93…  SHA-256 D7ECE47B102EB4EE6A5612BDFB3389387898BDAA074881C893FB15178E3A4A81
RackCad.Application:   1.0.0+9fbdce93…  SHA-256 9F2F5C06109FCCEE99016EF24732E5A675BCCF78FAC8F1B4C7C3F278A0DDD37C
RackCad.Domain:        1.0.0+9fbdce93…  SHA-256 3DF9A1C11E4700A4781DAC99CE8E4AC0572BF9658F747D5C2D9125FC968596FA
AutoCAD:               AutoCAD 2025, R25.0.171.0.0 (acad.exe)
```

`<worktree>` es el worktree de la rama `feature/cabecera-estructural-atornillada` en la máquina del Owner. Los hashes se midieron
antes del smoke y después de él y de la UI Full: son los mismos.

## 25. G2 — smoke técnico en AutoCAD sobre `9fbdce93` (2026-11-29, ejecutado por el Ejecutor)

El Owner pidió al Ejecutor el acceso a AutoCAD para hacer el smoke. **No es la aceptación del Owner**: Owner Validation sigue
`pending` hasta su confirmación explícita.

```text
Fecha y zona:          2026-11-29, 20:23-20:46 y 21:07-21:13 hora local (UTC-6)
Operador:              Ejecutor I-72 (Claude, sesión de escritorio): órdenes por COM y control de pantalla de AutoCAD
Commit:                9fbdce93f27c86e2ca9d89f96024d2b8c8bce8a0, árbol limpio
DLL cargado:           <worktree>\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll (NETLOAD, «Load Once»)
InformationalVersion:  1.0.0+9fbdce93f27c86e2ca9d89f96024d2b8c8bce8a0 (antes y después del smoke)
SHA-256 del DLL:       F1A657550BC15FB5F510799EC5EB3BBB144FEDCF9BC39BFCA438BBCE4A288234 (antes y después)
AutoCAD:               AutoCAD 2025 R25.0.171.0.0
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg, SHA-256 B56D4A219DBA69C9EEE558446E8010EB3F757E5F8AC857EC0F86CE358A65501D
Dibujo:                D:\i72-smoke\ov-i72.dwg, nuevo desde acad.dwt, INSUNITS=1
                       SHA-256 al terminar ffc3d23a03c56e087fc49b9c37a78206029e220bc466915e4fbd38e3294f85db
Evidencia local:       D:\i72-smoke\evidencia: volcados de texto de cada paso y capturas en `capturas\`
```

- Los volcados se leen del dibujo por COM: cada referencia de bloque de la definición de la vista, con su punto, su giro, su
  `LONGITUD` y si está espejada; y el sobre RackCad de la definición (kind, vista, nombre, id y construcción).
- **Las capturas no se versionan** (repositorio público): la barra de título de AutoCAD muestra parte del nombre de una cuenta.
- No se listaron los módulos cargados en el proceso. Que el DLL cargado es el de esta rama lo acredita el comportamiento: el
  tipo de cabecera solo existe en ella.

| Paso | OV | Qué se hizo | Qué se observó | Resultado |
|---|---|---|---|---|
| S1 | OV-1, OV-2 | Cabecera nueva en la ventana; «Tipo de cabecera» a «Estructural atornillada»; insertar lateral en (0,0) y planta en (200,0) | Pregunta antes de regenerar, con lo que se pierde. Queda de 132 × 42, plantilla «Estructural CPS 3"», peralte 3 de solo lectura y 10 placas M. `RackCad ID18: COMPLETED (2/2)`; nombre automático «Cabecera 1». Lateral, 21 piezas: 2 postes de 132 (x = 0 y 42, el derecho espejado), 2 placas base, 10 placas M (x = 0.184 y 41.816; y = 8, 52, 96, 110 y 126), 5 travesaños de 32.632 (x = 4.684, a 0.5 in sobre cada placa) y 2 diagonales de 51.622: la del panel 1 sale del poste derecho, en (37.316, 12.5) con 129.21°, y la del panel 2 del izquierdo, en (4.684, 56.5) con 50.79°. Planta, 8 piezas: 2 postes, 2 placas base, 2 placas M y un ángulo por lado (y = +0.094 y −0.094) de 32.632 | PASS |
| S2 | OV-7 | `RACKEDITAR` sobre la lateral | El aviso de §18 en la línea de órdenes; no se abrió la ventana clásica | PASS |
| S3 | OV-3 | «Editar aquí»; travesaños a «Ambos lados» y diagonal del panel 1 a «Lado A»; «Actualizar» | Al abrir, el diseño es el insertado. Se redibujan las 2 vistas. El dibujo no cambia: la lateral dibuja una pieza por miembro y la planta un tramo por lado ocupado, y los dos lados ya lo estaban. El BOM sí cambia (S4) | PASS |
| S4 | OV-4 | BOM de «Cabecera 1» y `RACKBOMTOTAL` | 26 piezas: Poste 132 × 2, Placa base × 2, Placa de celosía × 10, Horizontal 34.13 × 10 y Diagonal 53.12 × 2. El total del dibujo coincide: 26 | PASS |
| S5 | OV-5 | Guardar, cerrar y reabrir; `RACKDUPLICAR` | Tras reabrir, el volcado es idéntico. La copia, «Cabecera 1 - copia», tiene id nuevo, sigue siendo estructural y tiene las mismas piezas en sus dos vistas | PASS |
| S6 | OV-8 | «Cabecera 2» con refuerzo de 60 in; después, refuerzo de 54 in | Con 60: canales de refuerzo de 60 en x = 2.82 y 39.18; placas M de 8 y 52 in en la cara plana (x = 2.82 y 39.18) y las de 96, 110 y 126 en el alma (x = 0.184 y 41.816); travesaños de 27.36 abajo (x = 7.32) y de 32.632 arriba; diagonales de 48.462 y 49.998. Con 54: «Comprobación» dice «Una placa M queda a caballo del final del refuerzo (placa a 52 in, refuerzo hasta 54 in): modifica la altura del refuerzo o el claro entre placas M.» e «Insertar con 2 vistas» queda deshabilitado con ese motivo | PASS |
| S7 | OV-5, OV-8 | «Insertar vista…» de «Cabecera 2»: planta en (300,0); BOM | `RackCad ID18: COMPLETED (1/1)`. La lateral se redibuja igual y la planta nueva tiene 14 piezas: los 4 canales, 2 placas base, 4 placas M (las dos posiciones por poste) y 4 tramos de ángulo (27.36 y 32.632 en el lado A; 27.36 y 29.996 en el B). BOM, 23 piezas, con la línea «Refuerzo» 60 × 2 | PASS |
| S8 | OV-9 | Quitar la fila `POSTE_CPS_3_X_5.21_TROQUEL_REDONDO,FIN_ALMA,LATERAL` de `connection-layout.csv` y «Actualizar» | Línea de órdenes: «…no se puede resolver: Falta la conexión FIN_ALMA de 'POSTE_CPS_3_X_5.21_TROQUEL_REDONDO' en la vista LATERAL. No se modificó ningún bloque.» La ventana dice que AutoCAD no redibujó ninguna vista. El volcado de antes y el de después son idénticos. Al reabrir el editor, «Comprobación» muestra el motivo y «Actualizar» queda deshabilitado | PASS |
| S9 | — | `RACKPROYECTAR` de la lateral de «Cabecera 1» a planta | Vista enlazada «Cabecera 1 - planta_1», mismo id, con las mismas 8 piezas que la planta original | PASS |
| S10 | OV-6 | Cabecera formada nueva, «Cabecera 3», lateral y planta | Las piezas de la formada de siempre: 11 en la lateral y 5 en la planta | PASS |
| S11 | — | «Cabecera 3»: tipo a estructural y «Actualizar» | Las dos vistas quedan iguales a las de la estructural estándar (S1), con el mismo id | PASS |
| S12 | OV-6 | «Cabecera 3»: tipo de vuelta a formada y «Actualizar» | Las piezas son idénticas a las de S10. El JSON de la formada no lleva ningún campo de la estructural | PASS |
| S13 | OV-6 | Borrador de Selectivo: la cabecera de un poste | No hay «Tipo de cabecera» y la lista «Poste» solo ofrece el poste omega | PASS |
| S14 | — | Volcado del estado final, guardado y cierre de la primera sesión | 4 cabeceras lógicas y 9 definiciones de vista; `DBMOD=0` | PASS |
| S15 | OV-6 | Segunda sesión. Borradores nuevos de Dinámico, de Push Back y de cabecera formada en la ventana; `RACKEDITAR` sobre «Cabecera 3», que es formada | Dinámico: el editor no tiene lista de postes ni editor de cabecera. Push Back: su lista «Poste» ofrece solo el poste omega. Cabecera formada: «Plantilla» ofrece «Estándar (3 paneles)», «Compacta (2 paneles)» y «Alta (4 paneles, X)», y «Poste» solo el omega. `RACKEDITAR` sobre la formada abre el configurador clásico, como antes; sus listas ofrecen las mismas tres plantillas y solo el poste omega. Se cerró con «Cerrar», sin escribir | PASS |
| S16 | — | «Duplicar» de un borrador de cabecera pasado a estructural; «Descartar» de la copia | La copia, «Borrador 4», es estructural, con las mismas placas M y los mismos lados, y queda «Modificado». Su «Descartar» la devuelve a la formada con la que se abrió su original | PASS |

- **S8, cómo se hizo:** la fila se quitó de la copia de salida del catálogo (`bin\Debug\net8.0-windows\catalogs`), no del archivo
  versionado. Al terminar se restauró: su SHA-256 vuelve a ser el del archivo versionado
  (`B0CE2C0EA37188694CA24FB28B350B855D9192FEFF2BF9CDD89192004A5F9217`) y el worktree siguió limpio.
- **S10 a S12:** el sobre de «Cabecera 3» creció 9 caracteres tras la ida y vuelta: `StandardBaselineId` pasa de `STD-3P` a
  `TEMPLATE-STD-3P`. Lo hace cualquier regeneración desde una plantilla, también en `main`; no es un campo de I-72.
- **OV-6, lo que el smoke no cubre:** «una cabecera formada existente se dibuja igual» se observó con una formada dibujada por
  este mismo DLL, no con una dibujada por `main`. La igualdad con `main` la fijan las pruebas de INV-01 y de INV-22.
- **Segunda sesión (S15 y S16):** mismo DLL y mismo dibujo, después de la UI Full de §24. No escribió nada: `DBMOD=0` y el
  SHA-256 del dibujo es el mismo que al terminar la primera. Los cuatro borradores de prueba se descartaron. Los dos primeros
  `NETLOAD` fallaron («Unable to load») porque el Ejecutor escribió mal la ruta; no cargaron nada. El tercero cargó con «Load
  Once».
- AutoCAD se cerró con `QUIT` las dos veces, con `DBMOD=0`.
- Comprobado sobre los volcados guardados: S3 y S5 son iguales; el de antes y el de después de S8 son iguales; la planta de S9 es
  igual a la original; S10 y S12 son iguales; S11 es igual a S1; la copia de S5 es igual a su original.

**Smoke técnico: satisfactorio.** Owner Validation: **pending**; OV-1…OV-9 se presentan al Owner para su ejecución o aceptación.

## 26. G2 — invariante → prueba, y lo que el Coordinador debe revisar

| Invariante | Prueba | Observado además en el smoke |
|---|---|---|
| INV-06b | `StructuralCabeceraEditorUiTests.TheAlzadoDrawsTheDiagonalFromTheRightPostAndAlternatesAsTheResolverDoes` | S1 |
| INV-16b | `StructuralLooseCabeceraTests` (predicado, guarda del kind handler y control positivo) | S2 |
| INV-17 | `StructuralCabeceraEditorUiTests` (tres pruebas, §21) y `StructuralCabeceraEditorTests.InsideARack…` | S1, S13 y S15 |
| INV-24 | `StructuralCabeceraEditorTests` (54) y `StructuralCabeceraEditorUiTests` (14) | S1, S6, S10 a S12 |
| Canal de fallo (Proposal §6) | `StructuralCabeceraDrawingGuardTests`, `StructuralCabeceraDoorTests`, `CabeceraDoorTests` | S6 y S8 |

Decisiones de implementación dentro del Freeze, para la revisión del Coordinador:

1. **«Resolver una vez» con memoria por instancia.** `StructuralCabeceraDraw` guarda la resolución por instancia de
   `RackFrameConfiguration` (`ConditionalWeakTable`). La compuerta, los redibujos y la cola de vistas usan la misma resolución, sin
   cambiar las firmas que fija `CabeceraDoorTests`. Las llamadas de la formada quedan literales, como pide A-4 de la Proposal.
2. **«Inicio de la celosía» regenera**, igual que «Alto»: pregunta antes y enumera lo que se pierde.
3. **La regla de colocación rechaza lo que añade un problema**, no lo que ya estaba. Un marco que ya tenía una placa mal puesta se
   puede reparar paso a paso; sus motivos siguen en «Comprobación» y bloquean la salida.
4. **Tres escrituras no pasan por la regla de colocación:** «Restaurar», «Igualar lados» y el cambio de «Placa de celosía». Lo que
   dejen mal sale en «Comprobación» y bloquea «Actualizar» e «Insertar».
5. **Solo lectura en la estructural:** punto de montaje de la placa base, peraltes de poste y de placa, cantidad de horizontales
   (1) y los campos de conexión. Los arreglos se limitan a «Sin celosía» y «Diagonal simple». Lo demás no soportado se rechaza al
   escribir (§19).
6. **El cambio de tipo conserva el alto y la profundidad del borrador** (Proposal §5.1). El 240 × 42 de la plantilla no se usa al
   cambiar de tipo: una cabecera nueva pasa a estructural con el 132 × 42 que traía. Para 240 in se escribe «Alto».
7. **Dos guardas actualizadas a conciencia:** `CabeceraDoorTests` (§22) y `PushBackCabeceraInsertedViewDesignTests` (§24).
8. **Guardas del Plugin escritas después del código** (§22), con el RED medido después.
9. **Texto que no se tocó.** La oferta «Editar aquí» de la ventana dice que `RACKEDITAR` sigue siendo el configurador clásico. Con
   una estructural, `RACKEDITAR` da el aviso de §18. El texto vive en `RackCadWindowView.xaml`, que es de la lista de parada.
10. **«Duplicar» de un borrador.** `RackCadWindowViewModel.Cabecera.cs` (lista de parada) lee la base del borrador por la lectura
    por defecto. Hoy la base de un borrador nuevo es siempre la formada de «Nuevo», así que no falla. No hay prueba de ventana de
    «Duplicar» con un borrador estructural; el smoke lo observa (S16).
11. **Observaciones del smoke que no son de I-72:** `StandardBaselineId` pasa de `STD-3P` a `TEMPLATE-STD-3P` al regenerar desde
    una plantilla, también con la formada y ya en `main`; el bloque de la placa base muestra su `LONGITUD` por defecto, porque el
    resolvedor no le pone ninguna; AutoCAD tenía `FILEDIA=0` al empezar y no se cambió.

Pendientes que no decide el Ejecutor y siguen abiertos:

- La plantilla de 240 in deja placas en 228 y 234 in, a 1 in una de otra (decisiones §10; §16, punto 9). Sin respuesta del Owner.
- El CI rojo de `a65e39a3` (§8).
- El punto (4) de AR-22 (decisiones §8.7). El smoke muestra que una estructural que no resuelve no se inserta ni se actualiza (S6 y
  S8); añadir un escenario OV es decisión del Coordinador.

## 27. READY — estado tras G2

| Condición | Estado |
|---|---|
| READY-01 | cumplido: alcance de la Proposal V6 completo; ningún diferimiento |
| READY-02 | **pendiente**: G2 implementado y con evidencia, sin la revisión de cierre del Coordinador (LIFECYCLE §7, punto 5) |
| READY-03 | **pendiente**: los tres puntos abiertos de §26 |
| READY-04 | sin rebase que hacer hoy: `origin/main` sigue en la base `a0e12832`; se vuelve a comprobar al fijar el Candidato |
| READY-05 | cumplido sobre `9fbdce93` (§24) |
| READY-06 | **pendiente**: conformidad del Architect y del Coordinador sobre `9fbdce93` |
| READY-07 | cumplido: árbol limpio; producto en `9fbdce93` |
| READY-08 | cumplido: OV-1…OV-9 asignados a I-72 (Proposal §9) y preparados para este SHA (§25 y guía de validación §5.6) |
| READY-09 | cumplido: Freeze `8f20352f`, blob `09268af1`, sin cambios posteriores y sin A-n |

`FINAL_CANDIDATE_SHA` **no se declara** mientras READY-02, 03 y 06 estén pendientes. Si se cumplen sin cambiar el SHA, `9fbdce93`
pasa a ser el Candidato final y la evidencia de §24 y §25 vale por SHA exacto. Cualquier corrección que toque producto o pruebas
crea un SHA nuevo y hay que repetirla.

## 28. Borrador de las entradas de FOUNDATIONS que I-72 extiende (LIFECYCLE §4.1)

Texto factual para la conformidad. `docs/FOUNDATIONS.md` no se edita hasta el commit de cierre (WORKFLOW §11.4).

- **Shared View Foundation — AUTH-13 Authored Comparators.** El puerto de `cabecera` es una entrada de cabecera suelta: acepta una
  cabecera estructural atornillada y materializa con `ToLooseCabeceraConfiguration`. La etapa cruda rechaza una ranura y una
  construcción que no coinciden; la canónica trata un «Formada» explícito como ausente y rechaza una estructural sin inicio de
  celosía. La igualdad tipada compara también la construcción, el inicio de celosía y la placa de celosía. Los otros kinds no
  cambian. Pruebas: `StructuralHeaderAuthoredTests`. Fuente: ADR-0053.
- **Shared View Foundation — AUTH-12 Block Requirements.** `RackHeaderBlockRequirementRoleClassifier` clasifica el papel nuevo
  `HeaderBlockRole.LatticePlate` como `Required`. Prueba: el censo
  `I59F2ContractTests.CT59_11_ALL_CURRENT_SOURCE_ROLES_HAVE_THE_FROZEN_TOTAL_MAPPING`, que recorre todos los papeles.
- **Computed Parameters & Project Summary.** La fila de `cabecera` del lector de diseño (`RackMetricDesignReader`, D-26) lee por
  `DeserializeLooseCabecera`, así que una estructural cuenta en la población. `RackOutputVerdict` (D-27) gana la rama de
  `cabecera`: un diseño que se lee como estructural se resuelve y da `Allow`, `Deny` con el motivo o `Undetermined`; una formada o
  un diseño ilegible siguen en `Allow`. La puerta sigue siendo la única composición y el handler de cabecera delega en ella.
  Pruebas: `StructuralLooseCabeceraTests` y `StructuralHeaderAuthoredTests`. Fuente: ADR-0053.
- Persistencia: la ranura `StructuralHeader` y la frontera entre la lectura por defecto y la de cabecera suelta son de I-72 y no
  crean una fundación: no hay consumidor fuera de la iniciativa.

## 29. Recuperación y pendientes de la ronda inicial

- Al retomar el 2026-12-02, el checkout principal y el worktree de I-72 estaban limpios. Punta local y remota de la rama `21758bf54ffcd02d8eb809ccc0a887cb79f8a80b`, `origin/main` en `a0e12832f636eebf8787171d81db420641a67561`. Reflog y stash sin trabajo de cierre pendiente. La revisión final del Architect de la sesión anterior terminó por límite de ejecución, sin dictamen. El `AGREED` de la revisión de diseño de §7 sigue vigente.
- La frase introductoria de §24 sobre el binario queda rectificada: el DLL lleva el SHA en `InformationalVersion`. Un build de `21758bf5` llevaría ese SHA. Las pruebas, builds y smoke de §§24–25 identifican `9fbdce93f27c86e2ca9d89f96024d2b8c8bce8a0`.
- **240 in:** decisión del Owner registrada en decisiones §12. La expectativa de las placas de 228 y 234 in está en `StructuralElevationsTests.TheHeightOfTheShippedTemplateClosesSixInchesAboveItsLastArrayPlate`.
- **CI histórico:** [Corrida 46311965331](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/46311965331), `event=push`, rama `refs/heads/feature/cabecera-estructural-atornillada`, `head_sha=a65e39a3a75925be9e9c8a264c27187f4bff92dd`. El intento 1 conserva los seis fallos de binding de §8. Se relanzó únicamente el job UI `141500150417`. En el intento 2, [UI `143659501180`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/46311965331/job/143659501180) terminó en `success` el 2026-12-02 12:16:22 UTC−6 (3,417 superadas, 0 fallos, 48 omitidas, 3,465 total). Los otros tres jobs conservaron sus ejecuciones originales. Clasificación: fallo intermitente de UI observado sobre el mismo SHA. La causa del binding queda sin demostrar. Se cierra la decisión histórica.
- **AR-22 (4) — smoke técnico PASS, 2026-12-02 11:55–11:56 UTC−6.** Sesión aislada de AutoCAD 2025 R25.0.171.0.0. `NETLOAD` con aprobación «Load Once» del Owner sobre una copia idéntica del DLL de §24, con los hashes de Plugin, UI, Application y Domain comprobados. Se usó la misma biblioteca de §24. El DWG de prueba se copió de §25 y contenía cuatro cabeceras, incluida una formada y una estructural reforzada.
  - **Control:** `RACKBOMTOTAL` mostró 4 racks, 4 copias y 86 piezas. Se retiró solo la fila `POSTE_CPS_3_X_5.21_TROQUEL_REDONDO,FIN_PATIN,LATERAL` de la copia aislada del catálogo. El resolvedor pide esa conexión cuando hay refuerzo.
  - **Caso de fallo:** el comando informó «sin total del dibujo: 1 rack tiene un problema que impide cotizarlo». RackCad indicó «Sin total», identificó a «Cabecera 2» y la conexión `FIN_PATIN` ausente en LATERAL. Los otros tres racks siguieron en el inventario. La tabla del total quedó vacía y Excel y CSV deshabilitados.
  - Se restauró el CSV aislado a SHA-256 `B0CE2C0EA37188694CA24FB28B350B855D9192FEFF2BF9CDD89192004A5F9217`. Los dos DWG conservan SHA-256 `FFC3D23A03C56E087FC49B9C37A78206029E220BC466915E4FBD38E3294F85DB`. Bitácora local `D:\i72-smoke\ar22-20261202\autocad-command.log`. El paso acredita el SHA de §§24–25. Owner Validation sigue pendiente.

## 30. Conformidad de la ronda inicial

**Architect: NON-CONFORMING** sobre `9fbdce93f27c86e2ca9d89f96024d2b8c8bce8a0`, Proposal V6 congelada en `8f20352f`, blob `09268af19cb6adefc80bbb72a4d6893f55770c44`, ADR-0053 y decisiones §§8–12. Modo y resolución del Coordinador en decisiones §13.

- **CF-01 — REQUIRED, MATERIAL (evidencia).** `RackOutputVerdict.EvaluateCabecera` contempla `Undetermined(ResolveFailed)`. `StructuralLooseCabeceraTests` verificaba `Undetermined(CatalogUnavailable)`, y la prueba de `ResolveFailed` en `ComputedParametersPopulationTests` usaba Push Back. Quitar el manejo de excepciones de cabecera dejaba esas pruebas intactas. Faltaba el oráculo conductual de Proposal V6 §8, INV-27. Corrección autorizada en decisiones §13.
- **CF-02 — NON-MATERIAL (cronología).** §§14 y 22 registran RED posterior al código para el resolvedor y las guardas de cableado. Se conserva la secuencia y sus resultados. Para G2, las pruebas conductuales de §§18–21 sí documentan RED→GREEN sobre las obligaciones de Proposal V6 §11. Las guardas de §22 acreditan estructura y el smoke de §25 aporta la observación conductual del cableado.
- **CF-03 — NON-MATERIAL (alcance de archivo).** La fila de `StructuralHeader` en `PushBackEditableStateOwnership.cs` clasifica una ranura inactiva para el censo compartido. La lectura por defecto la rechaza. `SelectivePalletDesignStore` implementa el rechazo explícito que ya ordenan Proposal V6 §4 y §6. Véase también la precisión editorial de AR-22.
- **CF-04 — BEHAVIORAL-WITHIN-FREEZE.** Disposiciones §§16 y 26: el BOM cuenta cada lado físico con agrupación por perfil y largo de corte. El resolvedor y el lote comparten la resolución por instancia de la operación. El editor mantiene alto y profundidad al cambiar de tipo, permite reparar un problema previo por pasos y bloquea la salida mientras persistan los motivos de «Comprobación». La misma frontera protege el restamp y los sistemas. Los casos de plantilla, refuerzo, regeneración, lista de arreglos, placa base y lectura por defecto concuerdan con Proposal V6 §§2–6 y ADR-0053.
- **CF-05 — EDITORIAL.** El texto heredado de «Editar aquí» sobre `RACKEDITAR` no describe la estructural. El aviso real de INV-16b se da en el comando. El texto está en un archivo reservado por Proposal V6 §10. §26 conserva también las observaciones sobre la versión de plantilla, el valor por defecto del bloque y `FILEDIA` como hechos del smoke.
- **CF-06 — OWNER-RESERVED, resuelta.** Las decisiones de 240 in, el relanzamiento histórico y AR-22 (4) son las de decisiones §12. El cierre autorizado y la conformidad conservan sus registros propios.

## 31. Nueva ronda y evidencia

- **SHA evaluado:** `662e96481524264290b41330c2ff662d06a2af68`. Base `origin/main`: `a0e12832f636eebf8787171d81db420641a67561`. Preflight READY-04 sin rebase. La rama publicó este commit por separado para que tuviera su propia corrida.
- **CF-01:** `ComputedParametersPopulationTests.I72_INV27_CabeceraEstructuralConExcepcionDelResolverEsUndetermined` reusa el catálogo con lista que lanza y ejecuta el resolvedor de cabecera. RED con el `catch` desactivado temporalmente: 1 seleccionada, 1 fallida, `InvalidOperationException: catalogo roto` desde la enumeración de perfiles. GREEN con el código restaurado y el HEAD exacto limpio: 2,712 de 2,712 en el filtro relevante, incluida la nueva regresión. El delta desde la punta anterior es la prueba versionada.
- **Árbol y SDK:** los dos worktrees estaban limpios al comienzo y al final de sus mediciones. SDK resuelto `8.0.423`. Core se midió en el worktree de la rama y UI y los builds en el checkout separado `D:\i72-validation-662e9648` del mismo commit. Bitácoras y TRX locales en `D:\i72-smoke\ar22-20261202`.
- **Core Full local:** 20,077 superadas, 0 fallos, 403 omitidas, 20,480 total. 657 s de pared.
- **UI Full local:** 3,432 superadas, 0 fallos, 48 omitidas, 3,480 total. 945 s de pared.
- **Builds Debug de UI y Plugin:** 0 errores, 0 advertencias en ambos. Se verificaron versión y SHA-256 de los cuatro ensamblados del Plugin.
- **CI exacto:** [Corrida 46939298249](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/46939298249), intento 1, `event=push`, `ref=refs/heads/feature/cabecera-estructural-atornillada` confirmado en el log, `head_sha` de esta sección. Los cuatro jobs terminaron en `success`: Core `143669193762`, UI `143669192917`, build UI `143669193640`, build Plugin `143673179780`.
- **Cobertura:** la política de [WORKFLOW §4.5 y §11.5](../../WORKFLOW.md) conserva la comprobación de Cobertura del Candidato para el flujo de integración. El despacho de cobertura es una señal independiente del CI de rama.
- **Smoke y Owner Validation:** se conserva el historial técnico de §§25 y 29 en el SHA allí observado. Owner Validation se entrega para el SHA de esta ronda, con la identidad medida del DLL en §33.

## 32. Conformidad y READY de la nueva ronda

Identidad revisada en §31. Proposal V6 congelada en `8f20352f`, blob `09268af19cb6adefc80bbb72a4d6893f55770c44`, ADR-0053 aceptado y decisiones §§8–13. Veredictos y modo en decisiones §13.

- **INV-01…INV-04, INV-22 y INV-23:** se comprobaron los corpus de formada, los catálogos y los selectores por identidad. Ver la matriz §16.
- **INV-05…INV-10, INV-18…INV-21 y INV-26:** se comprobó el modelo resuelto contra las pruebas de placas, barrenos, largos de dibujo y corte, refuerzo, planta, manifiesto y cierre superior. INV-06b comparte `StructuralDiagonalRule` con el alzado. Ver §§13–16 y §26.
- **INV-11…INV-16, INV-25 y INV-28:** se comprobó la frontera de cabecera suelta, las lecturas de sistemas, AUTH-13, restamp, población y aviso al editor clásico. Ver §§11–16 y §26.
- **INV-17 e INV-24:** se comprobó la exclusividad del editor de cabecera suelta, las transiciones de tipo, alto y claro, y los rechazos del editor. Ver §§19–22 y §26.
- **INV-27:** CF-01 queda cubierto por §31, junto con las otras rutas de veredicto y delegación de §16. El smoke §29 documenta el caso AR-22 (4) sobre el SHA observado allí.
- **Fundaciones y alcance:** se verificó §28 contra el clasificador de papel requerido, el comparador AUTH-13 y D-26/D-27. EXP-01 A queda resuelta por ADR-0053 y las decisiones del Freeze. El diff respeta las rutas de parada de Proposal V6 §10. La prueba nueva abarca el contrato de I-72 y usa su fixture de cabecera estructural.

| READY | Dictamen |
|---|---|
| 01 | Alcance congelado completo. |
| 02 | G1 cerrado en la ronda anterior. G2 cerrado por autorización de decisiones §12 y revisión del Coordinador §13. Guías de producto versionadas en §23. |
| 03 | CF-01 corregido. Las tres decisiones de §26 están resueltas en §29 y decisiones §12. |
| 04 | Base remota y preflight comprobados en §31. |
| 05 | Focal, Core Full y CI de push propio verdes en §31. |
| 06 | Architect y Coordinador `CONFORMING` para el SHA exacto de §31. |
| 07 | Ambos worktrees limpios al medir. Punta de producto y propiedad de rama comprobadas. |
| 08 | OV-1…OV-9 asignados por Proposal V6 §9 e instrucciones preparadas en §33. |
| 09 | Identidad del Freeze verificada contra el commit congelado. Ninguna A-n. |

```text
FINAL_CANDIDATE_SHA:  662e96481524264290b41330c2ff662d06a2af68
Arbol limpio:         SI
SDK resuelto:         8.0.423
Core Full local:      PASS (§31)
UI Full local:        PASS (§31)
Debug UI build:       PASS (§31)
Debug Plugin build:   PASS (§31)
CI exact SHA:         GREEN (run 46939298249, ui-tests success; §31)
Owner validation:     pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg  SHA-256 B56D4A219DBA69C9EEE558446E8010EB3F757E5F8AC857EC0F86CE358A65501D
```

## 33. Ficha de Owner Validation

**Estado: PENDING.** Matriz de la [Proposal V6 §9](../../initiatives/I-72-proposal-v6.md#9-owner-validation), aplicada con la [guía §§3 y 5–7](../../guias/validacion-manual-autocad.md).

| Identidad para NETLOAD | Valor |
|---|---|
| SHA | `662e96481524264290b41330c2ff662d06a2af68` |
| DLL Debug | `D:\i72-validation-662e9648\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+662e96481524264290b41330c2ff662d06a2af68` |
| SHA-256 del DLL | `13EF54E2F8EF37EC53E075F4A8BE7A24C5D725AF3987E024524BC689228C0837` |
| AutoCAD | AutoCAD 2025 R25.0.171.0.0 |
| Biblioteca configurada | `D:\Base_de_datos_AutoCAD_V.0.dwg` |
| SHA-256 de biblioteca | `B56D4A219DBA69C9EEE558446E8010EB3F757E5F8AC857EC0F86CE358A65501D` |

1. Inicia una sesión limpia de AutoCAD 2025 y abre un DWG de prueba en pulgadas. Conserva una copia de un DWG previo con una cabecera formada para OV-6.
2. Antes de `NETLOAD`, comprueba `ProductVersion` con `[System.Diagnostics.FileVersionInfo]::GetVersionInfo($dll).ProductVersion` y el hash con `Get-FileHash -LiteralPath $dll -Algorithm SHA256`, donde `$dll` es la ruta absoluta de la tabla. Si la versión o el hash difieren, detén la validación. Tras cargarlo, ejecuta `RACKCAD` y confirma la biblioteca en Configuración.
3. Ejecuta la matriz y el checklist aplicable de la guía. Usa un dibujo recuperable y deja OV-9 para el final. Registra PASS/FAIL por escenario, lo observado, versión de AutoCAD, biblioteca y su hash, DLL y su hash, y veredicto explícito con fecha y zona.

| OV | Qué hacer y qué comprobar |
|---|---|
| OV-1 | «Nuevo» › «Cabecera en esta ventana» › «Estructural atornillada». Inserta la lateral del caso de 132 × 42 in. Comprueba postes, placas base, pares de placas M a 8, 52, 96, 110 y 126 in, travesaños en el troquel 1 y zigzag desde el poste derecho. |
| OV-2 | Inserta la planta de la misma cabecera. Comprueba las placas M y una instancia por tramo y lado ocupado, con lado A en +Y y B en −Y. |
| OV-3 | «Editar aquí», travesaños en «Ambos lados», diagonales en «Lado A», «Actualizar». Comprueba que las vistas ligadas conservan su identidad y se redibujan. El BOM cuenta las piezas físicas por lado. |
| OV-4 | Abre el BOM individual y ejecuta `RACKBOMTOTAL`. Comprueba cantidades y largos de corte. En la referencia, 34.132 in de corte frente a 32.632 in entre barrenos para el travesaño, y 53.122 frente a 51.622 in para la diagonal. Al cotizar un dibujo con solo la cabecera del OV-3, comprueba 26 piezas en total. |
| OV-5 | Guarda, cierra y reabre el DWG. Duplica con `RACKDUPLICAR` e inserta una vista con «Insertar vista…». Comprueba construcción, lados y placas preservados. La copia tiene identidad propia y la vista añadida queda ligada a su cabecera. |
| OV-6 | Revisa Selectivo, Dinámico y Push Back, los selectores de cabecera formada y las plantillas del clásico. Comprueba que la oferta existente sigue sin piezas ni plantillas estructurales. Abre una cabecera formada de un DWG anterior y verifica que se redibuja igual. |
| OV-7 | Ejecuta `RACKEDITAR` sobre una cabecera estructural. Comprueba el aviso que dirige a la ventana RackCad y que el clásico permanece cerrado. |
| OV-8 | Prueba refuerzo parcial de 60 in en la cabecera de referencia. Comprueba la caja de dos canales, placas a 8 y 52 in en la cara plana y las de arriba en el alma, largos distintos y la línea «Refuerzo» de 60 in. Prueba 54 in y confirma el rechazo con el motivo de la placa a caballo y el texto sobre modificar la altura del refuerzo o el claro entre placas M. |
| OV-9 | En otra sesión carga una copia idéntica de la carpeta Debug con sus DLL y catálogos. Abre «Editar aquí» y prepara un cambio válido que se pueda actualizar. En el CSV de esa copia retira la fila de `POSTE_CPS_3_X_5.21_TROQUEL_REDONDO,FIN_ALMA,LATERAL` y pulsa «Actualizar» en un DWG descartable con una cabecera estructural ya colocada. Comprueba el motivo en «Comprobación» o en la línea de órdenes y que ningún bloque cambia. Restaura el CSV de la copia al terminar. |

## 34. Ronda A-1 — claro general y recálculo a altura fija

La decisión de continuar en I-72 está en [decisiones §14](../decisions/I-72.md#14-claro-general-y-recálculo-dentro-de-i-72-2026-12-02)
y el delta en [A-1](../../initiatives/I-72-A-1.md). El Candidato y la ficha de §§32–33 quedan como historial de su ronda.
La base de esta ronda sigue en `a0e12832f636eebf8787171d81db420641a67561`. El Freeze de Proposal V6 conserva su blob original.

| Evidencia | Resultado |
|---|---|
| RED Core A1-INV-01 y A1-INV-02 | 8 seleccionadas. 6 fallan al desactivar la preparación y 2 controles de rechazo pasan. |
| GREEN Core focal | 134 de 134 durante la implementación. Core Full vuelve a ejecutar esas pruebas sobre el SHA final. Incluye claro general, panel de 70 in, altura fija, remate, persistencia, conservación de ajustes y rechazo transaccional. |
| RED WPF A1-INV-03 | 2 seleccionadas y 2 fallan al desactivar la vista previa, con la pestaña Alzado activada en la vista de prueba. |
| GREEN WPF focal | 37 de 37 en el filtro de desarrollo y 2 de 2 sobre el SHA limpio tras el RED final. Los botones reales en Alzado muestran la vista previa y ejercitan Cancelar y Aplicar en ambos tipos. |
| Core Full local | 20,085 superadas, 0 fallos, 403 omitidas, 20,488 total. Duración de ejecución informada por el runner: 11 m 45 s. |
| UI Full local | 3,434 superadas, 0 fallos, 48 omitidas, 3,482 total. Duración de ejecución informada por el runner: 15 m 2 s. |
| Build UI y Plugin Debug | 0 errores y 0 advertencias en ambos. Los cuatro ensamblados del Plugin identifican el SHA de esta ronda. |
| CI de push del SHA exacto | [Corrida 46952095617](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/46952095617), intento 1, `event=push`, `ref=refs/heads/feature/cabecera-estructural-atornillada` confirmado en el log y `head_sha` de §35. `success` en Core, UI, build UI y build Plugin. |

Core Full se ejecutó en el worktree de I-72 y UI Full y builds en `D:\i72-a1-6153766d`, con árbol limpio y SDK 8.0.423.
Los TRX de esta ronda son `A1-core-full.trx` y `A1-ui-full.trx`. Se conserva la cobertura según la cadencia de WORKFLOW §11.5.

## 35. READY y Owner Validation de A-1

**Architect y Coordinador — CONFORMING** en modo SAME-SESSION ROLE. Se revisó el delta sobre
`6153766d1f72ffce71b18d53e544b6bd1d99864a` contra Proposal V6 y la enmienda A-1. Las dos operaciones quedan en la
cabecera suelta de RackCad. Se comprueba que usan un solo plan por vista previa y que conservan alto y fondo.
Se verifica que las reglas de elevación siguen en la fábrica, que `PanelClear` conserva su campo y fallback y que cada
construcción aplica su remate. Las pruebas de la §34 comprueban el recálculo y la confirmación en WPF.
Las guardas, guías y Owner Validation del Freeze siguen aplicables al nuevo SHA. G2 queda cerrado con la enmienda.

| READY | Evidencia |
|---|---|
| 01–03 | Alcance de V6 y A-1 completo. Cierre de G2 y guías en la rama. Cero REQUIRED abiertos. |
| 04–05 | Base sin avance, evidencia local y CI exacto en §34. |
| 06–07 | Conformidad y registro de este SHA. Árbol limpio al producir la evidencia. |
| 08–09 | OV-1…OV-10 preparados para esta ronda. Freeze inmutable y A-1 versionada antes de la implementación. |

```text
FINAL_CANDIDATE_SHA:  6153766d1f72ffce71b18d53e544b6bd1d99864a
Arbol limpio:         SI
SDK resuelto:         8.0.423
Core Full local:      PASS
UI Full local:        PASS
Debug UI build:       PASS
Debug Plugin build:   PASS
CI exact SHA:         GREEN (run 46952095617, ui-tests success)
Owner validation:     pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg  SHA-256 B56D4A219DBA69C9EEE558446E8010EB3F757E5F8AC857EC0F86CE358A65501D
```

| Identidad para NETLOAD | Valor |
|---|---|
| DLL Debug | `D:\i72-a1-6153766d\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+6153766d1f72ffce71b18d53e544b6bd1d99864a` |
| SHA-256 del DLL | `C87DCFCDF8D160FAC81FF0357B32F8FF174F497E5EB455AF53DBA0FB5524836B` |
| AutoCAD | AutoCAD 2025 R25.0.171.0.0 |

1. En una sesión limpia de AutoCAD 2025, carga el DLL de esta tabla con `NETLOAD`. Verifica su ProductVersion y hash antes
   de cargar y usa la biblioteca de esta ronda. Abre RACKCAD en un dibujo de prueba en pulgadas.
2. Ejecuta los escenarios OV-1…OV-9 descritos en §33 con el DLL de esta tabla. Para **OV-10**, en cada construcción de
   132 in, cambia el claro general a 50 in y comprueba la vista previa, Cancelar y Aplicar.
   Luego selecciona P1, da 70 in a **Nuevo claro** y usa **Cambiar y recalcular arriba**. Comprueba que el poste sigue
   en 132 in y que el cierre se ajusta. Verifica motivo ante un claro imposible. Guarda, reabre y verifica el resultado.
3. Registra PASS/FAIL por escenario, fecha, observaciones y el veredicto explícito del Owner.

## 36. Ronda A-2 — canal de 4 in

La [enmienda A-2](../../initiatives/I-72-A-2.md) y [decisiones §15](../decisions/I-72.md#15-canal-de-4-in-dentro-de-i-72-2026-12-02)
registran el delta y la medición de los nuevos bloques en una copia del DWG. La biblioteca original tiene SHA-256
`AE684104001F1E424FA42AF2218E3506079E0DED9BC5E1067E29A6C1B8C8C296`. El bloque lateral de la placa conserva el largo de fábrica.
En planta se identificaron parámetros separados `PERALTE` y `LONGITUD`. El valor efectivo en AutoCAD se comprueba en OV-11.

- **RED focal:** 2 fallos de 2 seleccionadas antes de aplicar los predeterminados. **GREEN de desarrollo:** 170 de 170 en las
  suites focales de catálogo, editor y resolvedor.
- **Primer push de A-2:** `5d5eb004c16592b10fe5cc87dcba37b394e3b05e`, [corrida 46978887742](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/46978887742).
  Core registró tres fallos. Se informó al Coordinador y se corrigieron las pruebas obsoletas en la propia A-2: el censo de
  filas, la exclusión de perfiles en la formada y el caso de placa de 5 in que el guardia del manifiesto debe observar con el
  resolvedor de producción. UI y build UI en verde. El job Plugin quedó omitido por la dependencia de Core. Se cancelaron
  las suites Full locales en curso de ese SHA y la evidencia del Candidato se ejecuta en el nuevo SHA.

## 37. READY y Owner Validation de A-2

**Architect y Coordinador — CONFORMING.** Revisión en modo SAME-SESSION ROLE de `5d4921d035525ece2fee342d82d7a99a3846b71c` contra Proposal V6,
A-1 y A-2. El resolvedor y el editor comparten el predeterminado de la placa, y el manifiesto coteja el parámetro
de planta con las salidas reales de ambos perfiles. Se verificó la separación de los catálogos formados y la
conservación del arreglo de paneles. Los tres hallazgos del primer CI quedaron cerrados por las guardas corregidas.

| READY | Evidencia |
|---|---|
| 01–03 | Alcance completo de V6, A-1 y A-2. G2 cerrado. Guía actualizada y cero hallazgos REQUIRED abiertos. |
| 04–05 | Base `a0e12832f636eebf8787171d81db420641a67561` comprobada. El push del SHA exacto ejecutó los cuatro jobs requeridos en `refs/heads/feature/cabecera-estructural-atornillada`. [CI 46981172136](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/46981172136). |
| 06–07 | Conformidad de este SHA, con evidencia local de las dos suites sin filtro y los dos builds Debug. |
| 08–09 | OV-1…OV-11 preparados. Freeze inmutable y enmiendas A-1 y A-2 en secuencia. A-2 versionada en `f1434b9126f1e06f8e9c545bfb98fe5d86106bec` antes del commit de producto. |

| Evidencia local | Resultado |
|---|---|
| Core Full | 20 088 superadas, 0 fallos, 403 omitidas, 20 491 total. Duración del runner 14 m 14 s. |
| UI Full | 3 434 superadas, 0 fallos, 48 omitidas, 3 482 total. Duración del runner 37 m 49 s. |
| Builds UI y Plugin Debug | 0 errores y 0 advertencias. Los cuatro ensamblados del Plugin identifican el SHA por `ProductVersion`. |

Core Full se ejecutó en el worktree de I-72. UI Full y los builds se ejecutaron en `D:\i72-a2-5d4921d0`.
Ambos árboles estaban limpios y el SDK resuelto fue 8.0.423. Los TRX son `A2-core-full-5d4921d0.trx` y
`A2-ui-full-5d4921d0.trx`. La cobertura sigue la cadencia de WORKFLOW §11.5.

```text
FINAL_CANDIDATE_SHA:  5d4921d035525ece2fee342d82d7a99a3846b71c
Arbol limpio:         SI
SDK resuelto:         8.0.423
Core Full local:      PASS
UI Full local:        PASS
Debug UI build:       PASS
Debug Plugin build:   PASS
CI exact SHA:         GREEN (run 46981172136, ui-tests success)
Owner validation:     pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg  SHA-256 AE684104001F1E424FA42AF2218E3506079E0DED9BC5E1067E29A6C1B8C8C296
```

| Identidad para NETLOAD | Valor |
|---|---|
| DLL Debug | `D:\i72-a2-5d4921d0\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+5d4921d035525ece2fee342d82d7a99a3846b71c` |
| SHA-256 del DLL | `CE3772EB8EB060BCB8730DF2E2E862D045B73FDB9DACBCFACD4811AD20CCC168` |
| AutoCAD | AutoCAD 2025 R25.0.171.0.0 |

1. Abre una sesión limpia de AutoCAD 2025 y carga el DLL de esta tabla con `NETLOAD`. Usa la biblioteca cuya huella
   se registra arriba y un dibujo de prueba en pulgadas.
2. Ejecuta OV-1…OV-9 de §33 y OV-10 de §35 con este DLL. Para **OV-11**, parte de una cabecera estructural suelta de
   132 in con el canal de 3 in y mide la longitud de la placa en planta. Selecciona el canal de 4 in. Comprueba el ángulo
   de 2 in en travesaños y diagonales, el peralte de 5 in y la misma longitud de la placa. Comprueba el alto y las posiciones
   de los paneles. Actualiza, guarda y reabre el dibujo, y verifica el BOM. Repite la selección en un solo lado
   desde **Postes y placas** y comprueba la placa de 5 in en el lado del canal de 4 in.
3. Registra PASS/FAIL por escenario, fecha, observaciones y el veredicto explícito del Owner.

## 38. Ronda A-3 y Candidato para Owner Validation

[A-3](../../initiatives/I-72-A-3.md) retira el selector de plantilla de la cabecera estructural cuando solo hay una opción.
El estándar de catálogo sigue siendo el origen de la regeneración. El cambio de tipo y el selector de poste se probaron
en WPF hasta seleccionar CPS de 4 in. RED focal 1 de 1 por aparecer el selector. GREEN WPF 32 de 32.
El primer push `f9fb02fb38fff37cf8e8c046edbd51f088a4a914` ([CI 47007816566](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47007816566))
falló Core en la comprobación del aviso de reemplazo de piezas. Se actualizó la aserción para exigir el nuevo aviso y
comprobar que omite el nombre de la plantilla. Core focal 57 de 57. La nueva ronda acredita únicamente su SHA exacto.

**Architect y Coordinador — CONFORMING** en SAME-SESSION ROLE frente a Proposal V6 y A-1…A-3. El diff de producto
afecta los controles y textos de la cabecera suelta. Se verificaron las claves de plantilla y el comportamiento
de regeneración con el estándar. No quedan hallazgos REQUIRED de A-3.

| READY | Evidencia |
|---|---|
| 01–03 | Alcance de la cabecera suelta completo. G2 cerrado, guía de OV-11 actualizada y cero REQUIRED abiertos. |
| 04–05 | Base `a0e12832f636eebf8787171d81db420641a67561` comprobada. [CI 47009156891](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47009156891) con `event=push`, `ref=refs/heads/feature/cabecera-estructural-atornillada`, SHA de esta ficha y los cuatro jobs requeridos verdes. |
| 06–07 | Conformidad de este SHA y evidencia local de las dos suites sin filtro y ambos builds Debug. |
| 08–09 | OV-1…OV-11 preparados. Freeze inmutable y enmiendas en secuencia. A-3 se versionó en `2d081106` antes del commit de producto. |

| Evidencia local | Resultado |
|---|---|
| Core Full | 20 088 superadas, 0 fallos, 403 omitidas, 20 491 total. Duración del runner 8 m 27 s. |
| UI Full | 3 434 superadas, 0 fallos, 48 omitidas, 3 482 total. Duración del runner 11.6821 min. |
| Builds UI y Plugin Debug | 0 errores y 0 advertencias. Los cuatro ensamblados identifican el SHA del Candidato. |

Core Full se ejecutó en el worktree de I-72. UI Full y ambos builds se ejecutaron en `D:\i72-a3-9d51b7f3`.
Los dos árboles estaban limpios y el SDK fue 8.0.423. Los TRX son `A3-core-full-9d51b7f3.trx` y `A3-ui-full-9d51b7f3.trx`.
La cobertura sigue la cadencia de WORKFLOW §11.5.

```text
FINAL_CANDIDATE_SHA:  9d51b7f3b06b0f4942fce1567d08c67442dd7f16
Arbol limpio:         SI
SDK resuelto:         8.0.423
Core Full local:      PASS
UI Full local:        PASS
Debug UI build:       PASS
Debug Plugin build:   PASS
CI exact SHA:         GREEN (run 47009156891, ui-tests success)
Owner validation:     pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg  SHA-256 AE684104001F1E424FA42AF2218E3506079E0DED9BC5E1067E29A6C1B8C8C296
```

| Identidad para NETLOAD | Valor |
|---|---|
| DLL Debug | `D:\i72-a3-9d51b7f3\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+9d51b7f3b06b0f4942fce1567d08c67442dd7f16` |
| SHA-256 del DLL | `CD5280699CEEFB4B7819FEF5FB130E026E9259189C201BBD78D0D680EB913C41` |
| AutoCAD | AutoCAD 2025 R25.0.171.0.0 |

En una sesión limpia de AutoCAD 2025, carga el DLL de la tabla con `NETLOAD` y usa la biblioteca registrada.
Ejecuta OV-1…OV-9 de §33, OV-10 de §35 y OV-11 de §37 con este DLL. Añade a OV-11 el cambio de tipo a estructural
y la selección de CPS de 4 in. Verifica que «Plantilla» y «Estructural CPS 3» quedan ocultos, que aparece el perfil de 4 in,
y que «Restaurar estándar…» muestra el arreglo estándar. Cancela la restauración y continúa con las mediciones de OV-11.
Registra PASS/FAIL por escenario, observaciones y veredicto explícito del Owner.

## 39. Ronda A-4 y Candidato para Owner Validation

[A-4](../../initiatives/I-72-A-4.md) restablece el selector y registra **Estructural estándar** como arreglo de
catálogo. Al aplicar una plantilla se conservan los perfiles de ambos postes. El predeterminado estructural se
lee de `defaults.json` al cambiar de construcción. La clave `EST-CPS3` recupera la referencia de los dibujos anteriores.

RED WPF 1 de 1 por la ausencia del selector. GREEN de desarrollo con 153 pruebas focales de Core y 32 de WPF.
El primer push de A-4 pasó su CI. La revisión acotó a la estructural el texto que promete conservar ambos perfiles.
Este dictamen y la evidencia final corresponden únicamente a `fcf7675a3b52d77c752aba71d29243501922f584`.

**Architect y Coordinador — CONFORMING** en SAME-SESSION ROLE. Se revisó el diff contra Proposal V6 y A-1…A-4.
El modelo separa el perfil del arreglo y admite el archivo anterior. La prueba de cambio de plantilla conserva
ambos perfiles y las dimensiones, y verifica el arreglo de celosía sobre el canal de 4 in. La entrada estructural
rechaza una selección formada. Se conserva la regla de A-2 para la celosía y la placa asociadas al canal de 4 in.

| READY | Evidencia |
|---|---|
| 01–03 | Alcance de cabecera suelta completo. G2 cerrado, guía y pruebas de A-4 listas. Cero REQUIRED abiertos. |
| 04–05 | Base `a0e12832f636eebf8787171d81db420641a67561` verificada. [CI 47015835692](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47015835692), `event=push`, `ref=refs/heads/feature/cabecera-estructural-atornillada`, SHA exacto y cuatro jobs requeridos verdes. |
| 06–07 | Conformidad de este SHA. Core Full y UI Full locales, builds Debug y DLL identificado. |
| 08–09 | OV-1…OV-11 preparados. Freeze inmutable y enmiendas en secuencia. A-4 versionada en `6a493b2a` antes del commit de producto. |

| Evidencia local | Resultado |
|---|---|
| Core Full | 20 083 superadas, 0 fallos, 403 omitidas, 20 486 total. Duración del runner 9 min. |
| UI Full | 3 434 superadas, 0 fallos, 48 omitidas, 3 482 total. Duración del runner 10.7979 min. |
| Builds UI y Plugin Debug | 0 errores y 0 advertencias. El DLL de la ficha lleva el SHA exacto. |

Core Full se ejecutó en el worktree de I-72. UI Full y ambos builds se ejecutaron en `D:\i72-a4-fcf7675a`.
Árboles limpios y SDK 8.0.423. Los TRX son `A4-core-final.trx` y `A4-ui-final.trx`. La cobertura sigue
la cadencia de WORKFLOW §11.5.

```text
FINAL_CANDIDATE_SHA:  fcf7675a3b52d77c752aba71d29243501922f584
Arbol limpio:         SI
SDK resuelto:         8.0.423
Core Full local:      PASS
UI Full local:        PASS
Debug UI build:       PASS
Debug Plugin build:   PASS
CI exact SHA:         GREEN (run 47015835692, ui-tests success)
Owner validation:     pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg  SHA-256 AE684104001F1E424FA42AF2218E3506079E0DED9BC5E1067E29A6C1B8C8C296
```

| Identidad para NETLOAD | Valor |
|---|---|
| DLL Debug | `D:\i72-a4-fcf7675a\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+fcf7675a3b52d77c752aba71d29243501922f584` |
| SHA-256 del DLL | `5506A715B18420674EBE1D6E299DF09DF493EE620A69892269A2695902EB6357` |
| AutoCAD | AutoCAD 2025 R25.0.171.0.0 |

Abre una sesión limpia de AutoCAD 2025 y carga el DLL de la tabla con `NETLOAD`. Usa la biblioteca registrada.
Ejecuta OV-1…OV-9 de §33, OV-10 de §35 y OV-11 de §37 con este DLL. Para OV-11 verifica **Plantilla** y **Poste**
en la estructural, y que **Estructural estándar** siga seleccionado al pasar del canal de 3 al de 4 in. Si el catálogo
tiene otro arreglo, aplícalo y confirma que conserva los perfiles de ambos postes, el alto y el fondo. Verifica también
**Restaurar estándar** y las medidas de A-2. Registra PASS/FAIL por escenario y el veredicto del Owner.

## 40. Ronda A-5 y Candidato para Owner Validation

[A-5](../../initiatives/I-72-A-5.md) corrige la transición al quitar el último canal de 4 in. Los travesaños y las
diagonales que usan su ángulo predeterminado de 2 in recuperan los perfiles de la plantilla activa. Se reproducía
en **Poste** y **Postes y placas**. RED Core 2 fallos de 2 seleccionadas. GREEN de desarrollo 135 de 135 Core y
32 de 32 WPF. El modelo lateral y ambos selectores de perfil se comprueban después de cambiar el poste.

**Architect y Coordinador — CONFORMING** en SAME-SESSION ROLE frente a Proposal V6 y A-1…A-5. Se comprobó que
las dos rutas aplican la misma regla y que un solo canal de 4 in mantiene los perfiles vigentes. La transición
no regenera alturas ni paneles. Cero REQUIRED abiertos.

| READY | Evidencia |
|---|---|
| 01–03 | Alcance de cabecera suelta completo. G2 cerrado. Guía de OV-11 y regresiones actualizadas. |
| 04–05 | Base `a0e12832f636eebf8787171d81db420641a67561` verificada. [CI 47039433887](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47039433887), `event=push`, `ref=refs/heads/feature/cabecera-estructural-atornillada`, SHA exacto y cuatro jobs requeridos verdes. |
| 06–07 | Conformidad del SHA y evidencia local completa con el DLL identificado. |
| 08–09 | OV-1…OV-11 preparados. Freeze inmutable y enmiendas en secuencia. A-5 versionada en `71670285` antes del commit de producto. |

| Evidencia local | Resultado |
|---|---|
| Core Full | 20 085 superadas, 0 fallos, 403 omitidas, 20 488 total. Duración del runner 8 m 33 s. |
| UI Full | 3 434 superadas, 0 fallos, 48 omitidas, 3 482 total. Duración del runner 10.4863 min. |
| Builds UI y Plugin Debug | 0 errores y 0 advertencias. DLL marcado con el SHA exacto. |

Core Full se ejecutó en el worktree de I-72. UI Full y ambos builds se ejecutaron en `D:\i72-a5-bb531e15`.
Árboles limpios y SDK 8.0.423. Los TRX son `A5-core-full.trx` y `A5-ui-full.trx`. La cobertura sigue la
cadencia de WORKFLOW §11.5.

```text
FINAL_CANDIDATE_SHA:  bb531e150ba86b5abf0ba1c683e057792234ab9b
Arbol limpio:         SI
SDK resuelto:         8.0.423
Core Full local:      PASS
UI Full local:        PASS
Debug UI build:       PASS
Debug Plugin build:   PASS
CI exact SHA:         GREEN (run 47039433887, ui-tests success)
Owner validation:     pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg  SHA-256 AE684104001F1E424FA42AF2218E3506079E0DED9BC5E1067E29A6C1B8C8C296
```

| Identidad para NETLOAD | Valor |
|---|---|
| DLL Debug | `D:\i72-a5-bb531e15\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+bb531e150ba86b5abf0ba1c683e057792234ab9b` |
| SHA-256 del DLL | `4CE4E715C7698D919F71BE50F2E4E793EB81893E384576EA073DF5FF882A348B` |
| AutoCAD | AutoCAD 2025 R25.0.171.0.0 |

Abre una sesión limpia de AutoCAD 2025 y carga el DLL de la tabla con `NETLOAD`. Ejecuta OV-1…OV-9 de §33, OV-10 de
§35 y OV-11 de §§37–39 con la biblioteca registrada. Añade a OV-11 el ciclo 3 → 4 → 3 in desde **Poste**. Repite
volviendo a 3 in un lado a la vez desde **Postes y placas**. En **Estructural estándar** confirma 2 in con un canal de
4 in y 1½ in al quitar el último. Comprueba ambos perfiles en **Alzado**, las elevaciones y la cabecera redibujada.
Registra PASS/FAIL por escenario, observaciones y el veredicto explícito del Owner.

## 41. Ronda A-7 — correcciones a la integración en sistemas, sin Candidato

[A-7](../../initiatives/I-72-A-7.md) corrige [A-6](../../initiatives/I-72-A-6.md) tras la revisión que el Owner pidió
([decisiones §21](../decisions/I-72.md)). La base de la revisión es `fbeb1f4614f7183b635fd47f5b9c4476db0fb033`.
[ADR-0054](../../adr/0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md) nace `propuesto`. **Esta ronda no
declara Candidato.** A-6 no tenía sección de evidencia; esta es la primera de la integración en sistemas.

| Commit | Contenido |
|---|---|
| `117a7a4498253499e1d25f70b924aab89e707029` | A-7, ADR-0054 `propuesto`, decisiones §21, índice de ADR y contrato. Versionado antes del producto. |
| `2e81461ea04c1eba39d384ef4f426794b816861d` | Producto y pruebas de A-7. |

**Línea base.** Core Habitual (`Category!=Legacy`) sobre `fbeb1f46`: 20 062 superadas, 0 fallos, 403 omitidas, 20 465 total.
Duración del runner 8 m 36 s. La suite de UI **no** se corrió sobre `fbeb1f46`.

**RED y GREEN, con lo que se midió y lo que no.**

- `StructuralSystemSchemaTests` se ejecutó contra el producto de `fbeb1f46` antes de corregirlo: 32 fallos y 11 superadas de
  43 casos. Dos de los 32 fallaban por el arreglo de la prueba y no por el producto; se corrigió el arreglo.
- `StructuralRackEntryTests`, `SelectiveStructuralBeamTests`, `HeaderConstructionDispatchGuardTests` y
  `SelectiveStructuralBeamUiTests` se escribieron junto con la implementación. **No tienen corrida RED propia.**
- RED indirecto del larguero: al quitar la sustitución silenciosa del resolvedor fallaron pruebas de A-6 cuyos arreglos dependían
  de ella, seis en `SelectivePerFondoTests` y dos en `CatalogManifestGuardTests`. Ahora eligen el larguero de troquel redondo.
- Controles positivos: `TheGuardOfTheNoticeRecognizesTheHandlerOfA6AsNotGivingIt` prueba que el `Edit` de A-6 no pasa la guarda
  del aviso, y `TheCountOfTheGuardSeesABranchAndIgnoresAComment` prueba que el conteo de ramas ve una rama y no un comentario.
- Dos pruebas ajenas cambiaron de contrato con A-7 (decisiones §21): la versión futura `3.0` del piloto de Push Back y la guarda
  de texto F4-T1B del handler. Fallaron en una corrida intermedia y se ajustaron.

**Fallo heredado de A-6.** La primera corrida de UI Full sobre el árbol de trabajo dio 1 fallo de 3 487:
`RackCadSelectiveEditorTests.AChangeThatCannotBeRecomposedGoesBackToTheLastValidOneWithTheSelectionAndDoesNotTurnOffUpdate`. El
commit local `e301a866` de A-6 quitó «Poste» de «Poste y anotaciones» y la prueba lo buscaba ahí. A-7 no toca ese view model. La
causa se determinó leyendo el código y el historial, no con una corrida sobre la base. La prueba se reparó conservando su intención
y el producto no cambió por ello.

| Obligación | Pruebas |
|---|---|
| A7-INV-01 | `StructuralSystemSchemaTests`: `AStructuralRackIsWrittenOnTheStructuralLine`, `TheBuildOfMainRefusesAStructuralRack`, `NoRackWritesAnOptionalCabeceraMarker`, `AStructuralRackReadsBackOnItsLine`. |
| A7-INV-02 | `StructuralSystemSchemaTests`: `StructuralContentBelowItsLineIsRefusedInsteadOfReadAsFormed`, `ASelectivoThatLeftTheStructuralLineBehindNeverGoesBackDown`, `AWrapperThatLeftTheStructuralLineBehindNeverGoesBackDown`, `AFormedRackStaysOnTheLineItHadBeforeI72`, `AMajorAboveTheStructuralLineIsStillRefused`, `ABoundSelectivoThatBecomesStructuralMovesUpAndKeepsItsBinding`. |
| A7-INV-03 | `StructuralRackEntryTests`: `RackEditarGetsANoticeForARackWithStructuralCabeceras`, `RackEditarGetsNoNoticeForAFormedRackSoTheClassicPathGoesOnAsBefore`, `TheNoticeFollowsTheContentAndNotTheLine`, `TheHandlerGivesTheNoticeAndReturnsBeforeTheClassicEditor`. |
| A7-INV-04 | `StructuralSystemSchemaTests.TheDesignLibraryDoesNotTakeARackWithStructuralCabeceras` y `RackLibrarySourceDesignTests`. |
| A7-INV-05 | `StructuralRackEntryTests`: `OnlyABlockedOutputReasonIsADeny`, `TheHandlerDelegatesItsOutputGateAndComposesNothing`, `BelowTheStructuralLineASelectivoAndADinamicoAreAllowedWithoutBeingRead`, `AStructuralRackThatCanBeProducedIsAllowed`, `AStructuralRackWithoutACatalogIsUndetermined`, `AFormedCabeceraNextToAStructuralOneBlocksTheDinamicoWithItsReason`, `TheRawReaderTakesStructuralCabecerasOnlyOnTheStructuralLine`. |
| A7-INV-06 | `SelectiveStructuralBeamTests`, las catorce pruebas de la clase, y `SelectiveStructuralBeamUiTests`, las dos de la ventana. |
| A7-INV-07 | `HeaderConstructionDispatchGuardTests`: `TheCatalogCarriesTheStructuralTemplatesOfItsFolder`, `ASystemBuildsItsStructuralCabeceraFromTheCatalogItWasGiven`, `ATemplatesFileThatIsNotJsonLeavesTheCatalogWithoutTemplatesAndTheRestLoaded`, `NoSystemReadsTheTemplatesFileByItself`. |
| A7-INV-08 | `HeaderConstructionDispatchGuardTests`: `TheRulesOfEachConstructionAreTheOnesTheSystemsUsed`, `EachConstructionOffersItsOwnPostsAndItsOwnBasePlate`, `TheBranchesOnTheConstructionInTheSystemFilesDoNotGrow`, `TheHookAndThePitchOfTheStructuralPostAreNamedOnlyByTheAuthority`. |

Las obligaciones A7-INV-03 y A7-INV-05 se prueban en parte **sobre el texto** de los handlers del Plugin: el Plugin no se ejecuta
sin AutoCAD. Su comportamiento real queda para el smoke.

| Evidencia local sobre `2e81461e`, árbol limpio | Resultado |
|---|---|
| Core Full, sin filtro | 20 199 superadas, 0 fallos, 403 omitidas, 20 602 total. Duración del runner 8 m 22 s. |
| UI Full, sin filtro | 3 439 superadas, 0 fallos, 48 omitidas, 3 487 total. Duración del runner 10 m 14 s. |
| Build del Plugin Debug a una salida temporal | 0 errores y 0 advertencias. AutoCAD estaba abierto y bloquea el DLL del worktree. |
| CI de push | [CI 47184330751](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47184330751), `event=push`, SHA exacto y cuatro jobs verdes. |

SDK 8.0.423. El DLL de la salida temporal no se usó para ningún smoke.

**Revisión.** La revisión de A-6, las correcciones y la lectura de conformidad de A-7 son de la misma sesión (SAME-SESSION
ROLE). **No hay revisión independiente de A-7.**

**Abierto.**

- Hallazgo 3: quedan 45 ramas por tipo en 19 archivos de `Systems/`, fijadas por la guarda. No se convirtieron en una estrategia.
- Hallazgo 6: el campo «Poste» sigue siendo uno para los dos tipos. Es decisión del Owner.
- Los supuestos de decisiones §21 esperan la confirmación del Owner.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             propuesto, pendiente de aceptar
Core Full local:      PASS
UI Full local:        PASS
Debug Plugin build:   PASS (salida temporal)
CI exact SHA:         GREEN (run 47184330751)
Smoke en AutoCAD:     pendiente
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-7)
```

## 42. Ronda A-8 — un solo tipo de cabecera por rack, sin Candidato

[A-8](../../initiatives/I-72-A-8.md) simplifica la integración en sistemas: un rack usa un solo tipo de cabecera. El Owner lo pidió
al responder a la pregunta sobre ADR-0054 ([decisiones §22](../decisions/I-72.md)). La base de la ronda es
`345f458edad9d53422612a59e076df83ee74622e`, con el producto de A-7 en `2e81461e`.
[ADR-0054](../../adr/0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md) sigue `propuesto` y se revisó con esta
ronda. **Esta ronda no declara Candidato.**

| Commit | Contenido |
|---|---|
| `898c2097f1a39c1740484410d7ab524344cfb469` | A-8, ADR-0054 revisado, decisiones §22, contrato, índice de ADR y nota en el borrador de alcance de A-6. Versionado antes del producto. |
| `74dba830c7352f149fd5cacf7a9d4bbc5cb1e74d` | Producto y pruebas de A-8. |
| `7c043b431998e1c821d3984ac21932c68c0dba20` | Una prueba más: el resolvedor de Push Back en los dos sentidos. El producto es el de `74dba830`. |

**Línea base.** La de §41 sobre `2e81461e`: Core Full 20 199 superadas de 20 602 y UI Full 3 439 de 3 487, sin fallos.

**RED y GREEN, con lo que se midió y lo que no.**

- Las pruebas de A-8 se escribieron junto con la implementación. **No tienen corrida RED contra el producto de A-7.**
- La primera corrida focal de Core dio 10 fallos de 224 casos:
  - Ocho eran del arreglo de la prueba. `RackProject.ForDynamic` ya rechazaba un Dinámico mezclado al crearlo, y el arreglo
    pretendía escribirlo. El diseño mezclado del Dinámico se arma ahora a mano sobre el JSON, y
    `ADesignThatMixesTheTwoTypesIsNeverWrittenAsAFormedRack` fija ese rechazo.
  - Uno era del producto. El borrador del Selectivo daba el motivo de la lectura, «…no se lee», y no el que dice qué hacer. El
    borrador pregunta ahora la regla antes de copiar el diseño por su documento.
  - Uno destapó el hallazgo de «Restaurar layout…» de Push Back ([decisiones §22](../decisions/I-72.md)). La prueba usa la
    cabecera de una línea, que sí vuelve a la calculada.
- La segunda corrida focal dio Core 216 de 216 y UI 52 de 52.
- Control positivo de la guarda de texto. El patrón de `NoEditorOfARackOffersACabeceraTypeForOneLine` encuentra seis archivos en
  el producto de A-7 y ninguno en `7c043b43`. Se midió con `git grep` sobre los dos commits, no ejecutando la prueba contra A-7.
- La corrida previa de Core Full sobre el árbol de trabajo, antes de versionar, dio 20 197 superadas y 0 fallos de 20 600.

**Pruebas que cambiaron.** Hay veinte pruebas nuevas, dieciocho de Core y dos de la ventana. Se retiraron diez pruebas de A-6 y
A-7 que construían o editaban un rack mezclado y se reescribieron seis. El caso de datos `Structural.OneCabecera` pasó a ser
`Structural.Mixed`. Ninguna de las retiradas o reescritas existe en `main`: se comprobó comparando los nombres de los métodos de
cada archivo con los de `main`.

| Obligación | Pruebas |
|---|---|
| A8-INV-01 | `SelectivePerFondoTests.ASelectivoThatMixesTheTwoTypesIsNotResolved`, `DynamicSystemMultiViewBuilderTests.ADinamicoThatMixesTheTwoTypesIsNotResolved` y `PushBackBomTests.APushBackThatMixesTheTwoTypesIsNotResolved`. Las tres prueban los dos sentidos. |
| A8-INV-02 | `StructuralSystemSchemaTests`: `AStoredDesignThatMixesTheTwoTypesIsRefusedWithItsReason`, `AFormedCabeceraInAStructuralRackIsRefusedOnReadToo`, `ADesignThatMixesTheTwoTypesIsNeverWrittenAsAFormedRack`, `TheStoredCabeceraOfACalculatedModuleDoesNotMakeADinamicoAMixedDesign`, `AStructuralRackMadeInTheWindowIsWrittenOnItsLineAndReadsBack`. |
| A8-INV-03 | `HeaderConstructionDispatchGuardTests.NoEditorOfARackOffersACabeceraTypeForOneLine`, `StructuralCabeceraEditorTests.InsideARackTheTypeDoesNotExistAndTheCabeceraIsOfTheTypeOfTheRack`, `SelectiveStructuralBeamTests.TheCabeceraOfAPostIsOfTheTypeOfItsRack` y, en la ventana, `StructuralCabeceraEditorUiTests.InsideAStructuralRackTheCabeceraIsStructuralAndTheTypeIsNotAField`. |
| A8-INV-04 | Selectivo: `SelectiveStructuralBeamTests.TheCabeceraOfAPostIsOfTheTypeOfItsRack` y `SelectiveStructuralBeamUiTests.TheTypeOfARackDoesNotChangeWhileAPostHoldsACustomCabecera`. Dinámico: `DynamicSystemMultiViewBuilderTests.TheEditorDoesNotChangeTheTypeOfARackThatHoldsACustomCabecera`. Push Back: `PushBackBomTests.TheEditorDoesNotChangeTheTypeOfARackThatHoldsACustomCabecera`. |
| A8-INV-05 | `StructuralRackEntryTests`: `AStoredDesignThatMixesTheTwoTypesIsUnreadableForTheGate` y `AStoredDesignThatMixesTheTwoTypesNeverOpensInTheClassicEditor`. |
| A8-INV-06 | `SelectiveStructuralBeamTests`: `ALevelThatNamesNoLargueroTakesTheDefaultOnlyInAStructuralRack` y `EveryFrontOfAStructuralRackIsValidated`. `SelectivePerFondoTests.AStructuralSelectiveFrontUsesTheRoundBracketAtTheStructuralPunchElevation`. |
| A8-INV-07 | `HeaderConstructionDispatchGuardTests.TheBranchesOnTheConstructionInTheSystemFilesDoNotGrow`, con la tabla fijada en 34 ramas y 18 archivos. La guarda falla también si aparece una rama en un archivo que no está en la tabla. |

**Límites de estas pruebas.**

- A8-INV-04 en Dinámico y Push Back se prueba en el borrador: el cambio se rechaza con el motivo y cambia después de restaurar.
  El regreso al último estado válido lo hace el `Apply` de cada vista-modelo, que I-64 ya probaba para cualquier cambio que no se
  recompone. No hay una prueba nueva de la ventana para el cambio de tipo en esos dos sistemas.
- A8-INV-04 en Push Back usa la cabecera de una **línea**. La de un módulo no siempre vuelve a la calculada con «Restaurar
  layout…» ([decisiones §22](../decisions/I-72.md)).
- A8-INV-05: que `RACKEDITAR` de Dinámico y Push Back escriba el motivo se leyó en el código de los comandos del Plugin. La prueba
  comprueba que el aviso no se da y que la lectura del almacén lanza ese motivo. El Plugin no se ejecuta sin AutoCAD.

| Evidencia local sobre `7c043b43`, árbol limpio | Resultado |
|---|---|
| Core Full, sin filtro | 20 198 superadas, 0 fallos, 403 omitidas, 20 601 total. Duración del runner 9 m 6 s. |
| UI Full, sin filtro | 3 441 superadas, 0 fallos, 48 omitidas, 3 489 total. Duración del runner 16 m 47 s. |
| Build del Plugin Debug a una salida temporal | 0 errores y 0 advertencias. AutoCAD estaba abierto y bloquea el DLL del worktree. |
| CI de push | [CI 47200118512](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47200118512), `event=push`, SHA exacto y cuatro jobs verdes. El de `74dba830` es [CI 47199486228](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47199486228), también verde. |

SDK 8.0.423. El DLL de la salida temporal no se usó para ningún smoke.

**Revisión.** A-8, su implementación y la lectura de conformidad son de la misma sesión que A-7 (SAME-SESSION ROLE). **No hay
revisión independiente de A-8.**

**Abierto.**

- El Owner no ha aceptado ADR-0054 ni confirmado los supuestos de decisiones §§21–22.
- Hallazgo 3: quedan 34 ramas por tipo en 18 archivos de `Systems/`, fijadas por la guarda. No son una estrategia por tipo.
- Hallazgo 6: el campo «Poste» sigue siendo uno para los dos tipos.
- El hallazgo de «Restaurar layout…» de Push Back espera decisión del Owner.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             propuesto, revisado con A-8, pendiente de aceptar
Core Full local:      PASS
UI Full local:        PASS
Debug Plugin build:   PASS (salida temporal)
CI exact SHA:         GREEN (run 47200118512)
Smoke en AutoCAD:     pendiente
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8)
```

## 43. ADR-0054 aceptado (2026-12-03)

El Owner aceptó [ADR-0054](../../adr/0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md) con la revisión de A-8
([decisiones §23](../decisions/I-72.md)). El commit que lo registra solo toca documentos. El producto y las pruebas siguen siendo
los de `7c043b431998e1c821d3984ac21932c68c0dba20`, y las corridas de §42 valen sin cambios.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS (§42)
UI Full local:        PASS (§42)
Debug Plugin build:   PASS (§42, salida temporal)
CI exact SHA:         GREEN (run 47200118512)
Smoke en AutoCAD:     pendiente
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8)
```

## 44. Smoke técnico en AutoCAD sobre `7c043b43` — FAIL, sin Candidato (2026-12-03)

El Owner pidió el smoke técnico de la integración en sistemas, con los pasos de Owner Validation de
[A-8](../../initiatives/I-72-A-8.md) (OV-12…OV-15) y los de A-7 que siguen vigentes. Lo ejecutó la misma sesión que implementó
A-8 (SAME-SESSION ROLE). **No es la Owner Validation.** El resultado es **FAIL**: hay cinco hallazgos y dos de ellos fallan un
paso. Este commit solo añade esta sección. El producto y las pruebas siguen siendo los de
`7c043b431998e1c821d3984ac21932c68c0dba20`. **Esta ronda no declara Candidato.**

**Identidad para NETLOAD.**

| Dato | Valor |
|---|---|
| Worktree del build | `D:\i72-a8-7c043b43`, en `7c043b431998e1c821d3984ac21932c68c0dba20` sin rama. Se creó para este smoke. |
| Build | Plugin Debug, 0 errores y 0 advertencias. |
| DLL | `D:\i72-a8-7c043b43\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+7c043b431998e1c821d3984ac21932c68c0dba20` |
| SHA-256 del DLL | `AB5D2A57268EB2F2CF771DA72DF0295AD8698235B5402A8153AB588F62B77DE4` |
| AutoCAD | 2025, `V.171.0.0`, ACADVER `25.0s (LMS Tech)` |
| Carga | `NETLOAD` con «Load Once». Los módulos de RackCad del proceso salían todos de esa carpeta. |
| Biblioteca de bloques | `D:\Base_de_datos_AutoCAD_V.0.dwg`, SHA-256 `C3A9AD29443923BD11888EC8E13FB3059EBC77A44B81DC4A13E1109A586F516A`. No es el de las rondas anteriores (`AE684104…`): el archivo cambió después de la última ronda que lo registró. |

**Método.**

- Tres dibujos nuevos, uno por sistema, con `INSUNITS = 4`. RackCad avisa de las unidades en cada inserción y no bloquea.
- La ventana `RACKCAD` se manejó con UI Automation y con ratón y teclado reales. Los puntos de inserción se dieron con clic en el
  dibujo.
- El dibujo se leyó por COM: referencias del espacio modelo, contenido de cada definición de vista y parámetros dinámicos de las
  piezas. El BOM se leyó de la página «BOM» de la ventana.
- Cada paso se ejecutó una vez.
- Para seguir después de H-4, el probador borró una vista lateral del dibujo de prueba y purgó su definición.

**Resultado por paso.**

| Paso | Resultado |
|---|---|
| OV-12 · un solo «Tipo de cabecera» en «Rack»; «Avanzado» sin tipo por poste; «Editar cabecera…» sin campo de tipo y con la cabecera del tipo del rack | PASS |
| OV-12 · con un poste personalizado, elegir «Estructural atornillada» escribe «Un rack usa un solo tipo de cabecera… Devuélvelas a la calculada…» | PASS |
| OV-12 · «y el tipo vuelve a «Formada»» | **FAIL** (H-1) |
| OV-12 · tras «Volver a la calculada» el tipo cambia | PASS |
| OV-12 · rack estructural nuevo con tres vistas y larguero de troquel redondo por defecto | PASS |
| OV-12 · «Actualizar» un Selectivo estructural que tiene vista lateral | **FAIL** (H-4) |
| OV-12 · doble profundidad, formada con formada | PASS: tres separadores formados en planta y en el corte lateral. |
| OV-12 · doble profundidad, CPS con CPS | PASS en planta y en un corte lateral insertado nuevo. El corte que ya estaba en el dibujo no se redibuja (H-4). |
| A-7 · un larguero formado elegido a mano se rechaza en un rack estructural | PASS: «Frente 1: el larguero … no conecta con el poste estructural…», con «Actualizar» e «Insertar» deshabilitados. Al volver a «Formada» se conserva el elegido. |
| A-7 · `RACKEDITAR` sobre un rack estructural | PASS en los tres sistemas: «RackCad: Este rack tiene cabeceras estructurales atornilladas: se edita en la ventana RackCad (comando RACKCAD), no en el editor clásico.» Sobre un Selectivo formado abre el editor clásico. |
| A-7 · guardar, cerrar y reabrir el dibujo | Selectivo: PASS, el rack se lee completo (tipo, poste CPS de 4 in, 2 frentes, 4 niveles, 2 fondos, larguero de troquel redondo, un peralte propio y dos cabeceras personalizadas). No se compararon sus vistas ni su BOM con los de antes de cerrar. Dinámico y Push Back: PASS, con las tres definiciones de vista y el BOM idénticos antes y después. |
| OV-13 · un solo «Tipo de cabecera»; «Avanzado» sin «Tipo de cabecera por línea» | PASS: «Avanzado» no tiene ningún selector. |
| OV-13 · rack estructural nuevo con tres vistas y «Actualizar» dos veces | PASS: `lateral x1, frontal x1, planta x1` las dos veces, sin rechazo. |
| OV-13 · rechazo con una cabecera personalizada y «Restaurar layout…» | **No ejercitado** |
| OV-14 · un solo «Tipo de cabecera»; «Avanzado» sin «Tipo de cabecera por línea» | PASS: «Avanzado» no tiene ningún selector. |
| OV-14 · rack estructural nuevo con tres vistas y «Actualizar» dos veces | PASS: `lateral x1, frontal entrada/salida x1, frontal posterior x0, planta x1` las dos veces, sin rechazo. El tope posterior no se dibuja (H-5). |
| OV-14 · rechazo con la cabecera de una línea personalizada y «Restaurar layout…» | **No ejercitado** |
| OV-15 · separador 3/3, 4/4, 3/4 y 4/3 in | PASS en el Selectivo. En Dinámico y Push Back solo se midió 3/3. |

**OV-15 medido.** Selectivo de doble profundidad con 12 in entre fondos y tres postes. La planta lleva tres
`SEPARADOR_DE_CABECERA_ESTRUCTURAL_DE_CINTA_CALIBRE_14_PLANTA` con `LONGITUD = 12`.

| Caso | `Distance1` del separador |
|---|---|
| 3/3, poste CPS de 3 in en todo el rack | 3 en los tres |
| 4/4, poste CPS de 4 in en todo el rack | 4 en los tres |
| 3/3, poste 1 con peralte propio 3 en un rack de 4 in | 3 |
| 3/4, poste 2 con cabecera personalizada CPS de 3 in en el fondo 1 | 3 |
| 4/3, poste 3 con cabecera personalizada CPS de 3 in en el fondo 2 | 3 |

- El corte lateral del poste 2, insertado con «Insertar vista…», trae postes CPS de 3 in en x = 0 y 42 y de 4 in en x = 54 y 96.
  Lleva tres `SEPARADOR_DE_CABECERA_ESTRUCTURAL_DE_CINTA_CALIBRE_14_FRONTAL` con `LONGITUD = 12` en (42, 40.875), (42, 120.875) y
  (42, 200.875). El troquel del poste CPS está en Y = 0.875 en esa vista.
- BOM de ese rack: 39 componentes y 261 piezas. Separador estructural calibre 14 de 12 in, 9. Larguero de troquel redondo de
  96 in, 24. Ménsula de troquel redondo, 48. Postes: 8 de CPS de 3 in y 4 de CPS de 4 in.
- Dinámico y Push Back estructurales, con los valores por defecto: 16 separadores estructurales en el lateral y 8 en planta, con
  `Distance1 = 3`.

**Hallazgos.**

- **H-1. Tras el rechazo, el selector no vuelve a «Formada».** Selectivo formado con un poste personalizado. Al elegir
  «Estructural atornillada» el motivo se escribe y el borrador sigue formado, con su poste omega. El selector se queda mostrando
  «Estructural atornillada». Es el paso literal de OV-12. La prueba de ventana de A8-INV-04 pasa porque comprueba la
  vista-modelo, no lo que muestra el control. Causa probable, leída en el código y no comprobada:
  `SelectiveChoiceItem.Refresh` corre mientras el enlace del selector todavía está escribiendo en su origen.
- **H-2. El selector «Poste» queda en blanco tras cambiar el tipo.** Ocurre en los tres sistemas y en los dos sentidos. El
  borrador sí tiene poste: el rack se inserta con el CPS de 3 in. En Dinámico y Push Back también sale en blanco al abrir desde
  la lista el rack recién insertado. Después de cerrar y reabrir el dibujo, el selector muestra el poste. Causa no determinada.
- **H-3. Textos.** La cabecera embebida de un poste estructural conserva la nota «Cambiar el tipo, la plantilla o el alto
  regenera la cabecera…», y ya no tiene campo de tipo. El aviso «Cabecera de P2 aplicada al borrador de el rack…» dice «de el».
- **H-4. «Actualizar» no redibuja la vista lateral de un Selectivo estructural.** Solo ocurre en el Selectivo.
  1. Con una vista lateral en el dibujo, se pasa de «Formada» a «Estructural atornillada» y se pulsa «Actualizar». AutoCAD
     escribe `RackCad: sistema actualizado; sus vistas se redibujaron (frontal x1, lateral x0, planta x1).` La ventana dice que
     redibujó 2 vistas y deja el borrador «Limpio». El lateral conserva el contenido formado. Nada avisa del fallo.
  2. El siguiente «Actualizar» se rechaza: «Las vistas de este rack no tienen el mismo diseño: ábrelo con RACKEDITAR desde la
     vista que quieras conservar; «Actualizar» las iguala.»
  3. `RACKEDITAR` sobre ese lateral abre el editor clásico con el diseño formado de un rack cuyo frontal y planta ya son
     estructurales. Se cerró sin aplicar.
  4. Con un lateral estructural ya en el dibujo, «Insertar vista…» de otro lateral no inserta nada. AutoCAD escribe
     `RackCad: REDRAW_ROLLED_BACK — lateral [36CE]: Esta operación es de la cabecera formada y recibió una cabecera estructural atornillada.`
  5. Pasa igual sin tocar «Formada». En un rack estructural recién reabierto, un cambio y «Actualizar» dan `lateral x0`. El
     siguiente «Actualizar» se rechaza por vistas distintas, y `RACKEDITAR` sobre el lateral responde que el rack se edita en la
     ventana. RackCad no ofrece salida. El probador salió borrando la referencia del lateral y purgando su definición.

  Causa leída en el código. `RackSelectivoCommands` y `RackSelectivoInsertIntegration.PrepareMember` redibujan un lateral que ya
  existe con `LateralHeaderDrawService.RedrawInPlace` y `PrepareRedraw`. Los dos llaman a `LateralHeaderLayoutBuilder.Build`,
  que empieza con `FormedCabecera.Require` y lanza con una cabecera estructural. `RedrawInPlace` atrapa la excepción y el
  comando no informa del fallo. La inserción de un lateral nuevo usa `BuildForSystem`, que sí despacha por tipo.
  `ProjectVariableMutationExecutor` usa la misma ruta de `PrepareRedraw` y no se ejercitó. Core Full y UI Full pasan sobre este
  commit porque el Plugin no se ejecuta sin AutoCAD.
- **H-5. El Push Back estructural cuenta el tope posterior en el BOM y no lo dibuja.** El BOM de «PushBack E1» trae «Tope
  posterior · Larguero tope de 3 · 50.25 in», 3 piezas. Su lateral y su planta no tienen ninguna pieza
  `LARGUERO_ESCALON_TOPE_DE_3`. Un Push Back formado con los mismos valores por defecto dibuja 3 en el lateral y 1 en planta.
  Causa leída en el código: `PushBackRearTopeBuilder` ancla el tope en `TROQUEL_SEPARADOR` o `TROQUEL_TOPE` del poste y omite la
  pieza cuando el catálogo no trae esa fila. `connection-layout.csv` solo publica `TROQUEL`, `FIN_ALMA` y `FIN_PATIN` para los
  dos postes CPS. `PushBackBomBuilder` no consulta el ancla. El punto donde el tope se une a un poste CPS no lo ha dado el Owner.

**Observaciones para el Owner.** No son fallos de un paso.

- O-1. En el Dinámico y el Push Back estructurales el larguero intermedio sigue siendo el «Larguero escalón de ajuste infinito»,
  el mismo que en un Push Back formado. Las enmiendas fijan el larguero de troquel redondo solo para el Selectivo.
- O-2. El BOM de Dinámico y Push Back estructurales lista «Poste reforzado», y el lateral trae dos postes CPS fuera de las
  cabeceras. En el Push Back están en x = 196.59 y 199.41.
- O-3. En Push Back, pasar de «Formada» a «Estructural atornillada» y volver deja el borrador «Modificado». En el Dinámico
  vuelve a «Limpio».
- O-4. Una vista borrada sigue contando como vista del rack mientras su definición no se purgue. Es anterior a I-72.

**No ejercitado.**

- OV-13 y OV-14: el rechazo del cambio de tipo con una cabecera personalizada y «Restaurar layout…». La ventana no personaliza
  cabeceras en Dinámico ni en Push Back, así que el caso solo llega con un diseño guardado por el editor clásico. El hallazgo de
  «Restaurar layout…» de [decisiones §22](../decisions/I-72.md) sigue sin verse en AutoCAD.
- La propagación de variables de proyecto a un Selectivo estructural.
- Los elementos de seguridad del Selectivo en un rack estructural. H-5 muestra que una pieza anclada en un punto que el poste CPS
  no publica se omite sin aviso. No se comprobó si pasa ahí.
- El frontal posterior de Push Back, el poste CPS de 4 in en Dinámico y Push Back, y `RACKDUPLICAR`.
- La comparación de las vistas y el BOM del Selectivo antes y después de reabrir.

**Evidencia local, sin versionar.** Está en `D:\i72-smoke\a8-20261203\`: los tres dibujos, `com-log.txt`, `uia-log.txt`, el BOM
y las vistas de Dinámico y Push Back antes y después de reabrir, y catorce capturas (S3 a S6 y S9 a S18). Las capturas muestran
la pantalla del equipo y el repositorio es público, por eso no se versionan. `smoke-a8.dwg` conserva el Selectivo en el estado
de H-4.

**Límites.**

- SAME-SESSION ROLE. No hay revisión independiente de este smoke.
- UI Automation invoca los controles por su patrón. No todo fue un clic real. H-1 se repitió con el ratón y dio lo mismo.
- Las causas se leyeron en el código. No hay prueba roja que las fije ni depuración.
- Este smoke vale solo para `7c043b43`. Cualquier corrección cambia el SHA sellado en el DLL y obliga a repetir Core Full,
  UI Full, CI y smoke.

**Abierto.**

- H-1, H-2, H-4 y H-5 sin corregir. H-5 necesita un dato del Owner.
- O-1 y O-2 esperan respuesta del Owner.
- Los pasos no ejercitados de OV-13 y OV-14.
- Sigue abierto lo de §42: los supuestos de decisiones §§21–22, los hallazgos 3 y 6 y «Restaurar layout…» de Push Back.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS (§42)
UI Full local:        PASS (§42)
Debug Plugin build:   PASS (worktree D:\i72-a8-7c043b43)
CI exact SHA:         GREEN (run 47200118512)
Smoke en AutoCAD:     FAIL (H-1 y H-4 fallan un paso; H-2, H-3 y H-5 abiertos)
Owner validation:     pendiente
```

## 45. Ronda A-9 — correcciones del smoke de A-8 y poste reforzado estructural, sin Candidato (2026-12-03)

[A-9](../../initiatives/I-72-A-9.md) corrige los hallazgos H-1 a H-4 del smoke de §44 y cambia el poste reforzado de Dinámico y
Push Back en un rack estructural. El Owner lo ordenó ([decisiones §24](../decisions/I-72.md)). H-5 no se corrige en esta ronda:
falta un dato del Owner. La implementó la misma sesión que A-7 y A-8 (SAME-SESSION ROLE). La base es
`82e7945dc4e427f2757879cb4634480701d0f4c3`, con el producto de A-8 en `7c043b43`. **Esta ronda no declara Candidato.**

| Commit | Contenido |
|---|---|
| `ebff451158d983214334abe7bc48fe88a1bf2619` | A-9, decisiones §24 y contrato. Versionado antes del producto. |
| `ca864843cbf12c57242ecf9c3104b4e3966c5e7c` | Producto y pruebas de A-9. |

**Línea base.** La de §42 sobre `7c043b43`: Core Full 20 198 superadas de 20 601 y UI Full 3 441 de 3 489, sin fallos.

**Qué cambió en el producto.**

- **Poste reforzado estructural.** `HeaderConstructionRules` tiene una regla nueva, `ReinforcementHasOwnBasePlate`: sí en la
  cabecera formada y no en la estructural. La consultan `DynamicSystemLateralBuilder`, `DynamicSystemPlantaBuilder` y
  `SystemBomBuilder`. El refuerzo estructural ya no lleva placa propia en ninguna de las tres salidas. La tabla de ramas por tipo
  en `Systems/` no cambia: 34 ramas en 18 archivos.
- **H-4.** `LateralHeaderDrawService` tiene dos métodos nuevos, `RedrawCorteInPlace` y `PrepareCorteRedraw`. Planean el corte con
  `LateralHeaderLayoutBuilder.BuildForSystem`, que despacha por tipo, y lo escriben con el escritor compartido de las vistas. Los
  usan `RackSelectivoCommands`, `RackSelectivoInsertIntegration` y `ProjectVariableMutationExecutor`. `DrawAndPlace`,
  `PrepareRedraw`, `RedrawInPlace` y `DrawAt` no cambian.
- **Vista que no se redibuja.** `RackSelectivoCommands` escribe el motivo cuando no redibuja una frontal, un lateral o la planta.
- **H-1 y H-2.** Un `ComboBox` de WPF ignora un cambio de `SelectedValue` que le llega dentro de su propio cambio de selección.
  `SelectiveChoiceItem` vuelve a mostrar el valor cuando ese cambio termina, y `Refresh` vacía el valor antes de cambiar las
  opciones. §44 daba la causa de H-1 como probable y la de H-2 como no determinada. Las pruebas de abajo la fijan.
- **H-3.** Los dos textos de A-9.

**RED y GREEN, con lo que se midió y lo que no.**

- **Poste reforzado.** `StructuralReinforcedDerivedPostTests` tiene 14 casos, siete por sistema.
  - La primera corrida contra el producto sin el cambio dio 8 fallos. **Dos no eran válidos.** Las dos filas de
    `TheFormedReinforcedDerivedPostKeepsItsPlanta` fallaban con `NullReferenceException`: la prueba leía `FIN_POSTE` en la fila
    FRONTAL, que el poste formado no publica. El constructor de la planta lo lee en la fila LATERAL.
  - Se corrigió la prueba y se repitió el RED: 6 fallos por la causa real y 8 superadas. El lateral traía dos placas base, en
    x = 100.59 y 103.41. La planta traía 4 placas donde se esperan 2. El BOM contaba 2 placas donde se espera 1. En Dinámico y
    en Push Back.
  - GREEN: 14 de 14. La corrida focal de las pruebas vecinas dio 403 de 403.
- **H-1 y H-2.** `RackHeaderTypeSelectorUiTests` tiene 7 casos.
  - La primera corrida RED de la teoría de Dinámico y Push Back **no era válida**. Fallaba con «Sequence contains no matching
    element»: la prueba buscaba el selector en una raíz que no estaba en el árbol visual. Se corrigió para buscarlo en el
    contenido de la pestaña «Rack».
  - Se repitió el RED con la corrección de `SelectiveChoiceItem` apartada con `git stash`: 4 fallos por la causa real y 3
    superadas. Fallaron `ARefusedTypeGoesBackOnTheSelectorOfTheSelectivoToo`,
    `ThePostOfTheSelectivoIsShownAfterTheTypeChangesInBothDirections` y las dos filas de
    `ThePostOfDinamicoAndPushBackIsShownAfterTheTypeChangesInBothDirections`.
  - `APostPickedByHandInAStructuralRackStaysSelected` pasaba sin la corrección: caracteriza, no tiene RED.
  - GREEN: 7 de 7.
- **H-3.** Las dos pruebas de los textos **no tienen corrida RED**: se escribieron con el cambio.
- **H-4.** Las tres guardas nuevas de `StructuralCabeceraDrawingGuardTests` y la prueba nueva de `SelectivePerFondoTests` **no
  tienen corrida RED**. El Plugin no se ejecuta sin AutoCAD y las guardas leen el texto del código. El RED real de H-4 es el paso
  de §44 y el GREEN real es el smoke de §46.

**Pruebas que cambiaron.** Hay veinticinco pruebas nuevas, dieciocho de Core y siete de la ventana. Dos pruebas que ya existían
ganan aserciones: `HeaderConstructionDispatchGuardTests.TheRulesOfEachConstructionAreTheOnesTheSystemsUsed`, con la regla nueva, y
una de `StructuralCabeceraEditorUiTests`, con la nota de la cabecera suelta. No se retiró ni se reescribió ninguna.

| Obligación | Pruebas |
|---|---|
| A9-INV-01 | `StructuralReinforcedDerivedPostTests`: `TheLateralOfAStructuralReinforcedDerivedPostHasTwoChannelsOnOneBasePlate`, `ThePlantaOfAStructuralReinforcedDerivedPostHasTwoChannelsOnOneBasePlatePerLine` y `TheBomOfAStructuralReinforcedDerivedPostCountsTwoChannelsAndOneBasePlate`. La del BOM comprueba además que las placas base que la planta dibuja son las que el BOM cuenta. Cada una en Dinámico y en Push Back. |
| A9-INV-02 | `StructuralReinforcedDerivedPostTests`: `AStructuralDerivedPostWithoutReinforcementKeepsItsChannelAndItsBasePlate`, `TheFormedReinforcedDerivedPostKeepsItsLateral`, `TheFormedReinforcedDerivedPostKeepsItsPlanta` y `TheFormedReinforcedDerivedPostKeepsItsBom`. `HeaderConstructionDispatchGuardTests`: `TheRulesOfEachConstructionAreTheOnesTheSystemsUsed` y `TheBranchesOnTheConstructionInTheSystemFilesDoNotGrow`, con la tabla sin cambios. |
| A9-INV-03 | `SelectivePerFondoTests.TheLateralCutOfARackIsBuiltByTheBuilderOfTheSystemsWhateverItsType`. `StructuralCabeceraDrawingGuardTests`: `TheCutOfARackIsPlannedByTheBuilderOfTheSystemsAndDrawnByTheSharedWriter` y `TheThreeRoutesThatRedrawALateralOfASelectivoRedrawTheCutOfTheRack`. Las guardas de ADR-0053 y de I-47 que ya existían siguen pasando. |
| A9-INV-04 | `StructuralCabeceraDrawingGuardTests.AViewOfASelectivoThatIsNotRedrawnSaysSoWithItsReason`. |
| A9-INV-05 | `RackHeaderTypeSelectorUiTests`: `ARefusedTypeGoesBackOnTheSelectorOfTheSelectivoToo`, `ThePostOfTheSelectivoIsShownAfterTheTypeChangesInBothDirections`, `APostPickedByHandInAStructuralRackStaysSelected` y `ThePostOfDinamicoAndPushBackIsShownAfterTheTypeChangesInBothDirections`. Preguntan la opción que el control tiene seleccionada. |
| A9-INV-06 | `RackHeaderTypeSelectorUiTests`: `TheNoteOfTheCabeceraOfAStructuralRackDoesNotNameAFieldOfTypeItDoesNotHave` y `TheMessageOfAnAppliedCabeceraReadsDelRackWhenTheRackHasNoName`. |
| A9-INV-07 | **Sin prueba y sin cambio.** Espera el dato del Owner. |

**Límites de estas pruebas.**

- A9-INV-03 y A9-INV-04 se fijan con guardas de texto sobre el código del Plugin. No prueban el comportamiento: eso lo hace el
  smoke.
- A9-INV-05 prueba el rechazo sobre el selector solo en el Selectivo. La ventana no personaliza cabeceras en Dinámico ni en Push
  Back, así que ahí el rechazo solo llega con un diseño guardado por el editor clásico. En esos dos sistemas se prueba «Poste»
  tras el cambio de tipo en los dos sentidos.

| Evidencia local sobre `ca864843`, árbol limpio | Resultado |
|---|---|
| Core Full, sin filtro | 20 216 superadas, 0 fallos, 403 omitidas, 20 619 total. Tiempo total 7.2 min. |
| UI Full, sin filtro | 3 448 superadas, 0 fallos, 48 omitidas, 3 496 total. Duración del runner 9 m 31 s. |
| Build del Plugin Debug a una salida temporal | 0 errores y 0 advertencias. AutoCAD estaba abierto con el DLL de §44. |
| CI de push | [CI 47264585347](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47264585347), `event=push`, SHA exacto y cuatro jobs verdes. |

SDK 8.0.423. El DLL de la salida temporal no se usó para ningún smoke.

**Revisión.** A-9, su implementación y la lectura de conformidad son de la misma sesión que A-7 y A-8 (SAME-SESSION ROLE). **No
hay revisión independiente de A-9.**

**Abierto.**

- H-5 y A9-INV-07. Falta el dato del Owner: dónde se une el tope posterior a un poste CPS, o si el Push Back estructural no lleva
  tope. A-9 no cierra hasta que se corrija.
- El Owner no ha confirmado la lectura de [decisiones §24](../decisions/I-72.md): que «corrige todo» alcanza los cinco hallazgos,
  y que la placa única es la del canal que queda antes de la frontera.
- En un rack formado, el poste reforzado dibuja una placa en el lateral y dos en planta, y el BOM cuenta dos. Así está en `main`
  y A-9 no lo toca. Queda como observación para el Owner.
- Las observaciones O-3 y O-4 de §44.
- Sigue abierto lo de §42 y §44: los supuestos de decisiones §§21–22, los hallazgos 3 y 6, «Restaurar layout…» de Push Back y los
  pasos no ejercitados de OV-13 y OV-14.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS
UI Full local:        PASS
Debug Plugin build:   PASS (salida temporal)
CI exact SHA:         GREEN (run 47264585347)
Smoke en AutoCAD:     §46
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 y A-9)
```

## 46. Smoke técnico en AutoCAD sobre `ca864843` — lo corregido pasa; H-5 abierto, sin Candidato (2026-12-03)

Se repitió en AutoCAD lo que falló en §44 y se añadió el poste reforzado estructural. Lo ejecutó la misma sesión que implementó
A-9 (SAME-SESSION ROLE). **No es la Owner Validation.** Los pasos ejercitados pasan. H-5 sigue sin corregir, así que el smoke de
la integración **no queda en PASS**. El commit que añade esta sección solo toca documentos. El producto y las pruebas son los de
`ca864843cbf12c57242ecf9c3104b4e3966c5e7c`. **Esta ronda no declara Candidato.**

**Identidad para NETLOAD.**

| Dato | Valor |
|---|---|
| Worktree del build | `D:\i72-a9-ca864843`, en `ca864843cbf12c57242ecf9c3104b4e3966c5e7c` sin rama. Se creó para este smoke. |
| Build | Plugin Debug, 0 errores y 0 advertencias. |
| DLL | `D:\i72-a9-ca864843\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+ca864843cbf12c57242ecf9c3104b4e3966c5e7c` |
| SHA-256 del DLL | `9B99F8670FB73964BFFF2DE14109121D2EEDEB0A1934238CC8E3F48EFF3B991F` |
| AutoCAD | 2025, `V.171.0.0`, ACADVER `25.0s (LMS Tech)`. Proceso nuevo: el de §44 se cerró con sus tres dibujos guardados. |
| Carga | `NETLOAD` con «Load Once». Los cuatro módulos de RackCad del proceso salen de esa carpeta. |
| Biblioteca de bloques | `D:\Base_de_datos_AutoCAD_V.0.dwg`, SHA-256 `C3A9AD29443923BD11888EC8E13FB3059EBC77A44B81DC4A13E1109A586F516A`, el mismo de §44. |

**Método.**

- Tres dibujos nuevos, uno por sistema, con `INSUNITS = 4`.
- La ventana `RACKCAD` se manejó con UI Automation. El paso de H-1 se hizo con el ratón real. Los puntos de inserción se dieron
  con clic en el dibujo.
- El dibujo se leyó por COM: referencias del espacio modelo, contenido de cada definición de vista, y posición, espejo y
  parámetros de las piezas. El texto de la línea de órdenes se leyó de `LASTPROMPT`. El BOM se leyó de la página «BOM».
- Cada paso se ejecutó una vez.
- Incidencia del probador. Un clic repetido dejó el lateral del Selectivo sobre el punto de la frontal. El probador movió esa
  referencia 700 in en X por COM antes de seguir. Una zona de la derecha de la pantalla no recibía el ratón, y las vistas se
  colocaron en la zona que sí respondía.

**Resultado por paso.**

| Paso | Resultado |
|---|---|
| H-1 · OV-12 · Selectivo formado con P2 personalizada; con el ratón, elegir «Estructural atornillada» | PASS: el motivo se escribe, «Tipo de cabecera» vuelve a «Formada» y «Poste» sigue en el omega. |
| H-2 · Selectivo · «Poste» tras cambiar el tipo | PASS en los dos sentidos: CPS de 3 in al pasar a estructural y omega al volver. También al abrir desde la lista el rack insertado. |
| H-2 · Dinámico · «Poste» tras cambiar el tipo | PASS en los dos sentidos y al abrir desde la lista el rack insertado. |
| H-2 · Push Back · «Poste» tras cambiar el tipo | PASS en los dos sentidos y al abrir desde la lista el rack insertado. |
| H-3 · nota de «Editar cabecera…» en un rack estructural | PASS: «Cambiar la plantilla o el alto regenera la cabecera. La plantilla conserva los perfiles de poste y la profundidad. El peralte lo da el canal. El tipo de cabecera es el del rack y se elige en el rack.» |
| H-3 · mensaje de una cabecera aplicada a un rack sin nombre | PASS: «Cabecera de P2 aplicada al borrador del rack, que queda «Modificado». El dibujo cambia con «Actualizar».» |
| H-4 · OV-12 · Selectivo estructural con tres vistas: cambiar «Niveles» y «Actualizar», dos veces | PASS: `frontal x1, lateral x1, planta x1` las dos veces, y la ventana dice «AutoCAD redibujó 3 vistas». El lateral pasa de 36 entidades a 26 y vuelve a 36. Sin rechazo. |
| H-4 · con el lateral en el dibujo, estructural → formada y «Actualizar» | PASS: `lateral x1`. El lateral queda con postes omega y placa atornillable. |
| H-4 · con el lateral en el dibujo, formada → estructural y «Actualizar» | PASS: `lateral x1`. El lateral queda con postes CPS y placa soldada. Es el paso 1 de H-4 en §44. |
| H-4 · «Insertar vista…» de un segundo lateral, con cambios sin escribir | PASS: la ventana dice «AutoCAD redibujó 3 vistas del rack con el borrador e insertó 1 vista nueva.» El dibujo queda con cuatro referencias y los dos laterales con 26 entidades. No se leyó la línea de órdenes de este paso. |
| H-4 · «Actualizar» con dos laterales en el dibujo | PASS: `frontal x1, lateral x2, planta x1`. |
| Poste reforzado · Dinámico estructural · lateral | PASS: dos `POSTE_CPS_3_X_5.21_TROQUEL_REDONDO_LATERAL` en x = 196.59 y 199.41, el segundo espejado, y una sola placa base, en x = 196.59. |
| Poste reforzado · Dinámico estructural · planta | PASS: en cada una de las dos líneas de postes, un canal en x = 196.59, otro en x = 199.41 y una placa en x = 196.59. |
| Poste reforzado · Dinámico estructural · BOM | PASS: «Poste reforzado» con Poste 1, Poste 1 y Placa base 1 por componente, y 2 de cada uno por copia. El rack tiene 297 piezas por copia; en §44 eran 299. |
| Poste reforzado · Push Back estructural · lateral | PASS: lo mismo que en Dinámico, con las mismas posiciones. |
| Poste reforzado · Push Back estructural · planta | PASS: 20 canales y 18 placas. En x = 196.59 hay canal y placa en las dos líneas de postes. En x = 199.41 hay canal y no hay placa. |
| Poste reforzado · Push Back estructural · BOM | PASS: «Poste reforzado» con Poste 1, Poste 1 y Placa base 1 por componente. El rack tiene 286 piezas por copia; en §44 eran 288. |
| OV-13 · Dinámico estructural: «Actualizar» dos veces | PASS: `lateral x1, frontal x1, planta x1` las dos veces. El poste reforzado conserva dos canales y una placa. |
| OV-14 · Push Back estructural: «Actualizar» dos veces | PASS: `lateral x1, frontal entrada/salida x1, frontal posterior x0, planta x1; cortes obsoletos eliminados x0` las dos veces. |
| H-5 · tope posterior del Push Back estructural | **Sigue abierto, sin cambio.** El BOM trae «Tope posterior · Larguero tope de 3 · 50.25 in», 3 piezas. El lateral y la planta no tienen ninguna pieza `LARGUERO_ESCALON_TOPE_DE_3`. |

**Observaciones para el Owner.**

- La placa del poste reforzado no queda centrada bajo el par. Es la placa del poste sencillo, montada en el origen del primer
  canal. En el lateral mide 6.13 in desde x = 196.59, y el par de canales ocupa 2.82 in desde ese mismo punto. Es lo que da la
  regla de [decisiones §7](../decisions/I-72.md) con la lectura de §24, que el Owner no ha confirmado.
- O-3 sigue igual: en Push Back, pasar de «Formada» a «Estructural atornillada» y volver deja el borrador «Modificado».

**No ejercitado.**

- La propagación de variables de proyecto a un Selectivo estructural. Es la tercera ruta de A9-INV-03.
- `RACKEDITAR` con el editor clásico sobre un Selectivo formado con vista lateral. Usa el mismo método de redibujo que
  «Actualizar».
- A9-INV-04 en AutoCAD. Ningún redibujo falló, así que el mensaje «no se pudo redibujar…» no se vio.
- La reparación de un rack cuyas vistas ya divergieron por H-4. `smoke-a8.dwg` de §44 no se reabrió.
- El poste reforzado de un rack formado. Las pruebas lo fijan sin cambio; no se miró en AutoCAD.
- Lo que §44 ya ejercitó y A-9 no toca no se repitió: doble profundidad, OV-15, `RACKEDITAR` sobre un rack estructural, el
  larguero formado rechazado, y guardar, cerrar y reabrir.
- Sigue sin ejercitarse lo que §44 dejó fuera: el rechazo con cabecera personalizada y «Restaurar layout…» en Dinámico y Push
  Back, los elementos de seguridad de un Selectivo estructural, el frontal posterior de Push Back, el poste CPS de 4 in en
  Dinámico y Push Back, y `RACKDUPLICAR`.

**Evidencia local, sin versionar.** Está en `D:\i72-smoke\a9-20261203\`: los tres dibujos, `com-log.txt`, `uia-log.txt`, el BOM
de Dinámico y de Push Back, las definiciones de vista de cada paso y cinco capturas (T1 a T5). Las capturas muestran la pantalla
del equipo y el repositorio es público, por eso no se versionan.

**Límites.**

- SAME-SESSION ROLE. No hay revisión independiente de este smoke.
- UI Automation invoca los controles por su patrón. Solo el paso de H-1 y los puntos de inserción fueron clics reales.
- Este smoke vale solo para `ca864843`. Cualquier corrección, incluida la de H-5, cambia el SHA sellado en el DLL y obliga a
  repetir Core Full, UI Full, CI y smoke.

**Abierto.**

- H-5, sin corregir. Necesita el dato del Owner.
- La confirmación del Owner sobre la lectura de decisiones §24 y sobre la placa del poste reforzado.
- La Owner Validation, con los pasos de A-8 y A-9.
- Lo que §45 deja abierto.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS (§45)
UI Full local:        PASS (§45)
Debug Plugin build:   PASS (worktree D:\i72-a9-ca864843)
CI exact SHA:         GREEN (run 47264585347)
Smoke en AutoCAD:     H-1 a H-4 y poste reforzado PASS sobre ca864843; H-5 abierto, sin corregir
Owner validation:     pendiente
```

## 47. Ronda A-10 — el Push Back estructural no coloca tope posterior, sin Candidato (2026-12-04)

[A-10](../../initiatives/I-72-A-10.md) cierra la parte de H-5 que no depende de un bloque nuevo. El Owner dijo que el tope de la
cabecera estructural es una pieza propia, aún sin bloque, que va en el troquel ([decisiones §25](../decisions/I-72.md)). Mientras
esa pieza no exista, un Push Back de cabeceras estructurales no dibuja ni cuenta tope posterior. **El tope estructural no se
dibuja en esta ronda**: A10-INV-05 queda pendiente. La implementó la misma sesión que A-7, A-8 y A-9 (SAME-SESSION ROLE). La base
es `29ea4b93980224da2850d10a4705fff9defb26ea`, con el producto de A-9 en `ca864843`. **Esta ronda no declara Candidato.**

| Commit | Contenido |
|---|---|
| `7cf8c4572dbe6a7e1c3d98c029b6d3466a0e40b5` | A-10, decisiones §25 y contrato. Versionado antes del producto. |
| `4c98b49edfd73f71807ed742ff9a9ab022e38863` | Producto y pruebas de A-10. |

**Línea base.** La de §45 sobre `ca864843`: Core Full 20 216 superadas de 20 619 y UI Full 3 448 de 3 496, sin fallos.

**Qué cambió en el producto.**

- `HeaderConstructionRules` tiene una regla nueva, `HasRearTope`: sí en la cabecera formada y no en la estructural.
- `PushBackRearTopeBuilder.Places(system, front, level)` es la única pregunta de si una celda coloca tope. Junta la regla con la
  marca de la celda. La consumen el lateral, el frontal posterior, la planta, el BOM de un lado, el BOM por cama y
  `PushBackRunSupports.TopeAt`. Antes cada uno preguntaba a la configuración por su cuenta. El borrador de la ventana pregunta
  la misma regla.
- `PushBackTroquelGrid.Rules` pasa de privado a interno para que el constructor del tope lo reutilice. La tabla de ramas por tipo
  en `Systems/` no cambia: 34 ramas en 18 archivos.
- La ventana lo dice. «Extremos y seguridad» escribe «Tope posterior: pendiente. …» y «Topes posteriores: pendientes (el tope
  estructural aún no está en el catálogo)». La nota de la celda en «Matriz» antepone el mismo aviso y «La marca se conserva.».
- No se borra nada del diseño: las marcas por celda, el tipo de tope y el saque siguen ahí.
- A-10 no toca ningún XAML, ningún archivo del editor clásico ni ningún archivo del Selectivo o del Dinámico. El Push Back
  formado conserva sus topes.

**RED y GREEN, con lo que se midió y lo que no.**

- El RED se obtuvo por sabotaje de la regla: con todo el cambio puesto, `StructuralBolted` con `hasRearTope: true`. **No es una
  corrida contra el producto anterior al cambio.** Reproduce H-5: las vistas sin tope y el BOM contándolo.
  - Core, `StructuralRearTopeTests`: 6 fallos y 3 superadas de 9. El BOM contó 3 topes en el rack de un lado y 12 en el de dos
    lados, con cero en las tres vistas. Fallaron también las pruebas de la regla, de `Places` y del borrador.
  - Las 3 que pasaron con el sabotaje son las dos que fijan el rack formado y la guarda de texto.
  - Ventana, `StructuralRearTopeUiTests`: 1 fallo de 1. El resumen decía «Tope posterior: en todas las celdas (3).».
- La guarda de texto `OnlyTheBuilderOfTheRearTopeAsksItsConfigurationWhetherACellHasOne` **no tiene corrida RED**. Que antes del
  cambio seis sitios de `Systems/PushBack` preguntaban `Draws` por su cuenta se leyó en el código; no se midió con la prueba.
- GREEN focal de Core, con las pruebas nuevas, las de Push Back, la guarda de ramas y el poste reforzado: 2 319 superadas, 0
  fallos y 7 omitidas de 2 326.
- El GREEN de la prueba de la ventana es el de UI Full.

**Pruebas que cambiaron.** Hay diez pruebas nuevas: nueve casos de Core en `StructuralRearTopeTests` y uno de la ventana en
`StructuralRearTopeUiTests`. No se retiró ni se reescribió ninguna prueba que ya existía.

| Obligación | Pruebas |
|---|---|
| A10-INV-01 | `StructuralRearTopeTests.AStructuralPushBackDrawsNoRearTopeAndItsBomCountsNone`, de un lado y de dos lados: cero topes en el lateral, el frontal posterior, la planta y el BOM. |
| A10-INV-02 | `TheFormedPushBackOfOneSideKeepsItsThreeRearTopes`: 3 en el lateral, 3 en el frontal posterior, 1 en la planta y 3 en el BOM. `TheFormedPushBackOfTwoSidesKeepsItsRearTopes`: más de cero en las cuatro salidas. |
| A10-INV-03 | `TheRulesSayWhichConstructionHasARearTopeInTheCatalog`, `TheAnswerIsTheOneOfTheRulesAndTheIntentOfTheCellsIsNotTouched`, de un lado y de dos lados, y la guarda de texto `OnlyTheBuilderOfTheRearTopeAsksItsConfigurationWhetherACellHasOne`. `HeaderConstructionDispatchGuardTests` sigue pasando con la tabla sin cambios. |
| A10-INV-04 | `TheDraftOfAStructuralPushBackSaysItsTopeIsPendingAndKeepsTheMarks`, con la vuelta a formada, y `StructuralRearTopeUiTests.TheEditorOfAStructuralPushBackSaysItsRearTopeIsPending`. |
| A10-INV-05 | **Sin prueba y sin cambio.** Espera el bloque y los datos del Owner (decisiones §25). |

**Límites de estas pruebas.**

- La prueba del rack formado de dos lados solo exige más de cero topes en cada salida. No fija la cuenta.
- La guarda de A10-INV-03 lee el texto del código de `Systems/PushBack` y de `VentanaRackCad/PushBack*.cs`. No prueba el
  comportamiento.
- A-10 no añade una prueba de `PushBackRunSupports.TopeAt` con un rack estructural. Sus pruebas de antes, en
  `PushBackCutSupportTests`, siguen pasando.
- La prueba de la ventana trabaja sobre el modelo de la vista. No construye el XAML de «Extremos y seguridad»; eso lo mira el
  smoke de §48.
- El Push Back estructural de dos lados solo se probó en Core. El smoke de §48 es de un lado.

| Evidencia sobre `4c98b49e`, árbol limpio | Resultado |
|---|---|
| Core Full local, sin filtro | 20 225 superadas, 0 fallos, 403 omitidas, 20 628 total. 7 m 5 s. |
| UI Full local, sin filtro | 3 449 superadas, 0 fallos, 48 omitidas, 3 497 total. 11 m 38 s. |
| Build del Plugin Debug a una salida temporal | 0 errores y 0 advertencias. AutoCAD estaba abierto con el DLL de §46. |
| CI de push, intento 1 | [CI 47281484432](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47281484432), `event=push`, SHA exacto. **FAIL**: el job «UI Tests» dio 6 fallos, 3 443 superadas y 48 omitidas de 3 497. Los otros tres jobs, verdes. |
| CI de push, intento 2 | El mismo run, con el job fallido relanzado y sin cambiar nada. Verde: «UI Tests» con 3 449 superadas y 0 fallos de 3 497. Los cuatro jobs quedan verdes. |

SDK 8.0.423. El DLL de la salida temporal no se usó para ningún smoke.

**El fallo del intento 1 es el modo de fallo repetido de las pruebas de binding. No se acepta por analogía: se devuelve al
Owner.**

- Fallaron las seis pruebas de las otras veces. Tres son de `RackCadPushBackEditorTests`:
  `TheEditorViewHasItsFiveTabsUniqueNamesNoTypeNameAndNoBindingError`, `TheSafetyTabOfATwoSidedPushBackShowsTheBotasOfSideB` y
  `TheSafetyTabOfPushBackShowsItsColumnsWithUniqueNamesAndWritesFromItsCells`. Una es
  `SelectiveSafetyTabTests.The_safety_tab_is_built_with_no_binding_error_with_the_texts_and_the_columns_of_the_draft`. Dos son de
  `RackCadSafetyPanelTests`: la del Selectivo y la del Dinámico que construyen la pestaña sin error de binding.
- El mensaje es el mismo: «BindingExpression path error: 'Error' property not found…».
- El mismo fallo se registró en I-70 y en I-71, antes de I-72. La prueba nueva de A-10 no está entre las seis.
- A-10 no toca ningún XAML ni añade propiedades enlazadas: cambia el texto de tres propiedades del editor de Push Back que ya
  existían. Tres de las seis pruebas son de ese editor. **No se midió más que esto**: UI Full local pasó una vez y el CI pasó en
  el segundo intento. La causa no se investigó en esta ronda.

**Sonda de H-6, sin versionar.** Una prueba temporal sobre `29ea4b93`, que no se dejó en el repositorio, midió lo que
[decisiones §25](../decisions/I-72.md) registra: un Selectivo estructural de 2 fondos y 2 frentes con el tope
`LARGUERO_ESCALON_TOPE_DE_3` activado dibuja 9 topes en el lateral, 0 en el frontal y 2 en la planta, y su BOM cuenta 6, en las
mismas posiciones que el rack formado. A-10 no lo corrige.

**Revisión.** A-10, su implementación y la lectura de conformidad son de la misma sesión que A-7, A-8 y A-9 (SAME-SESSION ROLE).
**No hay revisión independiente de A-10.**

**Abierto.**

- A10-INV-05, el tope estructural. Faltan el bloque y los siete datos que lista decisiones §25.
- H-6, los topes de un Selectivo estructural. Espera al Owner.
- El fallo repetido del CI. El Owner decide si el intento 2 basta o si antes hay que corregir la causa.
- El Owner no ha confirmado la lectura de decisiones §25 ni la regla provisional de A-10. Tampoco la lectura de decisiones §24.
- Los demás elementos de seguridad de un rack estructural no se revisaron: botas, protectores, desviadores, defensas, guías y
  parrillas. El Push Back estructural por defecto dibuja y cuenta defensa, protector lateral y desviadores (§48).
- Lo que §45 y §46 dejan abierto.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS
UI Full local:        PASS
Debug Plugin build:   PASS (salida temporal)
CI exact SHA:         intento 1 FAIL (6 pruebas de binding, modo repetido); intento 2 GREEN (run 47281484432)
Smoke en AutoCAD:     §48
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8, A-9 y A-10)
```

## 48. Smoke técnico en AutoCAD sobre `4c98b49e` — el tope de A-10 pasa; smoke enfocado, sin Candidato (2026-12-04)

Smoke enfocado en A-10: un Push Back de un lado, con el tipo de cabecera en los dos sentidos. Lo ejecutó la misma sesión que
implementó A-10 (SAME-SESSION ROLE). **No es la Owner Validation y no repite el smoke completo de §46.** El commit que añade esta
sección solo toca documentos. El producto y las pruebas son los de `4c98b49edfd73f71807ed742ff9a9ab022e38863`. **Esta ronda no
declara Candidato.**

**Identidad para NETLOAD.**

| Dato | Valor |
|---|---|
| Worktree del build | `D:\i72-a10-4c98b49e`, en `4c98b49edfd73f71807ed742ff9a9ab022e38863` sin rama y sin cambios. Se creó para este smoke. |
| Build | Plugin Debug de ese worktree. |
| DLL | `D:\i72-a10-4c98b49e\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+4c98b49edfd73f71807ed742ff9a9ab022e38863` |
| SHA-256 del DLL | `7F22A1380FA291AC653AD49F18790589391D20F2FD6F44A9E7CD1D0FD2B728A7` |
| AutoCAD | 2025, `V.171.0.0`, ACADVER `25.0s (LMS Tech)`. Proceso nuevo: el de §46 se cerró con sus tres dibujos guardados. |
| Carga | `NETLOAD` con «Load Once». Tras la carga, el proceso lista `RackCad.Plugin`, `RackCad.Application` y `RackCad.UI` desde esa carpeta, los tres con esa versión. |
| Biblioteca de bloques | `D:\Base_de_datos_AutoCAD_V.0.dwg`. Su SHA-256 se volvió a calcular y es el de §44 y §46: `C3A9AD29443923BD11888EC8E13FB3059EBC77A44B81DC4A13E1109A586F516A`. |

**Método.**

- Un dibujo nuevo, `smoke-a10-pushback.dwg`, con `INSUNITS = 4`.
- La ventana `RACKCAD` se manejó con UI Automation. Los cuatro puntos de inserción se dieron con clic en el dibujo.
- El dibujo se leyó por COM: referencias del espacio modelo, contenido de cada definición de vista, y posición y parámetros de
  los topes. El texto de la línea de órdenes se leyó de `LASTPROMPT`. El BOM se leyó de la página «BOM».
- Cada paso se ejecutó una vez.
- Incidencias del probador.
  - Las cuatro vistas se colocaron en puntos cercanos y se enciman en el dibujo. Las cuentas no dependen de eso: se leen por
    definición de vista.
  - La primera lectura del BOM tras «Actualizar» mostró el BOM anterior. La página lo decía: «Puede no estar al día», y solo
    vuelve a leer cuando se le pide. Se pulsó «Calcular de nuevo» y se leyó otra vez. Los BOM de la tabla son los recalculados.

**Resultado por paso.**

| Paso | Resultado |
|---|---|
| Push Back nuevo, formado · «Extremos y seguridad» | PASS: «Tope posterior: en todas las celdas (3).» y «· Topes posteriores: 3 piezas». |
| Tipo = «Estructural atornillada» en el rack nuevo | PASS: «Poste» pasa al CPS de 3 in. «Extremos y seguridad» dice «Tope posterior: pendiente. El tope de la cabecera estructural es una pieza propia que aún no está en el catálogo: este rack no dibuja ni cuenta tope posterior.» y «· Topes posteriores: pendientes (el tope estructural aún no está en el catálogo)». «Tipo de tope» sigue en «Larguero tope de 3» y «Saque del tope» en 3. |
| A10-INV-01 · insertar el rack estructural con cuatro vistas | PASS: `RackCad ID18: COMPLETED (4/4)` y cuatro referencias: frontal de entrada/salida, lateral, planta y frontal posterior. Ninguna de las cuatro definiciones tiene una pieza `LARGUERO_ESCALON_TOPE_DE_3`. Tienen 17, 58, 93 y 7 entidades. El frontal posterior trae 2 postes, 2 placas base y 3 largueros. |
| El lateral y la planta frente a §46 | Iguales en la cuenta de piezas por nombre. En §46 tampoco traían tope: lo que estaba mal era el BOM. |
| A10-INV-01 · BOM del rack estructural | PASS: 82 componentes y 283 piezas por copia, sin «Tope posterior». En §46 eran 85 y 286, con «Tope posterior · Larguero tope de 3», 3 piezas. |
| A10-INV-02 · el mismo rack: Tipo = «Formada» y «Actualizar» | PASS: `lateral x1, frontal entrada/salida x1, frontal posterior x1, planta x1; cortes obsoletos eliminados x0`. El lateral trae 3 `LARGUERO_ESCALON_TOPE_DE_3_LATERAL` en x = 395.125 y en y = 24.16, 96.16 y 168.16, con `SAQUE = 3`. El frontal posterior trae 3 topes a esas mismas alturas. La planta trae 1, con `LONGITUD = 50.25`. El frontal de entrada/salida, ninguno. |
| A10-INV-02 · BOM del rack formado, recalculado | PASS: 85 componentes y 192 piezas por copia. «Tope posterior · Larguero tope de 3 · 50.25 in», 1 por componente y 3 por copia. |
| A10-INV-04 · el mismo rack: Tipo = «Estructural atornillada» y «Actualizar» | PASS: las cuatro vistas se redibujan y quedan iguales, en la cuenta de piezas por nombre, a las del rack recién insertado. Ninguna tiene tope. «Extremos y seguridad» vuelve a decir «pendiente», con el tipo de tope y el saque sin cambio. |
| BOM tras volver a estructural, recalculado | PASS: 82 componentes y 283 piezas, sin «Tope posterior». El volcado es igual al del rack recién insertado. |
| A10-INV-04 · «Matriz» del rack estructural | PASS: la casilla «Tope posterior en las celdas de la selección» sigue marcada. La nota dice «El tope de la cabecera estructural es una pieza propia que aún no está en el catálogo: este rack no dibuja ni cuenta tope posterior. La marca se conserva. En el extremo alto. El tipo y el saque están en «Extremos y seguridad». No se dibuja en un frente en blanco.» Las celdas no llevan la T. |

**Observaciones para el Owner.**

- El único «tope» que queda en el dibujo del rack estructural es `TOPE_DE_CAMA_DE_RODILLOS_DE_PLACA_CALIBRE_3_16_LATERAL`,
  dentro de la cama. Es una pieza de la cama, no el tope posterior, y ya estaba en §46.
- El Push Back estructural por defecto dibuja y cuenta otros elementos de seguridad. El lateral trae 1
  `DEFENSA_MONTACARGAS_LATERAL`, 3 `DESVIADOR_A_3_LATERAL` y 1 `PROTECTOR_LATERAL_BOTA_H_3_16_18_LATERAL`. El BOM los lista como
  «Defensa de montacargas», «Desviador A para poste de 3"» y «Protector lateral bota tipo H». **No se revisó si esas piezas y
  su punto de unión valen para un poste CPS.** Es la misma pregunta que H-5 y H-6 para el resto de la seguridad.

**No ejercitado.**

- El Push Back estructural de dos lados. Solo está en las pruebas de Core.
- Una marca de tope distinta de la de por defecto: apagar una celda, «En ninguna» o el tipo «Ninguno», y su ida y vuelta.
- El segundo tope del catálogo, `POSTE_3_1_5_8_TOPE`, y el poste CPS de 4 in.
- Guardar, cerrar y reabrir el dibujo. `RACKEDITAR` con el editor clásico. `RACKDUPLICAR`.
- H-6 en AutoCAD. Se conoce por la sonda de §47, no por el dibujo.
- **Nada de lo demás de §46 se repitió**: el Selectivo, el Dinámico, H-1 a H-4 y el poste reforzado. La diferencia de producto
  entre `ca864843` y `4c98b49e` son nueve archivos: la regla, seis de `Systems/PushBack` y dos de la ventana de Push Back.

**Evidencia local, sin versionar.** Está en `D:\i72-smoke\a10-20261204\`: el dibujo, `com-log.txt`, `uia-log.txt`, tres volcados
del BOM, tres de las definiciones de vista y dos capturas (T1 y T2). Las capturas muestran la pantalla del equipo y el
repositorio es público, por eso no se versionan.

**Límites.**

- SAME-SESSION ROLE. No hay revisión independiente de este smoke.
- UI Automation invoca los controles por su patrón. Solo los cuatro puntos de inserción fueron clics reales.
- Para `4c98b49e` solo existe este smoke enfocado. El smoke completo de la integración es de `ca864843` (§46) y **no se repitió
  sobre este SHA**.
- Cualquier corrección nueva cambia el SHA sellado en el DLL y obliga a repetir Core Full, UI Full, CI y smoke.

**Abierto.**

- Lo que §47 deja abierto: el tope estructural (A10-INV-05), H-6, el fallo repetido del CI, las lecturas sin confirmar y los
  demás elementos de seguridad.
- El smoke completo sobre el SHA que vaya a ser Candidato.
- La Owner Validation, con los pasos de A-8, A-9 y A-10.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS (§47)
UI Full local:        PASS (§47)
Debug Plugin build:   PASS (worktree D:\i72-a10-4c98b49e)
CI exact SHA:         intento 1 FAIL (modo repetido de binding, devuelto al Owner); intento 2 GREEN (run 47281484432)
Smoke en AutoCAD:     enfocado en A-10, PASS sobre 4c98b49e; el completo es de ca864843 (§46) y no se repitió
Owner validation:     pendiente
```

## 49. Ronda A-11 — un Selectivo estructural no coloca topes (H-6), sin Candidato (2026-12-04)

[A-11](../../initiatives/I-72-A-11.md) cierra H-6. El Owner ordenó «Sí, aplica ya H-6»
([decisiones §26](../decisions/I-72.md)): la regla que A-10 dio al Push Back vale también para el Selectivo. Mientras el tope
estructural no exista, un Selectivo de cabeceras estructurales no dibuja ni cuenta topes. **El tope estructural no se dibuja en
esta ronda**: A10-INV-05 y A11-INV-05 quedan pendientes. La implementó la misma sesión que A-7…A-10 (SAME-SESSION ROLE). La base
es `695a75d01bdbb747ac692b8ce39d72fea0a44e77`, con el producto de A-10 en `4c98b49e`. **Esta ronda no declara Candidato.**

| Commit | Contenido |
|---|---|
| `d139d6426c2a9ece1fecf5e5ae72306857d821a0` | A-11, decisiones §26 y contrato. Versionado antes del producto. |
| `2afe0fbc3549abe57285b651638ea297201dd9a8` | Producto y pruebas de A-11. |

**Línea base.** La de §47 sobre `4c98b49e`: Core Full 20 225 superadas de 20 628 y UI Full 3 449 de 3 497, sin fallos.

**Qué cambió en el producto.**

- `SelectiveTopePlan.Available(system)` pregunta a `HeaderConstructionRules` (`HasRearTope`) si el rack tiene tope que colocar.
  Los dos planes de la clase, `Build` y `BuildFrontal`, salen vacíos cuando no lo tiene. El lateral, la planta y el BOM consumen
  el primero y la frontal el segundo, así que las cuatro salidas no pueden discrepar.
- No hay rama por tipo nueva en `Systems/`: la tabla de `HeaderConstructionDispatchGuardTests` no cambia, 34 ramas en 18
  archivos, y `SelectiveTopePlan.cs` sigue fuera de ella.
- La ventana lo dice:
  - la tarjeta «Topes»: «Pendiente. El tope de la cabecera estructural es una pieza propia que aún no está en el catálogo: este
    rack no dibuja ni cuenta topes. Marcado en N de M celdas con larguero.»;
  - la nota de «Seguridad de la celda» antepone el mismo aviso y «Las marcas de tope se conservan.»;
  - «Variante y medidas» lo avisa y escribe «En el dibujo: ningún tope (pendiente). Marcado en N de M celdas con larguero.». Sin
    variante elegida, el aviso es la primera nota;
  - «Matriz» no pinta la «T».
- No se borra nada del diseño. La variante, las celdas, el saque, el lado, el fondo y «Dibujar también en la frontal» siguen ahí
  y se pueden editar. «Modificada en el borrador» sigue comparando la marca elegida.
- El inspector compartido recibe el aviso por un miembro nuevo de su host, con valor por defecto vacío. Los hosts del Dinámico y
  del Push Back no cambian.
- A-11 no toca ningún XAML, ningún archivo del editor clásico ni ningún archivo STOP. En `Systems/Selective` solo cambia
  `SelectiveTopePlan.cs`. El Selectivo formado conserva sus topes.

**RED y GREEN, con lo que se midió y lo que no.**

- El RED se obtuvo por sabotaje: con todo el cambio puesto, `SelectiveTopePlan.Available` respondiendo siempre que sí. **No es
  una corrida contra el producto anterior al cambio**: las pruebas nuevas usan API nueva y no compilan contra él. El sabotaje
  reproduce H-6.
  - Core, `StructuralSelectiveTopeTests`: 8 fallos y 5 superadas de 13. El rack estructural colocó, en lateral, frontal, planta
    y BOM: 12, 4, 4 y 8 con un fondo; 6, 8, 2 y 4 con dos fondos y tope compartido; 12, 8, 4 y 8 con dos fondos y uno por fondo;
    12, 12, 4 y 8 con tres fondos. Son las mismas cuentas que el rack formado. Fallaron también la prueba de la regla y la del
    borrador.
  - Las 5 que pasaron con el sabotaje son las tres que fijan el rack formado, la del borrador sin recomposición y la guarda de
    texto.
  - Ventana, `StructuralSelectiveTopeUiTests`: 2 fallos de 2.
- La guarda de texto `OnlyThePlanOfTheTopesResolvesWhereATopeGoesAndWhetherTheRackHasOne` **no tiene corrida RED**.
- GREEN focal de Core, con las pruebas nuevas, las de A-10, la guarda de ramas, las de topes y seguridad del Selectivo y las del
  larguero estructural: 248 superadas y 0 fallos de 248.
- GREEN focal de la ventana, con las pruebas nuevas, la de A-10, `SelectiveSafetyTabTests`, `RackCadSafetyPanelTests` y
  `SelectiveStructuralBeamUiTests`: 53 superadas y 0 fallos de 53.

**Pruebas que cambiaron.** Hay quince pruebas nuevas: trece casos de Core en `StructuralSelectiveTopeTests` y dos de la ventana
en `StructuralSelectiveTopeUiTests`. No se retiró ni se reescribió ninguna prueba que ya existía.

| Obligación | Pruebas |
|---|---|
| A11-INV-01 | `StructuralSelectiveTopeTests.AStructuralSelectivoDrawsNoTopeAndItsBomCountsNone`, seis casos: uno, dos y tres fondos, tope compartido y uno por fondo, tope de larguero y tope de poste, siempre con «en la frontal» marcado. Cero topes en los cortes laterales, la frontal de cada fondo, la planta y el BOM, y los dos planes vacíos. |
| A11-INV-02 | `TheFormedSelectivoKeepsItsTopes`, tres casos con la cuenta fija de las cuatro salidas, y el BOM igual a las piezas del plan. |
| A11-INV-03 | `TheAnswerIsTheOneOfTheRulesAndTheSelectionIsNotTouched` y la guarda de texto `OnlyThePlanOfTheTopesResolvesWhereATopeGoesAndWhetherTheRackHasOne`. `HeaderConstructionDispatchGuardTests` sigue pasando con la tabla sin cambios. |
| A11-INV-04 | `TheDraftOfAStructuralSelectivoSaysItsTopeIsPendingAndKeepsWhatWasChosen`, con la vuelta a formada, `BeforeAValidRecompositionTheWindowHasNothingToSayAboutTheTope` y las dos de `StructuralSelectiveTopeUiTests`: la tarjeta, la nota, el inspector, «Matriz» y el caso sin variante elegida. |
| A11-INV-05 | **Sin prueba y sin cambio.** Espera el bloque y los datos del Owner (decisiones §25). |

**Límites de estas pruebas.**

- La guarda de A11-INV-03 lee el texto del código de `Systems/Selective`. No prueba el comportamiento.
- Las pruebas de la ventana trabajan sobre el modelo de la vista. No construyen el XAML. Eso lo miraría el smoke, que no se ejecutó.
- Las pruebas de Core usan racks de dos frentes iguales. No hay un caso estructural con frentes de distinto número de niveles
  ni con fondos de distinto número de frentes.
- No hay prueba de `RACKEDITAR` ni del diálogo de seguridad clásico sobre un Selectivo estructural: no cambian.

| Evidencia sobre `2afe0fbc`, árbol limpio | Resultado |
|---|---|
| Core Full local, sin filtro | 20 238 superadas, 0 fallos, 403 omitidas, 20 641 total. 6 m 59 s. |
| UI Full local, sin filtro | 3 451 superadas, 0 fallos, 48 omitidas, 3 499 total. 9 m 43 s. |
| Build del Plugin Debug a una salida temporal | 0 errores y 0 advertencias. `1.0.0+2afe0fbc3549abe57285b651638ea297201dd9a8`. AutoCAD estaba abierto con el DLL de §48. |
| CI de push, intento 1 | [CI 47325964096](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47325964096), `event=push`, SHA exacto. Verde en el primer intento, los cuatro jobs. Core: 20 238 superadas y 0 fallos de 20 641. «UI Tests»: 3 451 superadas y 0 fallos de 3 499. |

SDK 8.0.423.

**El modo de fallo repetido de las pruebas de binding no apareció en esta ronda.** Las seis pruebas de §47 pasaron en UI Full
local y en el primer intento del CI. Eso no dice que esté corregido: el fallo es intermitente, A-11 no toca ningún XAML y la
causa sigue sin investigar. La pregunta que §47 dejó al Owner sigue abierta.

**Smoke en AutoCAD: no ejecutado.** Quedó preparado y no se corrió.

- Worktree `D:\i72-a11-2afe0fbc`, en `2afe0fbc3549abe57285b651638ea297201dd9a8`, sin rama y sin cambios. El Plugin Debug se
  compiló ahí: `1.0.0+2afe0fbc3549abe57285b651638ea297201dd9a8`, SHA-256 del DLL
  `8061A0EB9820C3CBD32E4F9EAFA7864CEECE6C95F337998878FAA363BF08A016`.
- El smoke necesita que el Owner apruebe en su equipo que la sesión controle AutoCAD: `NETLOAD` pide un clic en «Load Once»,
  los puntos de inserción se dan con clic y las capturas se toman de la pantalla. La tarjeta de aprobación se mostró el 2026-12-04 y venció sin respuesta. La sesión no la
  sustituyó con clics hechos por script.
- AutoCAD sigue abierto con el DLL de `4c98b49e` y el dibujo de §48, guardado.
- Mientras el smoke no se ejecute, lo que A-11 cambia en el dibujo solo está probado en Core, y lo que cambia en la ventana solo
  en el modelo de la vista. Nadie ha visto el XAML de «Extremos y seguridad» ni «Matriz» con un Selectivo estructural y esta
  regla.

**Revisión.** A-11, su implementación y la lectura de conformidad son de la misma sesión que A-7…A-10 (SAME-SESSION ROLE).
**No hay revisión independiente de A-11.**

**Abierto.**

- **El smoke en AutoCAD de A-11.** Espera el permiso del Owner para controlar AutoCAD.
- A10-INV-05 y A11-INV-05, el tope estructural. Faltan el bloque y los siete datos que lista decisiones §25, y saber si el
  Selectivo usa la misma pieza que el Push Back.
- El fallo repetido del CI. El Owner no ha respondido si un segundo intento basta o si antes hay que corregir la causa.
- El Owner no ha confirmado las lecturas de decisiones §24, §25 y §26 ni las decisiones de la sesión sobre el cómo.
- Los demás elementos de seguridad de un rack estructural no se revisaron: botas, protectores, desviadores, defensas, guías y
  parrillas.
- Lo que §45, §46 y §47 dejan abierto.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS
UI Full local:        PASS
Debug Plugin build:   PASS (salida temporal)
CI exact SHA:         GREEN en el intento 1 (run 47325964096)
Smoke en AutoCAD:     NO EJECUTADO (espera el permiso del Owner para controlar AutoCAD)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8, A-9, A-10 y A-11)
```

## 50. Ronda A-12 — medio frente del Selectivo: poste intermedio, cabecera sin larguero, bota y tramo calculado, sin Candidato (2026-12-05)

[A-12](../../initiatives/I-72-A-12.md) aplica las cuatro correcciones que el Owner ordenó el 2026-12-04
([decisiones §27](../decisions/I-72.md)). Valen para todo Selectivo, de cabeceras formadas o estructurales. La implementó la
misma sesión que A-7…A-11 (SAME-SESSION ROLE). La base es `5ab558f0d2e089a5f1b7fe2983eb0006411b636e`. **Esta ronda no declara
Candidato.**

| Commit | Contenido |
|---|---|
| `41ffde2d7545a4db9ea5139b76ea3a30894a94f5` | A-12, decisiones §27 y contrato. Versionado antes del producto. |
| `849f3557fbd3971385468a977461b946bfa97383` | El tramo calculado se elige (A12-INV-02 y A12-INV-03). |
| `fdb59e25c6ec6474cc7af7e5fc26a079c20f5ac5` | El poste intermedio de un rack estructural es estructural en la frontal (A12-INV-01). |
| `8bca47c38c5b74b77b41fd9ea42d7919a8772482` | Decisiones §28. Versionado antes del commit siguiente. |
| `2b2f55b4f5192941e7384105688e8d359b91ad44` | Una cabecera sin largueros de su fondo no se coloca (A12-INV-04 y A12-INV-07). |
| `8e4e3e6ba2372b65127087fbd7dc54dd3b3ef4ee` | Decisiones §29. Versionado antes del commit siguiente. |
| `9a916a93a88f3fc8c44562c5e174e7c235e2d9cd` | El poste intermedio lleva bota y se elige (A12-INV-05 y A12-INV-06). Último cambio del producto. |
| `b11a01d60d3eb37cbdfa37d48cf6bc7e53f855af` | Corrige una prueba que el commit anterior dejó en rojo. Solo pruebas. **SHA de la ronda.** |

**Un fallo propio en esta ronda, corregido.** El CI de `9a916a93`
([CI 47458918599](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47458918599)) falló en Core: 1 fallo, 20 274
superadas y 403 omitidas de 20 678. El job de la ventana pasó y el build del Plugin se omitió por el fallo.

- Falló `WorkspaceDraftPilotStateTests.EveryInstanceFieldOfTheGraphIsClassifiedInExactlyOneOfTheFourClasses`. Es el censo de
  campos del estado piloto de Push Back. La configuración de la bota es compartida entre Selectivo y Push Back, y el censo no
  tenía clase para los seis campos nuevos.
- La sesión había subido `9a916a93` con la corrida focal amplia en verde y **sin Core Full local**. Esa corrida focal no incluía
  las pruebas de `Workspace`. La corrida local de Core Full sobre `9a916a93` registró el mismo fallo y se detuvo antes de
  terminar: no cuenta como evidencia.
- `b11a01d6` clasifica los seis campos como editables, igual que el otro censo. No cambia el producto.

**Línea base.** La de §49 sobre `2afe0fbc`: Core Full 20 238 superadas de 20 641 y UI Full 3 451 de 3 499, sin fallos.

**Qué cambió en el producto.** 31 archivos de `src` y 11 de pruebas.

- **Tramo calculado.** `SelectiveMedioFrente.CalculatedIndex`: el tramo calculado es el único sin longitud escrita y, si todos
  la tienen, el último. No hay campo nuevo en el diseño. La ventana gana la columna «Se calcula» en la tabla de tramos; es el
  único XAML que A-12 toca, `SelectiveEditorView.xaml`.
- **Poste intermedio estructural.** La frontal lo dibuja por la misma rama que los postes de marco. La tabla de
  `HeaderConstructionDispatchGuardTests` no cambia.
- **Cabecera sin largueros.** `SelectiveCabeceraPresence` dice qué cabeceras se colocan. La frontal, la planta, el lateral, el
  BOM, el separador, la bota, el protector lateral y el desviador le preguntan. Lo que se va con la cabecera está en
  [decisiones §28](../decisions/I-72.md).
- **Bota del poste intermedio.** `SelectiveIntermediateBoots` resuelve qué bota lleva cada poste intermedio. La decisión propia
  se guarda por fondo, frente y orden, en una lista nueva del documento del diseño que solo se escribe cuando hay alguna. La
  tabla por poste de «Seguridad» lista esos postes. Cómo quedó está en [decisiones §29](../decisions/I-72.md).
- A-12 no escribe en ningún archivo STOP ni en el editor clásico. Dinámico y Push Back no cambian: sus documentos guardados son
  iguales byte a byte, y las pruebas que los fijan pasan.

**RED y GREEN, con lo que se midió y lo que no.**

| Corrección | RED | Cómo se obtuvo | GREEN focal |
|---|---|---|---|
| Tramo calculado | 7 fallos y 24 superadas de 31, los siete en `SelectiveCalculatedTramoTests`. | **Sabotaje**: con el cambio puesto, el resolver devuelto a la regla vieja (siempre el último). Las pruebas usan API nueva y no compilan contra el producto anterior. | Core `Selective`: 1 283 de 1 283. Ventana: 587 de 587. |
| Poste intermedio estructural | 1 fallo y 1 superada de 2: falló el rack estructural y pasó el formado. | Corrida contra el producto anterior al cambio. | Core: 4 028 de 4 028. |
| Cabecera sin largueros | 5 fallos y 3 superadas de 8. Con desviadores, 2 fallos y 10 superadas de 12. | Corridas contra el producto anterior al cambio. | Core: 4 634 de 4 634. Ventana: 723 superadas y 1 omitida de 724. |
| Bota del poste intermedio, regla general | 8 fallos y 13 superadas de 21. | Corrida contra el producto anterior al cambio. | Core `SelectiveMedioFrenteA12Tests`: 27 de 27. |
| Bota del poste intermedio, decisión propia | Core: 8 fallos y 19 superadas de 27. Ventana, `RackCadSafetyPanelTests`: 1 fallo y 25 superadas de 26. | **Sabotaje** en cuatro puntos, con el cambio puesto: la decisión no se escribe en el documento, la vista de un fondo toma las decisiones de todos, toda cara da a un pasillo, y el cambio de la tabla no escribe nada. Se deshizo y se comprobó que no quedó ninguna marca. | Core amplio: 10 238 superadas, 0 fallos y 8 omitidas de 10 246. Ventana, `Selective` y `Safety`: 724 superadas y 1 omitida de 725. |

- El sabotaje de la decisión propia no hizo fallar `AnIntermediatePostTakesABotaOfItsOwnOrNoneAndTheOthersKeepTheGeneralRule`:
  usa un rack de un fondo y no pasa por ninguno de los cuatro puntos. Un segundo sabotaje, el poste ignorando su decisión propia, sí la hizo fallar: 4 fallos y 23 superadas de 27. También se deshizo, y el archivo quedó idéntico por hash.
- Las guardas de texto `WhichCabecerasArePlacedIsDecidedInOnePlaceAndTheOutputsAskIt` y
  `TheBotaOfAnIntermediatePostIsResolvedInOnePlace` **no tienen corrida RED**.
- Las pruebas de la ventana del tramo calculado, `SelectiveCalculatedTramoWindowTests`, **no tienen corrida RED**: el sabotaje
  del tramo calculado solo se corrió en Core.

**Pruebas que cambiaron.** Son nuevas `SelectiveCalculatedTramoTests`, `SelectiveCalculatedTramoWindowTests`,
`SelectiveMedioFrenteA12Tests` y, en `RackCadSafetyPanelTests`,
`Selectivo_the_intermediate_post_of_a_medio_frente_carries_its_bota_and_its_row_changes_it_or_takes_it_off`. Nueve pruebas que
ya existían se cambiaron. Siete fijaban la regla anterior y dos son censos de campos:

| Prueba | Qué fijaba | Qué fija ahora |
|---|---|---|
| `SelectiveHalfFrontInsTests.TheGesturesOfTheTramosSayWhatTheyDid` | «Agregar tramo» movía el resto al tramo nuevo y lo decía: «El tramo 2 deja de ser el resto: escribe su longitud.» | «Tramo 3 agregado, con largueros: escribe su longitud. El tramo 2 sigue siendo el que se calcula.» |
| `RackCadSelectiveWindowGapTests.AddingAndRemovingTramosKeepsTheOthersAndTheRestIsTheLast` | Agregar un tramo movía el resto al último. | Se llama `…AndTheCalculatedOne`: agregar no mueve el tramo calculado. |
| `SelectiveMedioFrenteTests.LeftTramoLoaded_ShortLarguerosPlusOneIntermediatePost` | Contaba el poste del extremo junto al tramo vacío. | Lleva el sufijo `_AndNoPostAtTheEmptyEnd`: ese poste no se coloca. |
| `SelectiveMedioFrenteTests.RightTramoLoaded_LargueroIsTheCalculatedRemainder` | Lo mismo, en el otro extremo. | Sin la cabecera del extremo vacío. |
| `SelectiveMedioFrenteTests.Planta_TwoTramos_IntermediateCabecera_ShortLargueros` | Lo mismo, en la planta. | Sin la cabecera del extremo vacío. |
| `RackCadSelectiveFidelityTests.TheCalculatedValuesAreThoseOfTheDraftAndTheCountsAreTheBom`, caso medio frente | 9 cabeceras y 6 separadores. | 8 cabeceras y 4 separadores. |
| `SelectivePostSafetySummaryTests.An_intermediate_post_of_a_medio_frente_has_its_own_row_with_its_desviadores` | 0 botas en el poste intermedio: «la planta pone botas solo en los postes de marco». | 2 botas. |
| `PushBackEditableStateCopyTests`, censo CT-PBT1B-06 | La lista cerrada de campos del estado de Push Back. | Clasifica los seis campos nuevos de la configuración de la bota, que es compartida, y el estado rico de la prueba los lleva. |
| `WorkspaceDraftPilotStateTests`, censo del estado piloto | La lista cerrada de campos del estado piloto de Push Back. | Clasifica los mismos seis campos. Es la prueba que falló en el CI de `9a916a93`. |

| Obligación | Pruebas |
|---|---|
| A12-INV-01 | `SelectiveMedioFrenteA12Tests.TheIntermediatePostIsDrawnInTheFrontalAsThePostsOfTheFramesOfItsRack`, estructural y formado. `HeaderConstructionDispatchGuardTests` pasa con la tabla sin cambios. |
| A12-INV-02 | `SelectiveCalculatedTramoTests`: el índice calculado, los mismos largueros con el calculado en cualquier posición, el ajuste de los tramos guardados y el frente entero con más de un tramo sin longitud. |
| A12-INV-03 | `SelectiveCalculatedTramoWindowTests` y las dos de `RackCadSelectiveWindowGapTests` de la tabla anterior. |
| A12-INV-04 | `InTheCaseOfTheImageTheCabeceraBetweenTheTwoGapsIsNotPlacedNorItsSeparadorNorItsBota` (7 cabeceras), `WithOneFondoThePostBetweenTheTwoGapsHasNoCabeceraNoBotaAndNoCorte` (4), `ACabeceraAtAnEndOfTheRackAndAnIntermediateOneBetweenTwoEmptyTramosAreNotPlacedEither`, `AWholeFrontAndASplitThatDoesNotFitKeepEveryCabecera` y `ADesviadorIsNotPlacedOnACabeceraThatIsNotPlacedAndTheGridOfTheOthersDoesNotMove`. |
| A12-INV-05 | `InTheCaseOfTheImageEachIntermediatePostCarriesTheBotaOfTheFaceThatGivesToTheAisle` (7 botas en la planta y 7 en el BOM), `WithOneFondoTheIntermediatePostCarriesTheTwoBotasOfAFramePost` (8), `TheBotaOfTheIntermediatePostIsTheOneOfTheGeneralRuleOfTheRack`, `WithTheSameMedioFrenteInTheTwoFondosTheIntermediateLineCarriesTheBotasOfAFrameLine` y `AnIntermediatePostOfAFondoBetweenTwoOthersGivesToNoAisleAndCarriesNoBota`. **La última fija que un poste intermedio de un fondo de en medio no lleva bota**: es la lectura de [decisiones §29](../decisions/I-72.md), no una palabra del Owner. |
| A12-INV-06 | `AnIntermediatePostTakesABotaOfItsOwnOrNoneAndTheOthersKeepTheGeneralRule`, `TheDecisionOfAnIntermediatePostIsOfItsFondo`, `TheDecisionOfAnIntermediatePostIsSavedInTheDrawingAndADrawingOfBeforeOpensWithNone`, `TheTableByPostListsEachIntermediatePostWithItsBotaAndItIsChangedThere`, `TheRowOfAnIntermediateLineOfTwoFondosIsOneAndItsDecisionGoesToTheTwoPosts` y la prueba nueva de `RackCadSafetyPanelTests`. |
| A12-INV-07 | `ThePresenceSaysWhichCabecerasOfTheImageArePlaced` y la guarda de texto `WhichCabecerasArePlacedIsDecidedInOnePlaceAndTheOutputsAskIt`. |

**Límites de estas pruebas.**

- Las dos guardas de texto leen el código de `Systems/Selective`. No prueban el comportamiento.
- Las pruebas de la ventana trabajan sobre el modelo de la vista, salvo una:
  `SelectiveCalculatedTramoWindowTests.TheTableMarksTheCalculatedTramoAndUiAutomationMarksAnother` construye la vista del editor
  y mira la marca «se calcula» sin errores de binding. La fila del poste intermedio en «Seguridad» solo se ha visto en el modelo
  de la vista. Lo demás lo miraría el smoke, que no se ejecutó.
- «Guardar y abrir» se prueba sobre el documento del diseño, no sobre un `.dwg`.
- No hay prueba del editor clásico. Decisiones §29 dice lo que se leyó en su código sobre la pérdida de las decisiones de los
  postes intermedios.
- No hay prueba de `RACKEDITAR` sobre un rack ya dibujado que deja de tener una cabecera o un corte lateral.
- Las cotas y las defensas no se revisaron frente a una cabecera que no se coloca.

| Evidencia sobre `b11a01d6`, árbol limpio | Resultado |
|---|---|
| Core Full local, sin filtro | 20 275 superadas, 0 fallos, 403 omitidas, 20 678 total. 20 m 15 s. |
| UI Full local, sin filtro | 3 457 superadas, 0 fallos, 48 omitidas, 3 505 total. 14 m 55 s. |
| Build del Plugin Debug en un worktree aparte del mismo SHA | 0 errores y 0 advertencias. `1.0.0+b11a01d60d3eb37cbdfa37d48cf6bc7e53f855af`. |
| CI de push | [CI 47462452804](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47462452804), `event=push`, SHA exacto. Verde en el primer intento, los cuatro jobs. Core: 20 275 superadas y 0 fallos de 20 678. «UI Tests»: 3 457 superadas y 0 fallos de 3 505. |

SDK 8.0.423.

**El modo de fallo repetido de las pruebas de binding no apareció en esta ronda.** UI Full local no tuvo fallos, y el job de la ventana pasó al primer intento en los dos CI de la ronda. Eso no dice que esté corregido: el fallo es intermitente y la causa sigue sin investigar. La pregunta que §47 dejó al Owner sigue abierta.

Las corridas locales tardaron más que en §49: Core Full, 20 m 15 s contra 6 m 59 s; UI Full, 14 m 55 s contra 9 m 43 s. No se investigó por qué.

**Smoke en AutoCAD: no ejecutado.** Ni el de A-11 ni el de A-12.

- El smoke necesita que el Owner apruebe en su equipo que la sesión controle AutoCAD. La tarjeta de aprobación se mostró el
  2026-12-04 y venció sin respuesta. La sesión no la sustituyó con clics hechos por script.
- Quedó preparado. Worktree `D:\i72-a12-b11a01d6`, en `b11a01d60d3eb37cbdfa37d48cf6bc7e53f855af`, sin rama y sin cambios. El Plugin Debug se compiló ahí: `1.0.0+b11a01d60d3eb37cbdfa37d48cf6bc7e53f855af`, SHA-256 del DLL `098B94081667C054B9E5CF8BEB1CDBA4E6921A6F3F5F8D443D2BF1C1FEA7A7AF`. El worktree de §49, `D:\i72-a11-2afe0fbc`, está en el producto de A-11 y ya no sirve: el smoke pendiente se
  hará sobre el producto de A-12 y cubrirá las dos enmiendas.
- En el equipo hay un AutoCAD abierto que no es el proceso de §48. La sesión no lo miró ni lo tocó: no sabe qué DLL tiene
  cargado.
- Mientras el smoke no se ejecute, lo que A-12 cambia en el dibujo solo está probado en Core, y lo que cambia en la ventana solo
  en el modelo de la vista. Nadie ha visto en AutoCAD el caso de la imagen del Owner con estas reglas.

**Revisión.** A-12, su implementación y la lectura de conformidad son de la misma sesión que A-7…A-11 (SAME-SESSION ROLE).
**No hay revisión independiente de A-12.**

**Abierto.**

- **El smoke en AutoCAD de A-11 y A-12.** Espera el permiso del Owner para controlar AutoCAD.
- El Owner no ha confirmado las lecturas ni las decisiones de la sesión de decisiones §27, §28 y §29. En particular: la
  identidad del poste intermedio por fondo, el poste intermedio de un fondo de en medio sin bota y el desviador de una cabecera
  que no se coloca.
- El diálogo clásico de seguridad pierde las decisiones de los postes intermedios al aceptarlo, y el diálogo clásico de tramos
  no sabe mostrar un frente cuyo tramo calculado no es el último. El editor clásico no se modifica.
- A10-INV-05 y A11-INV-05, el tope estructural. Faltan el bloque y los datos que lista decisiones §25.
- El fallo repetido del CI. El Owner no ha respondido si un segundo intento basta o si antes hay que corregir la causa.
- Lo que §45 a §49 dejan abierto.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS
UI Full local:        PASS
Debug Plugin build:   PASS (worktree aparte del mismo SHA)
CI exact SHA:         GREEN en el intento 1 (run 47462452804); el de 9a916a93 fue ROJO por una prueba propia (run 47458918599)
Smoke en AutoCAD:     NO EJECUTADO (espera el permiso del Owner para controlar AutoCAD)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-12)
```

## 51. Smoke técnico en AutoCAD sobre `b11a01d6` — A-11 pasa; A-12 pasa salvo H-7, sin Candidato (2026-12-06)

Smoke enfocado en A-11 y A-12: un Selectivo de dos fondos con el caso de la imagen del Owner, de cabeceras formadas y
estructurales. El Owner lo ordenó el 2026-12-06 («Ejecuta el smoke») y aprobó en su equipo que la sesión controlara AutoCAD.
Lo ejecutó la misma sesión que implementó A-11 y A-12 (SAME-SESSION ROLE). **No es la Owner Validation y no repite el smoke
completo de §46.** Los pasos ejercitados pasan, con un hallazgo nuevo, **H-7**: la frontal de un fondo dibuja la bota de una
cabecera del otro fondo que no se coloca. Por H-7, **A12-INV-04 no queda en PASS**. El commit que añade esta sección solo toca
documentos. El producto y las pruebas son los de `b11a01d60d3eb37cbdfa37d48cf6bc7e53f855af`. **Esta ronda no declara
Candidato.**

**Identidad para NETLOAD.**

| Dato | Valor |
|---|---|
| Worktree del build | `D:\i72-a12-b11a01d6`, en `b11a01d60d3eb37cbdfa37d48cf6bc7e53f855af` sin rama y sin cambios. Es el que §50 dejó preparado. |
| Build | Plugin Debug de ese worktree, el de §50. |
| DLL | `D:\i72-a12-b11a01d6\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+b11a01d60d3eb37cbdfa37d48cf6bc7e53f855af` |
| SHA-256 del DLL | `098B94081667C054B9E5CF8BEB1CDBA4E6921A6F3F5F8D443D2BF1C1FEA7A7AF`, el de §50. Se volvió a calcular al terminar. |
| AutoCAD | 2025, ACADVER `25.0s (LMS Tech)`. Proceso nuevo, creado para este smoke. En el equipo había otro AutoCAD abierto, del Owner, con la biblioteca de bloques. La sesión no le envió nada y sigue abierto con su dibujo. |
| Carga | `NETLOAD` con «Load Once», en el proceso nuevo. **Esta vez no se listaron los módulos cargados del proceso.** |
| Biblioteca de bloques | `D:\Base_de_datos_AutoCAD_V.0.dwg`, SHA-256 `C3A9AD29443923BD11888EC8E13FB3059EBC77A44B81DC4A13E1109A586F516A`, el de §44, §46 y §48. Estuvo abierta en el AutoCAD del Owner durante todo el smoke. Se calculó antes y después y no cambió. |

**Método.**

- Un dibujo nuevo, `smoke-a12-formado.dwg`, con `INSUNITS = 4`. Un solo rack, «A12-formado», que se fue cambiando con
  «Actualizar».
- El proceso de AutoCAD del smoke lo creó la sesión por COM, aparte del que ya estaba abierto. Todas las lecturas y las órdenes
  por COM fueron a ese proceso, identificado por su PID.
- La ventana `RACKCAD` se manejó con UI Automation. Los cinco puntos de inserción se dieron con clic en el dibujo.
- El dibujo se leyó por COM: referencias del espacio modelo, contenido de cada definición de vista, y posición, espejo y
  parámetros de las piezas. El texto de la línea de órdenes se leyó de `LASTPROMPT`. El BOM se leyó de la página «BOM»,
  siempre después de «Calcular de nuevo».
- Cada paso se ejecutó una vez.
- Capturas que la sesión abrió y miró: la tabla de tramos de F1 y de F2, la frontal del fondo 1, la planta, el lateral del
  poste 2, la base del poste central en la frontal del fondo 2 y «Seguridad» tras reabrir el dibujo. Lo demás se leyó por UI
  Automation y por COM, no en la pantalla.
- Incidencias del probador.
  - La ventana flota sobre el dibujo y dejaba libre una franja estrecha. Las cinco vistas se colocaron en esa franja y quedan
    cerca unas de otras. Las cuentas no dependen de eso: se leen por definición de vista.
  - Un paso de UI Automation falló al invocar «Topes en todas las celdas». El botón estaba deshabilitado: elegir la variante ya
    marca todas las celdas. Se leyó el estado y se siguió.

**El rack.** Selectivo de dos fondos de 42 in, separados 12 in, con dos frentes de 96 in y cuatro niveles. N1 va en el piso,
así que son tres niveles con larguero. Cabeceras de 240 in. Botas «Protector bota tipo H», con el lado general «Izquierda y
Derecha». En el fondo 1, F1 se partió en un tramo de 60 in con largueros y un hueco, y F2 en un hueco y un tramo de 72.5 in con
largueros. El fondo 2 quedó entero. Es el caso de la imagen del Owner: dos medios frentes contrarios en el fondo 1. P1, P2 y P3
son los postes de marco; P2 es el central, entre los dos huecos.

**Resultado por paso, rack formado.**

| Paso | Resultado |
|---|---|
| A12-INV-03 · «Partir el frente» en F1 del fondo 1 | PASS: la tabla trae las columnas «Tramo», «Longitud (in)», «Con largueros», «Se calcula» y «Acciones». El tramo 1 nace con largueros y el 2 vacío, y el calculado es el 2: «F1 de ≈ 96 in en 2 tramos. Se calcula el tramo 2: lo que sobra del frente.» Con 60 escrito en el tramo 1, el 2 dice «(resto) ≈ 32.5 in». |
| A12-INV-03 · elegir el tramo calculado en F2 | PASS: con el larguero pasado al tramo 2, se marcó «Se calcula» en el tramo 1. La ventana dice «Ahora se calcula el tramo 1. Escribe la longitud del tramo 2.» Con 72.5 escrito, el tramo 1 dice «(resto) ≈ 20 in». |
| A12-INV-04 · «Rack» y «Seguridad», antes de insertar | PASS: «Cabeceras: 7», con «En los 2 fondos, más las de medio frente. Una no se coloca: no le llega ningún larguero.» «Seguridad» dice «7 botas · 0 protectores · 0 desviadores · 6 separadores, en 5 postes.» |
| Insertar cinco vistas: frontal de cada fondo, lateral de los postes 1 y 2, y planta | PASS: `RackCad ID18: COMPLETED (5/5). BATCH_COMPLETED` y cinco referencias en el espacio modelo. |
| A12-INV-04 · frontal del fondo 1 | PASS: 4 postes, en X = 0, 63.5, 123 y 199. Ninguno en 99.5, el del poste central. 3 largueros arrancan en X = 0.75 y 3 en X = 123.75. |
| A12-INV-04 · planta | PASS: 7 cabeceras. Las del fondo 1, en Y = 0, 63.5, 123 y 199. Las del fondo 2, en Y = 0, 99.5 y 199. El fondo 1 no tiene cabecera en Y = 99.5. 2 separadores, uno en cada extremo; ninguno en el poste central. Largueros: 2 de 60 in, 2 de 72.5 in y 4 de 96 in. |
| A12-INV-04 · lateral del poste 2 | PASS en la cuenta: una sola cabecera (2 postes y 2 placas base), sin separador y con 1 bota. El lateral del poste 1 trae dos cabeceras, 3 separadores y 2 botas. Ver la observación sobre dónde se dibuja. |
| A12-INV-04 · BOM | PASS: 44 componentes y 197 piezas por copia. Cabecera × 7. Larguero de 60 in × 6, de 72.5 in × 6 y de 96 in × 12. Bota × 7. Separador × 6. |
| A12-INV-04 · la bota de la cabecera que no se coloca | **FAIL en la frontal del fondo 2 (H-7).** En la planta, el lateral, la tabla y el BOM esa bota no sale. |
| A12-INV-05 · bota de los postes intermedios | PASS: la planta trae 7 botas. Cuatro en la cara del pasillo del fondo 1, en Y = 0, 63.5, 123 y 199: las dos de 63.5 y 123 son las de los postes intermedios. Tres en la cara del pasillo del fondo 2, en Y = 0, 99.5 y 199. La frontal del fondo 1 dibuja bota en los dos postes intermedios. El BOM cuenta las 7. |
| A12-INV-06 · tabla por poste de «Seguridad» | PASS: lista «F1 · intermedio 1» y «F2 · intermedio 1», marcadas «de medio frente», con «1 pieza» cada una. P1 y P3 dicen «2 piezas» y P2, «1 pieza». |
| A12-INV-02 y A12-INV-03 · cambiar el tramo calculado de un rack ya dibujado | PASS: abierto desde la lista del dibujo, F2 conserva «Se calcula el tramo 1» y 72.5 en el tramo 2. Al marcar el tramo 2, la ventana dice «Ahora se calcula el tramo 2. El tramo 1 queda escrito con la medida que tenía: 20 in.»; el tramo 1 queda con «20» y el 2 con «(resto) ≈ 72.5 in». Tras «Aplicar tramos» y «Actualizar», la planta trae los mismos largueros (60, 72.5 y 96 in) y los postes no se mueven. |
| A12-INV-06 · quitar la bota de un poste intermedio | PASS: «Botas en F1 · intermedio 1» = «Ninguna». La fila dice «Propia · 0 piezas» y el panel, «En el dibujo: 6 botas, en 4 de 5 postes.» Tras «Actualizar», la planta trae 6 botas y ninguna en Y = 63.5; la frontal del fondo 1 dibuja bota en 0, 123 y 199 y no en 63.5. El BOM siguiente cuenta bota × 6. |
| A-11 · rack formado con topes | PASS: con la variante «Larguero tope de 3», la ventana dice «En el dibujo: 6 topes, en 6 de 6 celdas con larguero.» Tras «Actualizar», el lateral del poste 1 trae 3 topes y la planta 2, con `LONGITUD` 60.25 y 72.75. BOM: 49 componentes y 202 piezas, con Tope de 60.25 in × 3 y de 72.75 in × 3. |

**Resultado por paso, rack estructural y vuelta a formado.**

| Paso | Resultado |
|---|---|
| El mismo rack: Tipo = «Estructural atornillada» y «Actualizar» | PASS: «Poste» pasa a `POSTE_CPS_3_X_5.21_TROQUEL_REDONDO` y «Larguero» a `LARGUERO_ESCALON_TROQUEL_REDONDO`. Las cinco vistas se redibujan: `frontal x2, lateral x2, planta x1`. |
| A12-INV-01 · frontal del fondo 1 del rack estructural | PASS: 4 postes, en X = 0, 63.494, 122.988 y 198.988. Los cuatro son la misma definición, con `POSTE_CPS_3_X_5.21_TROQUEL_REDONDO_FRONTAL` y `PLACA_BASE_DE_CABECERA_SOLDADA_DE_PLACA_CALIBRE_3_8_FRONTAL`: los dos intermedios son iguales a los de marco. La planta trae 7 cabeceras con poste CPS, `PLACA_CELOSIA_M` y celosía de ángulo. |
| A-11 · el rack estructural no dibuja topes | PASS: ninguna de las cinco definiciones de vista trae una pieza de tope. Tienen 19, 77, 23, 18 y 37 entidades. |
| A-11 · BOM del rack estructural | PASS: 43 componentes y 294 piezas, sin «Tope». Cabecera × 7. Larguero de 60 in × 6, de 72.51 in × 6 y de 96 in × 12. Bota × 6. «Separador de cabecera estructural calibre 14» × 6. |
| A-11 · la ventana del rack estructural | PASS: «Pendiente. El tope de la cabecera estructural es una pieza propia que aún no está en el catálogo: este rack no dibuja ni cuenta topes. Marcado en 6 de 6 celdas con larguero.» y «En el dibujo: ningún tope (pendiente).» En «Matriz», «Tope (T)» sigue marcado y las celdas no llevan la marca de tope. |
| A-11 · el mismo rack: Tipo = «Formada» y «Actualizar» | PASS: «Poste» vuelve al omega y «Larguero» al de calibre 14. El lateral del poste 1 trae otra vez 3 topes, en Y = 74.16, 144.16 y 214.16, y la planta 2, de 60.25 y 72.75. Los postes de la frontal del fondo 1 vuelven a 0, 63.5, 123 y 199. BOM: 49 componentes y 202 piezas, línea por línea el de antes de pasar a estructural. |
| A12-INV-06 y A12-INV-02 · guardar, cerrar y reabrir el dibujo | PASS: el dibujo se guardó, se cerró y se volvió a abrir en el mismo proceso de AutoCAD. La ventana lo lista de nuevo y el editor abre en «Limpio». «Botas en F1 · intermedio 1» sigue en «Ninguna», con «Propia · 0 piezas», y el resumen sigue en «6 botas · 0 protectores · 0 desviadores · 6 separadores, en 5 postes.» F2 conserva el tramo 1 escrito, «20», y el tramo 2 calculado, «(resto) ≈ 72.5 in». F1 conserva «60» y «(resto) ≈ 32.5 in». Topes: «En 6 de 6 celdas con larguero · 6 piezas.» «Cabeceras» sigue diciendo que una no se coloca. |
| Cierre | El editor se cerró sin cambios pendientes y el proceso del smoke se cerró con `DBMOD = 0`, sin preguntas. |

**H-7 — la frontal del fondo 2 dibuja una bota que no existe.**

- La frontal del fondo 2 trae 6 símbolos de bota: dos en cada uno de sus tres postes, en X = 0, 99.5 y 199. Uno es el de la
  cara del pasillo del fondo 1 y el otro, espejado, el de la cara del pasillo del fondo 2.
- En P2 (X = 99.5) solo existe una bota, la del fondo 2. La otra sería la de la cabecera del fondo 1 que no se coloca. La
  planta trae ahí una sola, el lateral del poste 2 trae una, la tabla dice «1 pieza» y el BOM cuenta la de la planta.
- Los dos símbolos se enciman y son simétricos. En la captura de la base del poste no se distingue uno de dos: el defecto se ve
  al leer la definición de la vista, no en la pantalla. El BOM no cambia.
- Causa leída en el código, sin prueba que la fije: `SelectiveFrontalBuilder` pide la seguridad de los postes de marco sin
  decir qué fondos tienen cabecera en esa línea. `SelectivePlantaBuilder` sí lo dice, con `presence.Frame(...)` del primer y
  del último fondo.
- Contradice A12-INV-04: la bota de una cabecera que no se coloca no debe salir. Ninguna prueba de §50 lo detectó.
- **No se corrigió.** Corregirlo es un cambio de producto: SHA nuevo, y con él Core Full, UI Full, CI y smoke otra vez. Queda
  a la orden del Owner.

**Observaciones para el Owner.**

- **Dónde dibuja el lateral del poste 2 su única cabecera.** La dibuja en el origen del corte, de 0 a 42 in, que es donde el
  lateral del poste 1 dibuja la del fondo 1. La cabecera que existe ahí es la del fondo 2. El código lo hace a propósito: la
  primera cabecera colocada ancla el corte. Quien compare los dos laterales puede leerla como la del fondo 1.
- **«Se calcula» no sigue al hueco por sí sola.** Al partir, el tramo calculado es el vacío. Si después se cambia qué tramo
  lleva largueros, la marca se queda donde estaba y hay que moverla a mano.
- **Por qué importa cuál se calcula.** En este rack el tramo con largueros de F2 quedó como el calculado. Al pasar a
  estructural, el poste CPS cambió el reparto y ese larguero pasó de 72.5 a 72.51 in en el BOM. Al volver a formada volvió a
  72.5. Con el hueco como calculado, el larguero conserva la medida escrita. La planta estructural no se leyó para esa medida.
- **La nota de la tabla de tramos** termina siempre en «Se escribe con «Aplicar tramos».», también cuando ya se aplicaron.
- **Los topes siguen los tramos del fondo 1.** El tope central, compartido entre fondos, mide 60.25 y 72.75 in, lo de los
  tramos con largueros del fondo 1. El fondo 2 tiene largueros de 96 in en los dos frentes. El lateral del poste 2 no trae
  tope: ninguno llega a esa línea. Es la regla de topes anterior a A-11 y a A-12. **No se revisó si es lo que el Owner quiere
  para un medio frente que solo está en un fondo.**

**No ejercitado.**

- Un rack de un fondo (el caso de 4 cabeceras), uno de tres fondos o más (el poste intermedio del fondo de en medio, sin bota),
  una cabecera del extremo del rack junto a un tramo vacío y una intermedia entre dos tramos vacíos.
- El desviador y el protector lateral frente a una cabecera que no se coloca.
- Una bota propia de un poste intermedio distinta de «Ninguna»: solo una cara, o las dos. «Todos los postes al general».
- «Aplicar tramos» negándose: un tramo no calculado sin longitud y un reparto que no cabe. Más de dos tramos y «Agregar
  tramo».
- Un dibujo anterior a A-12, abierto y actualizado: la lectura del tramo calculado como el último y la falta de decisiones
  propias.
- Abrir el dibujo guardado en un proceso nuevo de AutoCAD. Se reabrió en el mismo proceso, con el Plugin ya cargado.
- El editor clásico: `RACKEDITAR`, su diálogo de seguridad y su diálogo de tramos. `RACKDUPLICAR` e «Insertar» como copia.
- En el rack estructural, las botas y los separadores solo se contaron. No se miró en pantalla la frontal estructural.
- De A-11: una marca de tope que no sea la de todas las celdas, y la variante `POSTE_3_1_5_8_TOPE`.
- Las cotas y las defensas frente a una cabecera que no se coloca.
- **Nada de Dinámico ni de Push Back.** El smoke completo de la integración es de `ca864843` (§46) y no se repitió sobre este
  SHA.

**Evidencia local, sin versionar.** Está en `D:\i72-smoke\a12-20261206\`: el dibujo, `com-log.txt`, `uia-log.txt`, los volcados
de las definiciones de vista y del BOM de cada paso, y siete capturas. Las capturas muestran la pantalla del
equipo y el repositorio es público, por eso no se versionan. SHA-256 del dibujo guardado:
`811BFF8FD1B099037D2CF416BA57E8D7DB2AECF0B2BE43EE27B9F24B4DE57A9F`.

**Límites.**

- SAME-SESSION ROLE. No hay revisión independiente de este smoke.
- UI Automation invoca los controles por su patrón. Solo los cinco puntos de inserción fueron clics reales.
- Un solo rack y un solo dibujo. Cada paso, una vez.
- La identidad del Plugin se apoya en la ruta dada a `NETLOAD`, en que el proceso era nuevo y en que la ventana mostró lo que
  solo trae A-12. No se listaron los módulos del proceso, como sí se hizo en §46 y §48.
- Cualquier corrección nueva cambia el SHA sellado en el DLL y obliga a repetir Core Full, UI Full, CI y smoke.

**Abierto.**

- **H-7.** Espera la orden del Owner.
- Lo que §50 deja abierto, salvo el smoke: las lecturas y decisiones de decisiones §27, §28 y §29 sin confirmar, los dos
  diálogos del editor clásico, el tope estructural (A10-INV-05 y A11-INV-05) y el fallo repetido del CI.
- El smoke completo sobre el SHA que vaya a ser Candidato.
- La Owner Validation, con los pasos de A-8 a A-12.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS (§50)
UI Full local:        PASS (§50)
Debug Plugin build:   PASS (worktree D:\i72-a12-b11a01d6)
CI exact SHA:         GREEN en el intento 1 (run 47462452804)
Smoke en AutoCAD:     enfocado en A-11 y A-12 sobre b11a01d6: A-11 PASS; A-12 PASS salvo H-7 (A12-INV-04, bota de mas en la
                      frontal del otro fondo); el completo es de ca864843 (§46) y no se repitio
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-12)
```

## 52. Ronda H-7 — la frontal de un fondo no dibuja la bota de una cabecera que no se coloca, sin smoke y sin Candidato (2026-12-06)

El smoke de §51 dejó abierto el hallazgo H-7. El Owner respondió «Sí, corrige H-7» el 2026-12-06
([decisiones §30](../decisions/I-72.md)). Lo corrigió la misma sesión que A-7…A-12 (SAME-SESSION ROLE). La base es
`3287b90135b6d8bcff909e3b71fb33aa2c004241`. **Esta ronda no declara Candidato y no tiene smoke.**

| Commit | Contenido |
|---|---|
| `9d2b4a202f4617b1b9881403226e1a7e6d482353` | Decisiones §30 y contrato. Versionado antes del producto. |
| `77eddd667b77ebfaa0381ce609a5c82afe8d613f` | La corrección y sus pruebas. **SHA de la ronda.** |

**Línea base.** La de §50 sobre `b11a01d6`: Core Full 20 275 superadas de 20 678 y UI Full 3 457 de 3 505, sin fallos.

**Qué cambió en el producto.** 4 archivos de `src` y 1 de pruebas.

- **Causa.** La frontal de un fondo se arma con una copia del rack que solo tiene ese fondo. En un poste de marco dibujaba
  siempre las dos botas de la línea del poste. La planta y el corte lateral ya preguntaban si la cabecera de cada extremo de la
  línea está colocada; la frontal no podía, porque su copia no sabía nada de los otros fondos.
- **La copia dice de qué rack sale.** `SelectiveRackSystem` gana `ViewOf` y `ViewFondo`: el rack del que la copia es vista y el
  fondo que muestra. Son derivados y no se guardan. Los escribe `SelectiveDepthLayout.FondoSystemView`; la copia de una copia
  conserva los de la primera.
- **Los extremos de la línea.** `SelectiveCabeceraPresence.LineEnds` dice si están colocadas las cabeceras de los dos extremos
  de la línea de un poste: la del primer fondo que llega al poste y la del último.
- **La frontal pregunta.** `SelectiveFrontalBuilder` le pregunta al rack entero y pasa los dos extremos a la colocación de la
  bota, con los mismos parámetros que ya usaban la planta y el corte. Un rack de un solo fondo no pregunta nada.
- No cambian la planta, el corte lateral, el BOM, las botas de los postes intermedios, el protector lateral ni el documento
  guardado. No hay campo nuevo en la configuración compartida de seguridad, así que los dos censos de Push Back no se tocan.
- No se escribe en ningún archivo STOP ni en el editor clásico. La vista previa y los dibujos del editor clásico usan el mismo
  constructor y la misma copia; eso se leyó en el código y no se ejecutó.

**RED y GREEN, con lo que se midió y lo que no.** Todo en `SelectiveMedioFrenteA12Tests`.

| Paso | Resultado | Cómo se obtuvo |
|---|---|---|
| RED | 3 fallos y 27 superadas de 30. | Corrida contra el producto anterior al cambio, con dos pruebas nuevas escritas antes de corregir: una teoría de dos casos y un hecho. |
| GREEN focal | 32 de 32. | Con el cambio puesto y dos pruebas más. |

- Los dos casos de `InTheCaseOfTheImageTheFrontalOfTheOtherFondoDoesNotDrawTheBotaOfTheCabeceraThatIsNotPlaced`, formado y
  estructural, fallaron igual: se esperaba `[True]`, solo la bota lejana, y salió `[False, True]`.
- `TheFrontalOfEveryFondoDrawsAtAFramePostTheBotasThePlantaDrawsOnThatLine` falló con «the image in fondo 1 of two, frontal of
  fondo 2, post 2: the planta has [far] and the frontal draws [near,far]». Es H-7 tal como se vio en §51.
- Esa prueba recorre nueve racks y se detiene en el primer fallo. En RED solo se vio fallar el segundo rack; el primero, sin
  medio frente, pasó. **Los otros siete no tienen corrida RED propia.**
- `TheLineOfAPostEndsInItsFirstAndItsLastFondoAndThePresenceSaysWhichOfTheTwoCabecerasArePlaced` y
  `TheViewOfAFondoSaysWhichRackItShowsAndAViewOfAViewKeepsIt` usan API nueva y no compilan contra el producto anterior. **No
  tienen corrida RED**, y no se hizo sabotaje.

| Obligación | Pruebas |
|---|---|
| A12-INV-04, «ni su bota», en la frontal de otro fondo (H-7) | `InTheCaseOfTheImageTheFrontalOfTheOtherFondoDoesNotDrawTheBotaOfTheCabeceraThatIsNotPlaced`: en el caso de la imagen, la frontal del fondo 2 dibuja en el poste central solo la bota lejana, y en los dos extremos del rack las dos. |
| La frontal y la planta dicen lo mismo en cada línea | `TheFrontalOfEveryFondoDrawsAtAFramePostTheBotasThePlantaDrawsOnThatLine`. Nueve racks formados: sin medio frente; el caso de la imagen en el fondo 1 de dos, en el fondo 2 de dos, en el fondo 1 de tres, en el fondo de en medio de tres y en los dos fondos de los extremos de tres; con botas solo en la entrada; con botas solo atrás; y un fondo más corto que el otro. En cada uno, la cuenta de botas de la planta es la del BOM. |
| Los extremos de la línea | `TheLineOfAPostEndsInItsFirstAndItsLastFondoAndThePresenceSaysWhichOfTheTwoCabecerasArePlaced`. |
| La copia de un fondo | `TheViewOfAFondoSaysWhichRackItShowsAndAViewOfAViewKeepsIt`: el rack no es vista de nadie y no cambia; la copia de una copia sigue siendo ese fondo de ese rack; un rack dado entero a la frontal se pregunta a sí mismo. |

Ninguna prueba anterior cambió.

**Límites de estas pruebas.**

- La prueba de concordancia compara la frontal con la planta. Si las dos se equivocaran igual, no lo vería. La planta del caso
  de la imagen sí se vio en AutoCAD (§51).
- Los nueve racks de esa prueba son formados. El rack estructural solo está en la prueba del caso de la imagen.
- El protector lateral en la frontal no cambió y no tiene prueba nueva. Se leyó el código: la frontal lo dibuja en el poste de
  un fondo cuya cabecera está colocada, y la planta lo pone siempre que alguna cabecera de la línea esté colocada.
- No hay prueba del editor clásico.
- Dinámico y Push Back no usan la copia de un fondo. No tienen prueba nueva; Core Full pasa.
- Nada de esto se ha visto en AutoCAD.

| Evidencia sobre `77eddd66`, árbol limpio | Resultado |
|---|---|
| Core Full local, sin filtro | 20 280 superadas, 0 fallos, 403 omitidas, 20 683 total. 6 m 16 s. Cinco más que en §50: las pruebas nuevas. |
| UI Full local, sin filtro | 3 457 superadas, 0 fallos, 48 omitidas, 3 505 total. 11 m 3 s. |
| Build del Plugin Debug en un worktree aparte del mismo SHA | 0 errores y 0 advertencias. `1.0.0+77eddd667b77ebfaa0381ce609a5c82afe8d613f`. |
| CI de push | [CI 47665073366](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47665073366), `event=push`, SHA exacto. Verde en el primer intento, los cuatro jobs. Core: 20 280 superadas y 0 fallos de 20 683. «UI Tests»: 3 457 superadas y 0 fallos de 3 505. |

SDK 8.0.423. El commit de decisiones `9d2b4a20` se subió junto con `77eddd66` y no tiene corrida de CI propia.

**El modo de fallo repetido de las pruebas de binding no apareció en esta ronda.** UI Full local no tuvo fallos y el job de la
ventana pasó al primer intento. Eso no dice que esté corregido. La pregunta que §47 dejó al Owner sigue abierta.

**Smoke en AutoCAD: no ejecutado.**

- El permiso de §51 para controlar AutoCAD ya no estaba vigente. La tarjeta de aprobación se mostró el 2026-12-06, después de
  las suites, y venció sin respuesta. La sesión no la sustituyó con clics hechos por script.
- Quedó preparado. Worktree `D:\i72-h7-77eddd66`, en `77eddd667b77ebfaa0381ce609a5c82afe8d613f`, sin rama y sin cambios. El
  Plugin Debug se compiló ahí. SHA-256 de `RackCad.Plugin.dll`:
  `F44D22E0DC360EEC5F3A01701B359E1D0A603F20B12A617974BF450E094CFDC1`. La corrección vive en `RackCad.Application.dll`,
  `8381CC75F2A660989DF102F22218B01587F32B11A1E7DD4992E551C139CE974A`, y en `RackCad.Domain.dll`,
  `C9CDAF079E2D053C61F568C82FA60D676ECE93D45400F3F6979B5CA80BD38880`.
- El plan es abrir una copia del dibujo de §51 con el Plugin nuevo, pulsar «Actualizar» y leer la frontal del fondo 2. En ese
  dibujo tiene seis símbolos de bota, tres de cada orientación (volcado `S6` de §51); debe quedar con cinco. La copia está en
  `D:\i72-smoke\h7-20261206\smoke-h7.dwg`, con el mismo SHA-256 que el dibujo de §51. Es local y no se versiona.
- La biblioteca `D:\Base_de_datos_AutoCAD_V.0.dwg` conserva el SHA-256 de §51.
- El AutoCAD del Owner de §51 sigue abierto. La sesión no lo tocó.
- Mientras el smoke no se ejecute, la corrección de H-7 solo está probada en Core. Nadie ha visto en AutoCAD la frontal del
  fondo 2 corregida.

**Revisión.** La corrección, sus pruebas y la lectura de conformidad son de la misma sesión (SAME-SESSION ROLE). **No hay
revisión independiente.**

**Abierto.**

- **El smoke de la corrección de H-7.** Espera el permiso del Owner para controlar AutoCAD. Hasta entonces A12-INV-04 no queda
  en PASS en AutoCAD.
- El Owner no ha confirmado las lecturas ni las decisiones de la sesión de decisiones §27 a §30.
- Las observaciones que §51 dejó para el Owner.
- A10-INV-05 y A11-INV-05, el tope estructural. Faltan el bloque y los datos que lista decisiones §25.
- El fallo repetido del CI. El Owner no ha respondido si un segundo intento basta o si antes hay que corregir la causa.
- Lo que §45 a §51 dejan abierto.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS
UI Full local:        PASS
Debug Plugin build:   PASS (worktree aparte del mismo SHA)
CI exact SHA:         GREEN en el intento 1 (run 47665073366)
Smoke en AutoCAD:     NO EJECUTADO sobre 77eddd66 (espera el permiso del Owner para controlar AutoCAD); el de b11a01d6 (§51)
                      paso salvo H-7, que esta ronda corrige
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-12)
```

## 53. Smoke enfocado de H-7 en AutoCAD sobre `77eddd66` — pasa en formada y en estructural, sin capturas y sin Candidato (2026-12-06)

§52 dejó sin ejecutar el smoke de la corrección de H-7. El 2026-12-06 la sesión preguntó «¿Pido ahora el permiso de AutoCAD
para repetir el smoke de H-7?» y el Owner respondió «Sí, pide el permiso». La tarjeta de acceso a «AutoCAD 2025 - English» se
aprobó y el smoke se ejecutó en seguida. Lo hizo la misma sesión que la corrección (SAME-SESSION ROLE). **Es un smoke enfocado
en H-7. No es el smoke completo, no declara Candidato y no es la Owner Validation.**

| Dato | Valor |
|---|---|
| SHA del producto | `77eddd667b77ebfaa0381ce609a5c82afe8d613f`, el de §52. No hay commit de producto nuevo. |
| Plugin cargado | `D:\i72-h7-77eddd66\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, SHA-256 `F44D22E0DC360EEC5F3A01701B359E1D0A603F20B12A617974BF450E094CFDC1` (el de §52). |
| Módulos del proceso | Leídos una vez, justo después del `NETLOAD`: `RackCad.Plugin.dll`, `RackCad.Application.dll` y `RackCad.UI.dll`, los tres de esa carpeta. `RackCad.Domain.dll` todavía no estaba cargado y la lista no se volvió a leer. |
| AutoCAD | Un segundo AutoCAD 2025 creado por COM solo para el smoke. El del Owner, con la biblioteca abierta, siguió abierto y la sesión no le envió nada. |
| Dibujo | `D:\i72-smoke\h7-20261206\smoke-h7.dwg`, copia del dibujo de §51. Antes: SHA-256 `811BFF8FD1B099037D2CF416BA57E8D7DB2AECF0B2BE43EE27B9F24B4DE57A9F`. |
| Biblioteca | `D:\Base_de_datos_AutoCAD_V.0.dwg`, SHA-256 `C3A9AD29443923BD11888EC8E13FB3059EBC77A44B81DC4A13E1109A586F516A` antes y después, con la misma fecha de modificación. |

**Cómo se operó, y una desviación que el Owner debe conocer.**

- El dibujo se leyó por COM y la ventana RackCad se operó por UI Automation, las dos cosas ligadas al proceso del smoke. Es la
  técnica de §51.
- **La herramienta de control de pantalla no funcionó en esta sesión.** La primera captura venció a los 300 s y todas las
  llamadas posteriores fueron rechazadas porque esa seguía en curso. No hay ninguna captura de este smoke y no se hizo ningún
  clic con esa herramienta.
- **El aviso de seguridad de AutoCAD se contestó por script, no con un clic de pantalla como en los smokes anteriores.** La
  sesión leyó el aviso por UI Automation: nombraba `RackCad.Plugin.dll` en la carpeta de la tabla y ofrecía «Always Load»,
  «Load Once» y «Do Not Load». Comprobó que el aviso era del proceso del smoke y envió a ese diálogo el mensaje documentado de
  Windows que pulsa el botón con id 1002, «Load Once». No se tocaron `SECURELOAD`, las rutas de confianza ni el registro.
- Este smoke no necesitó ningún punto de inserción: «Actualizar» redibuja las vistas en su sitio.

**Pasos y resultados.** Las cuentas salen de las definiciones de bloque de cada vista, leídas por COM. `Safety_2` y `Safety_3`
son los dos símbolos de bota de la frontal. Por lo que muestran los volcados, `Safety_2` es la bota del extremo cercano de la
línea y `Safety_3` la del lejano: el poste intermedio del fondo 1, que solo lleva bota hacia la entrada, tiene solo `Safety_2`.

| Paso | Qué se hizo | Frontal del fondo 2 | Resto |
|---|---|---|---|
| S1 | Abrir la copia con el Plugin nuevo, sin redibujar. Es el dibujo que dejó el Plugin de `b11a01d6`. | 18 entidades. `Safety_2` × 3 en X 0, 99.5 y 199. `Safety_3` × 3 en X 0, 99.5 y 199. **El defecto: dos símbolos en X 99.5.** | Frontal del fondo 1: 3 + 2. Planta: 6 botas. Laterales: 2 y 1. |
| S3 | «Botas en F1 · intermedio 1» de «Ninguna» a «General» y «Actualizar». | 17 entidades. `Safety_2` × 2 en X 0 y 199. `Safety_3` × 3 en X 0, 99.5 y 199. **En X 99.5 queda solo la lejana.** | Frontal del fondo 1: 4 + 2, con la bota nueva en X 63.5. Planta: 7 botas. La ventana dice «7 botas». |
| S4 | La misma bota de vuelta a «Ninguna» y «Actualizar». | 17 entidades, 2 + 3, igual que en S3. | Frontal del fondo 1: 3 + 2. Planta: 6 botas. La ventana dice «6 botas». |
| S5 | «Tipo de cabecera» a «Estructural atornillada» y «Actualizar». | 17 entidades. `Safety_2` × 2 en X 0 y 198.988. `Safety_3` × 3 en X 0, 99.494 y 198.988. En §51 el estructural tenía 3 + 3. | Frontal del fondo 1: 3 + 2. Planta: 6 botas. Laterales: 2 y 1. |
| S6 | De vuelta a «Formada» y «Actualizar». Leer el BOM en la ventana después de «Calcular de nuevo». | 17 entidades, 2 + 3. | El volcado es igual al de S4. BOM abajo. |
| S7 | Guardar la copia, cerrar el rack, cerrar el dibujo y salir del AutoCAD del smoke. | — | `DBMOD` 0 al cerrar. El proceso del smoke terminó. |

- En cada «Actualizar» la ventana dijo «AutoCAD redibujó 5 vistas del rack con el borrador» y la línea de órdenes
  «RackCad: sistema actualizado; sus vistas se redibujaron (frontal x2, lateral x2, planta x1).».
- **S1 contra S4 y contra S6, línea por línea.** Los volcados se compararon quitando el sufijo numérico que AutoCAD pone a las
  definiciones anidadas al redibujar. Solo cambian tres líneas, las tres de la frontal del fondo 2: las entidades pasan de 18
  a 17, `Safety_2` de 3 a 2, y desaparece el símbolo de X 99.5. Las cinco referencias conservan su identificador y su punto de
  inserción. Las otras cuatro vistas, los postes y las botas de la planta y de los laterales no cambian.
- **La planta y la frontal dicen lo mismo en la línea del poste central.** La planta tiene ahí una sola bota, la del lado
  lejano, y la frontal del fondo 2 una sola, la lejana. En los dos extremos del rack las dos vistas tienen las dos.
- **BOM de la ventana en S6.** «Al día», 49 componentes y 202 piezas. Cabecera × 7; largueros de 60 in × 6, de 72.5 in × 6 y
  de 96 in × 12; «Protector bota tipo H» × 6; separador × 6; topes de 60.25 in × 3 y de 72.75 in × 3. Es igual, línea por
  línea, al BOM de §51.

**Por qué hicieron falta S3 y S4.** Con el borrador sin cambios, «Actualizar» está deshabilitado y la ventana dice «Sin
cambios que escribir.». Un dibujo hecho con el Plugin anterior conserva el símbolo de más hasta que el rack se vuelve a
escribir por algún cambio. La sesión no buscó otra forma de redibujar sin cambios.

**Lo que este smoke no cubre.**

- No hay capturas. El resultado se leyó de las definiciones de bloque; nadie lo miró en pantalla. En §51 los dos símbolos
  estaban encimados y eran simétricos, así que la diferencia tampoco se distinguiría a simple vista.
- Un solo rack: el caso de la imagen, de dos fondos, con el medio frente en el fondo 1. No se probaron racks de un fondo, de
  tres o más, con el medio frente en el otro fondo, ni con un fondo más corto. Esos casos están solo en las pruebas de §52.
- No se insertó un rack nuevo ni una copia enlazada. No se reabrió el dibujo guardado en un proceso nuevo.
- No se ejecutó el editor clásico ni `RACKEDITAR`. Tampoco Dinámico ni Push Back.
- Protector lateral y desviador: sin ejercitar.
- El smoke completo sigue siendo el de `b11a01d6` (§51). No se repitió sobre `77eddd66`.

**Evidencia local, sin versionar.** `D:\i72-smoke\h7-20261206\`: `com-log.txt`, `uia-log.txt`, los volcados
`S1-antes-dibujo.txt`, `S3-despues-bota-general-dibujo.txt`, `S4-despues-bota-ninguna-dibujo.txt`,
`S5-estructural-dibujo.txt` y `S6-formada-de-vuelta-dibujo.txt`, el BOM `S6-bom-formada.txt` y el dibujo guardado, con
SHA-256 `B11059838899A71ED879E40F77181A673CE9516844CCF2B9FB36A1BEB79339ED`.

**CI de la punta documental de §52.** `84a89a6f52d94ea74230dc5297a71b5a67807010`:
[CI 47666108866](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47666108866), `event=push`, verde en el
primer intento, los cuatro jobs.

**Abierto.**

- El Owner no ha dicho si acepta que el aviso de seguridad se haya contestado por script en este smoke.
- El Owner no ha confirmado las lecturas ni las decisiones de la sesión de decisiones §27 a §30.
- Las observaciones que §51 dejó para el Owner.
- A10-INV-05 y A11-INV-05, el tope estructural. Faltan el bloque y los datos que lista decisiones §25.
- El fallo repetido del CI. El Owner no ha respondido si un segundo intento basta o si antes hay que corregir la causa.
- El smoke completo sobre el SHA que se declare Candidato, y lo que §45 a §52 dejan abierto.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS (§52)
UI Full local:        PASS (§52)
Debug Plugin build:   PASS (§52)
CI exact SHA:         GREEN en el intento 1 (run 47665073366)
Smoke en AutoCAD:     PASS enfocado en H-7 sobre 77eddd66, en formada y en estructural, sin capturas; el smoke completo sigue
                      siendo el de b11a01d6 (§51)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-12)
```

## 54. Ronda R-1, R-2 y R-7 de la revisión independiente sobre `cf123fe0` — pasa, con smoke enfocado y sin Candidato (2026-12-06)

Decisiones §32 registra la revisión independiente de la rama y la orden del Owner: «Sí, corrige r1, 2 y 7, los demás lo dejamos
para la siguiente ronda». Esta sección es la evidencia de esa ronda. La hizo la misma sesión que la revisión (SAME-SESSION ROLE).
No cambia ninguna regla: no hay enmienda. **No declara Candidato y no es la Owner Validation.**

| Dato | Valor |
|---|---|
| SHA del producto | `cf123fe02232ae8026b016083146dffc9e6e77d3` |
| Commits de la ronda | `130466e2`, decisiones §32 y contrato, solo documentos. `cf123fe0`, producto y pruebas. |
| Base | `52599b63`, la punta de §53. |
| Plugin compilado | Worktree aparte `D:\i72-r127-cf123fe0`. `RackCad.Plugin.dll`, versión `1.0.0+cf123fe0…`, SHA-256 `50CA6D7532CC84333DD410836C4DD6780185B9F71B7636791ADAAEEAAA9D7851`. |

### R-2 — el desviador en la frontal de otro fondo

**Qué estaba mal.** La frontal de cada fondo armaba el plan de desviadores con la vista de ese fondo solo. Dos consecuencias:

- Dibujaba desviadores de una cabecera que no se coloca. En el caso de la imagen, con desviadores en la cara del fondo 1, la
  frontal del fondo 2 los ponía en su poste central. La planta, el corte, la tabla y el BOM no tenían ninguno en esa línea.
- Una celda apagada se cuenta en las columnas del rack, y la vista de un fondo puede tener menos columnas. La frontal seguía
  dibujando el nivel apagado.

**Rojo, contra el producto anterior.**

- «the image in fondo 1 of two, desviadores at the entrance, frontal of fondo 2, line at 95.494: the plan places [] and the
  frontal draws [18.6053,54.6053]».
- Celda apagada: se esperaba `["54.6053"]` y la frontal dibujaba `["18.6053", "54.6053"]`.

**Corrección.** `SelectiveDesviadorPlan.Result.PlacesAt(runPostX, level)` dice si el plan del rack coloca desviadores en la
línea de un poste y si la celda de ese nivel está encendida. `SelectiveDesviadorDrawing.AppendFrontal` se lo pregunta al plan
del rack completo cuando recibe la vista de un fondo. La frontal sigue dibujando en sus propios postes y a las alturas de sus
propios niveles.

**Lo que no cambia.** Un rack de un fondo. Un rack de varios fondos sin medio frente y sin celdas apagadas. La planta, el
corte, la tabla, el BOM y el documento guardado.

### R-7 — las caras de la bota de un poste de marco

**Qué estaba mal.** `SelectivePostSafetySummary` daba las dos caras de la bota en un poste de marco aunque uno de los dos
extremos de su línea no se colocara. La cuenta de piezas sí era correcta.

**Rojo.** «the image in fondo 1 of two, post 2: the planta has [far] and the table says near = True».

**Corrección.** Las caras son lo pedido para el poste cruzado con `SelectiveCabeceraPresence.LineEnds(post)`, la misma
autoridad que usan la planta, el corte y la frontal. La cuenta no cambia.

**Precisión que sale del smoke, y que corrige la redacción de la revisión.** La revisión dijo que «la tabla por poste dice dos
caras». Hoy la ventana no muestra ese dato:

- La fila de un poste muestra una lista con lo que se pidió, por ejemplo «General (Izquierda y Derecha)», y la cuenta, «1
  pieza». Las dos cosas eran correctas antes y lo son ahora.
- El texto de caras solo lo lleva `PostSafetyTable`, del modelo de vista del Selectivo. Ningún XAML de `src` lo enlaza hoy. El
  historial de `SelectiveEditorView.xaml` lo nombra en dos commits de I-64: `03a8cacd` y `7223d558`.
- R-7 corrige por tanto un dato que hoy solo leen las pruebas. No tiene efecto visible en la ventana ni en el dibujo.

### R-1 — la causa del fallo repetido de seis pruebas de binding

**Qué estaba mal.** En una plantilla, WPF aplica los enlaces de un mismo elemento en el orden en que el proceso registró las
propiedades, no en el orden del XAML. `RackCadSafetyTableView.xaml` tenía cinco elementos que enlazaban su `DataContext` y
otra propiedad que lo lee. Si la otra se resolvía primero, lo hacía contra el contexto heredado y dejaba una traza de error
de binding. El valor final era correcto: el usuario no veía nada. Las pruebas que cuentan errores de binding sí.

**Sonda de once órdenes de arranque.** Cada orden es un proceso de prueba aparte que toca primero un tipo de WPF y después
corre las tres pruebas de la pestaña de seguridad. El archivo de la sonda fue temporal y no está en el commit.

| Lo primero que toca el proceso | Antes | Propiedad del error | Después |
|---|---|---|---|
| `new TextBlock()` | rojo | `Error` | verde |
| `new TextBox()` | rojo | `Error` | verde |
| `new ComboBox()` | rojo | `IsReadOnly` | verde |
| `new ItemsControl()` | rojo | `Options` | verde |
| `new CheckBox()` | verde | — | verde |
| `new Border()` | verde | — | verde |
| `AutomationProperties.NameProperty` | rojo | `Label` | verde |
| `UIElement.IsEnabledProperty` | rojo | `IsEnabled` | verde |
| `Selector.SelectedValueProperty` | rojo | `SelectedValue` | verde |
| `TextBox.TextProperty` | rojo | `Error` | verde |
| `ItemsControl.ItemsSourceProperty` | rojo | `Options` | verde |

Nueve de once órdenes fallaban, y no solo por la línea 74 que señaló la revisión. Por eso se corrigieron los cinco elementos.

**Corrección.** El campo de longitud de la defensa y las tres listas llevan su contexto en un `Border` propio. El texto de
error enlaza el camino completo, `Length.Error`. No hay cambio visible ni de comportamiento.

**Guarda.** `TemplateDataContextBindingGuardTests` recorre los XAML de `src/RackCad.UI` y falla si un elemento de una plantilla
enlaza su `DataContext` y otra propiedad que lo lee. Contra el producto anterior falló con las cinco líneas: 68, 74, 227, 237
y 246.

**Alcance del arreglo.** El patrón venía de I-64 y ya está en `main`. Mientras I-72 no se integre, `main` conserva el fallo.

### Pruebas

| Archivo | Pruebas nuevas | Antes de la corrección |
|---|---|---|
| `SelectiveMedioFrenteA12Tests` | 6 | 5 rojas. La sexta es de caracterización: con niveles distintos por fondo, la frontal conserva sus alturas. |
| `TemplateDataContextBindingGuardTests` | 2 | La guarda, roja. Su autoprueba, verde. |
| `RackCadSafetyPanelTests` | 2 | Verdes. Caracterizan el campo de longitud y la lista de un poste antes de tocar el XAML. |

- Rojo enfocado: núcleo 5 fallos y 33 superadas de 38; ventana 1 fallo y 3 superadas de 4.
- Verde enfocado: núcleo 153 de 153; ventana 96 de 96.

### Suites, build y CI sobre `cf123fe0`

| Comprobación | Resultado |
|---|---|
| Core Full local, árbol limpio | 20 286 superadas, 0 fallos, 403 omitidas, 20 689 en total. 7 m 50 s. |
| UI Full local, árbol limpio | 3 461 superadas, 0 fallos, 48 omitidas, 3 509 en total. 12 m 3 s. |
| Build Debug del Plugin | 0 advertencias, 0 errores. |
| CI del SHA exacto | [CI 47687878382](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47687878382), `event=push`, verde en el primer intento, los cuatro jobs. |

Un solo intento verde del CI no prueba por sí solo que el fallo repetido haya desaparecido: antes también pasaba a veces. Lo
que lo sostiene es la sonda de once órdenes y la guarda.

### Smoke enfocado en AutoCAD

Un segundo AutoCAD 2025 creado por COM solo para el smoke. El dibujo se leyó por COM y la ventana RackCad se operó por UI
Automation, como en §51 y §53.

- **El aviso de seguridad se contestó con un clic de pantalla en «Load Once»**, como pide decisiones §31. El aviso nombraba
  `RackCad.Plugin.dll` en la carpeta de la tabla. No se tocaron `SECURELOAD`, las rutas de confianza ni el registro.
- La herramienta de capturas mostró primero el otro monitor. Antes de cambiarla de monitor, la sesión copió por script solo
  el rectángulo del aviso para leerlo. El clic se hizo después, sobre una captura completa de la herramienta.
- Módulos del proceso tras el `NETLOAD`: `RackCad.Plugin.dll`, `RackCad.Application.dll` y `RackCad.UI.dll`, de
  `D:\i72-r127-cf123fe0`. Al cerrar estaba también `RackCad.Domain.dll`, de la misma carpeta.

**Selectivo.** Copia del dibujo guardado en §53: el caso de la imagen, formado, dos fondos, medio frente en el fondo 1. Los
postes del fondo 1 están en X 0, 63.5, 123 y 199. Los del fondo 2, en X 0, 99.5 y 199. El troquel desplaza 0.75 in los
desviadores en la frontal.

| Paso | Qué se hizo | Frontal del fondo 2 | Resto |
|---|---|---|---|
| S1 | Abrir la copia, sin cambios. | Sin desviadores. Botas 2 + 3, como dejó §53. | Planta: 6 botas. |
| S2 | «Desviador A para poste de 3"», lado «Izquierda (cara del fondo 1)», y «Actualizar». | 8 desviadores, en X 0.75 y 199.75. **Ninguno en X 100.25, el poste central.** | La ventana cuenta 16 y la fila de P2 no ofrece niveles. Planta: 4, en las líneas 0, 63.5, 123 y 199. Frontal del fondo 1: 16. Corte del poste central: ninguno. |
| S3 | Lado «Izquierda y Derecha», apagar «P2 · N1» y «Actualizar». | 11 desviadores: 4 en X 0.75, **3 en X 100.25, sin el de 18.6 in**, y 4 en X 199.75. | La ventana cuenta 35. Planta: 9. Corte del poste central: 3, sin el de 18.6 in. BOM: «Desviador A para poste de 3"» × 35. |
| S4 | Desde la lista de la tabla, «Botas en P3» a «Izquierda», y «Actualizar». | Bota cercana en X 0 y 199. Lejana en X 0 y 99.5. | La ventana cuenta 5 botas y P3 dice «Propia · 1 pieza». Planta: 5 botas; en la línea 199, solo la cercana. |
| S5 | «Botas en P3» a «General», quitar los desviadores y «Actualizar». | Igual que en S1. | El volcado es igual al de S1: 91 líneas, ninguna distinta. |

- Cada «Actualizar» respondió «RackCad: sistema actualizado; sus vistas se redibujaron (frontal x2, lateral x2, planta x1).».
- En S3 el BOM de la ventana dijo «Al día», 84 componentes y 237 piezas: las 202 de §53 más los 35 desviadores.
- Al quitar la variante, la ventana preguntó «¿Quitar desviadores?» y listó lo que se pierde. Se contestó «Quitar
  desviadores».
- Los volcados se compararon quitando el sufijo numérico que AutoCAD pone a las definiciones anidadas.
- Hay dos capturas de la frontal del fondo 2 en S3. En el detalle, los postes de los extremos tienen el desviador de 18.6 in
  y el central no.
- La copia se guardó con `DBMOD` 0. SHA-256 `6B04E04DF99FBFC4D5F540A1F746EFB1E7AC9ACD7A4DE88B626EEEF3EAA610B2`.

**Dinámico, solo el borrador.** Copia del dibujo de Dinámico del smoke de §46. Sirve para el campo de longitud que tocó R-1.
El dibujo no se actualizó y se cerró sin guardar.

| Paso | Qué se hizo | Resultado |
|---|---|---|
| D5 | Escribir «14» en «Longitud de la defensa en salida en P1». | El campo conserva 14 y «Actualizar» se habilita. |
| D6 | Escribir «-3» en el mismo campo. | Debajo aparece «Debe ser un número mayor que cero, o vacía (automática).». |
| D7 | Dejar el campo vacío. | Vuelve a automática y «Actualizar» se deshabilita. |
| D8 | Desmarcar «Defensa en entrada en P1» y volver a marcarla. | Su campo de longitud pasa a solo lectura y vuelve a ser editable. «Actualizar» termina deshabilitado. |

**La biblioteca cambió durante la ronda, y no por la sesión.**

- Antes del smoke, la biblioteca `D:\Base_de_datos_AutoCAD_V.0.dwg` tenía el SHA-256 de §53, `C3A9AD29…516A`, y fecha
  2026-12-03 08:19:05. El AutoCAD del Owner la tenía abierta.
- A las 12:57:27 del 2026-12-06 el archivo se guardó. SHA-256 nuevo:
  `027F8A27E8E1E8B32BA61CED46B1F8BB9635C9AC8E2735A9EAF8C63AF9DA7AAF`, 525 620 bytes, antes 527 160. El `.bak` de al lado
  tiene el contenido anterior.
- El AutoCAD del smoke arrancó a las 12:57:37. Cuando la sesión volvió a listar los procesos, el del Owner ya no estaba. La
  sesión no le envió nada.
- La sesión no sabe qué cambió en la biblioteca. El smoke usó la nueva: los bloques del desviador no estaban en el dibujo.
- Después del smoke la biblioteca tiene el mismo SHA-256 nuevo y la misma fecha.

**Visto en el smoke y no cambiado.** Con «Izquierda y Derecha», los postes intermedios del fondo 1, en las líneas 63.5 y
123, llevan desviador también en su cara interior: la planta lo pone en la profundidad 42. Son 8 de los 35. Es el segundo
punto que decisiones §32 dejó sin decidir.

**Lo que este smoke no cubre.**

- R-2 no se reprodujo en AutoCAD con el Plugin anterior. El rojo está solo en las pruebas.
- R-7 no tiene nada que mirar en la ventana ni en el dibujo.
- Un solo rack de Selectivo, formado. No se probó estructural, tres o más fondos, ni niveles distintos por fondo.
- No se insertó un rack nuevo ni una copia enlazada. No se reabrió el dibujo guardado en un proceso nuevo.
- La tabla de Push Back, con sus dos listas de botas, sin ejercitar. En Dinámico, solo el borrador.
- No se ejecutó el editor clásico ni `RACKEDITAR`.
- El smoke completo sigue siendo el de `b11a01d6` (§51).

**Evidencia local, sin versionar.** `D:\i72-smoke\r127-20261206\`: `com-log.txt`, `uia-log.txt`, los volcados
`S1-antes-dibujo.txt`, `S2-desviador-cara-fondo1-dibujo.txt`, `S3-ambas-caras-P2-N1-apagado-dibujo.txt`,
`S4-bota-P3-izquierda-dibujo.txt` y `S5-de-vuelta-dibujo.txt`, el BOM `S3-bom.txt`, cinco capturas y los dos dibujos.

**Abierto.**

- El Owner no ha dicho qué cambió en la biblioteca.
- El Owner no ha confirmado las lecturas ni las decisiones de la sesión de decisiones §27 a §32.
- Los dos puntos que decisiones §32 dejó sin decidir.
- R-3 a R-6, R-8, los hallazgos menores y las propuestas P-1 a P-8 de la revisión, para la siguiente ronda.
- Las observaciones que §51 dejó para el Owner.
- A10-INV-05 y A11-INV-05, el tope estructural. Faltan el bloque y los datos que lista decisiones §25.
- El smoke completo sobre el SHA que se declare Candidato.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre cf123fe0 (20 286 / 0)
UI Full local:        PASS sobre cf123fe0 (3 461 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47687878382)
Smoke en AutoCAD:     PASS enfocado en R-2 y en los controles de R-1 sobre cf123fe0; R-7 no tiene superficie visible; el
                      smoke completo sigue siendo el de b11a01d6 (§51)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-12)
```

## 55. Segunda ronda de la revisión — R-3, R-5, R-6, R-8 y cuatro detalles menores sobre `526682e2`: suites y CI pasan; el smoke espera el permiso de pantalla, sin Candidato (2026-12-06)

Decisiones §35 registra la orden del Owner, «Continúa con la siguiente ronda», y la lectura de la sesión sobre su alcance. Esta
sección es la evidencia de esa ronda. La hizo la misma sesión que la revisión (SAME-SESSION ROLE), con una lectura
independiente del diff antes de confirmar. No cambia ninguna regla: no hay enmienda. **No declara Candidato y no es la Owner
Validation. El smoke en AutoCAD no se ha hecho.**

| Dato | Valor |
|---|---|
| SHA del producto | `526682e2fd3a49583d4c8ef08893a0776a526b34` |
| Commits de la ronda | `24e48e6d`, decisiones §35 y contrato, solo documentos. `526682e2`, producto y pruebas. |
| Base | `3b242ad8`, la punta de decisiones §34. |
| Plugin compilado | Worktree aparte `D:\i72-r2-526682e2`. `RackCad.Plugin.dll`, versión `1.0.0+526682e2…`, SHA-256 `B2254FB22628B14AD41F42D8FFD7FB576D65628D4E1CCA9DA11A6EE43D07383E`. |

### R-3 — la planta de Dinámico y Push Back estructurales

**Qué estaba mal.** `DynamicSystemPlantaBuilder` buscaba en el catálogo el punto de enganche del poste formado con el id del
canal CPS. El catálogo no tiene esa fila para un canal, así que el punto salía en (0, 0) y cada larguero de la planta
quedaba sobre la línea del poste. La frontal ya le pedía el punto a `HeaderConstructionRules`.

**Rojo, contra `3b242ad8`.** Cuatro casos: Dinámico y Push Back, con el canal de 3 in y con el de 4 in. En los cinco
largueros de cada planta: «Expected: 0.75, Actual: 0» con el canal de 3 in y «Expected: 1.25, Actual: 0» con el de 4 in. Los
dos casos formados pasaban.

**Corrección.** La planta pide el punto `HeaderConstructionRules.For(tipo).PostBeamPoint`, como la frontal. La planta de
Push Back usa el mismo constructor.

**Lo que no cambia.** Un rack formado. La planta del Selectivo. La guarda `HeaderConstructionDispatchGuardTests` pasa sin
tocar su tabla: 10 de 10.

**Lo que queda distinto dentro de la planta, y es R-4.** La lectura independiente señaló que las guías de entrada y los
desviadores siguen buscando el enganche del poste formado. La sesión lo midió con una sonda temporal, que no está en el
commit: un Dinámico de un frente con guía de entrada.

| Rack | Postes | Largueros de la planta | Guías de entrada de la planta |
|---|---|---|---|
| Formado | 0 y 53.494 | A 0.75 in del poste | A 0.75 in del poste, en 0.75 y 52.744 |
| Estructural, canal de 3 in | 0 y 53.494 | A 0.75 in del poste | En la línea del poste, en 0 y 53.494 |
| Estructural, canal de 4 in | 0 y 54.494 | A 1.25 in del poste | En la línea del poste, en 0 y 54.494 |

- Antes de esta ronda, en la planta estructural los largueros y las guías estaban los dos en la línea del poste. Ahora los
  largueros están en el troquel y las guías no.
- Los sitios que lo deciden: `DynamicSafetyMultiViewBuilder`, en la planta y en la frontal; `DynamicSafetyLateralBuilder`; y
  `PushBackDiverterPlan`. Son los que la revisión listó en R-4.
- Dónde van las guías y los desviadores en un canal CPS es el dato que R-4 espera del Owner. No se tocó.

### R-5 — la longitud de los protectores laterales en el BOM

**Qué estaba mal.** `SelectiveBomBuilder` guardaba una sola longitud por pieza de seguridad: la del último protector que
leía.

**Rojo.** Dos fondos, el fondo 2 con un frente menos, protector lateral en las dos caras: «Expected: ["46 x 2", "96 x 4"],
Actual: ["46 x 6"]».

**Corrección.** El BOM agrupa los protectores laterales por la longitud con la que se dibujan. Sale una línea por longitud,
de la más corta a la más larga, cada una con el margen de 4 in de siempre.

**Lo que no cambia.** Un rack cuyos protectores miden lo mismo sigue con una línea y la misma cantidad: la prueba de control
pasaba antes y pasa después. Las demás piezas de seguridad.

### R-6 — el corte lateral de un poste junto a un tramo vacío

**Qué estaba mal.** `SelectiveLateralBuilder` tomaba los niveles de los dos frentes vecinos de un poste sin mirar si el tramo
de cada frente junto a ese poste lleva carga.

**Rojo.** Un frente partido con el tramo junto al poste P2 vacío. Alturas de los largueros en el corte de P2: «Expected:
[4.6053, 44.6053, 84.6053], Actual: [4.6053, 44.6053, 60.6053, 84.6053]». El nivel de 60.6 in era del frente partido, que no
llega a ese poste.

**Corrección.** `SelectiveCabeceraPresence.FrontArrives(fondo, frente, poste)` dice si un frente llega a un poste. Es la
misma autoridad que decide qué cabeceras se colocan. El corte le pregunta para los largueros, los topes, las tarimas, las
parrillas y las cotas.

**Lo que no cambia.** Un frente sin partir. Un frente partido cuyo tramo junto al poste lleva carga: la prueba de control
pasaba antes y pasa después. La altura del poste en el corte.

### R-8 — cambiar el tipo de cabecera y volver

**Qué estaba mal.** Un rack guarda un solo poste y un solo peralte para sus dos tipos de cabecera. Cambiar de tipo los
sobrescribía y la ventana no decía nada.

**Rojo.** Cuatro pruebas de ventana, en Selectivo, Dinámico y Push Back.

- La barra de estado quedaba vacía después del cambio: no se encontró «Tipo de cabecera: Estructural atornillada».
- Un Selectivo estructural con el canal de 4 in que pasa a formada: «Expected: 3, Actual: 4». El rack formado se quedaba con
  el peralte del canal.

**Corrección.** `RackHeaderTypeMemory`, en Application, sin AutoCAD ni ventana. Al cambiar de tipo guarda el poste y el
peralte del tipo que se deja. Al volver a ese tipo los devuelve, si el catálogo sigue teniendo ese poste entre los del tipo.
Los tres modelos de vista la usan y «Descartar» la vacía. No se guarda nada en el dibujo.

**Lo que la ventana dice ahora.**

- Al cambiar: «Tipo de cabecera: Estructural atornillada. Poste: … ; peralte: 3 in.».
- Al volver: el mismo texto con el tipo, el poste y el peralte recuperados, y al final «Son los que el rack tenía con este
  tipo.».
- Elegir otro poste del mismo tipo no dice nada, como hasta ahora.

**Lo que no cambia.** Sin nada recordado, el cambio es el de siempre. La regla de los largueros al cambiar de tipo
(A7-INV-06). Los peraltes propios de un poste.

**Defecto que encontró la lectura independiente, corregido antes del commit.**

- Un Push Back formado guarda 0 como peralte de poste. Su campo lo dice: «Peralte de poste (0 = el de la cabecera)». Es el
  valor de todo rack nuevo.
- La primera versión de la corrección no devolvía un peralte de 0: dejaba el del canal, y el aviso decía «Son los que el rack
  tenía con este tipo.».
- Rojo: en el núcleo, «Expected: (…, 0), Actual: (…, 3)». En la ventana de Push Back, «Expected: 0, Actual: 3».
- Corrección: lo guardado se devuelve tal cual, el 0 incluido. En Push Back el aviso dice «peralte: el de la cabecera».
- El peralte que resultaba era el mismo que antes de la ronda: no era una regresión. El aviso falso sí era nuevo.

### m1, m2, m4 y m5 — los detalles menores

| Id | Qué cambia | Rojo |
|---|---|---|
| m1 | La nota del tope posterior de un Push Back estructural dice solo que el rack no dibuja ni cuenta tope y que la marca se conserva. En formada no cambia. | La prueba que fijaba el texto contradictorio, cambiada: el texto seguía con «En el extremo alto…». |
| m2 | El selector «Tipo de cabecera» del Dinámico muestra «El de todas las cabeceras del rack.». | El caso del Dinámico fallaba. Los de Selectivo y Push Back pasaban. |
| m4 | La ventana RackCad dice, al abrir, que un frente partido con más de un tramo sin longitud se dibuja entero. En «Tramos», una nota lo dice para el frente elegido. `SelectiveSegmentFit` ya no lo da por bueno. | En el núcleo, se esperaba que no «cabe» y decía que sí. |
| m5 | La fila de una línea de postes intermedios cuyas botas no coinciden no muestra ninguna opción como elegida y dice «Varía» con la cuenta de piezas. | Se esperaba ninguna opción elegida y mostraba «N», la del primer poste. |

- **m4 y el editor clásico.** El aviso que el clásico da al abrir no cambia: `SelectiveSegmentFit.OpeningNotice` conserva su
  forma de dos parámetros con el mismo resultado, y la ventana nueva usa una forma de tres. Las pruebas del clásico que fijan
  ese texto pasan sin tocarlas. Ningún archivo del clásico está en el commit.
- **m4, una precisión sobre decisiones §35.** La §35 dice que en «Tramos» el motivo dice «más de un tramo sin longitud». Lo
  dice una nota del frente elegido, que lee los tramos del borrador. El texto de ajuste que acompaña a las filas mientras se
  escribe no cambia.
- La prueba de ventana de m4 se escribió junto con la corrección. No se corrió en rojo; el rojo de m4 es el del núcleo.

### m3 — el foco del teclado en «Tramos»

No se corrigió, como dice decisiones §35. Quedó para mirarlo en el smoke con la ventana real, que no se ha hecho.

### Lectura independiente del diff

Un subagente de contexto limpio leyó el diff del producto antes del commit. Solo lectura: no escribió ni compiló.

- **Dos hallazgos.** El del peralte 0 de Push Back, corregido en esta ronda. Y los sitios de R-4 descritos arriba, que no se
  tocan.
- **Sin defecto** en R-3, R-5, R-6, m1, m2, m4 y m5, ni en el resto de R-8. Comprobó que la guarda de `Application/Systems`
  no cambia y que los archivos del clásico no están en el diff.
- **Lo que dijo no haber comprobado.** La compilación y las pruebas: las cubren las suites de abajo. Cómo se ve la ayuda del
  selector y cómo se comporta una lista sin opción elegida: lo cubren las pruebas de ventana de m2 y m5. Si hay documentos
  guardados de Push Back con peralte 0: no se comprobó.

### Pruebas

| Archivo | Pruebas nuevas | Qué cubren |
|---|---|---|
| `ReviewSecondRoundTests`, núcleo | 15 | R-3, seis casos. R-5, dos. R-6, dos. m4, una. R-8, tres. m5, una. |
| `HeaderTypeRoundTripUiTests`, ventana | 8 | R-8 en los tres editores, cinco. m2, tres. |
| `RackCadSafetyPanelTests`, ventana | 1 | m5. |
| `SelectiveCalculatedTramoWindowTests`, ventana | 1 | m4. |
| `StructuralRearTopeUiTests`, ventana | 0 | Una prueba existente cambia el texto que espera: m1. |

- Rojo enfocado, antes de corregir: núcleo 7 fallos y 4 superadas de 11; ventana 7 fallos y 2 superadas de 9.
- Rojo del peralte 0, antes de su corrección: núcleo 1 fallo de 15; ventana 1 fallo de 8.
- Verde enfocado: núcleo 28 de 28, que son las 15 de la ronda, las 10 de la guarda y los 3 casos de la sonda temporal;
  ventana 16 de 16.

### Suites, build y CI sobre `526682e2`

| Comprobación | Resultado |
|---|---|
| Core Full local, árbol limpio | 20 301 superadas, 0 fallos, 403 omitidas, 20 704 en total. 5 m 57 s. |
| UI Full local, árbol limpio | 3 471 superadas, 0 fallos, 48 omitidas, 3 519 en total. 12 m 9 s. |
| Build Debug del Plugin | 0 advertencias, 0 errores. |
| CI del SHA exacto | [CI 47702826909](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47702826909), `event=push`, verde en el primer intento, los cuatro jobs. |

Antes del commit, las dos suites se corrieron sobre el árbol de trabajo como comprobación temprana. Pasaron. No cuentan.

### Smoke enfocado en AutoCAD — no hecho

- Decisiones §31 pide contestar el aviso de seguridad de `NETLOAD` con un clic de pantalla en «Load Once». La sesión pidió al
  Owner el permiso de control de pantalla. La tarjeta se cerró sin respuesta.
- La sesión no contestó el aviso por script y no arrancó ningún AutoCAD. No había ningún AutoCAD abierto.
- La biblioteca `D:\Base_de_datos_AutoCAD_V.0.dwg` sigue con el SHA-256 de decisiones §33, `027F8A27…7AAF`, y la fecha
  2026-12-06 12:57:27.
- Queda preparado, sin versionar, en `D:\i72-smoke\r2-20261206\`: copias de un dibujo de Selectivo, uno de Dinámico y uno de
  Push Back de los smokes anteriores.

**Lo que el smoke debe mirar.**

- R-3: la planta de un Dinámico y de un Push Back estructurales, con los largueros en el troquel del canal.
- R-5: el BOM de un Selectivo con protectores laterales de dos longitudes.
- R-6: el corte de un poste junto a un tramo vacío.
- R-8: cambiar el tipo de cabecera y volver, con el texto de la barra de estado, en los tres editores.
- m1 y m2: la nota del tope de un Push Back estructural y la ayuda del selector del Dinámico.
- m3: adónde va el foco del teclado en «Tramos».
- m4 y m5, si el dibujo permite llegar a esos estados. Si no, quedan cubiertos solo por las pruebas.

El smoke tendrá su propia sección cuando se haga.

**Abierto.**

- El permiso de control de pantalla, para el smoke enfocado de esta ronda.
- R-4: dónde van las guías de entrada, los desviadores y las botas en un poste CPS. Con R-3 hecho, en la planta estructural
  las guías ya no coinciden con los largueros.
- El Owner no ha confirmado las lecturas ni las decisiones de la sesión de decisiones §27 a §35.
- m3 y las propuestas P-1 a P-5, P-7 y P-8 de la revisión.
- Las observaciones que decisiones §32 y §35 dejaron sin decidir, y las que §51 dejó para el Owner.
- A10-INV-05 y A11-INV-05, el tope estructural. Faltan el bloque y los datos que lista decisiones §25.
- El smoke completo sobre el SHA que se declare Candidato.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre 526682e2 (20 301 / 0)
UI Full local:        PASS sobre 526682e2 (3 471 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47702826909)
Smoke en AutoCAD:     NO HECHO sobre 526682e2: espera el permiso de control de pantalla; el smoke enfocado anterior es el
                      de cf123fe0 (§54) y el completo sigue siendo el de b11a01d6 (§51)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-12)
```

## 56. Smoke enfocado de la segunda ronda en AutoCAD sobre `526682e2` — pasa en R-3, R-5, R-6, R-8, m1 y m2; m3 observado; m4 y m5 sin alcanzar, sin Candidato (2026-12-06)

§55 dejó sin hacer el smoke enfocado de la segunda ronda: la tarjeta del permiso de control de pantalla se había cerrado sin
respuesta. La sesión preguntó al Owner si lo pedía de nuevo y el Owner respondió «Sí, pídelo». El permiso se concedió para
AutoCAD 2025. Esta sección es ese smoke. Lo hizo la misma sesión que la ronda (SAME-SESSION ROLE). No cambia el producto ni
ninguna regla: no hay commit de producto ni enmienda. **No declara Candidato y no es la Owner Validation.**

| Dato | Valor |
|---|---|
| SHA del producto | `526682e2fd3a49583d4c8ef08893a0776a526b34`, el de §55. |
| Plugin cargado | El compilado en §55, en el worktree aparte `D:\i72-r2-526682e2`. `RackCad.Plugin.dll`, versión `1.0.0+526682e2…`, SHA-256 `B2254FB22628B14AD41F42D8FFD7FB576D65628D4E1CCA9DA11A6EE43D07383E`, medido otra vez después del smoke. |
| AutoCAD | 2025, `25.0s (LMS Tech)`. Un segundo proceso creado por COM solo para el smoke. |
| Dibujos | Las tres copias que §55 dejó preparadas en `D:\i72-smoke\r2-20261206\`. La de Selectivo es el dibujo guardado en §54. |

- **El aviso de seguridad de `NETLOAD` se contestó con un clic de pantalla en «Load Once»**, como pide decisiones §31.
  `SECURELOAD` valía 1 antes y después. No se tocaron las rutas de confianza ni el registro.
- Módulos del proceso tras el `NETLOAD`: `RackCad.Plugin.dll`, `RackCad.Application.dll` y `RackCad.UI.dll`, de
  `D:\i72-r2-526682e2`.
- El dibujo se leyó por COM y la ventana RackCad se operó por UI Automation, como en §51, §53 y §54. Para m3 se pulsaron dos
  teclas reales.
- Los volcados de antes y de después se compararon línea por línea.

### Dinámico — R-3, R-8 y m2

«Dinámico 1»: ya era estructural, con poste CPS de 3", dibujado por un Plugin anterior a esta ronda. En ese dibujo de partida
los largueros de la planta estaban en Y 0, el origen del poste: es el defecto de R-3.

| Paso | Qué se hizo | Resultado |
|---|---|---|
| D2 | Abrir el rack en la ventana. | **m2.** Bajo «Tipo de cabecera» se lee «El de todas las cabeceras del rack.». |
| D3 | Tipo de cabecera a «Formada». | Aviso: «Tipo de cabecera: Formada. Poste: Poste omega atornillable con troquel gota de agua de cinta calibre 14; peralte: 3 in.». |
| D4, D5 | «Peralte de poste» a 5 y tipo a «Estructural atornillada». | **R-8.** «Tipo de cabecera: Estructural atornillada. Poste: Poste de canal CPS  de 3" x 5.21 kg/m; peralte: 3 in. Son los que el rack tenía con este tipo.». Estado «Limpio» y «Sin cambios que escribir.»: el borrador vuelve a ser el del dibujo. |
| D6 | Tipo a «Formada». | **R-8.** «…peralte: 5 in. Son los que el rack tenía con este tipo.». El campo vuelve a 5. |
| D7 | «Actualizar», formada con peralte 5. | 3 vistas redibujadas. Planta: cabeceras en Y 0 y 55.494. Largueros en Y 1.75. Guías de entrada en Y 1.75 y 53.744. |
| D8 | Tipo a «Estructural atornillada» y «Actualizar». | **R-3.** Planta: cabeceras en Y 0 y 53.494 y los 9 largueros en Y 0.75, el troquel del CPS de 3". Frente al dibujo de partida, 44 líneas de volcado: cambian solo esas 9, de Y 0 a Y 0.75. |

### Push Back — R-3, R-8 con peralte 0 y m1

«Push Back 1»: estructural, con poste CPS de 3", dibujado por un Plugin anterior a esta ronda.

| Paso | Qué se hizo | Resultado |
|---|---|---|
| P3 | Abrir el rack. En «Matriz», el inspector de una celda con la marca de tope. | **m1.** Una sola nota: «El tope de la cabecera estructural es una pieza propia que aún no está en el catálogo: este rack no dibuja ni cuenta tope posterior. La marca se conserva.». En «Extremos y seguridad» el resumen empieza por «Tope posterior: pendiente.». |
| P5 | Tipo a «Formada». | «Tipo de cabecera: Formada. Poste: Poste omega atornillable con troquel gota de agua de cinta calibre 14; peralte: 3 in.». |
| P6, P7 | «Peralte de poste» a 0 y tipo a «Estructural atornillada». | «…Poste: Poste de canal CPS  de 3" x 5.21 kg/m; peralte: 3 in. Son los que el rack tenía con este tipo.». Estado «Limpio». |
| P8 | Tipo a «Formada». | **R-8, el peralte 0.** «…peralte: el de la cabecera. Son los que el rack tenía con este tipo.». El campo vuelve a 0. Es el defecto que encontró la lectura independiente de §55. |
| P9 | «Actualizar», formada. | 4 vistas redibujadas. Planta: largueros en Y 0.75 y el tope posterior dibujado, `LARGUERO_ESCALON_TOPE_DE_3_PLANTA`. |
| P10 | Tipo a «Estructural atornillada» y «Actualizar». | **R-3.** Frente al dibujo de partida, 143 líneas de volcado: cambian solo los 9 largueros, de Y 0 a Y 0.75. Sin tope posterior, como dice la nota de m1. |

### Selectivo — R-5, R-6 y R-8

«A12-formado», el dibujo guardado en §54: formado, dos fondos, cuatro niveles y medio frente en el fondo 1. En el fondo 1, F1
tiene un tramo de 60 in con largueros y el resto sin ellos. F2 tiene un tramo de 20 in sin largueros y el resto con ellos. Por
eso el poste 2, en la línea 99.5, no se coloca en el fondo 1.

| Paso | Qué se hizo | Resultado |
|---|---|---|
| S2 | En «Extremos y seguridad», la variante «Protector lateral bota tipo C4»: por defecto va en P1 y P3. Poner «Protector lateral en P2» en «Izquierda» y «Actualizar». | **R-5.** La ventana cuenta 3 protectores. Planta: `LONGITUD` 96 en las líneas 0 y 199, y 42 en la línea 99.5, donde solo está la cabecera del fondo 2. Cortes: 96 en el del poste 1 y 42 en el del poste 2. BOM de la ventana, «Al día»: «Protector lateral bota tipo C4» de 46 in × 1 y de 100 in × 2. Son los largos dibujados más 4 in. |
| S3 | En «Matriz», con solo el fondo 1 a la vista: en F2, «Tramo 1 con largueros» y «Aplicar tramos»; en F1 · Nivel 2, «Alto de tarima» a 40. «Actualizar». | **R-6.** El poste 2 ya se coloca en el fondo 1. En su corte, el fondo 1 tiene largueros en Y 66.6053, 136.6053 y 206.6053, los niveles de F2, y topes en Y 74.1563, 144.1563 y 214.1563. **Ninguno en Y 116.6053 ni en 186.6053**, los niveles de F1, cuyo tramo junto a ese poste no lleva largueros. Control: el corte del poste 1 da en el fondo 1 los niveles de F1, Y 66.6053, 116.6053 y 186.6053. |
| S4 | En «Rack»: «Peralte del poste» a 5, tipo a «Estructural atornillada», tipo a «Formada» y «Descartar el borrador». | **R-8.** Al ir: «Tipo de cabecera: Estructural atornillada. Poste: Poste de canal CPS  de 3" x 5.21 kg/m; peralte: 3 in.»; el campo muestra 3 con la pista «Lo da el poste seleccionado.» y el larguero pasa a «Larguero escalon troquel redondo». Al volver: «Tipo de cabecera: Formada. Poste: Poste omega atornillable con troquel gota de agua de cinta calibre 14; peralte: 5 in. Son los que el rack tenía con este tipo.»; el campo vuelve a 5 y el larguero, al de 3 remaches. Solo el borrador: el dibujo no cambió. |
| S6 | BOM de la ventana al terminar. | «Protector lateral bota tipo C4» de 100 in × 3: con el poste 2 colocado en los dos fondos, los tres protectores miden 96 en la planta. Cabeceras de 216 in × 2 y de 240 in × 6, las ocho de la planta. |

- Cada «Actualizar» respondió «AutoCAD redibujó 5 vistas del rack con el borrador; la línea de órdenes da el recuento por
  tipo de vista.». Tras S2 la línea de órdenes decía «RackCad: sistema actualizado; sus vistas se redibujaron (frontal x2,
  lateral x2, planta x1).».
- Al bajar la altura del nivel, los dos postes del tramo de 60 in de F1 en el fondo 1 pasan a 216 in. Los demás siguen en
  240.

### m3 — el foco del teclado en «Tramos», solo observado

En «Matriz», con F1 del fondo 1 elegido. Paso S5.

- Con el foco del teclado en «Tramo 1 se calcula», la barra espaciadora lo marca. La nota pasa a «F1 de ≈ 96 in en 2 tramos.
  Se calcula el tramo 1…» y aparece «Ahora se calcula el tramo 1. El tramo 2 queda escrito con la medida que tenía: 32.5
  in.».
- Después el foco no está en la fila. Está en la raíz de la ventana, `RackCadWindowView`.
- Lo mismo tras la barra espaciadora sobre «Quitar el tramo 2»: el tramo se quita y el foco queda en la raíz.
- Para seguir con el teclado hay que volver a tabular desde el principio.
- No se corrigió: decisiones §35 lo dejó solo para mirar. Los tramos de la prueba se descartaron con «Descartar tramos» y el
  borrador volvió a «Limpio».

### m4 y m5 — sin alcanzar

- **m4.** Hace falta un dibujo que traiga un frente con más de un tramo sin longitud. La ventana nunca escribe ese estado y
  ninguno de los tres dibujos lo tiene.
- **m5.** Hace falta una línea de postes intermedios presente en dos fondos con botas distintas. En este dibujo solo el fondo
  1 tiene postes intermedios.
- Los dos quedan cubiertos solo por las pruebas de §55.

### Visto en el smoke y no cambiado

- **R-4, ahora visto en AutoCAD.** En la planta del Dinámico estructural, paso D8, las guías de entrada siguen en la línea
  del poste, Y 0 y 53.494, y los largueros están en el troquel, Y 0.75. En formada, paso D7, coinciden: Y 1.75. Es lo que §55
  midió con la sonda.
- **Push Back: el nombre del campo del peralte.** Tras pasar de estructural a formada, paso P8, el campo sigue llamándose
  «Peralte de poste», sin «(0 = el de la cabecera)». El nombre no se refresca al cambiar el tipo. El aviso sí dice «el de la
  cabecera». Por lectura del código, no lo introduce esta ronda.
- **El nombre del poste CPS lleva dos espacios en el aviso**, «CPS  de 3"». Así está la etiqueta en
  `assets/catalogs/secciones.csv`, en los postes de 3" y de 4".

### Cierre

- La biblioteca `D:\Base_de_datos_AutoCAD_V.0.dwg` tiene antes y después del smoke el SHA-256 de decisiones §33,
  `027F8A27E8E1E8B32BA61CED46B1F8BB9635C9AC8E2735A9EAF8C63AF9DA7AAF`, y la fecha 2026-12-06 12:57:27.
- Las tres copias se guardaron con `DBMOD` 0. SHA-256: Dinámico
  `0EC1220F6BC043DC06868F60508C0B8F164351E08BB2D0E2CCA3EC615823DF0A`, Push Back
  `62C06BCAE80A5A5D181D93F35AF0C6E9F53F59AEF8DED8A4C5EC2F1D77BF7CA4`, Selectivo
  `8CC13CFAD741348E51A8378B3731501A9A4CE854023DA09DDF0EB966DAD718F6`.
- La sesión cerró solo el AutoCAD que ella creó. Al terminar no hay ningún proceso `acad.exe`.
- Un paso del guion de UI Automation dio error al poner el foco en una pestaña que no estaba elegida, y cambió de pestaña. El
  valor ya estaba escrito: se comprobó leyendo la matriz. Es del guion, no del producto.

**Lo que este smoke no cubre.**

- R-3 se vio solo con el poste CPS de 3". No con el de 4".
- R-5 y R-6, en un solo Selectivo, formado. R-6 no se reprodujo con el Plugin anterior: el rojo está solo en las pruebas.
- R-8 en el Selectivo, solo el borrador.
- m4 y m5.
- No se insertó un rack nuevo ni una copia enlazada. No se reabrió ningún dibujo guardado en un proceso nuevo.
- No se ejecutó el editor clásico ni `RACKEDITAR`.
- El smoke completo sigue siendo el de `b11a01d6` (§51).

**Evidencia local, sin versionar.** `D:\i72-smoke\r2-20261206\`: `com-log.txt`, `uia-log.txt`, los volcados
`D0-antes-planta.txt`, `D7-formada-planta.txt`, `D8-estructural-planta.txt`, `P0-antes-planta.txt`, `P9-formada-planta.txt`,
`P10-estructural-planta.txt`, `S0-antes-laterales.txt`, `S2-protector-dibujo.txt` y `S3-tras-r6.txt`, los BOM `S2-bom.txt` y
`S6-bom-final.txt`, dos capturas del aviso de `NETLOAD`, una de la planta del Dinámico y los tres dibujos.

**Abierto.**

- R-4: dónde van las guías de entrada, los desviadores y las botas en un poste CPS. Ya se ve en AutoCAD.
- m3: si se corrige el foco del teclado en «Tramos».
- El nombre del campo del peralte de Push Back al cambiar de tipo.
- El Owner no ha confirmado las lecturas ni las decisiones de la sesión de decisiones §27 a §35.
- Las propuestas P-1 a P-5, P-7 y P-8 de la revisión.
- Las observaciones que decisiones §32 y §35 dejaron sin decidir, y las que §51 dejó para el Owner.
- A10-INV-05 y A11-INV-05, el tope estructural. Faltan el bloque y los datos que lista decisiones §25.
- El smoke completo sobre el SHA que se declare Candidato.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre 526682e2 (20 301 / 0)
UI Full local:        PASS sobre 526682e2 (3 471 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47702826909)
Smoke en AutoCAD:     PASS enfocado sobre 526682e2 en R-3, R-5, R-6, R-8, m1 y m2; m3 observado, sin corregir; m4 y m5 sin
                      alcanzar (solo pruebas); el smoke completo sigue siendo el de b11a01d6 (§51)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-12)
```

## 57. R-4 — la guía de entrada y el desviador, al troquel del larguero, sobre `5b44125b`: suites y CI pasan; el smoke espera el permiso de pantalla, sin Candidato (2026-12-06)

Decisiones §36 registra el dato del Owner, «Sí, mismo troquel», y la lectura de la sesión sobre su alcance. Decisiones §37
la precisa tras la lectura independiente del cambio. Esta sección es la evidencia de esa corrección. La hizo la misma sesión
que la revisión (SAME-SESSION ROLE). No cambia ninguna regla: no hay enmienda. **No declara Candidato y no es la Owner
Validation. El smoke en AutoCAD no se ha hecho.**

| Dato | Valor |
|---|---|
| SHA del producto | `5b44125b326a9a1f1df2a72a43d8f81a0d9a8085` |
| Commits de la ronda | `47205252`, decisiones §36 y contrato, solo documentos. `c70f72c5`, decisiones §37 y contrato, solo documentos. `5b44125b`, producto y pruebas. |
| Base | `993b81b3`, la punta de la evidencia §56. Su producto es el de `526682e2`. |
| Plugin compilado | Worktree aparte `D:\i72-r4-5b44125b`. `RackCad.Plugin.dll`, versión `1.0.0+5b44125b…`, SHA-256 `3B8F7468B4EDCE97A3D317E07271685D92F87B3CA72578CB465D5A14EB1A4672`. |

### Qué estaba mal

Cuatro sitios nombraban por su cuenta el enganche del poste formado, `TROQUEL_LARGUERO`, y lo buscaban con el id del canal
CPS. El catálogo no tiene esa fila para un canal: el punto salía en (0, 0) y la pieza se quedaba en el origen del poste.

- `DynamicSafetyMultiViewBuilder`: la guía de entrada en la planta y el desviador en la frontal. Lo usan el Dinámico y el
  Push Back.
- `DynamicSafetyLateralBuilder`: la primera fila del desviador en el corte lateral.
- `PushBackDiverterPlan`: la primera fila del desviador de una cama de Push Back.
- `SelectiveDesviadorPlan` y `SelectiveDesviadorDrawing`: el Selectivo preguntaba por el poste formado que el rack guarda
  para volver de tipo. Sí encontraba una fila, la del poste formado, y medía desde 0.6053 in.

### Rojo, contra el producto de `526682e2`

Poste CPS de 3 in y de 4 in. Desviador con «altura del primer nivel» de 18 in.

| Sistema y vista | Pieza | Esperado | Medido |
|---|---|---|---|
| Dinámico, planta | Guía de entrada | A 0.75 o 1.25 in de la línea del poste, hacia dentro del frente | A 0 in |
| Dinámico y Push Back, frontal | Desviador, a lo largo del frente | A 0.75 o 1.25 in del origen del poste | A 0 in |
| Dinámico y Push Back, frontal | Desviador, primera fila | 18.875 in | 18 in |
| Dinámico y Push Back, corte lateral | Desviador, primera fila | 18.875 in | 18 in |
| Push Back de dos lados, corte lateral | Desviador, primera fila | 18.875 in | 18 in |
| Selectivo, frontal y corte | Desviador, primera fila | 18.875 in | 18.6053 in |
| Selectivo de canal de 3 in con una cabecera personalizada de canal de 4 in | Desviador de ese poste | Con el larguero: «Expected: 97.244» | «Actual: 96.744», 0.5 in aparte |
| Selectivo de canal de 3 in con un poste de peralte 3.5 in | Desviador de ese poste | Con el larguero: «Expected: 96.244» | «Actual: 96.494», 0.25 in aparte |

- Primera medición, antes de escribir decisiones §36: 38 casos, 17 fallos y 21 superados.
- Segunda medición, con las pruebas reforzadas tras la lectura independiente: 52 casos, 23 fallos y 29 superados. Son 22 de
  51 en una corrida y el caso del peralte de 3.5 in en otra.
- Todos los casos de rack formado pasaban.

### Corrección

- Los sitios del Dinámico y del Push Back piden el punto a `HeaderConstructionRules.For(tipo).PostBeamPoint`, como ya hacían
  los largueros desde R-3. La cama de Push Back usa `PushBackTroquelGrid.Base`, que ya lo pedía así.
- `SelectivePostGeometry.Compute` da, además de la X del troquel de cada poste, su Y. El plan del desviador del Selectivo lee
  las dos de ahí, de donde la frontal toma el enganche de sus largueros. El dibujo usa la X del plan.
- El plan deja de guardar el peralte de cada poste: ya nadie lo leía.

### Lo que no cambia

- Un rack formado: sus casos pasaban antes y pasan después.
- Las filas superiores del desviador, 6 in debajo de su larguero. La altura de la guía, 8 in encima del larguero de entrada.
- La planta de los desviadores, origen con origen con el poste. Las cuentas del BOM.
- La guarda `HeaderConstructionDispatchGuardTests` pasa sin tocar su tabla.
- Ningún archivo del editor clásico, de Largueros ni de la lista de archivos protegidos de la propuesta está en el commit:
  son seis archivos de `Application/Systems` y uno de pruebas.

### Lo que queda sin dato, y no se tocó

- La bota en un poste CPS.
- Las alturas del desviador contra el paso de 4 in del canal (decisiones §36): con 18 in, la primera fila queda a 18.875 in,
  entre los troqueles de 16.875 y 20.875 in; las filas superiores quedan siempre a 2 in de un troquel.
- Si el desviador y la guía del catálogo sirven para un canal (propuesta P-5).

### Lectura independiente del diff

Un subagente de contexto limpio leyó el diff del producto antes del commit. Solo lectura: no escribió ni compiló.

- **Ningún defecto que bloquee.** Leyó que un rack formado da el mismo resultado, que no hay camino nuevo de excepción, que
  las cuentas del BOM no cambian, que la guarda no cambia y que no quedó otro sitio de guías o desviadores nombrando el
  enganche por su cuenta.
- **Lo que pidió, hecho antes del commit:** las pruebas de los casos a los que el primer juego era ciego, valores esperados
  escritos en vez de pedidos al producto, quitar el dato sin lector y corregir tres comentarios. Está en decisiones §37.
- **Lo que señaló y no se toca:** las dos observaciones de decisiones §37, punto 7.
- Lo que se cambió después de esa lectura no tuvo otra lectura independiente. Lo cubren las suites de abajo.

### Pruebas

`StructuralSafetyAnchorTests`, núcleo, 52 casos nuevos.

| Qué fija | Casos | Rojos contra `526682e2` |
|---|---|---|
| La guía de entrada en la planta del Dinámico, y su lado | 3 | 2 |
| La guía de entrada en la frontal: ya estaba bien | 3 | 0 |
| El desviador en el troquel del larguero, frontal de Dinámico y Push Back | 6 | 4 |
| La primera fila en la frontal de Dinámico y Push Back | 6 | 4 |
| Las filas superiores, 6 in debajo de su larguero: no cambia | 6 | 0 |
| La primera fila en el corte lateral de Dinámico y Push Back | 6 | 4 |
| La primera fila en el corte de un Push Back de dos lados | 2 | 1 |
| La planta de los desviadores de Dinámico y Push Back: no cambia | 6 | 0 |
| Selectivo: la primera fila, en la frontal y en el corte | 3 | 2 |
| Selectivo: el desviador donde cuelga el larguero, y la primera fila de cada poste | 3 | 2 |
| Selectivo: cabecera personalizada de otro canal | 1 | 1 |
| Selectivo: poste con un peralte que ningún canal tiene | 1 | 1 |
| Selectivo formado con postes de 3, 4 y 3 in: no cambia | 1 | 0 |
| Selectivo estructural de dos fondos, fondo por fondo | 2 | 2 |
| Selectivo: la planta de los desviadores: no cambia | 3 | 0 |

- Verde enfocado: 221 de 221. Son los 52 casos, la guarda y las pruebas que ya había de desviadores, guías y de las dos
  rondas de la revisión.
- En las dos filas del Selectivo que ya coincidían a lo largo del frente, el rojo es por la primera fila.

### Suites, build y CI sobre `5b44125b`

| Comprobación | Resultado |
|---|---|
| Core Full local, árbol limpio | 20 353 superadas, 0 fallos, 403 omitidas, 20 756 en total. 6 m 18 s. |
| UI Full local, árbol limpio | 3 471 superadas, 0 fallos, 48 omitidas, 3 519 en total. 11 m 54 s. |
| Build Debug del Plugin | 0 advertencias, 0 errores. |
| CI del SHA exacto | [CI 47721310684](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47721310684), `event=push`, verde en el primer intento, los cuatro jobs. |

Antes del commit, Core Full se corrió sobre el árbol de trabajo como comprobación temprana. Pasó. No cuenta.

### Smoke enfocado en AutoCAD — no hecho

- Decisiones §31 pide contestar el aviso de seguridad de `NETLOAD` con un clic de pantalla en «Load Once». El permiso de
  control de pantalla que el Owner dio para el smoke de §56 ya no estaba activo. La sesión lo pidió de nuevo. La tarjeta se
  cerró sin respuesta.
- La sesión no contestó el aviso por script y no arrancó ningún AutoCAD. No había ningún AutoCAD abierto.
- La biblioteca `D:\Base_de_datos_AutoCAD_V.0.dwg` sigue con el SHA-256 de decisiones §33, `027F8A27…7AAF`, y la fecha
  2026-12-06 12:57:27.
- Queda preparado, sin versionar, en `D:\i72-smoke\r4-20261206\`: copias de los tres dibujos de §56. El Dinámico y el Push
  Back ya son estructurales con poste CPS de 3".

**Lo que el smoke debe mirar.**

- Dinámico estructural, planta: las guías de entrada sobre la línea de los largueros. En §56 estaban en Y 0 y 53.494, con
  los largueros en Y 0.75.
- Dinámico y Push Back estructurales, frontal y corte lateral: el desviador en el troquel del larguero y la primera fila
  0.875 in más arriba que en los dibujos de §56.
- Los mismos racks en formada: nada se mueve frente a los volcados de §56.
- Un Selectivo estructural con desviador, si el dibujo permite llegar a ese estado: la primera fila.

El smoke tendrá su propia sección cuando se haga.

**Abierto.**

- El permiso de control de pantalla, para el smoke enfocado de esta corrección.
- De R-4: dónde va la bota en un poste CPS y qué alturas valen para el desviador en un canal.
- El Owner no ha confirmado las lecturas ni las decisiones de la sesión de decisiones §27 a §37.
- m3 y las propuestas P-1 a P-5, P-7 y P-8 de la revisión.
- Las observaciones que decisiones §32, §35, §36 y §37 dejaron sin decidir, y las que §51 y §56 dejaron para el Owner.
- A10-INV-05 y A11-INV-05, el tope estructural. Faltan el bloque y los datos que lista decisiones §25.
- El smoke completo sobre el SHA que se declare Candidato.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre 5b44125b (20 353 / 0)
UI Full local:        PASS sobre 5b44125b (3 471 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47721310684)
Smoke en AutoCAD:     NO HECHO sobre 5b44125b: espera el permiso de control de pantalla; el smoke enfocado anterior es el
                      de 526682e2 (§56) y el completo sigue siendo el de b11a01d6 (§51)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-12)
```

## 58. Smoke enfocado de R-4 en AutoCAD sobre `5b44125b` — parcial: pasa en el Dinámico; Push Back y Selectivo sin hacer, sin Candidato (2026-12-07)

§57 dejó sin hacer el smoke enfocado de R-4: la tarjeta del permiso de control de pantalla se había cerrado sin respuesta. La
sesión preguntó al Owner si lo pedía de nuevo y el Owner respondió «Sí, pídelo». El permiso se concedió para AutoCAD 2025.
Esta sección es lo que el smoke alcanzó a ver. Lo hizo la misma sesión que la corrección (SAME-SESSION ROLE). No cambia el
producto ni ninguna regla: no hay commit de producto ni enmienda. **No declara Candidato y no es la Owner Validation.**

**El smoke quedó a medias.** Con el Dinámico terminado, el Owner escribió «Necesito el control de la computadora». La sesión
dejó de usar la pantalla y cerró su AutoCAD. Push Back y Selectivo no se miraron.

| Dato | Valor |
|---|---|
| SHA del producto | `5b44125b326a9a1f1df2a72a43d8f81a0d9a8085`, el de §57. |
| Plugin cargado | El compilado en §57, en el worktree aparte `D:\i72-r4-5b44125b`. `RackCad.Plugin.dll`, versión `1.0.0+5b44125b…`, SHA-256 `3B8F7468B4EDCE97A3D317E07271685D92F87B3CA72578CB465D5A14EB1A4672`, medido otra vez después del smoke. |
| AutoCAD | 2025, `25.0s (LMS Tech)`. Un segundo proceso creado por COM solo para el smoke. No había otro AutoCAD abierto al empezar. |
| Dibujo | Una copia del Dinámico de §56, en `D:\i72-smoke\r4-20261206\`. |

- **El aviso de seguridad de `NETLOAD` se contestó con un clic de pantalla en «Load Once»**, como pide decisiones §31.
  `SECURELOAD` valía 1 antes y después. No se tocaron las rutas de confianza ni el registro.
- Módulos del proceso tras el `NETLOAD`: `RackCad.Plugin.dll`, `RackCad.Application.dll` y `RackCad.UI.dll`, de
  `D:\i72-r4-5b44125b`.
- El dibujo se leyó por COM y la ventana RackCad se operó por UI Automation, como en §56.
- Los volcados de antes y de después se compararon línea por línea.

### Dinámico — la guía de entrada y el desviador

«Dinámico 1»: estructural, con poste CPS de 3", dibujado en §56 por el Plugin de `526682e2`. Tiene tres vistas: frontal de
salida, corte lateral y planta. Desviador con «altura del primer nivel» de 18 in.

| Paso | Qué se hizo | Planta: guías de entrada | Frontal: desviadores | Corte lateral: desviadores |
|---|---|---|---|---|
| D0 | Dibujo de partida, sin tocar. | Y 0 y 53.494, sobre la línea del poste. Largueros en Y 0.75. | X 0 y 53.494, el origen de cada poste. Filas en Y 18, 70.875 y 142.875. | Primera fila en Y 18, en los dos extremos. |
| D4 | Tipo de cabecera a «Formada», peralte 3, y «Actualizar». | Y 0.75 y 52.744. Largueros en Y 0.75. | X 0.75 y 54.244. Filas en Y 18.6053, 72.6053 y 144.6053. | Primera fila en Y 18.6053. |
| D5 | Tipo a «Estructural atornillada» y «Actualizar». | **Y 0.75 y 52.744**, la línea de los largueros. | **X 0.75 y 54.244**, el troquel del canal. Filas en **Y 18.875**, 70.875 y 142.875. | Primera fila en **Y 18.875**. |
| D6 | Tipo a «Formada», «Peralte de poste» a 5, y «Actualizar». | Y 1.75 y 53.744. Largueros en Y 1.75. | No se volcó. | No se volcó. |

- **D5 frente a D0**, el mismo rack estructural con el Plugin anterior y con el nuevo: 169 líneas de volcado y cambian 10. Son
  las 2 guías de la planta, los 6 desviadores de la frontal y los 2 desviadores de la primera fila del corte lateral.
- Lo que no cambia en D5: las filas superiores del desviador, en Y 70.875 y 142.875 en la frontal y en el extremo de salida
  del corte, y en Y 86.875 y 158.875 en el extremo de entrada. Las guías del corte lateral, en Y 28.875, 100.875 y 172.875.
  Las demás piezas de seguridad de la planta, en Y 0 y 53.494, la línea de cada poste.
- **D6 frente al volcado D7 de §56**, el mismo rack en formada con peralte 5 y el Plugin anterior: 46 líneas de planta y
  ninguna diferencia.
- Cada «Actualizar» respondió «AutoCAD redibujó 3 vistas del rack con el borrador; la línea de órdenes da el recuento por
  tipo de vista.». La línea de órdenes decía «RackCad: sistema actualizado; vistas redibujadas (lateral x1, frontal x1,
  planta x1).».
- Al volver a estructural, paso D5, el aviso fue «Tipo de cabecera: Estructural atornillada. Poste: Poste de canal CPS  de
  3" x 5.21 kg/m; peralte: 3 in. Son los que el rack tenía con este tipo.».

En D5 el rack estructural queda como el formado de D4, con el troquel de su poste: la misma posición a lo largo del frente y
todo 0.2697 in más arriba, que es la diferencia entre el primer troquel del canal (0.875 in) y el del poste formado
(0.6053 in).

### Cierre

- Al escribir el Owner «Necesito el control de la computadora», el paso D6 estaba en curso y terminó solo. La sesión no hizo
  ningún otro paso de pantalla.
- La copia del Dinámico se cerró por COM **sin guardar**. En disco sigue igual que en §56, SHA-256
  `0EC1220F6BC043DC…`. No queda guardado ningún dibujo con el resultado de R-4.
- La sesión cerró por COM solo el AutoCAD que ella creó. Justo después no había ningún proceso `acad.exe`. Minutos más
  tarde había uno, que no es de la sesión. No se tocó.
- La biblioteca `D:\Base_de_datos_AutoCAD_V.0.dwg` tiene antes y después el SHA-256 de decisiones §33,
  `027F8A27E8E1E8B32BA61CED46B1F8BB9635C9AC8E2735A9EAF8C63AF9DA7AAF`, y la fecha 2026-12-06 12:57:27.
- Después el Owner pidió el DLL para hacer un smoke rápido por su cuenta. La sesión le dio la ruta del compilado de §57. El
  resultado de ese smoke no está en esta sección.

**Lo que este smoke no cubre.**

- Push Back: ni la frontal ni el corte lateral.
- Selectivo: la primera fila del desviador en un rack estructural.
- La guía de entrada en la frontal: el dibujo solo tiene la frontal de salida.
- El poste CPS de 4".
- No hay captura del dibujo: solo dos del aviso de `NETLOAD`. La evidencia son los volcados.
- No se insertó un rack nuevo, no se guardó ni se reabrió ningún dibujo, y no se ejecutó el editor clásico.
- El smoke completo sigue siendo el de `b11a01d6` (§51).

**Evidencia local, sin versionar.** `D:\i72-smoke\r4-20261206\`: `com-log.txt`, `uia-log.txt`, los volcados `D0-antes.txt`,
`D4-formada.txt`, `D5-estructural.txt` y `D6-formada-peralte5-planta.txt`, dos capturas del aviso de `NETLOAD` y las tres
copias de los dibujos, sin cambios.

**Abierto.**

- El resto del smoke enfocado de R-4: Push Back y Selectivo.
- De R-4: dónde va la bota en un poste CPS y qué alturas valen para el desviador en un canal.
- El Owner no ha confirmado las lecturas ni las decisiones de la sesión de decisiones §27 a §37.
- m3 y las propuestas P-1 a P-5, P-7 y P-8 de la revisión.
- Las observaciones que decisiones §32, §35, §36 y §37 dejaron sin decidir, y las que §51 y §56 dejaron para el Owner.
- A10-INV-05 y A11-INV-05, el tope estructural. Faltan el bloque y los datos que lista decisiones §25.
- El smoke completo sobre el SHA que se declare Candidato.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre 5b44125b (20 353 / 0)
UI Full local:        PASS sobre 5b44125b (3 471 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47721310684)
Smoke en AutoCAD:     PARCIAL sobre 5b44125b: PASS en el Dinámico (guía de entrada y desviador); Push Back y Selectivo
                      sin hacer; el smoke completo sigue siendo el de b11a01d6 (§51)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-12)
```

## 59. Smoke rápido del Owner sobre `5b44125b` — dos hallazgos, con la causa localizada; sin corregir, sin Candidato (2026-12-07)

§58 termina con el Owner pidiendo el DLL para un smoke rápido por su cuenta. Esta sección registra lo que el Owner informó y
lo que la sesión encontró al buscar la causa. La sesión no usó la pantalla ni AutoCAD: leyó el código, el catálogo y los
volcados de §58. No cambia el producto ni ninguna regla. **No declara Candidato y no es la Owner Validation.**

**Lo que el Owner escribió**, con dos capturas de su AutoCAD:

> «Tanto en dinámico como estructural se tiene un error en los largueros intermedios que van en el poste derivado, se están
> colocando en el inicio del poste refuerzo en lugar de la cara correcta, el suelo de las defensa y botas coincide con el
> inicio del poste, no con el inicio de la placa base, creo que eso es error de como está diseñado el bloque en comparación
> de la placa base formada no? Es eso o es otro error?»

- El Owner no dijo nada de la guía de entrada ni del desviador, que es lo que corrige `5b44125b`.
- Lectura de la sesión, a confirmar: «tanto en dinámico como estructural» es el Dinámico con cabecera estructural.
- La sesión no comprobó qué DLL cargó el AutoCAD del Owner: no lo toca. Las dos cosas que el Owner describe coinciden con lo
  que `5b44125b` dibuja, medido en los volcados de §58.

### Hallazgo 1 — el larguero intermedio en el poste derivado reforzado

Medido en los volcados de §58. Es el mismo rack, en formada (D4) y en estructural con poste CPS de 3" (D5). El límite entre
los dos separadores está en X 198 del corte lateral.

| Pieza | Formada (D4) | Estructural (D5) |
|---|---|---|
| Poste primario | X 195 | X 196.59 |
| Refuerzo | X 198 | X 199.41, espejado |
| Larguero intermedio, corte lateral | X 195, el origen del poste primario | X 198, el límite, donde se juntan los dos patines |
| Larguero intermedio, planta | X 195 | X 198 |

**Causa.**

- El poste derivado de un rack estructural se coloca con `DynamicDerivedPostGeometry.ResolveStructural`, que lee el punto
  `FIN_PATIN` del canal: el primario queda 1.41 in antes del límite y el refuerzo 1.41 in después, espejado. Con el canal de
  4 in son 1.584 in.
- El larguero intermedio no pasa por ahí. `DynamicIntermediateBeamGeometry.Supports` recibe de quien la llama el punto
  `FIN_POSTE` del poste. El catálogo solo tiene `FIN_POSTE` para el poste formado. Para un canal la búsqueda devuelve (0, 0)
  y el apoyo se queda en el límite.
- Lo piden así tres sitios de dibujo: `DynamicIntermediateBeamLateralBuilder`, los largueros de `DynamicSystemPlantaBuilder`
  y `PushBackIntermediateBeamLateralBuilder`. El BOM solo pide la cuenta de apoyos: no cambia.
- Es la misma familia de fallo que R-3 y R-4: un sitio que nombra por su cuenta un punto del poste formado.

**Ya estaba anotado.** Decisiones §35, en «Lo que esta ronda no decide», lo dejó como observación para el Owner: «Dónde debe
ir es un dato del Owner. No se toca.» Ahora el Owner lo señala como error.

**Lo que falta para corregir.** Que el Owner confirme la cara. Con la regla del rack formado, el origen del larguero va en el
origen del poste primario: en este rack, X 196.59, sobre el alma del canal primario. La sesión no lo da por decidido.

No visto en AutoCAD por la sesión: el Push Back estructural. Solo leído en el código.

### Hallazgo 2 — el suelo de la bota y de la defensa

**La regla del código.** La bota, el protector lateral y la defensa van en el origen del bloque de la placa base: el origen
del poste menos el punto `MONTAJE_POSTE` de la placa en esa vista. Es la misma para formada y estructural
(`SelectiveSafetyPlacement.AppendAtPost` y las defensas de Dinámico y Push Back).

**El catálogo.** `MONTAJE_POSTE` de cada placa base, en pulgadas:

| Placa base | FRONTAL | LATERAL | PLANTA |
|---|---|---|---|
| Formada, atornillable de 3/16" | (0, 0.2798) | (0, 0.1875) | (0.3897, 0) |
| Estructural, soldada de 3/8" | (0, 0) | (0, 0) | (0, 0) |

**Medido en los volcados de §58.**

| Pieza y vista | Formada (D4) | Estructural (D5) |
|---|---|---|
| Placa base, corte lateral | Y -0.1875 | Y 0 |
| Bota, frontal | Y -0.2798 | Y 0 |
| Protector lateral, frontal | Y -0.2798 | Y 0 |
| Protector lateral, corte lateral | Y -0.1875 | Y 0 |
| Defensa, corte lateral | Y -0.1875 | Y 0 |

**Lectura de la sesión.** Es lo que el Owner supone.

- En la placa formada, el origen del bloque queda debajo del arranque del poste: 0.1875 in en el corte lateral y 0.2798 in en
  la frontal. La bota y la defensa se apoyan ahí.
- En la placa soldada, el catálogo dice que el origen del bloque es el arranque del poste. La captura del Owner muestra la
  placa dibujada debajo de esa línea. El origen del bloque está entonces en la cara donde apoya el poste, no en el suelo, y
  la bota y la defensa quedan sobre la cara de arriba de la placa.
- No es un error de cálculo: el código hace lo mismo en los dos tipos. La diferencia es dónde tiene su origen cada bloque,
  y la fila del catálogo que lo acompaña.

La sesión no abrió el bloque. Que la placa está dibujada debajo de su origen sale de la captura del Owner.

**Lo que haría falta para corregir.** Dos cambios que van juntos: el punto base del bloque de la placa soldada, al suelo, en
FRONTAL y LATERAL (biblioteca del Owner); y `MONTAJE_POSTE` con la altura a la que queda el arranque del poste sobre ese
origen, en esas dos vistas (catálogo del repositorio). Uno solo de los dos deja la placa fuera de sitio.

En PLANTA la fila de la placa soldada también es (0, 0): la bota queda en el origen del canal. En formada queda 0.3897 in
antes. El Owner no lo señaló.

**Lo que esta sección no cubre.**

- Ninguna corrección: no hay commit de producto ni de catálogo.
- El resultado del smoke del Owner sobre la guía de entrada y el desviador: no lo dijo.
- El resto del smoke enfocado de la sesión: Push Back y Selectivo siguen sin mirar.

**Evidencia local, sin versionar.** `D:\i72-smoke\r4-20261206\`: las dos capturas del Owner,
`O1-owner-larguero-intermedio-poste-derivado.png` y `O2-owner-bota-y-placa-base.png`, y los volcados de §58.

**Abierto.**

- Hallazgo 1: la cara donde va el larguero intermedio en el poste derivado reforzado estructural.
- Hallazgo 2: si el Owner cambia el bloque de la placa soldada, y el valor de `MONTAJE_POSTE` que le corresponda.
- Qué vio el Owner de la guía de entrada y del desviador.
- El resto del smoke enfocado de R-4: Push Back y Selectivo.
- De R-4: dónde va la bota en un poste CPS a lo largo del frente y del fondo, y qué alturas valen para el desviador en un
  canal.
- El Owner no ha confirmado las lecturas ni las decisiones de la sesión de decisiones §27 a §37.
- m3 y las propuestas P-1 a P-5, P-7 y P-8 de la revisión.
- Las observaciones que decisiones §32, §35, §36 y §37 dejaron sin decidir, y las que §51 y §56 dejaron para el Owner.
- A10-INV-05 y A11-INV-05, el tope estructural. Faltan el bloque y los datos que lista decisiones §25.
- El smoke completo sobre el SHA que se declare Candidato.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre 5b44125b (20 353 / 0)
UI Full local:        PASS sobre 5b44125b (3 471 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47721310684)
Smoke en AutoCAD:     PARCIAL sobre 5b44125b (§58). Smoke rápido del Owner: dos hallazgos sin corregir, el larguero
                      intermedio del poste derivado reforzado y el suelo de la bota y la defensa sobre la placa soldada
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-12)
```

## 60. El larguero intermedio del poste derivado reforzado, al origen del poste, sobre `c88a5964`: suites y CI pasan; sin smoke, sin Candidato (2026-12-07)

Decisiones §38 registra la orden del Owner, «En el intermedio, se debe de corregir llevándolo al inicio del poste, el
orígen», y la lectura de la sesión. Decisiones §39 la precisa tras la lectura independiente del cambio. Esta sección es la
evidencia de esa corrección. La hizo la misma sesión que el diagnóstico de §59 (SAME-SESSION ROLE). No cambia ninguna regla:
no hay enmienda. **No declara Candidato y no es la Owner Validation. El smoke en AutoCAD no se ha hecho.**

| Dato | Valor |
|---|---|
| SHA del producto | `c88a5964fcf9023794ad84da181a22673af776ae` |
| Commits de la ronda | `e1ca3614`, decisiones §38 y contrato, solo documentos. `382ee548`, decisiones §39, solo documentos. `c88a5964`, producto y pruebas. |
| Base | `ccc895d0`, la punta de la evidencia §59. Su producto es el de `5b44125b`. |
| Plugin compilado | Worktree aparte `D:\i72-li-c88a5964`. `RackCad.Plugin.dll`, versión `1.0.0+c88a5964…`, SHA-256 `9432AF86210EA6450FC88638C36D0985ED6A78A9729819AFF254C877F6826EB7`. |

### Qué estaba mal

Es el hallazgo 1 de §59. Los apoyos del larguero intermedio nombraban por su cuenta `FIN_POSTE`, el punto del poste formado
donde acaba el perfil y empieza el refuerzo. Un canal CPS no tiene esa fila en el catálogo: tiene `FIN_PATIN`. La búsqueda
daba (0, 0) y el larguero se quedaba en el límite entre los dos separadores, donde se juntan los dos patines. El canal
primario estaba un patín antes.

Lo pedían así cuatro sitios: el corte lateral del Dinámico, la planta, el corte lateral del Push Back y el BOM, que solo
cuenta los apoyos.

### Rojo, contra el producto de `5b44125b`

Rack de un frente y 4 fondos, con el límite del poste derivado en X 102. Push Back de dos lados con los límites en X 102 y
X 306.

| Sistema y vista | Esperado | Medido |
|---|---|---|
| Dinámico y Push Back, corte lateral y planta, canal de 3 in | «Expected: 100.59» | «Actual: 102» |
| Dinámico y Push Back, corte lateral y planta, canal de 4 in | «Expected: 100.416» | «Actual: 102» |
| Push Back de dos lados, cama dibujada como es | «Expected: 100.59» | «Actual: 102» |
| Push Back de dos lados, corrida de B a A | «Expected: 103.41» | «Actual: 102» |

- Primera medición, antes de corregir: 26 casos, 13 fallos y 13 superados.
- Segunda medición, con las pruebas reforzadas tras la lectura independiente: 51 casos, 26 fallos y 25 superados. Se midió
  apartando la corrección y volviéndola a poner; los siete archivos quedaron con el mismo SHA-256 que antes de apartarla.
  Otros 4 casos piden a la corrección el nombre del punto y no compilan sin ella.
- Todos los casos de rack formado pasaban.

### Corrección

- `HeaderConstructionRules` nombra el punto del poste de cada tipo de cabecera: `ReinforcedPostMatePoint`, `FIN_POSTE` en
  formada y `FIN_PATIN` en estructural.
- `DynamicDerivedPostGeometry.PrimaryMate` lee ese punto en el catálogo. Lo piden los cuatro sitios en vez de nombrar
  `FIN_POSTE`.
- El parámetro `finPoste` de `DynamicIntermediateBeamGeometry.Supports` pasa a `primaryMate`.
- No hay ramas nuevas por tipo de cabecera en `Systems/`. La guarda `HeaderConstructionDispatchGuardTests` pasa sin tocar
  su tabla.

### Resultado, en un rack estructural con el poste derivado reforzado

| Rack | Límite | Canal primario | Larguero intermedio, antes | Ahora |
|---|---|---|---|---|
| 4 fondos, canal de 3 in | X 102 | X 100.59 | X 102 | X 100.59 |
| 4 fondos, canal de 4 in | X 102 | X 100.416 | X 102 | X 100.416 |
| 8 fondos, canal de 3 in, como el del smoke de §58 | X 198 | X 196.59 | X 198 | X 196.59 |

- Igual en el corte lateral y en la planta, en el Dinámico y en el Push Back, y en el corte de cada poste.
- La altura sigue a la cama: los largueros de una misma mano de un nivel quedan sobre una recta inclinada.
- En un Push Back de dos lados, la cama dibujada en espejo queda como su espejo: un patín después del límite, sobre el otro
  canal del par. La tabla está en decisiones §39, punto 1.

### Lo que no cambia

- Un rack formado: sus casos pasaban antes y pasan después.
- Un poste derivado estructural sin refuerzo: el canal y su larguero siguen en el límite.
- Los largueros intermedios de los postes de cabecera, en el origen de su canal.
- La cuenta del BOM, en Dinámico y en Push Back: los mismos largueros que dibuja el corte lateral.
- Ningún archivo del editor clásico, de Largueros ni de la lista de archivos protegidos de la propuesta está en el commit:
  son uno de `Application/RackFrames`, seis de `Application/Systems` y uno de pruebas.

### Lo que queda como observación, y no se tocó

- El larguero alto de una cama corta de Push Back que termina en un poste derivado reforzado sigue en el límite (decisiones
  §39, punto 2). Leído en el código; no medido.
- La vista previa del editor clásico del Dinámico nombra `FIN_POSTE` por su cuenta (decisiones §38).
- El hallazgo 2 de §59, el suelo de la bota y la defensa: espera el cambio del bloque de la placa soldada.

### Lectura independiente del diff

Un subagente de contexto limpio leyó el cambio antes del commit. Solo lectura: no escribió ni compiló.

- **Ningún defecto que bloquee** en lo que decisiones §38 nombra.
- **Lo que pidió, hecho antes del commit:** medir y fijar el Push Back de dos lados, pruebas más firmes y el renombre del
  parámetro. Está en decisiones §39.
- **Lo que señaló y no se toca:** las tres observaciones de decisiones §39, punto 2.
- Lo que se cambió después de esa lectura no tuvo otra lectura independiente. Lo cubren las suites de abajo.

### Pruebas

`StructuralIntermediateBeamAtDerivedPostTests`, núcleo, 55 casos nuevos.

| Qué fija | Casos | Rojos contra `5b44125b` |
|---|---|---|
| El larguero en el origen del poste, corte lateral, uno por nivel | 6 | 4 |
| El larguero en el origen del poste, planta | 6 | 4 |
| El corte lateral y la planta coinciden | 2 | 2 |
| El corte de cada poste | 4 | 2 |
| Una cama de Push Back pedida por su frente | 3 | 2 |
| Un refuerzo que no llega hasta arriba | 2 | 2 |
| La altura del larguero sobre la cama del Dinámico, en su contacto | 3 | 2 |
| Los largueros de una mano de un nivel, sobre una recta inclinada | 6 | 4 |
| Push Back de dos lados: encontradas, corrida de A a B y corrida de B a A | 6 | 3 |
| El poste derivado estructural sin refuerzo: no cambia | 2 | 0 |
| Los largueros de los postes de cabecera: no cambian | 4 | 0 |
| El BOM compra los largueros que el corte lateral dibuja | 4 | 0 |
| El catálogo da el mismo patín en LATERAL y en PLANTA | 2 | 0 |
| Solo el poste formado nombra `FIN_POSTE` en `Systems/` | 1 | 1 |
| La autoridad nombra el punto de cada tipo de cabecera | 1 | No compila sin la corrección |
| Los apoyos reciben el arranque del perfil primario de su rack | 3 | No compila sin la corrección |

- Verde enfocado: 286 de 286. Son los 55 casos, la guarda y las pruebas que ya había de largueros intermedios, de postes
  derivados, del BOM y de las rondas anteriores de la revisión.
- No cubren: un rack de varios frentes, y un rack de dos lados con canales distintos en cada lado.

### Suites, build y CI sobre `c88a5964`

| Comprobación | Resultado |
|---|---|
| Core Full local, árbol limpio | 20 408 superadas, 0 fallos, 403 omitidas, 20 811 en total. 9 m 37 s. |
| UI Full local, árbol limpio | 3 471 superadas, 0 fallos, 48 omitidas, 3 519 en total. 17 m 23 s. |
| Build Debug del Plugin | 0 advertencias, 0 errores. |
| CI del SHA exacto | [CI 47851307897](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47851307897), `event=push`, verde en el primer intento, los cuatro jobs. |

Antes de la lectura independiente, Core Full se corrió sobre el árbol de trabajo como comprobación temprana. Pasó. No cuenta.

### Smoke en AutoCAD — no hecho

- El Owner pidió el control de la computadora (§58). La sesión no usa la pantalla ni arranca AutoCAD sin su orden.
- Hay un proceso `acad.exe` abierto que no es de la sesión. No se tocó.
- La biblioteca `D:\Base_de_datos_AutoCAD_V.0.dwg` sigue con el SHA-256 de decisiones §33, `027F8A27…7AAF`, y la fecha
  2026-12-06 12:57:27.

**Lo que el smoke debe mirar.**

- Dinámico estructural con el poste derivado reforzado, corte lateral y planta: el larguero intermedio en el origen del canal
  primario. En el rack de §58, en X 196.59 y no en X 198.
- Push Back estructural: lo mismo. En uno de dos lados, el lado B en espejo.
- Los mismos racks en formada: nada se mueve.

El smoke tendrá su propia sección cuando se haga.

**Abierto.**

- El smoke de esta corrección: del Owner con el DLL nuevo, o de la sesión cuando el Owner lo diga.
- La confirmación de decisiones §38 y de la lectura de la cama en espejo de decisiones §39.
- La observación del larguero alto de una cama corta de Push Back.
- Hallazgo 2 de §59: si el Owner cambia el bloque de la placa soldada, y el valor de `MONTAJE_POSTE` que le corresponda.
- Qué vio el Owner de la guía de entrada y del desviador en su smoke de `5b44125b`.
- El resto del smoke enfocado de R-4: Push Back y Selectivo.
- De R-4: dónde va la bota en un poste CPS y qué alturas valen para el desviador en un canal.
- El Owner no ha confirmado las lecturas ni las decisiones de la sesión de decisiones §27 a §37.
- m3 y las propuestas P-1 a P-5, P-7 y P-8 de la revisión.
- Las observaciones que decisiones §32, §35, §36 y §37 dejaron sin decidir, y las que §51 y §56 dejaron para el Owner.
- A10-INV-05 y A11-INV-05, el tope estructural. Faltan el bloque y los datos que lista decisiones §25.
- El smoke completo sobre el SHA que se declare Candidato.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre c88a5964 (20 408 / 0)
UI Full local:        PASS sobre c88a5964 (3 471 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47851307897)
Smoke en AutoCAD:     NO HECHO sobre c88a5964: la sesión no usa la pantalla sin orden del Owner; el smoke enfocado anterior
                      es el parcial de 5b44125b (§58) y el completo sigue siendo el de b11a01d6 (§51)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-12)
```

## 61. A-13, travesaños en el troquel de arriba de la placa M, sobre `e0839ccb`: suites y CI pasan; sin smoke, sin Candidato (2026-12-07)

Decisiones §40 registra la orden del Owner, «…puede usarse el troquel de arriba también para otro travesaño o otros dos», y
sus tres respuestas. La regla está en la enmienda [A-13](../../initiatives/I-72-A-13.md). Esta sección es la evidencia de su
implementación. La hizo la misma sesión que escribió la enmienda (SAME-SESSION ROLE). **No declara Candidato y no es la Owner
Validation. El smoke en AutoCAD no se ha hecho.**

| Dato | Valor |
|---|---|
| SHA del producto | `e0839ccb42fb73a7ec91facacc010696a1ad2296` |
| Commits de la ronda | `bb26d361`, decisiones §40, enmienda A-13 y contrato, solo documentos. `e0839ccb`, producto y pruebas. |
| Base | `d258b386`, la punta de la evidencia §60. Su producto es el de `c88a5964`. |
| Plugin compilado | Worktree aparte `D:\i72-a13-e0839ccb`. `RackCad.Plugin.dll`, versión `1.0.0+e0839ccb…`, SHA-256 `2C6D653109C2B6C8D814618EA66ECD1BD197802111ABCC5AF828B9A659F9C5BB`. |

### Qué hace

- **Dato.** `FrameHorizontal.UpperMountingFace`, opcional: el lado del travesaño del troquel de arriba. Sin valor es «Ninguno».
  «Lado» sigue siendo el del travesaño del troquel de abajo, que toda horizontal lleva.
- **Resolvedor.** Con el dato, un segundo miembro travesaño por horizontal: del segundo troquel de la placa M izquierda al
  segundo de la derecha, con el perfil de la horizontal y su propio lado. Va justo después del travesaño de abajo de su
  horizontal; las diagonales siguen al final.
- **Corte lateral, planta y BOM.** Leen la misma lista de miembros y no cambian. El resumen del corte lateral de un sistema
  sigue contando horizontales, no travesaños.
- **Guardado.** El dato solo se escribe en una cabecera estructural y solo cuando hay travesaño arriba. Una formada no lo
  escribe ni lo lee. Sin versión de esquema nueva.
- **Comparador entre vistas.** El lector de vocabulario cerrado admite el miembro como un lado o nulo, y la comparación tipada
  lo compara.
- **Editor de la ventana RackCad.** Campo «Troquel de arriba» debajo de «Lado», con «Ninguno», «Lado A», «Lado B» y «Ambos
  lados». La fila del alzado dice qué lleva arriba. «Cantidad» sigue fija en 1 y su texto remite a los dos campos.
- No cambia ningún XAML: la vista ya dibuja los campos de la horizontal desde su lista.

### Resultado, en la cabecera de referencia

Cinco horizontales a 8, 52, 96, 110 y 126 in, travesaños en el lado A y dos diagonales en el lado B. Ángulo de 34.13 in de
corte: 32.632 in entre barrenos, igual arriba que abajo.

| «Lado» en las cinco | «Troquel de arriba» en las cinco | Travesaños en el BOM | Instancias en el corte lateral |
|---|---|---|---|
| Lado A | Ninguno | 5, como hoy | 5 |
| Ambos lados | Ninguno | 10, como hoy | 5 |
| Lado A | Lado A | 10 | 10 |
| Lado A | Lado B | 10 | 10 |
| Lado B | Ambos lados | 15 | 10 |
| Ambos lados | Lado B | 15 | 10 |
| Ambos lados | Ambos lados | 20 | 10 |

- El resto del BOM no cambia: 2 postes, 2 placas base, 10 placas M y 2 diagonales.
- Una sola horizontal con los dos campos en «Ambos lados»: 4 travesaños suyos, 8 en la cabecera, y el corte lateral dibuja
  dos en esa placa, uno por troquel.
- **Planta.** Rige la §3.7 de la propuesta: por cada lado, una instancia por pieza y por tramo.
  - En la cabecera de referencia los dos lados ya tienen ese tramo: el A por los travesaños y el B por las diagonales. Un
    travesaño arriba no añade instancia en ninguno. En el lado B el tramo pasa a dibujarse como travesaño.
  - En una cabecera sin diagonales, con travesaños solo en el lado A, un travesaño arriba en el lado B añade una instancia.
  - A13-INV-02 lo dice más corto: «solo gana una instancia en el lado que no tenía travesaño con ese tramo». Lo exacto es
    «que no tenía ninguna pieza igual con ese tramo».
- **Rack estructural.** Con «Troquel de arriba» en una horizontal de la cabecera de un poste de un Selectivo, el corte lateral
  del sistema dibuja una instancia más y el BOM del rack cuenta un travesaño más, o dos con «Ambos lados».

### Rojo

Las pruebas no compilan sin el dato nuevo, así que el rojo se midió quitando una pieza del producto cada vez. En cada
medición se corrieron las pruebas enfocadas, se devolvió el archivo y se comprobó su SHA-256.

| Pieza quitada | Casos que fallan |
|---|---|
| El resolvedor no crea el miembro de arriba | 30 |
| Lo crea entre los troqueles de abajo | 9 |
| Lo crea sin marcarlo como de arriba | 10 |
| El documento nunca escribe el dato | 15 |
| Lo escribe también en una cabecera formada | 1 |
| Lo lee también en una cabecera formada | 1 |
| Lo escribe aunque no haya travesaño arriba | 9 |
| El lector de vocabulario cerrado no conoce el miembro | 8 |
| El lector admite cualquier valor | 1 |
| La comparación tipada no lo compara | 4 |
| El editor lo escribe en una cabecera formada | 1 |
| La copia de una horizontal lo pierde | 1 |
| «Duplicar arriba» lo pierde | 1 |
| No cuenta como diferencia respecto al estándar | 1 |
| No sale entre los cambios | 5 |
| El resumen del corte lateral cuenta travesaños | 1 |
| El campo no se ofrece, pruebas de interfaz | 5 |
| La fila del alzado no lo dice, pruebas de interfaz | 3 |

- Las 18 mediciones dieron fallos y ningún error de compilación. Se hicieron con 61 casos de núcleo y 21 de interfaz.
- Tras la lectura independiente se añadieron 6 casos de núcleo y 1 de interfaz. Su medición aparte:

| Pieza quitada | Casos que fallan |
|---|---|
| El documento nunca escribe el dato | 2 de los nuevos, Dinámico y Push Back; 17 con los de antes |
| Una horizontal nueva nace con travesaño arriba | 2, «Dividir en dos» y «Agregar panel arriba» |
| El campo nunca queda en solo lectura, prueba de interfaz | 1 |
| Otro texto de «Horizontales» en lo calculado, prueba de interfaz | 1 |

- Los casos de «Eliminar» y «Combinar» con el dato presente son guardas: fijan lo que el editor ya hace y ninguna pieza de
  A-13, quitada sola, los pone en rojo.
- El producto no cambió entre las mediciones y el commit.

### Lectura independiente del diff

Un subagente de contexto limpio leyó el cambio antes del commit. Solo lectura: no escribió ni compiló.

- **Ningún defecto que bloquee.**
- **Un punto menor, que no se toca.** El comparador entre vistas admite y compara el dato también en una cabecera formada.
  - Un documento hecho a mano con el dato en una horizontal formada, en una sola de dos vistas, las da por divergentes, aunque
    las dos se lean igual: la lectura normal de una formada lo ignora.
  - Falla hacia el lado seguro: nunca da por iguales dos vistas distintas. El producto no escribe el dato en una formada.
  - Es lo mismo que ya pasa con la placa M de un poste (`LatticePlateCatalogId`). Cambiarlo es cambiar la forma canónica del
    comparador, que no es de A-13.
- **Huecos de pruebas que señaló, cubiertos antes del commit.**
  - El dato dentro de un Dinámico y de un Push Back estructurales: sobrevive a guardar y abrir el rack.
  - «Eliminar», «Combinar», «Dividir en dos» y «Agregar panel arriba» con el dato presente.
  - El campo en solo lectura mientras se escribe el dibujo, y el texto de «Horizontales» en lo calculado.
- **Lo que señaló y queda como observación.**
  - Una horizontal nueva de «Dividir en dos», de «Agregar panel arriba» o del recálculo de paneles nace sin travesaño arriba.
  - «Combinar», «Eliminar» y la vista previa del recálculo quitan una horizontal sin decir que su travesaño de arriba se va
    con ella. Con «Lado» pasa lo mismo.
  - El recálculo de paneles conserva el dato por posición: la horizontal i lo lleva a su nueva elevación.
  - «Cambiar de plantilla» no se puede probar con datos reales: hay una sola plantilla estructural. Pasa por la misma
    regeneración que «Alto», que sí se prueba.
  - `I58F1DomainOracle`, el oráculo escrito a mano de I-58, no compara el dato. Tampoco compara el tipo de cabecera ni la
    placa M del poste, que también son de I-72.
  - «Byte a byte» de una cabecera sin el dato se fija por el orden de los miembros escritos y por ida y vuelta, no contra un
    archivo dorado anterior a A-13. Los pins de JSON que ya había en Core Full siguen pasando.
- Lo que se cambió después de esa lectura son solo pruebas. No tuvo otra lectura independiente.

### Pruebas

`StructuralUpperTravesanoTests`, núcleo, 67 casos nuevos.

| Obligación | Qué fija | Casos |
|---|---|---|
| A13-INV-01 | El miembro: de segundo troquel a segundo troquel, su lado, su perfil, su orden, de una a cuatro piezas, poste con refuerzo, y el modelo de antes sin el dato | 15 |
| A13-INV-02 | Corte lateral: una instancia más, con el bloque y la regla de inserción del de abajo. Planta: los dos casos de la §3.7 | 9 |
| A13-INV-03 | El BOM, con la línea completa de la cabecera de referencia | 8 |
| A13-INV-04 | No se escribe sin travesaño arriba; sobrevive como cabecera suelta, en la copia en memoria y dentro de un Selectivo, un Dinámico y un Push Back; una formada no lo lee | 8 |
| A13-INV-05 | Lector de vocabulario cerrado y comparación: cabecera suelta y rack Selectivo | 9 |
| A13-INV-06 | El editor sobre el borrador: escribir, quitar, cambios, restaurar, formada, «Duplicar arriba», recálculo, regenerar, «Cantidad», dentro de un rack, y las cuatro operaciones del alzado | 15 |
| A13-INV-07 | Mismo lado del mismo troquel que una diagonal: sin motivos y sin aviso | 1 |
| Paso de OV-12 | El corte lateral de un sistema y el BOM de un rack Selectivo | 2 |

`StructuralCabeceraEditorUiTests`, interfaz: 5 pruebas nuevas y los pins de campos de una existente. 22 en total.

- El campo debajo de «Lado», con sus cuatro opciones, y lo que escribe; «Ninguno» lo quita.
- Varias horizontales: «Varía» hasta elegir uno para todas.
- Solo lectura mientras se escribe el dibujo.
- La cabecera de un poste dentro de un rack estructural.
- La vista: una lista con ese nombre en una cabecera estructural y ninguna en una formada.

- Verde enfocado: 67 de 67 en núcleo y 22 de 22 en interfaz.
- No cubren: el dibujo en AutoCAD; un rack Dinámico o Push Back resuelto con el dato, más allá de su guardado; y la
  orientación del ángulo de arriba, que es un dato abierto.

### Suites, build y CI sobre `e0839ccb`

| Comprobación | Resultado |
|---|---|
| Core Full local, árbol limpio | 20 475 superadas, 0 fallos, 403 omitidas, 20 878 en total. 13 m 45 s. |
| UI Full local, árbol limpio | 3 476 superadas, 0 fallos, 48 omitidas, 3 524 en total. 38 m 31 s; corrió a la vez que la creación del worktree del build. |
| Build Debug del Plugin | 0 advertencias, 0 errores. |
| CI del SHA exacto | [CI 47889805832](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47889805832), `event=push`, verde en el primer intento, los cuatro jobs. |

### Smoke en AutoCAD — no hecho

- El Owner pidió el control de la computadora (§58). La sesión no usa la pantalla ni arranca AutoCAD sin su orden.
- Hay un proceso `acad.exe` abierto que no es de la sesión. No se tocó.
- La biblioteca `D:\Base_de_datos_AutoCAD_V.0.dwg` sigue con el SHA-256 de decisiones §33, `027F8A27…7AAF`, y la fecha
  2026-12-06 12:57:27.
- La captura que el Owner mandó con «Así se ve» es local y no se versiona.

**Lo que el smoke debe mirar.**

- Paso nuevo de OV-3: cabecera estructural suelta, una horizontal con «Lado» y «Troquel de arriba» en «Ambos lados». El corte
  lateral dibuja dos travesaños en esa placa M, uno en cada troquel, y el BOM cuenta cuatro para esa horizontal.
- Paso nuevo de OV-12: en la cabecera de un poste de un rack estructural, «Troquel de arriba» en «Lado A» en una horizontal.
  El corte lateral del rack dibuja el travesaño de arriba y el BOM cuenta uno más.
- Hacia dónde mira el ángulo del travesaño de arriba. Hoy se dibuja como el de abajo.
- Una cabecera sin travesaños arriba y una formada: nada se mueve.

El smoke tendrá su propia sección cuando se haga.

**Abierto.**

- El acuerdo del Owner sobre el resto de A-13, más allá de sus tres respuestas de decisiones §40.
- La orientación del ángulo del travesaño de arriba.
- El smoke de A-13 y el de la corrección de §60: del Owner con el DLL nuevo, o de la sesión cuando el Owner lo diga.
- Si el comparador debe ignorar el dato en una cabecera formada.
- Todo lo que la evidencia §60 deja abierto.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre e0839ccb (20 475 / 0)
UI Full local:        PASS sobre e0839ccb (3 476 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47889805832)
Smoke en AutoCAD:     NO HECHO sobre e0839ccb: la sesión no usa la pantalla sin orden del Owner; el smoke enfocado anterior
                      es el parcial de 5b44125b (§58) y el completo sigue siendo el de b11a01d6 (§51)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-13)
```

## 62. Smoke del Owner sobre los largueros: el intermedio pasa; hallazgo en el larguero de salida de una cama corta de Push Back, con la causa localizada; sin corregir, sin Candidato (2026-12-07)

§60 y §61 terminan sin smoke. Esta sección registra lo que el Owner informó de su propio smoke y lo que la sesión midió al
buscar la causa. La sesión no usó la pantalla ni AutoCAD: leyó el código y midió con una prueba temporal, que no se
versiona. No cambia el producto ni ninguna regla. **No declara Candidato y no es la Owner Validation.**

**Lo que el Owner escribió**, con dos capturas de su AutoCAD:

> «Funciona bien para intermedios, pero para el de salida no creo»

- Las capturas son locales y no se versionan.
- Primera captura: un poste derivado reforzado de un rack estructural, donde una cama termina por su extremo alto. El
  larguero de ese extremo arranca en la línea media de la caja de los dos canales y sobresale de la caja.
- Segunda captura: tres postes con sus largueros intermedios. El del poste derivado arranca con la caja.
- La sesión no comprobó qué DLL cargó el AutoCAD del Owner: no lo toca. Lo que las capturas muestran coincide con lo que
  `e0839ccb` dibuja, medido abajo.

### Lo que pasa — el larguero intermedio

El Owner lo da por bueno: «Funciona bien para intermedios». Es la corrección de `c88a5964` (§60), que seguía sin smoke.
Queda como lo dicho por el Owner sobre su propio smoke. No es un smoke de la sesión ni cubre los pasos de OV.

### Hallazgo — el larguero de salida de una cama que termina en un poste derivado reforzado

Lectura de la sesión, a confirmar: «el de salida» es el larguero del extremo alto de una cama de Push Back, el de troquel
redondo (`LARGUERO_ESCALON_TROQUEL_REDONDO`). El código lo llama así en `PushBackLoadBeamGeometry.HighBeams`.

**Medido.** Push Back de un frente y ocho fondos, con una cama por nivel de 3 a 8 fondos: el rack de
`PushBackHighEndHandTests`. En formada y en estructural con poste CPS de 3". El límite entre los dos separadores está en
X 198 del corte lateral. Solo la cama de 4 fondos termina ahí.

| Pieza, corte lateral | Formada | Estructural |
|---|---|---|
| Poste primario | X 195 | X 196.59 |
| Refuerzo | X 198 | X 199.41, espejado |
| Largueros intermedios de los otros niveles | X 195 | X 196.59 |
| Larguero de salida de la cama de 4 fondos | X 198, sin espejar | X 198, sin espejar |
| Tope posterior de esa cama | X 198.875, espejado | no se dibuja (H-5) |

- Formada: el larguero de salida arranca donde arranca el refuerzo. Queda sobre el poste de refuerzo.
- Estructural: arranca donde se juntan los dos patines. La caja va de X 196.59 a X 199.41. El larguero queda sobre el canal
  de refuerzo y sobresale de la caja. Es lo que muestra la primera captura.
- Las camas de 3, 5, 6, 7 y 8 fondos terminan en un poste de cabecera. Su larguero de salida va en el origen de ese poste,
  con su mano, en formada y en estructural. Ahí no hay diferencia.

**Causa.**

- `PushBackPlacements.Resolve` pone el larguero de salida en `PushBackCellDepth.RearX`: el final del módulo que cierra la
  última posición de la cama. En un poste derivado eso es el límite entre los dos separadores.
- La mano sí sigue al intermedio: `HighBeams` toma la que tendría un larguero intermedio en esa posición (I-42, corrección
  5B). La posición no: es el límite, sin pasar por `DynamicDerivedPostGeometry`.
- La corrección de §60 movió el apoyo del larguero intermedio (`DynamicIntermediateBeamGeometry.Supports`). El larguero de
  salida no pasa por ahí.
- No es una regresión. La rama no ha tocado `PushBackPlacements`, `PushBackLoadBeamGeometry`, `PushBackCellDepth` ni
  `DynamicLoadBeamGeometry`: la posición es la de `main`.
- De esa X dependen más piezas: el final de la cama, que es su contacto con ese larguero; las elevaciones
  (`PushBackElevations`); el tope posterior (`PushBackRearTopeBuilder`); y el contenido de la celda
  (`PushBackCompositeContent`). La longitud comercial de la cama (`PushBackCellDepth.BedLength`) sale del mismo límite.

**Ya estaba anotado.** Decisiones §39, en lo que quedó sin tocar: «El larguero alto de una cama corta de Push Back […] queda
como observación para el Owner». Entonces estaba leído en el código, sin medir. Ahora está medido y el Owner lo señala.

**El Dinámico, medido en un caso.** Dinámico de dos frentes, de 8 y de 4 fondos, en formada y en estructural. El frente corto
termina en X 204, donde la estructura pone una cabecera. Su larguero va en el origen del poste de esa cabecera. En ese caso
el hallazgo no aparece. No se midieron otros repartos de frentes.

**No medido.**

- Una cama dibujada espejada que termine en un poste derivado reforzado: el lado B de un Push Back de dos lados, o una
  corrida de B hacia A. Por lectura del código arranca igual en el límite, espejada.
- El poste CPS de 4".

**Lo que falta para corregir.** Una regla del Owner: dónde va el larguero de salida cuando su cama termina en un poste
derivado reforzado de un rack estructural. La sesión no la da por decidida.

- Con la regla del larguero intermedio (decisiones §38) iría en el origen del poste: X 196.59 en este rack.
- La formada lo pone hoy sobre el refuerzo, no sobre el poste primario. Falta saber si la formada se queda como está.
- Mover ese larguero mueve el final de la cama y lo demás que depende de esa X. Falta saber si cambia la longitud comercial
  de la cama.

Una regla nueva es una enmienda, A-14, y va antes que el código.

**Método.** Una prueba temporal en `tests/RackCad.Tests`, corrida una vez (1 / 0) y borrada. El árbol quedó limpio en
`d6d4943e`. No se corrieron las suites: no hay cambio de producto.

**Abierto.**

- La regla del larguero de salida.
- Lo que el Owner vio del resto: A-13, la guía de entrada y el desviador. Su mensaje solo habla de los largueros.
- La orientación del ángulo del travesaño de arriba y el acuerdo del Owner sobre el resto de A-13.
- Todo lo que la evidencia §61 deja abierto.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre e0839ccb (20 475 / 0)
UI Full local:        PASS sobre e0839ccb (3 476 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47889805832)
Smoke en AutoCAD:     NO HECHO por la sesión sobre e0839ccb. El Owner informó de su propio smoke: el larguero intermedio
                      pasa y el larguero de salida tiene el hallazgo de esta sección
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-13)
```

## 63. A-14, el larguero de salida de Push Back en el origen del poste derivado, sobre `98a8b2dc`: suites y CI pasan; sin smoke, sin Candidato (2026-12-07)

A la pregunta de la evidencia §62 el Owner respondió «Sí, al origen». Decisiones §41 registra la respuesta y la lectura de la
sesión. La regla está en la enmienda [A-14](../../initiatives/I-72-A-14.md). Esta sección es la evidencia de su
implementación. La hizo la misma sesión que escribió la enmienda (SAME-SESSION ROLE). El producto se hizo con Claude Fable
5.2; el Owner cambió después el modelo de la sesión a Claude Opus 5.5, que escribió esta sección. **No declara Candidato y no
es la Owner Validation. El smoke en AutoCAD no se ha hecho.**

| Dato | Valor |
|---|---|
| SHA del producto | `98a8b2dcc01022b3ba3828171a5d8bada58435e7` |
| Commits de la ronda | `5322d84a`, decisiones §41, enmienda A-14 y contrato, solo documentos. `98a8b2dc`, producto y pruebas. |
| Base | `60fe064c`, la punta de la evidencia §62. Su producto es el de `e0839ccb`. |
| Plugin compilado | Worktree aparte `D:\i72-a14-98a8b2dc`. `RackCad.Plugin.dll`, versión `1.0.0+98a8b2dc…`, SHA-256 `88A7CA2921AA5E047CC4F2F5241CBA0BFC381A403D7ED8D31CDA245F092C0159`. |

### Qué hace

- **Regla por tipo de cabecera.** `HeaderConstructionRules.HighEndBeamOnDerivedPostOrigin`: no en formada, sí en estructural.
  No se añadió ninguna rama por tipo en `Systems/`.
- **Dónde se dibuja.** `PushBackHighEndBeamGeometry.OriginX`. Es la frontera donde acaba la cama, como siempre, salvo sobre un
  poste derivado y reforzado de un rack estructural. Ahí es el origen del canal primario del par. Lo da
  `DynamicDerivedPostGeometry`, la misma autoridad que coloca el larguero intermedio (decisiones §38).
- **Corte lateral.** `PushBackPlacements.Resolve` aplica esa X a la colocación alta. Las elevaciones, el larguero y el tope ya
  leían la colocación y se mueven con ella.
- **Planta.** `PushBackSystemPlantaBuilder` mueve su larguero de salida con la misma función.
- **Mano.** Se pregunta por la frontera (`PushBackPlacements.RearBoundaryX`), no por la X dibujada. No cambia.
- **Identidad del extremo alto.** Sigue siendo la frontera de módulos (`PushBackCellDepth.RearX`). La longitud comercial de
  la cama, sus apoyos, el BOM y el corte donde aparece cada extremo no leen la X dibujada.

### Medido después del cambio

Los racks de la evidencia §62 y los dos casos que §62 dejó sin medir: la cama espejada y el poste CPS de 4".

| Rack estructural | Cama | Antes | Ahora |
|---|---|---|---|
| Escalera de un lado, CPS 3 | 4 fondos, límite en X 198 | X 198 | X 196.59, sin espejar |
| Escalera de un lado, CPS 4 | 4 fondos, límite en X 198 | X 198 | X 196.416, sin espejar |
| Dos lados encontradas, CPS 3 | 2 fondos del lado A, límite en X 102 | X 102 | X 100.59, sin espejar |
| Dos lados encontradas, CPS 3 | 2 fondos del lado B, límite en X 306 | X 306 | X 307.41, espejado |
| Corrida de A a B, CPS 3 | 4 fondos, límite en X 198 | X 198 | X 196.59, sin espejar, en el lateral y en la planta |
| Corrida de B a A, CPS 3 | 4 fondos, límite en X 594 | X 594 | X 595.41, espejado, en el lateral y en la planta |

- En los seis, la X nueva es el origen de un canal del par, con la misma mano que el larguero. Es también la X de los
  largueros intermedios de ese poste.
- Los mismos racks con cabeceras formadas: el larguero sigue en el límite. Sin cambio.
- La mano es en todos la de un rack formado.

Lo que sigue al larguero, en la cama de 4 fondos de la escalera:

| Poste | Contacto alto de la cama, X | Elevación del larguero | Ángulo de la cama |
|---|---|---|---|
| CPS 3 | 197.8451 → 196.4351 | 76.875, sin cambio | 1.4563° → 1.4669° |
| CPS 4 | 197.8451 → 196.2611 | 76.875, sin cambio | 1.4563° → 1.4682° |

El larguero se queda en el mismo troquel. Los otros cinco niveles de la escalera no cambian: mismas X, mismas elevaciones y
mismos ángulos antes y después. El «antes» se midió devolviendo la colocación a la frontera, con una prueba temporal que se
borró.

### Lo que no cambia, con prueba

- Un rack formado, en los tres racks de arriba.
- Un poste derivado estructural sin refuerzo: el larguero sigue en el límite, con su único canal.
- Las camas de 3, 5, 6, 7 y 8 fondos de la escalera, que terminan en un poste de cabecera: siguen en el origen de ese poste,
  con su mano. En formada y en estructural.
- La mano de los seis largueros de salida de la escalera: la de un rack formado y la del larguero intermedio de esa frontera.
- La cama de 4 fondos: longitud comercial 198, frontera 198, apoyos en X 54, 102 y 150. En formada y en estructural.
- El BOM de la escalera: seis camas, de 150, 198, 246, 294, 342 y 396, una de cada una, y seis largueros de salida.

### Pruebas

`StructuralHighEndBeamAtDerivedPostTests`, 19 pruebas: las obligaciones A14-INV-01 a A14-INV-07 de la enmienda.

- **Rojo antes del producto.** Sobre `5322d84a`, 17 pruebas: 10 pasan y 7 fallan. Las 7 son los casos estructurales: el
  larguero en el límite en vez de en el origen, con CPS 3 y con CPS 4; el contacto alto de la cama, con los dos; la cama
  espejada del rack de dos lados; y la corrida, en los dos sentidos. Los controles pasan. Las otras 2 nombran la función nueva
  y se añadieron con el producto.
- **Verde con el producto.** 19 de 19.
- **Rojo por sabotaje.** Se quitó una pieza cada vez, se corrieron 50 pruebas enfocadas y se devolvió el archivo comprobando
  su SHA-256. Al final, 50 de 50.

| Sabotaje | Pruebas que caen, de 50 |
|---|---|
| La función devuelve siempre la frontera | 8 |
| La regla también vale en formada | 7, una de ellas de `PushBackHighEndHandTests` |
| La regla tampoco vale en estructural | 9 |
| También el poste derivado sin refuerzo | 2 |
| Toda frontera, no solo la del poste derivado | 2 |
| La colocación vuelve a la frontera | 7 |
| La mano del larguero, preguntada por la X dibujada | 6 |
| `RearBoundaryX` devuelve la X dibujada | 6 |
| La planta no se mueve | 2 |
| La planta mueve solo la inserción, o solo el ancla | 2 y 2 |
| La mano de la planta, preguntada por la X dibujada | 2 |
| La mano del tope lateral, preguntada por la X dibujada | 0 |
| El fondo del tope de la planta, medido desde la frontera | 0 |

**Dos líneas sin prueba posible hoy.** Son las dos últimas filas, las del tope. Un rack estructural no lleva tope posterior
(A-10) y en uno formado la X dibujada es la frontera: hoy las dos lecturas dan lo mismo. Se dejaron iguales a las del larguero
para no tener dos lecturas distintas de la misma X. Dónde iría un tope estructural sigue sin regla del Owner (H-5).

### Suites y CI

| Comprobación | Resultado |
|---|---|
| Push Back, Dinámico y reglas de construcción, enfocadas | 2 792 superadas, 0 fallos, 7 omitidas. |
| Core Full local, árbol limpio | 20 494 superadas, 0 fallos, 403 omitidas, 20 897 en total. 9 m 9 s. |
| UI Full local, árbol limpio | 3 476 superadas, 0 fallos, 48 omitidas, 3 524 en total. 20 m 43 s; corrió a la vez que la creación del worktree del build. |
| Build Debug del Plugin | 0 advertencias, 0 errores. |
| CI del SHA exacto | [CI 47920333488](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/47920333488), `event=push`, verde en el primer intento, los cuatro jobs. |

### Revisión independiente

Un subagente de solo lectura revisó `98a8b2dc` contra A-14, sin correr nada. No encontró ningún defecto contra la regla
escrita ni ninguna caída. Señaló un caso que A-14 no define, y la sesión lo midió.

**El caso que A-14 no define.** Un Push Back estructural de dos lados, con poste derivado reforzado y dos ranuras en cada
lado: una de 4 fondos y otra de 8. Los módulos de un lado siguen a su ranura más honda. Por eso la cama de 4 fondos termina
en el poste derivado, en X 198. Su larguero de salida es una sola pieza entre dos líneas de postes, y esas dos líneas no
tienen el mismo poste en X 198:

| Línea de postes, en la planta | Poste en X 198 | Larguero antes | Larguero ahora |
|---|---|---|---|
| La compartida con la ranura de 8 fondos | Par reforzado: canales en 196.59 y 199.41 | 198, en la junta de los patines | 196.59, en el origen del canal primario |
| La exterior de la ranura de 4 fondos | Un solo canal, con origen en 198 | 198, en el origen del canal | 196.59, 1.41 in antes del canal |

- Ninguna X sirve a las dos líneas. Antes fallaba la línea compartida, que es el hallazgo de §62. Ahora falla la exterior.
- El corte lateral de la línea exterior depende del lado B. Sin lado B en esa ranura, dibuja solo el canal en 198, y el
  larguero queda 1.41 in antes. Con lado B, dibuja el par y además un canal en 198: tres perfiles. Los postes no cambiaron en
  esta ronda; esos tres perfiles ya se dibujaban antes.
- En un rack de un lado el caso no aparece. Con frentes de 4 y 8 fondos, la estructura pone una cabecera donde acaba el
  frente corto, en X 150 a 204. Su larguero sigue en el origen de esa cabecera.
- Las mediciones se hicieron con dos pruebas temporales en el worktree aparte del build. Se borraron y el árbol quedó limpio.

Hace falta una regla del Owner. La sesión no la da por decidida y no cambió el código para este caso.

**Lo demás que señaló, sin corregir.**

- Una cama espejada que termina en el poste derivado, por encima de un refuerzo de altura parcial. Su larguero queda en el
  origen del canal de refuerzo, que a esa altura no existe. Es lo que el larguero intermedio ya hace desde §39. Es una
  lectura del código, no una medición.
- La planta toma la inserción del larguero dinámico como la frontera. Vale porque la fila `TROQUEL,PLANTA` de los dos CPS
  tiene X 0. El desplazamiento de la planta sale de la fila `FIN_PATIN` lateral; hoy la lateral y la de planta coinciden.
- La elevación de un apoyo intermedio en el corte frontal de un rack de dos lados interpola desde la frontera. Si el
  desplazamiento cambiara el troquel del larguero, el error sería de unas 0.05 in. En los racks medidos el troquel no cambió.
- Sin la fila `FIN_PATIN` lateral del poste, el larguero no se movería y no habría aviso. Los postes, en cambio, fallan con
  error.

### Smoke en AutoCAD — no hecho

- El Owner pidió el control de la computadora (§58). La sesión no usa la pantalla ni arranca AutoCAD sin su orden.
- Hay un proceso `acad.exe` abierto que no es de la sesión. No se tocó.
- La biblioteca `D:\Base_de_datos_AutoCAD_V.0.dwg` sigue con el SHA-256 de decisiones §33, `027F8A27…7AAF`, y la fecha
  2026-12-06 12:57:27.

**Lo que el smoke debe mirar.** Es el paso que A-14 añade a OV-14.

- El rack de la captura del Owner: Push Back estructural, poste derivado reforzado, una cama que termina en él. El larguero
  de salida queda dentro de la caja de los dos canales, sobre el canal primario, alineado con los largueros intermedios de
  los otros niveles.
- Lo mismo en la planta.
- La cama sobresale del larguero de salida un patín más que antes. Su longitud no cambió.
- El mismo rack con cabeceras formadas: nada se mueve.

El smoke tendrá su propia sección cuando se haga.

**Abierto.**

- La regla del Owner para una cama corta de un rack de dos lados que termina en el poste derivado con postes distintos en
  sus dos líneas.
- La confirmación del Owner de la lectura de decisiones §41, en particular que la longitud comercial de la cama no cambia.
- El smoke de A-14: del Owner con el DLL nuevo, o de la sesión cuando el Owner lo diga.
- La cama espejada sobre un refuerzo de altura parcial.
- Dónde iría un tope posterior estructural (H-5).
- Todo lo que la evidencia §62 deja abierto.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre 98a8b2dc (20 494 / 0)
UI Full local:        PASS sobre 98a8b2dc (3 476 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47920333488)
Smoke en AutoCAD:     NO HECHO sobre 98a8b2dc: la sesión no usa la pantalla sin orden del Owner; el smoke enfocado anterior
                      es el parcial de 5b44125b (§58) y el completo sigue siendo el de b11a01d6 (§51)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-14)
```

## 64. Smoke de A-14 en AutoCAD sobre `98a8b2dc`, hecho por la sesión: el larguero de salida pasa en el lateral y en la planta; sin Candidato (2026-12-07)

A la pregunta «¿Quién hace el smoke del larguero de salida con el DLL nuevo?» el Owner respondió «Hazlo tú». Esta sección es
ese smoke. Lo hizo la sesión que implementó A-14 (SAME-SESSION ROLE), con Claude Opus 5.5. Cubre el paso que A-14 añade a
OV-14. **No declara Candidato y no es la Owner Validation.**

| Dato | Valor |
|---|---|
| SHA del producto | `98a8b2dcc01022b3ba3828171a5d8bada58435e7` |
| Plugin | `D:\i72-a14-98a8b2dc\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, versión `1.0.0+98a8b2dc…`, SHA-256 `88A7CA29…0159`, el mismo antes y después. |
| AutoCAD | Uno aparte, AutoCAD 2025 (25.0s), creado por COM desde un proceso de fondo de la sesión. Era un proceso nuevo: al empezar no había otro `acad.exe` abierto. |
| Carga | `NETLOAD` por COM. Al aviso de seguridad, «Load Once» con un clic. Los tres módulos `RackCad.*` cargados salen de `D:\i72-a14-98a8b2dc`. |
| Dibujo | Copia del dibujo de Push Back de los smokes anteriores, en `D:\i72-smoke\a14-20261207\`. Se cerró sin guardar y su SHA-256 no cambió. |
| Biblioteca | `D:\Base_de_datos_AutoCAD_V.0.dwg`, SHA-256 `027F8A27…7AAF`, fecha 2026-12-06 12:57:27, la misma antes y después. |

**Método.**

- Cada cambio se hizo en la ventana RackCad del AutoCAD de prueba, por UI Automation, y se escribió con «Actualizar».
- Las posiciones se leyeron por COM. Son las referencias de bloque de las definiciones `Push Back 1 - lateral 1` y
  `Push Back 1 - planta`, con dos niveles de anidación, en coordenadas de la vista.
- La pantalla se usó para el clic de «Load Once», para abrir la lista «Camas de la celda» y para desplazar el inspector.
  Todo en el AutoCAD de prueba. No se escribió nada en la línea de órdenes con el teclado.
- Las imágenes salen de la exportación BMP del propio AutoCAD (`Document.Export`), porque la ventana RackCad tapa el área
  de dibujo. Se abrieron las cuatro. Son locales y no se versionan.
- Algunas lecturas por COM durante un redibujo volvieron rechazadas (`RPC_E_CALL_REJECTED`) o vacías. Se repitieron al
  terminar el redibujo y no cuentan como resultado.

**El dibujo de partida.** Push Back estructural con poste CPS de 3": un frente, tres niveles, ocho fondos y 396 in de largo.
Tiene un poste derivado reforzado en X 198, con canales en 196.59 y 199.41. La copia se había dibujado con un DLL anterior
a §60: los largueros intermedios del poste derivado estaban en X 198. El primer «Actualizar» redibujó el rack entero con
`98a8b2dc`, y quedaron en 196.59.

### Resultados

| Paso | Cambio en la ventana | Corte lateral: larguero de salida | Planta: larguero de salida | Resultado |
|---|---|---|---|---|
| 1 | Celda F1 · N2 a 4 fondos | N2 en X 196.59, sin espejar, troquel en Y 76.875. N1 y N3 siguen en 396, espejados. | 396, espejado, sin cambio | PASS en el lateral |
| 2 | Las tres celdas a 4 fondos | Los tres en 196.59, sin espejar (Y 4.875, 76.875 y 148.875) | 396, sin cambio | PASS en el lateral |
| 3 | Control: cabecera formada, mismas celdas | Los tres en X 198, sin espejar; tope en 198.875, espejado | 396 | PASS: nada se mueve |
| 4 | Estructural, dos sentidos, estructura de 4 posiciones por lado, camas encontradas de 4 fondos | Lados A y B en X 204, una cabecera, sin desplazamiento | 204 | PASS: A-14 no actúa en una cabecera |
| 5 | Camas encontradas de 2 fondos por lado | Lado A en 100.59, sin espejar. Lado B en 307.41, espejado. | 204, sin cambio | PASS en el lateral |
| 6 | Corrida A → B de 6 fondos | 304.59, sin espejar (Y 8.875, 80.875 y 152.875) | 304.59, sin espejar | PASS en el lateral y en la planta |

- Pasos 1 y 2: el larguero de salida queda en la X de los largueros intermedios del mismo poste derivado.
- Paso 3: al cambiar a formada, la ventana pone el poste por defecto de la formada, el omega con troquel gota de agua. Su
  poste derivado tiene postes en X 195 y 198. El larguero de salida en 198 es lo que §62 midió en formada.
- Paso 4: el rack pasa a 408 in. El lado A va de 0 a 204 y el lado B de 204 a 408, con dos cabeceras espalda con espalda en
  X 204. Los postes derivados reforzados están en X 102 (canales en 100.59 y 103.41) y en X 306 (304.59 y 307.41).
- Paso 5: coincide con la tabla de §63, 102 → 100.59 y 306 → 307.41 espejado.
- Paso 6: la cama termina en la frontera X 306, sobre el poste derivado del lado B. Queda 1.41 in antes de la frontera, como
  en §63.

**Lo que se ve en las imágenes.** En los acercamientos del paso 1 y del paso 6, el perfil del larguero de salida arranca en
la cara del primer canal del par y queda dentro de la caja de los dos canales. La cama llega al larguero.

### Observación: la planta no dibuja una cama más corta que su frente

- En los pasos 1, 2 y 5 la planta no cambió. Con las tres celdas a 4 fondos, la planta sigue dibujando las ocho posiciones
  del frente: largueros intermedios en 246, 294 y 342 y el de salida en 396. El lateral dibuja cuatro.
- Con camas encontradas de 2 fondos, la planta dibuja la estructura de 4 posiciones de cada lado.
- `PushBackSystemPlantaBuilder` lo dice en su comentario de clase: la planta junta los niveles en una línea y toma el
  larguero alto del final del frente. A-14 no cambia eso: solo mueve ese larguero cuando ese final cae en un poste derivado.
  Eso pasa en la corrida del paso 6.
- Queda como observación para el Owner. No se corrigió y no se mide como defecto de A-14.

### Otras observaciones

- «Encontradas» no se quedaba mientras el frente del lado B estaba en blanco. Es una guarda de la ventana: «Un frente sin uno
  de los lados solo admite el otro». Al activar ese frente, las celdas pasaron solas a «Encontradas».
- Con la estructura del lado A en 4 posiciones y el frente en 8, la ventana avisa: «Lado A: la estructura manual (4 fondos)
  es menor que la propuesta derivada (8)». El aviso no bloqueó «Actualizar».

### Lo que este smoke no cubre

- El poste CPS de 4" y la corrida de B a A. Solo están en las pruebas (§63).
- La longitud comercial de la cama y el BOM.
- Los cortes frontales.
- El caso sin regla de decisiones §42: ranuras de 4 y 8 fondos en el mismo lado.
- La cama espejada sobre un refuerzo de altura parcial.

**Limpieza.** El dibujo se cerró sin guardar y el AutoCAD de prueba se cerró por COM. Al final no quedaba ningún `acad.exe`.
No se tocaron ajustes del Owner, el registro, SECURELOAD ni rutas de confianza.

**Abierto.**

- La cama corta de un rack de dos lados con postes distintos en sus dos líneas: se queda como está por ahora (decisiones §42).
- La confirmación del Owner de decisiones §38 a §41, en particular que la longitud comercial de la cama no cambia.
- La planta que no dibuja una cama más corta que su frente, observada arriba.
- La cama espejada sobre un refuerzo de altura parcial.
- Dónde iría un tope posterior estructural (H-5).
- Todo lo que la evidencia §62 deja abierto.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre 98a8b2dc (20 494 / 0)
UI Full local:        PASS sobre 98a8b2dc (3 476 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47920333488)
Smoke en AutoCAD:     PASS sobre 98a8b2dc, hecho por la sesión por orden del Owner («Hazlo tú»): larguero de salida en el
                      lateral (un lado, dos lados y corrida) y en la planta (corrida); control formado sin cambio
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-14)
```

## 65. Smoke de A-13 y del resto de R-4 en AutoCAD sobre `98a8b2dc`, hecho por la sesión: pasan; el ángulo del travesaño de arriba espera al Owner; sin Candidato (2026-12-07)

A la pregunta «¿Hago ya las pruebas en AutoCAD de A-13 y del resto de R-4?» el Owner respondió «Sí, hazlas». Esta sección es
ese smoke. Lo hizo la sesión que implementó A-13 y R-4 (SAME-SESSION ROLE), con Claude Opus 5.5. Cubre el paso que A-13
añade a OV-3 y a OV-12, y la parte de R-4 que §58 dejó sin hacer: el desviador en Push Back y en Selectivo. **No declara
Candidato y no es la Owner Validation.**

| Dato | Valor |
|---|---|
| SHA del producto | `98a8b2dcc01022b3ba3828171a5d8bada58435e7`. Contiene A-13 (`e0839ccb`) y R-4 (`5b44125b`). |
| Plugin | `D:\i72-a14-98a8b2dc\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, el de §64, SHA-256 `88A7CA29…0159`, el mismo antes y después. |
| AutoCAD | Uno aparte, AutoCAD 2025 (25.0s), creado por COM desde un proceso de fondo de la sesión. El proceso de fondo comparó la lista de procesos antes y después de crearlo: era un proceso nuevo, y durante el smoke no había otro `acad.exe`. |
| Carga | `NETLOAD` por COM. Al aviso de seguridad, «Load Once» con un clic. Los módulos `RackCad.*` cargados salen de `D:\i72-a14-98a8b2dc`. |
| Dibujos | Copias de los dibujos de Push Back y de Selectivo de smokes anteriores, en `D:\i72-smoke\a13r4-20261207\`, más una segunda copia del Selectivo para la cabecera suelta. Se cerraron sin guardar y su SHA-256 no cambió. |
| Biblioteca | `D:\Base_de_datos_AutoCAD_V.0.dwg`, SHA-256 `027F8A27…7AAF`, fecha 2026-12-06 12:57:27, la misma antes y después. |

**Método.**

- Cada cambio se hizo en la ventana RackCad del AutoCAD de prueba, por UI Automation, y se escribió con «Actualizar».
- Las posiciones se leyeron por COM. Son las referencias de bloque dentro de la definición de cada vista, con dos niveles de
  anidación, en coordenadas de la vista.
- El BOM se leyó en la misma ventana: «Ver el BOM de este rack», «Calcular de nuevo» y los componentes desplegados.
- Las imágenes salen de la exportación BMP del propio AutoCAD (`Document.Export`), porque la ventana RackCad tapa el área
  de dibujo. Se abrieron las tres. Son locales y no se versionan.
- Algunas lecturas por COM durante un redibujo volvieron rechazadas (`RPC_E_CALL_REJECTED`). Se repitieron al terminar el
  redibujo y no cuentan como resultado.

**El punto de inserción de la cabecera suelta.** «Insertar vistas de la cabecera» pide en AutoCAD un punto por vista, y
mientras lo pide AutoCAD rechaza las llamadas COM. La ventana RackCad tapa la línea de órdenes, así que no se pudo clicar en
ella. Se insertaron dos vistas, lateral y planta: el intento de dejar solo el lateral marcó otro elemento de la ventana.

- Primero se mandó el punto, con `\n` al final, en un mensaje `WM_COPYDATA` a la ventana principal del AutoCAD de prueba.
  Antes se comprobó que esa ventana era de su proceso.
- Después, con esa ventana al frente, se tecleó el punto con la herramienta de pantalla y se pulsó Intro.
- Ninguno de los dos envió el punto. La línea de órdenes acumuló `-3000,0-3000,-400` sin enviarlo. No se sabe cuál de los
  dos canales escribió ese texto. Los campos de la ventana RackCad seguían igual.
- Un `\r` solo, por `WM_COPYDATA`, envió esa entrada; AutoCAD no la tomó como punto y volvió a pedirlo. Después cada punto
  entró con su texto y un `\r` en otro mensaje: el lateral en (-3000, 0) y la planta en (-3000, -400). La orden terminó con
  «COMPLETED (2/2)».
- Es un canal nuevo en estos smokes. Solo lleva texto a la línea de órdenes del AutoCAD de prueba; no contesta diálogos ni
  toca seguridad ni ajustes.

### R-4: el desviador en Push Back y en Selectivo

| Paso | Rack y cambio | Medido | Resultado |
|---|---|---|---|
| 1 | Push Back estructural, poste CPS de 3". La copia tenía los desviadores como antes de R-4. Un cambio de ida y vuelta en «Defensa en Posterior en P1» y «Actualizar» redibujaron el rack. | Frontal de entrada-salida: desviadores en X 0.75 y 54.244, antes 0 y 53.494; el larguero está en 0.75. Primera fila en 18.875, antes 18. Las de arriba en 70.875 y 142.875, 6 in bajo sus largueros (76.875 y 148.875). Corte lateral: primera fila en 18.875. Planta: en el origen del poste, sin cambio. | PASS |
| 2 | Control: Selectivo formado de dos fondos, poste omega. Variante «Desviador A para poste de 3"», con sus valores por defecto: «Izquierda y Derecha», primer nivel a 18 in y desviadores en todos los niveles (42). | Frontal F1: primera fila en 18.6053. Las de arriba, 6 in bajo su larguero. X en el troquel de cada poste, con el larguero: 0.75, 64.25, 100.25, 123.75 y 199.75. Corte lateral: primera fila en 18.6053. Planta: en el origen del poste. | PASS: lo formado no se mueve |
| 3 | El mismo rack con «Tipo de cabecera» en «Estructural atornillada». La ventana pone el poste CPS de 3" y el larguero de troquel redondo. | Frontal F1: primera fila en 18.875. Las de arriba, 6 in bajo su larguero (62.875, 114.875, 134.875, 186.875 y 206.875). X en el troquel de cada poste, con el larguero: 0.75, 64.244, 100.244, 123.738 y 199.738. Corte lateral: primera fila en 18.875. Planta: en el origen de cada poste. | PASS |

- Los valores de los pasos 1 y 3 son los «Esperado» de la tabla roja de §57.
- La guía de entrada solo existe en el Dinámico; su smoke pasó en §58.

### A-13: los travesaños en el troquel de arriba

| Paso | Escenario y cambio | Corte lateral | BOM | Resultado |
|---|---|---|---|---|
| 4 | OV-12. El Selectivo estructural del paso 3, «Editar cabecera…» de P1 en el fondo 1. En H3, a 96 in, «Troquel de arriba» en «Lado A». «Aplicar la cabecera al borrador del rack» y «Actualizar». | Un travesaño más en H3, en X 4.684 y Y 100.5, 4 in sobre el de abajo (96.5). Mismo bloque y misma escala que el de abajo. La cabecera de P1 en el fondo 2 no cambia. | 383 → 384 piezas. La cabecera personalizada cuenta 8 horizontales; la otra cabecera de 228" sigue en 7. | PASS |
| 5 | OV-3. Cabecera suelta nueva, «Estructural atornillada», plantilla «Estructural estándar», 132 in, cinco horizontales. En H4, a 110 in, «Lado» y «Troquel de arriba» en «Ambos lados». «Actualizar». | Dos travesaños en la placa M de H4, uno en cada troquel: Y 110.5 y 114.5. | Horizontales 5 → 8: H4 cuenta cuatro. Piezas 21 → 24. | PASS |

- En la fila de la horizontal, el alzado dice qué lleva arriba: «… lado A, y otro travesaño en el troquel de arriba, lado A».
- En el paso 5 se eligió H4 porque los paneles de arriba y de abajo son de cierre, sin diagonal.

**Lo que se ve en las imágenes.** En los acercamientos del paso 4 y del paso 5 los dos travesaños de una placa M se ven
iguales: el de arriba es el mismo perfil, con la misma orientación, desplazado 4 in. En el paso 4, la diagonal del panel de
arriba llega al troquel de arriba de la placa del otro poste, el mismo que usa el travesaño nuevo. En el corte lateral se
superponen; A13-INV-07 lo admite.

### Observaciones

- **El ángulo del travesaño de arriba se dibuja como el de abajo.** Es lo que A-13 deja abierto. Las imágenes van al Owner
  para que diga si el de arriba va girado.
- El cambio a «Estructural atornillada» de una cabecera suelta pide confirmar la regeneración y lista lo que se pierde. Con
  «Regenerar y perder estos cambios» la ventana pone la plantilla «Estructural estándar» y el poste CPS de 3".

### Lo que este smoke no cubre

- La planta de A-13 (A13-INV-02, §3.7) y guardar y volver a abrir el dato (A13-INV-04). Solo están en las pruebas.
- OV-12 con «Ambos lados» y varias horizontales a la vez.
- El desviador con una cabecera personalizada de canal de 4 in o con un peralte propio, los dos casos de §57. Solo están en
  las pruebas.
- El poste CPS de 4" y el Push Back de dos lados.
- La bota de R-4 en un poste CPS: espera un dato del Owner.

**Limpieza.** Los tres dibujos se cerraron sin guardar y el AutoCAD de prueba se cerró por COM. El proceso de fondo se
detuvo. Al final no quedaba ningún `acad.exe`. No se tocaron ajustes del Owner, el registro, SECURELOAD ni rutas de
confianza.

**Abierto.**

- Hacia dónde mira el ángulo del travesaño de arriba (A-13).
- La bota de R-4 en un poste CPS.
- La confirmación del Owner de decisiones §38 a §41.
- El suelo de la bota y la defensa sobre la placa soldada, que espera el cambio de su bloque (§59).
- Dónde iría un tope posterior estructural (H-5).
- Todo lo que la evidencia §64 deja abierto.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core Full local:      PASS sobre 98a8b2dc (20 494 / 0)
UI Full local:        PASS sobre 98a8b2dc (3 476 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 47920333488)
Smoke en AutoCAD:     PASS sobre 98a8b2dc, hecho por la sesión por orden del Owner: A-14 en §64 («Hazlo tú»); A-13
                      (OV-3 y OV-12) y el desviador de R-4 en Push Back y Selectivo en §65 («Sí, hazlas»)
Owner validation:     pendiente (OV-12…OV-15 con los pasos de A-8 a A-14)
```

## 66. A-15 sobre `c52ef5b1`: pruebas enfocadas, sabotaje y CI pasan; el Owner probó el DLL: «Funciona bien»; sin Candidato (2026-12-08)

Esta sección registra la ronda de [A-15](../../initiatives/I-72-A-15.md), el poste tope en un Selectivo de cabeceras
estructurales, y el merge de `main` que la precede. La hizo la sesión que la implementó (SAME-SESSION ROLE), con Claude
Opus 5.5. **No declara Candidato y no es la Owner Validation.**

| Dato | Valor |
|---|---|
| Merge de `main` | `0220ce5c`: trae I-73, integrada en `main` (`04cfb1f8`). Tres conflictos resueltos conservando las dos reglas (`AuthoredCanonical.cs`, `RackCadSafetyPanel.cs`, `docs/ROADMAP.md`) y dos expectativas de `StructuralSelectiveTopeUiTests` con la línea por celda de I-73. CI `48132494357` verde. |
| Documentos | `0e2a2316`: A-15, decisiones §45, contrato e `ideas-futuras`. |
| Producto | `c52ef5b10a94e02293b20f9a838637e0e06a92af`: catálogo (`TROQUEL_ESTRUCTURAL` con los valores del Owner), plan de topes, las tres vistas, ventana y pruebas. CI `48138277696` verde. |
| Pruebas enfocadas | Core: 32 / 0 de tope estructural, y 4525 / 0, con 36 omitidas, de guardas, catálogo y Selectivo. UI: 261 / 0, con 1 omitida, de tope, panel y pestaña. Core Full y UI Full no se corrieron sobre este SHA: se corren sobre el Candidato, después de la prueba del Owner. |
| DLL | `D:\i72-a15-c52ef5b1\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, versión `1.0.0+c52ef5b10a94e02293b20f9a838637e0e06a92af`, SHA-256 `3F1235F0…F6D0`, del 2026-12-08 13:09:29. Worktree separado; no se borra sin orden del Owner. |

**Sabotaje sobre `c52ef5b1`.** Un script cambió una cosa a la vez en el worktree de la rama, corrió las pruebas enfocadas y
restauró el archivo. Cada archivo volvió a su SHA-256 de antes.

| Caso | Sabotaje | Resultado |
|---|---|---|
| S1 | El tope entra por su origen, no por su punto | 9 de 32 fallan |
| S2 | El punto no se refleja con el espejo | 9 de 32 fallan |
| S3 | En estructural sirve cualquier variante | 10 de 32 fallan |
| S5 | El estructural ancla en `TROQUEL_TOPE`, el punto del formado | 9 de 32 fallan |
| S6 | El lateral usa el paso de 2 in del formado | **0 fallan** |
| S7 | El poste de anclaje es siempre el CPS de 3 in | 2 de 32 fallan |
| S10 | El catálogo cambia la Y lateral del punto (0.4346 a 0.4345) | 6 de 32 fallan |
| S11 | El formado también entra por el punto del tope | 11 de 32 fallan |
| S12 | El lateral ancla en el poste formado del rack y no en el CPS | 5 de 32 fallan |
| S9 | El aviso de variante que no sirve sale vacío (Core) | 3 de 32 fallan |
| S8 | La ventana ofrece todas las variantes en estructural (UI) | 2 de 2 fallan |
| S9u | El aviso de variante que no sirve sale vacío (UI) | 1 de 2 fallan |

S6 no se detecta. La subida del tope es de 8 in, y en los racks de las pruebas el larguero cuelga de un troquel del CPS: con un
paso de 2 in o de 4 in el ajuste cae en el mismo troquel. Se registra como un hueco de las pruebas, no como un PASS.

**La prueba del Owner.** El Owner cargó ese DLL en su AutoCAD; la sesión no tocó ese AutoCAD. Su mensaje: «Funciona bien,
falta agregarlo al pushback». No hay capturas ni medidas de su prueba: es su observación. La segunda parte es una orden nueva
(decisiones §46, [A-16](../../initiatives/I-72-A-16.md)).

## 67. A-16 sobre `081c1e1b`: pruebas enfocadas, sabotaje y CI pasan; DLL para la prueba del Owner; sin Candidato (2026-12-08)

Esta sección registra la ronda de [A-16](../../initiatives/I-72-A-16.md), el poste tope en el tope posterior de un Push Back de
cabeceras estructurales. La hizo la sesión que la implementó (SAME-SESSION ROLE), con Claude Opus 5.5. **No declara Candidato
y no es la Owner Validation.**

| Dato | Valor |
|---|---|
| Documentos | `8ebfed7f`: A-16, decisiones §46, evidencia §66, contrato e `ideas-futuras`. CI `48142302722` verde. |
| Producto | `081c1e1b677a620b445e84e2ac43a294d854014a`: la regla compartida en `HeaderConstructionRules` (`TopeFits`, `TopeInsertion`; se retira `HasRearTope`), el tope posterior del Push Back en lateral, frontal posterior y planta, el BOM, los apoyos de una corrida y la ventana. El catálogo no cambia. CI `48147929194` verde. |
| Pruebas enfocadas | Core: 9021 / 0, con 37 omitidas, de Push Back, estructural, guardas, catálogo y Selectivo. UI: 916 / 0, con 7 omitidas, de Push Back, tope y seguridad. Core Full y UI Full no se corrieron sobre este SHA: se corren sobre el Candidato, después de la prueba del Owner. |
| DLL | `D:\i72-a16-081c1e1b\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, versión `1.0.0+081c1e1b677a620b445e84e2ac43a294d854014a`, SHA-256 `75A122B5…0FBB`, del 2026-12-08 13:59:12. Worktree separado; no se borra sin orden del Owner. Su copia de `connection-layout.csv` tiene las tres filas de `TROQUEL_ESTRUCTURAL`. |

**Sabotaje sobre `081c1e1b`.** Un script cambió una cosa a la vez en el worktree de la rama, corrió las pruebas enfocadas del
tope estructural (54 en Core, 1 en UI) y restauró el archivo. Cada archivo volvió a su SHA-256 de antes.

| Caso | Sabotaje | Resultado |
|---|---|---|
| T1 | El lateral pone el origen del tope sobre el troquel, no su punto | 4 de 54 fallan |
| T2 | La frontal pone el origen del tope sobre el troquel, no su punto | 3 de 54 fallan |
| T3 | La planta pone el origen del tope sobre el troquel, no su punto | 3 de 54 fallan |
| T4 | En estructural el tope busca los puntos del poste formado | 9 de 54 fallan |
| T5 | El lateral ajusta la altura con el paso de 2 in del formado | **0 fallan** |
| T6 | Un lado estructural sin tipo toma el larguero tope | 13 de 54 fallan |
| T7 | `Available` no pregunta si la pieza cabe | 5 de 54 fallan |
| T8 | `Places` no pregunta `Available` | 5 de 54 fallan |
| T9 | `TopeFits` acepta cualquier pieza en estructural | 26 de 54 fallan |
| T10 | El punto no se refleja con el espejo | 11 de 54 fallan |
| T11 | El BOM de un lado cuenta la pieza por defecto del formado | 1 de 54 fallan |
| T12 | El BOM de una corrida cuenta la pieza por defecto del formado | 1 de 54 fallan |
| T13 | El catálogo cambia la Y de planta del punto (-0.6875 a -0.6876) | 7 de 54 fallan |
| T14 | El catálogo cambia la X frontal del punto (-0.7500 a -0.7499) | 7 de 54 fallan |
| T15 | La ventana dibuja el tope de un lado cuya pieza no cabe | 1 de 54 fallan |
| T16 | El aviso de pieza que no cabe sale vacío (Core) | 1 de 54 fallan |
| T17 | «Tipo de tope» ofrece todas las variantes en estructural (UI) | 1 de 1 falla |
| T18 | «Tipo de tope» muestra la pieza del formado en estructural (UI) | 1 de 1 falla |
| T19 | El aviso de pieza que no cabe sale vacío (UI) | 1 de 1 falla |

T5 no se detecta, como S6 de A-15 (§66). El larguero alto cuelga de un troquel del CPS y la subida es de 8 in, así que con un
paso de 2 in o de 4 in el ajuste cae en el mismo troquel: las pruebas comprueban que el tope queda en un troquel del CPS, y lo
queda con los dos pasos. Se registra como un hueco de las pruebas, no como un PASS.

**Lo que queda.** La prueba del Owner con este DLL: el paso de A-16 en OV-14. Después, Core Full y UI Full sobre el Candidato.

## 68. A-17 sobre `d30623cb`: pruebas y CI pasan; el sabotaje encontró un hueco, ya cubierto; el Owner probó el poste tope del Push Back y la placa soldada; sin Candidato (2026-12-08)

Esta sección registra la ronda de [A-17](../../initiatives/I-72-A-17.md), la placa base soldada con su origen en el suelo, y las
dos pruebas del Owner que la rodean. La hizo la sesión que la implementó (SAME-SESSION ROLE), con Claude Opus 5.5. **No
declara Candidato y no es la Owner Validation.**

**La prueba del Owner de A-16.** En el mensaje de decisiones §47 el Owner escribió «Funciona bien en el pushback también»: en su
prueba, el poste tope de A-16 queda bien en el Push Back estructural. El DLL entregado era el de `081c1e1b` (§67); la sesión no
comprobó cuál cargó.

**La medición antes del cambio.** La sesión cambió solo la copia del catálogo que usan las pruebas, en la salida de compilación
de `tests/RackCad.Tests` (no versionada): las filas FRONTAL y LATERAL de la placa soldada, a (0, 0.375). Con el código de
`f5176bbc`, Core sin Legacy dio 20 545 / 1, con 403 omitidas. El único fallo,
`StructuralCabeceraResolverTests.ARowDeclaredAtTheOriginIsNotAMissingRow`, fijaba la fila LATERAL en (0, 0). Ninguna otra prueba
falló: en el código, los niveles, los troqueles, los largueros y los topes se miden desde el origen del poste, no desde la placa. La copia se restauró desde `assets/catalogs` y se
comprobó idéntica.

| Dato | Valor |
|---|---|
| Documentos | `732017d4`: A-17, decisiones §47 y contrato. Se subió junto con el producto; el CI corrió sobre la punta. |
| Producto | `d30623cbd4d2eec928039ce2f5ce26e9f4146cb8`: las dos filas de `assets/catalogs/connection-layout.csv`, la prueba nueva `StructuralBasePlateFloorTests` (15 casos) y la prueba del resolver, que ahora usa la fila PLANTA, todavía en el origen. El código no cambia. CI `48153891897` verde en el intento 1. |
| Prueba | `9047455a2ffebbac2e0d6b6ff4a62d248f0a76e7`: la defensa en la frontal del Push Back, que el sabotaje P10 encontró sin prueba. Solo pruebas. |
| Pruebas | Core sin Legacy: 20 561 / 0, con 403 omitidas (10 min 4 s). UI enfocada, de estructural, seguridad, Push Back, vista previa y cabecera: 1 150 / 0, con 10 omitidas (12 min 30 s). Core Full y UI Full no se corrieron sobre este SHA: se corren sobre el Candidato. |
| DLL | `D:\i72-a17-d30623cb\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, versión `1.0.0+d30623cbd4d2eec928039ce2f5ce26e9f4146cb8`, SHA-256 `6A83CCE4…2246`, del 2026-12-08 14:32:38, compilado con 0 advertencias y 0 errores. Worktree separado; no se borra sin orden del Owner. Su copia de `connection-layout.csv` tiene las dos filas nuevas. |

**Sabotaje sobre `d30623cb`.** Un script cambió una cosa a la vez en el worktree de la rama, corrió las pruebas de A-17
(`StructuralBasePlateFloorTests`, `StructuralCabeceraResolverTests` y `StructuralCatalogTests`) y restauró el archivo. Cada
archivo volvió a su SHA-256 de antes.

| Caso | Sabotaje | Resultado |
|---|---|---|
| P1 | El catálogo vuelve la fila FRONTAL de la placa soldada a (0, 0) | 4 de 125 fallan |
| P2 | El catálogo vuelve la fila LATERAL de la placa soldada a (0, 0) | 4 de 125 fallan |
| P3 | El catálogo sube también la fila PLANTA a (0, 0.375) | 3 de 125 fallan |
| P4 | El catálogo cambia la fila LATERAL de 0.375 a 0.3751 | 4 de 125 fallan |
| P5 | La bota y el protector lateral del Selectivo no restan el `MONTAJE_POSTE` en Y | 4 de 125 fallan |
| P6 | La frontal estructural pone la placa sin restar su `MONTAJE_POSTE` en Y | 3 de 125 fallan |
| P7 | El lateral estructural pone la placa sin restar su `MONTAJE_POSTE` en Y | 4 de 125 fallan |
| P8 | La bota del Dinámico en la frontal no resta el `MONTAJE_POSTE` en Y | 2 de 125 fallan |
| P9 | La defensa del Dinámico en la frontal no resta el `MONTAJE_POSTE` en Y | 2 de 125 fallan |
| P10 | La defensa del Push Back en la frontal no resta el `MONTAJE_POSTE` en Y | **0 fallan** sobre `d30623cb`; 2 de 127 sobre `9047455a` |
| P11 | La seguridad del corte lateral se apoya en Y 0, no en el origen de la placa | 4 de 125 fallan |

P10 no se detectó sobre `d30623cb`. No es un mutante equivalente: ninguna prueba miraba la defensa de la frontal del Push Back,
que tiene su propia colocación (`PushBackDefensePlan`). La sesión añadió esa prueba en `9047455a`, solo pruebas, y repitió P10:
fallan 2 de 127. El DLL de `d30623cb` sigue valiendo, porque el producto no cambió.

**La prueba del Owner de A-17.** Mensaje literal: «Funciona bien la placa, existe otro pendiente para I-72?»

- En su prueba, la placa soldada queda bien. No dijo nada de la bota, del protector lateral ni de la defensa.
- La sesión no comprobó qué DLL ni qué biblioteca cargó. El DLL de `d30623cb` estaba en `D:\i72-a17-d30623cb` desde las
  14:32, y la sesión lo había dicho en el chat.
- El hallazgo 2 de la evidencia §59 queda respondido por A-17 y por esta prueba.

**Lo que queda.** El Owner precisó su pregunta: «Por pendientes no me refiero a pruebas, sino bugs o implementaciones que
dijimos que se harían». La sesión le respondió en el chat con esta lista, tomada de decisiones §32 a §42 y de la evidencia §51,
§56 y §64. Nada de esto está corregido, y el Owner no lo puso como condición para cerrar I-72.

Implementaciones dichas y no hechas:

- R-4, la parte que espera un dato del Owner (decisiones §36). Dónde va la bota en un poste CPS, a lo largo del frente y del
  fondo: A-17 resolvió su suelo, no su X. Qué alturas valen para el desviador en un canal, con troqueles cada 4 in desde
  0.875 in. Si el desviador y la guía del catálogo, «para poste de 3"», sirven para un canal (P-5).
- m3, el foco del teclado en «Tramos». Entró en la ronda de los detalles menores (§35) y se quedó en observación (§56).
- Las propuestas que el Owner dejó «para la siguiente ronda» (§32) y que la §35 no tomó. P-2: «Redibujar» con un borrador
  limpio. P-3: una sola autoridad para anclar al poste, y una búsqueda estricta en el catálogo (una fila que falta bloquea con
  su motivo, no da (0, 0)). P-4: pruebas de concordancia entre vistas. P-5: la compatibilidad de los accesorios por tipo de
  cabecera, en el catálogo. P-7: el arnés de smoke en el repositorio. P-8: una revisión independiente en cada ronda. P-1 es
  cerrar I-72 por el camino corto; P-6 entró con R-8.

Defectos y observaciones vistos, sin corregir:

- La cama corta de un Push Back de dos lados con postes distintos en sus dos líneas: se queda como está (decisiones §42).
- La planta del Push Back no dibuja una cama más corta que su frente (§64).
- La cama espejada sobre un refuerzo de altura parcial (§64). Sin medir.
- El desviador (§32). Con niveles distintos por fondo, la frontal de un fondo dibuja a sus propias alturas desviadores de otro
  fondo; así era antes de I-72. Y el poste intermedio de un medio frente, en un fondo interior, lleva desviador en su cara
  posterior aunque esa cara no dé a un pasillo.
- Un larguero elegido a mano que es el predeterminado del otro tipo vuelve de estructural con el predeterminado formado (§35).
- La planta del Selectivo estructural cuelga sus largueros con la fila del poste formado (§37). Hoy da el mismo número que el
  canal. Leído en el código, no medido.
- Del smoke de §51: «Se calcula» no sigue al hueco; la nota de la tabla de tramos dice siempre «Se escribe con «Aplicar
  tramos».»; los topes de un medio frente que solo está en un fondo siguen los tramos del fondo 1.

Para cerrar I-72 quedan además el Candidato, la Owner Validation, el cierre y el merge en `main`, con la orden del Owner.

```text
FINAL_CANDIDATE_SHA:  no declarado
ADR-0054:             aceptado (2026-12-03)
Core sin Legacy:      PASS sobre d30623cb (20 561 / 0)
UI enfocada:          PASS sobre d30623cb (1 150 / 0)
Debug Plugin build:   PASS (0 / 0)
CI exact SHA:         GREEN en el intento 1 (run 48153891897)
Smoke en AutoCAD:     no hecho por la sesión. Prueba del Owner: «Funciona bien la placa» (A-17); «Funciona bien en el
                      pushback también» (A-16)
Owner validation:     pendiente (OV-1…OV-15 con los pasos de A-1 a A-17)
```

## 69. Ronda del Candidato y READY sobre `8be9134d` (2026-12-08)

Clasificación T4: `MEASURED`. La ronda la aceptó el Owner ([decisiones §48](../decisions/I-72.md)); tras el reinicio de su
computadora respondió «Sí, al volver» a «¿Corro las suites Full al volver del reinicio?». La hizo la sesión que implementó A-7…A-18
(SAME-SESSION ROLE), con Claude Opus 5.5. Usa el SDK 8.0.423 de `%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe` y toma las
identidades por `git rev-parse`. Las salidas completas están en el scratchpad de la sesión y no se versionan.

**Commits desde la evidencia §68**, todos subidos sin force y solo de documentos:

- `ca8ef0de`: los pendientes pasan a ideas futuras (decisiones §48). CI `48160617268` verde.
- `2dff8f8eb90f11d0651db768dae398ad3044e1f2`: las guías al día para READY-02. La de la cabecera estructural suma la §8, sobre
  Selectivo, Dinámico y Push Back. La de validación manual reúne los pasos vigentes de OV-12…OV-15. CI `48161816977` verde, 4 jobs.
- `8be9134df836b55a1633f24c3286e25ced26c20d`: [A-18](../../initiatives/I-72-A-18.md), decisiones §49 y el contrato.

**Primer intento sobre `2dff8f8e`, que no cuenta.** La sesión eligió `2dff8f8e` como Candidato. Compiló su DLL en
`D:\i72-cand-2dff8f8e` (0 errores y 0 avisos) y arrancó Core Full. El Owner pidió parar porque iba a reiniciar la computadora, y la
suite se detuvo sin terminar. Tras el reinicio, la sesión la arrancó de nuevo. Mientras corría, la revisión de READY-09 encontró
que A-6 se había editado después de versionarse (decisiones §49), y la sesión detuvo la suite otra vez. La corrección es A-18, que
crea un SHA nuevo y reinicia READY-02. Ni las builds ni el CI de `2dff8f8e` se reutilizan.

**Producto.** `8be9134d` no cambia `src`, `tests` ni `assets` respecto de `2dff8f8e` ni de `9047455a`, la última ronda de producto
(evidencia §68). Frente a `main` (`04cfb1f8`), la rama cambia 239 archivos en `src`, `tests` y `assets`, con 24 534 inserciones y
944 borrados, en 150 commits.

**Revisión de la Freeze y de las A-n (READY-09), con `git` sobre `8be9134d`:**

| Comprobación | Resultado |
|---|---|
| Proposal V6 | blob `09268af19cb6adefc80bbb72a4d6893f55770c44`, el del Freeze `8f20352f`; el Freeze solo cambió la línea `Frozen` respecto de la versión acordada (`43afd8ae`) |
| A-1…A-5 y A-7…A-18 | un commit cada una; secuencia continua, sin huecos ni duplicados, cada una con `Applies-to: I-72` y el Freeze identificado |
| A-6 | cuatro commits: la primera versión y tres ediciones; A-18 las registra y adopta el blob vigente, `3aa3c55f882c28a9e1917722ddc36bb31c39eb4e` (A18-INV-01 y A18-INV-02 cumplidas) |
| Decisiones y evidencia | solo secciones añadidas al final, salvo dos commits del 2026-11-29 (`a65e39a3` y `b168f39b`), anteriores al primer Candidato, que retocaron líneas de estado sin cambiar una decisión ni un resultado (decisiones §49) |
| ADR-0053 y ADR-0054 | aceptados; ADR-0053 solo recibió al final la sección «Notas posteriores» |
| Archivos STOP de la Proposal §10 | solo `SelectivePalletDesign.cs`, en `d1d5c339` (A-6), ya registrado en decisiones §21 y en A-7; ningún otro, y el editor clásico no cambia |

**Conformidad (READY-06).** Architect y Coordinador, **CONFORMING**, en SAME-SESSION ROLE (no es una revisión independiente), sobre
`8be9134d` frente a la Proposal V6 y A-1…A-18. Cada obligación tiene su prueba o su comprobación en la evidencia de su ronda:
A-1…A-5 en §§34–40; A-6, reemplazada en parte por A-7 y A-8, en §§41–42; A-7…A-17 en §§41–68, con sus pruebas citadas por
obligación; A-18 arriba. No hay REQUIRED abierto. Las lecturas de la sesión que esperan la confirmación del Owner (decisiones §27 a
§47) se confirman, o no, en la Owner Validation. Lo que el Owner pasó a ideas futuras (§48) no es una obligación de la V6 ni de
una A-n.

**Suites, builds y CI sobre `8be9134d`.** Core Full se corrió en el worktree de la rama. UI Full y las dos builds se corrieron
en el worktree separado `D:\i72-cand-8be9134d`, en modo detached sobre el mismo SHA. Las suites van sin filtro, es decir, Full =
Habitual + Legacy. Se corrieron una detrás de otra, sin escribir en el worktree mientras corrían. El árbol tenía 0 líneas de
`git status` antes y después de cada una.

```text
Candidate SHA:         8be9134df836b55a1633f24c3286e25ced26c20d
Arbol limpio:          SI (status-lines 0 antes y despues de builds, Core Full y UI Full)
SDK resuelto:          8.0.423 (%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe)
Debug UI build:        PASS  0 errores, 0 avisos (empieza 15:31:53 UTC-6)
Debug Plugin build:    PASS  0 errores, 0 avisos (termina 15:33:05 UTC-6)
Core Full local:       PASS  20598 superadas, 0 fallos, 403 omitidas, 21001 total (empieza 15:33:17 UTC-6, 8 m 49 s de pruebas)
UI Full local:         PASS  3497 superadas, 0 fallos, 48 omitidas, 3545 total (empieza 15:43:56 UTC-6, 15 m de pruebas)
CI exact SHA:          run 48166026425, event=push, ref=refs/heads/feature/cabecera-estructural-atornillada, head_sha=8be9134d,
                       4 jobs success (Tests, UI Tests, Build UI, Build Plugin)
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg, 525149 bytes, 2026-12-08 14:10:28,
                       SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1 (la que tiene la placa soldada de A-17)
AutoCAD:               AutoCAD 2025 R25.0.171.0.0
```

Core Full tiene 513 pruebas más que en §40 (21 001 frente a 20 488) y UI Full tiene 63 más (3 545 frente a 3 482): son las de A-6 a
A-17 y las que trajo `main` con I-73 (`0220ce5c`). La biblioteca se leyó sin bloquearla, y su huella era la misma antes y después de las suites. Es un archivo del Owner, fuera
del repositorio, con fecha de A-17 (§68).

**READY-01..READY-09**, en orden. La fetch de `origin` es de las 15:30:58 UTC-6:

| ID | Estado |
|---|---|
| READY-01 | cumplido: Freeze completo ([Proposal V6](../../initiatives/I-72-proposal-v6.md), `8f20352f`) con A-1…A-18, todas versionadas antes de esta evidencia. Lo que el Owner difirió está decidido por él (decisiones §48) y no cambia la Freeze |
| READY-02 | cumplido de nuevo después de A-18: decisiones hasta §49, A-1…A-18, contrato y guías (§8 de la guía de la cabecera estructural; OV-12…OV-15 en la de validación manual) versionados en `8be9134d` |
| READY-03 | cumplido: sin REQUIRED abierto ni discrepancia A. Las decisiones del Owner que se pidieron están respondidas: §47 (valores de la placa), §48 (pendientes) y la orden de correr las suites tras el reinicio. Las lecturas de la sesión de §27 a §47 se confirman en la Owner Validation |
| READY-04 | cumplido: `origin/main` = `04cfb1f8` = merge-base, ancestro del Candidato. No hay commits nuevos (`HEAD..origin/main` = 0), así que no hace falta rebase. La rama de origen apunta a `8be9134d` |
| READY-05 | cumplido: Core Full, UI Full y las builds en verde sobre `8be9134d`, y CI propio del SHA (run `48166026425`) con los 4 jobs en `success` |
| READY-06 | cumplido: Architect y Coordinador `CONFORMING` sobre `8be9134d` frente a la V6 y A-1…A-18, en SAME-SESSION ROLE (arriba) |
| READY-07 | cumplido: producto en `8be9134d`, árbol limpio, sin cambio ni commit de producto pendiente. El commit de esta evidencia y el del contrato solo tocan documentos |
| READY-08 | cumplido: OV-1…OV-15 asignados a I-72 y todos para este SHA, con los pasos de A-1…A-17 (A-18 no añade pasos). Ningún escenario retirado |
| READY-09 | cumplido con A-18: blob de la V6 = el del Freeze, y A-1…A-18 en secuencia continua con `Applies-to: I-72` y el Freeze identificado. Las tres ediciones de A-6 están registradas y adoptadas por A-18 (decisiones §49). Unidad V2 sin fuente V1. Las decisiones y la evidencia solo añaden secciones al final, salvo los dos retoques de 2026-11-29 registrados en §49 |

```text
FINAL_CANDIDATE_SHA:   8be9134df836b55a1633f24c3286e25ced26c20d
Owner validation:      required; pending (OV-1…OV-15)
```

`FINAL_CANDIDATE_SHA` es el SHA de producto. Los commits de la rama que vengan después y solo toquen documentos no son el
Candidato. Esta evidencia sirve para la Owner Validation solo mientras no cambien el SDK, el árbol limpio, la versión de AutoCAD y
la biblioteca de bloques.

| Identidad para NETLOAD | Valor |
|---|---|
| DLL Debug | `D:\i72-cand-8be9134d\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+8be9134df836b55a1633f24c3286e25ced26c20d` |
| SHA-256 del DLL | `BEB404F6C0259A484F51A618804BF4BB3591E0EEB74FF87FE8046A8DF7753835` (500 224 bytes, 2026-12-08 15:33:04; el mismo después de UI Full) |
| AutoCAD | AutoCAD 2025 R25.0.171.0.0 |

**Owner Validation.** Abre una sesión limpia de AutoCAD 2025 y carga el DLL de la tabla con `NETLOAD`, eligiendo «Load Once».
Usa la biblioteca registrada arriba y un dibujo sin el bloque viejo de la placa soldada. Los pasos son:

- OV-1…OV-9: §33.
- OV-10: §35.
- OV-11: §§37–40, más el paso de A-17 sobre la placa soldada.
- OV-12…OV-15: la parte de I-72 de la [guía de validación manual](../../guias/validacion-manual-autocad.md), que ya reúne los
  pasos de A-6…A-17, incluido el de A-13 en OV-3.

Registra PASS o FAIL por escenario, tus observaciones y tu veredicto explícito. La sesión no carga el DLL en el AutoCAD del Owner.

## 70. Owner Validation aprobada sobre `8be9134d` y cierre documental (2026-12-08)

Clasificación T4: `MEASURED` para las identidades y `OBSERVED BY OWNER` para la validación. La sesión no hizo smoke sobre
`8be9134d` ([decisiones §50](../decisions/I-72.md)).

**Owner Validation.** El Owner declaró en el chat: «Si es un smoke, hazlo tú, si es mi opinión de los PASS, ya lo realicé y está
bien, sería integrar a main». La sesión lo registra como **APROBADA** para OV-1…OV-15 con los pasos de A-1…A-17, sobre el Candidato
`8be9134d`, y como orden de integrar. La sesión no vio las pruebas ni comprobó qué DLL cargó el Owner. Sus pruebas documentadas son
las de §59, §62 y §§66–68. En la última, la de la placa soldada, el DLL era el de `d30623cb` (SHA-256 `6A83CCE4…2246`). `src` y
`assets` de `d30623cb` y de `8be9134d` son iguales (`git diff --name-only d30623cb 8be9134d -- src assets`: 0 archivos). La única
diferencia en `tests` es `StructuralBasePlateFloorTests.cs`.

**Identidades medidas otra vez después de la aprobación**, a las 17:10 UTC-6:

| Identidad | Valor |
|---|---|
| DLL del Candidato | `D:\i72-cand-8be9134d\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, 500 224 bytes, 2026-12-08 15:33:04, `1.0.0+8be9134df836b55a1633f24c3286e25ced26c20d`, SHA-256 `BEB404F6C0259A484F51A618804BF4BB3591E0EEB74FF87FE8046A8DF7753835`: el mismo de §69 |
| Biblioteca de bloques | `D:\Base_de_datos_AutoCAD_V.0.dwg`, 525 149 bytes, 2026-12-08 14:10:28, SHA-256 `2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1`: la misma de §69 |
| AutoCAD | AutoCAD 2025 R25.0.171.0.0 |

**Cierre documental.** El commit de cierre toca solo documentos:

- decisiones §50;
- esta sección;
- el contrato, que pasa a `status: integrated`;
- la fila de I-72 en ROADMAP;
- HANDOFF §1, §2, §4 y §5.

Lleva su propio CI. El merge, la CI posterior al merge con cobertura, la cobertura diferida del Candidato y la limpieza se
registran en el tag `integration/I-72`.

```text
FINAL_CANDIDATE_SHA:   8be9134df836b55a1633f24c3286e25ced26c20d
Owner validation:      APPROVED (declarada por el Owner en el chat, 2026-12-08; OV-1…OV-15)
Smoke de la sesión:    no sobre 8be9134d (decisiones §50); smokes anteriores en §§44–65
Integración:           ordenada por el Owner; merge, CI posterior, cobertura y limpieza en el tag integration/I-72
```
