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
  La acción exige confirmación y deja gobernando el literal almacenado; la geometría puede cambiar.

Las referencias entre propiedades de racks distintos, la transferencia o fusión de variables entre dibujos y
las fórmulas de Custom BOM no forman parte de esta capacidad.

## Peralte del poste en el Selectivo formado

Desde I-74, el peralte general del poste de un Selectivo **formado** (`selective.postPeralte`, longitud en
pulgadas) también es vinculable ([Proposal V5](../initiatives/I-74-proposal-v5.md) §§4, 5.1, 7 y 8). Se vincula
**solo en la ventana RackCad**, en «Lo esencial» › «Peralte del poste», de un rack ya insertado y abierto desde el
dibujo. Admite las tres fuentes de la tabla anterior y muestra la fuente, la expresión y el valor efectivo. Los
postes que heredan siguen al efectivo; un peralte propio de poste o de placa y las cabeceras personalizadas no cambian.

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

- **Rack nuevo o duplicado: solo literal.** Un rack nuevo, el «Duplicar» del borrador o una plantilla de
  biblioteca dicen «Se vincula una vez insertado el rack». Tras la primera inserción, el mismo editor sigue literal
  y dice «Para vincularlo, ciérralo y vuelve a abrirlo». Una plantilla con el peralte vinculado abre con su literal
  guardado y un aviso.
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
(`selective.verticalClearance`) también se vinculan en la ventana RackCad, en «Lo esencial» › «Larguero y holguras», de
un rack ya insertado y abierto desde el dibujo ([Proposal V3 del Lote 02](../initiatives/I-74-L02-proposal-v3.md) §§4,
6 y 8). Funcionan como el peralte de la sección anterior: las mismas tres fuentes, Enter y Escape, «Desvincular» con el
efectivo completo y ninguna escritura mientras quede texto sin confirmar.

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
  campo de holgura de la ventana aceptaba el formato regional. El campo literal de un rack nuevo lo sigue aceptando.
- **Texto sin confirmar.** «Actualizar», «Insertar vista», «Actualizar todo» y el cambio de tipo de cabecera se
  bloquean con el título del campo y el motivo, por ejemplo «Holgura horizontal: …». «Guardar en biblioteca»,
  «Reemplazar», «Restaurar layout» y «Editar seguridad» se bloquean con «… «Holgura horizontal» tiene un valor sin
  confirmar: confírmalo con Enter o cancélalo con Escape.». Esto vale ahora también para el peralte. «Duplicar» copia
  lo confirmado.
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

- **Rack nuevo, duplicado o plantilla: solo literal.** Las holguras siguen siendo campo literal y su pista termina en
  «Se vincula una vez insertado el rack.» o, tras la primera inserción, «Para vincularlo, ciérralo y vuelve a abrirlo.».
- **X-L02-1: el clásico no aplica la guarda.** En `RACKEDITAR`, «Actualizar» e «Insertar» escriben la holgura
  horizontal, literal o vinculada, sin comprobar los medios frentes, como siempre: el clásico solo avisa al abrir de los
  que no caben. Los cambios de variables posteriores sí pasan por la guarda. Seguimiento en
  [ideas-futuras.md](../ideas-futuras.md).
- **Clásico: mismo dominio, mismos rótulos.** En `RACKEDITAR` las dos holguras también admiten un vínculo que da 0, y
  una variable histórica negativa se rechaza al elegirla en la lista. Sus rótulos («Tolerancia horizontal») no cambian.
