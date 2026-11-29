# I-72 — Proposal V3: cabecera estructural atornillada

Frozen: NO

Unit: `I-72`. Workflow: V2. Archetype propuesto: FOUNDATION EVOLUTION (M-02, M-04, M-05, M-06). Rama
`feature/cabecera-estructural-atornillada`, base `a0e12832`.
Discovery: [I-72-discovery.md](I-72-discovery.md). Contrato: [I-72-cabecera-estructural-atornillada.md](I-72-cabecera-estructural-atornillada.md).
Decisiones del Owner y del Coordinador: [decisions/I-72.md](../automation/decisions/I-72.md) §3 a §7.

Sustituye a las Proposals [V1](I-72-proposal-v1.md) y [V2](I-72-proposal-v2.md), que no llegaron a revisarse. El delta está en
el §13.

**IMPLEMENTATION AUTHORIZATION = NO.** Lista para revisión. El Owner ya respondió las tres preguntas del Discovery §14: el cierre
de arriba (§3.6), el sobrante del ángulo (§3.3) y el poste reforzado (§3.5). Del Owner solo quedan filas de datos (§11).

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
| A-4 | Geometría de la estructural: placas, barrenos, miembros y largos | un único resolvedor puro en Application, que consumen dibujo, BOM y editor |
| A-5 | Elevaciones estándar de la estructural | el mismo algoritmo de `RackFrameConfigurationFactory`, con parámetros propios (§3.6) |

**A-2 en detalle.** `secciones.csv` y `base-plates.csv` reciben la columna `construccion`: vacía o `FORMADA` (todas las filas de
hoy), o `ESTRUCTURAL`. El `rol` no cambia: un poste estructural sigue siendo `POSTE`. El proveedor manda las filas `ESTRUCTURAL` a
`StructuralPostProfiles`, `StructuralTrussProfiles` y `StructuralBasePlates`. `PostProfiles`, `TrussProfiles` y `BasePlates` siguen
conteniendo exactamente lo de hoy, así que ningún selector existente cambia y no hace falta filtro alguno en ningún sistema. Un
valor desconocido descarta la fila y es **error** del validador. El editor de cabecera pide sus opciones a un solo servicio, por
construcción.

**A-4 en detalle.** La cabecera formada conserva sus constructores tal cual. La entrada de cada uno (`LateralHeaderLayoutBuilder`,
`PlantaHeaderLayoutBuilder`, `RefreshPhysicalModel`, `BomBuilder.Build`) despacha por `Construction`. Para la estructural, dibujo y
BOM leen el **mismo** modelo resuelto: no hay un segundo cálculo de largos.

## 3. Comportamiento

Ejes de la vista lateral: X = fondo, Y = altura. El poste izquierdo va en X = 0 y el derecho, espejeado, en X = fondo.

### 3.1 Postes y placas base

- Alto = `LONGITUD` del poste. Fondo = distancia entre los orígenes de los dos postes espejeados. Igual que la formada.
- La placa base se inserta con su `MONTAJE_POSTE` sobre el origen del poste. No recibe `PERALTE` ni `LONGITUD`: se usa con las
  medidas del bloque.
- En planta el poste no recibe `PERALTE`: el canal no lo tiene.

### 3.2 Placas M

- Una por poste en cada horizontal. Origen X = origen del poste + `FIN_ALMA`.X (espejeado en el derecho). Origen Y = elevación de la
  horizontal, **sin ajuste a troquel**: va soldada.
- Sus barrenos salen de `connection-layout.csv`: `TROQUEL_CELOSIA_1` y `TROQUEL_CELOSIA_2` de la placa.

### 3.3 Travesaños y diagonales

- **Travesaño:** del troquel 1 de la placa izquierda al troquel 1 de la placa derecha del mismo nivel.
- **Diagonal** del panel entre los niveles *i* e *i*+1: sale del troquel 2 de la placa del poste de arranque en el nivel *i* y
  termina en el troquel 1 de la placa del poste opuesto en el nivel *i*+1.
- **Dirección (D-06):** «Auto» arranca el panel 1 en el poste **derecho** y alterna. Una dirección explícita se respeta. La regla de
  la formada, `BracingPanel.ResolveDiagonalDirection`, no se modifica.
- El miembro se inserta con su punto `CELOSIA` sobre el barreno de arranque y recibe `LONGITUD` = distancia entre barrenos.
- **Largo de corte** = distancia entre barrenos + 2 × el sobrante de extremo del perfil, que es un dato de su fila de catálogo
  (0.75 in, medido en el bloque y confirmado por el Owner). Es el largo que lleva el BOM.

Referencia con fondo 42 in y niveles a 8 y 52 in: travesaño 32.632 entre barrenos, 34.132 de corte; diagonal 51.622 entre barrenos,
53.122 de corte.

### 3.4 Lado (D-05)

- «Lado» es `MountingFace`, que ya existe y ya se persiste: `Front` = lado A, `Back` = lado B, `Both` = los dos.
- Estándar: travesaños en A, diagonales en B.
- `Both` son dos piezas físicas. En planta se ven las dos, a ± medio espesor de la placa; en lateral coinciden y se dibuja una.
- El BOM cuenta piezas físicas del modelo resuelto, no instancias dibujadas (mismo criterio que seguridad en planta).
- En estructural la cantidad de una horizontal es 1 y el arreglo de un panel es «Sin celosía» o «Diagonal simple». `Quantity` > 1,
  `DoubleDiagonal`, `XBracing` y `KBracing` apilan en vertical por troqueles y la placa M no tiene barrenos para eso.

### 3.5 Poste reforzado

Datos del Owner (decisiones §3.2, §6 y §7): el refuerzo forma una **caja** con el poste; su altura es un parámetro; la placa base no
cambia; en la zona reforzada la placa M va en la cara plana.

- **Modelo:** los campos que ya existen, por lado: `HasReinforcement`, `ReinforcementCatalogId` (un poste estructural; por defecto el
  mismo del poste) y `ReinforcementHeight`, desde la base.
- **Colocación:** el refuerzo es un segundo canal **espejeado respecto de su poste**, con los patines encontrados. Su origen queda en
  origen del poste + `FIN_PATIN`.X del poste + `FIN_PATIN`.X del refuerzo, y recibe `LONGITUD` = altura del refuerzo, acotada al alto.
- **Placa M en la zona reforzada:** su origen X es el origen del refuerzo, que es su cara plana. Fuera de la zona sigue en `FIN_ALMA`.
  Una placa está en la zona si el refuerzo la cubre entera (`elevación + h ≤ altura del refuerzo`) y fuera si empieza por encima.
  Una placa que queda a caballo del final del refuerzo no tiene dónde soldarse: es configuración no soportada (§6).
- **Miembros:** se resuelven de barreno a barreno, como siempre. Un nivel reforzado y uno sin reforzar tienen largos distintos, y cada
  lado se resuelve por separado.
- **Placa base:** la misma pieza y la misma colocación que en el poste sencillo.
- **BOM:** una línea «Refuerzo» por lado reforzado, con largo = altura del refuerzo; es la categoría que ya existe.

Referencia con el poste de 3 in: en la zona reforzada el troquel de la placa queda a 7.32 in de la cara exterior del poste (2 × 1.41 +
4.5), en vez de 4.684. Por eso `FIN_PATIN` se conserva: es lo que coloca el segundo canal.

### 3.6 Elevaciones estándar y cierre (D-04, decidido por el Owner)

La elevación de una horizontal es la del **borde inferior de su placa M**, que es el origen del bloque. Con `a` = alto del poste y
`h` = alto de la placa (5 in, de su fila de catálogo):

1. **Ninguna placa sobresale del poste.** Su borde superior queda en `a` o por debajo; al ras se permite.
2. **Arreglo:** la primera placa en el inicio de la celosía (8 in, editable) y una cada 44 in mientras quepa entera
   (`elevación + h ≤ a`).
3. **Cierre:** una placa más con su borde superior 1 in bajo el tope: elevación `a − h − 1`. Solo si queda por encima de la última
   del arreglo.
4. **Sin encimar:** si entre la última del arreglo y la de cierre hay menos de `h`, no se pone cierre.
5. **Intermedia:** si entre la última del arreglo y la de cierre hay más de 24 in, entra una placa intermedia con la fórmula de las
   formadas: la mitad de ese tramo, hacia abajo al múltiplo de 2 in.

Los paneles de cierre no llevan diagonal, como en las formadas. La regla 1 vale también para una elevación escrita a mano; la 3 solo
es lo que genera la plantilla. La distancia de 1 in y los 24 in son datos del Owner y de la formada; no se añade otra holgura.

| Alto del poste | Elevaciones de las placas | Caso |
|---|---|---|
| 132 | 8, 52, 96, 110, 126 | cierre e intermedia |
| 120 | 8, 52, 96, 114 | cierre |
| 104 | 8, 52, 96 | el cierre se encimaría: no se pone |
| 101 | 8, 52, 96 | la última queda al ras |
| 100 | 8, 52, 72, 94 | la de 96 no cabe; cierre e intermedia |

### 3.7 Vistas

Lateral y planta, las dos del kind `cabecera`. En planta, las placas M de un poste que coinciden se dibujan una vez; los miembros se
ven por lado. Con refuerzo, la planta dibuja la caja y una placa M por cada posición distinta (cara plana y `FIN_ALMA`).

### 3.8 BOM

Poste × 2 (largo = alto); refuerzo por lado reforzado (largo = su altura); placa base × 2; placa de celosía (2 por nivel);
horizontal y diagonal por largo de corte y por lado. La tornillería no tiene datos de catálogo y queda fuera.

## 4. Persistencia y compatibilidad

DTO `RackFrameProjectDocument`, campos nuevos anulables:

| Campo | Ausente significa |
|---|---|
| `Construction` | `Formed` |
| `CelosiaStartElevation` (in) | no aplica (formada) |
| `LatticePlateCatalogId` en cada poste | sin placa de celosía (formada) |

- Los campos nuevos **no se escriben cuando son nulos**: una cabecera formada existente se vuelve a guardar byte a byte igual.
- `MountingFace` ya está en el DTO; no cambia de forma.
- **Lectores viejos:** una compilación anterior ignoraría los campos y leería la cabecera como formada. Para que falle cerrado, una
  cabecera estructural se escribe con `SchemaVersion` «2.0»; las formadas siguen en «1.0». `SchemaGuard` ya rechaza un MAJOR mayor.
- `AuthoredTypedValues` y `AuthoredCanonical` incluyen los campos nuevos: dos cabeceras que solo difieren en ellos no son iguales.
- `RestampDesign` y `DeepCopy` son ida y vuelta del DTO: los campos viajan sin código propio.
- Plantilla: `header-templates.json` admite `construction`, `latticePlate` y `celosiaStartElevation`, opcionales. Entra una
  plantilla estructural; las formadas no cambian.
- Catálogo: columna `construccion` al final del encabezado de `secciones.csv` y `base-plates.csv`; columna del sobrante de extremo
  en `secciones.csv`; `lattice-plates.csv` nuevo. Las filas existentes no se tocan: el lector tolera filas más cortas.

## 5. Interfaz

La aprobada por el Owner (decisiones §3.4). Todo aparece solo con tipo estructural y solo en la cabecera suelta; en el contexto
embebido de un rack el campo de tipo no se muestra.

| Pestaña | Cambio |
|---|---|
| Cabecera | «Tipo de cabecera»; cambiarlo regenera desde la plantilla del tipo, con el aviso de pérdida que ya existe. «Peralte del poste» de solo lectura. «Calculado» suma «Placas M» |
| Alzado | Placas M en cada horizontal. «Lado» en panel y horizontal, con A, B y Ambos. «Arreglo» limitado a sin celosía y diagonal simple. «Cantidad» fija en 1. «Punto de inicio» y «Punto de fin» de solo lectura: troquel 2 y troquel 1 |
| Postes y placas | «Placa de celosía». «Peralte de la placa» de solo lectura. «Poste reforzado», «Tipo de refuerzo» y «Altura del refuerzo» son los campos de hoy; «Tipo de refuerzo» ofrece solo postes estructurales |
| Avanzado | «Inicio de la celosía» en pulgadas. Las dos separaciones de la diagonal no aplican |

Diferencia con el prototipo: «Ambos lados» es una opción de «Lado», no «Cantidad 2» ni «Diagonal doble» (D-05).

## 6. Semántica de fallo y configuraciones no soportadas

- **Conexión ausente = fallo, nunca origen.** Si falta una fila que el resolvedor necesita (`FIN_ALMA` del poste, los dos troqueles
  de la placa, `CELOSIA` del perfil, `MONTAJE_POSTE` de la placa base, el bloque de una pieza en la vista, el sobrante de extremo),
  no hay dibujo parcial: resultado con el motivo, cero instancias y BOM bloqueado. Una fila **declarada** en (0, 0) es válida. El
  poste de 4 in cae aquí mientras no tenga puntos ni bloque.
- **No soportado en estructural:** cantidad distinta de 1; arreglos doble, en X y en K; dos placas encimadas; una placa a caballo
  del final del refuerzo (§3.5). El editor no los ofrece, o los rechaza al escribir, y un documento que los traiga se bloquea con su
  motivo.
- **Sistemas:** una cabecera estructural no se asigna ni se copia a un poste de Selectivo, Dinámico o Push Back; se rechaza.
- **Editor clásico:** `RACKEDITAR` sobre una cabecera estructural no abre el configurador clásico; escribe en la línea de comandos
  que se edita en la ventana RackCad. Es una guarda en la orden, no un cambio del editor clásico.
- **Salida:** `CabeceraKindHandler.OutputBlockedReason` devuelve el motivo para una estructural que no resuelve. Para la formada
  sigue devolviendo nulo.
- **Catálogo:** `construccion` desconocida y pieza estructural referida por una plantilla formada son errores del validador.

La formada conserva su comportamiento, incluido su fallback al origen: cambiarlo está fuera de alcance.

## 7. No-objetivos

Análisis estructural, RAM Elements y capacidad. Catálogo AISC. El editor clásico. I-69 y Largueros. El cambio de nombre del poste
omega (D-03). El poste de 4 in mientras no tenga bloque. Tornillería. Cabecera estructural dentro de un rack. Corregir el desfase
entre dibujo y BOM de la formada (Discovery §11, EXP-08). Familias sin conexiones definidas.

## 8. Invariantes y obligaciones de prueba

| ID | Invariante | Prueba y RED esperado |
|---|---|---|
| INV-01 | La formada no cambia: instancias de lateral y planta y BOM idénticos | caracterización sobre la plantilla estándar a varias alturas, escrita **antes** del cambio; el RED es un sabotaje del despacho |
| INV-02 | `PostProfiles`, `TrussProfiles` y `BasePlates` del catálogo distribuido no contienen filas estructurales | conductual; falla hoy con los CSV del Owner |
| INV-03 | Los selectores de Selectivo, Dinámico, Push Back y cabecera formada ofrecen lo mismo que antes | UI y Application; falla hoy con los CSV del Owner |
| INV-04 | `ShippedCatalogIntegrityTests` conserva 1 error y 2 advertencias sin ampliar la lista tolerada | la prueba existente, sin cambios en esas aserciones; falla hoy por la placa M |
| INV-05 | Placas, barrenos y extremos de miembros del caso de referencia, calculados desde las filas del catálogo | conductual; RED por API ausente y por valor |
| INV-06 | Dirección: panel 1 del poste derecho, alterna; «Auto» de la formada intacto | conductual, las dos construcciones |
| INV-07 | `LONGITUD` = entre barrenos; BOM = corte; los dos del mismo modelo resuelto | conductual; compara dibujo y BOM |
| INV-08 | Lado A, B y Ambos: conteo del BOM, posición en planta, una instancia en lateral | conductual |
| INV-09 | Cada conexión ausente falla con motivo y sin instancias; una fila en (0, 0) no es ausencia | parametrizada, una fila retirada por caso |
| INV-10 | Configuraciones no soportadas se rechazan | conductual |
| INV-11 | Ida y vuelta de una estructural; una formada vieja se relee como formada y se reescribe idéntica | conductual, con documento de `main` |
| INV-12 | Una estructural se escribe con esquema 2.0 y una formada con 1.0 | conductual |
| INV-13 | El comparador authored distingue los campos nuevos | conductual |
| INV-14 | Duplicar y reestampar conservan la construcción | conductual |
| INV-15 | Los contextos embebidos y los sistemas rechazan una estructural | conductual; cierra el hueco de DC-05 |
| INV-16 | `RACKEDITAR` no abre el clásico sobre una estructural | guarda de fuente más prueba del predicado puro |
| INV-17 | Los campos nuevos solo aparecen con tipo estructural y en cabecera suelta | UI |
| INV-18 | Elevaciones estándar y cierre: las cinco filas de la tabla del §3.6, y ninguna placa por encima del tope | conductual, parametrizada; RED por valor. La generación de la formada no cambia (cubierta por INV-01) |
| INV-19 | Refuerzo: posición del segundo canal, placa M en la cara plana dentro de la zona y en `FIN_ALMA` fuera, largos por nivel, línea «Refuerzo» del BOM, un lado reforzado y el otro no, y rechazo de la placa a caballo | conductual, con los valores calculados desde las filas del catálogo; el refuerzo de la formada no cambia (INV-01) |

Expectativas que dependen de los datos y se actualizan a conciencia: el conteo de filas de `secciones.csv` y los conteos de las
listas estructurales. `CatalogBackedStandardServiceTests` no cambia.

## 9. Owner Validation

Sobre el Candidato final, con el DLL del worktree y la biblioteca del Owner.

| OV | Escenario |
|---|---|
| OV-1 | Crear una cabecera estructural en la ventana e insertar la lateral: postes, placas base, placas M en su elevación, travesaños en el troquel 1, diagonales en zigzag desde el poste derecho |
| OV-2 | Insertar la planta: placas M y miembros por lado |
| OV-3 | Cambiar «Lado» (travesaños en ambos; diagonales en A) y «Actualizar»: dibujo y BOM siguen de acuerdo |
| OV-4 | BOM de la cabecera y `RACKBOMTOTAL`: piezas, cantidades y largos de corte |
| OV-5 | Guardar, cerrar y reabrir el DWG; `RACKDUPLICAR`; «Insertar vista»: nada se pierde |
| OV-6 | No contaminación: los selectores de Selectivo, Dinámico, Push Back y cabecera formada no listan piezas estructurales; una cabecera formada existente se dibuja igual |
| OV-7 | `RACKEDITAR` sobre la estructural: aviso, sin ventana clásica |
| OV-8 | Poste reforzado con una altura de refuerzo parcial: caja en la zona, placa M en la cara plana abajo y en el alma arriba, largos distintos por nivel, línea «Refuerzo» en el BOM |

## 10. Archivos calientes y ownership

- `assets/catalogs/` (WORKFLOW §7). Las filas las dicta el Owner. Intersección con I-69 al final de `blocks.csv` y
  `connection-layout.csv`.
- No se toca: los tres editores grandes, `RackFrameConfiguratorViewModel.cs`, `SelectivePalletDesign.cs`, ni los archivos de la
  ventana que edita Largueros (`RackCadWindowViewModel*.cs`, `RackCadWindowView.xaml`, `RackCadLibraryViewModel.cs`,
  `RackCadRackDoorPort*.cs`, `RackDesignValidation.cs`). Necesitar uno es STOP.
- Escritura prevista: Domain `RackFrames/`; Application `Catalogs/`, `RackFrames/`, `Bom/BomBuilder.cs`,
  `Persistence/RackFrameProjectDocument.cs`, `Systems/Shared/Authored*.cs`, `VentanaRackCad/CabeceraDraftEditor.cs`; UI
  `VentanaRackCad/CabeceraEditorView*`; Plugin `KindHandlers/CabeceraKindHandler.cs`, `RackCabeceraCommands.cs`; pruebas; guías y
  un ADR nuevo, que nace antes de implementar.

## 11. Gates

- **G1 — geometría, conexiones, piezas y BOM.** Clasificador de construcción y colección de placas; datos del caso inicial (los CSV
  del Owner sin el cambio del omega y sin el poste de 4 in); modelo y DTO; resolvedor; instancias de lateral y planta; BOM;
  semántica de fallo; refuerzo en caja. Resultado verificable sin interfaz: INV-01…INV-14, INV-18 e INV-19.
- **G2 — experiencia en la ventana RackCad.** Editor, plantilla, inserción, «Actualizar», «Insertar vista», duplicación, guarda de
  `RACKEDITAR`, rechazo en sistemas, guías. Resultado verificable: INV-15…INV-17 y Owner Validation.

Filas de datos que el Owner dicta al abrir G1, sin decisión pendiente: `construccion` de las piezas estructurales; fila de la placa M
en `lattice-plates.csv` (5 × 5 × 3/16); sobrante de 0.75 in en la fila del ángulo; filas PLANTA de `FIN_ALMA` y `FIN_PATIN`; la
plantilla estructural. Si falta una, el resolvedor falla con su motivo (§6); no se suple.

## 12. Para el Architect

Confirmar: el arquetipo; EXP-01 como clase B; el esquema 2.0 condicionado a la construcción; el despacho por `Construction` en las
entradas existentes frente a tipos separados; el poste reforzado dentro de la primera entrega, que el Coordinador puede diferir sin
tocar el resto (§3.5 e INV-19 son separables).

## 13. Delta respecto de V1 y V2

Ni V1 ni V2 recibieron hallazgos: no llegaron a revisarse. Cambia solo lo que el Owner decidió el 2026-11-29.

| Versión | Sección | Cambio |
|---|---|---|
| V2 | cabecera, §3.6, §8, §11 | el cierre de arriba pasa de ABIERTO a regla cerrada (decisiones §5); INV-18 |
| V3 | §3.3 | el sobrante de 0.75 in queda confirmado por el Owner (decisiones §6) |
| V3 | §3.5, §3.7, §3.8, §5, §6 | el poste reforzado pasa de «no soportado» a regla definida: caja, altura como parámetro, placa base sin cambio, placa M en la cara plana (decisiones §6 y §7); la placa a caballo es la configuración no soportada que queda |
| V3 | §8, §9, §11 | INV-19 nueva; OV-8 en firme; G1 incluye el refuerzo; lista de filas de datos del Owner |
| V3 | §12 | el refuerzo, como punto separable para el Coordinador |

Todo lo demás es idéntico a V1.
