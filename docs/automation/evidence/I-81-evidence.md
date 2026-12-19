# I-81 — Evidencia

Unidad `I-81`, workflow V2. Rama `feature/i81-rackrenombrar`, base del reclamo `9154ecff3162f4a7fa790e616cad5b4441e7e196`.

## 1. Reclamo

Commit de reclamo `d13af281c614a3ff25815a6d2b8faea1fe4db6f2`, Claim-Id `7ba58a90-da18-45d4-91a7-5ec87b461017`, primer push aceptado sin force el
2026-12-19. Clasificación: T4 de [WORKFLOW](../../WORKFLOW.md) §11.3, posterior a la vigencia y con base que la contiene. Antes del reclamo ninguna
rama remota, tag ni documento nombraba I-81, ID80 o RACKRENOMBRAR.

El 2026-12-19, antes del Freeze, `main` avanzó a `f765cdad3` (I-74-L26) y entró en la rama por fusión (`08fe24a97`), sin reescribir la historia ya
publicada: el encargo prohíbe el force-push. Único conflicto: dos filas contiguas de `docs/ROADMAP.md`; se conservan las dos.

## 2. Discovery Core

Medido sobre `src/` de `9154ecff3` y comprobado otra vez tras la fusión de `f765cdad3`: L26 no toca ninguno de los archivos citados salvo los de DC-07.
`MEASURED` es código y prueba leídos; `INFERENCE` es lo que solo AutoCAD puede demostrar y va al smoke técnico.

### DC-01. Comportamiento actual (`MEASURED`)

- El nombre de un rack se cambia de uno en uno, en su editor. «Actualizar» reescribe todas sus vistas y al final llama a
  `RackBlockRenamer.SyncName` con el nombre de bloque de cada vista.
- No hay ninguna orden que cambie varios nombres. `RACKDUPLICAR` nombra copias y `RackNewRackName` nombra racks nuevos (I-60).
- `SyncName` no hace nada si el nombre destino está en blanco, es igual sin mirar mayúsculas o lo tiene otro bloque. Toma su propio bloqueo y su
  propia transacción, y se traga los errores: no sirve como parte de una escritura atómica.
- Pruebas: `I60RackNameWiringGuardTests`, `I60RackLogicalNameTests`, `SharedViewFoundation*`, `RackDuplicationPlanTests`.

### DC-02. Dueños (`MEASURED`)

| Regla o valor | Dueño | Fuente |
|---|---|---|
| Nombre lógico | `RackEmbedDocument.Name` | I-60 Freeze §3 |
| Identidad del rack | `RackEmbedDocument.Id`, sin mirar mayúsculas | ADR-0009, FOUNDATIONS «Rack Identity» |
| Nombre de un rack nuevo | `RackLogicalNameAllocator` | I-60 |
| Composición y versión del sobre | `RackEmbedComposer.Compose`, `SchemaVersionPolicy.ResolveWriteVersion` | I-11, ADR-0039 |
| Nombre de bloque por vista | `RackViewBaseName.Linked*` y `CantileverViewLabel`; limpieza en `BlockNaming.SanitizeBlockName` | I-57 |
| Texto dibujado del nombre | `RackViewBaseName.DrawnSelectiveFrontal` | I-78 |
| Vista de un sobre | `RackViewCodec.Decode` | I-57 |
| Que las vistas de un rack tengan el mismo diseño | `RackSiblingDesigns` sobre los comparadores de AUTH-13 | ADR-0034 §9, I-58, I-64 |
| Registro de variables del dibujo | `ProjectVariablesRegistry.Read` | ADR-0034 |
| Diseño con los valores de las variables | `SelectiveEffectiveDesignResolver` y `*EffectiveDesign` | I-74, ADR-0064 |
| Fondos de un Selectivo | `DepthCount` del diseño efectivo, entre 1 y 4; puede estar gobernado por una variable | I-74-L08 |
| Trabajo sin escribir | **dos** orígenes: los seis editores de la ventana (`RackCadWindowViewModel.DraftStateOf`) y los borradores del editor integrado (`RackListViewModel.StateOf` sobre `IWorkspacePilotEditPort.GetField`), por sesión y RackId | I-64 |

### DC-03. Dónde vive el nombre (`MEASURED`)

| Copia | Sistemas | Al renombrar |
|---|---|---|
| `Name` del sobre, en el Xrecord de **cada** definición | los seis | `RackEmbedComposer.Compose` |
| `Name` en la raíz del diseño | Selectivo | copia interna |
| `Header.Name` o `StructuralHeader.Name`; en un diseño antiguo sin envoltura, `Name` en la raíz | Cabecera | copia interna |
| `Cantilever.Line.Name` | Cantilever | copia interna |
| ninguna copia interna | Dinámico, Push Back, Cama | — |
| `DBText` dentro de la definición, si «Colocar nombre de rack» está activo | Selectivo, Dinámico, Push Back | etiqueta |
| nombre de la definición de bloque | los seis | según la política de «Actualizar» |

- **Ausencia.** Un Selectivo sin nombre se guarda sin el miembro `Name`. Un sobre puede no tener nombre aunque su diseño lo tenga, y al revés.
- **Ambigüedad.** Los almacenes leen los miembros sin mirar mayúsculas; un JSON con `Name` y `name` se lee de una forma que no se puede anticipar.
  `AuthoredRawReader` ya rechaza los repetidos, y aquí se hace igual.
- **Datos desconocidos.** Los anidados no sobreviven a una lectura y escritura tipada (`JsonExtensionData` no es recursiva, I-11). Por eso el nombre
  interno se cambia sobre el texto JSON, sin volver a escribir el resto.
- **Versión.** `Compose` sube a la actual la versión ausente o que no se entiende y conserva una más nueva; unas propiedades nulas quedan ausentes. Es
  lo que hace cualquier escritura de hoy, y esta unidad no lo cambia.
- No hay otra copia persistida: ni en el diccionario de objetos del dibujo ni en la biblioteca.

La etiqueta del nombre se dibuja siempre recortada y con 1.5 veces la altura de los números de frentes y niveles y de las letras A y B de Push Back
(`SelectiveFrontalBuilder`, `SelectiveLateralBuilder`, `SelectivePlantaBuilder`, `DynamicViewDecorations`). Un rack llamado «1» con los frentes
numerados tiene dos textos «1» en la misma vista: hay que distinguirlos. Está centrada en su punto: cambiar su texto pide `AdjustAlignment`.

### DC-04. Camino

Lo que hay hoy (`MEASURED`):

- **Lectura.** `RackBlockFinder.ScanEnvelopes` es el único barrido. Salta las definiciones cuyo `RackBlockData.Read` da `null`, y `Read` da `null` tanto
  si no hay datos como si la entrada existe sin texto. Un renombrado que solo usara ese barrido daría por completo un rack con una vista ilegible: aquí
  hay que distinguir los dos casos.
- **Escritura.** `RackBlockData.Write` escribe dentro de la transacción de quien llama; con un texto vacío vuelve sin escribir ni avisar.
  `InDocumentTransaction.Run` siempre confirma; para poder abandonar hace falta abrir bloqueo y transacción a mano, como `CustomPropertiesExecutor`.
- **Selección.** `RACKDUPLICAR` usa `GetSelection` y el SCP del editor. Nadie captura hoy el orden de los clics.
- **Refresco.** `LateralHeaderDrawer` abre cada referencia y la asigna a su propia posición, para que `U` la repinte. Abrir una entidad de una capa
  bloqueada falla: hoy «Actualizar» falla ahí, y ADR-0042 lo comprueba antes.

Lo que hará la orden: selección → referencias y definiciones → sobre → diseño efectivo → plan → sobre, etiqueta y nombre de bloque en una transacción
→ relectura → confirmar. Por demostrar en AutoCAD (`INFERENCE`, EXP-05): el evento de selección da el orden de los clics; un solo `U`; el refresco
tras `U` y `REDO`; el intercambio de nombres de bloque dentro de una transacción.

### DC-05. Lectores y memorias del nombre (`MEASURED`)

Lectores: lista lateral y resumen, RACKLISTA y RACKBOMTOTAL (`RackListBuilder`, `IRackKindHandler.BuildBom`), BOM a Excel, «Variables» y partidas
calculadas (nombre del rack que usa una variable), RACKPROYECTAR (nombre de las vistas nuevas, `RackProjectionKindSessions`), RACKDUPLICAR y RACKLAYOUT
(nombre de la copia), los seis editores, y los comparadores de vistas hermanas (AUTH-13, `RackSiblingDesigns`, `BomAuthoredAuthority`,
`LinkedVariableRacks`), que comparan también el nombre interno.

| Memoria con nombres | Dónde | Después de renombrar |
|---|---|---|
| Lista lateral, la que se ve y la de los últimos 8 dibujos | `RackListViewModel._racks`, `_remembered` | se cambian los nombres al momento |
| Resumen por rack | `BrowserRackSummaries` | se olvida al volver el dibujo al reposo, y se vuelve a leer |
| Título del rack abierto y su historial | `BrowserTabRecord.Name`, `WorkspaceBrowserViewModel._surfaceName` | cambia con el nombre nuevo, sin leer el dibujo |
| «BOM y lista de racks», «Almacén» | su última lectura | «Puede no estar al día», con su botón, como tras cualquier orden ajena |
| «Plantillas», editores abiertos sin cambios | su última lectura | «posiblemente desactualizado», con «Volver a leer del dibujo» |
| «Variables» | su última lectura | igual que hoy tras una orden ajena |
| Editores con cambios y borradores del editor integrado | DC-02 | impiden renombrar ese rack |

Búsqueda: el `Name` del sobre y de los diseños, `RackName`, `SyncName`, `ListedNameOf`, `ApplySummary`, `_remembered`. Hueco: ninguno conocido.

### DC-06. Pruebas que ya protegen

`RackEmbedDocumentTests`, `CustomPropertiesEnvelopeTests`, `CustomPropertiesEnvelopeGuardTests` (quién puede componer y escribir un sobre),
`CallerOwnedTransactionGuardTests`, `PersistenceReopenPreservationTests`, `DimensionViewsRestampTests`, `SelectiveAuthored*`,
`SelectiveBomAuthorityTests` y `Workspace/RackSiblingDesignsTests` (vistas que difieren, también solo en el nombre), `I58F*`, censos de órdenes
(`CustomPropertiesCommandGuardTests`), de ventanas (`WindowCensusGuardTests`) y de la ayuda (`CustomPropertiesHelpCensusTests`). Huecos: ninguna prueba
cubre renombrar varios racks, los intercambios de nombres de bloque, distinguir la etiqueta de un número igual ni una entrada de datos vacía.

### DC-07. Intersecciones (2026-12-19, `git diff` desde el ancestro común)

| Rama y punta | Cruce | Qué se hace |
|---|---|---|
| I-74-L26 `df179b512` | Integrada. Cambió la compatibilidad de tipos y unidades que usa el resolvedor del Selectivo | Ya está en esta base; la orden usa el resolvedor sin repetir su regla |
| I-78-L05 `c263578aa` | Añade el tipo «mezzanine»: sobre, manejador, lista, asignador de nombres, ayuda, guardas de sobres y de órdenes; y `RackListViewModel`, `RackCadRackDoorPort`, `RackCadWindowViewModel`, `LateralHeaderDrawer` | Código nuevo en archivos nuevos y parciales; en los comunes, una línea. Al integrar, N-22 obliga a decidir dónde guarda su nombre |
| I-79-L09 `dcc13557b` | Añade el tipo «torre de picking». Lo mismo, y además `LinkedRackDesign`, `ProjectVariableScanEntry`, `RackSiblingDesigns` y el aviso de cambios a la ventana (`RackCadWindowViewModel.DrawingChange`) | Igual. La orden llama a `RackSiblingDesigns` y al aviso de cambios sin modificarlos |
| I-80 `8520763c5` | `RackCadWindowView.xaml` y el anfitrión de la paleta | No se tocan: la consulta de borradores entra por la puerta, no por la paleta |

Archivos calientes: `docs/ROADMAP.md`, `RackCommandReference.cs`, los dos censos de órdenes, `RackCadWindowViewModel.cs` (una llamada). Se repite en
READY-04.

### DC-08. Fundaciones consumidas

| Fundación | Comprobación |
|---|---|
| Rack Identity | Coincide con `RackBlockFinder` y `RackEnvelopeRestamp` |
| View Identity | Coincide con `RackViewCodec` |
| Authored vs Effective | Coincide con `SelectiveAuthoredAuthority` y `SelectiveEffectiveDesignResolver`; vistas que divergen fallan cerrado |
| Custom Properties | Coincide con `RackEmbedComposer` y ADR-0039 |
| Shared View Foundation — AUTH-13 Authored Comparators | Coincide con `RackSiblingDesigns` y sus comparadores; no se modifican |
| Expressions | **Discrepancia documental**, ver EXP-01 |

Se usan también, sin ser fundaciones: el nombre lógico (I-60) y la ventana RackCad (I-64). No se extiende ni se introduce ninguna.

### DC-09. Materialidad

| ID | Estado | Razón |
|---|---|---|
| M-01 | no activado | El nombre sigue teniendo un dueño: el sobre |
| M-02 | no activado | Ningún esquema, campo ni significado cambia. La versión la sigue decidiendo `Compose` (EXP-09) |
| M-03 | no activado | Lo que cambia es una orden nueva; lo existente queda igual |
| M-04 | no activado | Ningún fallo existente cambia de forma. Los fallos de la orden nueva son cerrados (EXP-06) |
| M-05 | no activado | Los contratos que usan otros sistemas no cambian |
| M-06 | no activado | El aviso de la orden a la ventana es propio de esta unidad |
| M-07 | no activado | Sin registro, marco ni mecanismo general |
| M-08 | no activado | Vistas que divergen bloquean, como pide ADR-0034 §9; datos ilegibles, como ADR-0039 §8; capas bloqueadas, como ADR-0042 (EXP-09) |

Arquetipo propuesto: **EXTENSION**.

### Expansiones

| ID | Resultado |
|---|---|
| EXP-01 | **Activada y cerrada.** FOUNDATIONS «Expressions» dice que `Length` es el único tipo de variable; `VariableType`, ADR-0060 y ADR-0080 admiten números y sí/no, y los fondos del Selectivo son un número. Manda el código. **Clase B**, confirmada por Coordinator y Architect en su segunda revisión: la orden no lee tipos, unidades ni fórmulas; pide el diseño a `SelectiveEffectiveDesignResolver` y usa su resultado o su motivo. La entrada no se corrige aquí: un consumidor no la edita. Va a `ideas-futuras.md` |
| EXP-02 | Negativo. Cada dato tiene un dueño; las copias internas y la etiqueta son representaciones |
| EXP-03 | Negativo. La cabecera antigua sin envoltura está localizada (`RackProjectStore.DeserializeLooseCabecera`) |
| EXP-04 | **Activada y cerrada.** Hay consumidores a más de un salto. Inventario con su comportamiento en DC-05; pruebas N-15, N-19 y N-20 |
| EXP-05 | **Activada, abierta hasta el smoke.** Un solo `U`, refresco tras `U`, orden de los clics, escritura real y fallo a mitad no se pueden probar fuera de AutoCAD. Salida: guion repetible con resultado observable en §7 |
| EXP-06 | **Activada y cerrada.** Fallos silenciosos del camino: ver la tabla siguiente |
| EXP-07 | **Activada y cerrada.** DC-07. Un tipo que la orden no conoce queda bloqueado con su motivo, y N-22 obliga a decidirlo al integrarlo |
| EXP-08 | **Activada y cerrada.** `RackCloner`, que usan `RACKDUPLICAR` y `RACKLAYOUT`, renombra cualquier texto igual al nombre del original, también un número. Está fuera de alcance: se anota en `ideas-futuras.md`. N-11 demuestra que la orden nueva no lo repite |
| EXP-09 | **Activada y cerrada.** M-02: la orden usa `Compose` tal cual, como cualquier escritura. M-04: no cambia la lectura ni los fallos de nadie. M-08: ante vistas que divergen no elige ninguna, bloquea, también cuando solo difieren en el nombre y la autoridad vigente lo toma por divergencia. Igualarlas haría que un rack que hoy queda fuera del BOM entrara en él (M-03). Se consumen las reglas; no se alteran |

| Fallo silencioso | Qué hace la orden | Prueba |
|---|---|---|
| `RackBlockData.Read` da `null` con la entrada presente | La lectura distingue «sin datos» de «ilegible», y lo ilegible bloquea | N-8 |
| `RackBlockData.Write` no escribe un texto vacío | Nunca se compone vacío, y lo escrito se relee antes de confirmar | N-21, N-26 |
| `SyncName` se traga los errores | No se usa | N-28 |
| La etiqueta no aparece, o hay varias | No se toca y se avisa | N-11 |
| Una vista de una parte que el diseño ya no tiene: «Actualizar» la borra o la salta | El rack queda en error y se pide «Actualizar» | N-8 |
| El nombre de bloque está ocupado | Se resuelve en el plan y se avisa antes de aplicar | N-12 |
| La ventana no contesta por sus borradores | El rack queda en error | N-15 |
| Una selección con objetos que no son racks | Se ignoran y se cuentan | N-8 |
| Falla el aviso a la ventana después de confirmar | Lo escrito se conserva; las páginas quedan marcadas como hoy | N-19 |

### Relación con el Excel

El encargo pide revisar ID66, ID15 y H23. ID15 es I-51 (RACKDUPLICAR con varios orígenes), integrada: aporta la selección múltiple y la identidad por
rack. El Excel no está en el repositorio ni en este equipo: ID66 y H23 quedan **UNKNOWN**, sin dependencia inventada.
