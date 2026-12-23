# I-88, lote 2: guía de la Owner Validation de la columna

- **Qué se prueba:** la página «Nuevo › Columna». Son doce casos, los CL-01 a CL-12, unos 45 minutos.
- **Quién:** el Owner, en AutoCAD 2025. Los casos 1 a 11, en un dibujo nuevo en pulgadas. El 12, en una **copia** de un dibujo tuyo anterior.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el número del caso y el texto exacto que sale, y sigue con el siguiente.
- **La viga:** este DLL trae también la página «Viga», igual a la de su propia guía ([I-88-ov-guide.md](I-88-ov-guide.md)). Puedes validar las dos con este.

## 1. Preparación

1. Cierra AutoCAD del todo y ábrelo con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` y elige `D:\i88-l02-ov2\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once».
3. `RACKCAD`, y en «Nuevo» pulsa «Columna». También la abre la orden `RACKCOLUMNA`.

## 2. Casos

### CL-01. Una columna con sus tres vistas

1. En la pestaña «Columna» busca `12x65` y elige W12X65. Escribe `240` en el alto y pulsa Enter.
2. «Insertar vista…», deja las tres marcadas, «Insertar en el dibujo» y pica un punto.

**Debe verse:** la frontal con el centro de la columna, abajo de su placa base, en ese punto; la lateral a su derecha y la planta debajo. La página dice «Del dibujo» y la columna
se llama «Columna 1». Sale en la lista de racks de la ventana al pulsar «Volver a leer la lista», como cualquier rack nuevo.

### CL-02. La placa base y sus anclas

1. En «Placa base» cambia el ancla a 1 1/4". El barreno recomendado cambia solo a 2 1/8".
2. Pon la orilla a los lados en `1`. Lee el aviso y mira en rojo las anclas que nombra. Regrésala a `2 1/2`.
3. En «Filas a lo ancho» y «Filas a lo fondo» escribe `3`. Quita y pon «Solo en la orilla, ninguna adentro».
4. En «De lado a lado» elige «Corrida a la derecha» con `2`, y después «Centrada en la columna».
5. Marca «Barreno para el grout». Quita «Grout debajo de la placa» y ponlo otra vez.
6. Quita «Dibujar las anclas» y pulsa «Actualizar». Mira la planta en AutoCAD. Vuelve a marcar «Dibujar las anclas» y pulsa «Actualizar» otra vez.

**Debe verse:** la placa desde arriba, la base de frente y en 3D cambian con cada cosa, y sus cotas dicen lo que escribiste. El barreno del grout se va y regresa con el grout.
Sin las anclas quedan los barrenos, redondos y en línea continua, en la página y en AutoCAD.

### CL-03. Varios cartabones distintos

1. Deja otra vez dos filas de anclas de cada lado y quita el barreno del grout.
2. En «Cartabones», «Agregar cartabones»: salen en los dos patines. Ponles `10` de alto.
3. «Agregar cartabones» otra vez: salen en el alma. Ponles espesor de 3/8" y `2` en cada cara.
4. «Agregar cartabones» una tercera vez: salen en las puntas de los patines.

**Debe verse:** los tres grupos en la lista, cada uno con sus medidas, y todos en la planta y en 3D.

### CL-04. La punta

1. En «Punta» elige «Tapa». En «Viga», abajo, elige W16X31 y cambia hacia dónde corre.
2. Cambia la separación de los barrenos hasta que un aviso diga que quedan bajo el alma o fuera del patín de la viga de encima.

**Debe verse:** la viga de encima punteada, y los barrenos del aviso en rojo con su número.

### CL-05. Una viga con ángulo de asiento, y otra con placa de cortante

1. En «Vigas que recibe», «Agregar una viga»: llega un W12X26 al patín derecho, sobre un ángulo de asiento. Ponla a `120`.
2. Marca «Cartabón debajo» y cambia el ángulo.
3. «Agregar una viga» otra vez. Elige W16X31, que llegue a «Alma, al frente», a `150`, y en «La columna lleva» elige «Placa de cortante». Cambia las filas a `4`.
4. Cambia «La columna lleva» a «Ménsula» y regresa a «Placa de cortante».

**Debe verse:** la viga punteada, para ver dónde llega, y lo que lleva la columna acotado de lado, desde donde llega la viga y en 3D. Al regresar, la placa conserva sus 4 filas.

### CL-06. Una viga tuya, con su placa

1. En la página «Viga» deja una viga con placa de extremo a la izquierda y guárdala como plantilla con el nombre `Trabe A`.
2. Regresa a «Columna» y agrega otra viga: en «Viga» elige `Trabe A`, que llegue al «Patín izquierdo», a `228`.
3. En «Atiesadores», «Agregar atiesadores»: salen frente a esa viga.
4. Cambia la altura de la viga a `210` y regresa a «Atiesadores».

**Debe verse:** la columna toma los barrenos de la placa de la viga, sin escribirlos. Los atiesadores siguen a la viga.

### CL-07. Troqueles, actualizar y un solo «U»

1. En «Troqueles» agrega un grupo en el alma, `2` a lo alto, a `40`, y repítelo `3` veces cada `36`.
2. «Actualizar». Después escribe `U` en AutoCAD, y `REDO`.

**Debe verse:** «Actualizar» redibuja las tres vistas en su lugar. Las vigas no se dibujan: solo sus barrenos y lo que las recibe. Un solo `U` regresa las tres vistas y `REDO` las pone
otra vez.

### CL-08. El BOM

1. Vuelve a abrir «Columna 1» con `RACKEDITAR`, picándola en el dibujo.
2. Mira la pestaña «BOM», y después el BOM del dibujo en la sección «BOM y lista de racks».

**Debe verse:** el perfil con su largo de corte, la placa base con sus barrenos y para qué ancla, cada grupo de cartabones, la tapa, el asiento con su ángulo de arriba, la placa de
cortante y los atiesadores, con su cantidad. Sin peso, sin anclas, sin tornillos y sin las vigas.

### CL-09. Plantilla de columna

1. Con «Columna 1» abierta: «Guardar como plantilla…», escribe `Poste A` y guarda.
2. «Columna nueva». En «Plantilla» elige `Poste A`, escribe otro alto e inserta su frontal.
3. En esa columna cambia la tapa y pulsa «Actualizar plantilla y su otra columna». Después `U` en AutoCAD.

**Debe verse:** la nueva sale igual que «Columna 1», con su propio alto. Al actualizar la plantilla cambian las dos; un solo `U` regresa las dos.

### CL-10. La viga cambió después

1. En la página «Viga» abre `Trabe A`, cambia el gramil de los barrenos de su placa y actualiza la plantilla.
2. Abre «Columna 1» y ve a «Vigas que recibe», a la viga `Trabe A`.

**Debe verse:** la columna dice que la plantilla cambió y sigue con la de antes. «Traer la de ahora» cambia sus barrenos; el dibujo cambia hasta que pulses «Actualizar».

### CL-11. Otros perfiles, copiar y biblioteca

1. «Columna nueva» con un HSS8X8X3/8. Recibe a `Trabe A`: lee el aviso de que no hay por dónde apretar la tuerca. Mira qué dice «Atiesadores».
2. «Columna nueva» con un canal; prueba sus cuatro posiciones y mira la planta.
3. Abre «Columna 1», «Copiar como nueva» e insértala. «Guardar en biblioteca…», y ábrela después desde la biblioteca.

**Debe verse:** el HSS no lleva atiesadores y lo dice. La copia toma el siguiente nombre y la del dibujo no cambia.

### CL-12. Un dibujo tuyo anterior

1. En una **copia** de un dibujo con racks y plantillas, inserta una columna y guarda una plantilla de columna.
2. Revisa «Plantillas de dibujo» y el BOM total.

**Debe verse:** tus plantillas y racks de antes siguen igual; la columna se suma, y su plantilla sale en la lista «Columnas».

## 3. Lo que este lote no hace, a propósito

- El marco rígido: está en boceto y no se programa hasta que lo digas.
- Silla para anclas, llave de cortante, refuerzos del alma y del patín, empalme de tramos, cartelas para contraventeo y clips para largueros de muro.
- Peso, anclas y tornillos en el BOM, y cálculo estructural.
- `RACKRENOMBRAR`, `RACKLAYOUT` y `RACKPROYECTAR` no toman una columna todavía, y lo dicen.

## 4. Tu respuesta

Di qué casos pasaron y cuáles no. Si todo está bien y quieres que entre a RackCad, di «integra»: la integración espera tu orden.
