# I-72 — Proposal V6: cabecera estructural atornillada

Frozen: YES

Unit: `I-72`. Workflow: V2. Archetype propuesto: FOUNDATION EVOLUTION (M-02, M-04, M-05, M-06, M-08). Rama
`feature/cabecera-estructural-atornillada`, base `a0e12832`.
Discovery: [I-72-discovery.md](I-72-discovery.md), con su adenda §15. Contrato: [I-72-cabecera-estructural-atornillada.md](I-72-cabecera-estructural-atornillada.md).
Decisiones del Owner, del Coordinador y rondas del Architect: [decisions/I-72.md](../automation/decisions/I-72.md) §3 a §8.

Sustituye a las Proposals V1 a V5. Responde a la ronda 3 del Architect sobre V5 (`CHANGES REQUIRED`: AR-19 REQUIRED, AR-20 y
AR-21 OPTIONAL; AR-01…AR-18 cerrados por el Architect). La disposición por hallazgo está en el §14 y el delta en el §13.

**IMPLEMENTATION AUTHORIZATION = NO.**

## 1. Problema

RackCad solo arma cabeceras formadas de poste omega: la celosía va a troqueles del poste. El Owner fabrica además una cabecera de
perfil estructural: poste de canal con placas soldadas («placa M») y celosía de ángulo atornillada a esas placas. Hoy no se puede
diseñar, dibujar ni contar.

Caso inicial: poste `POSTE_CPS_3_X_5.21_TROQUEL_REDONDO`, celosía `CELOSIA_ANGULO_1.5_X_1.5_3_16`, placa `PLACA_CELOSIA_M`, placa base
`PLACA_BASE_DE_CABECERA_SOLDADA_DE_PLACA_CALIBRE_3_8`. Solo cabecera suelta («Cabecera N»), solo en la ventana RackCad.

## 2. Autoridades

Cada regla nueva tiene un dueño. Ninguna regla de la formada cambia de dueño.

| # | Qué decide | Dueño propuesto |
|---|---|---|
| A-1 | Qué reglas aplican a una cabecera | `RackFrameConfiguration.Construction` (`Formed`, `StructuralBolted`); ausente = `Formed` |
| A-2 | Qué piezas ofrece cada construcción | columna `construccion` del CSV + un clasificador; el proveedor reparte |
| A-3 | Placas de celosía | colección nueva `lattice-plates.csv` → `RackCatalog.LatticePlates` |
| A-4 | Geometría de la estructural: placas, barrenos, miembros y largos, en lateral y en planta | un único resolvedor puro en Application; lo consumen dibujo, BOM y editor |
| A-5 | Elevaciones estándar de la estructural | regla propia (§3.6), con el mismo dueño que la de la formada: `RackFrameConfigurationFactory` |
| A-6 | Qué plantillas ofrece cada construcción | archivo propio de plantillas estructurales; `Load()` de hoy no cambia |
| A-7 | Quién puede obtener una cabecera estructural | la frontera de persistencia: rechazo por defecto, aceptación solo por la entrada de cabecera suelta (§4) |
| A-8 | Dirección «Auto» de la estructural | una regla de Domain, que usan el resolvedor y el alzado del editor |

**A-2.** `secciones.csv` y `base-plates.csv` reciben la columna `construccion`: vacía o `FORMADA` (todas las filas de hoy), o
`ESTRUCTURAL`. El `rol` no cambia. El proveedor manda las filas `ESTRUCTURAL` de rol POSTE y CELOSIA y las placas base a
`StructuralPostProfiles`, `StructuralTrussProfiles` y `StructuralBasePlates`. `PostProfiles`, `TrussProfiles` y `BasePlates`
contienen exactamente lo de hoy. Un valor desconocido, o `ESTRUCTURAL` en una fila LARGUERO o SEPARADOR, no carga la fila y es
**error** del validador; para que eso sea ejecutable en `base-plates.csv`, el proveedor entrega al validador las filas que no cargó,
con su archivo, su id y su motivo.

**A-4.** Las entradas de la **cabecera suelta** (dibujo de lateral y planta, BOM y editor) eligen la regla por `Construction`. Los
constructores de la formada (`LateralHeaderLayoutBuilder`, `PlantaHeaderLayoutBuilder` y `BomBuilder.Build`) **no despachan**: si
reciben una estructural, fallan con su motivo. Lo mismo los métodos del servicio de dibujo lateral que usa Selectivo. Los sistemas
siguen llamándolos como hoy, así que una estructural nunca se dibuja ni se cuenta como formada. `RefreshPhysicalModel` no recibe
catálogo y **no falla**: para una estructural vacía `Members` y no calcula nada; sus miembros solo existen en el modelo resuelto.
En la puerta de la ventana la rama estructural va **alrededor** de las llamadas de la formada, que una guarda de fuente fija
literalmente (`CabeceraDoorTests`).

## 3. Comportamiento

Lateral: X = fondo, Y = altura; poste izquierdo en X = 0 y el derecho, espejeado, en X = fondo. Planta: X = fondo, Y = cara del
poste, con el origen en el centro del alma.

### 3.1 Postes, alto y placas base

- **El alto es un dato escrito**: es el largo del poste y es su `LONGITUD`. No se deriva de la horizontal superior (§5.1).
- Fondo = distancia entre los orígenes de los dos postes espejeados, igual que la formada.
- La placa base se inserta con su `MONTAJE_POSTE` sobre el origen del poste. No recibe `PERALTE` ni `LONGITUD`.
- El poste recibe `LONGITUD` en lateral y ningún parámetro en planta.

### 3.2 Placas M

- Una por poste en cada horizontal. Origen X = origen del poste + `FIN_ALMA`.X (espejeado en el derecho). Origen Y = elevación de la
  horizontal, **sin ajuste a troquel**.
- Sus barrenos son `TROQUEL_CELOSIA_1` y `TROQUEL_CELOSIA_2` de la placa en LATERAL, leídos de `connection-layout.csv`. Esos ids
  son constantes de la regla estructural, como `CatalogIds` en la formada.
- En PLANTA los dos barrenos se solapan y la placa declara **un** punto, `TROQUEL_CELOSIA`: es el dato del Owner y el de su bloque
  (decisiones §3.2). Su X debe coincidir con la X de los dos troqueles de LATERAL; si no coincide, es fallo (§6).

### 3.3 Travesaños y diagonales

- **Travesaño:** del troquel 1 de la placa izquierda al troquel 1 de la placa derecha del mismo nivel.
- **Diagonal** del panel entre los niveles *i* e *i*+1: sale del troquel 2 de la placa del poste de arranque en el nivel *i* y
  termina en el troquel 1 de la placa del poste opuesto en el nivel *i*+1.
- **Dirección (D-06, A-8):** «Auto» arranca el panel 1 en el poste **derecho** y alterna. Una dirección explícita se respeta.
  `BracingPanel.ResolveDiagonalDirection`, la regla de la formada, no se modifica ni se usa para una estructural.
- `StartConnectionPointId` y `EndConnectionPointId` del panel se escriben con los dos ids de §3.2 y no se editan; un documento con
  otros ids se rechaza.
- El miembro se inserta con su punto `CELOSIA` sobre el barreno de arranque y recibe `LONGITUD` = distancia entre barrenos.
- **Largo de corte** = distancia entre barrenos + 2 × el sobrante de extremo del perfil, dato de su fila de catálogo (0.75 in,
  medido y confirmado por el Owner). Es el largo del BOM. El dato es anulable: ausente no es cero, es fallo (§6).

Referencia con fondo 42 in y niveles a 8 y 52 in: travesaño 32.632 entre barrenos, 34.132 de corte; diagonal 51.622 y 53.122.

### 3.4 Lado (D-05)

- «Lado» es `MountingFace`, que ya existe y ya se persiste: `Front` = lado A, `Back` = lado B, `Both` = los dos.
- Estándar: travesaños en A, diagonales en B.
- `Both` son dos piezas físicas. El BOM cuenta piezas físicas del modelo resuelto, no instancias dibujadas.
- En estructural la cantidad de una horizontal es 1 y el arreglo de un panel es «Sin celosía» o «Diagonal simple».

### 3.5 Poste reforzado

Datos del Owner (decisiones §3.2, §6 y §7).

- **Modelo:** los campos que ya existen, por lado: `HasReinforcement`, `ReinforcementCatalogId` (un poste estructural; por defecto el
  del poste) y `ReinforcementHeight`. Con altura ≤ 0 no hay refuerzo, ni en el dibujo ni en el BOM; una mayor que el alto se acota
  al alto.
- **Colocación:** un segundo canal **espejeado respecto de su poste**, con los patines encontrados. Su origen queda en origen del
  poste + `FIN_PATIN`.X del poste + `FIN_PATIN`.X del refuerzo; recibe `LONGITUD` = altura del refuerzo.
- **Placa M en la zona reforzada:** su origen X es el origen del refuerzo, su cara plana. Fuera de la zona sigue en `FIN_ALMA`. Está
  en la zona si el refuerzo la cubre entera (`elevación + h ≤ altura del refuerzo`) y fuera si empieza por encima.
- **Placa a caballo:** una placa que cruza el final del refuerzo se rechaza con este texto del Owner: «modifica la altura del
  refuerzo o el claro entre placas M».
- **Miembros:** de barreno a barreno; cada lado se resuelve por separado.
- **Placa base:** la misma pieza y la misma colocación que en el poste sencillo.

Referencia con el poste de 3 in: en la zona reforzada el troquel queda a 7.32 in de la cara exterior del poste (2 × 1.41 + 4.5).

### 3.6 Elevaciones estándar y cierre (D-04, decidido por el Owner)

La elevación de una horizontal es la del **borde inferior de su placa M**. Con `a` = alto del poste y `h` = alto de la placa (de su
fila de catálogo):

1. **Ninguna placa sobresale del poste.** Su borde superior queda en `a` o por debajo; al ras se permite.
2. **Arreglo:** la primera placa en el inicio de la celosía (8 in, editable) y una cada 44 in mientras quepa entera.
3. **Cierre:** una placa más con su borde superior 1 in bajo el tope: elevación `a − h − 1`. Solo si queda por encima de la última
   del arreglo.
4. **Sin encimar:** si entre la última del arreglo y la de cierre hay menos de `h`, no se pone cierre.
5. **Intermedia:** si entre la última del arreglo y la de cierre hay más de 24 in, entra una placa intermedia: la mitad de ese
   tramo, hacia abajo al múltiplo de 2 in.

No es el algoritmo de la formada con otros números: tiene dos objetivos (caber entera y cierre a 1 in) y la regla de no encimar. Si
no cabe ni la primera placa (`inicio + h > a`), la generación se rechaza. Los paneles de cierre no llevan diagonal.

| Alto del poste | Elevaciones de las placas | Caso |
|---|---|---|
| 132 | 8, 52, 96, 110, 126 | cierre e intermedia |
| 120 | 8, 52, 96, 114 | cierre |
| 104 | 8, 52, 96 | el cierre se encimaría: no se pone |
| 101 | 8, 52, 96 | la última queda al ras |
| 100 | 8, 52, 72, 94 | la de 96 no cabe; cierre e intermedia |

### 3.7 Planta

- **Lado A** es la cara +Y de la placa: el ángulo se inserta sin espejear, con su origen en Y = + medio espesor de la placa. **Lado
  B** es la cara −Y: espejeado en Y, en Y = − medio espesor. El espesor sale de la fila de catálogo de la placa.
- **Miembros:** por cada lado, **una instancia por tramo distinto**. Un tramo es el par de X de los dos barrenos; los niveles con el
  mismo tramo se colapsan. `LONGITUD` = diferencia de X: para una diagonal es su proyección.
- **Mismo lado:** si un travesaño y una diagonal quedan del mismo lado con el mismo tramo, se dibuja una sola instancia. El apilado
  físico de dos piezas en un mismo lado no se modela.
- **Con refuerzo parcial:** los niveles reforzados tienen otro tramo, así que un lado puede llevar dos o tres instancias.
- **Placas M:** una por poste y por posición X distinta (`FIN_ALMA` y cara plana).
- **Postes:** el bloque de planta del poste; con refuerzo, además el del refuerzo espejeado en su posición.
- **Placas base:** con su `MONTAJE_POSTE` sobre el origen del poste y sin parámetros (§3.1).

### 3.8 BOM

Poste × 2 (largo = alto); refuerzo por lado reforzado (largo = su altura); placa base × 2; placa de celosía (2 por nivel);
horizontal y diagonal por largo de corte y por lado. La tornillería no tiene datos de catálogo y queda fuera.

## 4. Persistencia y compatibilidad

DTO `RackFrameProjectDocument`, campos nuevos anulables, con atributo de «no escribir si es nulo»:

| Campo | Ausente significa |
|---|---|
| `Construction` | `Formed` |
| `CelosiaStartElevation` (in) | no aplica (formada); en una estructural, documento inválido |
| `LatticePlateCatalogId` en cada poste | sin placa de celosía (formada) |

- **Formadas sin cambio de bytes.** Una cabecera formada, suelta o anidada en un documento de sistema, se reescribe idéntica. Es
  además lo que mantiene legibles esos documentos para una compilación anterior, cuyo lector AUTH-13 rechaza miembros desconocidos.
- **Transporte de la estructural suelta.** La cabecera suelta viaja en el envoltorio `RackProjectDocument`. Una estructural se
  escribe en una ranura nueva, `StructuralHeader`, y deja `Header` en nulo. `SchemaVersion` no cambia en ningún nivel.
- **Compilación anterior: falla cerrado.** No conoce la ranura, no encuentra `Header` y rechaza el proyecto como no utilizable
  (`IsUsableHeader`), que es lo que ya hace con un proyecto vacío. No puede dibujarlo, editarlo ni duplicarlo como formada.
- **La ranura no se escribe cuando es nula.** Si se escribiera, cambiarían los bytes de los proyectos de todos los kinds y el
  AUTH-13 de una compilación anterior los rechazaría.
- **Compilación nueva: rechazo por defecto (A-7).** Las lecturas que ya existen (`RackProjectStore.Deserialize` y `Load`,
  `RackFrameProjectStore.Deserialize` y `RackFrameProjectDocument.ToConfiguration` de los documentos de sistema) rechazan con su
  motivo una cabecera estructural: ranura `StructuralHeader` presente, o `Construction` estructural en `Header`, en una cabecera
  desnuda o en un DTO anidado. La lectura del almacén de Selectivo (`SelectivePalletDesignStore`) rechaza igual un diseño con una
  cabecera anidada estructural: es la que decide si un hermano de Selectivo es legible.
- **Quién la acepta:** solo la entrada de cabecera suelta, que usan la ventana, el kind `cabecera` (BOM y reestampado), su dibujo,
  el preflight de sus fuentes internas, el puerto de cabecera de AUTH-13 y el lector de la población del proyecto. Exige que
  ranura y campo coincidan, y rechaza un envoltorio con `Header` y `StructuralHeader` a la vez.
- **Preflight de otro kind.** Un diseño interno que es una cabecera estructural bloquea como `WrongKind`, igual que hoy una
  cabecera formada ajena; no cae en el fallback benigno.
- **Copia.** `DeepCopy` conserva la construcción: copia lo que ya está en memoria.
- **AUTH-13.** Se extienden el lector crudo (`AuthoredRawReader`: ranura y miembros nuevos), `AuthoredCanonical` y
  `AuthoredTypedValues`: dos cabeceras que solo difieren en los campos nuevos no son iguales. El **puerto de cabecera** acepta una
  estructural y la materializa por la entrada de cabecera suelta: «Insertar vista» y la proyección funcionan con ella; un
  hermano con ranura y campo que no coinciden da `Unreadable`, no una excepción. En **Dinámico y Push Back**, una cabecera anidada
  estructural se rechaza en la etapa cruda o canónica, con resultado `Unreadable`; nunca al materializar, que queda fuera de la
  captura. En **Selectivo**, cuyo puerto no tiene esas etapas, la rechaza la lectura de su almacén y el hermano queda ilegible.
- **Población del proyecto (I-63).** `RackMetricDesignReader` decide si un diseño es legible con la lectura por defecto. Para
  `cabecera` pasa a usar la entrada de cabecera suelta: una estructural es legible y cuenta en la población, igual que la acepta
  el handler del BOM. Se conserva la equivalencia lector–handler que esa fundación declara.
- **Puerta de salida (I-63, D-27).** `RackOutputVerdict` sigue siendo la **única** composición de la puerta. Recibe la rama de
  `cabecera` (§6) y `CabeceraKindHandler.OutputBlockedReason` delega en ella, como hace Push Back. D-27 decía «los demás kinds →
  `Allow`, sin leer nada»: I-72 lo extiende solo para una cabecera que se lee como estructural.
- **`RestampDesign`** usa la entrada de cabecera suelta: duplicar conserva la construcción.
- **Plantillas (A-6).** Las estructurales viven en `structural-header-templates.json`, con sus campos `latticePlate` y
  `celosiaStartElevation`. `header-templates.json`, `RackFrameTemplateProvider.Load()` y `RackFrameTemplateCatalog.All` no cambian:
  el configurador clásico, el contexto embebido y las plantillas de usuario ven lo mismo que hoy. Una plantilla estructural con una
  pieza vacía, inexistente o formada es error del validador; no hay fallback a `defaults.json`.
- **Catálogo.** Columna `construccion` al final del encabezado de `secciones.csv` y `base-plates.csv`; columna del sobrante de
  extremo en `secciones.csv`; `lattice-plates.csv` nuevo. Las filas existentes no se tocan: el lector tolera filas más cortas.
- **Biblioteca de diseños:** fuera de alcance. No se ofrece guardar una estructural; un archivo que la traiga cae en el rechazo por
  defecto.

## 5. Interfaz

La aprobada por el Owner (decisiones §3.4). Todo aparece solo con tipo estructural y solo en la cabecera suelta; en el contexto
embebido de un rack el campo de tipo no existe y las plantillas son las de hoy.

| Pestaña | Cambio |
|---|---|
| Cabecera | «Tipo de cabecera». «Peralte del poste» de solo lectura. «Calculado» suma «Placas M» |
| Alzado | Placas M en cada horizontal. «Lado» en panel y horizontal, con A, B y Ambos. «Arreglo» limitado a sin celosía y diagonal simple. «Cantidad» fija en 1. «Punto de inicio» y «Punto de fin» de solo lectura. La diagonal del alzado usa la regla A-8 |
| Postes y placas | «Placa de celosía». «Peralte de la placa» de solo lectura. «Poste reforzado», «Tipo de refuerzo» y «Altura del refuerzo» son los campos de hoy; «Tipo de refuerzo» ofrece solo postes estructurales |
| Avanzado | «Inicio de la celosía» en pulgadas. Las dos separaciones de la diagonal no aplican |

### 5.1 Reglas del editor para una estructural

- **Alto:** no se recalcula al abrir ni tras cada escritura. Escribir otro alto regenera desde la plantilla, como hoy.
- **Operaciones que mueven o añaden una horizontal** («Elevación», «Desplazar», «Claro», «Agregar panel arriba», «Duplicar arriba»,
  «Dividir en dos»): se rechazan si una placa quedaría por encima del tope o a menos de `h` de otra. Ninguna cambia el alto.
- **Claro mínimo:** el alto de la placa, no los 4 in de la formada.
- **Cambio de tipo:** regenera desde la plantilla del tipo con **sus** piezas (poste, placa base, placa de celosía y celosía);
  conserva alto y profundidad; avisa antes de lo que se pierde. No reutiliza el poste anterior.
- **«Comprobación»:** muestra los motivos del resolvedor. Los avisos de troquel de la formada no aplican.
- **Nombre:** una estructural nueva recibe su nombre automático «Cabecera N», igual que una formada.

Diferencia con el prototipo: «Ambos lados» es una opción de «Lado», no «Cantidad 2» ni «Diagonal doble» (D-05).

## 6. Semántica de fallo y configuraciones no soportadas

**Canal.** El resolvedor devuelve la cabecera **entera** —lateral y planta— o una lista de motivos. No hay resultado parcial.

- **Dibujo:** las tres rutas —«Actualizar» por la puerta de la ventana, inserción de vistas y proyección— resuelven una vez,
  **antes de tocar ningún bloque**. Si falla no redefinen ni insertan nada, en ninguna vista, y escriben el motivo en la línea de
  comandos. La proyección no tiene hoy bloqueo de salida para `cabecera`: lo recibe.
- **`RACKBOMTOTAL`:** una estructural que no resuelve bloquea el total del dibujo, por la política vigente de I-42. No es un
  comportamiento nuevo, pero el Owner debe saberlo.
- **Ventana:** los motivos salen en «Comprobación» y «Actualizar» e «Insertar» quedan bloqueados con ese motivo.
- **BOM y población:** una sola autoridad, `RackOutputVerdict`. Si el diseño se lee como cabecera estructural, la resuelve: sin
  motivos, `Allow`; con motivos, `Deny` con el motivo; catálogo no disponible o excepción, `Undetermined`. Cualquier otro diseño
  de `cabecera` —formada o ilegible— sigue en `Allow` sin leer más, como hoy. El handler delega en ella con la correspondencia
  que ya existe (`Deny` → motivo; lo demás → nulo). La población y `RACKBOMTOTAL` dan así la misma respuesta.

**Conexión ausente = fallo, nunca origen.** Una fila **declarada** en (0, 0) es válida. Lo que el resolvedor exige:

| Pieza | LATERAL | PLANTA |
|---|---|---|
| Poste | bloque; `FIN_ALMA`; `FIN_PATIN` si hay refuerzo | bloque; `FIN_ALMA`; `FIN_PATIN` si hay refuerzo |
| Refuerzo | bloque; `FIN_PATIN` | bloque; `FIN_PATIN` |
| Placa M | bloque; `TROQUEL_CELOSIA_1`; `TROQUEL_CELOSIA_2`; alto y espesor en su fila | bloque; `TROQUEL_CELOSIA`, con la misma X que los dos de LATERAL |
| Celosía | bloque; `CELOSIA`; sobrante de extremo en su fila | bloque; `CELOSIA` |
| Placa base | bloque; `MONTAJE_POSTE` | bloque; `MONTAJE_POSTE` |

**No soportado en estructural:** cantidad distinta de 1; arreglos doble, en X, en K y `Custom`; dos placas encimadas; una placa por
encima del tope; una placa a caballo del final del refuerzo; puntos de conexión del panel distintos de los de §3.2. El editor no los
ofrece o los rechaza al escribir, y un documento que los traiga no resuelve.

**Entradas por las que un sistema recibe una cabecera** (adenda del Discovery §15), y dónde falla cerrado cada una:

| Entrada | Fallo |
|---|---|
| Carga de un documento de Selectivo, Dinámico o Push Back con una cabecera anidada estructural | rechazo por defecto de `ToConfiguration` |
| Carga de una cabecera desnuda o de un envoltorio con `Header` estructural | rechazo por defecto del almacén |
| Biblioteca → configurador clásico; «Personalizar» → abrir de biblioteca | rechazo por defecto del almacén; el módulo ya muestra el fallo de apertura |
| `RACKEDITAR` sobre una cabecera estructural | `CabeceraKindHandler.Edit` avisa que se edita en la ventana RackCad y no abre el clásico |
| Plantillas del clásico y del contexto embebido | `Load()` no contiene plantillas estructurales |
| Captura para copia por lotes (`HeaderConfigurationSnapshot.TryCapture`) | su origen es una cabecera del sistema o el resultado del configurador clásico, que no puede producir una estructural; respaldo: los constructores de la formada |
| Comparador AUTH-13 con una cabecera anidada estructural | Dinámico y Push Back: `Unreadable` en la etapa cruda o canónica. Selectivo: hermano ilegible por la lectura de su almacén |
| Cualquier otra llegada en memoria | los constructores de la formada y `BomBuilder.Build` rechazan una estructural |

**Catálogo:** `construccion` desconocida o en un rol sin lista estructural; plantilla estructural con pieza vacía, inexistente o
formada; plantilla formada con pieza estructural. Todos son errores del validador.

La formada conserva su comportamiento, incluido su fallback al origen: cambiarlo está fuera de alcance.

## 7. No-objetivos

Análisis estructural, RAM Elements y capacidad. Catálogo AISC. El editor clásico. I-69 y Largueros. El cambio de nombre del poste
omega (D-03). El poste de 4 in: sus filas no entran en los datos de I-72 hasta que exista su bloque. Tornillería. Cabecera
estructural dentro de un rack. Biblioteca de diseños. Plantillas de usuario estructurales. El apilado de dos piezas en un mismo
lado. Corregir el desfase entre dibujo y BOM de la formada (Discovery §11, EXP-08). Familias sin conexiones definidas.

## 8. Invariantes y obligaciones de prueba

Los datos del Owner no están versionados hoy, así que los RED de G1 se observan **en G1, con los CSV del caso inicial ya en la
rama**. Los de INV-06b, INV-16b, INV-17 e INV-24 se observan en G2.

| ID | Invariante | Prueba y RED esperado |
|---|---|---|
| INV-01 | La formada no cambia: instancias de lateral y planta y BOM idénticos | caracterización escrita **antes** del cambio sobre un corpus: plantilla estándar a varias alturas; refuerzo en un lado y en los dos; cantidad 2; arreglos doble, X y K; caras `Back` y `Both`; postes y placas distintos por lado. RED por sabotaje de cada constructor |
| INV-02 | Catálogo distribuido: `PostProfiles`, `TrussProfiles` y `BasePlates` contienen **exactamente** los ids de `main`, y las listas estructurales exactamente los del caso inicial | por identidad de ids y conteo, no por el clasificador. RED: con los CSV del Owner y sin el reparto, los ids estructurales aparecen en las listas legadas |
| INV-03 | Los selectores de poste, celosía y placa de Selectivo, Dinámico, Push Back y cabecera formada, y la lista de plantillas del clásico y del contexto embebido, ofrecen exactamente los ids de `main` | por identidad; RED como INV-02 |
| INV-04 | `ShippedCatalogIntegrityTests` conserva 1 error y 2 advertencias sin ampliar la lista tolerada | la prueba existente, sin cambio en esas aserciones. RED: con los CSV del Owner y sin la colección de placas, la placa M da error |
| INV-05 | Placas, barrenos y extremos de miembros del caso de referencia, en lateral, calculados desde las filas del catálogo | conductual; RED por valor |
| INV-06a | Dirección en el resolvedor: panel 1 del poste derecho, alterna; «Auto» de la formada intacto | conductual, las dos construcciones |
| INV-06b | El alzado del editor dibuja la diagonal con la misma regla A-8 | UI |
| INV-07 | `LONGITUD` = entre barrenos; BOM = corte; los dos del mismo modelo resuelto | conductual; compara dibujo y BOM |
| INV-08 | Lado A, B y Ambos: conteo del BOM y una instancia en lateral | conductual |
| INV-09 | Cada fila de la tabla del §6 que falte da fallo con motivo, sin instancias en **ninguna** vista; una fila en (0, 0) no es ausencia; un sobrante ausente no es cero | parametrizada, una fila retirada por caso y por vista |
| INV-10 | Cada configuración no soportada del §6 no resuelve | conductual, una por caso |
| INV-11 | Ida y vuelta de una estructural por la entrada de cabecera suelta | conductual |
| INV-12 | Fallo cerrado: (a) el JSON de una estructural no tiene `Header`, y un lector con el vocabulario de `main` —un DTO congelado dentro de la prueba— obtiene cabecera nula que `IsUsableHeader` rechaza; (b) las lecturas por defecto de la compilación nueva rechazan la ranura, la cabecera desnuda y el DTO anidado; (c) la entrada de cabecera suelta rechaza ranura y campo que no coinciden, y `Header` y ranura a la vez; (d) el JSON de un proyecto de cualquier otro kind no contiene la ranura | conductual; ejecuta el rechazo, no mira el sello |
| INV-13 | Comparador authored: (a) dos vistas de una estructural suelta iguales dan valor único con la construcción conservada; (b) si solo difieren en un campo nuevo, son divergentes; (c) una cabecera anidada estructural en un hermano de Dinámico o de Push Back da `Unreadable`, y en uno de Selectivo lo deja ilegible, sin excepción en ningún caso; (d) un hermano de `cabecera` con ranura y campo que no coinciden da `Unreadable` | conductual, un caso por letra y por kind |
| INV-14 | Duplicar y reestampar conservan la construcción | conductual sobre la función de Application que el handler llama; el enlace con el handler, por guarda de fuente |
| INV-15 | Cada entrada de la tabla de sistemas del §6 rechaza una estructural | parametrizada por entrada |
| INV-16a | La lectura por defecto, que es la que usan `RACKEDITAR` y la biblioteca, rechaza una estructural con su motivo | conductual |
| INV-16b | `CabeceraKindHandler.Edit` avisa y no llega a `EditCabecera` con una estructural | prueba del predicado puro y guarda de fuente en el kind handler |
| INV-17 | Los campos nuevos solo aparecen con tipo estructural y en cabecera suelta | UI |
| INV-18 | Elevaciones estándar y cierre: las cinco filas de la tabla del §3.6; ninguna placa por encima del tope; rechazo si no cabe la primera | parametrizada; RED por valor |
| INV-19 | Refuerzo en lateral: posición del segundo canal, placa M en la cara plana dentro de la zona y en `FIN_ALMA` fuera, largos por nivel, línea «Refuerzo» del BOM, un lado reforzado y el otro no, y el texto del Owner en el rechazo de la placa a caballo | conductual, con valores calculados desde el catálogo |
| INV-20 | Planta (§3.7): cara A y B, una instancia por tramo y lado, `LONGITUD` proyectada, colapso en mismo lado, caso con refuerzo parcial, placas M por posición | conductual; RED por valor |
| INV-21 | Parámetros dinámicos de cada instancia estructural = lo que declara `CatalogBlockParameters`: poste `LONGITUD` solo en lateral; celosía `LONGITUD`; placa M y placa base, ninguno | la guarda del manifiesto, con el constructor estructural añadido a su lista |
| INV-22 | Formadas sin cambio de bytes: una cabecera suelta y un documento de Selectivo y de Dinámico de `main` con cabeceras anidadas se reescriben idénticos | conductual, con documentos de `main` |
| INV-23 | Validador: `construccion` desconocida; `ESTRUCTURAL` en LARGUERO o SEPARADOR; plantilla estructural con pieza vacía, inexistente o formada; plantilla formada con pieza estructural | conductual, un caso por regla |
| INV-24 | Editor (§5.1): el alto no se recalcula; cada operación que saca una placa del poste o la encima se rechaza; el claro mínimo es `h`; el cambio de tipo deja las piezas de la plantilla y conserva alto y profundidad; nombre automático | Application y UI |
| INV-25 | Población del proyecto: una cabecera estructural es legible para `RackMetricDesignReader` y la acepta la función de Application con la que el handler arma el BOM; una que esa función no acepta tampoco es legible; una formada, igual que en `main` | conductual: ejecuta las dos funciones sobre el mismo diseño. Las pruebas no referencian el Plugin: el enlace con el handler lo vigila la guarda de fuente de I-63 |
| INV-26 | La X de `TROQUEL_CELOSIA` en PLANTA distinta de la de los troqueles de LATERAL es fallo con motivo | conductual |
| INV-27 | Puerta de salida: `RackOutputVerdict` da `Deny` con el motivo a una estructural que no resuelve, `Allow` a una que resuelve, `Undetermined` sin catálogo o con excepción, y `Allow` a una cabecera formada o ilegible, igual que en `main`; el handler de `cabecera` delega y no compone la puerta | conductual, más una guarda de delegación como la INV-33 de I-63. La expectativa «los demás kinds → `Allow`» de I-63 se actualiza a conciencia solo para la estructural |
| INV-28 | En el preflight de otro kind, un diseño interno que es una cabecera estructural bloquea como `WrongKind` | conductual |

Expectativas que dependen de los datos y se actualizan a conciencia: el conteo de filas de `secciones.csv`.
`CatalogBackedStandardServiceTests` no cambia.

## 9. Owner Validation

Sobre el Candidato final, con el DLL del worktree y la biblioteca del Owner.

| OV | Escenario |
|---|---|
| OV-1 | Crear una cabecera estructural en la ventana e insertar la lateral: postes, placas base, placas M en su elevación, travesaños en el troquel 1, diagonales en zigzag desde el poste derecho |
| OV-2 | Insertar la planta: placas M y miembros por lado |
| OV-3 | Cambiar «Lado» (travesaños en ambos; diagonales en A) y «Actualizar»: dibujo y BOM siguen de acuerdo |
| OV-4 | BOM de la cabecera y `RACKBOMTOTAL`: piezas, cantidades y largos de corte |
| OV-5 | Guardar, cerrar y reabrir el DWG; `RACKDUPLICAR`; «Insertar vista»: nada se pierde |
| OV-6 | No contaminación: los selectores de Selectivo, Dinámico, Push Back y cabecera formada, y las plantillas del clásico, no listan nada estructural; una cabecera formada existente se dibuja igual |
| OV-7 | `RACKEDITAR` sobre la estructural: aviso, sin ventana clásica |
| OV-8 | Poste reforzado con altura parcial: caja en la zona, placa M en la cara plana abajo y en el alma arriba, largos distintos por nivel, línea «Refuerzo» en el BOM; y una altura que deja una placa a caballo: rechazo con su texto |
| OV-9 | Quitar una fila de conexión del poste en el CSV y «Actualizar»: motivo visible y ningún bloque modificado |

## 10. Archivos calientes y ownership

- **`assets/catalogs/`** (WORKFLOW §7). Las filas las dicta el Owner. Añadir `construccion` y el sobrante **edita la fila de
  encabezado** de `secciones.csv` y `base-plates.csv`, que son «append-only»: es un cambio coordinado, decidido por D-02, y quien
  integre segundo entre I-69 e I-72 resuelve el conflicto. I-69 añade además filas al final de `blocks.csv` y `connection-layout.csv`.
- **`src/RackCad.Plugin/RackCabeceraCommands.Door.cs`** es archivo caliente (`*Commands*.cs`): recibe el canal de fallo del §6. Un
  solo agente a la vez.
- **STOP si hace falta tocarlos:** los tres editores grandes; `RackFrameConfiguratorViewModel.cs` y su ventana;
  `RackMainMenuWindow.xaml.cs`; `UI/Editor/EditorModules.cs`; `SelectivePalletDesign.cs`; y los de Largueros:
  `RackCadWindowViewModel*.cs`, `RackCadWindowView.xaml`, `RackCadLibraryViewModel.cs`, `RackCadRackDoorPort*.cs`,
  `RackDesignValidation.cs`.
- **Escritura prevista.** Domain: `RackFrames/`. Application: `Catalogs/` (incluidos `CatalogBlockParameters`, `Validation/`,
  `RackCatalogExtensions`), `RackFrames/` (resolvedor, plantillas, fábrica), `Bom/BomBuilder.cs`, `Drawing/HeaderBlockInstance.cs`,
  `Persistence/` (`RackFrameProjectDocument`, `RackProjectDocument`, `RackProjectStore`, `RackFrameProjectStore`),
  `Systems/Shared/` (`SystemRegistry.Default`, `Authored*`, `RackAuthoredComparator.FourKinds`, `LibraryPieceRequirementsV2`),
  `VentanaRackCad/` (`CabeceraDraftEditor`, `CabeceraDoor`). UI: `VentanaRackCad/CabeceraEditorView*`. Plugin:
  `KindHandlers/CabeceraKindHandler.cs`, `Drawing/LateralHeaderDrawService.cs`, `Drawing/PlantaHeaderDrawService.cs`,
  `Views/RackViewBatchProducts.cs`, `Views/RackProjectionKindSessions.cs`, `RackCabeceraCommands.Door.cs`,
  `VentanaRackCad/RackCadCabeceraDoorCommands.cs`. Application además: `ComputedParameters/RackMetricDesignReader.cs` y
  `ComputedParameters/RackOutputVerdict.cs`. Pruebas, incluidas las de la puerta de I-63 cuya expectativa cambia; guías y un ADR
  nuevo.
- **Guardas de fuente de Core que fijan texto del Plugin** y que G2 tiene que respetar o actualizar a conciencia: `CabeceraDoorTests`,
  la guarda de la población (`ComputedParametersPopulationGuardTests`) y `RackUnitsGuardSourceTests`.
- **ADR nuevo, antes de implementar.** Registra A-1, A-2, A-3 y A-7 y **delimita ADR-0020 §4**: `secciones.csv` recibe una familia
  de miembros con bloque y una columna que cambia su reparto. Lo acepta el Owner.

## 11. Gates

- **G1 — geometría, conexiones, piezas y BOM.** ADR; datos del caso inicial (los CSV del Owner sin el cambio del omega y sin el
  poste de 4 in, más las filas de abajo); clasificador, colección de placas y plantillas; modelo, DTO y frontera de persistencia;
  regla de elevaciones; resolvedor con lateral y planta; BOM; rechazo en los constructores de la formada; lector de la población.
  Puerta de salida. Verificable sin interfaz ni AutoCAD: INV-01…INV-05, INV-06a, INV-07…INV-15, INV-16a, INV-18…INV-23 e
  INV-25…INV-28.
- **G2 — experiencia en la ventana RackCad.** Editor; cableado del dibujo y su canal de fallo; inserción, «Actualizar», «Insertar
  vista», proyección y duplicación en AutoCAD; aviso de `RACKEDITAR`; guías. Verificable: INV-06b, INV-16b, INV-17, INV-24 y Owner
  Validation.

Filas de datos que el Owner dicta al abrir G1, sin decisión pendiente: `construccion` de las piezas estructurales; fila de la placa M
en `lattice-plates.csv` (5 × 5 × 3/16); sobrante de 0.75 in en la fila del ángulo; filas PLANTA de `FIN_ALMA` y `FIN_PATIN`; la
plantilla estructural. Si falta una, el resolvedor falla con su motivo; no se suple. La fila PLANTA de la placa M ya la dio el
Owner, con el punto `TROQUEL_CELOSIA`.

## 12. Para el Architect y el Coordinador

- El arquetipo sigue en FOUNDATION EVOLUTION, ahora con M-08.
- EXP-01 es clase A **resuelta por decisión**: Owner (decisiones §3.1) y Coordinador (D-02, D-08). El ADR nuevo la registra.
- El poste reforzado y la planta son separables: el Coordinador puede diferir §3.5, la parte de refuerzo de §3.7, INV-19 y OV-8.
- La biblioteca de diseños queda fuera; entra si el Coordinador la pide, y toca archivos de Largueros.
- La conformidad registrada del Coordinador es sobre V3 y sin commit ni blob (decisiones §8.1). El acuerdo de Freeze necesita
  esta versión exacta.
- I-72 extiende dos decisiones integradas de I-63: la fila de `cabecera` del lector de diseño (D-26) y la puerta de salida (D-27).
  El ADR nuevo las registra y la entrada de FOUNDATIONS «Computed Parameters & Project Summary» se actualiza en el cierre.

## 13. Delta respecto de V5

| Sección | Cambio | Hallazgo |
|---|---|---|
| §4 | la puerta de salida tiene una sola autoridad, `RackOutputVerdict`, que recibe la rama de `cabecera`; la lectura del almacén de Selectivo entra en las que rechazan; preflight de otro kind | AR-19, AR-20, AR-21 |
| §4, §6 | AUTH-13: Dinámico y Push Back por etapa cruda o canónica, Selectivo por su almacén; ranura y campo que no coinciden en un hermano | AR-20 |
| §6 | «BOM y población» sustituye al bloqueo compuesto en el handler | AR-19 |
| §8 | INV-13 con Selectivo y el caso (d); INV-14 e INV-25 sobre la función de Application; INV-27 e INV-28 nuevos | AR-19, AR-20, AR-21 |
| §10, §11, §12 | `RackOutputVerdict.cs` y las pruebas de la puerta de I-63; G1 incluye la puerta; D-26 y D-27 de I-63 como decisiones extendidas | AR-19 |

## 14. Disposición de los hallazgos

**Rondas 1 y 2.** AR-01…AR-18: aceptados y **cerrados por el Architect** (decisiones §8.2 a §8.4).

**Ronda 3, sobre V5.**

| ID | Clase | Disposición |
|---|---|---|
| AR-19 | REQUIRED | **Aceptado, opción (a).** La puerta de salida conserva una sola autoridad: `RackOutputVerdict` recibe la rama de `cabecera` y el handler delega (§4, §6). Solo cambia el resultado de una cabecera que se lee como estructural; la formada y la ilegible siguen en `Allow`. Archivo en §10; D-27 en `extends` del contrato; INV-27 con su guarda de delegación |
| AR-20 | OPTIONAL | Aceptado: Selectivo rechaza por la lectura de su almacén, que entra en la lista del §4; caso (d) en INV-13 |
| AR-21 | OPTIONAL | Aceptado: INV-14 e INV-25 sobre la función de Application más guarda de fuente; preflight de otro kind como `WrongKind`, con INV-28 |
