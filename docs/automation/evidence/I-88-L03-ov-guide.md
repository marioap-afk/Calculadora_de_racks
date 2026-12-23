# I-88, lote 3: guía de la Owner Validation del marco rígido

> **Superado el 2026-12-22, sin validar.** El Owner no aceptó el enfoque de este lote: la columna y la viga deben salir enteras de sus motores ([decisiones de I-88](../decisions/I-88.md) §17). El Candidato `6ba654e2c` no se
> valida ni se integra. Lo que sigue queda como registro.

- **Qué se prueba:** la página «Nuevo › Marco rígido». Son doce casos, los MR-01 a MR-12, unos 50 minutos.
- **Quién:** el Owner, en AutoCAD 2025. Los casos 1 a 11, en un dibujo nuevo en pulgadas. El 12, en una **copia** de un dibujo tuyo anterior.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el número del caso y el texto exacto que sale, y sigue con el siguiente.
- **La viga y la columna:** este DLL trae también las páginas «Viga» y «Columna», iguales a las de sus guías ([I-88-ov-guide.md](I-88-ov-guide.md) y
  [I-88-L02-ov-guide.md](I-88-L02-ov-guide.md)). Puedes validar las tres con este.

## 1. Preparación

1. Cierra AutoCAD del todo y ábrelo con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` y elige `D:\i88-l03-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once».
3. `RACKCAD`, y en «Nuevo» pulsa «Marco rígido». También la abre la orden `RACKMARCO`.

## 2. Casos

### MR-01. Un marco con sus tres vistas

1. Sin cambiar nada, «Insertar vista…», deja las tres marcadas, «Insertar en el dibujo» y pica un punto.

**Debe verse:** la frontal con el centro de la columna A, abajo de su placa base, en ese punto; la lateral a su derecha y la planta debajo. La página dice «Del dibujo» y el marco se llama
«Marco 1». Sale en la lista de racks al pulsar «Volver a leer la lista».

### MR-02. El claro y la altura, como los tengas

1. En «El claro» escribe `300` en «De eje a eje». Después cambia el perfil de la columna a W10X49.
2. Escribe `280` en «Entre caras» y cambia el perfil a W12X65.
3. En «La altura» escribe `120` en «Libre, abajo». Después escribe `150` en «Arriba de la viga».

**Debe verse:** la casilla que escribes es la que se queda igual al cambiar de perfil; la otra sale sola y dice «sale sola». Las dos cuentas de abajo dan el largo de la viga y el alto de
la columna, y las cotas del dibujo dicen lo mismo.

### MR-03. Las uniones de lado

1. En «Uniones» prueba, en «La unión es», las tres rígidas: placa de extremo, con cartabón y placas en los patines.
2. En «Placa de extremo», cambia «Va» de «Extendida arriba y abajo» a «Al ras de la viga».
3. En «Placas en los patines», cambia el ancho y después borra la casilla.
4. Prueba las que dejan girar: ángulo de asiento, ménsula, placa de cortante y ángulos en el alma.

**Debe verse:** cada una de lado, de frente a la columna y en 3D, con sus medidas; qué lleva la viga y qué lleva la columna. Al borrar una casilla vuelve la medida propuesta. Con una unión que
deja girar sale un aviso, y no impide insertar.

### MR-04. La viga encima de la columna

1. Elige «Encima, por su patín». Cambia el vuelo a `12` y mira «Lo que cambia solo». Después ponlo en `0`.
2. Elige «Encima, placa con placa». Cambia el gramil de los barrenos a uno más chico.
3. Marca «Cartabones debajo de la tapa».

**Debe verse:** la viga crece con el vuelo y la columna baja lo que mide el peralte, y con placa, también la placa. Los tornillos pasan a los lados del patín de la viga, solo por las dos placas; con un
gramil chico pasan también por el patín. Con el vuelo en 0, la viga termina a ras de la columna y sale un aviso, no un error. **Confirma si esto es lo que usas** (D-65).

### MR-05. Un lado distinto del otro

1. En «Marco» quita «Iguales: la misma columna, unión y base».
2. En la columna B elige un HSS8X8X3/8 y la unión «Encima, placa con placa».
3. Mira «Uniones» y «Bases», con A y con B. Después marca otra vez «Iguales» y pulsa «Deshacer».

**Debe verse:** cada columna con lo suyo en la frontal, y sus dos cuentas aparte. «Iguales» copia lo de la A en la B, y «Deshacer» regresa la B como estaba. El tubo no lleva atiesadores y lo dice.

### MR-06. Cómo termina la columna

1. Con los dos lados iguales y la unión de placa de extremo con cartabón, en «Arriba de la viga» elige «Termina ahí, con una tapa».
2. Cambia la unión a «Placas en los patines».

**Debe verse:** primero una tapa que hace también de atiesador; después, la placa de arriba se alarga y es también la tapa.

### MR-07. La base

1. En «Bases» cambia el ancho y el fondo de la placa, y las anclas a «Entre los patines, junto al alma».
2. Marca «Cartabones hacia la viga y atrás». Quita y pon «Grout debajo de la placa» y «Dibujar las anclas».

**Debe verse:** la placa desde arriba y de frente cambia con cada cosa, en las dos columnas.

### MR-08. Con plantillas tuyas

1. En «Columna» haz una columna con cartabones y tapa y guárdala como plantilla `Poste M`. En «Viga», una viga con troqueles en el alma, y guárdala como `Trabe M`.
2. En «Marco rígido», en «Marco», elige la columna `Poste M`, y en «Viga», `Trabe M`.
3. En la página «Viga» cambia `Trabe M` y actualiza la plantilla. Regresa a «Marco rígido».

**Debe verse:** el marco toma el perfil, la base y los cartabones de la columna, y los troqueles de la viga. Los extremos de la viga salen de la unión. Cuando la plantilla cambia, el marco lo dice y sigue
con la de antes hasta que pulses «Traer la de ahora».

### MR-09. Actualizar, un solo «U» y el BOM

1. «Actualizar». Después escribe `U` en AutoCAD, y `REDO`.
2. Mira la pestaña «BOM», y después el BOM del dibujo en la sección «BOM y lista de racks».

**Debe verse:** las tres vistas se redibujan en su lugar y un solo `U` las regresa. El BOM lleva la columna, con cantidad 2 si las dos son iguales, y la viga, cada una con su perfil a su largo de corte y sus
piezas. Sin peso, sin anclas y sin tornillos.

### MR-10. Con dos puntos

1. «Marco nuevo». «Insertar vista…», deja solo «Planta» y elige la opción de dos puntos. Pica dos puntos del dibujo que no estén en la misma horizontal.
2. En otro marco nuevo escribe el claro en «Entre caras» y repítelo.

**Debe verse:** la planta corre de un punto al otro, con la columna A a la izquierda. El claro queda como la distancia entre los dos puntos: entre ejes, o entre las caras de las columnas.

### MR-11. Plantilla de marco, copiar y biblioteca

1. Abre «Marco 1» con `RACKEDITAR`. «Guardar como plantilla…», escribe `Marco tipo` y guarda.
2. «Marco nuevo», en «Plantilla» elige `Marco tipo`, escribe otro claro e inserta su frontal.
3. Cambia la unión y pulsa «Actualizar plantilla y su otro marco». Después `U` en AutoCAD.
4. «Copiar como nuevo» e insértalo. «Guardar en biblioteca…», y ábrelo después desde la biblioteca.

**Debe verse:** el nuevo sale igual que «Marco 1», con su propio claro. Al actualizar la plantilla cambian los dos; un solo `U` regresa los dos. La copia toma el siguiente nombre.

### MR-12. Un dibujo tuyo anterior

1. En una **copia** de un dibujo con racks y plantillas, inserta un marco y guarda una plantilla de marco.
2. Revisa «Plantillas de dibujo» y el BOM total.

**Debe verse:** tus plantillas y racks de antes siguen igual; el marco se suma, y su plantilla sale en la lista «Marcos rígidos».

## 3. Lo que este lote no hace, a propósito

- Marcos con más de dos columnas, vigas inclinadas ni entrepisos: los dejaste para después.
- Columnas de canal o de ángulo, y vigas de canal, de ángulo o de tubo.
- Patines soldados directo, ángulos o tes en los patines, la viga al alma de la columna y refuerzo del alma.
- Peso, anclas y tornillos en el BOM, y cálculo estructural: los avisos dicen cuándo lo revisa quien calcula.
- `RACKRENOMBRAR`, `RACKLAYOUT` y `RACKPROYECTAR` no toman un marco todavía, y lo dicen.

## 4. Tu respuesta

Di qué casos pasaron y cuáles no, y en MR-04 si los tornillos van por donde los pones tú. Si todo está bien y quieres que entre a RackCad, di «integra»: la integración espera tu orden.
