# I-81 — Evidencia

Unidad `I-81`, workflow V2. Rama `feature/i81-rackrenombrar`, base `9154ecff3162f4a7fa790e616cad5b4441e7e196`.

## 1. Reclamo

Commit de reclamo `d13af281c614a3ff25815a6d2b8faea1fe4db6f2`, Claim-Id `7ba58a90-da18-45d4-91a7-5ec87b461017`, primer push aceptado sin force el
2026-12-19. Clasificación: T4 de [WORKFLOW](../../WORKFLOW.md) §11.3, posterior a la vigencia y con base que la contiene. Antes del reclamo ninguna
rama remota, tag ni documento nombraba I-81, ID80 o RACKRENOMBRAR.

## 2. Discovery Core

Medido sobre `src/` de `9154ecff3`. Cada hecho es `MEASURED` (código y prueba leídos) salvo que diga otra cosa.

### DC-01. Comportamiento actual

- El nombre de un rack se cambia de uno en uno, en su editor. «Actualizar» reescribe todas sus vistas y al final llama a
  `RackBlockRenamer.SyncName` con el nombre de bloque de cada vista.
- No hay ninguna orden que cambie varios nombres. `RACKDUPLICAR` nombra copias y `RackNewRackName` nombra racks nuevos (I-60).
- `SyncName` no hace nada si el nombre destino está en blanco, es igual sin mirar mayúsculas o lo tiene otro bloque. Toma su propio bloqueo y su
  propia transacción, y se traga los errores: no sirve como parte de una escritura atómica.
- Pruebas: `I60RackNameWiringGuardTests`, `RackLogicalNameAllocatorTests`, `SharedViewFoundation*`, `RackDuplicationPlanTests`.

### DC-02. Dueños

| Regla o valor | Dueño | Fuente |
|---|---|---|
| Nombre lógico | `RackEmbedDocument.Name` | I-60 Freeze §3 |
| Identidad del rack | `RackEmbedDocument.Id`, sin mirar mayúsculas | ADR-0009, FOUNDATIONS «Rack Identity» |
| Nombre de un rack nuevo | `RackLogicalNameAllocator` | I-60 |
| Composición del sobre | `RackEmbedComposer.Compose` | I-11, ADR-0039 |
| Nombre de bloque por vista | `RackViewBaseName.Linked*` y `CantileverViewLabel`; limpieza en `BlockNaming.SanitizeBlockName` | I-57 |
| Texto dibujado del nombre | `RackViewBaseName.DrawnSelectiveFrontal` y `RenamedDrawnName` | I-78 |
| Vista de un sobre | `RackViewCodec.Decode` | I-57 |
| Diseño con los valores de las variables | `SelectiveEffectiveDesignResolver` y `*EffectiveDesign` | I-74, ADR-0064 |
| Fondos de un Selectivo | `DepthCount` del diseño efectivo, entre 1 y 4; puede estar gobernado por una variable | I-74-L08 |
| Borradores sin escribir | los editores de la ventana RackCad, por sesión y RackId | I-64 |

### DC-03. Dónde vive el nombre

| Copia | Sistemas | Al renombrar |
|---|---|---|
| `Name` del sobre, en el Xrecord de **cada** definición | los seis | `RackEmbedComposer.Compose` |
| `Name` en la raíz del diseño | Selectivo | copia interna |
| `Header.Name` o `StructuralHeader.Name`; en un diseño antiguo sin envoltura, `Name` en la raíz | Cabecera | copia interna |
| `Cantilever.Line.Name` | Cantilever | copia interna |
| ninguna copia interna | Dinámico, Push Back, Cama | — |
| `DBText` dentro de la definición, si «Colocar nombre de rack» está activo | Selectivo, Dinámico, Push Back | etiqueta |
| nombre de la definición de bloque | los seis | según la política de «Actualizar» |

Los datos desconocidos anidados no sobreviven a una lectura y escritura tipada (`JsonExtensionData` no es recursiva, I-11). Por eso el nombre interno
se cambia sobre el texto JSON, sin volver a escribir el resto.

La etiqueta del nombre se dibuja siempre con 1.5 veces la altura de los números de frentes y niveles y de las letras A y B de Push Back. Un rack
llamado «1» con los frentes numerados tiene dos textos «1» en la misma vista: hay que distinguirlos.

### DC-04. Camino

Selección → referencias y definiciones → sobre → diseño efectivo (con el registro de variables) → plan → sobre nuevo, etiqueta y nombre de bloque en
una transacción → refresco de las referencias. La escritura de un Xrecord no necesita regenerar; la de una etiqueta, sí. Para que `U` refresque la
pantalla, cada referencia se reasigna a su propia posición dentro de la misma transacción, como ya hace `LateralHeaderDrawer`.

### DC-05. Lectores del nombre

Lista lateral y resumen (`BrowserRackSummaries`, `RackListViewModel`), RACKLISTA y RACKBOMTOTAL (`RackListBuilder`, `IRackKindHandler.BuildBom`),
BOM a Excel, «Variables» y partidas calculadas (nombre del rack que usa una variable), RACKDUPLICAR y RACKLAYOUT (nombre de la copia), los seis
editores, y los comparadores de vistas hermanas (AUTH-13), que comparan también el nombre interno. Memorias de la ventana RackCad con nombres leídos
antes: la lista lateral recuerda la última lectura de cada dibujo; «BOM y lista de racks» y «Almacén» guardan la suya y ya dicen «Puede no estar al
día» tras una orden ajena; los editores abiertos se marcan «posiblemente desactualizado» con «Volver a leer del dibujo» (I-64). Búsqueda: el `Name`
del sobre y de los diseños, `RackName`, `SyncName`, `ListedNameOf`. Hueco: ninguno conocido.

### DC-06. Pruebas que ya protegen

`RackEmbedDocumentTests`, `CustomPropertiesEnvelopeTests`, `PersistenceReopenPreservationTests`, `DimensionViewsRestampTests`,
`SelectiveAuthored*`, `I58F*`, censos de órdenes (`CustomPropertiesCommandGuardTests`), de ventanas (`WindowCensusGuardTests`) y de la ayuda.
Huecos: ninguna prueba cubre renombrar varios racks, los intercambios de nombres de bloque ni distinguir la etiqueta de un número igual.

### DC-07. Intersecciones (2026-12-19)

| Rama | Cruce |
|---|---|
| I-74-L26 | `docs/ROADMAP.md`. Nada de código compartido |
| I-78-L05 | Añade el tipo «mezzanine». Toca `RackCommandReference`, `RackListViewModel`, `RackCadRackDoorPort`, `RackCadWindowViewModel` |
| I-79-L09 | Añade el tipo «torre de picking». Toca los mismos archivos |
| I-80 | `RackCadWindowView.xaml` y el anfitrión de la paleta; aquí no se tocan |

### DC-08. Fundaciones consumidas

«Rack Identity» y «View Identity», comprobadas contra el código. El nombre lógico (I-60), AUTH-13 (I-58) y la ventana RackCad (I-64) se usan sin
cambios. No se extiende ninguna.

### DC-09. Materialidad

| ID | Estado | Razón |
|---|---|---|
| M-01 | no activado | El nombre sigue teniendo un dueño: el sobre |
| M-02 | no activado | Ningún esquema, campo ni significado cambia |
| M-03 | no activado | Lo que cambia es una orden nueva; lo existente queda igual |
| M-04 | no activado | Ningún fallo existente cambia de forma |
| M-05 | no activado | Los contratos que usan otros sistemas no cambian |
| M-06 | no activado | El aviso de la orden a la ventana es propio de esta unidad |
| M-07 | no activado | Sin registro, marco ni mecanismo general |
| M-08 | no activado | No contradice ningún ADR ni Freeze |

Arquetipo propuesto: **EXTENSION**.

### Expansiones

| ID | Resultado |
|---|---|
| EXP-01 | Negativo. FOUNDATIONS, ADR-0009, ADR-0039 y los Freeze de I-51 e I-60 coinciden con el código en lo que se consume |
| EXP-02 | Negativo. Cada dato tiene un dueño |
| EXP-03 | Negativo. La cabecera antigua sin envoltura está localizada (`RackProjectStore.DeserializeLooseCabecera`) |
| EXP-04 | Negativo. El único consumidor lejano con memoria es la lista lateral |
| EXP-05 | **Activada**. Un solo `U`, el refresco tras `U` y la escritura real no se pueden probar fuera de AutoCAD: van al smoke técnico y a la OV |
| EXP-06 | Negativo. `SyncName` falla en silencio, y por eso no se usa |
| EXP-07 | **Activada**. Pregunta: qué hace la orden con un tipo que aún no conoce. Respuesta: lo bloquea con su motivo, y una guarda obliga a decidirlo al integrar un tipo nuevo |
| EXP-08 | **Activada**. `RackCloner` renombra un número igual al nombre del original. Es de `RACKDUPLICAR`, fuera de alcance: se registra y no se toca |
| EXP-09 | Negativo. Ningún M queda UNKNOWN |

### Relación con el Excel

El encargo pide revisar ID66, ID15 y H23. ID15 es I-51 (RACKDUPLICAR con varios orígenes), integrada: aporta la selección múltiple y la identidad por
rack. El Excel no está en el repositorio ni en este equipo: ID66 y H23 quedan **UNKNOWN**, sin dependencia inventada.
