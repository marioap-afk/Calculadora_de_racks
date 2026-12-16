# Variables de proyecto y fórmulas

Las variables de proyecto pertenecen al dibujo completo. Un rack vinculado toma de ellas su valor efectivo;
el literal que tenía antes de vincularse queda congelado como respaldo explícito. La autoridad se guarda dentro
del DWG y se recupera al abrirlo de nuevo.

## Administrar variables con `RACKVARIABLES`

Ejecuta `RACKVARIABLES` —alias `RVA`— para abrir la sección **«Variables»** de la ventana RackCad, que no bloquea
AutoCAD. La ventana clásica **Variables de proyecto** sigue en el menú clásico: `RACKMENU` › «Variables de proyecto
(ventana clásica)». Cada variable muestra su nombre, tipo, definición, valor evaluado y los racks que la consumen.

- Escribe un número para guardar una definición literal.
- Empieza con `=` para guardar una fórmula, por ejemplo `=Holgura General + 2`.
- Las variables actuales son de longitud. Los números, resultados y diagnósticos visibles se expresan en
  **pulgadas (`in`)**, la unidad geométrica interna de RackCad.
- Renombrar conserva la identidad estable de la variable y no rompe las expresiones ya enlazadas.
- Eliminar una variable usada está bloqueado. **Desvincular todos y eliminar** exige confirmación y conserva en
  cada rack su valor efectivo actual.

Las fórmulas pueden depender de otras variables y usar las funciones que ofrece el editor. RackCad calcula el
grafo completo antes de guardar: una referencia desconocida, un nombre ambiguo, un ciclo, una dependencia que
falló, una expresión fuera de límites o un resultado inválido se muestran como diagnóstico y no sustituyen la
definición confirmada.

## Referencia directa y fórmula en `RACKEDITAR`

Los campos vinculables aceptan tres fuentes:

| Entrada confirmada | Fuente guardada | Efecto |
|---|---|---|
| `6` | Literal | El rack conserva su propio valor. |
| `=Holgura General` | Referencia directa | La propiedad sigue esa variable por su identidad estable. |
| `=MAX(Holgura General, Holgura Mínima) + 2` | Fórmula | La propiedad guarda una expresión enlazada a sus dependencias. |

Una referencia directa se reconoce solo cuando la expresión es exactamente un nombre único. Una operación,
función o combinación de variables se guarda como fórmula. Si hay nombres repetidos, el editor exige elegir la
opción calificada que identifica la variable exacta.

Escribir no cambia todavía la fuente. **Enter** valida y confirma; **Escape** restaura lo confirmado; perder el
foco no convierte un literal o una referencia en fórmula. El estado del campo muestra la fuente, el texto
canónico y el valor efectivo. El literal congelado permanece visible para explicar qué valor recuperaría el rack
al retirar el vínculo.

## Persistencia, propagación y recuperación

- Las definiciones y sus identidades sobreviven a guardar, cerrar y reabrir el DWG.
- `RACKEDITAR`, geometría y BOM consumen el mismo valor efectivo. Cambiar una dependencia propaga el resultado a
  sus consumidores en una operación atómica y con una sola regeneración del dibujo.
- `RACKDUPLICAR` conserva los vínculos a las mismas variables del dibujo. La exportación a biblioteca materializa
  valores y no transfiere el registro entre dibujos.
- Una lectura ilegible, referencia rota, ciclo o cambio concurrente falla cerrado: RackCad no inventa cero, no
  recorta el resultado y no reemplaza silenciosamente la última definición confirmada.
- **Referencias rotas** en `RACKVARIABLES` (en la ventana RackCad o en su ventana clásica de `RACKMENU`) permite reparar
  explícitamente quitando los vínculos reparables del rack.
  La acción exige confirmación y dice, por cada vínculo, con qué valor queda: el guardado en el rack, o el habitual de la
  pieza si el guardado no vale. La geometría puede cambiar.

Las referencias entre propiedades de racks distintos, la transferencia o fusión de variables entre dibujos y
las fórmulas de Custom BOM no forman parte de esta capacidad.

## Peralte del poste en el Selectivo formado

Desde I-74, el peralte general del poste de un Selectivo **formado** (`selective.postPeralte`, longitud en
pulgadas) también es vinculable ([Proposal V5](../initiatives/I-74-proposal-v5.md) §§4, 5.1, 7 y 8). Se vincula
**solo en la ventana RackCad**, en «Lo esencial» › «Peralte del poste». Admite las tres fuentes de la tabla anterior y
muestra la fuente, la expresión y el valor efectivo. Los postes que heredan siguen al efectivo; un peralte propio de
poste o de placa y las cabeceras personalizadas no cambian.

- **Confirmar.** Enter confirma un literal, una referencia o una fórmula; un número con Enter sobre una fuente es
  una edición literal. Perder el foco confirma solo un literal sobre otro literal y nunca cambia la fuente. Elegir
  una referencia en la lista también confirma. **Escape** cancela y restaura lo confirmado.
- **Lo que no se confirma no se escribe.** Con texto sin confirmar, «Actualizar», «Insertar vista», «Actualizar
  todo» y el cambio de tipo de cabecera se bloquean con «Peralte del poste: » y el motivo, por ejemplo «Confirma el
  valor con Enter o cancélalo con Escape». El borrador cuenta como modificado.
- **«Desvincular»** deja como literal el **efectivo completo**, no el número redondeado que muestra el campo. Con
  un vínculo roto se rechaza y remite a la reparación de «Variables».
- **Sintaxis.** Punto decimal invariante, el mismo de los campos vinculables de `RACKEDITAR`. Con una coma, el
  campo pide usar punto decimal.
- **Guarda de medios frentes.** Un cambio que mueve el peralte efectivo y deja sin caber un medio frente que cabía
  se rechaza entero. En el campo, la edición no se confirma. En la propagación (página «Variables»,
  `RACKVARIABLESAPLICAR`, «Actualizar todo» y la ventana clásica de variables), el diagnóstico nombra el rack y el
  frente, y no se escriben ni variables ni vistas; en «Actualizar todo», «Variables» falla y lo demás queda sin
  aplicar. Un medio frente que ya no cabía antes no cuenta.
- **Escritura sin confirmar.** Tras «Actualizar» o «Insertar vista», la ventana relee el rack y solo entonces
  da el borrador por guardado. Si AutoCAD escribió pero la relectura no lo confirma, el borrador sigue
  modificado y dice «AutoCAD escribió el rack, pero no se pudo confirmar cómo quedó; ciérralo y vuelve a abrirlo
  antes de seguir» (en la primera inserción, «colocó»). Ciérralo y vuelve a abrirlo antes de otra escritura
  (V5 §6.3).

Limitaciones:

- **Plantilla de biblioteca: solo literal.** Desde el Lote 03, un rack nuevo y la copia de «Duplicar» también se
  vinculan antes de insertarlos. Una plantilla no, ni un rack creado cuando no se pudieron leer las variables: el campo
  dice «Se vincula una vez insertado el rack» y, tras la primera inserción, «Para vincularlo, ciérralo y vuelve a
  abrirlo». Una plantilla con el peralte vinculado abre con su literal guardado y un aviso.
- **Estructural: solo lectura.** En un rack de cabeceras estructurales el campo dice «Lo da el poste
  seleccionado». Pasar a estructural con el peralte vinculado se rechaza: hay que desvincular primero.
- **R-4, precisión.** El campo muestra el efectivo redondeado (por ejemplo, 3.142 para 3.14159). Teclear de nuevo
  ese número guarda 3.142; para conservar el valor completo, usa «Desvincular».
- **`RACKEDITAR` conserva, pero no vincula.** Muestra el efectivo con tres decimales. Guardar sin tocar la caja
  conserva el vínculo y el literal y dibuja el efectivo completo. Un valor distinto del mostrado o del efectivo
  exacto rechaza la escritura entera y remite a la ventana. El clásico no crea, cambia ni quita este vínculo.
- **E-1.** Con un efectivo positivo menor que 0.0005 in, la caja del clásico muestra «0» y rechaza con «Peralte de
  poste inválido.»: no escribe nada, y ese rack se edita en la ventana.
- **X-1.** «Guardar en biblioteca» del clásico exporta el peralte con tres decimales, no el efectivo exacto; la
  diferencia es de 0.0005 in como mucho. La biblioteca de la ventana exporta el efectivo exacto.
- **H-1.** Un rack estructural con el vínculo sano solo se obtiene editando fuera de RackCad: todos los escritores
  de la app lo rechazan. No se puede desvincular ni reparar en la app, y bloquea los cambios de su variable. Se
  sale borrando el rack o deshaciendo. Seguimiento en [ideas-futuras.md](../ideas-futuras.md).

E-1 y X-1 son excepciones aceptadas por el Coordinador ([decisiones de I-74](../automation/decisions/I-74.md) §11).

## Holguras del Selectivo en la ventana RackCad

Desde el Lote 02 de I-74, «Holgura horizontal» (`selective.palletTolerance`) y «Holgura vertical»
(`selective.verticalClearance`) también se vinculan en la ventana RackCad, en «Lo esencial» › «Larguero y holguras»
([Proposal V3 del Lote 02](../initiatives/I-74-L02-proposal-v3.md) §§4, 6 y 8). Funcionan como el peralte de la sección
anterior: las mismas tres fuentes, Enter y Escape, «Desvincular» con el efectivo completo y ninguna escritura mientras
quede texto sin confirmar.

- **Cero vale.** Una holgura admite cualquier número mayor o igual que cero, como su literal. Una fórmula o una
  variable que da 0 es un vínculo sano con efectivo 0; antes era un vínculo roto. Un valor negativo se rechaza, con un
  motivo que depende del gesto:
  - un número escrito: «Holgura horizontal: debe ser un número mayor o igual que cero.» (o «Holgura vertical: …»);
  - una fórmula: «La fórmula no da una holgura horizontal válida: debe ser un número mayor o igual que cero.»;
  - elegir en la lista una variable negativa: «La variable «X» vale -1: el valor de esta propiedad debe ser un número
    mayor o igual que cero.».

  El peralte sigue exigiendo un número mayor que cero, con sus textos de siempre. La lista de variables no se filtra:
  `=X+3` con X = 0 vale para el peralte.
- **Sintaxis.** El campo vinculable usa punto decimal invariante y, ante una coma, pide usar punto decimal. Antes el
  campo de holgura de la ventana aceptaba el formato regional. El campo literal de una plantilla lo sigue aceptando.
- **Texto sin confirmar.** «Actualizar», «Insertar vista», «Actualizar todo» y el cambio de tipo de cabecera se
  bloquean con el título del campo y el motivo, por ejemplo «Holgura horizontal: …». «Guardar en biblioteca»,
  «Reemplazar» y «Restaurar layout» se bloquean con «… «Holgura horizontal» tiene un valor sin confirmar: confírmalo con
  Enter o cancélalo con Escape.». Esto vale ahora también para el peralte. «Duplicar» copia lo confirmado.
- **Guarda de medios frentes con la holgura horizontal.** La holgura horizontal cambia el largo de cada larguero. Un
  cambio que deja sin caber un medio frente que cabía se rechaza entero:
  - en el campo, que no confirma la edición;
  - en «Actualizar», «Insertar vista» y «Actualizar todo»;
  - en la propagación de un cambio de variables (página «Variables», `RACKVARIABLESAPLICAR` y «Actualizar todo»).

  El diagnóstico nombra el rack, los frentes y lo que cambió, y no se escribe nada. La holgura vertical no entra en el
  encaje.
- **Reparar.** Cuando el rechazo de una propagación ofrece reparar el rack, nombra las fuentes que la reparación
  retiraría, por ejemplo «… el valor congelado de su holgura vertical.».
- **Textos.** Los rechazos que decían «la tolerancia horizontal» dicen ahora «la holgura horizontal». La página
  «Variables» nombra «Holgura horizontal» y «Peralte del poste»; antes decía «Tolerancia horizontal» y «Otra propiedad».

Limitaciones:

- **Plantilla de biblioteca: solo literal.** Como el peralte de la sección anterior.
- **X-L02-1: el clásico no aplica la guarda.** En `RACKEDITAR`, «Actualizar» e «Insertar» escriben la holgura
  horizontal, literal o vinculada, sin comprobar los medios frentes, como siempre: el clásico solo avisa al abrir de los
  que no caben. Los cambios de variables posteriores sí pasan por la guarda. Seguimiento en
  [ideas-futuras.md](../ideas-futuras.md).
- **Clásico: mismo dominio, mismos rótulos.** En `RACKEDITAR` las dos holguras también admiten un vínculo que da 0, y
  una variable histórica negativa se rechaza al elegirla en la lista. Sus rótulos («Tolerancia horizontal») no cambian.

## Saque del tope y medidas del desviador en el Selectivo

Desde el Lote 03 de I-74, tres medidas de seguridad del Selectivo también se vinculan en la ventana RackCad, en la pestaña
«Extremos y seguridad», al elegir el tope o el desviador
([Proposal V3 del Lote 03](../initiatives/I-74-L03-proposal-v3.md) §§4 y 7):

| Campo | Nombre en los avisos | Qué valores admite | Qué cambia |
|---|---|---|---|
| «Saque» (`selective.safety.topeSaque`) | «Saque del tope» | mayor que cero | Cuánto sobresale el tope en el dibujo. El BOM no cambia. |
| «Longitud» (`selective.safety.desviadorLongitud`) | «Longitud del desviador» | entero par mayor de 8 | El largo del desviador, en el dibujo y en el BOM. |
| «Primer nivel sobre el primer troquel» (`selective.safety.desviadorPrimerNivel`) | «Primer nivel del desviador» | entero par mayor de 8 | La altura del primer desviador en el dibujo. El BOM no cambia. |

Funcionan como los campos anteriores: las mismas tres fuentes, Enter y Escape, «Desvincular» con el efectivo completo y
ninguna escritura mientras quede texto sin confirmar. El campo existe mientras el rack lleva ese elemento.

La seguridad se edita en esa pestaña: la ventana ya no ofrece «Editar seguridad…». `RACKEDITAR` conserva su botón «Elementos
de seguridad…».

- **Valor no admitido.** Si el número escrito, la variable o el resultado de la fórmula no cumple, el campo lo rechaza y
  dice qué admite. Solo cuenta el resultado: `=X+10` con X = 2 da 12 y vale para el desviador. Un cambio de variable que
  dejaría un valor no admitido en algún rack tampoco se escribe.
- **Vínculo guardado con un valor no admitido.** Es un vínculo roto: el rack no abre y no se dibuja con el valor por
  defecto. Se repara en «Variables», como cualquier otro.
- **Medidas antiguas.** Un desviador sin vínculo con una medida antigua que hoy no se admite, por ejemplo 10.5, se dibuja
  con 18, como siempre, y el campo muestra 18. Si no tocas el campo, el rack conserva su 10.5.
- **Cambiar de variante** conserva la medida y su vínculo.
- **Aviso de claro.** Si entre dos desviadores queda menos claro que su longitud, RackCad lo avisa, pero escribe. Lo dice en
  la pestaña «Extremos y seguridad» y, cuando lo provoca un cambio de variable, en la respuesta de «Variables», con el
  nombre del rack y solo si el problema es nuevo o ha empeorado. También puede causarlo la holgura vertical.

### Quitar el tope o el desviador

Elegir «Sin variante (no se dibuja)» en «Variante» pregunta antes y enumera lo que se pierde, incluido el vínculo, por
ejemplo «el vínculo del saque del tope a «X»». Al confirmar, el elemento y su vínculo salen juntos. La variable no cambia.

- **«Descartar»** recupera el elemento y su vínculo.
- **Volver a ponerlo** empieza con los valores por defecto y sin vínculo.

### En `RACKEDITAR`

El editor clásico abre el rack con los valores vigentes, pero no muestra estos vínculos ni permite crearlos, cambiarlos o
quitarlos.

- Guardar sin tocar esas medidas, o cambiar solo la variante, conserva el vínculo y el literal congelado.
- Cambiar una medida vinculada, o quitar el tope o el desviador que la lleva, rechaza la escritura entera. El mensaje dice
  qué medida lo impide y que el cambio se hace en la ventana RackCad.

### Cuando el vínculo no tiene a qué aplicarse

En estos cuatro casos el rack no abre, la página «Variables» lo muestra bloqueado, con su causa, y no ofrece repararlo:

- el rack no tiene ese tope o ese desviador;
- el catálogo de productos no conoce la pieza: devuélvela al catálogo;
- el rack guarda dos piezas de la misma familia y no se sabe a cuál corresponde el vínculo;
- el catálogo no trae ninguna pieza de seguridad: puede que no se haya podido leer.

Mientras siga así, tampoco se puede obtener el BOM total del dibujo ni cambiar las variables que usa ese rack.

## Los demás sistemas en la ventana RackCad

En la ventana `RACKCAD`, los campos de Dinámico, Push Back, Cantiléver, la cama suelta y la cabecera suelta se vinculan igual:
en un campo de número se escribe `=VARIABLE` o una fórmula. La variable da un valor que tiene que ser válido en ese campo; si
no lo es, se rehúsa y se dice por qué.

- **Las listas y las casillas** llevan al lado su propio campo, donde se escribe `=VARIABLE` con una variable de esa lista, o
  de Sí/No. Mientras la variable manda, la lista o la casilla se ve pero no se cambia.
- **Un campo vacío es «automático».** Para volver a automático, desvincula y vacía el campo.
- **En una cabecera suelta, una variable no borra lo hecho a mano.** El alto ajusta la misma cabecera y vuelve a calcular los
  cierres de arriba; si algo hecho a mano cambiaría (un cierre movido, un panel que ya no cabe), se rehúsa y dice qué es. Otra
  plantilla u otro tipo se rehúsan mientras haya cambios a mano. Los dos postes comparten el vínculo.
- **El tope de un brazo de Cantiléver** se puede poner y quitar con una variable. Escribe antes su altura extra: con la placa
  de extremo en una variable, el campo está abierto aunque todavía no haya tope.
- **Siguen a mano** el larguero suelto, los tramos de la secuencia «Avanzada» de un Cantiléver, y los paneles y horizontales
  de una cabecera.

`RACKEDITAR` no edita estos vínculos: un rack de estos sistemas con alguno se edita en la ventana RackCad.
