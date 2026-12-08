# I-72 — Discovery: cabecera estructural atornillada

Unit `I-72`. Workflow V2. Rama `feature/cabecera-estructural-atornillada`, base `origin/main` `a0e12832`; la rama solo añade documentos.
Orden: [decisiones](../automation/decisions/I-72.md) §4. Datos del Owner: decisiones §3. Hechos medidos: [evidencia](../automation/evidence/I-72-evidence.md).

Cada afirmación es `MEASURED` salvo que diga `RECONSTRUCTED`, `INFERENCE` o `UNKNOWN` (LIFECYCLE §4).

## 1. Método y límites

- Código leído en la base `a0e12832`. No se modificó código ni pruebas y **no se ejecutó ninguna suite**.
- Los CSV del Owner se leyeron en el worktree, donde siguen sin commit; su respaldo está en la evidencia §5.
- Los bloques se midieron con `accoreconsole` en solo lectura sobre una **copia** de la biblioteca (SHA-256 `b56d4a21…501d`). El archivo
  del Owner no se abrió.
- Hueco declarado: no se enumeraron uno a uno los puntos donde un sistema recibe una cabecera copiada (§6).

## 2. DC-01 — Comportamiento actual de la cabecera formada

- **Modelo:** `RackFrameConfiguration` (alto, fondo, dos `PostAssembly`, dos `BasePlatePlacement`, `Horizontals`, `BracingPanels`).
  La celosía se describe en **troqueles** del poste: `CelosiaStartTroquel` = 3, `PasoTroquel` = 2 in, `PanelClear` = 44 in.
- **Generación estándar:** `RackFrameConfigurationFactory.ComputeStandardElevations`. Primera horizontal en `(3 − 1) × 2` = 4 in; una
  cada 44 in; la última queda en `alto − PostTopRemate` (4 in). El sobrante se cierra con 0, 1 (sobrante ≤ 24 in) o 2 horizontales;
  los paneles de cierre no llevan diagonal.
- **Dibujo lateral:** `LateralHeaderLayoutBuilder`. La elevación nominal se **ajusta al troquel** más cercano del poste
  (`TROQUEL_CELOSIA`.Y + k × paso). El travesaño se inserta con su punto `CELOSIA` sobre el troquel y recibe `LONGITUD` = distancia
  **entre troqueles** de los dos postes. La diagonal sale `DiagonalStartOffsetTroqueles` arriba de la horizontal inferior y llega
  `DiagonalEndOffsetTroqueles` abajo de la superior.
- **«Auto»:** `BracingPanel.ResolveDiagonalDirection`: panel impar sube de izquierda a derecha; par, de derecha a izquierda.
- **Multiplicidad:** `Quantity` > 1 apila travesaños **hacia arriba**, un troquel cada uno. `DoubleDiagonal` son dos diagonales
  paralelas separadas **en vertical** (`BracingDiagonalGeometry`). Ninguna de las dos es una colocación en caras opuestas.
- **Cara:** `MountingFace` (`Front`, `Back`, `Both`) existe en horizontal y panel, se persiste y se compara. Solo el BOM la usa, y solo
  para diagonales (`GetPhysicalFaces`). El dibujo la ignora. El editor de la ventana no la escribe, por nota del Owner en I-64 («la
  celosía siempre va al centro»); el clásico sí.
- **Refuerzo:** segundo poste acoplado en `FIN_POSTE`, con su propio largo; en su zona la celosía se ancla al troquel del refuerzo.
- **Planta:** `PlantaHeaderLayoutBuilder`: dos postes espejeados, placas y la celosía colapsada en un miembro. Aplica `PERALTE` al
  poste, a la placa (`StandardPeralte`) y a la celosía (peralte del poste − 1 in).
- **Vistas del kind `cabecera`:** lateral y planta (`RackViewCodec.DecodeCabecera`).
- **Conexión ausente:** `CatalogLookup.Local` devuelve (0, 0) cuando no hay fila. El origen es hoy el fallback silencioso.

## 3. DC-02 — Dueños

| Regla o valor | Dueño | Gobierno |
|---|---|---|
| Reparto de `secciones.csv` por rol | `SeccionRoles.Classify` + `JsonRackCatalogProvider` | ADR-0008, ADR-0020 §4 |
| Piezas que cuentan como pieza de catálogo | `CatalogValidator.BuildPieceIdSet` | I-19 |
| Parámetros dinámicos esperados por bloque | `CatalogBlockParameters` | I-19 |
| Elevaciones estándar y remate | `RackFrameConfigurationFactory` (`PostTopRemate`) | sin ADR propio |
| Geometría dibujada de la cabecera | `LateralHeaderLayoutBuilder`, `PlantaHeaderLayoutBuilder` | sin ADR propio |
| Miembros y largos del BOM | `BracingPanelMemberBuilder` → `BomBuilder` | sin ADR propio |
| Dirección «Auto» | `BracingPanel.ResolveDiagonalDirection` | sin ADR propio |
| Edición en la ventana | `CabeceraDraftEditor` (Application) | ADR-0047, ADR-0052 |
| Igualdad authored de cabecera | `AuthoredTypedValues`, `AuthoredCanonical` | AUTH-13 (FOUNDATIONS) |

Sin una segunda autoridad para el mismo dato, con una excepción que ya existe (§11, EXP-08).

## 4. DC-03 — Persistencia

- DTO `RackFrameProjectDocument`, `SchemaVersion` «1.0». Campos nuevos = anulables con fallback en `ToConfiguration`. `Members` y
  excepciones no se persisten: se regeneran con `RefreshPhysicalModel` al cargar.
- La cabecera suelta viaja como `RackProject.Header` dentro del sobre `RackEmbedDocument` (`Kind` = `cabecera`).
- `SchemaGuard` rechaza un MAJOR mayor que el de la compilación. Una compilación anterior ignora los campos que no conoce.
- `RackFrameProjectStore` serializa con enums como texto y escribe los nulos; no hay `WhenWritingNull`.
- Catálogos: `CsvCatalogReader` mapea columna → propiedad por nombre y tolera filas más cortas que el encabezado.

## 5. DC-04 — Camino entrada → estado → persistencia → dibujo

`CabeceraEditorViewModel` (UI) → `CabeceraDraftEditor` (borrador normalizado) → `RackFrameProjectStore` / `RackProjectStore`
(JSON) → sobre `RackEmbedDocument` en el bloque → `LateralHeaderDrawService` y `PlantaHeaderDrawService` (Plugin), que consumen
`LateralHeaderLayoutBuilder` y `PlantaHeaderLayoutBuilder`. BOM: `CabeceraKindHandler.BuildBom` → `RackProjectStore.Deserialize`
→ `BomBuilder.Build`. Duplicación: `CabeceraKindHandler.RestampDesign` (ida y vuelta del JSON).

## 6. DC-05 — Consumidores

- `RackFrameConfiguration` lo consumen también Selectivo (`SelectiveLateralBuilder`, `SelectivePlantaBuilder`, `SelectiveBomBuilder`,
  `SelectiveCabeceraAuthority`), Dinámico (`DynamicSystemLateralBuilder`, `DynamicSystemPlantaBuilder`, `DynamicRackSystemBuilder`,
  `SystemBomBuilder`), Push Back (por Dinámico) y `SystemRegistry.Default`.
- `catalog.PostProfiles` y `catalog.TrussProfiles` alimentan, sin filtro por tipo, los selectores de Selectivo, Dinámico, Push Back y
  cabecera, en la ventana y en el clásico (evidencia §4). `catalog.BasePlates`, los de placa.
- El DTO lo leen además `AuthoredTypedValues` y `AuthoredCanonical` (comparador AUTH-13) y `RackDesignValidation`.
- El editor de la ventana tiene dos contextos: `CabeceraDraftContext.Standalone` y el embebido de Selectivo
  (`SelectiveDraftEditor.Cabecera`).
- `RACKEDITAR` sobre una cabecera abre el configurador clásico (`RackCabeceraCommands.EditCabecera`).
- **Hueco:** falta enumerar las entradas por las que un sistema recibe una cabecera copiada (I-53). Se cierra en el primer gate.

## 7. DC-06 — Pruebas que protegen y huecos

Protegen lo actual: `RackFrameConfigurationFactoryTests`, `LateralHeaderLayoutBuilderTests`, `PlantaHeaderLayoutBuilderTests`,
`BracingPanelMemberBuilderTests`, `BomBuilderTests`, `FrameModelValidatorTests`, `RackFrameProjectStoreTests`,
`RackProjectStoreTests`, `RackFrameConfigurationDeepCopyTests`, `CatalogValidatorTests`, `ShippedCatalogIntegrityTests`,
`CatalogManifestGuardTests`, `CatalogBlockParametersTests`, `JsonRackCatalogProviderTests`, `CsvCatalogReaderTests`,
`CatalogBackedStandardServiceTests`; en UI, `CabeceraEditorTests`, `CabeceraEditorReviewTests`, `RackCadCabeceraWindowTests`,
`RackCadNewCabeceraTests`.

Huecos: no hay prueba que compare el largo dibujado con el largo del BOM de la cabecera formada; no hay prueba de que una conexión
ausente falle en vez de caer al origen.

## 8. DC-07 — Archivos calientes e intersecciones

- `assets/catalogs/` (WORKFLOW §7): I-72 escribe en `secciones.csv`, `base-plates.csv`, `blocks.csv`, `connection-points.csv`,
  `connection-layout.csv`, `header-templates.json` y un CSV nuevo. I-69 añade filas al final de `blocks.csv` y
  `connection-layout.csv`: conflicto textual previsible para quien integre segundo.
- **Largueros** (`architecture/workspace-persistente-rackcad-t6-lg`): toca `RackCadWindowViewModel*.cs`, `RackCadWindowView.xaml`,
  `RackCadLibraryViewModel.cs`, `RackCadRackDoorPort*.cs` y `RackDesignValidation.cs`. I-72 no prevé escribir en ninguno; si lo
  necesitara, es STOP.
- I-72 no toca los tres editores grandes, `RackFrameConfiguratorViewModel.cs` ni `SelectivePalletDesign.cs`.
- `origin/main` no avanzó desde el reclamo. Ninguna otra rama activa toca los archivos previstos (§14).

## 9. DC-08 — Fundaciones

| Fundación (FOUNDATIONS) | Uso | Comprobación |
|---|---|---|
| Rack Identity, View Identity | Consume | el kind `cabecera` no cambia |
| RACKDUPLICAR / Restamp Identity | Consume | `RestampDesign` es ida y vuelta del JSON: los campos nuevos viajan si están en el DTO |
| Unknown-field Preservation | Consume | el sobre preserva lo desconocido; el DTO interno de la cabecera no es recursivo |
| Shared View Foundation, AUTH-13 | **Extiende** | el comparador de cabecera debe ver los campos nuevos |
| Shared View Foundation, AUTH-08 / AUTH-12 | Consume | los requisitos de bloque salen de `HeaderBlockInstance` |
| Catálogo de piezas (ADR-0008) | **Extiende** | clasificador de construcción y colección nueva |

## 10. DC-09 — Materialidad y arquetipo

| ID | Estado | Evidencia |
|---|---|---|
| M-01 | no activado | no cambia el dueño de ninguna regla existente; la geometría estructural es una regla nueva con un solo dueño |
| M-02 | **activado** | campos nuevos en `RackFrameProjectDocument`; columna nueva en dos CSV; CSV nuevo |
| M-03 | no activado, a proteger | la formada y los documentos existentes no deben cambiar: es invariante, con prueba |
| M-04 | **activado** | la cabecera estructural bloquea su salida si falta una conexión; `RACKEDITAR` la rechaza en el clásico |
| M-05 | **activado** | `RackFrameConfiguration` y su DTO los consumen otros sistemas y AUTH-13 |
| M-06 | **activado** | puntos de extensión nuevos: clasificador de construcción, colección de placas de celosía, categoría de BOM |
| M-07 | no activado | no hay framework, registro ni mecanismo genérico transversal |
| M-08 | **activado** (corregido tras la ronda 1 del Architect, AR-02) | ADR-0020 §4 fija `secciones.csv` «sin cambio funcional»; I-72 le añade una familia y una columna que cambia su reparto |

**Arquetipo propuesto: FOUNDATION EVOLUTION.** No es NEW ARCHITECTURE: no crea una autoridad ni una persistencia transversal;
amplía el catálogo, el DTO y el editor que ya existen. M-08 es un disparador de FOUNDATION EVOLUTION.

## 11. Expansiones

| ID | Resultado |
|---|---|
| EXP-01 | **Clase A, resuelta por decisión** (el Ejecutor la propuso como B; el Architect no la confirmó, AR-02, y «duda entre A y B cuenta como A»). ADR-0020 §4 llama a `secciones.csv` catálogo legado «sin cambio funcional» para «los miembros actuales». I-72 lo consume y lo extiende: una familia nueva de miembros con bloque, una columna que cambia el reparto y listas nuevas en `RackCatalog`. La resuelven el Owner (decisiones §3.1: piezas con bloque del catálogo legado) y el Coordinador (D-02 y D-08). El ADR nuevo de I-72 debe delimitar expresamente ADR-0020 §4. El `rol` no cambia: sigue siendo POSTE o CELOSIA |
| EXP-02 | negativo: cada regla nueva tiene un dueño propuesto |
| EXP-03 | negativo: persistencia localizada (§4) |
| EXP-04 | negativo: consumidores a un salto, enumerados (§6), con un hueco declarado |
| EXP-05 | negativo: cada invariante de la Proposal tiene modo de prueba |
| EXP-06 | **positivo, cerrado en la Proposal:** hoy una conexión ausente cae al origen sin aviso |
| EXP-07 | negativo: ninguna rama activa toca la misma autoridad; Largueros toca la ventana, no la cabecera |
| EXP-08 | **positivo:** en la cabecera formada el BOM no usa el largo dibujado. `BracingPanelMemberBuilder` calcula con el fondo nominal (travesaño = fondo) y el dibujo estira entre troqueles (fondo − 2 × 2.3438 in). Con fondo 42 in: BOM 42, dibujo 37.31, corte del bloque 38.81. Además el BOM multiplica diagonales por cara y el dibujo no. I-72 no lo corrige en la formada y **no lo hereda**: es hallazgo fuera de alcance |
| EXP-09 | negativo: ningún M queda UNKNOWN |

## 12. Bloques aportados (medición)

| Bloque | Extensión (in) | Origen | Parámetros y puntos |
|---|---|---|---|
| `PLACA_CELOSIA_M_LATERAL` | 0…5 × 0…5 | esquina inferior, lado del poste | puntos `TROQUEL_CELOSIA_1` (4.5, 0.5) y `TROQUEL_CELOSIA_2` (4.5, 4.5); barrenos de 7/16 |
| `PLACA_CELOSIA_M_PLANTA` | 0…5 × ±0.0938 | centrada en su espesor (3/16) | punto `TROQUEL_CELOSIA` (4.5, 0) |
| `PLACA_CELOSIA_M_FRONTAL` | ±0.0938 × 0…5 | — | ninguno |
| `CELOSIA_ANGULO_…_LATERAL` | −0.75…6.75 × 1.5 de alto | primer barreno | `LONGITUD` de **barreno a barreno** (0 → 6); el cuerpo sobresale 0.75 de cada barreno |
| `CELOSIA_ANGULO_…_PLANTA` | −0.75…7.75 × 0…1.5 | primer barreno, sobre la cara de apoyo | `LONGITUD` de barreno a barreno; mismo sobrante de 0.75 |
| `POSTE_CPS_3_…_LATERAL` | 0…1.41 × largo | cara exterior del alma, base | `LONGITUD` con arreglo de troqueles cada 4 in desde 0.875; puntos `TROQUEL` (0, 0.875), `FIN_ALMA` (0.184, 0), `FIN_PATIN` (1.41, 0) |
| `POSTE_CPS_3_…_PLANTA` | 0…1.41 × ±1.5 | cara exterior del alma, centro | punto `TROQUEL` (0, 0.75); **no tiene `PERALTE`** |
| `PLACA_BASE_…SOLDADA…_LATERAL` | −0.25…5.877 × −0.375…0 | cara superior | `LONGITUD` (6.1272 por defecto) |
| `PLACA_BASE_…SOLDADA…_PLANTA` | −0.25…5.75 × ±2 | — | `LONGITUD` (6) y `PERALTE` (4); dos barrenos de ancla en x = 5 |
| `POSTE_CPS_4_…` | — | — | **no existe en la biblioteca** |
| `TRAVESANO_…_LATERAL` (formada, referencia) | 0…8 × 1.125 | — | `LONGITUD` de barreno a barreno (0.75 → 7.25); sobrante de 0.75 |

Lo que sale de ahí:

- **Largo del ángulo.** `LONGITUD` es la distancia entre barrenos. El largo de corte es esa distancia **más 0.75 in por extremo**,
  igual que el travesaño de la formada. El origen en un barreno no da el largo de corte: lo da el sobrante medido.
- **Placa M.** Mide 5 in de alto y su origen es el borde inferior. Va centrada en planta: sus dos caras son ± 3/32 in.
- **Observaciones para el Owner, sin decisión:** la planta del poste dibuja un alma de 0.170 in y `FIN_ALMA` es 0.184; el ángulo se
  dibuja con espesor de 1/8 en frontal y planta y de 3/16 en lateral; la placa base mide 6.1272 en lateral y 6 en planta.
- **Datos que faltan en los CSV:** `FIN_ALMA` no tiene fila en PLANTA; la placa M no tiene fila de catálogo; el ángulo no tiene el
  sobrante de extremo.

## 13. Resolución técnica de D-01…D-08

| | Resolución |
|---|---|
| D-01 | No existe una colección apropiada: `base-plates.csv` alimenta los selectores de placa base. Se propone `lattice-plates.csv` → `RackCatalog.LatticePlates`, cargada con el mismo `ReadArray`, incluida en `BuildPieceIdSet` y con categoría propia en el BOM. Es el precedente de `mensulas.csv`, `flow-bed-profiles.csv` y `seguridad.csv` |
| D-02 | Columna explícita `construccion` en `secciones.csv` y `base-plates.csv` (vacía = formada). Un solo clasificador; el proveedor reparte las filas estructurales a listas propias. `PostProfiles`, `TrussProfiles` y `BasePlates` quedan como hoy, así que ningún selector existente cambia y el clásico no se toca. Sin prefijos de nombre. La alternativa de un `rol` nuevo se descarta: el `rol` de estas filas sí es POSTE o CELOSIA |
| D-03 | Preservado aparte (evidencia §5). El commit de datos de I-72 lleva `secciones.csv` con la fila del poste omega como en `main` |
| D-04 | La regla de la formada se reutiliza en forma, no en número: ver §14, pregunta 1. No se sustituye 4 por 5 |
| D-05 | «Lado» = `MountingFace`, que ya existe y se persiste. `Cantidad 2` y `Diagonal doble` **no** se reutilizan: apilan en vertical por troqueles. En estructural, cantidad 1 y arreglo sin celosía o diagonal simple; la multiplicidad es `Ambos` lados |
| D-06 | Regla propia de la estructural: panel 1 sale del troquel 2 de la placa del poste derecho y llega al troquel 1 de la placa izquierda de arriba; alterna. `ResolveDiagonalDirection` de la formada no cambia |
| D-07 | Evidencia §4 y Proposal §8. Con D-02 y D-01, `ShippedCatalogIntegrityTests` conserva sus invariantes sin tocar: 1 error y 2 advertencias, 1 poste y 1 celosía formados. Solo cambia el conteo de filas de `secciones.csv`, que depende de los datos. `CatalogBackedStandardServiceTests` no cambia, por D-03 |
| D-08 | El contrato ya no declara I-36A (`76e67bd7`). La fila de ROADMAP se corrige en el cierre, único momento permitido (WORKFLOW §2) |

## 14. Pendiente del Owner

> Las tres preguntas quedaron respondidas el 2026-11-29: [decisiones](../automation/decisions/I-72.md) §5, §6 y §7. Su diseño
> está en la [Proposal V3](I-72-proposal-v3.md) §3.6, §3.3 y §3.5.

1. **Cierre de arriba (D-04), la única pregunta geométrica indispensable.** Los 8 in y los 44 in ¿se miden al borde inferior de la
   placa M, que es su origen? Y en el tope: ¿cuánto debe quedar entre ese borde inferior de la última placa y el extremo del poste?
   Con los 4 in de las formadas la placa, de 5 in, sobresale 1 in. La misma respuesta debe decir qué pasa cuando el sobrante sobre la
   última placa a 44 in es menor que 5 in, porque dos placas se encimarían.
2. **Largo de corte del ángulo.** Confirmar el sobrante de 0.75 in por extremo medido en el bloque, para guardarlo como dato de
   catálogo.
3. **Poste reforzado.** Confirmar la caja: segundo canal espejeado, acoplado en `FIN_PATIN`, con la placa M en su cara plana (a
   2 × 1.41 in de la cara exterior del poste), y si el refuerzo es de altura completa o parcial. Sin esa confirmación el refuerzo
   queda como configuración no soportada.

Datos, no decisiones: fila PLANTA de `FIN_ALMA`; fila de catálogo de la placa M (5 × 5 × 3/16); el poste de 4 in se publica cuando
exista su bloque.

## 15. Adenda tras la ronda 1 del Architect (2026-11-29)

Cierra el hueco declarado en §6 y corrige §4. MEASURED sobre la base `a0e12832`.

### 15.1 Persistencia: cómo viaja una cabecera suelta

- Se guarda como envoltorio `RackProjectDocument` (`CurrentSchemaVersion` «2.0»), con `Kind` = `Selective` y la cabecera en la
  ranura `Header` (`RackProjectStore.Serialize`, camino de cabecera desnuda).
- Al leer, `RackProjectStore.Deserialize` valida la versión **del envoltorio**, no la de `Header`. `BuildSelectiveHeader` hace
  `document.Header?.ToConfiguration()`; con `Header` nulo el proyecto no es utilizable (`RackDesignValidation.IsUsableHeader`) y se
  rechaza.
- `RACKEDITAR` (`RackCabeceraCommands.EditCabecera`) captura el fallo de lectura y escribe el motivo; con `Header` nulo dice
  «datos de cabecera inválidos». No abre la ventana.
- El lector crudo de AUTH-13 (`AuthoredRawReader`) es de vocabulario cerrado: un miembro desconocido del DTO de cabecera, aunque sea
  nulo, lanza «unknown member». Por eso un campo nuevo no puede escribirse como nulo en una cabecera formada.
- `RackFrameProjectDocument` se anida además en los documentos de Selectivo (`PostCabeceras` y sus fondos) y de Dinámico (cabecera
  del sistema y de cada módulo), y lo usan `DynamicRackSystemResolver` para copiar y `RackAuthoredComparator.FourKinds`.

### 15.2 Entradas por las que un sistema recibe una cabecera

| Entrada | Símbolo |
|---|---|
| Carga de documento con cabeceras anidadas | `SelectivePalletDesignDocument` (dos puntos de `ToConfiguration`), `DynamicRackSystemDocument` (tres); Push Back, por la estructura de Dinámico |
| Carga de cabecera desnuda o de envoltorio | `RackProjectStore.DeserializeLegacyHeader`, `SystemRegistry.Default.BuildSelectiveHeader`, `RackFrameProjectStore.Deserialize` |
| Edición embebida en la ventana | `SelectiveDraftEditor.Cabecera` → `CabeceraDraftEditor` con contexto embebido |
| «Personalizar» en los editores clásicos | las tres ventanas clásicas → `RackFrameConfiguratorWindow` |
| Biblioteca → configurador clásico | `UI/Editor/EditorModules.cs` (`MatchesLibrary`: cualquier proyecto con `Header`), `RackCadClassicFlows`, `RackCadLibraryFlows`, `RackMainMenuWindow` |
| Copia por lotes (I-53) | `HeaderConfigurationSnapshot.TryCapture`, con dos llamadores: `SelectiveHeaderBatchPlanner` y `DynamicHeaderBatch`; su origen es siempre una cabecera del propio sistema |
| Plantillas | `RackFrameTemplateProvider.Load()` y `RackFrameTemplateCatalog.All`: clásico (`RackFrameConfiguratorViewModel`), contexto embebido (`SelectiveEditorViewModel.Cabecera`), `CabeceraDraftEditor` y plantillas de usuario (`UserTemplateStore`) |
| Constructores compartidos | `LateralHeaderLayoutBuilder` y `PlantaHeaderLayoutBuilder` (Selectivo, Dinámico, `RackViewBatchProducts`, servicios de dibujo), `BracingPanelMemberBuilder.RefreshPhysicalModel` (12 llamadores en `src`, sin catálogo), `BomBuilder.Build` y `Components` |

### 15.3 Consumidores por id o por rol, y su regla

| Consumidor | Hoy | Regla para I-72 |
|---|---|---|
| `CatalogValidator.BuildPieceIdSet` | ocho listas | añade las tres listas estructurales y `LatticePlates` |
| `CatalogBlockParameters.Classify` | papel por lista legada | papeles propios: poste estructural, `LONGITUD` solo en lateral; celosía estructural, `LONGITUD`; placa M y placa base estructural, ninguno |
| `CatalogManifestGuardTests` | constructores listados | añade el constructor estructural |
| `BomBuilder.ResolveDescription`, `RackCatalogExtensions.DescribeId` | listas legadas | el BOM estructural resuelve descripciones en las listas estructurales |
| `FrameModelValidator` | listas legadas y aviso de troquel de inicio | no se aplica a una estructural; sus avisos salen del resolvedor |
| `HeaderBlockRole` y `LibraryPieceRequirementsV2` (AUTH-12) | sin papel para una placa de celosía | papel nuevo; AUTH-12 pasa de «consume» a «extiende» |
| `BracingPanel.ResolveDiagonalDirection` | lo usan el dibujo y el alzado del editor | no cambia; la estructural tiene su regla propia en Domain |
| `RackLogicalNameAllocator.IsUnassigned` | trata el nombre de una plantilla incorporada como «sin nombre» | una estructural nueva debe recibir «Cabecera N» igual |
| `CabeceraDraftEditor.Normalize` y `HeightOf` | alto = horizontal superior + 4 in | en estructural el alto no se deriva |
| `CabeceraDraftEditor.MinimumClear` | 4 in | en estructural, el alto de la placa |
| `RackMetricDesignReader.IsReadable` (población del proyecto, I-63) | para `cabecera`: `Deserialize(...)?.Header != null` | usa la entrada de cabecera suelta: una estructural es legible, igual que para el handler del BOM (ronda 2, AR-14) |
| Comparadores AUTH-13 (`RackAuthoredComparator.FourKinds`) | crudo y canónico dentro de la captura; la materialización, fuera | el puerto de cabecera acepta la estructural; una anidada estructural se rechaza en crudo o canónico (ronda 2, AR-15) |
| Proyección (`RackProjectionKindSessions`) | tercera ruta de dibujo, sin bloqueo de salida para `cabecera` | resuelve antes de dibujar, como las otras dos |
| Preflight de fuentes internas de `cabecera` (`RackProjectStore`) | lectura por defecto, con fallback benigno | usa la lectura que acepta una estructural |
| `RackOutputVerdict` (puerta de salida, I-63 D-27) | única composición de la puerta; solo Push Back lee el diseño, los demás kinds dan `Allow` | recibe la rama de `cabecera`; el handler delega en ella (ronda 3, AR-19) |
| `SelectiveAuthoredAuthority` (puerto AUTH-13 de Selectivo) | sin etapa cruda ni canónica; no convierte las cabeceras anidadas | la lectura del almacén de Selectivo rechaza una anidada estructural (ronda 3, AR-20) |

### 15.4 Hallazgo adicional

El proveedor no entrega filas crudas de `base-plates.csv`, así que hoy el validador no puede informar una fila que el proveedor no
cargó. `secciones.csv` sí tiene ese canal (`LoadSeccionRows`).

