# I-79 Lote 7: guía de la Owner Validation

- **Candidato:** `8fd1c1601192bdf4b8d834effe019236dacf9afd` (rama `feature/i79-l07-la-torre-por-frente`).
- **Qué se prueba:** la torre de picking **frente por frente**, armada con las cabeceras, separadores, largueros y camas de RackCad; sus túneles; el
  **«Avanzado»**, con el fondo de cada cabecera y de cada separador; y guardarla, reabrirla y actualizarla. Son once casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión, con un solo DLL y en un dibujo nuevo (salvo OV-11, en una copia de un dibujo tuyo).
- **Orden:** haz los casos en este orden.
- **Recorrido antes:** insertar, reabrir, cambiar y actualizar se probó con este mismo DLL en AutoCAD sin ventana, con la biblioteca de bloques de
  verdad, y los casos 3 a 7 se recorrieron con el modelo de la página. Nadie ha usado todavía la página nueva dentro de AutoCAD.
- **Si algo falla:** anota el caso y el texto exacto, y sigue con el siguiente.
- **Este Lote reemplaza a los Lotes 1 a 6.** Sus guías ya no hacen falta: la página, el dibujo y el BOM son otros. Una torre insertada con un DLL
  de los Lotes 4 a 6 no se abre con este, y lo dice.
- **Todavía no está:** la viga del túnel (se aparta su lugar, pero no se dibuja ni se cuenta), los elementos de seguridad, los accesos y la
  cotización de la torre.

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-l07-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once». Su SHA-256 es
   `5D1F3D7C8CB56DBA139D8D717862DA942632194C497CC2B0E9A11253DE626854`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`. En la ventana, «Nuevo» › tarjeta «Torre de picking».

## 2. Casos

### OV-01. La página y su ejemplo
1. Mira la página tal como abre. Recórrela hasta abajo.

Debe verse:
- 34 frentes, cabeceras estructurales, 3 por lado, y un túnel de 292" de ancho y 86.6" de alto libre;
- dos túneles transversales en el lado B: frentes 9 a 13 y 23 a 27;
- la matriz con 34 columnas y cuatro renglones (Nivel 3, 2, 1 y Piso); los frentes 7 y 21 son pasillo;
- el corte, con sus cabeceras y su celosía, las camas inclinadas, las tarimas y las cotas: 40, 40, 40, 40, 40, 49, 48, 49, 49, 48, 49, 40, 40,
  40, 40, 40; el túnel, 292; y el fondo total, 692;
- abajo, «Total de la torre: 1,918 posiciones.»

Está mal si: falta una de esas partes, o las cotas no suman.

### OV-02. Insertar la torre
1. «Insertar en el dibujo…» y un punto. Cuenta los segundos.
2. `ZOOM` › `E`. Acércate al corte, a la vista frontal y a una planta.

Debe verse:
- una sola pregunta (el punto) y, en menos de 20 segundos, trece vistas en fila: cinco cortes (frentes 1, 2, 7, 9 y 10), la frontal de cada
  lado, la planta del piso y la de cada nivel, la tabla de posiciones y la de piezas de la estructura;
- los bloques de siempre: postes con sus perforaciones, celosía, placas, separadores, largueros con sus ménsulas, camas con rodillos, tarimas;
- en el corte del frente 9, el lado B levantado sobre el túnel transversal;
- un «U» quita la torre entera. (Vuelve a ponerla con `REDO`.)

Está mal si: aparece un rectángulo o una línea donde debería ir un bloque, falta una pieza, o algo queda fuera de su lugar.

### OV-03. «Avanzado»: el fondo de una cabecera y de un separador
1. En la página, abre «Avanzado: cabeceras y separadores, uno por uno». Deja marcada «Cambiar igual los dos lados».
2. En «Cabecera 1» escribe 48 y `Tab`. En «Separador 3» (apoya en la viga del túnel) escribe 60 y `Tab`.
3. Quita la marca de «Cambiar igual los dos lados», escribe 44 en «Separador 1» y `Tab`.
4. Borra lo que dice «Separador 1» y `Tab`.

Debe verse:
- en el 2, «Cabecera 8» también cambia a 48 y «Separador 6» a 60; junto a cada una, «calculado: 40"» o «calculado: 49"»; el corte cambia en
  ese momento; el túnel mide ahora 314 y el fondo total 730;
- en el 3, solo cambia «Separador 1»;
- en el 4, «Separador 1» vuelve a 40.

Está mal si: cambia otra pieza, el corte no sigue a la tabla, o una caja borrada se queda vacía.

### OV-04. Más cabeceras, y lo escrito se conserva
1. En «Cabeceras del lado A» escribe 4 y `Tab`. Mira «Avanzado».
2. Regresa a 3 y `Tab`. Pulsa «Restablecer fondos».

Debe verse: en el 1, el lado A gana un separador y una cabecera de 40", y los 48 y 60 que escribiste siguen en su pieza. En el 2, todo vuelve a los
fondos calculados y el fondo total a 692.

Está mal si: un fondo escrito pasa a otra pieza.

### OV-05. La matriz
1. Con «Lado A» elegido, pulsa la celda del frente 2, nivel 1. Con `Ctrl`, también la del frente 3. En «Qué lleva» elige «Dinámico» y en
   «Tarimas de fondo» escribe 4 y `Tab`.
2. Pulsa el nombre «Nivel 2» (elige todo el renglón) y marca «Ambos lados». En «Qué lleva» elige «Cama corrida» y, en «Tarimas de fondo», 18.
3. Pulsa el número «5» de arriba y en «Tipo de frente» elige «Pasillo».
4. Escribe 40 en «Tarimas de fondo» de una celda de Push Back y `Tab`. Luego regrésala a 9.

Debe verse:
- en el 1, las dos celdas dicen «D 4» y las demás no cambian;
- en el 2, todo el renglón dice «→ 18» (los pasillos quedan vacíos);
- en el 3, la columna 5 queda vacía y dice «pasillo»;
- en el 4, un texto en rojo dice que las tarimas no caben y cuánto hay; el corte se queda sin esa cama, lo dice en su título, e «Insertar» se
  apaga hasta que la corriges.

Está mal si: cambia una celda que no elegiste, o la cuenta de abajo no sigue a la matriz.

### OV-06. El túnel y los túneles transversales
1. «Volver al ejemplo». En «Ancho del túnel» escribe 140 y `Tab`. Mira el corte. Regresa a 292.
2. Quita la marca de «Lleva túnel central» y mira el corte. Vuelve a marcarla.
3. En el primer túnel transversal cambia «Lado B» por «Lado A». Elige «Lado A» y luego «Lado B» arriba de la matriz.

Debe verse:
- en el 1, con 140 arriba del túnel solo quedan dos separadores de 70 con un poste en medio. Las camas de 9 y de 18 tarimas ya no caben: el corte
  se queda sin ellas, su título dice «sin las tarimas que no caben», los textos en rojo dicen cuáles y por cuánto, e «Insertar» se apaga. Con 292
  vuelven las dos cabeceras de 48 y todas las camas;
- en el 2, los dos lados quedan unidos por un separador y no hay túnel, con los mismos avisos en rojo;
- en el 3, los frentes 9 a 13 liberan el piso del lado A, y el del lado B vuelve a tener lo que tenía.

Está mal si: el corte desaparece, o lo que estaba escrito en el piso se pierde al mover un túnel.

### OV-07. La altura de los niveles
1. «Volver al ejemplo». En el «Nivel 3» escribe 310 y `Tab`. Regresa a 260.
2. En el «Nivel 2» escribe 140 y `Tab`. Regresa a 180.

Debe verse:
- en el 1, en rojo: la cama del nivel 3 sube hasta 335.23" en la parte alta y las cabeceras llegan a 324"; «Insertar» se apaga;
- en el 2, un aviso (no un error): sobre el nivel 1 quedan 40" en la parte más justa y la tarima mide 48" de alto; «Insertar» sigue encendido.

Está mal si: con 310 se puede insertar.

### OV-08. Reabrir y actualizar
1. «Volver al ejemplo». En la lista de la ventana elige «Torre 1» › «Editar aquí».
2. En «Avanzado», escribe 48 en «Cabecera 1» y `Tab`. Quita el «Nivel 3» con su «Quitar».
3. «Actualizar en el dibujo». Luego `U`.

Debe verse:
- en el 1, la página con la banda «Editando la torre «Torre 1» del dibujo…» y la torre tal como la insertaste;
- en el 3, sin pedir ningún punto: «AutoCAD volvió a dibujar la torre «Torre 1» en su lugar: sus 12 vistas, y borró una vista de un nivel o un
  frente que ya no tiene. Un «U» lo deshace.»; todas las vistas quedan con la cabecera de 48" y sin nivel 3. El `U` las regresa todas.

Está mal si: una vista se mueve, queda como estaba, o aparece otra torre.

### OV-09. La torre formada
1. En la página, «Volver al ejemplo» (si la pide, primero «Dejar de editarla»). En «Tipo» elige «Formada» y borra el «Nombre».
2. «Insertar en el dibujo…» lejos de la primera.

Debe verse: la misma torre con los postes y la celosía de la cabecera formada, con el nombre «Torre 2».

Está mal si: queda alguna pieza de la estructural, o falta la celosía.

### OV-10. El BOM
1. En la ventana, página «BOM». Despliega «Torre 1» (como la dejó el `U` del OV-08).

Debe verse:
- cabeceras: **186** de 324" de alto y 40" de fondo, **70** de 216.4" y 48" (las de arriba del túnel) y **24** de 216.4" y 40" (las de arriba de los
  túneles transversales), cada una con sus piezas;
- **35** postes sueltos de 216.4" (el de en medio del túnel);
- separadores: **808** de 40" y **560** de 49";
- **160** camas: 128 de Push Back y 32 de Dinámico que cruzan la torre, con sus largueros y topes.

**Una pregunta para ti, la misma del Lote 6:** RackCad cuenta **un riel** por cama. Si una cama real lleva **dos**, anótalo: se corrige en la cama y
todos los sistemas lo heredan.

Está mal si: una cantidad no es esa, o aparece una pieza de la viga del túnel.

### OV-11. Tus dibujos de siempre no cambian
1. Abre una **copia** de un dibujo tuyo que tenga racks de RackCad. Nunca el original.
2. Mira la lista y la página «BOM». Edita un rack de los de siempre y actualízalo. Si la copia tiene plantillas, usa en una «Actualizar» los racks
   que la llevan.

Debe verse lo mismo que con tu DLL de siempre: los mismos racks, grupos y cantidades, y cada rack actualizado, en su lugar.

Está mal si: un rack falta, cambia de cantidades, o sale algún error. Cierra la copia sin guardar.

## 3. Al terminar

Cierra el dibujo nuevo sin guardar, o guárdalo con otro nombre si quieres conservar las torres. La Owner Validation y la integración en main son
tuyas: anota el resultado de cada caso.
