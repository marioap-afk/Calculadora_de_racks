# I-74-L03 — Proposal V3 (Lote 03, U1: cimientos del sistema paramétrico, editor Selectivo de la ventana RackCad)

Estado: **FROZEN** — Consensus Freeze de la V3-R1, sobre el blob acordado `a98a7b20`. IMPLEMENTATION AUTHORIZATION = G1 (decisiones §17). Sustituye a la [V2](I-74-L03-proposal-v2.md) (blob
`f7cc5421`), que no se edita. Lo que cambió respecto a ella se lee en §18, por identificador; lo que cambió de la V3 (blob `d61c94e4`) a la V3-R1, en §19.

Arquetipo **NEW ARCHITECTURE**, materialidad **M-01..M-08** (CD-L03-13, CD-L03-50). Base: HEAD `30cef8ff`, cuyo `src` y `tests` son los de
`f2cb60f1`: `origin/main` `50bac487` (Lote 01) y el Lote 02 apilado por orden del Owner (merge `8ba58229`; Candidato `fb59d858`, **no integrado**;
decisiones §§11-12).
- Fuentes:
  - [contrato](I-74-L03-cimientos-sistema-parametrico.md) §2 y [decisiones](../automation/decisions/I-74-L03.md), hasta §16;
  - [Discovery delta](I-74-L03-discovery-delta.md), revisiones 1 a 3, cerrado (decisiones §14);
  - [Coordinador](../automation/evidence/I-74-L03-coordinator-r1.md), rondas 2 a 6;
  - Architect: [consulta 1](../automation/evidence/I-74-L03-architect-q1.md), [consulta 2](../automation/evidence/I-74-L03-architect-q2.md),
    y revisiones [R1](../automation/evidence/I-74-L03-architect-r1.md), [R2](../automation/evidence/I-74-L03-architect-r2.md) y
    [R3](../automation/evidence/I-74-L03-architect-r3.md);
  - Freeze del Lote 01: `d598b519`, [V5](I-74-proposal-v5.md). Freeze del Lote 02: `7e138a66`, [V3 del Lote 02](I-74-L02-proposal-v3.md): blob
    acordado `4c7052b3`; el congelado, `277e0727`, solo cambia su línea de estado;
  - [ADR-0055](../adr/0055-propiedades-vinculables-una-fila-validador-unico-e-insercion-acreditada.md), **aceptado** por el Owner
    (decisiones §15, CD-L03-O3).
- En este texto, «V5» es la del Lote 01 y «V3», con § o L-, la del Lote 02. A las versiones anteriores de este documento se las llama «V1 de U1» y
  «V2 de U1».
- Lo congelable es lo de LIFECYCLE §6. Los nombres de helpers y archivos son orientativos, salvo donde una guarda vigente los fija.
- Vocabulario de V5 y V3: R0..R3, `A`, `A₀`, `C`, `E`, `Opening`, admisión, texto vivo, «Modificado». Aquí además:
  - **fila**: una entrada del catálogo de propiedades vinculables del Selectivo;
  - **productos**: el catálogo de productos de RackCad (`RackCatalog`), para no confundirlo con el catálogo de propiedades;
  - **familia**: un tipo de elemento de seguridad (tope, desviador);
  - **contexto**: el catálogo de propiedades más los productos, como un solo valor inmutable;
  - **portador**: el documento guardado completo, con su mapa de vínculos y los datos que esta versión no conoce.
- Rutas: `A/` = `src/RackCad.Application/`, `U/` = `src/RackCad.UI/`, `P/` = `src/RackCad.Plugin/`, `T/` = `tests/`.

**Contradicciones clase A** (Discovery R3-5; decisiones §§13-14): **ninguna abierta**. C-R3-1 está cerrada por los dos revisores: una acreditación
previa y un documento por orden, con una transacción por vista (§6.3). C-R3-2, también: los diez pines de cuenta pasan de 3 a 6 en un commit RED
propio, en G3 (§13). Esta versión no reabre ni añade otra.

**Dos preguntas, respondidas por el Owner** el 2026-12-11 (decisiones §15; las preguntas completas están en el ADR-0055):

| Pregunta | Respuesta literal | Qué fija |
|---|---|---|
| CD-L03-O1: **duplicar o insertar** un rack nuevo cuya variable ya no existe o no se pudo leer | «No seguir y avisar (Recomendado)» | No se sigue y se dice por qué. Para continuar, se desvincula ese campo (§§4.2, 6.3) |
| CD-L03-O2: aviso de alturas a mano | «Con cualquier cambio (Recomendado)» | Corre con cualquier cambio a mano que mueva las alturas (§8.3) |

## 1. Alcance y no-objetivos

**Por qué existe.** Vincular dos propiedades costó una noche. El objetivo es que la siguiente propiedad por rack cueste **una fila**, no un
lote. Ese costo es un invariante con prueba (U-01, P-L03-01).

**Alcance.**
1. **Una fila por propiedad.** El catálogo del Selectivo es la única fuente de los datos que hoy se repiten en tablas sueltas (§2.1).
2. **Lector y escritor** puros de Application, con los productos como argumento (§2.2).
3. **Dominio** exhaustivo que falla cerrado, con una sola tabla de textos (§4.4).
4. **Validador antes/después** puro, que compone a los dueños de cada regla (§8).
5. **Avisos** no bloqueantes: alturas de cabecera, claro entre desviadores y celdas sin parrilla, en el borrador y al escribir por variable (§8.3).
6. **Vincular desde el borrador** en un rack nuevo y en «Duplicar», con una salida para el borrador anticuado: «Volver a abrir» (§§4.2, 6.3, 6.4).
7. **Primer consumidor** (CD-L03-36): saque del tope, longitud del desviador y primer nivel del desviador, en el panel de seguridad de la
   ventana (§4.3).
8. **Batería de contrato** que recorre todas las filas por todas las rutas, también por la ventana WPF real (§13).
9. **Reparaciones acreditadas** en la página Variables: lo que se repara es lo que el usuario confirmó (§8.2).

**No-objetivos.**
- Vínculos por fondo, frente, celda, poste o elemento (U2). Plantillas de biblioteca con vínculos (U3, con su ADR).
- Otras medidas: ancho y cantidad de parrillas, profundidad de tarima, número de fondos, `FloorBeamRise`, y las de I-75 (barandal, larguero
  trasero).
- Variables que no sean longitudes. Dinámico, Push Back, Cama y Cantiléver.
- Funciones nuevas en el editor clásico o en la ventana clásica de variables (ADR-0052). Corregir X-L02-1.
- Refrescar solo un borrador abierto. Un borrador anticuado se rechaza, como manda CD-I74-07; seguir es un gesto del usuario (§4.2).
- **Reparar** un vínculo cuyo elemento no está (CD-L03-67). U1 lo diagnostica y falla cerrado (§5).
- Repetir un aviso al escribir lo que la barra ya avisó, o adelantarlo en la vista previa de Variables (CD-L03-68).
- Una guarda de alturas, de claro o de parrillas: son avisos y nunca bloquean (ADR-0032 D9, CD-L03-23).
- Cambiar el ámbito o el disparo de `RegistryCommit` (V3 §8), la colocación de vistas de I-55, el esquema o los DTO persistidos.
- Cambiar `IsValidEvenAbove8`, los centinelas heredados o los criterios de los planos de tope, desviador y parrilla.

## 2. Autoridades

| Dato | Autoridad única |
|---|---|
| Qué propiedades se vinculan y todo lo que se dice de ellas | El catálogo cerrado `SelectiveLinkedProperties`, una fila por propiedad (§2.1) |
| Juicio de un valor | `LinkedPropertyDomains`, por el dominio de la fila (§4.4) |
| Qué selección de seguridad gobierna | `SelectiveSafetyFamilies` (`A/Systems/Selective/SelectiveSafetyFamilies.cs:37-61`): gana la primera guardada. Sin cambio. Un vínculo exige además que sea la única de su familia (§2.2) |
| Leer y escribir el valor de una fila | El lector y escritor de §2.2. Nadie más llama a los accesores de la fila |
| Efectivo | `SelectiveEffectiveDesignResolver`. Sigue siendo el único; recibe el contexto |
| Fuente persistida | `PropertyValues` guarda la fuente (`VariableId` o expresión). El literal vive en su campo tipado (AR-L03-04) |
| Medio frente que cabe | `SelectiveSegmentFit`, a través de `SelectiveSplitFitGuard`. Sin cambio |
| Altura de cabecera: severidad y texto | `SelectiveCabeceraHeightReview` (ADR-0032 D9). Criterios sin cambio |
| Claro del desviador | `SelectiveDesviadorPlan.ClearanceIssue`. Criterio sin cambio |
| Celdas sin parrilla | `SelectiveParrillaPlan.CountIn`. Criterio sin cambio |
| Defectos antes y después de un cambio | El validador de §8: compone a los cuatro anteriores y no tiene criterios numéricos propios |
| Veredicto de salida | `RackOutputVerdict` (ADR-0054 D4). El validador nunca compone un `RackOutputDecision` |
| Aplicabilidad «solo formado» | `SelectiveFormedOnlyBinding`, solo para el peralte. Sin cambio |
| Documento que se escribe | `LinkedPropertyReconciler`, sobre un portador. También para un rack nuevo con vínculos y para «Duplicar» (§§6.3, 6.4) |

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
- Lo prohibido fuera del catálogo son tablas paralelas de **metadatos** por propiedad: nombre, unidad, nota, dominio, orden, causa, accesor.
  Los mapas de **estado** por propiedad (estados finales, efectivos, nombres de variable, opciones, campos vivos) son legítimos y se quedan.
- El token vive en la fila. `ProjectPropertyIds` conserva sus tres constantes, que nombran el clásico y la regla de formado.
- El destino es una unión cerrada de dos casos. Un tercero (fondo, celda) es U2, con su Proposal.

**Las seis filas.** Las tres primeras son las de hoy, sin cambio de contenido. Las otras tres entran en G3.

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
  - Cada decisión usa **un** contexto: el plan y su confirmación no mezclan dos cargas de productos.
  - Es un dato que se pasa. No es un servicio ni un registro que se consulte (I-48 R-02).
- **Destino de una fila de familia.** Lo localiza el lector, nunca la fila. Da uno de cuatro resultados:

| Destino | Cuándo | Con vínculo guardado | Sin él |
|---|---|---|---|
| **Presente** | **una sola** selección de la familia, y ninguna desconocida antes. Su identidad es su `ElementId` | se aplica a ella | lo de hoy |
| **Ausente** | todas las selecciones del rack son conocidas y ninguna es de la familia | falla cerrado (§5) | no es un error |
| **Indeterminado** | hay **dos o más** de la familia; o hay una cuyo `ElementId` no está en los productos, antes de la que gobernaría o, si no gobierna ninguna, en cualquier sitio | falla cerrado (§5) | lo de hoy: gana la primera. No se puede vincular |
| **Sin productos** | los productos no traen **ninguna** pieza de seguridad, de ningún tipo | falla cerrado (§5) | lo de hoy. No se puede vincular |

  - **Dos de la misma familia** (AR-L03-10). Pueden tener datos distintos y cambiar de orden en el dibujo sin que su `ElementId` lo diga. Para un
    vínculo, rechazar es lo más simple: no hace falta acreditar posiciones.
    - Ninguna ventana crea ese estado. El panel cambia de variante sobre la misma selección (`A/VentanaRackCad/RackCadSafetyEdit.cs:92-97`) y el
      diálogo clásico tiene un renglón por familia (`U/SelectiveSafetyWindow.cs:268-291`).
    - Si un rack sin vínculo ya lo trae y se quiere vincular, se quita el elemento, que quita todas las suyas (`RackCadSafetyEdit.cs:105-109`), y se
      vuelve a poner.
  - **Pieza desconocida.** Si una variante sale del catálogo, hoy pasa a gobernar la siguiente: el vínculo iría a otro elemento sin decirlo. Se sale
    devolviéndola al catálogo.
  - **Catálogo ilegible y catálogo sin ese tipo** (CD-L03-66). El cargador del Plugin da un catálogo vacío cuando la lectura falla
    (`P/RackCatalogLoader.cs:19-30`), y el de la ventana también (`U/UiSupport.cs:84-94`). No hace falta tocarlos: un catálogo sin ninguna pieza de
    seguridad es «sin productos»; uno que trae piezas pero ninguna de ese tipo se juzga como los demás y cae en «ausente» o en «indeterminado».
- **Valor**, con el destino presente o de rack. Una sola regla: si el dominio admite el crudo, gobierna el crudo; si no, es un **centinela** y
  gobierna el respaldo de la fila. Es lo que hace hoy el dibujo (`A/Persistence/SafetySelectionDocuments.cs:71, 124-127`;
  `SelectiveTopePlacement.cs:30-31`; `SelectiveDesviadorPlan.cs:325-326`).
- **Escritor.** Escribe solo en la selección que gobierna. Si el destino no está «presente», devuelve un rechazo. **Nunca** crea una selección,
  redirige a otra ni descarta la entrada en silencio (AR-L03-01, AR-L03-06).
- La presencia del campo en el DTO no acredita la familia: toda selección persiste `TopeSaque` y los `Desviador*` (Discovery R2-5).

### 2.3 Cómo llega el contexto

Tabla medida en Discovery R3-4 (18 llamadas en 9 archivos; 12 en la ruta de Variables). Destino:

| Consumidor | De dónde sale el contexto | Sin productos |
|---|---|---|
| Ventana y puerta (`RackCadRackDoor`, borrador) | la ventana ya tiene su catálogo; las órdenes lo cargan antes de abrir, no después | rack con vínculo de familia: no abre, con causa |
| Clásico (`P/RackSelectivoCommands.cs`) | la carga de `:176, 320` sube antes de `:168, 311` y `:77` | igual |
| Variables: `PlanWrite`, análisis de la página, ventana clásica de variables | la orden lo carga y lo pasa al ejecutor; la página usa el de la ventana | el rack afectado con vínculo de familia bloquea el lote |
| «Actualizar todo» | el que ya carga para el Selectivo, también para la fase de Variables | igual |
| `RegistryCommit` | el que ya recibe del ejecutor | igual; el ámbito y `MissingCatalogText` no cambian |
| Métricas (`RackMetricRequest`) | el de la petición | `CatalogUnavailable`, no un fallo de efectivo |
| BOM y proyección | el que ya reciben | el BOM aborta el total con causa (ADR-0034 §10) |
| `SelectiveLibraryExport` | argumento | no exporta |

**Un rack sin entradas de familia no nota nada**: con o sin productos, cada camino hace lo de hoy (U-06). La única excepción es insertar un rack
**nuevo con vínculos**, que no existe hoy y exige productos (§6.3).

**Transición de firmas.** Hay unas 500 llamadas en pruebas (Discovery R3-4). Las firmas actuales quedan como sobrecargas que equivalen a «sin
productos». Una **guarda de fuente** prohíbe usarlas en `src/`, con una lista cerrada que G1 reduce y G2 deja vacía. Esa guarda es también la
que detecta RACKCABECERATIPO cuando I-75 y U1 se encuentren (§15).

## 3. Persistencia

- **Sin esquema, DTO ni campos nuevos.** Tres tokens nuevos en `PropertyValues`. La línea sube como hoy al vincular (`ResolveWriteVersion`).
- **Tres clases de valor, tres reglas** (AR-L03-14):

| Clase | Se juzga con el dominio | Se guarda |
|---|---|---|
| **Literal nuevo**: el usuario lo confirma en un campo | sí; fuera del dominio se rechaza en el campo | el número confirmado |
| **Literal heredado que nadie tocó** (vacío, 10.5) | no; dibuja el respaldo, como hoy, y no impide escribir | como hoy si no hay vínculo; **crudo** si está congelado detrás de uno |
| **Efectivo vinculado** | siempre; fuera del dominio es un vínculo inválido y bloquea | la fuente, y su literal congelado sin tocar |

- **Literal congelado.** `WithDesign` lo copia a la selección que gobierna, con el lector y el escritor. Hoy el reconciliador escribe siempre
  el literal que declara el editor (`LinkedPropertyReconciler.cs:312`). En una fila de familia, un estado final igual al observado **no
  reescribe** el campo: si no, abrir y guardar cambiaría un 10.5 congelado por 18.
- **Literal sin vínculo.** Un campo vacío o `<= 0` ya se normaliza a su respaldo al pasar por el diseño (`SafetySelectionDocuments.cs:71,
  124-127`). U1 no lo cambia.
- **Datos desconocidos.** Los de una entrada y los de la raíz viajan con el portador: el reconciliador ya los conserva cuando la fuente no
  cambia (`LinkedPropertyReconciler.cs:321-330`). Vale igual para «Duplicar» y su primera inserción (§6.4).
- Una entrada persistida nunca se pierde en silencio: se conserva, se retira por un gesto con aviso, o la escritura se rechaza.
- **RackCad anterior** que lea un token nuevo: `UnknownPropertyId`, no abre y lo dice. Es la conducta de hoy ante un token que no conoce.
- Ids de rack, nombres, vistas y registro de variables: sin cambio.

## 4. Comportamiento observable

### 4.1 Ventana, rack abierto del dibujo

- Las tres propiedades de hoy se comportan igual: mismos campos, textos, orden, pistas y rechazos. Cambia su origen, no su conducta.
- **Campo genérico.** Donde el editor dibuja un campo cuya clave está en el catálogo, pone el campo vinculable de esa fila. Una fila nueva de
  rack sin sitio asignado cae en un grupo por defecto, al final de «Lo esencial»; una de familia, al final de los campos de su familia.
- Un cambio aceptado que deja una cabecera personalizada **baja o distinta** de la altura que le toca lo dice en la barra del editor. No
  bloquea (§8.3). Vale para cualquier cambio a mano que mueva las alturas (CD-L03-O2).

### 4.2 Ventana, rack nuevo, «Duplicar» y «Volver a abrir»

**Crear.** La ventana pide el registro con la orden que ya existe (RACKVARIABLESLEER) y crea el editor con la respuesta, con la misma función
que abre un rack del dibujo (`AnswerForSelectiveOpen`). No hay orden nueva ni cambia el adaptador de esa lectura. Tampoco hay un modo «solo
registro»: abrir cualquier rack en la ventana ya hace esa misma lectura, que recorre los racks del dibujo
(`P/RackSelectivoCommands.cs:496-517`; `P/VentanaRackCad/RackCadRackDoorCommands.cs:304`). Crear pasa a costar lo que cuesta abrir.

**La espera** (CD-L03-57). Hoy crear es inmediato y «Duplicar» usa el resultado en el acto (`U/VentanaRackCad/RackCadWindowViewModel.Drafts.cs:
108-145, 361-370`). Con la espera:

| Caso | Qué pasa |
|---|---|
| Mientras espera | la ventana lo dice con su texto de espera de hoy. «Duplicar» usa la **foto** tomada al pulsar, también de las filas de la pestaña «Propiedades» (AR-L03-19): lo que se edite después en el original no llega a la copia, y cerrarlo no la estropea. Hoy esas filas se copian del original al final (`:369`) |
| Segundo clic, u otra petición a AutoCAD | se rechaza con el texto de «ocupado» que ya existe. No se encola |
| «Dejar de esperar» | no nace ningún borrador. Una respuesta tardía se ignora por su número, como hoy |
| El dibujo presentado ya no es el de la petición | no nace ningún borrador y se dice |
| Límite de ocho borradores | se comprueba al pulsar y al crear |
| La lectura falla, AutoCAD está ocupado o el registro no se puede usar | **nuevo**, o copia de un original sin vínculos: nace con campos literales, como hoy, y lo dice. **Copia de un original con vínculos**: no nace |

- Con registro utilizable, los campos vinculables son los de un rack del dibujo: literal, `=Variable`, fórmula, desvincular.
- El tipo de cada campo es fijo durante la vida del editor (regla de I-73).
- Los demás sistemas y las plantillas de biblioteca siguen naciendo en el acto. Una plantilla nace literal, con sus avisos de hoy (U3).
- Después de insertar, el mismo editor sigue siendo vinculable. `LinkLaterText` queda solo para los casos literales de arriba.

**La variable recién creada** (CD-L03-65). Un borrador solo ofrece las variables que había al abrirlo. Si se escribe otra, hoy el campo dice que «no
existe» (`U/VentanaRackCad/SelectiveLinkedFieldItem.cs:396-397`), y sería falso. En un rack nuevo dirá: «No está entre las variables que había al
abrir este borrador. Si la acabas de crear, pulsa Esc y después «Volver a abrir». Si no, elige una de la lista». En un rack del dibujo, el texto de
hoy.

**«Duplicar» conserva los vínculos** (§6.4). Cada copia tiene su propio mapa: cambiar o desvincular en una no toca la otra (ADR-0034 §12,
ADR-0043 P24.8).
- La copia nace sin nombre, como hoy, y con los valores **vigentes**. Si alguno cambió, lo dice, con los avisos nuevos (§8.3).
- Si el valor vigente dejara sin caber un medio frente que en el original cabía, **no se duplica** y se dice cuál.
- Si un vínculo no se puede leer o acreditar (la variable ya no existe, la fórmula falla, no hay registro), **no se duplica** y se dice por
  qué. Para seguir, se desvincula ese campo en el original: su editor conserva las opciones con que se abrió, así que desvincular deja el
  número que mostraba (`A/ProjectVariables/LinkedPropertyEditSession.cs:463-482`). CD-L03-O1.
- El texto vivo sigue igual: se copia lo comprometido. «Descartar» en la copia vuelve a la base de su original, que nunca lleva vínculos: un
  borrador nuevo nace de los valores por defecto o de una plantilla literal.

**«Volver a abrir»** (CD-L03-65, AR-L03-20). Un gesto del usuario que reemplaza **ese** borrador por su copia al día, en su mismo puesto. Es, para un
rack sin insertar, lo que cerrar y reabrir es para uno del dibujo: por eso CD-I74-07 no cambia. Usa el mismo plan que «Duplicar».

| Regla | Detalle |
|---|---|
| Cuándo aparece | solo cuando hace falta: (a) la inserción rechazó ese borrador porque cambió un valor o el catálogo de productos; (b) la ventana **escribió variables** con ese borrador abierto (`VariablesWrittenFor`, `U/VentanaRackCad/RackCadWindowViewModel.Variables.cs:184-202`), se haya escrito ya su nombre en un campo o no; (c) un campo nombró una variable que no estaba al abrirlo; (d) el borrador nació con campos literales porque la lectura falló. Sigue ahí aunque se retire ese texto |
| Dónde | un botón junto a «Duplicar», en la franja del borrador abierto (`U/VentanaRackCad/RackCadWindowView.xaml:493-507`) |
| Qué conserva | número, puesto, identidad, nombre escrito, filas de «Propiedades» y base de «Modificado». El límite de ocho no cuenta |
| Cambios durante la espera | no se pierden: la copia se hace con lo que el borrador tiene **cuando llega** la lectura |
| Con algo que la copia no llevaría | no actúa y dice qué es: texto vivo en un campo vinculable, tramos escritos sin aplicar, una cabecera abierta con cambios, un borrador con error o sin diseño válido. Reutiliza las comprobaciones de «Insertar» (`U/VentanaRackCad/SelectiveEditorViewModel.Insert.cs:103-109`) y añade la cabecera (`CabeceraPending`). Se mira al pulsar y al llegar la lectura |
| Si la guarda o la acreditación rechazan | el borrador queda intacto y se dice por qué |
| Al terminar | dice qué valores cambiaron, con el de antes y el de ahora, y los avisos nuevos (§8.3) |

### 4.3 Panel de seguridad de la ventana (Selectivo)

- «Saque», «Longitud» y «Primer nivel sobre el primer troquel» pasan a ser el campo vinculable genérico, en su sitio, con su etiqueta, unidad
  y nota. Solo en el Selectivo: Dinámico y Push Back usan el mismo panel y conservan su campo literal.
- Los tres campos existen solo si la familia está. Si el tope o el desviador se añade en este borrador, se puede vincular antes de escribir:
  la observación dice «ausente», no «sin dato» (CD-L03-46).
- **Cambiar la variante** conserva la selección y, con ella, el vínculo.
- **Quitar el elemento** quita su vínculo, en **una sola operación** (CD-L03-24, §6.1). La pregunta que ya hace el panel lista lo que se
  pierde; se le añade «el vínculo del saque a «X»». «Descartar» lo recupera. Volver a poner el elemento da valores por defecto, sin vínculo.
- El campo muestra el valor que dibuja. Con un literal heredado de 10.5 en el desviador muestra 18, como hoy. Si el usuario no lo toca, el
  documento conserva 10.5.

**«Editar seguridad…» es el segundo escritor** de esas medidas (`U/VentanaRackCad/SelectiveEditorViewModel.Safety.cs:429-451`): abre el diálogo
clásico y reemplaza todas las selecciones. El diálogo no cambia. Al volver, se aplica la misma regla que al clásico (§7), con valores exactos:

| Resultado del diálogo | Qué hace la ventana |
|---|---|
| Cada medida vinculada vale lo mismo y su familia sigue | se acepta. El vínculo y su literal congelado quedan intactos; cambiar de variante es válido |
| Cambia una medida vinculada, o se quita su familia | **no se aplica nada** del diálogo y se dice qué medida lo impide y que se cambia o se quita en el panel |
| Sin medidas vinculadas | lo de hoy |

Con un texto vivo en cualquier campo vinculable, el diálogo no se abre, como hoy. «Descartar» recupera el estado confirmado, con sus vínculos.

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
- Se aplica al literal **nuevo** y al efectivo **vinculado**, venga de una referencia, de una fórmula o de un vínculo ya guardado. No se aplica
  a un literal heredado que nadie tocó (§3).
- Un **operando** fuera del dominio sigue siendo válido dentro de una fórmula: `=X+10` con X = 2 da 12 y entra.
- El valor aceptado se aplica **sin redondear**. 18.0000005 entra tal cual.
- El respaldo a 18 sigue siendo solo del **literal heredado**. Un vínculo que da 10.5 es un vínculo inválido, se diagnostica y **no dibuja 18**.
- El tipo `Length` no cambia.

### 4.5 A mano y por variable, la misma regla (CD-L03-23)

| Regla | Qué filas pueden moverla | A mano en la ventana | Por variable |
|---|---|---|---|
| Dominio | todas | bloquea | bloquea |
| Medio frente que deja de caber | holgura horizontal, peralte | bloquea | bloquea |
| Solo formado | peralte | bloquea | bloquea: ningún plan lo vincula en un rack estructural |
| Altura de cabecera | holgura vertical | avisa en la barra (**nuevo**) | avisa (**nuevo**) |
| Claro entre desviadores | holgura vertical, longitud, primer nivel | avisa en el panel, como hoy | avisa (**nuevo**) |
| Celdas donde no cabe ninguna parrilla | holgura horizontal | avisa en el panel, como hoy | avisa (**nuevo**) |

- La segunda columna orienta al lector. **No es un filtro**: el validador corre todas las reglas en todo cambio. Una fila nueva no declara qué
  avisos le tocan.
- La holgura vertical mueve el claro porque sube los largueros (`A/Systems/Selective/SelectiveDesviadorPlan.cs:319-322`). La horizontal cambia el
  ancho de cada frente y, con él, cuántas parrillas caben (`SelectiveGeometryResolver.cs:119-120`; `SelectiveParrillaPlan.cs:107`).
- Las reglas de larguero y separador estructural no dependen de ninguna de las seis filas y siguen en su sitio.

### 4.6 Variables, «Actualizar todo», BOM

- Un cambio de variable redibuja los racks que usan cualquiera de las seis propiedades, en la transacción única de hoy.
- La respuesta puede llevar avisos por rack. La vista previa no los adelanta (CD-L03-68).
- Eliminar una variable materializa su último valor en la selección que gobierna.
- **Un rack con un vínculo que no resuelve afecta a los demás** (CD-L03-66). Es la regla de hoy, y vale también para un vínculo de familia que falla
  cerrado: aborta el total del BOM del dibujo (`P/KindHandlers/SelectiveKindHandler.cs:70-78`; ADR-0034 §10) y bloquea cualquier lote de Variables que
  cambie una variable que ese rack usa (`A/ProjectVariables/ProjectVariablesBatch.cs:487-506`).
- Lo que cada medida mueve:

| Medida | Dibujo | BOM |
|---|---|---|
| Saque del tope | cuánto sobresale el bloque | **no cambia**: cuenta topes por su longitud (`A/Systems/Selective/SelectiveBomBuilder.cs:298-349`) |
| Longitud del desviador | largo del bloque | cambia la longitud de la pieza (`:215-250`) |
| Primer nivel del desviador | altura del primer bloque | no cambia |

## 5. Semántica de fallo

| Caso | Resultado |
|---|---|
| Efectivo vinculado fuera del dominio | Rechazo en el campo. Persistido: vínculo roto reparable, con su dominio en el texto. Nunca se dibuja el respaldo |
| Vínculo cuyo elemento **no está** | Falla cerrado: «El vínculo de «Saque del tope» no tiene a qué aplicarse: el rack no tiene ningún tope» |
| Elemento **desconocido** | Falla cerrado: «El catálogo de productos no conoce la pieza «<ElementId>»: devuélvela al catálogo para abrir este rack» |
| **Dos o más** de la familia | Falla cerrado: «El rack guarda dos topes y no se puede saber a cuál corresponde el vínculo» |
| **Sin productos** | Falla cerrado: «El catálogo de productos no trae ninguna pieza de seguridad. Puede que no se haya podido leer» |
| Familia ausente y sin entrada | Se omite. No es un error ni un diagnóstico |
| Escribir sin destino presente | Rechazo. No se crea la selección. Ninguna ruta de U1 deja guardado un vínculo sin elemento (U-20) |
| Dominio desconocido para esta versión | No admite ningún valor |
| Avisos que no se pueden calcular | Se escribe. El aviso dice «No se pudo comprobar…» |
| Escritura rechazada | Registro, vistas y estado confirmado del borrador intactos. Su aviso no se muestra como confirmado |
| Rack nuevo con vínculos, y registro inutilizable, variable que ya no existe, valor que cambió o productos que cambiaron | No se inserta ninguna vista, con la causa y qué hacer (§6.3) |
| Reparación en Variables cuya fuente o causa ya no es la que el usuario confirmó | Cero escrituras de todo el lote, con la causa (§8.2) |
| Rack nuevo insertado y confirmación que no cuadra | El rack queda en el dibujo, **no** queda «Limpio», y la respuesta dice qué hacer (§6.3) |
| El clásico o «Editar seguridad…» cambian o quitan algo vinculado | Rechazo de todo, con remisión al panel de la ventana |

**Ninguno de los cuatro fallos de destino se repara** (CD-L03-67). Son un solo resultado nuevo, «destino no utilizable», con cuatro textos. La página
Variables lista ese rack como bloqueado, con su causa, igual que los que hoy no se pueden reparar.
- U-20 garantiza que ninguna escritura de U1 deja un vínculo sin elemento. Solo se llega ahí si una pieza cambia de tipo en el catálogo, y se
  arregla devolviéndola.
- ADR-0043 D18 no cambia. La razón «fuera del dominio», que ya existe, cubre las tres medidas nuevas.

## 6. Ventana: observación, puerta, inserción y copia

### 6.1 Observación y R0..R3

- La observación de apertura tiene **una entrada por cada fila**, con tres datos: **destino** (rack; presente con su `ElementId`; ausente;
  indeterminado; sin productos), **estado** (fuente y literal) y **efectivo**. Hoy omite lo que no tiene estado y no guarda el destino
  (`A/Systems/Selective/SelectiveOpeningObservation.cs:60-67`). La igualdad sigue siendo por valor y exacta.
- **Identidad del destino: el `ElementId`.** Basta porque un vínculo exige una sola selección de su familia (§2.2): si aparece otra, el destino pasa a
  «indeterminado» y R1 rechaza (AR-L03-10).
- **R0.** Un rack del dibujo exige observación, como hoy. Un rack nuevo no la tiene: lo decide §6.3.
- **R1: apertura contra dibujo**, y nada más. Si una fila pertinente tiene otro destino, otro estado u otro efectivo, se rechaza. Cubre el
  elemento que otro sustituyó, aunque su número sea el mismo, y la variante que salió del catálogo.
- **R2: dibujo contra final.** Aquí entran los cambios locales: añadir el elemento y vincularlo, cambiar de variante, desvincular, quitar.
- **R3.** El encaje por `Inputs`, sin cambio. No lleva avisos (§6.5).
- **Retirada indivisible** (AR-L03-10). Quitar el elemento produce un solo estado final, «ausente», que es un valor propio: ni nulo ni literal.
  El reconciliador retira la entrada y el elemento **a la vez**. Hoy congelaría primero el literal (`LinkedPropertyReconciler.cs:184-206`) en
  una selección que ya no existe, y rechazaría una retirada legítima. Las dos mitades sueltas se rechazan: elemento quitado con un final que no
  es «ausente», y final «ausente» con el elemento puesto.

### 6.2 El borrador

- Los valores por rack de las filas viven en un solo sitio y se escriben en el diseño al componerlo. `PostPeralte`, `PalletTolerance` y
  `VerticalClearance` delegan en él. Los de familia viven en la selección que gobierna. Los dos se leen y escriben con §2.2.
- La admisión y `SetLinkedSource` siguen siendo atómicos por propiedad. Las dos recorren filas, sin ramas por nombre.
- **Invariante que usa §6.3:** todo diseño aceptado en un borrador pasó la guarda del medio frente contra el anterior aceptado.

### 6.3 Inserción de un rack nuevo (condición 5, según CD-L03-51 y AR-L03-08)

**Sin vínculos, el camino de hoy, byte a byte**: mismo plan, sin documento adjunto, mismo JSON, el registro leído después. El clásico y la
biblioteca clásica solo usan este.

**Con vínculos,** la orden RACKSELECTIVONUEVO:
1. **Lee y acredita** el registro, y **carga los productos**, antes de planificar. Los productos se cargan una sola vez por orden. Hoy lee el
   registro después de colocar (`P/VentanaRackCad/RackCadRackDoorCommands.cs:566-572`) y `SelectiveNew` carga los productos otra vez
   (`P/Views/RackViewBatchProducts.cs:31`).
2. **Resuelve el nombre** con la función de hoy (`P/Systems/Shared/RackNewRackName.cs:17-25`). Es la que usa el despacho, y un nombre ya asignado
   lo devuelve igual. Resolverlo antes no cambia el resultado.
3. **Decide** (`PlanNewRack`, en Application). Rechaza entero, con cero colocaciones, si:
   - el registro no se puede usar, o los productos no permiten medir el encaje (`SelectiveSplitFitGuard.HasCatalog`, con su texto de hoy);
   - los productos **no son los mismos** con que se resolvió el borrador;
   - un vínculo no resuelve, o su efectivo no es **exactamente** el que el borrador mostraba;
   - el candidato incumple el dominio de un vínculo, «solo formado», o no se puede resolver;
   - o falla alguna comprobación de hoy: petición, identidad, vistas dibujables.
4. **Sella.** El reconciliador genera **un** documento con su Id y su nombre definitivos. La orden guarda dos cosas en sus variables: ese texto y
   su observación (§6.1), que es lo **acreditado**: destino, estado y efectivo de cada fila.
5. **Coloca.** El texto viaja opaco en la petición y todas las vistas lo llevan idéntico. `DispatchInsertion` no devuelve nada y no hace falta que
   lo haga: **el sello nunca sale de la orden**. `SelectiveNew` prepara las vistas con **los productos de la orden**. Se dibuja el sistema del
   borrador, que es el del documento sellado: mismos productos, mismos efectivos y mismo diseño.
6. **Confirma.** Relee vistas y registro, y vuelve a acreditar con esa segunda lectura y los mismos productos. Confirma solo si:
   - hay al menos una vista, una sola autoridad y apertura, como hoy;
   - la autoridad releída es el documento sellado;
   - la observación releída es **igual** a la acreditada: mismas fuentes, mismos literales, mismos destinos y mismos efectivos exactos.

   Sin vínculos, la regla es la de hoy: todos literales.

**Qué pasa si se interrumpe:**

| Momento | Dibujo | Borrador | Respuesta |
|---|---|---|---|
| Esc antes de la primera vista | nada | sigue siendo nuevo, con sus vínculos | la de hoy: no se insertó |
| Esc entre vistas | quedan las colocadas, cada una con el documento **completo** (I-55) | insertado; se confirma sobre las que hay | la de hoy, con su número |
| Colocado, y la confirmación no cuadra | el rack queda, con el valor acreditado | insertado y sin confirmar, como hoy: no queda «Limpio» ni puede escribir | si cambió un valor: «… está dibujado con el valor anterior de «X». Ciérralo aquí y ábrelo con RACKEDITAR: al guardar se redibuja con el vigente» |

La salida es RACKEDITAR porque, al reabrirlo en la ventana, el rack estaría «Limpio» y «Actualizar» pide un cambio
(`U/VentanaRackCad/SelectiveEditorViewModel.cs:898`); el clásico redibuja todas las vistas al guardar (`P/RackSelectivoCommands.cs:311-325`).

**Los mismos productos** (AR-L03-21). La geometría depende de ellos aunque ningún efectivo cambie (`SelectiveGeometryResolver.cs:118-130`). No hace
falta comparar geometrías: basta saber si los productos son los mismos.
- El proveedor guarda **una** instancia por carpeta y la entrega mientras los archivos no cambien
  (`A/Catalogs/JsonRackCatalogProvider.cs:51-52, 75-92`). La ventana y las órdenes lo usan (`U/UiSupport.cs:88`; `P/RackCatalogLoader.cs:22`).
- El borrador ya conserva los productos con que se resolvió. La petición lleva esa referencia, y `PlanNewRack` exige que sea **la misma instancia**
  que cargó la orden.
- INFERENCE: ventana y órdenes comparten el proveedor porque viven en el mismo proceso. Si no fuera así, toda inserción con vínculos se rechazaría:
  OV-01 lo vería al primer intento.
- «Volver a abrir» y «Duplicar» toman los productos vigentes: la ventana los pide cada vez que crea un borrador
  (`U/VentanaRackCad/RackCadWindowViewModel.Drafts.cs:216, 228`).
- Guardar un archivo del catálogo sin cambiar nada también cuenta como cambio. Cuesta un «Volver a abrir».

**Si un valor o los productos cambiaron antes de insertar,** el borrador **no se refresca** (CD-I74-07). La respuesta lo dice, con el valor de antes
y el de ahora, y las salidas: «Pulsa «Volver a abrir» para seguir con 3.5, o desvincula «Holgura horizontal» para quedarte con 3». Si la variable ya
no existe, solo la segunda (pregunta 1). Si lo que cambió son los productos, solo la primera.
- Los únicos caminos que adoptan valores nuevos son «Duplicar» y «Volver a abrir», y los dos pasan la guarda (§6.4).
- La inserción nunca adopta un efectivo ni una geometría distintos de los que mostraba el borrador. Por eso el encaje ya está comprobado por el
  invariante de §6.2. Un medio frente que ya no cabía en el original no bloquea, igual que a mano.

**C-R3-1, en corto.** I-55 coloca cada vista en su transacción y prohíbe una externa (`INV-TX-1`; `P/Views/RackViewBatchDriver.cs:52-53`). La
inserción no escribe el registro ni otro rack, así que una vista colocada ya es completa. ADR-0034 §7 exige una transacción para la
**propagación**, que escribe registro, geometría y payloads a la vez: eso no cambia. I-48 V8-R01 pide acreditar cada lectura usada: aquí son
dos, pasos 1 y 6, y las dos se acreditan.

### 6.4 El plan de la copia: «Duplicar» y «Volver a abrir» (AR-L03-09, 14, 19, 20)

1. **Foto** del original: su portador, su último diseño válido con su sistema ya resuelto, sus estados finales y sus filas de «Propiedades».
   «Duplicar» la toma al pulsar; «Volver a abrir», al llegar la lectura.
2. Con la respuesta del registro, el mismo reconciliador genera el documento completo de la copia. Las entradas cuya fuente no cambió se conservan
   **como están**, con sus datos desconocidos, igual que los de la raíz y el literal congelado crudo. No se recrea nada a partir de estados. Hoy la
   copia es `SelectivePalletDesignDocument.From(diseño)` (`RackCadWindowViewModel.Drafts.cs:471`).
3. **Guarda.** El validador compara el encaje del original, tal como se resolvió, con el de la copia, con los productos y los valores vigentes. Un
   medio frente que cabía y deja de caber impide la copia; uno que ya no cabía no cuenta. No se adopta nada antes de este paso.
4. Ese documento es el **portador** de la copia, y con él se inserta (§6.3). La primera inserción conserva lo mismo que conservó la copia.

| | Identidad y nombre | Dónde queda |
|---|---|---|
| «Duplicar» | Id nuevo, sin nombre | borrador nuevo, con el siguiente número |
| «Volver a abrir» | los del borrador | en su puesto. El editor se sustituye solo si todo lo anterior salió bien |

- Un borrador nuevo tiene portador desde que nace: el documento de los valores por defecto, o el que hoy sale de la plantilla.
- MEASURED: hoy ningún borrador nuevo trae datos desconocidos. Una plantilla los pierde al abrirse, porque pasa por el diseño, y eso es de U3. La
  regla se fija en el portador para que no dependa de ese hecho, y se prueba con un portador que sí los lleva (P-L03-41).

### 6.5 Portadores de los avisos

| Camino | Anterior | Candidato | Dónde lo ve el usuario |
|---|---|---|---|
| Edición en el borrador | sistema resuelto antes de la edición | el resuelto después | alturas, en la barra del editor; claro y parrillas, en su panel, como hoy |
| «Duplicar», «Volver a abrir» | el sistema del original | el de la copia | en el texto con que se abre. Es la misma llamada de la guarda |
| Variables | el documento del consumidor con el registro **base**; `A₀` si se repara | `E` del plan | respuesta (`VariablesDoorWritten`) |
| «Actualizar todo», **fase de Variables** | igual | igual | `UpdateAllApplied.Warning`, que ya existe |

- **No se repite** en Actualizar, Insertar vista, rack nuevo ni en la fase de racks de «Actualizar todo» (CD-L03-68). R1 y R2 rechazan todo efectivo
  que cambió (`A/VentanaRackCad/RackCadRackDoor.cs:386-425`; la fase de racks se planifica otra vez con el registro de ese momento,
  `P/VentanaRackCad/RackCadUpdateAllCommands.cs:302-312`). Esas rutas solo escriben lo que el borrador ya avisó. La inserción de un rack nuevo, igual
  (§6.3).
- **Si otro editor cambió el rack en el dibujo** (AR-L03-24), ese caso ya tiene su propio aviso, más fuerte, y es una decisión del Owner («Avisar y ofrecer
  releer»): la ventana marca el editor «El dibujo cambió», y «Actualizar» con cambios **pregunta antes** «¿Escribir el borrador encima de lo que hay ahora en
  el dibujo? Si la orden que corrió cambió este rack, ese cambio se pierde» (`U/VentanaRackCad/RackEditorDrawingChange.cs:23-36, 85-92`;
  `U/VentanaRackCad/SelectiveEditorViewModel.cs:1707`). «Insertar vista…» se bloquea (`SelectiveEditorViewModel.Insert.cs:105`) y «Actualizar todo» hace la misma
  pregunta antes (`U/VentanaRackCad/RackCadWindowViewModel.UpdateAll.cs:48-53`). U1 conserva esa frontera y la prueba con el caso de la cabecera (P-L03-21).
- Solo `VariablesDoorWritten` gana un miembro, opcional y al final: la página compone su propio texto al escribir
  (`U/VentanaRackCad/VariablesPageViewModel.cs:716-723`).
- El aviso de Variables se calcula una vez por plan, sobre lo que se escribe. Si se vuelve a planificar, se vuelve a calcular (AR-L03-05).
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

## 8. Validador, propagación y avisos

### 8.1 El validador antes/después

Función pura de Application: `(anterior opcional, candidato, contexto) → hallazgos`. Cada hallazgo lleva regla, lugar, severidad, si es nuevo o
peor, y el texto de su dueño.

| Regla | Dueño del criterio y del texto | Severidad | Identidad del hallazgo | Nuevo | Peor |
|---|---|---|---|---|---|
| Medio frente que cabía y deja de caber | `SelectiveSplitFitGuard` → `SelectiveSegmentFit` | **bloqueo** | fondo y frente, como hoy | cabía y no cabe | — |
| Efectivo vinculado o literal nuevo fuera del dominio | `LinkedPropertyDomains` | **bloqueo** | la propiedad | siempre; no depende del anterior | — |
| Cabecera personalizada baja o distinta | `SelectiveCabeceraHeightReview` | aviso | fondo y poste | no había | pasa a `Severe`, o sigue `Severe` y le falta más |
| Claro entre desviadores menor que su longitud | `SelectiveDesviadorPlan` | aviso | **una por rack: el claro más corto** | no había ninguno | falta más que antes (longitud − claro) |
| Celdas donde no cabe ninguna parrilla | `SelectiveParrillaPlan` | aviso | la celda, frente y larguero | la celda no estaba | — |

- **Claro del desviador** (AR-L03-15). `ClearanceIssue` no dice la cara, y no hace falta: el panel ya muestra un solo hallazgo por rack, el más
  corto (`A/VentanaRackCad/SelectiveSafetyView.cs:363`). U1 usa ese mismo agregado. Si el más corto cambia de poste y no falta más, no es
  nuevo. El criterio geométrico no cambia.
- **Textos.** El del claro y el de las parrillas los compone hoy el panel (`U/VentanaRackCad/RackCadSafetyPanel.cs:650-657, 817-818`). Pasan **tal
  cual** a su dueño en Application; el panel y los demás caminos los piden allí. El nombre del poste entra como dato.
- **No tiene criterios numéricos propios.** Compara por regla e identidad lo que dicen los dueños.
- **No crea bloqueos que la mano no tenga** (§4.5). Qué es bloqueo y qué es aviso lo dice esta tabla; el llamador no lo elige.
- **No compone `RackOutputDecision`** ni consulta `RackOutputVerdict`. Son dos fronteras (AR-L03-03): esta decide si se **escribe**; la de
  ADR-0054 D4, si un rack puede **salir** a BOM, cotización o dibujo.
- Anterior y candidato se miden con el mismo contexto. En la copia de un borrador (§6.4), el anterior es el que ya se resolvió, con sus productos.

**Los cuatro invariantes de CD-I74-05 (según V3 §11) se conservan:** `SelectiveSegmentFit` es el único dueño del encaje; se compara anterior
contra candidato; un defecto histórico ajeno no bloquea; uno que deja de caber rechaza la operación entera.

Lo usan la ventana (admisión, recomposición, «Duplicar» y «Volver a abrir»), la puerta (R3), la inserción (dominio, §6.3), el plan de Variables y
`RegistryCommit`.

### 8.2 `RegistryCommit`

- **Ámbito y disparo, sin cambio** (V3 §8): racks con la entrada de alguna propiedad con encaje, y cambio exacto de su efectivo. Un rack con
  solo la holgura vertical sigue fuera. `RegistryCommitAccreditationTests.cs:508-522` no cambia.
- Llama al validador solo para las reglas de bloqueo de ese ámbito. Los pasos, `A₀`, `SameFit` y los textos quedan iguales.
- `A₀` sigue siendo solo para la reparación.

**Reparaciones acreditadas** (AR-L03-18). El hueco existe hoy y alcanza a la holgura vertical; con U1 alcanzaría también a las tres medidas nuevas:
- el lote de la página arma su plan final **sin las observaciones** de cada reparación (`A/ProjectVariables/ProjectVariablesBatch.cs:389-403, 505`);
- por eso, una reparación sola de un vínculo fuera de `Inputs` no se relee al escribir (`RegistryCommit.cs:157-166`), y una combinada con cambios de
  variables termina antes de mirar las reparaciones (`:204-229`, frente a `:252-267`);
- la orden planifica de nuevo con lo que lee en ese momento (`P/VentanaRackCad/RackCadVariablesDoorCommands.cs:83-87`). Si la fuente cambió después de
  confirmar, repara otra cosa sin decirlo;
- y la comprobación que existe compara la causa, no la fuente: `=X` cambiada por `=X+1`, con la misma X ausente, pasa (`PlanReadSet.cs:272-298`).

**La fuente se compara al planificar, en la orden; el commit sigue con la regla de D19 y D20, sin ampliarla** (AR-L03-22, 23). Cambia en tres sitios:
1. **La petición de la página lleva el conjunto que el usuario confirmó**, el del plan que la página ya calculó: por cada reparación, rack, propiedad,
   fuente completa por contenido canónico (con sus datos desconocidos) y causa.
2. **La orden planifica de nuevo con el dibujo que acaba de leer** (hoy ya lo hace, `P/VentanaRackCad/RackCadVariablesDoorCommands.cs:85-87`) y exige que el
   conjunto nuevo sea **exactamente** el confirmado. Si falta, sobra o difiere una reparación, se rechaza con el texto que ya existe para «cambió en el
   dibujo desde que se leyó la página» (`A/VentanaRackCad/RackCadVariablesDoor.cs:81`). Si apareció una causa fatal, `RepairBrokenRack` ya bloquea el
   rack **entero** (D18). Un vínculo sano añadido después no se pierde: el documento que se escribe sale de esa misma lectura. «Actualizar todo» usa la
   misma petición y queda cubierto.
3. **El plan del lote conserva las observaciones** de cada reparación: todas sus decisiones y, de los vínculos que quedan, un resultado por símbolo,
   medido contra el registro que el lote dejará. `RegistryCommit` las comprueba también cuando el registro se reemplaza. Es la comprobación de hoy,
   la de la causa (D20), que el lote se saltaba.

- **Por qué no hace falta más en el commit.** Entre el paso 2 y la escritura no hay gesto, diálogo ni espera: es la misma orden, en la misma llamada
  (`RackCadVariablesDoorCommands.cs:85-98`). D19 excluye a propósito el authored de los racks y los cerrojos adicionales (ADR-0043:1803-1811), y D20
  excluye «cobertura implícita de sus carreras» (`:1894-1899`). U1 no cambia ninguna de las dos, así que el ADR-0055 no necesita otro punto. La ventana
  donde sí puede cambiar el dibujo, entre la confirmación en la página y la orden, la cierra el paso 2.
- La ventana clásica de variables no cambia: su bucle es modal y relee en cada vuelta (D19).
- El **ámbito de encaje no se amplía**: que un plan con observaciones se relea ya es la regla de hoy (`:163-165`).

### 8.3 Los avisos

- **Alturas: qué mira.** Cada cabecera personalizada **efectiva del sistema resuelto** (`SelectiveCabeceraAuthority.UsableCustomAt`), en todos
  los fondos. Así cubre también una receta que venga de una «cabecera tipo» (I-75, §15).
- **Alturas: las dos severidades**, `Severe` e `Informative`. ADR-0032 D9 avisa cuando la altura **difiere** de la resuelta, no solo cuando queda
  baja. Los nombres y su presentación son del dueño de la regla.
- **Solo lo nuevo o peor**, según la tabla de §8.1. «Le falta más» usa la tolerancia de 0.5 in de la propia revisión.
- **Un solo mensaje por rack**, con las alturas severas primero, hasta seis lugares por regla y «y N más».
- **Dónde**, solo en los cuatro portadores de §6.5.
- **Disparo:** por variable, cambia el efectivo exacto de alguna fila; a mano, cambia el sistema resuelto (CD-L03-O2).
  Sin cambio, no hay aviso. Escribir una cabecera a mano conserva su aviso de hoy y no lo repite.
- **Nunca bloquean ni entran en el ámbito** de `RegistryCommit`.
- Sin productos, o si el anterior no se puede acreditar: «No se pudo comprobar la altura de las cabeceras, el claro de los desviadores ni las
  parrillas». Una sola frase.

## 9. Contratos que cambian (M-05) y Consumes / Extends / Introduces

**M-05:**
- `SelectiveLinkedPropertyDescriptor`: gana los datos de §2.1. Los accesores pasan a un destino (rack o familia).
- `LinkedPropertyDomain`: un valor más. `LinkedPropertyDomains`: juicio exhaustivo y tabla de textos.
- Resolutor efectivo, reconciliador, preflight, lote, apertura, observación, `WithDesign` y exportación: forma con contexto. La forma sin él
  queda como «sin productos» y no se usa en `src/`.
- `SelectiveEffectiveOutcome` (los valores 1 a 6 no se mueven) e inspección (`BindingInspection`): **un** valor más, «destino no utilizable», con
  el texto de su causa. `RepairDecisionReason` no cambia.
- Observación: destino con identidad. Estados finales: «ausente» es un valor propio.
- `SelectiveDesviadorPlan` y `SelectiveParrillaPlan`: exponen el hallazgo agregado y su texto. Sus criterios no cambian.
- `VariablesWritePlan` y `VariablesDoorWritten`: avisos opcionales al final. Ningún otro plan ni respuesta los lleva.
- `VariablesDoorWrite`: reparaciones confirmadas, opcional; la orden las compara, fuente incluida (§8.2). `RegistryCommit` no compara fuentes.
- `PlanNewRack` y `ConfirmSelectiveInsertion`: reciben registro, contexto, nombre y lo acreditado.
- `SelectiveDoorWrite`: portador y productos opcionales de un rack nuevo. `RackDesignWritten`: marca opcional de «borrador anticuado».
- `SelectiveInsertionRequest`, `NewRackRequest` y `SelectiveNew`: documento opaco y productos opcionales. Nulo = hoy.

**Consumes:** I-74 Lote 01 (V5) y Lote 02 (V3, desde su rama, decisiones §§11-12); I-47/ADR-0034; I-48; I-49/ADR-0043; I-43/ADR-0032 D9;
I-55/ADR-0042 (colocación); I-60 (nombre); I-64/ADR-0052; I-72/ADR-0054 D4.

**Extends:**
- Linked Properties: la fila completa, el destino «familia» y el contexto.
- La extensión del Lote 02: U1 **reemplaza** su punto de extensión (etiqueta, `ValueOf`/`PutValue`, `LinkableFields`, `Inputs`) por la fila.
- El lote de Variables: sus reparaciones se acreditan al escribir (§8.2).
- La inserción de la ventana: documento opaco para el Selectivo, como ya existe en Dinámico (`SourceDesignJson`).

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
| M-03 | sí | vincular desde el borrador y al duplicar; «Volver a abrir»; crear espera una lectura; tres campos; avisos |
| M-04 | sí | destino no utilizable, sin productos, dominio exhaustivo, confirmación por efectivo, productos que cambiaron, reparación que ya no es la confirmada, aviso que no se pudo comprobar |
| M-05 | sí | §9; incluye el resolutor (CD-L03-50) |
| M-06 | sí | la fila y el contexto como punto de extensión |
| M-07 | sí | FOUNDATIONS y guías |
| M-08 | sí | §11 |

**EXP:**

| EXP | Estado |
|---|---|
| 01 | C-R2-1, C-R2-2, C-R3-1 y C-R3-2 cerradas por los dos revisores. El Discovery queda cerrado (decisiones §14) |
| 02, 06 | cerradas: tabla de reglas y centinelas (R1-5, R1-6, R2-5) |
| 03 | sin activar en U1: el camino del clásico y el de biblioteca están medidos (R1-2, §7) |
| 04 | tabla entregada (R3-4) |
| 05 | «un vínculo nunca pasa a otro elemento» es U2; en U1 lo cubren «una sola de la familia», «indeterminado» y la identidad (P-L03-06, 38) |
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
| **CD-I74-05**, según V3 §11 | La guarda cubre `Inputs`; `SelectiveSegmentFit` único dueño; anterior contra candidato; sin defectos ajenos; rechazo total | Los cuatro invariantes, iguales. La guarda es una de las reglas que compone el validador, e `Inputs` sale de las filas con encaje. Cubre también «Duplicar» y «Volver a abrir» |
| **CD-I74-07** (`decisions/I-74.md:46`) | Rechazar y reabrir ante borradores desactualizados; sin refresco ni rebase semántico | **No cambia.** Un rack sin insertar no se puede cerrar y reabrir sin perderlo: «Volver a abrir» es ese mismo gesto, hecho por el usuario y con la guarda (§4.2). Nada se refresca solo. El Coordinador retiró la excepción de CD-L03-56 |
| **CD-I74-08** (`decisions/I-74.md:47`) | Vincular después de la primera inserción; ninguna expresión que se pierda al insertar; comunicar la limitación; la creación paramétrica queda pendiente | Se vincula **desde el borrador** en un rack nuevo y en «Duplicar» (CD-L03-01). «Ninguna expresión que se pierda al insertar» sigue y es U-13. La limitación solo se comunica cuando el registro no se pudo leer y en plantillas |
| **CD-L03-03 y CD-L03-25** (`decisions/I-74-L03.md:66, 156`) | «Plantilla o copia» que llega a un dibujo sin la variable: número y aviso | Para la **plantilla**, igual (U3). Para **duplicar o insertar un rack nuevo**: no se sigue y se dice por qué (CD-L03-O1) |
| **CD-L03-37** (`decisions/I-74-L03.md:212`) | El aviso de alturas corre al cambiar la holgura vertical, a mano o por variable | Corre con cualquier cambio que mueva las alturas (CD-L03-O2) |
| **V5 §1**, no-objetivos | Vincular un rack no insertado | Retirado: es alcance de U1 |
| **V5 §3** (`:74`) | «Duplicar» del borrador nace sin vínculo y con el efectivo como literal | La copia conserva cada vínculo, propio |
| **V5 §4** (`:109-111`) | Rack nuevo y «Duplicar», solo literal; tras la primera inserción, el mismo editor sigue solo literal | Vinculables si el registro se leyó al crear el borrador; tras insertar, siguen igual |
| **V5 §6.1, R0** (`:218`) | Un rack nuevo no tiene observación y solo admite finales literales; `PlanNewRack` rechaza lo demás | Un rack nuevo no tiene observación. `PlanNewRack` admite finales vinculados que se acreditan contra el registro releído y cuyo efectivo es el del borrador; si no, rechaza entero |
| **V5 §6.1, observación y R1** | Una propiedad sin estado se omite; se comparan fuente, literal y efectivo | Cada fila tiene su entrada, con su destino e identidad. R1 compara también el destino |
| **V5 §6.2** (`:263`) | «Duplicar»: la copia nace sin vínculos | La copia lleva el documento completo de su original, con valores vigentes que pasaron la guarda. «Volver a abrir», igual, en su puesto |
| **V5 §6.3** (`:294, 333`) | La primera inserción se confirma con vista colocada, autoridad única, apertura y **todos los estados literales** | «… y la autoridad es el documento sellado, y destinos, estados y **efectivos exactos** releídos son los acreditados». Sin vínculos, sigue siendo todos literales |
| **V5 I-01** (`:510`) | Una sola entrada nueva en el catálogo; descriptor mecánico | Tres filas más; el descriptor sigue mecánico y sin reglas |
| **V5 I-10** (`:519`) | «Duplicar» de la ventana exporta el efectivo, como la biblioteca | «Duplicar» conserva token, fuente y literal, como RACKDUPLICAR. La biblioteca no cambia |
| **V5 I-13** (`:522`) | Un rack no insertado, o insertado en el mismo editor, no se vincula; `PlanNewRack` rechaza lo no literal | U-12, U-13 y U-14 |
| **V5 I-15** (`:524`) | El clásico: propiedad no declarada con `v == e` exacto; `R(e)` solo para el peralte; si no, rechazo | Igual, y vale para las filas de familia y para «Editar seguridad…». Retirar la familia de una propiedad vinculada cuenta como cambio: rechazo |
| **V3 §1**, no-objetivo (`I-74-L02-proposal-v3.md:45`) | Una guarda de alturas para la holgura vertical | Sigue sin haber **guarda**. Hay **aviso** (§8.3) |
| **V3 §1**, no-objetivo (`:46`) | Vincular un rack no insertado | Retirado |
| **V3 §2**, tablas | `LinkableFields`, etiquetas, `ValueOf`/`PutValue` e `Inputs` son cuatro autoridades | Una: la fila. Las que quedan son vistas derivadas |
| **V3 §4.2** (`:134-140`) | Rack nuevo, «Duplicar» y plantilla: campo literal de respaldo con `LinkLaterText` | Solo para plantilla y para un registro que no se pudo leer |
| **V3 §4.4** | Dos dominios | Tres, con juicio exhaustivo |
| **V3 §4.6** (`:198`) | «La holgura vertical no entra en el encaje: no dispara nada (D-L02-05)» | «La holgura vertical no dispara la guarda de encaje. Si cambia su efectivo, se revisan las alturas de cabecera y se avisa conforme a D9, sin bloquear la escritura» (AR-L03-05, literal). Avisa también del claro entre desviadores |
| **V3 §8**, ámbito y disparo | Por entrada y por efectivo de `Inputs` | **No cambia.** Un plan que lleva observaciones se relee: ya era así. Ahora el lote de Variables las lleva cuando repara (§8.2) |
| **V3 L-01** | El catálogo no gana entradas; el descriptor gana solo `Domain`; tres tablas cubren el catálogo | U-01 y U-02: seis filas y ninguna tabla paralela de metadatos |
| **V3 L-04** | Rechazo por encaje en borrador, R3 y `RegistryCommit` | Igual, y también en «Duplicar» y «Volver a abrir». La inserción de un rack nuevo solo admite el efectivo y los productos que el borrador ya pasó por la guarda (§6.3) |
| **V3 L-06** (`:347`) | Con solo el peralte en juego, textos y comportamientos idénticos a los del Lote 01, con tres excepciones | Igual, con **tres excepciones más**: (1) el peralte se vincula desde el borrador de un rack nuevo, y «Duplicar» conserva su vínculo; (2) la respuesta de un cambio por variable puede llevar avisos; (3) una reparación en Variables se rechaza si su fuente o su causa ya no son las confirmadas. Los textos no cambian |
| **V3 L-07** (`:348`) | Sin vínculo, ningún rack cambia de dibujo; su conducta en la ventana cambia solo en lo que declara V3 | Ningún rack sin vínculo cambia de dibujo. Su conducta cambia además en **cuatro** cosas: (1) una edición a mano que mueva alturas puede avisar en la barra; (2) crear un Selectivo o duplicarlo espera una lectura; (3) en un rack nuevo, las holguras y el peralte son campos vinculables; (4) saque, longitud y primer nivel son campos vinculables, con su confirmación, su sintaxis, los textos de dominio de §4.4 y las fronteras con texto vivo |
| **V3 L-08** | El Plugin no cambia | Retirado para U1: las órdenes cargan el contexto y transportan documento, productos y avisos |
| **Decisión 12 de I-64** | La ventana no ofrece «=Variable» | Superada para todo lo vinculable de U1, incluido el panel de seguridad y los racks nuevos |
| **ADR-0043 D18** (`:1343-1368`) | Se reparan id ausente y fallo semántico; lo estructural y el tipo incompatible bloquean el rack entero | **No cambia** (CD-L03-67). Un destino no utilizable bloquea el rack y no se repara |
| **ADR-0032 D9** | Se avisa, no se corrige | **No cambia.** El aviso corre también cuando la altura resuelta cambia sin tocar la cabecera |
| **ADR-0034 §7** | Propagación en una transacción | **No cambia.** C-R3-1 fija que la inserción no es propagación |
| **I-55 `INV-TX-1`** | Sin transacción externa al colocar | **No cambia** |
| **ADR-0043 P24.8 y P24.9** | Duplicar conserva las entradas; la biblioteca guarda solo literales | **No cambian**. U1 cumple P24.8 en la ventana; P24.9 es U3 |
| **ADR-0054 D4** | Una sola composición del veredicto de salida | **No cambia** |

Queda fuera, y se deja dicho, la INFERENCE de R1-5 (hallazgo 3): la puerta de la ventana combina las reglas estructurales sin pasar por
`RackOutputVerdict`. U1 no la empeora ni la corrige (AR-L03-03).

## 12. Invariantes

| Inv. | Enunciado |
|---|---|
| **U-01** | **Costo.** Una propiedad nueva por rack, o por una familia que el panel ya edita, con un dominio que ya existe y **sin reglas cruzadas nuevas**, cambia en `src/` **una fila del catálogo y nada más**, y pasa por todas las rutas de §13, incluida la ventana real. Con reglas cruzadas (el ancho de la parrilla), cuesta la fila y su regla |
| U-02 | El catálogo es la única fuente de los metadatos que §2.1 lista. Es cerrado, inmutable y solo datos. Ninguna tabla paralela de metadatos vive fuera de él |
| U-03 | Solo el lector y el escritor llaman a los accesores de una fila |
| U-04 | Destino presente, ausente, indeterminado y sin productos; valor y centinela; vínculo inválido: ninguno se convierte en otro ni en un número |
| U-05 | En un literal gobierna la primera selección guardada, como hoy. Un vínculo exige que sea la única de su familia. Escribir nunca crea, redirige ni toca otra selección. Un vínculo nunca pasa a otro elemento en silencio |
| U-06 | Sin productos, un rack con vínculo de familia falla cerrado en todos los caminos; uno sin él hace exactamente lo de la base |
| U-07 | Un efectivo vinculado, o un literal nuevo, se admite si y solo si lo admite el dominio de su fila. Un dominio desconocido no admite nada. Un vínculo inválido nunca dibuja el respaldo. Un literal heredado que nadie tocó no se juzga |
| U-08 | El validador compone a los dueños, no tiene criterios propios y no produce un `RackOutputDecision` |
| U-09 | Por variable bloquea exactamente lo que bloquea a mano en la ventana el mismo valor; lo que a mano avisa, por variable avisa |
| U-10 | Los cuatro invariantes de CD-I74-05 y el ámbito y disparo de `RegistryCommit` se conservan |
| U-11 | El aviso corresponde a la escritura que se confirma, informa solo de lo nuevo o peor y nunca impide escribir. Una escritura rechazada no muestra aviso confirmado |
| U-12 | «Duplicar» y «Volver a abrir» conservan cada vínculo, o no hacen nada. Cada copia de «Duplicar» tiene su propio mapa. Nunca degradan a literal sin decirlo |
| U-13 | Un rack nuevo con vínculos se inserta con todos sus vínculos o no se inserta. Una acreditación antes de colocar y un documento, el mismo en todas las vistas |
| U-14 | La confirmación de la inserción exige la autoridad sellada y los destinos, estados y efectivos exactos acreditados |
| U-15 | Sin vínculos, la inserción produce el mismo JSON y las mismas vistas que la base, en la ventana, el clásico y la biblioteca |
| U-16 | El clásico y «Editar seguridad…» no ganan funciones y no pierden ni alteran un vínculo en silencio |
| U-17 | Sin esquema ni DTO nuevos. Ida y vuelta, también al duplicar e insertar: las entradas, sus datos desconocidos y el literal congelado que nadie tocó se conservan crudos; el literal sin vínculo se guarda como en la base |
| U-18 | Cada decisión mide y confirma con un solo contexto. Un rack nuevo con vínculos se dibuja con los mismos productos con que se acreditó y con que lo mostró el borrador |
| U-19 | Ningún borrador adopta un valor ni unos productos distintos de los que mostraba sin un gesto del usuario y sin pasar la guarda contra su último diseño válido. Si la guarda rechaza, el original queda intacto |
| U-20 | Elemento y vínculo se retiran en una sola operación. Ninguna escritura deja una entrada cuyo destino no esté presente |
| U-21 | Una reparación de Variables se escribe solo si el conjunto completo que la orden encuentra en el dibujo (rack, propiedad, fuente y causa) es el que el usuario confirmó, sin faltar ni sobrar. Si no, o si aparece una causa fatal, no se escribe nada del lote |

De V5 siguen vigentes I-01..I-17 con los cambios de V3 §11 y §11 de aquí; de V3, L-02, L-03 y L-05 tal cual, y L-04, L-06 y L-07 con lo de §11.

## 13. Obligaciones de prueba

Leyenda: **C** conductual con RED sobre la base; **C\*** conductual con RED retirando la corrección; **K** caracterización, verde en la base.
Nombres de clases, orientativos; `*` = nueva. La columna G es el gate que la cierra.

### 13.1 La batería de contrato

`LinkedPropertyContractTests*` recorre **todas las filas** por estas rutas: abrir, vincular a variable, fórmula, congelar, propagar, insertar,
duplicar, desvincular, eliminar la variable, reparar, BOM, ida y vuelta del documento. La siguiente propiedad añade **datos** (un valor válido,
otro inválido y cómo preparar el rack), no pruebas. La lista exacta de tokens va escrita en la batería (CD-L03-20).

Cada ruta corre con tres conjuntos de filas:

| Conjunto | Fila | Por qué |
|---|---|---|
| Producción | las de §2.1 | lo que se entrega |
| **Sintética de rack** | **profundidad de tarima** (`PalletDepth`, `Domain/…/SelectivePalletDesign.cs:38`; campo `depth`, `U/VentanaRackCad/SelectiveEditorViewModel.cs:2531`) | es una longitud en pulgadas, hoy literal, y su campo ya existe (AR-L03-13). Con un solo fondo es de todo el rack, y la prueba usa uno. Con varios es de cada fondo: eso es U2, y por eso no se activa |
| **Sintética de familia** | ancho de la parrilla | es el otro número de una familia. Solo para la prueba: su activación real necesita sus reglas cruzadas |

**La prueba del costo no puede pasar por un atajo** (AR-L03-13):
- la única sustitución es el catálogo, por el contexto. Ventana, vista, borrador y planes de la puerta son los de producción;
- la fila sintética de rack pasa por la **ventana WPF mostrada**: escribir `=X`, elegir en la lista, escribir, reabrir. La de familia, por el panel;
- **sin la fila**, el mismo recorrido no ofrece el vínculo y el documento con su token se rechaza;
- al cerrar G3 se mide el diff de **todo** `src/` que añade las tres filas reales.

**Cada prueba corre en el gate donde existe su adaptador** (AR-L03-13, 17):

| Gate | Rutas de la batería | Adaptador que las sostiene |
|---|---|---|
| G1 | resolver, fórmula, dominio, congelar, ida y vuelta | Application |
| G1 | propagar, eliminar la variable, reparar | página Variables, con su escritura |
| G1 | BOM | `SelectiveKindHandler.cs:70`, que recibe su contexto en G1 |
| G2 | abrir, vincular, escribir, desvincular | ventana y puerta |
| G2 | insertar, duplicar, volver a abrir | RACKSELECTIVONUEVO y la espera |
| G3 | las de familia: panel, observación, retirada, clásico, «Editar seguridad…» | inspector y clásico |

- Los adaptadores del Plugin no se ejecutan en las pruebas, porque necesitan AutoCAD: se comprueban por guarda de fuente, como hoy, y en la OV.
- **Menos pruebas repetidas.** Los casos de dominio, fuente y persistencia viven en la batería común. La ventana mostrada y el **sabotaje**
  (desconectar una ruta y ver caer su prueba) se reservan para cuatro fronteras que la batería no alcanza: página Variables, ventana y puerta,
  inserción y panel.

### 13.2 Tabla

| P | Inv. | Qué | RED esperado | Tipo | G |
|---|---|---|---|---|---|
| **P-L03-01** | U-01 | **Prueba del costo**, como la fija §13.1 | en la base, la ventana y el borrador lanzan o la ignoran: `ValueOf`, `PutValue` y `LinkableFields` no la conocen | C | 1 Application · 2 ventana (rack) · 3 panel (familia) |
| P-L03-02 | U-02 | Censo: lista exacta de tokens; cada fila completa; textos, campos e `Inputs` derivados. Para las tres de hoy, contenido y orden idénticos a la base | en G3 faltan tres tokens | C / K | 1, 3 |
| P-L03-03 | U-02, U-03 | Guarda de fuente: fuera del lector y del escritor nadie llama a los accesores; ninguna tabla de **metadatos** por `PropertyId` fuera del catálogo, con los mapas de estado permitidos; la fila no nombra servicios, UI ni productos | en la base los llaman 13 archivos de Application | C | 1 |
| P-L03-04 | U-04 | Lector: los cuatro destinos, y valor o centinela para vacío, 0, -1, 10.5 y válido | no existe | C | 1 |
| P-L03-05 | U-04 | Inspección: los cuatro textos de destino no utilizable, fuera del dominio y fuente rota son diagnósticos distintos; los cuatro primeros no se ofrecen para reparar. Catálogo vacío (lo que da una lectura fallida) y catálogo con piezas pero sin ese tipo dan textos distintos | no existe | C | 1 |
| P-L03-06 | U-05 | Dos topes y una bota con `TopeSaque` escrito. Literal: gobierna el primero y el resto del JSON no cambia. **Con vínculo: falla cerrado**, con los dos topes de distinto y del **mismo** `ElementId`. Documento y diseño eligen la misma selección | un accesor directo escribiría en `[0]`; tomar la primera aceptaría el vínculo | C | 1 |
| P-L03-07 | U-05 | Escribir sin destino presente: rechazo y documento igual | no existe | C | 1 |
| P-L03-08 | U-06 | Los 9 archivos del resolutor sin productos: rack con vínculo de familia → fallo con causa, también en el BOM; métricas → `CatalogUnavailable` | la base resuelve sin mirar los productos | C | 1, 2 |
| P-L03-09 | U-06 | Lo mismo con racks sin entradas de familia: resultados iguales con y sin productos | — | K | 1, 2 |
| P-L03-10 | U-06, U-18 | Guarda de fuente: en `src/` nadie usa la forma sin contexto; un solo contexto por decisión | la base tiene 18 llamadas | C | 2 |
| P-L03-11 | U-07 | Dominio: tabla con 0, 8, 10, 18, 9, 10.5, 10 ± 5e-7, 10 ± 2e-6, NaN y ±∞; un valor del enum fuera de rango no admite nada | en la base el tercer valor se juzga `> 0` | C | 1 |
| P-L03-12 | U-07 | El mismo dominio en literal nuevo, referencia, fórmula y vínculo persistido; un operando fuera del dominio sigue válido; sin redondeo | no existe | C | 1 |
| P-L03-13 | U-07 | Desviador vinculado a 10.5: diagnóstico y **ningún dibujo de 18**. Literal heredado 10.5: dibuja 18, no impide escribir y el documento conserva 10.5 | quitar la comprobación dibuja 18 (C\*); literal, K | C\* / K | 3 |
| P-L03-14 | U-07 | Un solo texto por dominio en sesión, borrador y campo; los dos de hoy, idénticos | el tercero diría «mayor que cero» | C / K | 1 |
| P-L03-15 | U-08 | Validador: defecto nuevo, previo que sigue, que empeora, que mejora, sin anterior. Cada texto es el de su dueño; los del claro y las parrillas, idénticos a los de hoy en el panel | no existe | C / K | 1 |
| P-L03-16 | U-08 | Guarda de fuente: el validador no nombra `RackOutputDecision` ni `RackOutputVerdict` y no declara constantes numéricas | — | C\* | 1 |
| P-L03-17 | U-09 | Paridad: para cada fila y una tabla de valores, el conjunto que bloquea a mano es el que bloquea por variable; lo mismo con los tres avisos | claro, parrillas y alturas no avisan por variable | C | 1, 3 |
| P-L03-18 | U-10 | Pruebas del Lote 02 de guarda, ámbito, disparo, `A₀` y textos, sin editar | — | K | 1 |
| P-L03-19 | U-11 | **Alturas por variable, de extremo a extremo**: rack vinculado solo por la holgura vertical; la variable sube en la página Variables, **se escribe** y la página muestra el aviso. La vista previa no lo adelanta | la base escribe sin avisar | C | 1 |
| P-L03-20 | U-11 | Alturas, controles: mismo efectivo → sin aviso; defecto previo igual → sin aviso; informativa nueva → aviso; informativa → severa → aviso; sin productos → «No se pudo comprobar» y se escribe | quitar la comparación repite avisos | C\* | 1 |
| P-L03-21 | U-11 | El aviso llega por cada portador de §6.5: borrador, copia, Variables y la fase de Variables de «Actualizar todo». Actualizar, Insertar vista y rack nuevo **no** lo repiten. Control (AR-L03-24): un borrador abierto con una cabecera baja; otro editor la corrige en el dibujo; «Actualizar» no escribe sin la pregunta «¿Escribir el borrador encima…?» | ninguno lo lleva | C | 1, 2 |
| P-L03-22 | U-11 | Plan descartado (R3, registro que cambió, otro rack del lote): cero escrituras, sin aviso confirmado, borrador en su estado confirmado. Al replanificar, el aviso se recalcula | adjuntar el aviso al plan lo filtra | C\* | 1, 2 |
| P-L03-23 | U-13, U-19 | `PlanNewRack` con vínculos: documento con las entradas, Id y nombre; rechazo con cero colocaciones si el registro no se puede usar, la variable ya no existe, o el efectivo difiere o está fuera del dominio. El borrador sigue igual y el texto da sus salidas. Un medio frente que ya no cabía no bloquea | la base rechaza siempre | C | 2 |
| P-L03-24 | U-13 | Dos vistas llevan el mismo JSON, el sellado. **Colocación parcial**: la vista colocada lleva el documento y el mapa completos, y se confirma. Cero vistas: nada escrito y borrador nuevo. Un nombre resuelto dos veces no cambia | la base escribe sin mapa | C | 2 |
| P-L03-25 | U-14 | Confirmación: enviada `=X` y leída `=X` → confirma; leída literal, otra variable u otra autoridad → no confirma | la base devuelve nulo con cualquier vínculo | C | 2 |
| P-L03-26 | U-15 | Rack nuevo sin vínculos: JSON idéntico desde la ventana y desde el clásico | — | K | 2 |
| P-L03-27 | U-16 | Clásico con tope y desviador vinculados: las seis filas de §7, con un efectivo de muchos decimales | en la base no existe el token | C | 3 |
| P-L03-28 | U-16 | Guarda de fuente: los archivos del clásico no nombran los tokens, el contexto ni el panel nuevo | — | K | 3 |
| P-L03-29 | U-12 | «Duplicar» desde la ventana: conserva referencia y fórmula; cambiar una copia no toca la otra; efectivo que cambió → nace con el nuevo y avisa; variable borrada, fórmula rota o sin registro → no duplica; desvincular en el original → duplica | la base nace literal | C | 2 |
| P-L03-30 | U-12 | Rack nuevo: con registro, campos vinculables; sin puerta, ocupado o ilegible, literales con su texto | la base siempre literal | C | 2 |
| P-L03-31 | U-05, U-20 | Panel: vincular un tope añadido en el mismo borrador; cambiar de variante conserva; quitar lista el vínculo y lo retira; «Descartar» lo recupera | no existe | C | 3 |
| P-L03-32 | U-16 | Panel en Dinámico y Push Back: mismos campos literales y mismos textos | — | K | 3 |
| P-L03-33 | U-17 | Ida y vuelta: entradas y literal congelado (vacío, 10.5) iguales tras abrir y escribir sin tocar, desde la ventana y el clásico; datos desconocidos conservados. Sin vínculo, lo de la base (K) | escribir siempre el literal declarado cambia 10.5 por 18 | C\* / K | 3 |
| P-L03-34 | U-04 | Eliminar la variable y desvincular escriben en la selección que gobierna | no existe | C | 1 |
| P-L03-35 | U-01 | Campo vinculable del panel, con ventana mostrada, lista abierta y ratón: elegir una variable no cierra AutoCAD (regla de I-73) | — | C\* | 3 |
| **P-L03-36** | U-14 | **Mismo documento, misma fuente, otro efectivo**: `=X` acreditado en 3 y releído en 4 → no confirma, el borrador no queda «Limpio» y el texto nombra la propiedad | comparar solo documento y estados confirma | C\* | 2 |
| **P-L03-37** | U-19 | Guarda al adoptar: con un valor vigente que rompe F1, «Duplicar» no crea la copia, «Volver a abrir» deja el borrador intacto y la inserción hace cero colocaciones. Control: F1 ya no cabía en el original → la copia nace | copiar sin guarda la crea | C\* | 2 |
| **P-L03-38** | U-05, U-18 | Identidad: alta local desde ausente → escribe; sustitución local A → B → escribe y conserva el vínculo; sustitución **en el dibujo** A → B con el mismo efectivo → rechaza; **en el dibujo** aparece otro A con otros datos → rechaza; el catálogo pierde A y queda B → rechaza y no abre | comparar solo estado y número acepta las tres últimas | C\* | 3 |
| **P-L03-39** | U-20 | Retirada indivisible: entra entera; elemento quitado sin final «ausente», y «ausente» con el elemento puesto, se rechazan con cero cambios | la base congela antes de aplicar los finales | C | 3 |
| **P-L03-41** | U-17 | Portador: con datos desconocidos en una entrada y en la raíz, y un literal congelado crudo, tras duplicar, insertar y reabrir siguen iguales. Control sin vínculo | recrear desde estados los pierde | C\* | 2 |
| **P-L03-42** | U-16 | «Editar seguridad…»: cambiar otra cosa o la variante conserva vínculo y congelado; cambiar la medida o quitar la familia no aplica nada y lo dice; con texto vivo no abre; «Descartar» recupera. Un efectivo de muchos decimales sobrevive a abrir y aceptar | reemplazar sin comparar acepta el cambio | C\* | 3 |
| **P-L03-43** | U-09, U-11 | Claro y parrillas por variable: aviso nuevo, agravado, previo que no se repite e imposible de comprobar; el claro más corto que cambia de poste sin faltar más no avisa | la base no avisa | C | 1, 3 |
| **P-L03-44** | U-12 | La espera: segundo clic, cambio de dibujo, «Dejar de esperar» y respuesta tardía no crean nada o crean uno solo; plantillas y otros sistemas nacen en el acto. **Foto:** si el original cambia su diseño o sus «Propiedades» durante la espera, o se cierra, la copia lleva lo que había al pulsar, y eso llega a su inserción | la base crea en el acto; copiar las filas al final lleva las nuevas | C / K | 2 |
| **P-L03-45** | U-21 | **Reparaciones, desde la página Variables**: una sola, y una combinada con un cambio de variables; las dos con un rack fuera de `Inputs` (solo holgura vertical). Entre la confirmación y la orden, en el dibujo: la fuente pasa a otra también rota con la misma causa; cambia la causa; aparece otra reparación; aparece un vínculo con **causa fatal** → cero escrituras, variables incluidas. Aparece un vínculo **sano** en otra propiedad → se repara y ese vínculo **queda** en el documento escrito. En `RegistryCommit`: la causa cambia entre plan y commit, con `Replace` y sin él → cero escrituras. Control: sin cambios, repara | la base repara lo que encuentra, y con `Replace` no mira las reparaciones | C | 1 |
| **P-L03-46** | U-12, U-19 | **«Volver a abrir»**: no se ofrece si no hace falta; aparece tras el rechazo por valor, tras el rechazo por productos, al escribir variables desde la ventana con el borrador abierto, al nombrar una variable recién creada y en un borrador que nació literal porque la lectura falló, y sigue ahí al retirar el texto. Con los ocho puestos ocupados funciona. Conserva número, puesto, identidad, nombre, «Propiedades» y base. No actúa, y dice por qué, con texto vivo, con tramos sin aplicar, con una cabecera abierta con cambios y con un borrador con error: un caso por cada uno, al pulsar y al llegar la lectura. Lo editado durante la espera entra en la copia. Después, el borrador se inserta | no existe | C | 2 |
| **P-L03-47** | U-18 | **Mismo efectivo, otros productos**: la inserción hace cero colocaciones y ofrece «Volver a abrir», que pasa la guarda con los productos nuevos. Sin vínculos, lo de hoy (K). Guarda de fuente: la orden carga los productos una vez y `SelectiveNew` usa esos | comparar solo efectivos inserta | C\* / K | 2 |
| **P-L03-48** | U-12 | El texto de una variable que no está entre las opciones: en un rack nuevo no dice que «no existe»; en un rack del dibujo, el de hoy | la base dice que no existe | C / K | 2 |

P-L03-40 queda retirado, con la reparación que probaba (CD-L03-67). Su número no se reutiliza.

**Pines que cambian** (cada uno con su razón en el gate que lo toca):

| Pin | Cambio | G |
|---|---|---|
| `T/RackCad.Tests/G10LegacyEditorCharacterizationTests.cs:99-108` | **C-R3-2.** Solo la cuenta (3 → 6) y la lista de tokens. **Sigue contando.** `:113-141`, que protege al clásico, no cambia | 3 |
| seis del Lote 01 (commit `3401b3b0`): `LinkedPropertyFoundationTests.cs:148-161`, `LinkedPropertyKernelTests.cs:626-637`, dos de `MultiPropertyRealProofTests`, `PalletToleranceRealProofTests` y, en UI, `SelectiveDraftEditorEquivalenceTests` | cuenta y lista, 3 → 6 | 3 |
| tres del Lote 02: `LinkedPropertyDomainTests.cs:26`, `SelectiveWriteConfirmationTests.cs:179`, `SelectiveHolguraLinkTests.cs:815-831` (UI) | cuenta y lista, 3 → 6 | 3 |
| `LinkedPropertyTablesCensusTests.cs` | pasa a comprobar lo derivado | 1 |
| `Workspace/SelectiveDoorInsertionTests.cs:192, 220` y las guardas de fuente de `:396, 426, 548` | el rechazo de lo no literal pasa a acreditación; el orden de lectura del registro | 2 |
| `Workspace/SelectiveWriteConfirmationTests.cs:238` | la primera inserción con vínculos se confirma si cuadra | 2 |
| `RackCadNewDraftsTests.cs` | los de rack nuevo y «Duplicar»; los de plantilla (`:1096-1153, 1351-1352`) **no** | 2 |

Los **diez** pines de cuenta cambian en **un commit RED propio**, al abrir G3. Desde ahí, la siguiente propiedad solo toca la lista de la batería y
el pin del clásico: los otros nueve dejan de contar.

**No cambian:** el de conformidad del mapa (`ProjectVariablesConformanceTests.cs:222-229`), `RegistryCommitAccreditationTests.cs:508-522`, el resto
con trait `G10-Legacy` y el conteo de órdenes (`SelectiveEditorOpenTests.cs:662`).

## 14. Allowlist propuesta

**Application**

| Carpeta | Archivos |
|---|---|
| `ProjectVariables/` | `SelectiveLinkedProperties.cs`, `SelectiveLinkedPropertyLabels.cs`, `SelectiveLinkedPropertyKernel.cs`, `LinkedPropertyDomains.cs`, `LinkedPropertyOptions.cs`, `LinkedPropertyEditState.cs` («ausente»), `LinkedPropertyEditSession.cs` (texto del dominio), `LinkedPropertyReconciler.cs`, `BindingInspection.cs`, `PlanReadSet.cs` (comparación de la fuente), `ProjectPropertyIds.cs`, `ProjectVariableIntent.cs`, `SelectiveBindingIntent.cs`, `ProjectVariableMutationPreflight.cs`, `ProjectVariablesBatch.cs`, `ProjectVariablesWorkspace.cs`, `RecoveryAssessment.cs`, `RegistryCommit.cs` (contexto, llamada al validador y reparaciones antes de escribir; ni ámbito ni disparo). Nuevos: contexto y lector/escritor |
| `Systems/Selective/` | `SelectiveEffectiveDesignResolver.cs`, `SelectiveEffectiveResolution.cs`, `SelectiveEditorOpen.cs`, `SelectiveOpeningObservation.cs`, `SelectiveLibraryExport.cs`; `SelectiveCabeceraHeightReview.cs` (solo una lectura de todo el sistema y su comparación); `SelectiveDesviadorPlan.cs` y `SelectiveParrillaPlan.cs` (solo el hallazgo agregado y su texto). Nuevo: validador |
| `VentanaRackCad/` | `SelectiveDraftEditor.cs`, `.AllPosts.cs`, `.Splits.cs`, `SelectiveReconciledSystem.cs`, `SelectiveSplitFitGuard.cs`, `SelectiveDoorInsertion.cs`, `SelectiveSafetyView.cs` (pide el hallazgo a su dueño), `RackCadRackDoor.cs`, `RackCadVariablesDoor.cs`, `RackCadUpdateAll.cs` |
| otras | `Persistence/SelectivePalletDesignDocument.cs` (`WithDesign` con contexto; sin campos); `ComputedParameters/RackMetricRequest.cs` |

**UI:** en `VentanaRackCad/`:
- `SelectiveEditorViewModel.cs`, `.AllPosts.cs`, `.Insert.cs`, `.Drafts.cs`, `.Restore.cs`, `.Safety.cs`, `.Seg.cs`; `SelectiveLinkedFieldItem.cs`;
- `RackCadWindowView.xaml` y su `.cs`, **un botón**: «Volver a abrir». El `.xaml` lo toca también Largueros;
- `RackPropertiesTabViewModel.cs` y `RackCadWindowViewModel.NewRackProperties.cs`: filas desde una foto;
- `RackCadSafetyPanel.cs` y `RackCadSafetyInspectorView.xaml` con su `.cs`: hoy solo conocen `DynamicFieldItem` (`.xaml:33`, `.xaml.cs:72-75`);
- `SelectiveEditorView.xaml` y su `.cs`. El cableado del campo vinculable (`.xaml.cs:82-167`) pasa a un control propio, **nuevo**, que usan el
  editor y el inspector. La conducta no cambia;
- `VariablesPageViewModel.cs`; `RackCadWindowViewModel.Drafts.cs`, `.Variables.cs` y `.Selective.cs`; `RackCadDrafts.cs`;
- `RackCadWindowViewModel.cs`, **una línea**: pasar el portador y los productos en la petición (`:576-580`). Lo toca también Largueros: aviso
  previo (§15).

Fuera de esa carpeta, `Systems/Selective/ISelectiveEditOutcome.cs` y `Editor/RackInsertionRequest.cs` (documento opaco y productos).

**Plugin:** `RackSelectivoCommands.cs` y `RackVariablesCommands.cs` (orden de carga y contexto), `RackMenuCommands.cs` (caso Selectivo: pasa
documento y productos), `ProjectVariableMutationExecutor.cs`, `KindHandlers/SelectiveKindHandler.cs`, `Views/RackProjectionKindSessions.cs`,
`Views/RackViewBatchProducts.cs` (`SelectiveNew`: documento y productos de la orden); en `VentanaRackCad/`, `RackCadRackDoorCommands.cs`,
`RackCadVariablesDoorCommands.cs` y `RackCadUpdateAllCommands.cs`.

**Pruebas:** las de §13, los pines enumerados y los dobles de las puertas.

**Documentación:** los documentos de I-74-L03, ADR-0055 y su fila, `docs/FOUNDATIONS.md`, `docs/guias/variables-y-formulas.md`,
`docs/ideas-futuras.md`. `docs/ROADMAP.md` y `docs/HANDOFF.md`, solo según WORKFLOW.

**Fuera:** `RackSelectiveWindow*`, `SelectiveSafetyWindow.cs`, `SafetyTopeGridWindow.cs`, `SafetyDesviadorGridWindow.cs`,
`Controls/LinkedPropertyEditor.cs`, `RackCadWindowViewModel.Utilities.cs`, `RackCadRackDoorPort.cs` y `RackCadRackDoorPort.Variables.cs`,
`RackViewBatchDriver.cs` y `RackViewPlacement.cs` (I-55), `RackNewRackName.cs` (I-60), `SelectiveTopePlacement.cs`, `SafetySelectionDocuments.cs`,
`SelectiveSafetyFamilies.cs`, `RackCadSafetyEdit.cs`, `RackCatalogLoader.cs`, `JsonRackCatalogProvider.cs`, `RackOutputVerdict.cs`, catálogos, CSV y
órdenes nuevas.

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

**Largueros (`e05c21cf`).** Dos archivos de `src` en común con §14: `RackCadWindowViewModel.cs`, donde U1 añade una línea en la petición del
Selectivo, y `RackCadWindowView.xaml`, donde añade un botón. Se avisa antes de G2 (CD-I74-10).

## 16. Gates, Owner Validation y riesgos

### 16.1 Gates y presupuesto (condición 9)

**Calibración, MEASURED** con `git diff --shortstat` de cada lote y las fechas de sus commits. Cada lote fue un solo gate.

| Gate | `src` | `tests` | Pruebas por línea de `src` | Duración |
|---|---|---|---|---|
| Lote 01, G1 (`50bac487^1..50bac487`) | +2.485 / −214, 34 archivos | +8.540 / −75, 52 | 3,4 | 21:54 a 04:31, con READY |
| Lote 02, G1 (`50bac487..fb59d858`) | +852 / −200, 21 archivos | +4.889 / −36, 29 | 5,7 | 22:08 a 05:55, con cinco rondas de corrección |

**Estimación de U1 (INFERENCE).** `src` por bloque, con comentarios, como lo que se midió. Pruebas = `src` × 5,7, la proporción más alta de las
dos. No se descuenta nada por la batería común: no hay un número medido que lo justifique.

| Gate | Bloques de `src` | `src` | `tests` | V2 de U1 |
|---|---|---|---|---|
| G1 | fila y vistas derivadas 220 · dominio 70 · contexto, lector, escritor y diagnóstico 190 · ruta de Variables y BOM con contexto (13 de 18 llamadas) 140 · validador 190 · tres avisos y sus textos 100 · portador en la página 45 · reparaciones acreditadas 50 | **~1.000** | **~5.700** | ~1.000 / ~5.700 |
| G2 | resto del contexto (5 llamadas y las órdenes) 100 · valores por fila en el borrador y campo genérico 150 · creación con espera y foto 165 · plan de la copia 100 · «Volver a abrir» y sus textos 90 · inserción, con los mismos productos 155 · avisos del borrador, de la copia y de «Actualizar todo» 45 | **~800** | **~4.600** | ~750 / ~4.300 |
| G3 | tres filas 30 · observación con destino y retirada 120 · panel, inspector y control compartido 220 · «Editar seguridad…» 30 · clásico y textos 40 | **~440** | **~2.500** | ~550 / ~3.100 |
| Total | | **~2.240** | **~12.800** | ~2.300 / ~13.100 |

- **G1 no baja.** Sale el aviso de la vista previa y un caso de diagnóstico (−55). Entran las reparaciones acreditadas y el BOM (+60).
- **G2 sube** por «Volver a abrir» (+90) y por la foto y los productos (+30). Baja por los avisos repetidos que salen (−55) y por el BOM, que pasa a
  G1 (−10).
- **G3 baja** por la reparación de «sin destino», que sale entera (−110).

**¿Cabe en tres sesiones? Sí**, con estos números:
- G1, el mayor, queda un 17 % por encima del gate del Lote 02, y en el 40 % del `src` y el 67 % de las pruebas del gate del Lote 01, que cerró
  con READY en una noche. G2 y G3 quedan por debajo de los dos.
- Si la estimación de `src` fallara un 50 %, G1 tendría ~1.500 y ~8.550 pruebas: las mismas pruebas que el Lote 01. Más allá, no está demostrado.
- UNKNOWN: ningún lote anterior escribió su estimación, así que el error de estimar no está medido. Por eso la regla de corte va antes de
  programar.

**Regla de corte** (CD-L03-70).
- Una **sesión** es una noche como las medidas: de 7 a 8 horas.
- Se mide **dos veces**: la estimación revisada del mapa, antes de programar, y el **diff real al llegar a GREEN focal**.
- Si cualquiera de las dos supera en más de un **25 %** el `src` o las pruebas de su fila, o si la sesión termina sin GREEN, se **para** y vuelve al
  Coordinador. No se recorta por cuenta propia: reducir el consumidor es del Owner.
- Las ~12.800 líneas de prueba son un **techo, no una meta**. Lo que cuenta es que cada obligación de §13 tenga su RED.

**Mapa por gate** (AR-L03-17). Se versiona completo al abrir cada uno; aquí, lo que debe contener.

| | G1. Núcleo y ruta de Variables | G2. Borrador | G3. Consumidor |
|---|---|---|---|
| **Resultado conductual** | Con el catálogo en **tres** filas: una holgura vertical que sube desde la página Variables **se escribe y la página avisa**; una reparación cuya fuente cambió no se escribe. Las dos filas sintéticas pasan las rutas de G1 (§13.1). Lo demás, igual que la base | Un rack nuevo y un «Duplicar» con las tres propiedades de hoy se vinculan, se insertan, se confirman y propagan. Un borrador anticuado sigue con «Volver a abrir». La fila sintética de rack pasa por la ventana real | Tope y desviador vinculables en el panel, con seis filas. El clásico y «Editar seguridad…» los respetan |
| **Adaptadores** | RACKVARIABLESAPLICAR → plan → ejecutor → respuesta → página. BOM (`SelectiveKindHandler`). La ventana clásica de variables recibe el contexto | RACKVARIABLESLEER → creación. RACKSELECTIVONUEVO, despacho y `SelectiveNew`. Órdenes de abrir, aplicar e insertar; clásico; proyección, métricas y biblioteca; «Actualizar todo» | Panel, inspector y control compartido |
| **Pines** | los derivados | los de inserción, confirmación y borradores | **los diez de cuenta**, en su commit RED |
| **Pruebas** | columna G = 1 | columna G = 2 | columna G = 3 |
| **Queda para después** | avisos del borrador y de «Actualizar todo» | familias: hasta G3 ninguna fila real usa una y sus tokens se rechazan como desconocidos, igual que hoy | nada |
| **Cierre, igual en los tres** | mapa → RED medido → implementación → GREEN focal → diff real contra la regla de corte → builds Debug de UI y Plugin → sabotaje de sus fronteras (§13.1) → commit con árbol limpio → Core Full y UI Full sobre ese SHA → CI exacto → revisión del Coordinador | igual | igual, y además: medida del costo en todo `src/`, guías, FOUNDATIONS, READY-01..05 y guía de la OV |

**Obligaciones fijadas para el mapa ejecutable de cada gate** (Coordinador, ronda 6; Architect R3):
- **G1:** la fuente de una reparación se compara por contenido canónico, con sus datos desconocidos: `SelectivePropertyValueDocument` no define igualdad.
- **G2:** al duplicar o volver a abrir, el anterior se mide con **sus** productos y el candidato con los vigentes; P-L03-47 debe fallar si se usa el catálogo
  nuevo en los dos lados (AR-L03-25). Guarda de fuente: ventana y órdenes cargan los productos del mismo proveedor. Se mide el costo de la lectura al crear.
  Antes de tocar `RackCadWindowView.xaml` y `RackCadWindowViewModel.cs` se avisa a Largueros.

**G3 mide el costo.** Se separa en dos commits: primero la maquinaria de familias (observación, retirada, panel, diálogo); después, las tres
filas. El segundo debe tocar en `src/` **solo el catálogo**. Cualquier otro archivo es un fallo de U-01 y se explica.

**Antes del Freeze:** Architect `AGREED` y revisión del Coordinador sobre el mismo blob. Las respuestas del Owner y la aceptación del ADR-0055 ya están
(decisiones §15).

### 16.2 Matriz de Owner Validation

Sobre `FINAL_CANDIDATE_SHA`, responsable el Owner (`docs/guias/validacion-manual-autocad.md` §7.2). Si el Lote 02 no está integrado, se avisa
antes de que esta OV se repetirá (CD-L03-43, CD-L03-44).

| OV-id | Escenario | Disparador de aplicabilidad | Sistemas | Datos nuevo/legacy | Resultado esperado | Unidad(es) asignada(s) | Hito intermedio adicional |
|---|---|---|---|---|---|---|---|
| OV-01 | Variables HOLG = 3 y PER = 2. Rack **nuevo**: holgura horizontal `=HOLG`, peralte `=PER*1.5`. Insertar dos vistas. HOLG = 3.5 desde Variables | U-13, U-14 | Selectivo | Nuevo | Se inserta vinculado y queda «Limpio». Después cambian juntas las dos vistas y, en el BOM, la longitud de los largueros | I-74-L03 | G2 |
| OV-02 | «Duplicar» antes de insertar un rack como el de OV-01; insertar los dos; en la copia, desvincular **solo** la holgura horizontal. Cambiar HOLG; luego PER | U-12 | Selectivo | Nuevo | HOLG cambia el original y no la copia. PER cambia **los dos**: la copia conserva su propio vínculo del peralte | I-74-L03 | G2 |
| OV-03 | Cabecera personalizada justa y holgura vertical `=HV`. Subir HV: (a) a mano en un literal; (b) desde Variables; (c) con «Actualizar todo», con el cambio pendiente en Variables. Repetir con una cabecera que queda distinta sin quedar corta | U-11, U-09 | Selectivo | Nuevo | Los tres escriben y avisan del mismo poste, una sola vez. El segundo caso da el aviso informativo. Un cambio menor no repite el aviso | I-74-L03 | no |
| OV-04 | Tope y desviador añadidos en el borrador: saque `=SAQ`, longitud `=DESV`, primer nivel `=PN`. Escribir. Cambiar las tres, una por una | U-04, U-05 | Selectivo | Nuevo | **Dibujo:** SAQ mueve cuánto sobresale el tope; DESV, el largo del desviador; PN, la altura del primero. **BOM:** solo DESV cambia algo, la longitud del desviador | I-74-L03 | no |
| OV-05 | DESV = 19 y DESV = 10.5 desde Variables; luego 20 | U-07 | Selectivo | Nuevo | Los dos primeros se rechazan con «entero par mayor de 8», nada escrito; 20 entra | I-74-L03 | no |
| OV-06 | Quitar el tope vinculado; «Descartar»; cambiar su variante; quitarlo y escribir | U-05, U-20 | Selectivo | Nuevo | La pregunta nombra el vínculo; «Descartar» lo recupera; la variante lo conserva; al final no queda vínculo | I-74-L03 | no |
| OV-07 | Sobre el rack de OV-04, con RACKEDITAR clásico y con «Editar seguridad…»: aceptar sin tocar; cambiar el saque; quitar el tope | U-16 | Selectivo | Nuevo | Conservan; los otros dos se rechazan y remiten al panel | I-74-L03 | no |
| OV-08 | DWG guardado con el DLL de la base: racks con las tres propiedades vinculadas y un desviador literal heredado | U-06, U-17 | Selectivo | Legacy | Abre, edita y propaga como antes; el desviador dibuja igual | I-74-L03 | no |
| OV-09 | Medio frente sensible: rack nuevo cuya holgura horizontal por variable lo rompe. Después, uno que cabe; la variable cambia a un valor que lo rompe; «Duplicar» | U-09, U-19 | Selectivo | Nuevo | Rechazo en el campo, con frente y causa. La copia no se crea y se dice el frente | I-74-L03 | no |
| OV-10 | Panel de seguridad de un Dinámico y de un Push Back | P-L03-32 | Dinámico, Push Back | Legacy | Sin cambios | I-74-L03 | no |
| OV-11 | Desviadores justos y holgura vertical `=HV`: bajar HV. Parrilla de ancho fijo y holgura horizontal `=HOLG`: bajar HOLG | U-09, U-11 | Selectivo | Nuevo | Los dos escriben y avisan: el claro entre desviadores con su poste; las celdas donde no cabe ninguna parrilla | I-74-L03 | no |
| OV-12 | Rack nuevo con `=HOLG`; borrar HOLG en Variables. «Duplicar» e «Insertar»; desvincular el campo; repetir los dos | U-12, U-13 | Selectivo | Nuevo | Antes de desvincular no se duplica ni se inserta, y se dice por qué. Después, sí, con el número que mostraba (CD-L03-O1) | I-74-L03 | no |
| OV-13 | Dos racks nuevos con `=HOLG` y nombre escrito. Cambiar HOLG e insertar. En uno, «Volver a abrir» e insertar; en el otro, desvincular e insertar | U-13, U-19 | Selectivo | Nuevo | Los dos primeros intentos no insertan nada y dicen el valor de antes y el de ahora. El primero entra con el valor nuevo y conserva su nombre; el segundo, con su número | I-74-L03 | G2 |
| OV-14 | Con un rack nuevo abierto, crear la variable NUEVA en Variables; volver: el botón «Volver a abrir» **ya está**, sin escribir nada. Escribir `=NUEVA`; Esc; «Volver a abrir»; vincular; insertar. Repetir con una cabecera abierta con cambios | U-12 | Selectivo | Nuevo | El campo no dice que no existe. El borrador sigue en su puesto, ofrece NUEVA y se inserta vinculado. Con la cabecera a medias, el botón no actúa y lo dice | I-74-L03 | G2 |
| OV-15 | Rack nuevo con `=HOLG`; insertar dos vistas, con Esc antes de la segunda | U-13, U-14 | Selectivo | Nuevo | Queda una vista, vinculada; al cambiar HOLG se redibuja | I-74-L03 | G2 |

### 16.3 Riesgos

| Riesgo | Mitigación |
|---|---|
| R-1: G1 no cabe en una sesión | Sobrecargas que evitan tocar unas 500 llamadas; regla de corte con `src` y pruebas, antes de programar |
| R-2: la fila se convierte en un framework | Unión de dos destinos, solo datos, guarda P-L03-03; un tercer destino exige Proposal |
| R-3: una sobrecarga «sin productos» se cuela en `src/` y rompe racks con vínculo de familia | Guarda P-L03-10; falla cerrado, no en silencio |
| R-4: la fila sintética pasa por un camino que la real no usa | La única sustitución es el catálogo; sabotaje de las fronteras; G3 lo comprueba con tres filas reales |
| R-5: los avisos son ruido y dejan de leerse | Solo lo nuevo o peor, un mensaje por rack |
| R-6: crear un borrador tarda en dibujos grandes | Cuesta lo mismo que abrir un rack del dibujo; se mide en G2, con «Duplicar» y «Volver a abrir» |
| R-7: el registro cambia entre acreditar y confirmar | La orden está en curso (INFERENCE: no corre otra); la confirmación compara efectivos y lo detecta |
| R-8: la lista del campo vinculable en el panel repite el aborto de I-73 | P-L03-35 |
| R-9: retirar del catálogo una variante que usa un rack con vínculo de familia deja ese rack sin abrir, el dibujo sin BOM total y sus variables sin poder cambiar | Es a propósito: no se puede saber a qué elemento era. El texto nombra la pieza, y devolverla lo arregla. **Lo acepta el Owner con el ADR** (CD-L03-66). Un rack sin esos vínculos no lo nota |
| R-10: el Lote 02 cambia antes de integrarse | Decisiones §12 (g) y (h) |
| R-11: una variable creada o cambiada después de abrir un borrador nuevo no sale en él | El texto lo dice y «Volver a abrir» relee el registro, también con los ocho puestos ocupados |
| R-13: «Volver a abrir» sustituye el editor y podría perder trabajo | Se copia lo que hay al llegar la lectura; con cualquier cambio que la copia no llevaría no actúa y dice cuál; si algo falla, el borrador queda intacto (P-L03-46) |

R-12 (avisos de la vista previa) queda retirado, con esos avisos (CD-L03-68).

## 17. Condiciones recibidas y dónde se cumplen

| Condición | Dónde |
|---|---|
| Ronda 3: 1 | Discovery R3, cerrado (decisiones §14); decisiones §12 |
| 2 | contrato; §15 |
| 3 | §§2.2, 2.3, 5; Discovery R3-4 |
| 4 | §§6.5, 8.3; P-L03-19..22. Falta la respuesta del Owner (pregunta 2) |
| 5 | §6.3, como la fijó CD-L03-51; C-R3-1 cerrada |
| 6 | §11, con CD-I74-07, CD-L03-03, CD-L03-37, L-06 y L-07. D18 no cambia |
| 7 | §§4.5, 8.1; P-L03-15..17, 43 |
| 8 | §4.4; P-L03-11..14 |
| 9 | §16.1 |
| 10 | ADR-0055, aceptado por el Owner (decisiones §15) |
| 11 | `G10LegacyEditorCharacterizationTests.cs:113-141`, la conformidad del mapa y `:508-522` no cambian |
| AR-L03-01, 06 | §§2.2, 4.3, 5; P-L03-04..07, 31, 33, 34 |
| AR-L03-02 | §§6.3, 6.5, 8; P-L03-15, 19..23 |
| AR-L03-03 | §8.1; P-L03-16, 17 |
| AR-L03-04 | §9, FOUNDATIONS |
| AR-L03-05 | §§6.5, 8.3, 11 |
| AR-L03-07 | §4.4; P-L03-11..14 |
| Ronda 5: 1 | §§2.2, 4.2, 4.6, 5, 6.3 y 16.1; ADR-0055 |
| Ronda 5: 2 | §§5 y 6.5; el Architect aceptó CD-L03-67 y, para lo repetido, CD-L03-68 (R3) |
| Ronda 5: 3 a 5; ronda 6 | respuestas del Owner y ADR aceptado, en decisiones §15; las dos revisiones, sobre el blob de la V3-R1 |

## 18. Qué cambió respecto a la V2 de U1, por identificador

**Architect R2.** AR-L03-08, 12, 14, 15 y 16 ya estaban cerrados y no cambian.

| ID | Qué cambió | Dónde |
|---|---|---|
| **AR-L03-09** | Se cierra la parte que faltaba, la de los productos: con AR-L03-21. La guarda cubre también «Volver a abrir» | §§6.3, 6.4; U-19; P-L03-37 |
| **AR-L03-10** | Un vínculo exige **una sola** selección de su familia. Con dos o más, aunque tengan el mismo `ElementId`, falla cerrado y no se puede vincular. Un literal sigue como hoy | §§2.2, 5, 6.1; U-05; P-L03-06, 38 |
| **AR-L03-11** | Ya no aplica: la reparación de «sin destino» sale (CD-L03-67). Quedan el diagnóstico y el fallo cerrado. D18 no cambia y el Owner no tiene que aceptar esa extensión | §5; §11 (D18) |
| **AR-L03-13** | La fila sintética de rack es la profundidad de tarima, una longitud real. Tabla de rutas por gate y adaptador. El sabotaje se reserva para cuatro fronteras | §13.1 |
| **AR-L03-17** | El contexto del BOM (`SelectiveKindHandler.cs:70`) pasa a G1, con su prueba. Presupuesto y mapa rehechos | §§13.1, 16.1; P-L03-08 |
| **AR-L03-18** | El plan del lote conserva las observaciones de cada reparación; la petición lleva las que el usuario confirmó y la orden exige el mismo conjunto, fuente incluida; el commit comprueba la causa también con el registro reemplazado (§19). El ámbito de encaje no cambia | §8.2; §11 (V3 §8, L-06); U-21; P-L03-45 |
| **AR-L03-19** | Las filas de «Propiedades» entran en la foto tomada al pulsar | §§4.2, 6.4; P-L03-44 |
| **AR-L03-20** | «Volver a abrir»: reemplaza el borrador en su puesto, con el mismo plan que «Duplicar» y sin contar para el límite de ocho | §§4.2, 6.3, 6.4; U-12, U-19; P-L03-46; OV-13, 14 |
| **AR-L03-21** | La orden carga los productos una vez y los usa para acreditar y para preparar las vistas. Si no son los mismos con que se resolvió el borrador, rechaza antes de colocar | §6.3; U-18; P-L03-47 |

**Coordinador, ronda 5.** CD-L03-51 a 64 ya estaban cumplidas o conformes, salvo la 53, que se completa con la 69.

| ID | Qué cambió | Dónde |
|---|---|---|
| **CD-L03-65** | El texto de una variable que no está entre las opciones ya no dice que «no existe» en un rack nuevo. La salida es «Volver a abrir», que conserva el nombre, y no «Duplicar» | §4.2; P-L03-46, 48; OV-13, 14 |
| **CD-L03-66** | Dicho el alcance: ese rack deja sin BOM total al dibujo y bloquea sus variables. Texto distinto para «sin ninguna pieza» y «sin ese tipo», sin tocar los cargadores | §§2.2, 4.6, 5; R-9; P-L03-05; ADR-0055 |
| **CD-L03-67** | Fuera la reparación, el delta de D18, la razón nueva, P-L03-40 y la decisión 8 del ADR | §§1, 5, 9, 11; ADR-0055 |
| **CD-L03-68** | Fuera los avisos de Actualizar, Insertar vista, rack nuevo, fase de racks de «Actualizar todo» y vista previa, con sus miembros de respuesta y R-12 | §§4.6, 6.5, 8.3, 9; P-L03-19, 21; OV-03 |
| **CD-L03-69** | La pregunta 1 cubre duplicar **e insertar**. Las dos preguntas, con la redacción final | Estado; §§4.2, 6.3; P-L03-23; OV-12; ADR-0055 |
| **CD-L03-70** | Los tres añadidos a la regla de corte | §16.1 |

**Cambios que nadie pidió por ID y conviene revisar:**
- **La frase del ADR sobre una variable nueva** dice «se vuelve a abrir para seguir», no «se duplica»: la ronda 5 se escribió antes de existir el
  gesto.
- **Los cuatro fallos de destino son un solo resultado** con cuatro textos. Menos casos, la misma información.
- **Los productos se comparan por instancia**, no por geometría (§6.3). Descansa en que el proveedor entrega una sola instancia por carpeta.
- **La copia dice sus avisos** al abrirse. Sin eso, un valor nuevo adoptado por «Duplicar» o «Volver a abrir» entraría sin que nadie avisara.
- **La petición de la página lleva las reparaciones confirmadas.** Conservarlas solo en el plan no bastaba: la orden planifica otra vez con lo que
  lee.
- `RackCadWindowView.xaml` entra en la allowlist por un botón, y lo toca también Largueros.

## 19. Qué cambió de la V3 a la V3-R1

El Architect (R3) cerró AR-L03-09, 10, 11, 13, 17, 19, 20 y 21. El Coordinador (ronda 6) dio por cumplidas CD-L03-65 a 70. Cambia esto:

| ID | Qué cambió | Dónde |
|---|---|---|
| **AR-L03-18, 22** | La fuente se compara en la orden, contra lo confirmado en la página. El commit deja de comparar fuentes: hace solo la comprobación de D20, también con `Replace`. D19 y D20 **no cambian** y no hay delta que aceptar | §8.2; U-21; P-L03-45 |
| **AR-L03-23** | La orden exige el conjunto completo de reparaciones del rack releído; una causa fatal nueva bloquea el rack entero y un vínculo sano nuevo no se pierde. RED fuera de `Inputs`, sola y combinada. No se amplía el commit: D19 lo excluye y en esa ventana no hay espera | §8.2; U-21; P-L03-45 |
| **AR-L03-24** | Sin portador nuevo: el escenario ya pasa por «El dibujo cambió» y la pregunta «¿Escribir encima…?». Se añade la prueba | §6.5; P-L03-21 |
| **AR-L03-25** | Al mapa de G2, con su prueba | §16.1 |
| **CD-L03-71** | «Volver a abrir» no actúa con ningún cambio que la copia no llevaría | §4.2; P-L03-46; OV-14; R-13 |
| **CD-L03-72** | El botón aparece también al escribir variables desde la ventana y en un borrador que nació literal porque la lectura falló | §4.2; P-L03-46; OV-14 |
| **CD-L03-O1, O2, O3** | Respuestas del Owner en lugar de los «pendiente»; ADR-0055 aceptado | Cabecera; §§4.1, 4.2, 8.3, 11, 16.2 |
