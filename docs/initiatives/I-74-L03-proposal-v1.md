# I-74-L03 — Proposal V1 (Lote 03, U1: cimientos del sistema paramétrico, editor Selectivo de la ventana RackCad)

Estado: **PROPUESTA**. Sin revisión y sin Freeze. IMPLEMENTATION AUTHORIZATION = NO.

Arquetipo **NEW ARCHITECTURE**, materialidad **M-01..M-08** (CD-L03-13, CD-L03-50). Base: HEAD `f2cb60f1`, que contiene `origin/main`
`50bac487` (Lote 01) y el Lote 02 apilado por orden del Owner (merge `8ba58229`; Candidato `fb59d858`, **no integrado**; decisiones §§11-12).
- Fuentes:
  - [contrato](I-74-L03-cimientos-sistema-parametrico.md) §2 y [decisiones](../automation/decisions/I-74-L03.md);
  - [Discovery delta](I-74-L03-discovery-delta.md), revisiones 1 a 3;
  - [Coordinador](../automation/evidence/I-74-L03-coordinator-r1.md), rondas 2 y 3 (las once condiciones);
  - Architect, [consulta 1](../automation/evidence/I-74-L03-architect-q1.md) (AR-L03-01..04) y
    [consulta 2](../automation/evidence/I-74-L03-architect-q2.md) (AR-L03-05..07);
  - Freeze del Lote 01: `d598b519`, [V5](I-74-proposal-v5.md). Freeze del Lote 02: `7e138a66`, [V3](I-74-L02-proposal-v3.md), blob `4c7052b3`;
  - [ADR-0055](../adr/0055-propiedades-vinculables-una-fila-validador-unico-e-insercion-acreditada.md), **propuesto**: lo acepta el Owner
    antes del Freeze (condición 10).
- Lo congelable es lo de LIFECYCLE §6. Los nombres de helpers y archivos son orientativos, salvo donde una guarda vigente los fija.
- Vocabulario de V5 y V3: R0..R3, `A`, `A₀`, `C`, `E`, `Opening`, admisión, texto vivo, «Modificado». Aquí además:
  - **fila**: una entrada del catálogo de propiedades vinculables del Selectivo;
  - **productos**: el catálogo de productos de RackCad (`RackCatalog`), para no confundirlo con el catálogo de propiedades;
  - **familia**: un tipo de elemento de seguridad (tope, desviador);
  - **contexto**: el catálogo de propiedades más los productos, como un solo valor inmutable.
- Rutas: `A/` = `src/RackCad.Application/`, `U/` = `src/RackCad.UI/`, `P/` = `src/RackCad.Plugin/`, `T/` = `tests/`.

**Dos puntos abiertos, clase A por la regla de duda** (Discovery R3-5). La V1 escribe la propuesta y no se congela sin su acuerdo:

| ID | Pregunta | Dónde | Autoridad |
|---|---|---|---|
| **C-R3-1** | «Una sola transacción» de la condición 5 choca con `INV-TX-1` de I-55. Propuesta: una sola acreditación y un solo documento | §6.3 | Coordinator + Architect |
| **C-R3-2** | Un pin con trait `G10-Legacy` fija el catálogo en tres filas. Propuesta: cambia solo ese censo, no la garantía del clásico | §13, «Pines que cambian» | Coordinator |

## 1. Alcance y no-objetivos

**Por qué existe.** Vincular dos propiedades costó una noche. El objetivo es que la siguiente propiedad por rack cueste **una fila**, no un
lote. Ese costo es un invariante con prueba (U-01, P-L03-01).

**Alcance.**
1. **Una fila por propiedad.** El catálogo del Selectivo es la única fuente de todo lo que hoy se repite en tablas sueltas (§2.1).
2. **Lector y escritor** puros de Application, con los productos como argumento (§2.2).
3. **Dominio** exhaustivo que falla cerrado, con una sola tabla de textos (§4.4).
4. **Validador antes/después** puro, que compone a los dueños de cada regla (§8).
5. **Aviso de alturas** de cabecera, no bloqueante, en todos los caminos de escritura de la ventana (§8.3).
6. **Vincular desde el borrador** en un rack nuevo y en «Duplicar» (§§4.2, 6.3).
7. **Primer consumidor** (CD-L03-36): saque del tope, longitud del desviador y primer nivel del desviador, en el panel de seguridad de la
   ventana (§4.3).
8. **Batería de contrato** que recorre todas las filas por todas las rutas (§13).

**No-objetivos.**
- Vínculos por fondo, frente, celda, poste o elemento (U2). Plantillas de biblioteca con vínculos (U3, con su ADR).
- Otras medidas: ancho y cantidad de parrillas, escala de texto, número de fondos, `FloorBeamRise`, y las de I-75 (barandal, larguero trasero).
- Variables que no sean longitudes. Dinámico, Push Back, Cama y Cantiléver.
- Funciones nuevas en el editor clásico o en la ventana clásica de variables (ADR-0052). Corregir X-L02-1.
- Una guarda de alturas: es aviso y nunca bloquea (ADR-0032 D9, CD-L03-23).
- Cambiar el ámbito o el disparo de `RegistryCommit` (V3 §8), la colocación de vistas de I-55, el esquema o los DTO persistidos.
- Cambiar `IsValidEvenAbove8`, los centinelas heredados o el plano del tope y del desviador, que comparten Dinámico y Push Back.

## 2. Autoridades

| Dato | Autoridad única |
|---|---|
| Qué propiedades se vinculan y todo lo que se dice de ellas | El catálogo cerrado `SelectiveLinkedProperties`, una fila por propiedad (§2.1) |
| Juicio de un valor | `LinkedPropertyDomains`, por el dominio de la fila (§4.4) |
| Qué selección de seguridad gobierna | `SelectiveSafetyFamilies` (`A/Systems/Selective/SelectiveSafetyFamilies.cs:37-61`): gana la primera guardada. Sin cambio |
| Leer y escribir el valor de una fila | El lector y escritor de §2.2. Nadie más llama a los accesores de la fila |
| Efectivo | `SelectiveEffectiveDesignResolver`. Sigue siendo el único; recibe el contexto |
| Fuente persistida | `PropertyValues` guarda la fuente (`VariableId` o expresión). El literal vive en su campo tipado (AR-L03-04) |
| Medio frente que cabe | `SelectiveSegmentFit`, a través de `SelectiveSplitFitGuard`. Sin cambio |
| Altura de cabecera | `SelectiveCabeceraHeightReview` (ADR-0032 D9). Criterios sin cambio |
| Claro del desviador | `SelectiveDesviadorPlan.ClearanceIssue`. Sin cambio |
| Defectos antes y después de un cambio | El validador de §8: compone a los tres anteriores y no tiene criterios numéricos propios |
| Veredicto de salida | `RackOutputVerdict` (ADR-0054 D4). El validador nunca compone un `RackOutputDecision` |
| Aplicabilidad «solo formado» | `SelectiveFormedOnlyBinding`, solo para el peralte. Sin cambio |
| Documento de un rack nuevo con vínculos | Una función de Application (§6.3). La ventana y el Plugin lo transportan como texto opaco |

### 2.1 La fila

Solo datos y accesores mecánicos (I-48 R-02). Sin callbacks de negocio, sin servicios, sin WPF, sin predicado de aplicabilidad (CD-I74-04).

| Dato de la fila | Sustituye hoy a |
|---|---|
| Token y tipo de variable | — (igual) |
| Nombre, formas con artículo, posesiva e indefinida, género, orden en los textos | `SelectiveLinkedPropertyLabels` |
| Campo de la ventana: clave, etiqueta corta, unidad, nota y orden | `LinkableFields` (`U/VentanaRackCad/SelectiveEditorViewModel.cs:654-668`) |
| Dominio | igual, con un valor más (§4.4) |
| Encaje, opcional: orden, nombre corto y causa | `InputEntries` (`A/VentanaRackCad/SelectiveSplitFitGuard.cs:105-111`) |
| Destino: **rack** o **familia** con su clave de tipo | los cuatro accesores actuales (`SelectiveLinkedProperties.cs:61-64`) |
| Accesores del destino: crudo del documento (`double?`) y valor del diseño | `ValueOf` / `PutValue` (`A/VentanaRackCad/SelectiveDraftEditor.AllPosts.cs:163-180`) |
| Respaldo heredado, solo en familia | 3.0 y 18, hoy en `SelectiveSafetyDefaults` (la fila lo cita, no lo copia) |

- Las tablas de la derecha **se derivan** del catálogo o desaparecen. `SelectiveLinkedPropertyLabels` e `Inputs` quedan como vistas de solo
  lectura, con el mismo contenido y orden.
- El token vive en la fila. `ProjectPropertyIds` conserva sus tres constantes, que nombran el clásico y la regla de formado.
- El destino es una unión cerrada de dos casos. Un tercero (fondo, celda) es U2, con su Proposal.

**Las seis filas.** Las tres primeras son las de hoy, sin cambio de contenido.

| Token | Nombre · etiqueta corta · clave | Dominio | Destino · respaldo | Encaje |
|---|---|---|---|---|
| `selective.verticalClearance` | Holgura vertical · — · `clearance` | `>= 0` | rack | no |
| `selective.palletTolerance` | Holgura horizontal · — · `tolerance` | `>= 0` | rack | 2.º, causa de hoy |
| `selective.postPeralte` | Peralte del poste · — · `peralte` | `> 0` | rack | 1.º, causa de hoy |
| `selective.safety.topeSaque` | Saque del tope · Saque · `saque` | `> 0` | tope · 3.0 | no |
| `selective.safety.desviadorLongitud` | Longitud del desviador · Longitud · `length` | entero par `> 8` | desviador · 18 | no |
| `selective.safety.desviadorPrimerNivel` | Primer nivel del desviador · la de hoy · `first` | entero par `> 8` | desviador · 18 | no |

### 2.2 El contexto, el lector y el escritor

- **Contexto** (`SelectiveLinkedContext`, orientativo). Un valor inmutable: el catálogo de propiedades y los productos, o «no disponibles».
  - La fábrica de producción usa siempre `SelectiveLinkedProperties.All`. Un conjunto sintético solo entra por un constructor interno, para
    pruebas, como ya hace `ResolveWith` (I-48 V4-R02).
  - Cada operación usa **un** contexto: el plan y su escritura no mezclan dos cargas de productos.
  - Es un dato que se pasa. No es un servicio ni un registro que se consulte (I-48 R-02).
- **Lector.** Recibe documento o diseño, fila y contexto. Devuelve un estado, nunca un número suelto:

| Estado | Cuándo | Qué trae |
|---|---|---|
| **Valor** | destino rack; o familia presente y crudo dentro del dominio | el valor |
| **Centinela** | familia presente y crudo vacío o fuera del dominio | el crudo y el respaldo, que es el que dibuja (3.0 o 18) |
| **Familia ausente** | productos utilizables y ninguna selección de esa familia | nada; es un estado **observado** |
| **Productos no disponibles** | sin productos, o sin ninguna variante de ese tipo | nada; no se afirma «ausente» |

- «Centinela» sale de una sola regla: si el dominio admite el crudo, gobierna el crudo; si no, el respaldo de la fila. Es lo que hace hoy el
  dibujo (`A/Persistence/SafetySelectionDocuments.cs:71, 124-127`; `SelectiveTopePlacement.cs:30-31`; `SelectiveDesviadorPlan.cs:325-326`).
- El **vínculo inválido** no es un estado del lector. Lo diagnostica la inspección (`BindingInspection`), que gana dos resultados:
  - **sin destino**: hay entrada y la familia está ausente. Reparable: se retira la entrada y no se toca nada más;
  - **sin productos**: no se puede juzgar. Ni sano ni reparable.
- **Escritor.** Escribe solo en la selección que gobierna. Con «ausente» o «no disponibles» devuelve un rechazo. **Nunca** crea una selección,
  redirige a otra ni descarta la entrada en silencio (AR-L03-01, AR-L03-06).
- La presencia del campo en el DTO no acredita la familia: toda selección persiste `TopeSaque` y los `Desviador*` (Discovery R2-5).

### 2.3 Cómo llega el contexto

Tabla medida en Discovery R3-4 (18 llamadas en 9 archivos). Destino:

| Consumidor | De dónde sale el contexto | Sin productos |
|---|---|---|
| Ventana y puerta (`RackCadRackDoor`, borrador) | la ventana ya tiene su catálogo; las órdenes lo cargan antes de abrir, no después | rack con vínculo de familia: no abre, con causa |
| Clásico (`P/RackSelectivoCommands.cs`) | la carga de `:176, 320` sube antes de `:168, 311` y `:77` | igual |
| Variables: `PlanWrite`, vista previa, ventana clásica de variables | la orden lo carga; la vista previa usa el de la ventana | el rack afectado con vínculo de familia bloquea el lote |
| «Actualizar todo» | el que ya carga para el Selectivo, también para la fase de Variables | igual |
| `RegistryCommit` | el del ejecutor, hoy ya presente | igual; el ámbito y `MissingCatalogText` no cambian |
| Métricas (`RackMetricRequest`) | el de la petición | `CatalogUnavailable`, no un fallo de efectivo |
| BOM y proyección | el que ya reciben | el BOM aborta el total con causa (ADR-0034 §10) |
| `SelectiveLibraryExport` | argumento | no exporta |

**Un rack sin entradas de familia no nota nada**: con o sin productos, cada camino hace lo de hoy (U-06).

**Transición de firmas.** Hay unas 500 llamadas en pruebas (Discovery R3-4). Las firmas actuales quedan como sobrecargas que equivalen a «sin
productos». Una **guarda de fuente** prohíbe usarlas en `src/`, con una lista cerrada y vacía al cerrar G1. Esa guarda es también la que
detecta RACKCABECERATIPO cuando I-75 y U1 se encuentren (§15).

## 3. Persistencia

- **Sin esquema, DTO ni campos nuevos.** Tres tokens nuevos en `PropertyValues`. La línea sube como hoy al vincular (`ResolveWriteVersion`).
- **Literal congelado, con vínculo: se conserva crudo.** `WithDesign` lo copia a la selección que gobierna, por el lector. Hoy el reconciliador
  escribe siempre el literal que declara el editor (`LinkedPropertyReconciler.cs:312`). En una fila de familia, un estado final igual al
  observado **no reescribe** el campo. Si no, abrir y guardar cambiaría un 10.5 heredado por 18.
- **Literal sin vínculo: se guarda como hoy.** Un campo vacío o `<= 0` ya se normaliza a su respaldo al pasar por el diseño
  (`SafetySelectionDocuments.cs:71, 124-127`). U1 no lo cambia.
- Una entrada persistida nunca se pierde en silencio: se conserva, se retira por un gesto con aviso, o la escritura se rechaza.
- **RackCad anterior** que lea un token nuevo: `UnknownPropertyId`, no abre y lo dice. Es la conducta de hoy ante un token que no conoce.
- Ids de rack, nombres, vistas y registro de variables: sin cambio.

## 4. Comportamiento observable

### 4.1 Ventana, rack abierto del dibujo

- Las tres propiedades de hoy se comportan igual: mismos campos, textos, orden, pistas y rechazos. Cambia su origen, no su conducta.
- **Campo genérico.** Donde el editor dibuja un campo cuya clave está en el catálogo, pone el campo vinculable de esa fila. Una fila nueva sin
  sitio asignado cae en un grupo por defecto, al final de «Lo esencial».
- Un cambio aceptado que deja una cabecera personalizada baja muestra un aviso en la barra del editor. No bloquea (§8.3).

### 4.2 Ventana, rack nuevo y «Duplicar»

- Al crear el borrador, la ventana pide el registro de variables con la orden que ya existe (RACKVARIABLESLEER) y crea el editor con la
  respuesta. No hay orden nueva. La petición lleva un dato opcional para no recorrer los racks del dibujo.
- Con registro utilizable, los campos vinculables son los de un rack del dibujo: literal, `=Variable`, fórmula, desvincular.
- Sin puerta, sin dibujo, con otra orden en curso o con un registro que no se puede usar: el editor nace con campos literales, como hoy, y lo
  dice. El tipo de cada campo es fijo durante la vida del editor (regla de I-73): para vincular, se crea otro borrador o se inserta.
- **«Duplicar» conserva los vínculos.** La copia lleva el diseño, los estados finales y su base. Cada copia tiene su propio mapa: cambiar o
  desvincular en una no toca la otra (ADR-0034 §12, ADR-0043 P24.8).
  - Los vínculos de la copia se acreditan con el registro recién leído. Si un efectivo cambió, la copia nace con el nuevo y lo dice.
  - Si el original tiene vínculos y no se pueden leer o acreditar, **no se duplica** y se dice por qué. No se degrada a literal en silencio.
  - El texto vivo sigue igual: se copia lo comprometido.
- **Plantilla de biblioteca**: sin cambio. Literal, con sus avisos de hoy. Es U3.
- Después de insertar, el mismo editor sigue siendo vinculable. `LinkLaterText` queda solo para los casos literales de arriba.

### 4.3 Panel de seguridad de la ventana (Selectivo)

- «Saque», «Longitud» y «Primer nivel sobre el primer troquel» pasan a ser el campo vinculable genérico, en su sitio, con su etiqueta, unidad
  y nota. Solo en el Selectivo: Dinámico y Push Back usan el mismo panel y conservan su campo literal.
- Los tres campos existen solo si la familia está. Si el tope o el desviador se añade en este borrador, se puede vincular antes de escribir:
  la observación dice «ausente», no «sin dato» (CD-L03-46).
- **Cambiar la variante** conserva la selección y, con ella, el vínculo.
- **Quitar el elemento** quita su vínculo (CD-L03-24). La pregunta que ya hace el panel lista lo que se pierde; se le añade «el vínculo del
  saque a «X»». «Descartar» lo recupera. Volver a poner el elemento da valores por defecto, sin vínculo.
- El campo muestra el valor que dibuja. Con un literal heredado de 10.5 en el desviador muestra 18, como hoy. Si el usuario no lo toca, el
  documento conserva 10.5.

### 4.4 Dominio

`LinkedPropertyDomain` gana un valor: **entero par mayor de 8**. Hoy `Accepts` termina en un ternario y el tercer valor se juzgaría como `> 0`
(`A/ProjectVariables/LinkedPropertyDomains.cs:28-45`).

| Dominio | Admite |
|---|---|
| `Positive` | finito y `> 0` |
| `NonNegative` | finito y `>= 0` |
| `EvenIntegerAbove8` | finito y `SelectiveDesviadorPlan.IsValidEvenAbove8(valor)`, sin cambiarlo: umbral `> 8` y tolerancia `1e-6` |
| cualquier otro | **nunca admite** |

- Decisión exhaustiva, sin caso por defecto que admita. Una propiedad sin fila no tiene dominio: no cae a `Positive`, como hoy (`:42-45`).
- Una sola tabla de textos sustituye los tres binarios (`LinkedPropertyEditSession.cs:597`, `SelectiveDraftEditor.AllPosts.cs:237`,
  `SelectiveLinkedFieldItem.cs:372`). Los textos de los dos dominios actuales no cambian.
- El valor aceptado se aplica **sin redondear**. 18.0000005 entra tal cual.
- Se aplica igual a una referencia, al resultado de una fórmula y a un vínculo ya persistido. Un **operando** fuera del dominio sigue siendo
  válido dentro de una fórmula: `=X+10` con X = 2 da 12 y entra.
- El respaldo a 18 sigue siendo solo del **literal heredado**. Un vínculo que da 10.5 es un vínculo inválido, se diagnostica y **no dibuja 18**.
- El tipo `Length` no cambia.

### 4.5 A mano y por variable, la misma regla (CD-L03-23)

| Propiedad | A mano en la ventana: bloquea | A mano: avisa | Por variable: bloquea | Por variable: avisa |
|---|---|---|---|---|
| Holgura vertical | dominio | alturas (nuevo) | dominio | alturas (nuevo) |
| Holgura horizontal | dominio, medio frente | — | igual | — |
| Peralte del poste | dominio, medio frente, solo formado | — | igual | — |
| Saque del tope | dominio | — | dominio | — |
| Longitud del desviador | dominio | claro entre niveles (hoy) | dominio | claro entre niveles (nuevo) |
| Primer nivel del desviador | dominio | claro entre niveles (hoy) | dominio | claro entre niveles (nuevo) |

«Solo formado» sigue como está: ningún plan vincula el peralte en un rack estructural. Las reglas de larguero y separador estructural no
dependen de ninguna de las seis propiedades y siguen en su sitio.

### 4.6 Variables, «Actualizar todo», BOM

- Un cambio de variable redibuja los racks que usan cualquiera de las seis propiedades, en la transacción única de hoy.
- La respuesta puede llevar avisos por rack. La vista previa dice los mismos, en condicional («Si aplicas…»).
- Eliminar una variable materializa su último valor en la selección que gobierna.
- BOM: saque, longitud y primer nivel salen del efectivo. Un vínculo que no resuelve aborta el total con causa.

## 5. Semántica de fallo

| Caso | Resultado |
|---|---|
| Efectivo vinculado fuera del dominio | Rechazo en el campo. Persistido: vínculo roto reparable, con su dominio en el texto. Nunca se dibuja el respaldo |
| Entrada persistida sin destino (se quitó la familia por otra vía, o su variante salió del catálogo de productos) | El rack no abre ni se mide. Diagnóstico: «El vínculo de «Saque del tope» no tiene a qué aplicarse: el rack no tiene tope». Se repara retirando la entrada |
| Vínculo de familia y productos no disponibles | Falla cerrado en todos los caminos: «No se pudo leer el catálogo de productos». No se ofrece reparar |
| Familia ausente y sin entrada | Se omite. No es un error ni un diagnóstico |
| Escribir en una familia ausente | Rechazo. No se crea la selección |
| Dominio desconocido para esta versión | No admite ningún valor |
| Aviso de alturas o de claro que no se puede calcular | Se escribe. El aviso dice «No se pudo comprobar…» |
| Escritura rechazada | Registro, vistas y estado confirmado del borrador intactos. Su aviso no se muestra como confirmado |
| Rack nuevo con vínculos y registro que cambió o no se puede usar | No se inserta ninguna vista, con la causa |
| Rack nuevo insertado y confirmación que no cuadra | «Insertado y sin confirmar», como hoy ante una confirmación fallida |
| El clásico cambia o quita algo vinculado que no gestiona | Rechazo de toda la escritura, con la remisión de hoy a la ventana |

## 6. Ventana: observación, puerta e inserción

### 6.1 Observación y R0..R3

- La observación de apertura tiene **una entrada por cada fila**. Para una familia puede ser «ausente» (hoy la entrada se omite,
  `A/Systems/Selective/SelectiveOpeningObservation.cs:60-67`).
- **R0.** Un rack del dibujo exige observación, como hoy. Un rack nuevo no la tiene: lo decide §6.3.
- **R1/R2 (pertinencia).** Igual para todas las filas. «Ausente» solo es igual a «ausente». Si el dibujo ganó o perdió la familia desde la
  apertura y la propiedad es pertinente, el borrador está anticuado.
- **R3.** El encaje por `Inputs`, sin cambio. Se le añaden los avisos, que no deciden.
- **Estados finales.** Una familia ausente en el borrador se declara «ausente». Si la base tenía entrada, se retira con el elemento.

### 6.2 El borrador

- Los valores por rack de las filas viven en un solo portador, y se leen y escriben con el lector y el escritor. `PostPeralte`,
  `PalletTolerance` y `VerticalClearance` delegan en él.
- La admisión y `SetLinkedSource` siguen siendo atómicos por propiedad. Las dos recorren filas, sin ramas por nombre.

### 6.3 Inserción de un rack nuevo (condición 5; contiene C-R3-1)

**Sin vínculos, el camino de hoy, byte a byte**: mismo plan, sin documento adjunto, mismo JSON. El clásico y la biblioteca clásica solo usan
este.

**Con vínculos:**
1. **Releer y acreditar.** La orden lee el registro y los productos **antes** de planificar. Hoy lee el registro después de colocar
   (`P/VentanaRackCad/RackCadRackDoorCommands.cs:566-572`).
2. **Decidir** (`PlanNewRack`, en Application). Rechaza entero si:
   - el registro no se puede usar;
   - un vínculo no resuelve, o su efectivo no es el que el borrador mostraba;
   - el candidato incumple una regla que bloquea a mano y no necesita anterior: dominio, solo formado, sistema que no se resuelve;
   - o falla alguna comprobación de hoy: petición, identidad, vistas dibujables.

   El encaje de los medios frentes necesita un anterior, y aquí no se inventa uno (AR-L03-02). Lo cubre la paridad: el efectivo acreditado es el
   del borrador, que ya pasó la guarda en cada edición. Un defecto histórico copiado con «Duplicar» no bloquea, igual que hoy a mano.

   Un rack nuevo no se puede cerrar y reabrir para ponerse al día. Por eso, si el rechazo es por un efectivo que cambió, la respuesta trae
   las opciones releídas: el editor las renueva, muestra el valor nuevo y lo dice. El usuario vuelve a insertar; nada se escribe solo.
3. **Documento.** Application genera **un** documento: diseño, estados finales y entradas, por el mismo reconciliador que usa un rack del
   dibujo. El literal congelado es el comprometido en el campo. Viaja como texto opaco en la petición, igual que Dinámico con
   `SourceDesignJson`.
4. **Sello.** El nombre definitivo se decide en el despacho (I-60). Una función de Application pone Id y nombre, y no cambia nada más.
5. **Colocación.** Todas las vistas llevan ese documento, byte a byte. El dibujo sale del efectivo acreditado.
6. **Confirmación.** Se releen vistas y registro. `ConfirmSelectiveInsertion` confirma si:
   - hay al menos una vista, una sola autoridad y apertura, como hoy;
   - la autoridad releída es el documento que se selló;
   - cada estado leído es el final que se envió, incluido «ausente».
   Sin vínculos, la regla es la de hoy: todos literales.

**C-R3-1: qué significa «acreditada en una sola transacción».**
- I-55 coloca cada vista con su propia transacción y prohíbe una externa (`INV-TX-1`; `P/Views/RackViewBatchDriver.cs:52-53`). El usuario
  puede pulsar Esc a mitad y conservar las vistas ya colocadas.
- Esta V1 propone: **una acreditación y un documento**, en una sola orden, antes de la primera vista. La inserción no escribe el registro ni
  ningún otro rack, así que no hay un estado intermedio incoherente: cada vista colocada es completa y lleva la misma autoridad.
- ADR-0034 §7 exige una transacción para la **propagación**, que escribe registro, geometría y payloads a la vez. Eso no cambia.
- La re-acreditación de I-48 V8-R01 se cumple con el paso 1, en la misma orden, más la relectura del paso 6.
- Alternativa descartada: sustituir la inserción de I-55 por una transacción única. Cambia una fundación de otra iniciativa y no cabe en U1.

### 6.4 Portadores del aviso

| Camino | Anterior | Candidato | Dónde lo ve el usuario |
|---|---|---|---|
| Edición en el borrador | sistema resuelto antes de la edición | el resuelto después | barra del editor |
| Actualizar, Insertar vista | el documento **releído** del dibujo, con el registro releído | el diseño que se escribe | respuesta de la orden (`RackDesignWritten`) |
| Insertar rack nuevo | no hay; se juzga el candidato solo | el efectivo acreditado | respuesta de la orden |
| Variables | el documento del consumidor con el registro **base**; `A₀` si se repara | `E` del plan | respuesta (`VariablesDoorWritten`) |
| Vista previa de Variables | igual, con lo leído | igual | fila del rack, en condicional |
| «Actualizar todo» | el de cada fase | el de cada fase | `UpdateAllApplied.Warning`, que ya existe |

- Los miembros nuevos de las respuestas son opcionales y van al final.
- El aviso se calcula una vez por plan, bajo el bloqueo del documento que ya se toma, con el mismo contexto. Si se vuelve a planificar, se
  vuelve a calcular (AR-L03-05).
- La ventana clásica de variables y el clásico no ganan aviso (ADR-0052).

## 7. Clásico

| Caso, en un rack con tope o desviador vinculado | Qué hace el clásico |
|---|---|
| Abrir con RACKEDITAR | abre con los **efectivos**; no ofrece ni muestra el vínculo |
| Guardar sin tocar, o tocando otra cosa | conserva el vínculo y el literal congelado (`v == e` exacto, `LinkedPropertyReconciler.cs:237-262`) |
| Cambiar de variante dentro de la familia | igual: el valor no cambió |
| Cambiar el saque, la longitud o el primer nivel | rechaza toda la escritura y remite a la ventana RackCad, con el texto de hoy |
| Quitar el tope o el desviador | lo mismo: rechaza. No retira el vínculo en silencio |
| Sin productos | no abre el rack, con causa |

- No cambia ningún archivo `RackSelectiveWindow*` ni `SelectiveSafetyWindow.cs`. `BoxValueProperties` no gana filas: la caja del clásico
  muestra estas medidas completas (INFERENCE; lo comprueba P-L03-27).
- Rack nuevo desde el clásico: literal, como hoy.

## 8. Validador, propagación y aviso

### 8.1 El validador antes/después

Función pura de Application: `(anterior opcional, candidato, propiedades cuyo efectivo cambió, contexto) → hallazgos`.

| Regla | Dueño | Severidad | Se informa cuando |
|---|---|---|---|
| Medio frente que cabía y deja de caber | `SelectiveSplitFitGuard` → `SelectiveSegmentFit` | **bloqueo** | cambia el efectivo exacto de una fila con encaje |
| Valor fuera del dominio | `LinkedPropertyDomains` | **bloqueo** | siempre; no depende del anterior |
| Cabecera personalizada baja o distinta | `SelectiveCabeceraHeightReview` | aviso | el hallazgo es nuevo o peor (§8.3) |
| Claro entre desviadores menor que su longitud | `SelectiveDesviadorPlan.ClearanceIssue` | aviso | el hallazgo es nuevo o peor |

- Cada hallazgo lleva regla, lugar (fondo, frente, poste o nivel), propiedad, severidad, si es nuevo, y el texto de su dueño.
- **No tiene criterios numéricos propios.** Compara por regla y lugar lo que dicen los dueños.
- **No crea bloqueos que la mano no tenga** (§4.5). Qué es bloqueo y qué es aviso lo dice esta tabla; el llamador no lo elige.
- **No compone `RackOutputDecision`** ni consulta `RackOutputVerdict`. Son dos fronteras (AR-L03-03): esta decide si se **escribe**; la de
  ADR-0054 D4, si un rack puede **salir** a BOM, cotización o dibujo.
- El mismo contexto mide el anterior y el candidato.

**Los cuatro invariantes de CD-I74-05 (según V3 §11) se conservan:** `SelectiveSegmentFit` es el único dueño del encaje; se compara anterior
contra candidato; un defecto histórico ajeno no bloquea; uno que deja de caber rechaza la operación entera.

Lo usan la ventana (admisión y recomposición), la puerta (R3), la inserción (§6.3) y `RegistryCommit`.

### 8.2 `RegistryCommit`

- **Ámbito y disparo, sin cambio** (V3 §8): racks con la entrada de alguna propiedad con encaje, y cambio exacto de su efectivo. Un rack con
  solo la holgura vertical sigue fuera. `RegistryCommitAccreditationTests.cs:508-522` no cambia.
- Llama al validador solo para las reglas de bloqueo de ese ámbito. Los pasos, `A₀`, `SameFit` y los textos quedan iguales.
- `A₀` sigue siendo solo para la reparación.

### 8.3 El aviso de alturas

- **Qué mira:** cada cabecera personalizada **efectiva del sistema resuelto** (`SelectiveCabeceraAuthority.UsableCustomAt`), en todos los
  fondos. Así cubre también una receta que venga de una «cabecera tipo» (I-75, §15).
- **Severidades: las dos**, `Severe` e `Informative`. ADR-0032 D9 avisa cuando la altura **difiere** de la resuelta, no solo cuando queda
  baja; avisar solo de la severa sería menos que la regla vigente a mano.
- **Solo lo nuevo o peor**, por (fondo, poste):
  - no había hallazgo y ahora sí;
  - pasa de informativa a severa;
  - ya era severa y le falta más altura que antes, por encima de la tolerancia de 0.5 in de la propia revisión.
  Una informativa que sigue siendo informativa no se repite.
- **Un solo mensaje por rack.** Se agrupa por altura de cabecera y severidad, las severas primero, hasta seis lugares y «y N más».
- **Disparo:** cambia el efectivo exacto de alguna fila o, en una edición a mano, cambia el sistema resuelto. Sin cambio, no hay aviso.
- **Nunca bloquea ni entra en el ámbito** de `RegistryCommit`.
- Sin productos, o si el anterior no se puede acreditar: «No se pudo comprobar la altura de las cabeceras.»

## 9. Contratos que cambian (M-05) y Consumes / Extends / Introduces

**M-05:**
- `SelectiveLinkedPropertyDescriptor`: gana los datos de §2.1. Los accesores pasan a un destino (rack o familia).
- `LinkedPropertyDomain`: un valor más. `LinkedPropertyDomains`: juicio exhaustivo y tabla de textos.
- Resolutor efectivo, reconciliador, preflight, lote, apertura, observación, `WithDesign` y exportación: forma con contexto. La forma sin él
  queda como «sin productos» y no se usa en `src/`.
- `SelectiveEffectiveOutcome`: dos resultados al final, «sin destino» y «sin productos». Los valores 1 a 6 no se mueven.
- `LinkedPropertyInspection`: los dos resultados equivalentes.
- Observación y estados finales: «ausente» es un estado.
- `SelectiveApplyPlan`, `RackDesignWritten`, `SelectiveNewRackPlan`, `VariablesWritePlan`, `VariablesDoorWritten`: avisos opcionales al final.
- `PlanNewRack` y `ConfirmSelectiveInsertion`: reciben registro, contexto y lo enviado.
- `SelectiveInsertionRequest` y `NewRackRequest`: documento opaco opcional. Nulo = hoy.
- `VariablesDoorRequest`: dato opcional para leer solo el registro.

**Consumes:** I-74 Lote 01 (V5) y Lote 02 (V3, desde su rama, decisiones §§11-12); I-47/ADR-0034; I-48; I-49/ADR-0043; I-43/ADR-0032 D9;
I-55/ADR-0042 (colocación); I-60 (nombre); I-64/ADR-0052; I-72/ADR-0054 D4.

**Extends:**
- Linked Properties: la fila completa, el destino «familia» y el contexto.
- La extensión del Lote 02: U1 **reemplaza** su punto de extensión (etiqueta, `ValueOf`/`PutValue`, `LinkableFields`, `Inputs`) por la fila.
- La inserción de la ventana: documento opaco para el Selectivo, como ya existe en Dinámico.

**Introduces:** el validador antes/después del Selectivo, entrada propia en FOUNDATIONS. No es multisistema (CD-L03-17).

**FOUNDATIONS, antes de READY-04** (AR-L03-04):
- corregir Linked Properties: literal en su campo tipado y mapa con la fuente;
- Lote 01 integrado en `50bac487`;
- entrada de I-49, citando el consenso correctivo y ADR-0043;
- reescribir la entrada del Lote 02 con el punto de extensión nuevo, **sin darlo por integrado** hasta que lo esté.

## 10. Materialidad y EXP

| M | | Razón |
|---|---|---|
| M-01 | sí | autoridad nueva de defectos antes/después; la fila absorbe cuatro tablas; el dominio del desviador deja de juzgarse solo en la UI |
| M-02 | sí | un rack nuevo nace con mapa; tres tokens persistidos |
| M-03 | sí | vincular desde el borrador y al duplicar; tres campos; avisos |
| M-04 | sí | vínculo sin destino, sin productos, dominio exhaustivo, aviso que no se pudo comprobar |
| M-05 | sí | §9; incluye el resolutor (CD-L03-50) |
| M-06 | sí | la fila y el contexto como punto de extensión |
| M-07 | sí | FOUNDATIONS y guías |
| M-08 | sí | §11 |

**EXP:**

| EXP | Estado |
|---|---|
| 01 | C-R2-1 y C-R2-2 cerradas por acuerdo (decisiones §12). **C-R3-1 y C-R3-2 abiertas** |
| 02, 06 | cerradas: tabla de reglas y centinelas (R1-5, R1-6, R2-5) |
| 03 | sin activar en U1: el camino del clásico y el de biblioteca están medidos (R1-2, §7) |
| 04 | tabla entregada (R3-4) |
| 05 | «un vínculo nunca pasa a otro elemento» es U2; en U1 lo cubre «gana la primera» (P-L03-06) |
| 07 | tabla entregada (R3-3); regla en §15 |
| 08 | «Duplicar» pierde vínculos: se corrige aquí |
| 09 | cerrada |

## 11. Freeze delta normativo (M-08 completo, condición 6)

Lo que esta unidad cambia. Lo que la tabla no nombra sigue vigente.

| Fuente | Texto vigente (resumen) | Pasa a |
|---|---|---|
| **I-48 R-02** (`I-48-proposal-v2.md:120-151`) | Catálogo del Selectivo, cerrado, inmutable, en Application. El descriptor expone PropertyId, VariableType y accesores authored y effective. Sin registro, reflexión, configuración, servicios, callbacks generales de negocio, WPF, AutoCAD ni fórmulas | Se mantiene entero. El descriptor expone **además datos**: nombre y formas, campo, dominio, encaje con su causa y destino (rack o clave de familia, con su respaldo). Los accesores pueden recibir la selección que **otro** localizó. Ningún dato ejecuta una regla |
| **V5 §2** (`I-74-proposal-v5.md:39`) | El descriptor sigue mecánico y sin reglas | Igual. El destino es dato, no regla |
| **CD-I74-04** (`decisions/I-74.md:43`) | Peralte vinculable solo en formado, acotado, sin framework de aplicabilidad ni reglas en el descriptor | Se mantiene. Se aclara: la **clave de familia** no es una regla de aplicabilidad. Dice dónde vive el dato; si la familia está, lo responde `SelectiveSafetyFamilies` |
| **CD-I74-05**, según V3 §11 | La guarda cubre `Inputs`; `SelectiveSegmentFit` único dueño; anterior contra candidato; sin defectos ajenos; rechazo total | Los cuatro invariantes, iguales. La guarda es una de las reglas que compone el validador, e `Inputs` sale de las filas con encaje |
| **CD-I74-08** (`decisions/I-74.md:47`) | Vincular después de la primera inserción; ninguna expresión que se pierda al insertar; comunicar la limitación; la creación paramétrica queda pendiente | Se vincula **desde el borrador** en un rack nuevo y en «Duplicar» (CD-L03-01). «Ninguna expresión que se pierda al insertar» sigue y es U-13. La limitación solo se comunica cuando el registro no se pudo leer y en plantillas |
| **V5 §1**, no-objetivos | Vincular un rack no insertado | Retirado: es alcance de U1 |
| **V5 §3** (`:74`) | «Duplicar» del borrador nace sin vínculo y con el efectivo como literal | La copia conserva cada vínculo, propio |
| **V5 §4** (`:109-111`) | Rack nuevo y «Duplicar», solo literal; tras la primera inserción, el mismo editor sigue solo literal | Vinculables si el registro se leyó al crear el borrador; tras insertar, siguen igual |
| **V5 §6.1, R0** (`:218`) | Un rack nuevo no tiene observación y solo admite finales literales; `PlanNewRack` rechaza lo demás | Un rack nuevo no tiene observación. `PlanNewRack` admite finales vinculados que se acreditan contra el registro releído y cuyo efectivo es el del borrador; si no, rechaza entero |
| **V5 §6.1, observación** | Una propiedad sin estado se omite | Cada fila tiene su entrada; una familia puede estar «ausente» |
| **V5 §6.2** (`:263`) | «Duplicar»: la copia nace sin vínculos | La copia lleva diseño, estados finales y base |
| **V5 §6.3** (`:294, 333`) | La primera inserción se confirma con vista colocada, autoridad única, apertura y **todos los estados literales** | «… y los estados leídos son los finales enviados, con la autoridad igual al documento que se selló». Sin vínculos, sigue siendo todos literales |
| **V5 I-01** (`:510`) | Una sola entrada nueva en el catálogo; descriptor mecánico | Tres filas más; el descriptor sigue mecánico y sin reglas |
| **V5 I-10** (`:519`) | «Duplicar» de la ventana exporta el efectivo, como la biblioteca | «Duplicar» conserva token, fuente y literal, como RACKDUPLICAR. La biblioteca no cambia |
| **V5 I-15** (`:524`) | El clásico: propiedad no declarada con `v == e` exacto; `R(e)` solo para el peralte; si no, rechazo | Igual, y vale para las filas de familia. Retirar la familia de una propiedad vinculada cuenta como cambio: rechazo |
| **V5 I-13** (`:522`) | Un rack no insertado, o insertado en el mismo editor, no se vincula; `PlanNewRack` rechaza lo no literal | U-12, U-13 y U-14 |
| **V3 §1**, no-objetivo (`I-74-L02-proposal-v3.md:45`) | Una guarda de alturas para la holgura vertical | Sigue sin haber **guarda**. Hay **aviso** (§8.3) |
| **V3 §1**, no-objetivo (`:46`) | Vincular un rack no insertado | Retirado |
| **V3 §2**, tablas | `LinkableFields`, etiquetas, `ValueOf`/`PutValue` e `Inputs` son cuatro autoridades | Una: la fila. Las que quedan son vistas derivadas |
| **V3 §4.2** (`:134-140`) | Rack nuevo, «Duplicar» y plantilla: campo literal de respaldo con `LinkLaterText` | Solo para plantilla y para un registro que no se pudo leer |
| **V3 §4.4** | Dos dominios | Tres, con juicio exhaustivo |
| **V3 §4.6** (`:198`) | «La holgura vertical no entra en el encaje: no dispara nada (D-L02-05)» | «La holgura vertical no dispara la guarda de encaje. Si cambia su efectivo, se revisan las alturas de cabecera y se avisa conforme a D9, sin bloquear la escritura» (AR-L03-05, literal) |
| **V3 §8**, ámbito y disparo | Por entrada y por efectivo de `Inputs` | **No cambia** |
| **V3 L-01** | El catálogo no gana entradas; el descriptor gana solo `Domain`; tres tablas cubren el catálogo | U-01 y U-02: seis filas y ninguna tabla paralela |
| **V3 L-04** | Rechazo por encaje en borrador, R3 y `RegistryCommit` | Igual. En un rack nuevo lo cubre la guarda del borrador más la paridad del efectivo (§6.3) |
| **V3 L-08** | El Plugin no cambia | Retirado para U1: las órdenes cargan el contexto y transportan documento y avisos |
| **Decisión 12 de I-64** | La ventana no ofrece «=Variable» | Superada para todo lo vinculable de U1, incluido el panel de seguridad y los racks nuevos |
| **ADR-0032 D9** | Se avisa, no se corrige | **No cambia.** El aviso corre también cuando la altura resuelta cambia sin tocar la cabecera |
| **ADR-0034 §7** | Propagación en una transacción | **No cambia.** C-R3-1 fija que la inserción no es propagación |
| **I-55 `INV-TX-1`** | Sin transacción externa al colocar | **No cambia** |
| **ADR-0043 P24.9** | La biblioteca guarda solo literales | **No cambia** (U3) |
| **ADR-0054 D4** | Una sola composición del veredicto de salida | **No cambia** |

Queda fuera, y se deja dicho, la INFERENCE de R1-5 (hallazgo 3): la puerta de la ventana combina las reglas estructurales sin pasar por
`RackOutputVerdict`. U1 no la empeora ni la corrige (AR-L03-03).

## 12. Invariantes

| Inv. | Enunciado |
|---|---|
| **U-01** | **Costo.** Una propiedad nueva por rack, con dominio y tipo de destino que ya existen, cambia en `src/` **una fila del catálogo y nada más**, y pasa por todas las rutas de §13 |
| U-02 | El catálogo es la única fuente de lo que §2.1 lista. Es cerrado, inmutable y solo datos. Ninguna tabla paralela por propiedad vive fuera de él |
| U-03 | Solo el lector y el escritor llaman a los accesores de una fila |
| U-04 | Valor, centinela, familia ausente, productos no disponibles y vínculo inválido son cinco resultados distintos. Ninguno se convierte en otro ni en un número |
| U-05 | Gobierna la primera selección guardada de la familia. Escribir nunca crea, redirige ni toca otra selección |
| U-06 | Sin productos, un rack con vínculo de familia falla cerrado en todos los caminos; uno sin él hace exactamente lo de la base |
| U-07 | Un efectivo vinculado se admite si y solo si lo admite el dominio de su fila. Un dominio desconocido no admite nada. Un vínculo inválido nunca dibuja el respaldo |
| U-08 | El validador compone a los dueños, no tiene criterios propios y no produce un `RackOutputDecision` |
| U-09 | Por variable bloquea exactamente lo que bloquea a mano en la ventana el mismo valor; lo que a mano avisa, por variable avisa |
| U-10 | Los cuatro invariantes de CD-I74-05 y el ámbito y disparo de `RegistryCommit` se conservan |
| U-11 | El aviso corresponde a la escritura que se confirma, informa solo de lo nuevo o peor y nunca impide escribir. Una escritura rechazada no muestra aviso confirmado |
| U-12 | «Duplicar» conserva cada vínculo con un mapa propio, o no duplica. Nunca degrada a literal sin decirlo |
| U-13 | Un rack nuevo con vínculos se inserta con todos sus vínculos o no se inserta. Una acreditación, un documento, el mismo en todas las vistas |
| U-14 | La confirmación de la inserción exige la autoridad sellada y los estados enviados |
| U-15 | Sin vínculos, la inserción produce el mismo JSON y las mismas vistas que la base, en la ventana, el clásico y la biblioteca |
| U-16 | El clásico no gana funciones y no pierde ni altera un vínculo en silencio |
| U-17 | Sin esquema ni DTO nuevos. Ida y vuelta: las entradas y el literal congelado que nadie tocó se conservan crudos; el literal sin vínculo se guarda como en la base |
| U-18 | Cada operación mide y escribe con un solo contexto |

De V5 siguen vigentes I-01..I-17 con los cambios de V3 §11 y §11 de aquí; de V3, L-02, L-03, L-05, L-06 y L-07.

## 13. Obligaciones de prueba

Leyenda: **C** conductual con RED sobre la base; **C\*** conductual con RED retirando la corrección; **K** caracterización, verde en la base.
Nombres de clases, orientativos; `*` = nueva.

### 13.1 La batería de contrato

`LinkedPropertyContractTests*` recorre **todas las filas** por estas rutas: abrir, vincular a variable, fórmula, congelar, propagar, insertar,
duplicar, desvincular, eliminar la variable, reparar, BOM, ida y vuelta del documento. La siguiente propiedad añade **datos** (un valor válido,
otro inválido y cómo preparar el rack), no pruebas. La lista exacta de tokens va escrita en la batería (CD-L03-20).

Cada ruta corre con tres conjuntos: las filas de producción; una **fila sintética de rack**, sobre un campo del diseño que hoy no es
vinculable; y una **fila sintética de familia**.

### 13.2 Tabla

| P | Inv. | Qué | RED esperado | Tipo |
|---|---|---|---|---|
| **P-L03-01** | U-01 | **Prueba del costo.** La fila sintética de rack pasa toda la batería, y la ventana le pone un campo vinculable. El proyecto de pruebas solo declara la fila | en la base, la ventana y el borrador lanzan o la ignoran: `ValueOf`, `PutValue` y `LinkableFields` no la conocen | C |
| P-L03-02 | U-02 | Censo: lista exacta de tokens; cada fila completa; textos, campos e `Inputs` derivados. Para las tres de hoy, contenido y orden idénticos a la base | en la base faltan tres tokens | C / K |
| P-L03-03 | U-02, U-03 | Guarda de fuente: fuera del lector y del escritor nadie llama a los accesores; ningún diccionario por `PropertyId` fuera del catálogo; la fila no nombra servicios, UI ni productos | en la base los llaman 13 archivos de Application | C |
| P-L03-04 | U-04 | Lector: los cuatro estados para tope y desviador: vacío, 0, -1, 10.5, válido; sin selección; sin productos; productos sin variantes del tipo | no existe | C |
| P-L03-05 | U-04 | Inspección: entrada sin destino, sin productos, fuera del dominio y fuente rota dan cuatro diagnósticos distintos, con texto | no existe | C |
| P-L03-06 | U-05 | Documento con dos topes y una bota con `TopeSaque` escrito: el efectivo solo llega al primer tope; el resto del JSON no cambia. Documento y diseño eligen la misma selección | un accesor directo escribiría en `[0]` | C |
| P-L03-07 | U-05 | Escribir con familia ausente: rechazo y documento igual | no existe | C |
| P-L03-08 | U-06 | Los 9 archivos del resolutor sin productos: rack con vínculo de familia → fallo con causa; métricas → `CatalogUnavailable` | la base resuelve sin mirar los productos | C |
| P-L03-09 | U-06 | Lo mismo con racks sin entradas de familia: resultados iguales con y sin productos | — | K |
| P-L03-10 | U-06, U-18 | Guarda de fuente: en `src/` nadie usa la forma sin contexto; un solo contexto por orden | la base tiene 18 llamadas | C |
| P-L03-11 | U-07 | Dominio: tabla con 0, 8, 10, 18, 9, 10.5, 10 ± 5e-7, 10 ± 2e-6, NaN y ±∞; un valor del enum fuera de rango no admite nada | en la base el tercer valor se juzga `> 0` | C |
| P-L03-12 | U-07 | El mismo dominio en referencia, resultado de fórmula y vínculo persistido; un operando fuera del dominio sigue válido; sin redondeo | no existe | C |
| P-L03-13 | U-07 | Desviador vinculado a 10.5: diagnóstico y **ningún dibujo de 18**. Literal heredado 10.5: dibuja 18 y el documento conserva 10.5 | quitar la comprobación dibuja 18 (C\*); literal, K | C\* / K |
| P-L03-14 | U-07 | Un solo texto por dominio en sesión, borrador y campo; los dos de hoy, idénticos | el tercero diría «mayor que cero» | C / K |
| P-L03-15 | U-08 | Validador: defecto nuevo, defecto previo que sigue, defecto que mejora, sin anterior. Cada texto es el de su dueño | no existe | C |
| P-L03-16 | U-08 | Guarda de fuente: el validador no nombra `RackOutputDecision` ni `RackOutputVerdict` y no declara constantes numéricas | — | C\* |
| P-L03-17 | U-09 | Paridad: para cada fila y una tabla de valores, el conjunto que bloquea a mano es el que bloquea por variable; lo mismo con los avisos | el claro del desviador y las alturas no avisan por variable | C |
| P-L03-18 | U-10 | Pruebas del Lote 02 de guarda, ámbito, disparo, `A₀` y textos, sin editar | — | K |
| P-L03-19 | U-11 | **Alturas por variable.** Rack vinculado solo por la holgura vertical: la variable sube, **se escribe** y la respuesta avisa | la base escribe sin avisar | C |
| P-L03-20 | U-11 | Controles: mismo efectivo → sin aviso; defecto previo igual → sin aviso; informativa → severa → aviso; sin productos → «No se pudo comprobar» y se escribe | quitar la comparación repite avisos | C\* |
| P-L03-21 | U-11 | El aviso llega por cada portador de §6.4: borrador, Actualizar, Insertar vista, rack nuevo, Variables, vista previa y «Actualizar todo» en sus dos fases | ninguno lo lleva | C |
| P-L03-22 | U-11 | Plan descartado (R3, registro que cambió, otro rack del lote): cero escrituras, sin aviso confirmado, borrador en su estado confirmado. Al replanificar, el aviso se recalcula | adjuntar el aviso al plan lo filtra | C\* |
| P-L03-23 | U-13 | `PlanNewRack` con vínculos: documento con las entradas; rechazo si el registro no se puede usar, el efectivo difiere o está fuera del dominio. Un medio frente que ya no cabía en el original no bloquea la copia. Tras un efectivo que cambió, el editor se renueva y la segunda inserción entra | la base rechaza siempre | C |
| P-L03-24 | U-13 | Sello: solo cambian Id y nombre. Dos vistas llevan el mismo JSON. Colocación parcial: la vista colocada lleva el documento completo | la base escribe sin mapa | C |
| P-L03-25 | U-14 | Confirmación: enviada `=X` y leída `=X` → confirma; leída literal, otra variable u otra autoridad → no confirma | la base devuelve nulo con cualquier vínculo | C |
| P-L03-26 | U-15 | Rack nuevo sin vínculos: JSON idéntico desde la ventana y desde el clásico | — | K |
| P-L03-27 | U-16 | Clásico con tope y desviador vinculados: las seis filas de §7, con un efectivo de muchos decimales | en la base no existe el token | C |
| P-L03-28 | U-16 | Guarda de fuente: los archivos del clásico no nombran los tokens, el contexto ni el panel nuevo | — | K |
| P-L03-29 | U-12 | «Duplicar» desde la ventana: conserva referencia y fórmula; cambiar una copia no toca la otra; efectivo que cambió → aviso; sin registro y con vínculos → no duplica | la base nace literal | C |
| P-L03-30 | U-12 | Rack nuevo: con registro, campos vinculables; sin puerta, en curso o ilegible, literales con su texto | la base siempre literal | C |
| P-L03-31 | U-05, U-17 | Panel: vincular un tope añadido en el mismo borrador; cambiar de variante conserva; quitar lista el vínculo y lo retira; «Descartar» lo recupera | no existe | C |
| P-L03-32 | U-16 | Panel en Dinámico y Push Back: mismos campos literales y mismos textos | — | K |
| P-L03-33 | U-17 | Ida y vuelta: entradas y literal congelado (vacío, 10.5) iguales tras abrir y escribir sin tocar, desde la ventana y el clásico; datos desconocidos conservados. Sin vínculo, lo de la base (K) | escribir siempre el literal declarado cambia 10.5 por 18 | C\* / K |
| P-L03-34 | U-04 | Eliminar la variable y desvincular escriben en la selección que gobierna; reparar una entrada sin destino solo la retira | no existe | C |
| P-L03-35 | U-01 | Campo vinculable del panel, con ventana mostrada, lista abierta y ratón: elegir una variable no cierra AutoCAD (regla de I-73) | — | C\* |

**Pines que cambian** (cada uno con su razón en el gate que lo toca):

| Pin | Cambio |
|---|---|
| `T/RackCad.Tests/G10LegacyEditorCharacterizationTests.cs:99-108` | **C-R3-2.** Solo la cuenta (3 → 6) y la lista de tokens. `:114-141`, que protege al clásico, no cambia |
| los otros seis pines de cuenta del Lote 01 (commit `3401b3b0`): `LinkedPropertyFoundationTests.cs:148-161`, `LinkedPropertyKernelTests.cs:626-637`, `MultiPropertyRealProofTests`, `PalletToleranceRealProofTests` y, en UI, `SelectiveDraftEditorEquivalenceTests` | cuenta y lista, 3 → 6, en un commit RED propio. Desde aquí, la siguiente propiedad solo toca la lista de la batería: los demás dejan de contar |
| `LinkedPropertyTablesCensusTests.cs` | pasa a comprobar lo derivado |
| `Workspace/SelectiveDoorInsertionTests.cs:192, 220` y las guardas de fuente de `:396, 426, 548` | el rechazo de lo no literal pasa a acreditación; el orden de lectura del registro |
| `Workspace/SelectiveWriteConfirmationTests.cs:238` | la primera inserción con vínculos se confirma si cuadra |
| `RackCadNewDraftsTests.cs` | los de rack nuevo y «Duplicar»; los de plantilla (`:1096-1153, 1351-1352`) **no** |

**No cambian:** el de conformidad del mapa (`ProjectVariablesConformanceTests.cs:222-229`), `RegistryCommitAccreditationTests.cs:508-522`, el resto
con trait `G10-Legacy` y el conteo de órdenes (`SelectiveEditorOpenTests.cs:662`).

## 14. Allowlist propuesta

**Application**

| Carpeta | Archivos |
|---|---|
| `ProjectVariables/` | `SelectiveLinkedProperties.cs`, `SelectiveLinkedPropertyLabels.cs`, `SelectiveLinkedPropertyKernel.cs`, `LinkedPropertyDomains.cs`, `LinkedPropertyOptions.cs`, `LinkedPropertyEditSession.cs` (texto del dominio), `LinkedPropertyReconciler.cs`, `BindingInspection.cs`, `ProjectPropertyIds.cs`, `ProjectVariableIntent.cs`, `SelectiveBindingIntent.cs`, `ProjectVariableMutationPreflight.cs`, `ProjectVariablesBatch.cs`, `ProjectVariablesWorkspace.cs`, `RecoveryAssessment.cs`, `RegistryCommit.cs` (contexto y llamada al validador; ni ámbito ni disparo). Nuevos: contexto y lector/escritor |
| `Systems/Selective/` | `SelectiveEffectiveDesignResolver.cs`, `SelectiveEffectiveResolution.cs`, `SelectiveEditorOpen.cs`, `SelectiveOpeningObservation.cs`, `SelectiveLibraryExport.cs`, `SelectiveCabeceraHeightReview.cs` (solo una lectura de todo el sistema y su comparación). Nuevo: validador |
| `VentanaRackCad/` | `SelectiveDraftEditor.cs`, `.AllPosts.cs`, `.Splits.cs`, `SelectiveReconciledSystem.cs`, `SelectiveSplitFitGuard.cs`, `SelectiveDoorInsertion.cs`, `RackCadRackDoor.cs`, `RackCadVariablesDoor.cs`, `RackCadUpdateAll.cs` |
| otras | `Persistence/SelectivePalletDesignDocument.cs` (`WithDesign` con contexto; sin campos); `ComputedParameters/RackMetricRequest.cs` |

**UI:** en `VentanaRackCad/`, `SelectiveEditorViewModel.cs`, `.AllPosts.cs`, `.Insert.cs`, `.Drafts.cs`, `.Restore.cs`, `.Seg.cs`;
`SelectiveLinkedFieldItem.cs`; `RackCadSafetyPanel.cs`; `VariablesPageViewModel.cs`; `RackCadWindowViewModel.Drafts.cs` y `.Variables.cs`;
`RackCadDrafts.cs` (la semilla lleva si es copia y sus estados);
`SelectiveEditorView.xaml` solo si el campo lo necesita en el panel. Fuera de ella, `Systems/Selective/ISelectiveEditOutcome.cs` y
`Editor/RackInsertionRequest.cs` (documento opaco).

**Plugin:** `RackSelectivoCommands.cs` y `RackVariablesCommands.cs` (orden de carga y contexto), `RackMenuCommands.cs` (sello, caso Selectivo),
`ProjectVariableMutationExecutor.cs`, `KindHandlers/SelectiveKindHandler.cs`, `Views/RackProjectionKindSessions.cs`,
`Views/RackViewBatchProducts.cs` (`SelectiveNew`); en `VentanaRackCad/`, `RackCadRackDoorCommands.cs`, `RackCadVariablesDoorCommands.cs` y
`RackCadUpdateAllCommands.cs`.

**Pruebas:** las de §13, los pines enumerados y los dobles de las puertas.

**Documentación:** los documentos de I-74-L03, ADR-0055 y su fila, `docs/FOUNDATIONS.md`, `docs/guias/variables-y-formulas.md`,
`docs/ideas-futuras.md`. `docs/ROADMAP.md` y `docs/HANDOFF.md`, solo según WORKFLOW.

**Fuera:** `RackSelectiveWindow*`, `SelectiveSafetyWindow.cs`, `SafetyTopeGridWindow.cs`, `SafetyDesviadorGridWindow.cs`,
`Controls/LinkedPropertyEditor.cs`, `RackCadWindowViewModel.cs`, `.Utilities.cs`, `RackCadRackDoorPort.cs` (Largueros),
`RackViewBatchDriver.cs` y `RackViewPlacement.cs` (I-55), `SelectiveDesviadorPlan.cs`, `SelectiveTopePlacement.cs`,
`SafetySelectionDocuments.cs`, `SelectiveSafetyFamilies.cs`, `RackOutputVerdict.cs`, catálogos, CSV y órdenes nuevas.

## 15. Coordinación

**Lote 02.** Rigen (a) a (k) de las decisiones §12. En corto: se integra antes; después se repite toda la evidencia sobre el SHA nuevo; un
cambio suyo en algo consumido va por A-n; sus defectos se corrigen en su rama.

**I-75 (`feature/selectivo-mezzanine`, `a2a450cd`).** `conflicts_with`. **La unidad que integre segunda** repite DC-01..06 en lo cruzado:

| Si U1 integra segunda | Si I-75 integra segunda |
|---|---|
| pasar el contexto a RACKCABECERATIPO (la guarda P-L03-10 lo señala) | lo mismo |
| probar el aviso con una cabecera tipo: un mensaje agrupado, no uno por poste | lo mismo |
| reconciliar los campos nuevos del borrador y de la ventana | lo mismo |
| conteo de órdenes: U1 no añade | 74 → 75 es suyo |

Los bloqueos de «cabecera tipo» baja en su propio gesto son de I-75 y U1 no los toca (Discovery R3-3).

**Largueros (`e05c21cf`).** Sin archivos de `src` en común con §14. Si un gate necesitara uno, aviso previo (CD-I74-10).

## 16. Gates, Owner Validation y riesgos

### 16.1 Gates y presupuesto (condición 9)

**Calibración, MEASURED.** El Lote 02 cerró un gate con `src` +852/−200 en 21 archivos y `tests` +4889/−36 en 29, entre las 22:34 y las 05:55,
con cinco rondas de corrección. Las cifras de abajo son **estimación** (INFERENCE), no medición.

| Gate | Resultado conductual verificable | Presupuesto (`src` / `tests`) | Sesión |
|---|---|---|---|
| **G1. Núcleo** | Con el catálogo de producción aún en **tres** filas: una fila sintética de rack y otra de familia pasan la batería de Application; una holgura vertical que sube por variable **escribe y avisa**; todo lo demás, igual que la base. Incluye el paso del contexto por los 9 archivos y sus órdenes | ~1.050 / ~2.500 | 1 |
| **G2. Borrador** | Un rack nuevo y un «Duplicar» con las tres propiedades de hoy se vinculan, se insertan, se confirman y propagan; el aviso llega por la ventana, la inserción y «Actualizar todo». La fila sintética de rack pasa también por la ventana (P-L03-01 completa) | ~600 / ~1.800 | 2 |
| **G3. Consumidor** | Tope y desviador vinculables en el panel, con el clásico y las guías; FOUNDATIONS; READY y preparación de la OV | ~450 / ~1.500 | 3 |

- **¿Cabe en tres sesiones? Sí, con margen escaso en G1**, que es el más cargado: lleva el paso del catálogo.
- **Regla de corte.** Si al cerrar el mapa ejecutable G1 supera 1.300 líneas de `src`, o si termina la sesión sin GREEN, se **para** y vuelve
  al Coordinator. No se recorta por cuenta propia: reducir el consumidor es del Owner (condición 9).
- **G3 mide el costo.** En Application su diff debe ser las tres filas. Cualquier otro archivo de Application que cambie en G3 es un fallo de
  U-01 y se explica.
- Cada gate: mapa ejecutable, RED, implementación, GREEN focal, builds Debug de UI y Plugin, commit con árbol limpio, Core Full y UI Full
  sobre ese SHA, CI exacto y revisión del Coordinador.
- Cambio respecto a la orientación del encargo: «Actualizar todo» se parte. Su fase de Variables va en G1 y la del Selectivo en G2, con la
  puerta que la lleva.

**Antes del Freeze:** acuerdo sobre C-R3-1 y C-R3-2, ADR-0055 aceptado por el Owner, Architect `AGREED`.

### 16.2 Matriz de Owner Validation

Sobre `FINAL_CANDIDATE_SHA`, responsable el Owner (`docs/guias/validacion-manual-autocad.md` §7.2). Si el Lote 02 no está integrado, se avisa
antes de que esta OV se repetirá (CD-L03-43, CD-L03-44).

| OV-id | Escenario | Disparador de aplicabilidad | Sistemas | Datos nuevo/legacy | Resultado esperado | Unidad(es) asignada(s) | Hito intermedio adicional |
|---|---|---|---|---|---|---|---|
| OV-01 | Variable HOLG = 3. Rack **nuevo**: holgura horizontal `=HOLG`, peralte por fórmula. Insertar dos vistas. HOLG = 3.5 desde Variables | U-13, U-14 | Selectivo | Nuevo | Se inserta vinculado; las dos vistas y el BOM cambian juntos; el editor queda «Limpio» | I-74-L03 | G2 |
| OV-02 | «Duplicar» ese rack, insertar la copia, desvincularla y cambiar HOLG | U-12 | Selectivo | Nuevo | El original cambia; la copia, no | I-74-L03 | G2 |
| OV-03 | Rack con una cabecera personalizada justa y holgura vertical `=HV`. Subir HV: (a) a mano en un literal; (b) desde Variables; (c) desde «Actualizar todo» | U-11, U-09 | Selectivo | Nuevo | Los tres escriben y avisan del mismo poste; la vista previa lo anuncia. Repetir con otro cambio menor no repite el aviso | I-74-L03 | no |
| OV-04 | Tope añadido en el borrador, saque `=SAQ`; desviador, longitud `=DESV`. Escribir. SAQ y DESV desde Variables | U-04, U-05 | Selectivo | Nuevo | Vistas y BOM con los valores nuevos | I-74-L03 | no |
| OV-05 | DESV = 19 y DESV = 10.5 desde Variables; luego 20 | U-07 | Selectivo | Nuevo | Los dos primeros se rechazan con «entero par mayor de 8», nada escrito; 20 entra | I-74-L03 | no |
| OV-06 | Quitar el tope vinculado; «Descartar»; cambiar su variante; quitarlo y escribir | U-05, §4.3 | Selectivo | Nuevo | La pregunta nombra el vínculo; «Descartar» lo recupera; la variante lo conserva; al final no queda vínculo | I-74-L03 | no |
| OV-07 | RACKEDITAR clásico sobre el rack de OV-04: guardar sin tocar; cambiar el saque; quitar el tope | U-16 | Selectivo | Nuevo | Conserva; los otros dos se rechazan y remiten a la ventana | I-74-L03 | no |
| OV-08 | DWG guardado con el DLL de la base: racks con las tres propiedades vinculadas y un desviador literal heredado | U-06, U-17 | Selectivo | Legacy | Abre, edita y propaga como antes; el desviador dibuja igual | I-74-L03 | no |
| OV-09 | Medio frente sensible: rack nuevo cuya holgura horizontal por variable lo rompe | U-09, U-10 | Selectivo | Nuevo | Rechazo en el campo, con frente y causa; no se inserta | I-74-L03 | no |
| OV-10 | Panel de seguridad de un Dinámico y de un Push Back | P-L03-32 | Dinámico, Push Back | Legacy | Sin cambios | I-74-L03 | no |

### 16.3 Riesgos

| Riesgo | Mitigación |
|---|---|
| R-1: G1 no cabe en una sesión | Sobrecargas que evitan tocar unas 500 llamadas; regla de corte; medida al cerrar el mapa ejecutable |
| R-2: la fila se convierte en un framework | Unión de dos destinos, solo datos, guarda P-L03-03; un tercer destino exige Proposal |
| R-3: una sobrecarga «sin productos» se cuela en `src/` y rompe racks con vínculo de familia | Guarda P-L03-10; falla cerrado, no en silencio |
| R-4: la fila sintética pasa por un camino que la real no usa | La batería corre las mismas rutas con las filas de producción; G3 es la comprobación con tres filas reales |
| R-5: el aviso informativo es ruido y deja de leerse | Solo lo nuevo o peor, un mensaje por rack. Si molesta, dejar solo `Severe` es cambiar una línea, pero contradice D9: lo decide el Owner |
| R-6: leer el registro retrasa abrir un borrador nuevo en dibujos grandes | Petición de solo registro; se mide en G2 |
| R-7: el registro cambia entre acreditar y colocar | La orden está en curso (INFERENCE: no corre otra); la confirmación lo detecta |
| R-8: la lista del campo vinculable en el panel repite el aborto de I-73 | P-L03-35 |
| R-9: una variante retirada del catálogo de productos deja vínculos sin destino | Diagnóstico explícito y reparable; nunca un número |
| R-10: el Lote 02 cambia antes de integrarse | Decisiones §12 (g) y (h) |
| R-11: una variable creada después de abrir un borrador nuevo no sale en su lista | Límite declarado, como en un rack del dibujo. «Duplicar» relee el registro. El refresco automático sigue fuera (V3 §1) |

## 17. Condiciones recibidas y dónde se cumplen

| Condición | Dónde |
|---|---|
| Ronda 3: 1 | Discovery R3; decisiones §12. **Pendiente** C-R3-1 y C-R3-2 |
| 2 | contrato; §15 |
| 3 | §§2.2, 2.3, 5; Discovery R3-4 |
| 4 | §§6.4, 8.3; P-L03-19..22 |
| 5 | §6.3, con C-R3-1 |
| 6 | §11 |
| 7 | §8.1; P-L03-15..17 |
| 8 | §4.4; P-L03-11..14 |
| 9 | §16.1 |
| 10 | ADR-0055, propuesto |
| 11 | **no cumplida todavía**: dos clase A abiertas. De los pines que nombra, solo cambia el censo de C-R3-2 |
| AR-L03-01, 06 | §§2.2, 4.3, 5; P-L03-04..07, 31, 33, 34 |
| AR-L03-02 | §§6.4, 8; P-L03-15, 19..23 |
| AR-L03-03 | §8.1; P-L03-16, 17 |
| AR-L03-04 | §9, FOUNDATIONS |
| AR-L03-05 | §§6.4, 8.3, 11 |
| AR-L03-07 | §4.4; P-L03-11..14 |
