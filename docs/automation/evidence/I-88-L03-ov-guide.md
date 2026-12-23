# I-88, lote 3: guía de la Owner Validation del marco rígido

- **Qué se prueba:** la página «Nuevo › Marco rígido», hecha como en el cuarto boceto. Son doce casos, los MR-01 a MR-12, unos 50 minutos.
- **Quién:** el Owner, en AutoCAD 2025. Los casos 1 a 11, en un dibujo nuevo en pulgadas. El 12, en una **copia** de un dibujo tuyo anterior.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el número del caso y el texto exacto que sale, y sigue con el siguiente.
- **La viga y la columna:** este DLL trae también las páginas «Viga» y «Columna», y sus guías ([I-88-ov-guide.md](I-88-ov-guide.md) y [I-88-L02-ov-guide.md](I-88-L02-ov-guide.md)) se pueden hacer con él. «Columna» tiene
  tres cosas nuevas, que se prueban aquí en MR-07.
- **Un marco del DLL anterior no se abre:** los que hayas dibujado al probar `D:\i88-l03-ov` eran de prueba y guardaban otra cosa. La página lo dice; bórralos y hazlos de nuevo.

## 1. Preparación

1. Cierra AutoCAD del todo y ábrelo con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` y elige `D:\i88-l03-ov2\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once».
3. `RACKCAD`. La página se abre en «Nuevo», con «Marco rígido», o con la orden `RACKMARCO`.

## 2. Casos

### MR-01. Tu columna y tu viga, enteras

1. En «Columna» haz una columna W12X65 con dos cartabones en la base y guárdala como plantilla `C-2`. No le pongas nada para la viga.
2. En «Viga», deja la W21X44 con su placa en los dos extremos, agrégale un cartabón en las dos puntas y guárdala como plantilla `V-1`.
3. En «Marco rígido», en «Las columnas», elige `C-2`, y en «La viga», `V-1`.

**Debe verse:** el marco dibuja tu columna con sus cartabones y tu viga con su placa, tal como las guardaste. De cada una sale un resumen y un botón para abrirla. Los campos de la columna y de la viga ya no
salen aquí: el marco solo pide el claro y la altura. En «Para la viga» dice en rojo que la columna no trae nada. Los avisos de una pieza, como el de un cartabón más alto que su placa, son los mismos de su página.

### MR-02. La unión que falta, propuesta

1. Arriba del dibujo dice que a la columna le falta su parte. Pulsa «Ver la propuesta».
2. En «Uniones» mira «Lo que cambiaría» y los dibujos de antes y después. Regresa a «Marco» y vuelve a «Uniones»: nada cambió todavía.
3. Deja «Solo en este marco» y pulsa «Aplicar la propuesta». Después «Deshacer», y aplícala otra vez.

**Debe verse:** la propuesta barrena el patín de la columna igual que la placa de la viga y le pone atiesadores. Lo nuevo sale en verde. Al aplicarla, los barrenos caen juntos y la pestaña ya no dice
«por arreglar». La columna dice que tiene cambios solo de este marco, y tu plantilla `C-2` sigue igual.

### MR-03. Insertar, y el claro y la altura

1. «Insertar vista…», deja las tres marcadas, «Insertar en el dibujo» y pica un punto.
2. En «El claro» escribe `280` en «Entre caras». En «La altura» escribe `120` en «Libre, abajo». Abre «Las cuentas».
3. «Actualizar». Después escribe `U` en AutoCAD, y `REDO`.

**Debe verse:** la frontal con el centro de la columna A, abajo de su placa base, en el punto; la lateral a su derecha y la planta debajo. La casilla que escribes es la que manda y la otra dice «sale sola». Las
cuentas dan el largo de la viga y el alto de la columna, y las cotas dicen lo mismo. Un solo `U` regresa las tres vistas.

### MR-04. La viga encima de la columna

1. En «Viga» haz una W21X44 sin nada en sus dos extremos y guárdala como plantilla `V-2`.
2. En «Marco rígido», «Marco nuevo», y elige `C-2` y `V-2`: ninguna trae la unión.
3. En «Uniones», en «Ponerles la unión a las dos», elige «Encima, placa con placa» y aplícala. Pulsa «Deshacer» y aplica «Encima, por su patín».

**Debe verse:** con placa, los tornillos van a los lados del patín de la viga, solo por la placa de la viga y la tapa de la columna. Por su patín, atraviesan el patín de abajo y la tapa. **Confirma si esto es lo que
usas** (D-65).

### MR-05. Barrenos que no caen juntos, y uniones distintas

1. «Marco nuevo»: empieza sin plantillas y con las dos uniones bien. En la pestaña «Viga», «Extremos», cambia el paso de los barrenos de su placa y ve a «Uniones».
2. Mira las dos propuestas: mover los barrenos de la columna o los de la viga. Aplica una.
3. En la pestaña «Columna», «Vigas que recibe», cambia lo que recibe a la viga por una ménsula. Regresa a «Uniones».

**Debe verse:** primero dice qué no coincide, con las medidas de las dos, y el dibujo de los barrenos los enseña encimados. Después dice que cada pieza trae una unión distinta y ofrece dejar una de las
dos. Nunca cambia nada antes de aplicar.

### MR-06. Los campos de la pieza, dentro del marco

1. En «Marco nuevo», abre la pestaña «Columna» y luego «Viga».
2. Cambia el perfil de la columna y ponle una tapa. Regresa a «Marco» y pulsa «Deshacer» dos veces.

**Debe verse:** son las mismas pestañas y campos de las páginas «Columna» y «Viga». El alto y el largo no se escriben: los da el marco. Lo que cambias se ve en el marco al momento.

### MR-07. Lo nuevo de «Columna»

1. En la página «Columna», en lo que recibe a la viga, prueba las placas en los patines y, en la ménsula, el ángulo de arriba. En la tapa, los cartabones de abajo.

**Debe verse:** cada una con su vista previa y sus medidas, en las vistas del dibujo y en el BOM.

### MR-08. Dónde queda el cambio

1. En «Columna» haz una con la plantilla `C-2` e insértala en el dibujo. En «Marco rígido», «Marco nuevo», elige otra vez `C-2` y `V-1`, y en «Uniones» elige «En la plantilla «C-2»».
2. Lee lo que dice de las otras piezas del dibujo y aplícala. Después `U` en AutoCAD, y «Deshacer» en la página.
3. Repite con «En una plantilla nueva», con el nombre `C-2 barrenada`.

**Debe verse:** al guardar en `C-2`, la columna suelta toma los barrenos y los atiesadores, y el primer marco se queda como estaba. Un solo `U` regresa la columna y la plantilla. Con la plantilla nueva, el
marco sigue a `C-2 barrenada` y `C-2` no cambia.

### MR-09. Una plantilla que cambia después

1. En «Viga» cambia algo de `V-1` y actualiza la plantilla. Regresa al marco.

2. En «Viga» cambia otra vez `V-1`: elige una W24X55 en vez de la W21X44, y actualízala. En el marco pulsa «Traer la de ahora» y mira «Uniones», con sus dos propuestas.

**Debe verse:** el marco dice que `V-1` cambió y sigue con la de antes. «Traer la de ahora» la trae, y la unión se revisa otra vez. Con la viga más alta los barrenos ya no caen juntos, y
la página dice que la columna espera una W21X44 y llega una W24X55. Puedes mover los barrenos de la columna o los de la viga; de las dos formas, los atiesadores de la columna quedan frente a la viga nueva.

### MR-10. Dos columnas distintas

1. Quita «Las dos columnas iguales». En la B elige «Sin plantilla: hacerla aquí» y, en su pestaña, el perfil HSS8X8X3/8. Mira «Uniones», con A y con B.
2. Marca otra vez «Las dos columnas iguales» y pulsa «Deshacer».

**Debe verse:** cada columna con lo suyo y su propia unión, que se revisan y se arreglan aparte. «Las dos columnas iguales» copia la A en la B, y «Deshacer» regresa la B como estaba.

### MR-11. El BOM, dos puntos, plantilla de marco y biblioteca

1. Mira la pestaña «BOM» y después el BOM del dibujo, en «BOM y lista de racks».
2. En «Insertar vista…» deja solo «Planta» y elige la opción de dos puntos. Pica dos puntos que no estén en la misma horizontal.
3. «Guardar como plantilla…» con el nombre `Marco tipo`. En «Marco nuevo» elígela, escribe otro claro e inserta su frontal.
4. «Copiar como nuevo» e insértalo. «Guardar en biblioteca…», y ábrelo después desde ahí. Inserta también un marco con una unión sin arreglar.

**Debe verse:** el BOM lleva la columna, con cantidad 2 si son iguales, y la viga, cada una con las piezas que cuenta su propia página, sin peso, anclas ni tornillos. La planta corre de un punto al otro. El marco nuevo
sale igual, con su propio claro. El que tiene la unión sin arreglar se inserta y lo avisa.

### MR-12. Un dibujo tuyo anterior

1. En una **copia** de un dibujo con racks y plantillas, inserta un marco y guarda una plantilla de marco.
2. Revisa «Plantillas de dibujo» y el BOM total.

**Debe verse:** tus plantillas y racks de antes siguen igual; el marco se suma, y su plantilla sale en la lista «Marcos rígidos».

## 3. Lo que este lote no hace, a propósito

- Marcos con más de dos columnas, vigas inclinadas ni entrepisos: los dejaste para después.
- Peso, anclas y tornillos en el BOM, y cálculo estructural: los avisos dicen cuándo lo revisa quien calcula.
- `RACKRENOMBRAR`, `RACKLAYOUT` y `RACKPROYECTAR` no toman un marco todavía, y lo dicen.

## 4. Tu respuesta

Di qué casos pasaron y cuáles no, y en MR-04 si los tornillos van por donde los pones tú. Si todo está bien y quieres que entre a RackCad, di «integra»: la integración espera tu orden.
