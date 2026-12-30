# I-96 — Discovery: paridad de los registros de sistemas

Unidad `I-96`, Workflow V2, arquetipo propuesto EXTENSION. Base: `main` en `955f12240b7c6a57d223f2d7bff2beaebcc385e6`.
[Contrato](I-96-paridad-registros-sistemas.md) · [Decisiones](../automation/decisions/I-96.md) · [Evidencia](../automation/evidence/I-96-evidence.md)

**Estado:** para revisión del Coordinator y del Architect. No es un Freeze. Hecho por lectura: no se compiló ni se ejecutó nada.

Clases ([lifecycle](../INITIATIVE_LIFECYCLE.md) §4): `MEASURED`, leído en esta base; `RECONSTRUCTED`, deducido de varias lecturas; `INFERENCE`; `UNKNOWN`.

## Resultado

- Los cuatro lugares coinciden hoy: diez sistemas con sobre y Larguero, el único sin él. No hay un defecto que corregir.
- **El hueco existe.** Un sistema puede registrarse a medias con todas las pruebas actuales en verde (DC-06).
- Ningún disparador M se activa. EXTENSION es suficiente.
- Quedan siete decisiones de diseño (D-1 a D-7), todas con recomendación. Ninguna es del Owner.

## DC-01 · Comportamiento actual

`MEASURED`. Los cuatro lugares:

| Lugar | Símbolo | Contenido |
|---|---|---|
| Constantes del sobre | `RackEmbedDocument.Kind*` | 10 textos |
| Tipos conocidos | `RackEmbedDocument.IsKnownKind` | Los mismos 10; no distingue mayúsculas |
| Controladores del Plugin | `KindHandlerRegistry.Default` | 10, cada uno con su `Kind` tomado de una constante |
| Descriptores | `SystemRegistry.Default` | 11: los 10 y Larguero |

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
una función escribe las propiedades de un rack y otra no. La prueba protege justo esa igualdad.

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

Sobre `RackKindRegistryParityTests` en `9ef64f7a8d21b22d2715b80bbae1208e45eaa2db`:

- Cubre los dos casos y también un controlador escrito y no compuesto.
- **`ASystemMissingFromOnePlaceIsSaidWithItsNameAndThePlace` no demuestra que la prueba lea bien los registros.** Quita el sistema de una copia en memoria:
  acredita la comparación y el mensaje. La lectura solo se acredita rompiendo un registro real (D-4).
- **Punto ciego 1:** `IsKnownKind` solo responde preguntas. Si aceptara un texto que no está en ningún otro lugar, la prueba no lo sabría (D-5).
- **Punto ciego 2:** dos controladores con el mismo tipo se confunden en un conjunto. `KindDispatch` los rechaza al cargar el Plugin (D-5).
- **Punto ciego 3:** busca `new …KindHandler()` en todo el archivo del registro, no solo en `Default`. Hoy solo aparece ahí (D-5).

## DC-07 · Ramas activas y archivos calientes

`MEASURED` el 2026-12-30, comparando cada rama con `main`:

- **I-79 L16** es la única de las revisadas que toca los cuatro lugares. Añade la torre en todos, de forma aditiva. Con la prueba en el mismo árbol, el
  caso `EveryDescriptorDeclaresItsEnvelopeOrThatItHasNone` pedirá su línea. Texto: `[RackSystemKind.PickTower] = RackEmbedDocument.KindPickTower`.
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
| M-01 | No activado | La tabla de la prueba no la lee el producto: comprueba, no decide (D-2) |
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
| EXP-02 | **Candidata.** La correspondencia entre `enum` y sobre no tiene dueño completo. DC-02 ya la inventaría; el Coordinator decide si basta |
| EXP-03 | No. Sin persistencia |
| EXP-04 | No. La prueba no cambia lo que otros consumen |
| EXP-05 | No. Los invariantes tienen un modo conocido de fallar (D-4) |
| EXP-06 | No. El fallo es el de la prueba y es visible |
| EXP-07 | **Candidata.** I-79 toca los cuatro lugares. DC-07 describe el cruce; el Coordinator decide si basta |
| EXP-08 | No. No hay una diferencia previa que la prueba descubra |
| EXP-09 | No. Ningún M queda en `UNKNOWN` |

## Decisiones de diseño propuestas

| ID | Pregunta | Recomendación |
|---|---|---|
| **D-1** | ¿Arquetipo? | EXTENSION, sin disparadores |
| **D-2** | ¿Dónde vive la correspondencia completa entre `enum` y sobre? | **En la prueba.** Ponerla en `SystemDescriptor` sería mejor dueño, pero cambia `src/` y un contrato compartido: otra iniciativa |
| **D-3** | ¿Cómo se leen los controladores? | Como texto. Core no referencia el Plugin, y otras guardas ya lo hacen así |
| **D-4** | ¿Cómo se demuestra que la prueba falla? | Con las seis roturas reales de abajo, en una copia desechable y sin confirmarlas en Git |
| **D-5** | ¿Se cierran los tres puntos ciegos? | **No; se declaran como límites.** El 2 lo cubre la carga del Plugin, y el 1 y el 3 exigen código fuera de los patrones actuales |
| **D-6** | ¿Quién añade la línea de la torre? | Quien integre segundo, I-96 o I-79 |
| **D-7** | ¿Qué documentos cambian con la prueba? | En CAPABILITIES, la fila X06 y las dos frases de §8 que dicen que X06 está sin hacer. X12 sigue como propuesta. El comentario de la prueba cita I-96 |

### Invariantes y roturas propuestas para el Freeze

| Invariante | Rotura real | Debe fallar |
|---|---|---|
| **I-1.** Los sistemas con sobre están en los cuatro lugares | R1: quitar un controlador de `Default` | `EverySystemIsInTheFourPlaces` y `EveryHandlerOfThePluginIsComposed` |
| | R2: quitar un tipo de `IsKnownKind` | `EverySystemIsInTheFourPlaces` |
| | R3: quitar un descriptor | `EverySystemIsInTheFourPlaces` |
| | R4: añadir una constante sin registrarla | `EverySystemIsInTheFourPlaces` |
| **I-2.** Cada descriptor declara su sobre o que no lo tiene | R5: añadir un descriptor sin declararlo | `EveryDescriptorDeclaresItsEnvelopeOrThatItHasNone` |
| **I-3.** Todo controlador escrito está compuesto | R1 | `EveryHandlerOfThePluginIsComposed` |
| **I-4.** El controlador toma su tipo de una constante del sobre | R6: escribir el texto directamente | `EverySystemIsInTheFourPlaces` |
| **I-5.** El fallo nombra el sistema y el lugar | R1 a R3 | El mensaje se copia en la evidencia |

En cada rotura se anota también qué pruebas **anteriores** fallan, para saber qué aporta esta.

**Matriz OV propuesta:** vacía. No cambia el producto ni el dibujo.

## Hallazgos fuera de alcance

- Cinco comentarios del producto cuentan sistemas que ya no son esos: `SystemRegistry.cs:11`, `KindHandlerDispatch.cs:12`, `IRackKindHandler.cs:43`,
  `RackLayoutCommands.cs:64` y `RackMenuCommands.cs:290`. Son de la familia de X12 y no están entre sus citas. Pasan a H227-B.
- Las tres correspondencias parciales de DC-02 podrían unirse en el descriptor. Es deuda, no un fallo, y no se propone aquí.
