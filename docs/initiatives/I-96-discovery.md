# I-96 — Discovery: paridad de los registros de sistemas

Unidad `I-96`, Workflow V2, arquetipo propuesto EXTENSION. Base: `main` en `955f12240b7c6a57d223f2d7bff2beaebcc385e6`.
[Contrato](I-96-paridad-registros-sistemas.md) · [Decisiones](../automation/decisions/I-96.md) · [Evidencia](../automation/evidence/I-96-evidence.md)

**Estado: revisión 2**, para segunda lectura del Architect y revisión del Coordinator. Responde al dictamen CHANGES REQUIRED sobre la revisión 1
(`e8ab5b4a4bba658b2e6fda940d1115d7a9303607`); la respuesta punto por punto está al final. No es un Freeze. Hecho por lectura: no se compiló ni se ejecutó
ninguna prueba.

Clases ([lifecycle](../INITIATIVE_LIFECYCLE.md) §4): `MEASURED`, leído en esta base; `RECONSTRUCTED`, deducido de varias lecturas; `INFERENCE`; `UNKNOWN`.

## Resultado

- Los cuatro lugares coinciden hoy: diez sistemas con sobre y Larguero, el único sin él. No hay un defecto que corregir.
- **El hueco existe.** Un sistema puede registrarse a medias con todas las pruebas actuales en verde (DC-06).
- Ningún disparador M se activa. EXTENSION es suficiente.
- **La prueba anterior tiene un falso verde:** un controlador movido fuera de `Default`, en el mismo archivo, se sigue contando. El diseño corregido lo cierra.
- Las decisiones D-1 a D-7 recogen el dictamen del Architect. Ninguna es del Owner.

## DC-01 · Comportamiento actual

`MEASURED`. Los cuatro lugares:

| Lugar | Símbolo | Contenido |
|---|---|---|
| Constantes del sobre | `RackEmbedDocument.Kind*` | 10 textos |
| Tipos conocidos | `RackEmbedDocument.IsKnownKind` | Los mismos 10; no distingue mayúsculas |
| Controladores del Plugin | **La lista de** `KindHandlerRegistry.Default` | 10, cada uno con su `Kind` tomado de una constante |
| Descriptores | `SystemRegistry.Default` | 11: los 10 y Larguero |

**La lista real de `Default`, contrastada con el archivo.** Es la que el producto usa; lo demás del archivo no registra nada.

| Dato de `KindHandlerRegistry.cs` | Valor |
|---|---|
| Declaraciones de `Default` con la forma completa | 1 |
| Lista, en orden | Selective, Dynamic, PushBack, Cantilever, Cabecera, Cama, Mezzanine, SteelBeam, SteelColumn, SteelFrame |
| Construcciones `new …KindHandler()` en la lista / en todo el archivo | 10 / 10, las mismas y en el mismo orden |
| Directivas `#` | 0 |
| Clases del Plugin que declaran `IRackKindHandler` | 10, las mismas, todas en `KindHandlers/` |

Coinciden **hoy**, pero nada lo exige (DC-06).

Qué pasa si falta un sistema en un solo lugar:

| Falta en | Efecto | Clase |
|---|---|---|
| Controladores | «Tipo de rack no reconocido» al editar o copiar; `RACKBOMTOTAL` se detiene entero | `MEASURED` |
| `IsKnownKind` | Las propiedades de ese rack que siguen a una variable no se escriben | `MEASURED` |
| Descriptores | **`RackProjectStore` guarda el sistema como si fuera una cabecera, sin avisar.** La biblioteca no lo reconoce | `MEASURED` |
| Constantes | El controlador y `IsKnownKind` no tendrían de dónde tomar el texto | `RECONSTRUCTED` |

## DC-02 · Dueños y decisiones

`MEASURED`.

- **El texto del sobre** es de `RackEmbedDocument`. El código marca como congelados los cinco más recientes. ADR-0077 y ADR-0085 a 0087 fijan además la
  pareja de `RackSystemKind` y texto del mezzanine, la viga, la columna y el marco. De los otros seis no la fija ningún ADR de los revisados.
- **Los dos registros** están separados a propósito: Application para persistencia y biblioteca, Plugin para AutoCAD
  ([ARCHITECTURE](../ARCHITECTURE.md), contratos de I-08 e I-10). Ningún ADR los nombra por su clase.
- **La correspondencia entre `RackSystemKind` y el texto del sobre no tiene un dueño completo.** Hay tres parciales en el producto:

| Lugar | Sistemas que cubre |
|---|---|
| `RackViewCodec.CanonicalKind` | 6 |
| `RackInsertionRequest.KindToken` | 6 |
| `AuthoredRawReader` | 4 |

Los nombres no bastan para deducirla: `Selective` es la cabecera y `SelectiveRack` es el Selectivo. De ahí la decisión D-2.

**Sí hay un dato completo para comprobar cada pareja:** la etiqueta corta. `RackLogicalNameAllocator.PrefixOf(sistema)` y el `BomLabel` del controlador
coinciden en los diez sistemas y no se repiten entre ellos. `I60RackLogicalNameTests` ya exige esa igualdad.

## DC-03 · Persistencia

`MEASURED`. La unidad no lee ni escribe datos guardados y no cambia ningún DTO. `RackEmbedDocument.Kind` se usa solo como texto constante.

## DC-04 · Recorrido

`RECONSTRUCTED`. Diseño → `RackEmbedComposer` escribe `Kind` en el sobre → Xrecord del bloque → una orden lee el sobre → `KindHandlerDispatch` busca el
controlador → editar, contar, copiar o acomodar. El descriptor interviene en el otro camino: archivo `.json` y biblioteca, por `RackProjectStore`.

## DC-05 · Consumidores

`MEASURED`, por búsqueda de texto en `src/`:

| Lugar | Lo usan |
|---|---|
| `KindHandlerRegistry.Default` | `KindHandlerDispatch`, `RackEnvelopeRestamp`, `RACKDUPLICAR`, `RACKLAYOUT`, `RACKRENOMBRAR`, inventario, propiedades y proyección de vistas |
| `IsKnownKind` | `RackPropertyLinks`. `CustomPropertiesExecutor` tiene un predicado del mismo nombre que consulta los controladores |
| `SystemRegistry.Default` | `RackProjectStore`, `RackDesignLibrary` y la biblioteca de la ventana |

**Dos respuestas a la misma pregunta:** «¿se conoce este tipo?» la contestan `IsKnownKind` en Application y los controladores en el Plugin. Si difieren,
una función escribe las propiedades de un rack y otra no. **La prueba protege una dirección:** que `IsKnownKind` acepte todos los tipos registrados. No
demuestra que rechace los demás (límite L-1).

**Fuera, por ser listas parciales a propósito:** métricas de proyecto, módulos del editor clásico, códec de vistas y renombrado. No son registros de todos
los sistemas y no se comparan.

## DC-06 · Pruebas que ya protegen y hueco

`MEASURED`.

| Prueba | Compara | No ve |
|---|---|---|
| `SystemRegistryTests` | Descriptores con el `enum` | Constantes ni controladores |
| `TextVariableTests` | Constantes con `IsKnownKind`, y un total escrito a mano | Controladores ni descriptores |
| `PushBackRoundTripSourceGuardTests` | Controladores con una lista escrita a mano | Que esa lista esté completa |
| `KindDispatchTests` | Que no haya tipos repetidos ni vacíos | La lista real del Plugin |

**Dos casos que hoy quedarían verdes** (`RECONSTRUCTED`):

1. Sistema nuevo con constante, `IsKnownKind` y descriptor, pero **sin controlador**: se actualizan los totales y nada avisa.
2. Sistema nuevo con descriptor, pero **sin constante ni controlador**: nada pregunta si debía tener sobre.

### Lectura crítica de la prueba anterior

Sobre `RackKindRegistryParityTests` en `9ef64f7a8d21b22d2715b80bbae1208e45eaa2db`. Sus 7 casos verdes son evidencia de ese SHA y no cubren lo que sigue:

- Cubre los dos casos y también un controlador escrito y no compuesto.
- **`ASystemMissingFromOnePlaceIsSaidWithItsNameAndThePlace` no demuestra que la prueba lea bien los registros.** Quita el sistema de una copia en memoria:
  acredita la comparación y el mensaje. La lectura solo se acredita rompiendo un registro real (D-4).
- **Falso verde en los controladores:** busca `new …KindHandler()` en todo el archivo, no en la lista de `Default`. Es un oráculo ciego. Se corrige.
- **Parejas sin comprobar:** si la tabla cruza dos sistemas, por ejemplo la cabecera y el Selectivo, los conjuntos siguen iguales y todo queda verde.
  Después, un fallo nombraría el sistema equivocado. Se corrige.
- **Tipos repetidos:** dos clases distintas con el mismo tipo se confunden en un conjunto. `KindDispatch` las rechaza, pero dentro de AutoCAD: ninguna
  prueba ni la CI construyen esa lista. Se corrige.
- **`IsKnownKind` solo responde preguntas:** si aceptara un texto que no está en ningún otro lugar, la prueba no lo sabría. Queda como límite L-1.

**Contraste sobre el texto del registro.** Una sonda aparte repite las expresiones sobre copias alteradas en memoria. Sirve para diseñar; **no es una
corrida de las pruebas**:

| Cambio | Prueba anterior | Guarda de Push Back | Lectura corregida |
|---|---|---|---|
| Sin cambio | verde | verde | verde |
| R1: quitado de la lista | rojo | rojo | rojo |
| **R7: movido a otro miembro, después de `Default`** | **verde** | **verde** | rojo |
| **En la lista, bajo un `#if` no definido** | **verde** | **verde** | rojo |
| **Lista filtrada (`}.Where(…)`)** | **verde** | **verde** | rojo |
| Comentado | rojo | verde | rojo |
| Repetido | rojo | rojo | rojo |

Coincide con el dictamen salvo en «Repetido»: allí consta verde para la prueba anterior. `EveryHandlerOfThePluginIsComposed` compara listas, no conjuntos,
y con una línea de más falla. No cambia ninguna conclusión.

## DC-07 · Ramas activas y archivos calientes

`MEASURED` el 2026-12-30, comparando cada rama con `main`:

- **I-79 L16** es la única de las revisadas que toca los cuatro lugares. Añade la torre en todos, de forma aditiva. Con la prueba en el mismo árbol, el
  caso `EveryDescriptorDeclaresItsEnvelopeOrThatItHasNone` pedirá su línea. Texto: `[RackSystemKind.PickTower] = RackEmbedDocument.KindPickTower`.
  - Su Candidato es `c0e4526ee` y la punta de su rama, `c62405210`. En los dos, la torre usa la constante y su etiqueta es «Torre» en ambos sitios, así que
    cumple la pareja y la lectura corregida.
  - **Git no avisará.** Unir la revisión 1 con cualquiera de los dos no da conflictos de texto. El fallo solo aparece al ejecutar la prueba en el árbol
    combinado. De ahí la obligación de D-6.
- **I-95, largueros y piezas sueltas:** no toca ninguno. Si un día Larguero recibe sobre, deja de ser excepción y la prueba lo exigirá.
- Las demás ramas revisadas (mezzanine, cambios por sistema, RAM, I-62 y H04) no los tocan.
- Archivo caliente: solo `docs/ROADMAP.md`, con la fila propia ya escrita.

## DC-08 · Fundaciones

`MEASURED`. [FOUNDATIONS](../FOUNDATIONS.md) no tiene una entrada de los registros. «RACKDUPLICAR / Restamp Identity» declara `IRackKindHandler` como punto de
extensión, y el código coincide. La prueba no usa ese contrato ni lo amplía.

`Consumes: —` · `Extends: —` · `Introduces: —`

## DC-09 · Materialidad

| ID | Resultado | Razón |
|---|---|---|
| M-01 | No activado | La tabla de la prueba no la lee el producto: comprueba, no decide, y se contrasta con sus etiquetas (D-2) |
| M-02 | No activado | No cambia nada guardado |
| M-03 | No activado | No cambia `src/` |
| M-04 | No activado | Falla una prueba, no el programa |
| M-05 | No activado | Ningún contrato cambia |
| M-06 | No activado | No añade puntos de extensión |
| M-07 | No activado | Es una clase de prueba, no un mecanismo |
| M-08 | No activado | No contradice ningún ADR |

Arquetipo propuesto: **EXTENSION**.

## Expansiones

| ID | Resultado |
|---|---|
| EXP-01 | No. FOUNDATIONS, ARCHITECTURE y los ADR leídos coinciden con el código |
| EXP-02 | **Se activa y queda resuelta**, según el Architect. Pregunta: quién es dueño de la correspondencia entre `enum` y sobre. Respuesta: nadie la tiene completa (DC-02); la prueba lleva la suya y la comprueba pareja por pareja (D-2) |
| EXP-03 | No. Sin persistencia |
| EXP-04 | No. La prueba no cambia lo que otros consumen |
| EXP-05 | No. Los invariantes tienen un modo conocido de fallar (D-4) |
| EXP-06 | No. El fallo es el de la prueba y es visible |
| EXP-07 | **Se activa y queda resuelta**, según el Architect. Pregunta: qué pasa al combinar con I-79. Respuesta: la unión es limpia en texto y la prueba pide la línea de la torre (DC-07); D-6 obliga a ejecutarla en el árbol combinado. No bloquea el Freeze |
| EXP-08 | No. No hay una diferencia previa que la prueba descubra |
| EXP-09 | No. Ningún M queda en `UNKNOWN` |

Falta que el Coordinator confirme las dos expansiones resueltas: autorizarlas y cerrarlas le corresponde ([lifecycle](../INITIATIVE_LIFECYCLE.md) §4).

## Decisiones de diseño propuestas

| ID | Pregunta | Propuesta | Architect, sobre la revisión 1 |
|---|---|---|---|
| **D-1** | ¿Arquetipo? | EXTENSION, sin disparadores | Conforme |
| **D-2** | ¿Dónde vive la correspondencia completa entre `enum` y sobre? | **En la prueba, y comprobada:** cada pareja exige que el `BomLabel` del controlador sea igual a `PrefixOf(sistema)`. Llevarla a `SystemDescriptor` cambia un contrato compartido: otra iniciativa | Conforme con A-2 |
| **D-3** | ¿Cómo se leen los controladores? | Como texto, **solo la lista de `Default`** y con la lectura estricta de abajo | Conforme con A-1 |
| **D-4** | ¿Cómo se demuestra que la prueba falla? | Con R1 a R9 y los dos casos C1 y C2, en una copia desechable y sin confirmarlos en Git | Cambios: A-4 |
| **D-5** | ¿Qué puntos ciegos se cierran? | Se cierran el archivo entero, las parejas y los tipos repetidos. **Solo quedan como límites L-1 a L-3** | Punto 3 no conforme: A-1 |
| **D-6** | ¿Quién añade la línea de la torre? | Quien integre segundo: añade la línea, comprueba su pareja y **ejecuta la prueba en el árbol combinado antes de fijar su Candidato** | Conforme con A-5 |
| **D-7** | ¿Qué documentos cambian con la prueba? | En CAPABILITIES, la fila X06 con sus límites y las frases de las líneas 376 y 405. X12 sigue como propuesta. El comentario de la prueba cita I-96 y los límites | Conforme |

### Lectura estricta de `Default`

1. Sin comentarios, el texto contiene **una sola vez** la forma completa
   `public static KindHandlerRegistry Default { get; } = new KindHandlerRegistry(new IRackKindHandler[] { … });`.
2. Entre las llaves solo hay `new XKindHandler()` separados por comas. Cualquier otra forma falla.
3. El archivo entero tiene las mismas construcciones que la lista. Si sobra alguna, el fallo la nombra.
4. El archivo no tiene directivas `#`.
5. La lectura es una función que recibe el texto. Así, una **prueba permanente** le pasa el texto real alterado en memoria con cada caso de la tabla de
   DC-06 y exige rojo en todos menos «Sin cambio».
6. Las clases que declaran `IRackKindHandler` se buscan en todo el Plugin, no por nombre de archivo ni en una sola carpeta.

### Invariantes propuestos para el Freeze

| Invariante | Lo demuestran |
|---|---|
| **I-1.** Todo sistema con sobre está en las constantes, **en la lista de `Default`** y en los descriptores, y `IsKnownKind` lo acepta | R1 a R4, R7, C1 |
| **I-2.** Cada descriptor declara su sobre o que no lo tiene | R5, C2 |
| **I-3.** Toda clase controladora del Plugin está **en la lista de `Default`**, y ninguna se construye en el archivo fuera de ella | R1, R7 y las alteraciones en memoria |
| **I-4.** El controlador toma su tipo de una constante del sobre, y ningún tipo se repite | R6, R8 |
| **I-5.** Si falta un sistema en un lugar, el fallo nombra el sistema **correcto** y el lugar | R1 a R4 y R9 |

R6, R7 y R8 nombran el controlador, no el sistema y el lugar: I-5 no las incluye.

### Roturas reales

«Al menos» significa que pueden fallar más pruebas. En particular, `ASystemMissingFromOnePlace…` parte de los registros reales y también cae en R1 a R4 y R6.

| ID | Receta | Deben fallar, al menos | Pruebas anteriores que ya lo ven |
|---|---|---|---|
| R1 | Quitar `new SteelFrameKindHandler()` de `Default` | Paridad (I-1) y controladores compuestos (I-3) | Guarda de Push Back |
| R2 | Quitar `KindSteelFrame` de la lista de `IsKnownKind` | Paridad | `TextVariableTests` |
| R3 | Quitar el descriptor de `SteelFrame` | Paridad. La de descriptores (I-2) queda verde, y es correcto | `SystemRegistryTests` |
| R4 | Añadir `public const string KindPrueba = "prueba";` y nada más | Paridad, con **tres** faltas: `IsKnownKind`, controladores y descriptores | `TextVariableTests` |
| R5 | Añadir `Prueba = 99` al final del `enum` **y** `new SystemDescriptor(RackSystemKind.Prueba, "Prueba")` al final de los descriptores. Con un valor repetido, `SystemRegistry` no se construye y fallan pruebas por otra causa | Descriptores (I-2) | `SystemRegistryTests` y los totales del `enum` |
| R6 | En `SteelFrameKindHandler`, escribir `"marco"` en vez de la constante | Paridad, por la lectura del tipo | No aplica |
| **R7, obligatoria** | Quitar `new SteelFrameKindHandler()` de `Default` y ponerlo después, en `private static readonly IRackKindHandler[] Apart = { new SteelFrameKindHandler() };` | Paridad y controladores compuestos | **Ninguna.** La prueba de `9ef64f7a8` y la guarda de Push Back deben quedar **verdes** |
| R8 | Hacer que `SteelFrameKindHandler` declare `KindSteelColumn` | Tipos repetidos (I-4) | Se anota |
| R9 | En la tabla de la prueba, cruzar los sobres de `Selective` y `SelectiveRack` | Parejas (D-2) | **Ninguna.** La prueba de `9ef64f7a8`, con el mismo cruce, debe quedar **verde** |

**Los dos casos de DC-06.** Demuestran lo que la prueba aporta. Se actualizan antes los totales y las listas de las pruebas anteriores, como haría quien
añade un sistema:

| Caso | Receta | Anteriores | Nueva |
|---|---|---|---|
| **C1**, sin controlador | R4 y R5 juntas, `KindPrueba` en `IsKnownKind` y la pareja en la tabla. `SystemRegistryTests`, `PushBackRegistrationTests` y `CantileverPersistenceAndViewTests` pasan de 11 a 12, con el sistema en su orden; `TextVariableTests`, de 10 a 11 | Verdes | Roja: «prueba» falta en los controladores |
| **C2**, sin constante ni controlador | R5, con esos tres totales del `enum` en 12 | Verdes | Roja: el descriptor no declara su sobre |

«Anteriores» son las cuatro pruebas de la tabla de DC-06, `PushBackRegistrationTests` y `CantileverPersistenceAndViewTests`. Si otra falla, se anota.

### Cómo se ejecutan y registran

- En una copia desechable con su propio `RackCad.sln` y su propia compilación. La prueba busca la raíz desde su carpeta de salida.
- Para R7 y R9, la copia lleva también la prueba de `9ef64f7a8` con otro nombre de clase, para comparar las dos sobre el mismo texto.
- R1, R6, R7 y R8 cambian texto que se lee al ejecutar. R2 a R5, R9, C1 y C2 cambian ensamblados: se recompila al romper **y al restaurar**.
- **Los rojos y el verde se registran por separado.** Cada rojo lleva SHA base, parche, orden, pruebas que fallan y mensaje; es un árbol modificado y solo
  demuestra sensibilidad. El verde se toma aparte, en árbol limpio y sobre el SHA exacto. Los 7 casos de `9ef64f7a8` no lo sustituyen.
- Si el árbol sin alterar da rojo, hay una diferencia real: se informa y se detiene, sin tocar `src/`.

### Límites que quedan

Van, con el mismo texto, en el Freeze, en el comentario de la prueba y en la nota de X06.

- **L-1.** La prueba demuestra que `IsKnownKind` acepta todos los tipos registrados, no que rechace los demás.
- **L-2.** Los controladores se leen como texto. No se ve un filtro dentro del constructor de `KindHandlerRegistry` ni un archivo excluido en el `.csproj`.
- **L-3.** Las directivas `#` solo se rechazan en el archivo del registro, no en el de cada controlador.

**Matriz OV propuesta:** vacía. No cambia el producto ni el dibujo. Conforme para el Architect.

## Hallazgos fuera de alcance

- Cinco comentarios del producto cuentan sistemas que ya no son esos: `SystemRegistry.cs:11`, `KindHandlerDispatch.cs:12`, `IRackKindHandler.cs:43`,
  `RackLayoutCommands.cs:64` y `RackMenuCommands.cs:290`. Son de la familia de X12 y no están entre sus citas. Pasan a H227-B.
- Las tres correspondencias parciales de DC-02 podrían unirse en el descriptor. Es deuda, no un fallo, y no se propone aquí.

## Respuesta al dictamen del Architect

Dictamen sobre la revisión 1, en sesión separada: CHANGES REQUIRED. Su identidad está en las [decisiones](../automation/decisions/I-96.md) §6. **Solo el
Architect puede cerrar sus REQUIRED**; aquí consta la respuesta.

| Hallazgo | Respuesta | Dónde |
|---|---|---|
| **A-1** Controlador fuera de `Default` | Aceptado. Se cierra, no se declara | DC-01, DC-06, D-3, D-5, lectura estricta, R7 |
| **A-2** Parejas sin comprobar | Aceptado, opción recomendada | DC-02, D-2, I-5, R9 |
| **A-3** `IsKnownKind` promete de más | Aceptado, primera opción: límite escrito | DC-05, I-1, L-1 |
| **A-4** Roturas incompletas | Aceptado | Roturas reales, C1 y C2, ejecución |
| **A-5** Árbol combinado con I-79 | Aceptado | DC-07, D-6, contrato §7 y §12 |

| Requisito para el Freeze | Dónde queda |
|---|---|
| 1. I-1 e I-3 sobre la lista de `Default` | Invariantes I-1 e I-3 |
| 2. Fuera de la lista, directivas y formas no reconocidas fallan | Lectura estricta, 1 a 4 |
| 3. R7 obligatoria, con contraste | R7 y ejecución |
| 4. Alteraciones en memoria como prueba permanente | Lectura estricta, 5 |
| 5. Parejas comprobadas | D-2 y R9 |
| 6. I-1, DC-05 y X06 dicen lo mismo | I-1, DC-05, L-1 y D-7 |
| 7. Recetas de R4 y R5; «al menos» | Roturas reales |
| 8. Los dos casos de DC-06 con totales actualizados | C1 y C2 |
| 9. Rojos y verde por separado | Ejecución y registro |
| 10. Los dos órdenes con I-79 y el árbol combinado | D-6, contrato §7 y §12 |
| 11. Límites en el Freeze, la prueba y X06 | Límites que quedan y D-7 |
| 12. Sin `src/`; una diferencia real detiene | Ejecución y registro, contrato §4 y §12 |

Las dos recomendaciones que no bloquean también se adoptan: tipos repetidos con R8, y búsqueda de las clases en todo el Plugin.
