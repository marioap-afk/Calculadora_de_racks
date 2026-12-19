# I-79 Lote 8: guía de la Owner Validation

- **Candidato:** `6e63cad29f52fb6a8c06d0a2f553555b25bbf67c` (rama `feature/i79-l08-la-torre-como-los-demas-editores`).
- **Qué se prueba:** los cinco puntos que encontraste al usar el DLL del Lote 7, y la torre de picking completa, que sigue pendiente de tu
  validación. Son doce casos: del 1 al 8, lo nuevo; del 9 al 12, lo que ya estaba.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión, con un solo DLL y en un dibujo nuevo (salvo OV-12, en una copia de un dibujo tuyo).
- **Orden:** haz los casos en este orden: cada uno usa la torre del anterior.
- **Recorrido antes:** insertar, agregar vistas, reabrir y actualizar se probó con este mismo DLL en AutoCAD sin ventana, con la biblioteca de
  bloques de verdad; los casos de la página se recorrieron con su modelo. La página nueva no se ha usado todavía dentro de AutoCAD.
- **Si algo falla:** anota el caso y el texto exacto, y sigue con el siguiente.
- **Reemplaza la guía del Lote 7.** Una torre que hayas insertado con el DLL del Lote 7 abre con este, con los mismos datos. Al cambiarla y
  actualizarla, sus postes de arriba de los túneles bajan hasta su larguero.
- **Todavía no está:** dibujar las vigas de los túneles (se aparta su lugar), los elementos de seguridad, los accesos y la cotización de la torre.

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-l08-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once». Su SHA-256 es
   `395AD3B27691D8931EF64072A756488B312B0DB55DF2BCFDFDBB94105FB4A2A8`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`. En la ventana, «Nuevo» › tarjeta «Torre de picking».

## 2. Lo nuevo

### OV-01. La página, sus botones y sus unidades
1. Mira la página tal como abre, sin bajar.

Debe verse:
- arriba, lo mismo que en los demás editores: el nombre, «Nueva, sin insertar» y los botones «Actualizar» (apagado, con su razón al pasar el
  ratón) e «Insertar en el dibujo…»; los de una torre abierta, «Copiar como nueva» y «Cerrar el editor», todavía no hacen nada;
- en cada caja de medida, «in» y, al lado, cuánto es en metros: por ejemplo, «Ancho del túnel», 292 in, 7.42 m;
- «Altura de las cabeceras» vacía, con 324 en gris y «La calculan los niveles».

Está mal si: algún botón de insertar sigue abajo, o una medida no dice su unidad.

### OV-02. La altura sigue a los niveles
1. En «Niveles», «Agregar nivel».
2. Quita ese nivel con su «Quitar». En el «Nivel 3» escribe 310 y `Tab`. Regresa a 269.
3. En «Altura de las cabeceras» escribe 400 y `Tab`. Agrega un nivel. Después borra la altura y `Tab`.
4. «Descartar».

Debe verse:
- en el 1, el nivel 4 entra a 349" y la altura pasa sola de 324" a **408"**; el corte crece;
- en el 2, con 310, la altura pasa a 360"; con 269, regresa a 324";
- en el 3, los 400" se quedan fijos, y la nota dice cuánto piden los niveles (324", y con el nivel nuevo 408"); al borrarla queda en 408";
- en el 4, la página vuelve a la torre de ejemplo y lo dice.

Está mal si: la altura no cambia al mover los niveles, o cambia una que escribiste a mano.

### OV-03. Los postes de arriba de un túnel llegan a su larguero
1. Elige la celda del frente 9, nivel 1 (ese frente lleva túnel transversal en el lado B) y mira el corte en el lado B.
2. En el «Nivel 1» escribe 95 y `Tab`. Regresa a 109.

Debe verse:
- en el 1, los postes del lado B empiezan en 104.6" y los largueros del nivel 1 caen **dentro** del poste, no debajo de él;
- en el 2, dos avisos, uno por cada tipo de túnel: los postes bajan para sostener los largueros del nivel 1, cuánto queda libre y a cuánto
  subir el nivel. El corte los enseña más abajo.

Está mal si: un larguero queda en el aire, debajo de un poste.

### OV-04. Insertar, y la torre se queda abierta
1. «Insertar en el dibujo…». En el panel deja solo «Cortes» y pulsa «Insertar». Da un punto.

Debe verse: cinco cortes en fila; la página se queda con la torre, que ya se llama «Torre 1», y arriba dice que se está editando; «Actualizar»
está apagado porque no hay cambios.

Está mal si: la página vuelve al ejemplo, o pide algo más que el punto.

### OV-05. «Actualizar» e «Insertar vista…»
1. «Agregar nivel». Arriba debe decir «Modificado». Pulsa «Actualizar».
2. Cambia «Fondo de cabecera» a 44 y `Tab`. Pulsa «Insertar vista…»: deja marcadas todas las vistas y «Solo las que faltan en el dibujo», y pulsa
   «Insertar». Da un punto.
3. `U` una vez. Luego `REDO`.

Debe verse:
- en el 1, sin pedir ningún punto, los cinco cortes quedan con el nivel nuevo, en su lugar;
- en el 2, entran las nueve vistas que faltaban (las dos frontales, la planta del piso y las de los cuatro niveles, y las dos tablas), y los cinco
  cortes toman también el fondo de 44";
- en el 3, un solo `U` quita las vistas nuevas y regresa los cortes a como estaban.

Está mal si: un corte se inserta otra vez, los cortes quedan con otro fondo que las plantas, o en la lista aparece una segunda torre.

### OV-06. «Copiar como nueva» y «Cerrar el editor»
1. «Copiar como nueva». Mira el nombre.
2. «Descartar». En la lista, «Torre 1» › «Editar aquí». Cambia el «Ancho del túnel» a 300 y `Tab`. «Cerrar el editor».

Debe verse:
- en el 1, la misma torre, sin nombre y como nueva; la del dibujo no cambia;
- en el 2, la pregunta de si descartas los cambios. Con «Cancelar» sigue abierta; con «Descartar y cerrar», se cierra y el dibujo no cambia.

Está mal si: se pierden los cambios sin preguntar.

### OV-07. Variables
1. En «Variables», crea dos variables de medida: `FONDO`, con 40, y `TUNEL`, con 292.
2. Abre «Torre 1» con «Editar aquí». En «Fondo de cabecera» escribe `=FONDO` y `Tab`; en «Ancho del túnel», `=TUNEL+8` y `Tab`. «Actualizar».
3. En «Variables», cambia `FONDO` a 48 y escríbelo.
4. Regresa a la torre (si te ofrece «Volver a abrir», púlsalo) y, en «Fondo de cabecera», pulsa «Desvincular».

Debe verse:
- en el 2, cada caja dice su variable o su fórmula y su valor; el fondo queda en 40 y el túnel en 300;
- en el 3, la torre del dibujo cambia sola, con todas sus vistas, junto con los demás racks que usen la variable. Una cabecera con su propio fondo
  en «Avanzado» lo conserva;
- en el 4, la caja se queda con 48, ya sin variable.

Está mal si: una caja no acepta «=», o la torre del dibujo no sigue a la variable.

### OV-08. Plantilla de cabecera
1. En el editor de una cabecera o de un rack, guarda una plantilla de cabecera **del mismo tipo que la torre** (estructural) en el dibujo, como
   siempre.
2. Abre «Torre 1». En «Plantilla de cabecera», elige la plantilla. «Actualizar».
3. Elige «Calculadas» y «Actualizar».

Debe verse:
- en el 2, todas las cabeceras toman la celosía de la plantilla, también las de arriba de los túneles, a su altura. Si la plantilla tiene altura
  fija, la altura de la torre es la suya y la caja lo dice;
- en el 3, regresan las cabeceras calculadas y la altura que piden los niveles.

Si la plantilla es de otro tipo, es más baja que la cama más alta, o no cabe sobre el túnel, la página la rechaza y dice por qué.

Está mal si: la plantilla se acepta y el dibujo no cambia, o se rechaza sin razón.

## 3. Lo que ya estaba

### OV-09. La torre completa
1. «Nuevo» › «Torre de picking» (la página empieza una torre nueva). «Insertar en el dibujo…» con todas las vistas.

Debe verse, en menos de 20 segundos, trece vistas en fila: cinco cortes (frentes 1, 2, 7, 9 y 10), la frontal de cada lado, la planta del piso y la
de cada nivel, la tabla de posiciones (1,918) y la de piezas; con los bloques de siempre: postes, celosía, placas, separadores, largueros, camas y
tarimas.

### OV-10. La matriz, los túneles y «Avanzado»
1. Elige la celda del frente 2, nivel 1, y con `Ctrl` la del frente 3. En «Qué lleva» elige «Dinámico» y en «Tarimas de fondo» escribe 4.
2. En el primer túnel transversal, cambia «Lado B» por «Lado A».
3. En «Avanzado», escribe 48 en «Cabecera 1» y `Tab`. Bórralo y `Tab`.

Debe verse: en el 1, solo esas dos celdas dicen «D 4»; en el 2, los frentes 9 a 13 liberan el piso del lado A, y el del lado B vuelve a tener lo
que tenía; en el 3, «Cabecera 8» cambia igual, el corte la sigue, y al borrarla regresan los 40" calculados.

### OV-11. La torre formada y el BOM
1. «Descartar» y, en «Tipo», elige «Formada». Inserta la torre con todas sus vistas.
2. En la ventana, página «BOM», despliega la torre del OV-09.

Debe verse:
- la misma torre con postes y celosía formados;
- en el BOM: **186** cabeceras de 324" y 40" de fondo, **70** de 216.4" y 48" (arriba del túnel central) y **24** de 219.4" y 40" (arriba de los
  transversales); **35** postes sueltos de 216.4"; **808** separadores de 40" y **560** de 49"; y **160** camas.

**La misma pregunta de antes:** RackCad cuenta **un riel** por cama. Si una cama real lleva **dos**, anótalo.

### OV-12. Tus dibujos de siempre no cambian
1. Abre una **copia** de un dibujo tuyo con racks, variables y plantillas. Nunca el original.
2. Mira la lista y el «BOM». Edita un rack y actualízalo; cambia una variable que usen varios; actualiza los racks de una plantilla.

Debe verse lo mismo que con tu DLL de siempre. Está mal si un rack falta, cambia de cantidades o sale algún error. Cierra la copia sin guardar.

## 4. Al terminar

Cierra el dibujo nuevo sin guardar, o guárdalo con otro nombre si quieres conservar las torres. La Owner Validation y la integración en main son
tuyas: anota el resultado de cada caso.
