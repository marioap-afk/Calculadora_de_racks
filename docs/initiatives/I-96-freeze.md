# I-96 — Freeze: paridad de los registros de sistemas

Frozen: NO (versión 1, pendiente de acuerdo)

Unit: `I-96`. Workflow: V2. Archetype: EXTENSION, sin disparadores M. Rama `architecture/paridad-registros-sistemas`, base
`955f12240b7c6a57d223f2d7bff2beaebcc385e6`. Contrato: [I-96-paridad-registros-sistemas.md](I-96-paridad-registros-sistemas.md).
Decisiones: [decisions/I-96.md](../automation/decisions/I-96.md). Discovery: [I-96-discovery.md](I-96-discovery.md), revisión 2, en
`2a6ebf2052f4f1bcf380bdd3059a140d23f95c58`, conforme.

Una vez congelado es inmutable; todo cambio posterior es una enmienda `A-n` en el registro de decisiones. El commit de Freeze solo cambia la línea `Frozen`.
Donde este texto precisa el Discovery (R4, R8, C1 y la separación de los casos), manda este texto.

## 1. Alcance

Una clase de prueba, `tests/RackCad.Tests/RackKindRegistryParityTests.cs`, y su nota en `docs/CAPABILITIES.md`. Parte de la prueba de
`9ef64f7a8d21b22d2715b80bbae1208e45eaa2db`, que se corrige. Ese commit y sus 7 casos verdes quedan como evidencia histórica de su SHA.

**No-objetivos:** cambiar `src/`, catálogos, build o CI; X12 (H227-B); unir en el producto la correspondencia entre `RackSystemKind` y sobre; los demás
controles de CAPABILITIES §7.

## 2. Autoridad, persistencia y compatibilidad

- Los cuatro lugares siguen siendo de quien son hoy: las constantes `Kind*` y `IsKnownKind` de `RackEmbedDocument`, la lista de
  `KindHandlerRegistry.Default` y los descriptores de `SystemRegistry.Default`. La prueba los lee y no decide por ellos.
- La correspondencia completa entre `RackSystemKind` y texto del sobre vive **en la prueba**. No es una autoridad: el producto no la lee, y cada pareja se
  comprueba con dos datos del producto (I-5).
- Larguero es la única excepción declarada: es un componente de la biblioteca y no tiene sobre.
- Persistencia, documentos existentes y conducta del programa: sin cambios. Puntos de extensión: ninguno.

## 3. Invariantes

| ID | Invariante | Lo demuestran |
|---|---|---|
| **I-1** | Todo sistema con sobre está en las constantes, en la lista de `Default` y en los descriptores, y `IsKnownKind` lo acepta | R1 a R4, R7, C1 |
| **I-2** | Cada descriptor declara su sobre o que no lo tiene, y solo una de las dos cosas | R5, C2 |
| **I-3** | Toda clase del Plugin que declara `IRackKindHandler` está en la lista de `Default`, y ninguna se construye en ese archivo fuera de ella | R1, R7, alteraciones en memoria |
| **I-4** | Cada controlador toma su tipo de una constante del sobre, y ningún tipo se repite | R6, R8 |
| **I-5** | Si falta un sistema en un lugar, el fallo nombra el sistema **correcto** y el lugar. Para ello, el `BomLabel` del controlador de cada pareja es igual a `RackLogicalNameAllocator.PrefixOf(sistema)` | R1 a R4, R9 |

R6, R7 y R8 nombran el controlador, no el sistema y el lugar.

## 4. Lectura de `Default`

1. Sin comentarios, el texto de `KindHandlerRegistry.cs` contiene **una sola vez** la forma completa
   `public static KindHandlerRegistry Default { get; } = new KindHandlerRegistry(new IRackKindHandler[] { … });`.
2. Entre las llaves solo hay `new XKindHandler()` separados por comas, con coma final o sin ella. Cualquier otra forma falla.
3. El archivo entero tiene las mismas construcciones que la lista. Si sobra alguna, el fallo la nombra.
4. El archivo no tiene directivas `#`.
5. La lectura es una función que recibe el texto.
6. Las clases que declaran `IRackKindHandler` se buscan en todo `src/RackCad.Plugin`, sin contar `bin` ni `obj`.

**Prueba permanente.** Pasa a esa función el texto real, alterado en memoria, y exige:

| Alteración | Resultado |
|---|---|
| Ninguna | Aceptado |
| Controlador quitado, o comentado | Rojo: falta |
| Movido a otro miembro, después de `Default` | Rojo: está fuera de `Default` |
| Dentro de la lista, bajo un `#if` | Rojo: hay una directiva |
| Lista filtrada con `.Where(…)` | Rojo: forma no reconocida |
| Repetido | Rojo: repetido |

Cada alteración comprueba primero que **el texto cambió de verdad**, y exige el motivo de su fila, no cualquier rojo.

## 5. Semántica de fallo: cada comprobación falla por separado

Son casos de prueba distintos, y cada uno tiene su propio mensaje:

| Caso | Dice |
|---|---|
| Paridad (I-1) | «X» falta en tal lugar, una línea por falta |
| Descriptores (I-2) | Qué sistemas no declaran su sobre |
| Controladores (I-3) | Qué clase no está en `Default`, o cuál se construye fuera |
| Tipo tomado de una constante (I-4) | Qué controlador no lo hace |
| Tipos repetidos (I-4) | Qué tipo se repite y en qué clases |
| Parejas (I-5) | Qué sistema y qué etiquetas no coinciden |

Ninguna comprobación tapa a otra:

- Si falta un controlador, el caso de parejas lo informa como pareja sin comprobar. No lanza una excepción, y la paridad muestra su «falta en…».
- Si un tipo se repite, la lectura no lanza una excepción por clave duplicada: lo informa el caso de tipos repetidos.
- Ningún mensaje ni caso fija un total de sistemas. Un sistema nuevo solo añade su línea en la prueba.

## 6. Roturas reales

«Deben fallar» se lee siempre como **al menos**: el caso que quita sistemas en memoria parte de los registros reales y también cae en varias.

| ID | Receta | Deben fallar | Pruebas anteriores |
|---|---|---|---|
| **R1** | Quitar `new SteelFrameKindHandler()` de `Default` | Paridad y controladores | Roja: guarda de Push Back |
| **R2** | Quitar `KindSteelFrame` de la lista de `IsKnownKind` | Paridad | Roja: `TextVariableTests` |
| **R3** | Quitar el descriptor de `SteelFrame` | Paridad. Descriptores queda verde, y es correcto | Roja: `SystemRegistryTests` |
| **R4** | Añadir `public const string KindPrueba = "prueba";` a `RackEmbedDocument`, y nada más | Paridad, con tres faltas: `IsKnownKind`, controladores y descriptores | Rojas: `TextVariableTests` e `I81DesignNameTests` |
| **R5** | Añadir `Prueba = 99` al final de `RackSystemKind` y `new SystemDescriptor(RackSystemKind.Prueba, "Prueba")` al final de los descriptores | Descriptores | Rojas: `SystemRegistryTests` y los totales del `enum` |
| **R6** | En `SteelFrameKindHandler`, escribir `"marco"` en vez de la constante | Tipo tomado de una constante | Se anota |
| **R7** | Quitar `new SteelFrameKindHandler()` de `Default` y añadir después de `Default` `private static readonly IRackKindHandler[] Apart = { new SteelFrameKindHandler() };` | Paridad y controladores | **Verdes**: la prueba de `9ef64f7a8` y la guarda de Push Back |
| **R8** | Crear `KindHandlers/PruebaKindHandler.cs`, una clase nueva que declara `IRackKindHandler` con `Kind => RackEmbedDocument.KindCama` y `BomLabel => "Cama"`, y añadir `new PruebaKindHandler()` al final de `Default` | **Tipos repetidos**, con su propio mensaje. Paridad y controladores quedan verdes | **Verde**: la prueba de `9ef64f7a8`. La guarda de Push Back da rojo por su total; con ese total en 11, **verde** |
| **R9** | En la tabla de la prueba, cruzar los sobres de `Selective` y `SelectiveRack` | Parejas | **Verde**: la prueba de `9ef64f7a8` con el mismo cruce |

**Las nueve son obligatorias.** R7, R8 y R9 demuestran lo que la prueba anterior no veía.

### Los dos casos de un sistema a medias

Antes se actualizan los totales y las listas de las pruebas anteriores, como haría quien añade un sistema. **Las pruebas anteriores deben quedar verdes y la
nueva, roja.**

| Caso | Receta | La nueva dice |
|---|---|---|
| **C1**, sin controlador | R4 y R5 juntas; `KindPrueba` en `IsKnownKind`; la pareja en la tabla de la prueba nueva. Totales del `enum` y de los descriptores, de 11 a 12, con el sistema en su orden, en `SystemRegistryTests`, `PushBackRegistrationTests` y `CantileverPersistenceAndViewTests`. Total de constantes, de 10 a 11, en `TextVariableTests`. `KindPrueba` en la lista de `I81DesignNameTests` y, en `RackDesignName`, entre los tipos que no guardan nombre dentro del diseño | «prueba» falta en los controladores |
| **C2**, sin constante ni controlador | R5, con esos totales del `enum` y de los descriptores en 12 | El descriptor `Prueba` no declara su sobre |

«Pruebas anteriores» son: `SystemRegistryTests`, `TextVariableTests`, `PushBackRoundTripSourceGuardTests`, `KindDispatchTests`, `I81DesignNameTests`,
`PushBackRegistrationTests` y `CantileverPersistenceAndViewTests`. `I81DesignNameTests` compara todas las constantes con su lista y con `RackDesignName`; no
mira los controladores ni los descriptores. Si otra falla, se anota.

## 7. Ejecución y registro

- Todas las roturas, incluidos los cambios de `src/` que piden, se hacen en una **copia desechable** con su propio `RackCad.sln` y su propia compilación. No
  se confirman en Git ni llegan a la rama.
- Para R7, R8 y R9, la copia lleva también la prueba de `9ef64f7a8` con otro nombre de clase.
- R1, R6, R7 y R8 cambian texto que se lee al ejecutar; el total de la guarda en R8 y las demás roturas cambian ensamblados. Se recompila al romper **y al
  restaurar**.
- **Los rojos y el verde se registran por separado.** Cada rojo lleva SHA base, parche, orden, pruebas que fallan y mensaje. Es un árbol modificado y solo
  demuestra sensibilidad.
- El verde se toma aparte, en árbol limpio y sobre el SHA exacto. Los 7 casos de `9ef64f7a8` no lo sustituyen.
- **Una rotura que no dé el resultado de su fila detiene el gate.** Se informa; no se cambia la fila sin una A-n.
- **Si el árbol sin alterar da rojo, hay una diferencia real:** se informa y se detiene, sin tocar `src/`.

## 8. Límites

Este mismo texto va en el comentario de la prueba y en la nota de X06.

- **L-1.** La prueba demuestra que `IsKnownKind` acepta todos los tipos registrados, no que rechace los demás.
- **L-2.** Los controladores se leen como texto. No se ve un filtro dentro del constructor de `KindHandlerRegistry` ni un archivo excluido en el `.csproj`.
- **L-3.** Las directivas `#` solo se rechazan en el archivo del registro, no en el de cada controlador.

## 9. Documentos

En `docs/CAPABILITIES.md`: la fila X06 dice lo que la prueba garantiza, con L-1 a L-3; las dos frases de §8 que dan X06 por no implementado se corrigen; X12
sigue como propuesta. El comentario de la prueba cita I-96. FOUNDATIONS no cambia.

## 10. Cruce con I-79

Vale en los dos órdenes. **Quien integre segundo**, antes de fijar su Candidato:

1. añade `[RackSystemKind.PickTower] = RackEmbedDocument.KindPickTower` a la tabla de la prueba;
2. comprueba su pareja;
3. ejecuta la prueba en el árbol combinado.

Git no avisará: la unión no da conflictos en estos archivos. Si I-96 entra primero, el Coordinator de I-79 debe saberlo antes, porque su Candidato necesitará
un SHA nuevo y repetir sus validaciones.

## 11. Matriz OV

Vacía. No cambia el producto ni el dibujo. No requiere AutoCAD.

## 12. Gates

**G1, único: la prueba de paridad.** Resultado verificable:

1. la prueba corregida, con los casos de §5 y la prueba permanente de §4, verde sobre el SHA del gate en árbol limpio;
2. R1 a R9, C1 y C2 con el resultado de su fila, registrados según §7;
3. los documentos de §9;
4. ningún cambio en `src/`;
5. la CI propia de ese SHA, leída y verde.

Después siguen READY, conformidad, Candidato e integración según el [lifecycle](../INITIATIVE_LIFECYCLE.md) §8 y [WORKFLOW](../WORKFLOW.md) §11.5.
