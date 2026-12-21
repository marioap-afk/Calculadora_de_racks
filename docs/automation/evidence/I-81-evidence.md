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
| EXP-05 | **Activada y cerrada.** Un solo `U`, refresco tras `U`, orden de los clics, escritura real y fallo a mitad no se pueden probar fuera de AutoCAD. Resultados: §5 y §9 |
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

## 3. Implementación: RED y GREEN

Un solo gate: la orden completa. El RED de las clases automatizables se demuestra **sobre el código terminado**: se aplica al producto el error descrito,
se compila, se corren las pruebas de I-81 y se restaura el archivo. Una mutación que no pone nada en rojo es una prueba que no prueba lo que dice: pasó tres
veces (CA-11b, CA-19a y CA-19c, todas del orden) y cada una tiene ya su prueba.

Motor y reglas del producto: 83 mutaciones sobre `b4fee90bc`, en un worktree aparte. CA-19a y CA-19c se repitieron sobre `774e88b58`, el commit que añade sus
dos pruebas. El producto (`src/`) es el mismo en los dos commits. Pruebas en rojo por mutación:

| Criterio | Mutación → pruebas en rojo |
|---|---|
| N-1, N-2, N-3 | Recortar 5, sin desbordamiento 4; base 26 con cero 17; recortar espacios 11 |
| N-4 | Contar el literal 2; solo extremos 4 |
| N-5 | Comparar por parejas 1; seguir la enumeración 1; sin tolerancia en el sitio 4; redondeos del salto 1, 1, 2, 5 y 11; recortar coordenadas 3 |
| N-6, N-7 | Orden de la selección final 5; agrupar por nombre 143; solo lo elegido 30 |
| N-8 | Saltar el rack con error 33; leer vacío como «sin datos» 10; las otras cuatro 2, 2, 6 y 2 |
| N-10, N-11 | Reescribir con el almacén 5; elegir solo por el texto 5; cambiar la primera 2; la tercera 2 |
| N-12, N-13 | Estado inicial 7; desempate al azar 4; las otras dos 7 y 4; tratarlo como error 3; mirar solo los de fuera 1 |
| N-14 | Aplicar sin comparar 27; comparar solo las filas 6; las otras dos 2 y 1 |
| N-15, N-17, N-18 | Preguntar solo al abrir 3; escribir igual 4; dos transacciones, no refrescar y demás 1, 3, 1 y 1 |
| N-20, N-21 | Dejar la copia interna 13; perder un campo 5, alterar la sección 6, dejar una hermana 14 |
| N-22, N-23, N-26, N-28 | Tipo sin decidir 16; leer por fila 1; confirmar sin releer 2; `SyncName` 1 y motor que conoce la ventana 1 |
| Hallazgos de la conformidad | CA-01 a CA-16, CC-02, CC-14, CC-19, CC-22 y A-2: todas con alguna prueba en rojo |

Las de la ventana (N-9, N-14, N-15, N-16, N-19, N-24, N-25 y los hallazgos de la conformidad) se registran con la evidencia del Candidato, en §9. N-27 es
físico: solo lo demuestra AutoCAD.

El otro RED de N-5, usar el punto de inserción, tampoco lo ven las pruebas Core: reciben el centro ya calculado. Lo calcula el adaptador
(`RackRenameDrawing.cs`, líneas 84 a 87) y lo demuestra AutoCAD con un caso donde los dos criterios dan órdenes distintos: un rack reflejado se inserta en 0 y ocupa
de −301 a 0, y una cabecera estrecha se inserta en −100. Por el punto de inserción iría primero la cabecera; la orden pone primero el rack reflejado.

GREEN focal sobre el mismo código: Core 425 correctas de 425 (`RackCad.Tests.I81*` y la guarda de cierre de sincronía), ventanas 55 de 55, build Debug del
Plugin con 0 avisos y 0 errores.

## 4. Archivos que no se tocan (CC-10, N-28)

`git diff --name-only f765cdad3..HEAD -- <lista>` no devuelve nada para: `RackLogicalNameAllocator`, `RackNewRackName`, `RackDuplicationPlan`, `RackCloner`,
`RackEnvelopeRestamp`, `RackBlockRenamer` (`SyncName`), `RackDuplicarCommands`, los tres `RackLayoutCommands*`, `Application/Layout`, las dos ventanas del
almacén, todo `RackCad.Domain`, los editores clásicos y los nuevos de `RackCad.UI` y las demás órdenes `Rack*Commands.cs` (128 archivos además de los nombrados).

Comprobación de que la orden detecta un cambio: añadiendo `RackBlockFinder.cs`, que sí cambia, lo devuelve.

De lo que ya existía cambian solo lecturas compartidas (`RackBlockData`, `RackBlockFinder`), el aviso a la ventana RackCad (lista, resumen y título), el
índice de órdenes y la ayuda. Ningún esquema, campo ni registro.

## 5. Prueba exploratoria en AutoCAD 2025

Antes del Candidato, con una instancia y dibujos propios, dos pasadas: una con el DLL de `8855d70db` y otra con el de `2e94fe42b`. Un ayudante de pruebas
fuera del repositorio maneja la ventana real y vuelca el dibujo entero antes y después (hasta 24 000 filas: definiciones, entidades, referencias, sobres y
registros), y los volcados se comparan.

| Clase A | Resultado |
|---|---|
| N-5, N-6 | Las cuatro direcciones, con un rack girado, otro reflejado y el SCP a 90°; clics, ventana en medio, `U` dentro de la selección, quitar y volver a elegir: el orden esperado |
| N-7, N-27 | Elegir una vista renombra todas. Entre volcados solo cambian el nombre y el diseño del sobre, la etiqueta y el nombre del bloque |
| N-11, N-12 | Rack «1» con frentes numerados; intercambio de `SEL A` y `SEL B`; bloque ajeno; solo mayúsculas; espacio delante; rack dentro de otro bloque |
| N-14 a N-16 | Bloque, posición, borrado y cambio de referencia con la tabla abierta: no escribe y enseña la tabla nueva. Borrador en la ventana: motivo y «Aplicar» apagado. 49 fallos inducidos, uno por cada escritura: dibujo idéntico |
| N-17, N-25 | Cancelar y «nada que cambiar»: volcados iguales |
| N-18 | Un `U` deja el volcado idéntico y `REDO` lo repite; la etiqueta se repinta sola en los tres pasos (captura de pantalla real) |
| N-19 | La lista y el título del rack abierto cambian al aplicar |
| N-20 | BOM de antes y después: solo cambian líneas de nombre. Guardar, cerrar, reabrir y «Actualizar» con `RACKEDITAR` conservan el nombre |

**Límite visto, dentro del Freeze §2.9.** Tras un `U` escrito a mano la lista de la ventana sigue enseñando el nombre deshecho hasta pulsar «Volver a leer
la lista», igual que con cualquier otra orden. Se dice en la guía.

## 6. Conformidad independiente

Trece rondas, dos revisores de Codex (Architect y Coordinator) en sesiones separadas y solo lectura. Hallazgos, correcciones y las tres enmiendas, en
[decisiones](../decisions/I-81.md) §8 a §23. La décima, sobre `b4fee90bc`: **CONFORME** los dos con el producto. La undécima y la duodécima piden corregir
documentos. La decimotercera, sobre el Candidato `68c665dd3`: **CONFORMING** los dos, cero hallazgos.

## 7. Intersecciones antes del Candidato (READY-04, 2026-12-20)

`main` está en `7fbe25769` y entra en la rama con `199922b1f`, sin conflictos y sin tocar `src/`. Con las ramas vivas (`git merge-tree` contra cada una):

| Rama y punta | Cruce | Para quien integre después |
|---|---|---|
| I-78-L05 `2a621914d` | Censos de órdenes, sobres y ayuda; una línea de `RackCadUtilities` | Se juntan las dos listas. El tipo «mezzanine» queda bloqueado en `RACKRENOMBRAR` hasta decidir dónde guarda su nombre (N-22) |
| I-79-L11 `fd4bc70e4` | Los mismos, y la fila de ROADMAP | Igual, con «torre de picking» |
| I-80 `4de261420` | Ninguno | Nada |
| I-74 | Sin rama viva: L26 ya está en la base | Nada |

Ningún cruce cambia una decisión de esta unidad ni de las otras.

## 8. READY

Se declara `FINAL_CANDIDATE_SHA` = `68c665dd348aacec4ced6e628d8bf28b8a61f7da`. Lo que sigue se registra después, en commits que solo tocan `docs/`.

| Condición | Estado |
|---|---|
| READY-01 | Alcance congelado completo, sin diferimientos |
| READY-02 | Un gate, cerrado. Decisiones, A-1 a A-3, ayuda, README y guía versionados |
| READY-03 | Cero REQUIRED abiertos. EXP-01 sigue en clase B. Las dos decisiones que tocaban al Owner, tomadas ([decisiones](../decisions/I-81.md) §21) |
| READY-04 | `main` en `7fbe25769`, dentro del Candidato. Fusión en vez de rebase, aceptada por el Owner. Cruces, en §7 |
| READY-05 | CI de push del SHA exacto, seis trabajos verdes (§9) |
| READY-06 | Architect y Coordinator: **CONFORMING** sobre el SHA exacto, cero hallazgos nuevos |
| READY-07 | Árbol limpio y HEAD = Candidato antes y después de las suites |
| READY-08 | OV-01 a OV-10 asignados a I-81 y preparados en la [guía](I-81-ov-guide.md) |
| READY-09 | Freeze con el blob `b503cfff` sin tocar desde `90fff9847`; diferencia con el acuerdo, solo la línea `Frozen`; A-1 a A-3 seguidas. Tráiler ausente, aceptado por el Owner |

Una precisión de orden: la corrida con cobertura se lanzó a las 07:36, antes de que el CI de push terminara a las 07:39, cuando los dos revisores ya habían
contestado. Mide el mismo SHA.

**`main` avanzó después.** A las 08:09, con el Candidato ya fijado, pasó a `8d278dfce`: un arreglo del cálculo de Push Back y una regla sobre el cierre
documental. `git merge-tree` no da ningún conflicto con el Candidato. No se incorpora aquí: sería una tercera fusión, y la excepción del Owner cubre solo las
dos que nombra. Antes de integrar hace falta otro Candidato con esa base (WORKFLOW §11.5), con su evidencia y la Owner Validation que corresponda.

## 9. Candidato `68c665dd3`

### Suites, builds y CI

| Evidencia | Resultado |
|---|---|
| SDK resuelto | 8.0.423 |
| Core completa local, con Legacy | 23 247 correctas, 403 omitidas, 0 fallos, de 23 650; 15 min 59 s |
| Ventanas completa local | 4530 correctas, 48 omitidas, 0 fallos, de 4578; 14 min 23 s |
| Build Debug de `RackCad.UI` y de `RackCad.Plugin` | 0 avisos, 0 errores cada uno |
| CI de push `50631731345` | `head_sha` exacto. Los seis trabajos en verde. Core 23 247 correctas y 403 omitidas; ventanas 375 + 4155 correctas y 48 omitidas; bundle verificado |
| CI con cobertura `50632158022` | Los seis trabajos en verde. Artifact `17368517022`, `measured_sha` = Candidato. Líneas 92.6 %, ramas 80.4 %. `Application/Renaming`: 820 de 828 líneas |

Las pruebas omitidas son las mismas en local y en el CI, y ninguna es de I-81.

### DLL para la Owner Validation

| | |
|---|---|
| Ruta | `D:\i81-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` |
| InformationalVersion | `1.0.0+68c665dd348aacec4ced6e628d8bf28b8a61f7da` (también en Application, Domain y UI) |
| SHA-256 | `1EDB2ED927E3318E1A9590AFA7EC831A136C5DABCB324AEDA14D8535FB29DF0C` |

### Prueba técnica en AutoCAD 2025

Una instancia propia y dibujos propios. El SHA-256 del módulo cargado en el proceso es el de la tabla. Los dos avisos de `NETLOAD` se contestaron con «Load
Once», con un clic de pantalla. La prueba técnica no es la Owner Validation.

| Qué | Resultado |
|---|---|
| Cancelar, «nada que cambiar» y `U` después | Volcados iguales |
| Ocho racks de los seis sistemas, elegidos por una sola vista | 11 vistas: cambian el nombre y el diseño del sobre, la etiqueta y el bloque, y nada más |
| Un `U`, y `REDO` | El volcado de antes; y el de después |
| 49 fallos inducidos, uno por escritura | Dibujo idéntico las 49 veces |
| Bloque, referencia o posición que cambian con la tabla abierta | No escribe y enseña la tabla nueva |
| Trabajo sin escribir en la ventana | Motivo en su fila, «Aplicar» apagado, «Quitar los que tienen error» sigue con los demás, borrador intacto |
| Lista de la ventana | Nombres nuevos al aplicar |
| Guardar, cerrar y reabrir | Nada cambia ni aparece; solo faltan 161 bloques anónimos sin uso, que AutoCAD purga al guardar |
| «Actualizar» en la ventana y en `RACKEDITAR` | El nombre nuevo sigue en las tres vistas |
| BOM de antes y después | Solo cambian nombres, y la descripción de la Cabecera y de la Cama |
| Guía del Owner, casos 1 a 7 y 9, en un dibujo vacío | Lo que dice la guía |
| Punto de inserción contra centro (N-5) | Cuenta el centro (§3) |
| Dibujo hecho por I-70 en noviembre (cinco racks de tres sistemas) | Cuatro renombrados con sus vistas. El quinto queda bloqueado con razón: sus dos vistas guardan holguras distintas |
| Etiqueta en pantalla (N-18, A-2) | Se repinta sola al aplicar y con `U`, sin Regen (tres capturas de la pantalla real) |
| 312 racks y 618 vistas (N-23), tres pasadas con el equipo libre | Elegir todo, leer y abrir la tabla: 1.3 s. De la orden al dibujo repintado: de 6.6 a 7.2 s; de eso, «Aplicar» son 2.6 s. Un `U` deja el volcado idéntico |

El caso 8 de la guía se probó con otros racks y los mismos pasos. Del caso 10 quedan para el Owner los seis sistemas en dibujos anteriores de verdad.

### Mutaciones de la ventana

29 sobre `b4fee90bc`, con el mismo `src/`. Todas ponen alguna prueba en rojo; sin cambios, 55 de 55.

| Criterio | Pruebas en rojo por mutación |
|---|---|
| N-9 | 7, 3, 1 y 1 |
| N-14, N-16 | 4; 2 |
| N-15 | 13, 2, 1 y 1 |
| N-19 | 1, 1 y 1 |
| N-24, N-25 | 2, 2, 2 y 1; 3 |
| Hallazgos de la conformidad | CA-01 2, CA-02 1, CA-09 1 y 1, CC-08 2, 3 y 12, CC-09 1, CC-14 1, CC-15 1, CC-24 1 |

## 10. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
|---|---|
| Arquetipo inicial / final y disparadores | EXTENSION / EXTENSION; ninguno |
| Rondas de Discovery y EXP | Dos: la segunda corrige el Discovery con el borrador 2 del Freeze. EXP-01 clase B; EXP-04 a EXP-09 activadas y cerradas; EXP-05 se cierra con §5 y §9 |
| Rondas de los revisores y modo | Diseño 3. Conformidad 13: diez sobre el producto hasta CONFORME, tres sobre documentos, proceso y Candidato. SEPARATE SESSION siempre |
| Gates totales / verificables | 1 / 1 |
| Full locales | Core 1 y ventanas 1, las dos sobre el Candidato. Otra Core, sobre `c68eb3690`, se cortó al saber que ese commit no sería el Candidato |
| Intentos de Candidato e invalidaciones | 1 declarado. `c68eb3690` y `87fceb8be` se propusieron y no pasaron READY-06 por sus documentos |
| Intentos de CI y rojos no leídos | 22 de push hasta el Candidato, 3 rojos (`facf49d9a`, `9efda4be9`, `567fc7bf6`), todos leídos y corregidos; 1 con cobertura |
| Rondas del Owner | 1 de proceso, con tres respuestas. Ninguna de producto |
| Desviaciones | Fusión en vez de rebase, dos veces, publicada antes de preguntar; tráiler del Freeze ausente. Las dos, aceptadas por el Owner solo para I-81 |
| Invalidaciones de Freeze | 0. Tres enmiendas |
| Hallazgos escapados después del merge | UNKNOWN |
| Duración activa del Owner | UNKNOWN |

## 11. Pendiente

Al entregar `68c665dd3` quedaba la Owner Validation. El Owner la aprobó y ordenó integrar ([decisiones](../decisions/I-81.md) §24): sigue en §12.

## 12. Candidato de la integración `28752a855` (2026-12-20)

Une `main` `812c381fe` a la rama y reemplaza a `68c665dd3`, el que validó el Owner. Hubo un conflicto, en `docs/ideas-futuras.md`: dos apartados nuevos en el
mismo punto, y quedan los dos. El único archivo de producto que cambia en ambos lados es `WorkspacePaletteHost.cs`, en líneas distintas. Comprobado con `git diff`:
lo que I-81 añade y quita en `src/`, `tests/`, `eng/`, `assets/` y `.github/` es lo mismo antes y después de la unión.

```text
Candidate SHA:         28752a8550a661aaf33ec2c9892f5feb070c4539
Arbol limpio:          SI (0 cambios al empezar y al terminar cada suite)
SDK resuelto:          8.0.423
Core Full local:       PASS  23402 superadas, 0 fallos, 403 omitidas, 23805 total (13 m 39 s)
UI Full local:         PASS  4103 superadas, 0 fallos, 34 omitidas, 4137 total (18 m 44 s)
Debug UI build:        PASS  0 errores, 0 avisos
Debug Plugin build:    PASS  0 errores, 0 avisos
CI exact SHA:          GREEN run 50656313082, event=push, seis trabajos success; Core 23402/0/403, ventanas 254+3849/0/34
Cobertura:             GREEN run 50656317194, workflow_dispatch; measured_sha=28752a855; 87929/94932 lineas, 43040/53467 ramas
Owner validation:      APROBADA sobre 68c665dd3; no repetida (decisiones §24)
```

Full corre con `--filter "Category!=Legacy"`, como pide este `main` (ADR-0084): por eso los totales no se comparan con los de §9. Las dos suites corrieron a la vez.

El DLL Debug de este SHA lleva `1.0.0+28752a8550a661aaf33ec2c9892f5feb070c4539` y SHA-256 `58D185B4CCFADC871ACB87A920BA7EC80298FE2F688905F7D95F51C6F747F0CF`. No es
el que probó el Owner: ese está en §9.

| ID | Estado |
|---|---|
| READY-01 | Sin cambios: alcance completo, sin diferimientos |
| READY-02 | Cumplida: documentos del producto versionados antes del Candidato |
| READY-03 | Cumplida: cero REQUIRED abiertos, del Architect y del Coordinator |
| READY-04 | Cumplida: `main` `812c381fe` unido a la rama por orden del Owner; vuelto a comprobar antes del cierre |
| READY-05 | Cumplida: la CI de arriba, sobre el SHA exacto |
| READY-06 | Cumplida: Architect y Coordinator, **CONFORMING** sobre `28752a855` ([decisiones](../decisions/I-81.md) §25) |
| READY-07 | Cumplida: árbol limpio, sin cambio de producto pendiente |
| READY-08 | Cumplida con la excepción del Owner: OV-01 a OV-10, sobre `68c665dd3` |
| READY-09 | Cumplida como en §8: el Freeze sigue en el blob `b503cfff` |

Cruces nuevos con las ramas vivas: los mismos de §7, más `docs/HANDOFF.md` y `docs/adr/README.md`, que ya chocaban con `main` antes de esta unidad.

### Desviaciones

1. **Owner Validation no repetida** sobre este SHA, con la orden del Owner que cita [decisiones](../decisions/I-81.md) §24.
2. **Sin prueba técnica en AutoCAD sobre este SHA.** La de §9 es del Candidato anterior. Aquí no se comprobó en AutoCAD el renombrado junto al menú «Posición y
   tamaño».
3. **Fusión en vez de rebase,** por la misma orden. Las de §10 siguen igual.

### Métricas, lo que cambia respecto a §10

| Métrica | Valor |
|---|---|
| Rondas de los revisores | Conformidad 14: la última, sobre la unión |
| Full locales | Core 2 y ventanas 2, una por Candidato |
| Intentos de Candidato e invalidaciones | 2: `68c665dd3`, validado por el Owner, y `28752a855`, que une `main` |
| Intentos de CI y rojos no leídos | 24 de push hasta este Candidato, los mismos 3 rojos de §10, leídos y corregidos; 2 con cobertura |
| Rondas del Owner | 1 de proceso y 1 de producto, sin hallazgos |

El cierre, su CI, el merge en `main` y su CI se registran en el tag `integration/I-81` (WORKFLOW §11.6).
