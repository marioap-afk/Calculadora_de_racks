# I-79 Lote 14: guía de la Owner Validation

- **Candidato:** `b859c225aba29d1f14319ca564dd018214f57eb9` (rama `feature/i79-l14-bom-por-partes`).
- **Qué se prueba:** el **BOM de la torre por partes** (Lote 14): Estructura, Push Back de N de fondo, Dinámico de N de fondo, Paso de gato y Seguridad, en
  la página «BOM» y en el Excel del dibujo; lo del Lote 13, que todavía no has validado: tus tres largueros de troquel redondo y el «Dinámico de lado a lado»;
  lo de los Lotes 11 y 12: la altura de cada cabecera en cada línea, los pisos de los pasillos sobre entrepaños y el larguero según el troquel del poste; y
  la torre de picking completa. Son veintiocho casos: del 1 al 8, los pisos, las alturas y el dinámico de lado a lado; del 9 al 13, las variables del Lote
  10; del 14 al 21, las pestañas y la seguridad; **del 22 al 24, el BOM por partes**; del 25 al 28, lo que ya estaba.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión, con un solo DLL y en un dibujo nuevo (salvo OV-28, en una copia de un dibujo tuyo).
- **Orden:** haz los casos en este orden: cada uno usa lo que dejó el anterior.
- **Antes:** el BOM por partes se leyó en AutoCAD sin ventana, con una copia de tu biblioteca, en un dibujo con dos torres: las cinco partes suman
  exactamente el total del dibujo, **23,796** piezas, y el Excel sale con sus cuatro hojas. Lo que dibujan las dos torres es, renglón por renglón, lo mismo
  que con el DLL del Lote 13, y el BOM completo de una torre nueva, el mismo: **13,787** piezas.
  **Nadie ha usado todavía los cuadros «Parte» en la ventana, dentro de AutoCAD.**
- **Si algo falla:** anota el caso y el texto exacto, y sigue con el siguiente.
- **Reemplaza la guía del Lote 13.** Este DLL dibuja lo mismo que el del Lote 13: solo cambia cómo se ve y se exporta el BOM. Una torre de los DLL de los
  Lotes 7 a 13 abre con este, con los mismos datos.
- **Todavía no está:** dividir también por partes un Push Back o un Dinámico suelto (en el total, cada uno es una parte: su sistema); el poste omega y el
  tubo de troquel redondo, que anexas tú con [su guía](../../guias/piezas-troquel-redondo.md); que `RACKRENOMBRAR` renombre una torre (OV-07); dibujar las
  vigas de los túneles (se aparta su lugar); que las camas sigan el troquel redondo en una torre formada (la página lo avisa); los accesos y la cotización de
  la torre.

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-l14-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once». Su SHA-256 es
   `E3DB76DAA7F070C69995928250CD97C158B83146782EB1EFA6E9153030FDECFF`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`.
4. En la página «Variables», crea estas seis y pulsa «Actualizar»:

| Botón | Nombre | Valor |
|---|---|---|
| «Nueva variable» | `ALTO` | `372` |
| «Nueva variable» | `FONDO` | `1.1[m]` |
| «Nueva variable» | `N` | `30` |
| «Nueva variable» | `LARGO` | `24` |
| «Nueva variable Sí/No» | `LLEVA` | No |
| «Nueva variable de lista» › «Lado» | `LADO` | Izquierda o salida |

## 2. Los pisos, las alturas y el dinámico de lado a lado (Lotes 11 a 13)

### OV-01. La altura de cada cabecera en cada línea
1. «Nuevo» › «Torre de picking». En «Avanzado», baja hasta «Altura por cabecera y línea» y pulsa «Elegir las de los pasillos». En «Altura desde el piso»,
   escribe 372 y `Tab`.
2. Elige la celda de la «Cabecera 1» en la línea P3 y escribe 250 y `Tab`. Después borra la casilla y `Tab`.
3. Elige la «Cabecera 2» de la última línea, P35, y escribe 400 y `Tab`. Después borra la casilla y `Tab`.

Debe verse:
- una columna por línea de postes, de P1 a P35, y un renglón por cabecera, de la 1 a la 8; las líneas de los pasillos dicen «pasillo»;
- en el 1, las columnas P7, P8, P21 y P22 pasan a 372, en azul, y el corte de abajo crece; en «Rack», «Calculado» dice **32** cabeceras con altura propia, y la
  vista frontal tiene dos cotas de altura, 324 y 372;
- en el 2, con 250, un error arriba: «Frentes 2 y 3, nivel 3, su cama sube hasta 294.23" y una de sus cabeceras llega a 250"…». Al borrarla, vuelve a 324 y
  el error se va;
- en el 3, el corte de abajo es el del frente 34 y enseña esa cabecera a 400, aunque esté en la última línea.

Está mal si: cambia una cabecera que no elegiste, o el corte de los demás frentes crece.

### OV-02. Los pisos de los pasillos, sobre entrepaños
1. En «Matriz», elige el frente 7. En «Rack», mira «Pisos en los pasillos» y arriba de las pestañas.
2. «Insertar en el dibujo…» con todas las vistas. Acércate al corte de los frentes 7 y 21, a una frontal y a la planta del nivel 1.
3. En la página «BOM», despliega la torre.

Debe verse:
- en la matriz, las celdas del pasillo dicen «piso»; en el corte, un piso por nivel que cruza la torre de cara a cara, con un larguero en cada poste, y un barandal
  de tres travesaños en las dos orillas;
- en «Rack», «Pisos en los pasillos», la casilla **«Entrepaños por frente»**, con 3; «Calculado» dice «Piso de los pasillos», **133.9 m²**; y la ayuda de
  «Larguero de en medio» termina en «Ahora: «Larguero escalón con ángulo troquel redondo».», que es el tuyo;
- arriba de las pestañas, **ningún aviso** del piso. En el Lote 12 decía que entre los postes 2-3, 4-5… no iban entrepaños: con tu larguero ya van;
- en el dibujo, **quince** vistas. En el corte, los postes de en medio llevan tu **escalón con ángulo de troquel redondo**, con el ángulo hacia el claro entre
  dos cabeceras, y las orillas, el escalón. Los entrepaños son el bloque del mezzanine, «Entrepaño de lámina calibre 14», de larguero a larguero y colgados
  de sus apoyos: en el corte, uno en **cada** claro; en la frontal, tres por piso, vistos de punta; en la planta del nivel, tres por claro, y a los dos lados
  de un larguero con ángulo se reparten corridos, para no encimarse. La cubierta es una línea encima de ellos, en la capa `RACKCAD_TORRE_PISO`;
- en el BOM: **12** escalones y **90** escalones con ángulo de troquel redondo, de peralte 4, y **36** escalones de peralte 3, los del barandal; **288**
  entrepaños de lámina calibre 14: **108** de 36.89", **72** de 40.11", **54** de 49.11", **36** de 44.89" y **18** de 47.5"; y la cubierta de cada piso,
  **45** m².

**Dinos si el ángulo va de ese lado, y si los entrepaños se reparten así**, como en tus planos.

Está mal si: un larguero o un entrepaño queda separado de su apoyo o volteado, un entrepaño atraviesa un poste, o el piso tapa una cama.

### OV-03. Quitar y cambiar un piso
1. En «Matriz», elige la celda del frente 7, nivel 3, y desmarca «Piso en el pasillo».
2. En «Rack», en «Piso del nivel 2», escribe 195 y `Tab`. En «Travesaños del barandal», 2 y `Tab`. En «Cubierta», elige «Resindek».
3. «Actualizar». Mira la página «BOM».

Debe verse: en el 1, esa celda ya no dice «piso», y el frente 21 la conserva; en el 2, el corte sube el piso del nivel 2 al troquel más cercano, con sus
entrepaños, y quedan dos travesaños; la lista de cubiertas es la del mezzanine; en el 3, todas las vistas cambian en su lugar y aparece el corte nuevo que hace
falta, o la página dice cuál insertar. En el BOM: **10** escalones y **75** escalones con ángulo de peralte 4, y **20** de peralte 3; **240** entrepaños: 90 de
36.89", 60 de 40.11", 45 de 49.11", 30 de 44.89" y 15 de 47.5"; y la cubierta Resindek, **45**, **45** y **22** m².

Está mal si: al quitar un piso cambian las camas, quedan entrepaños donde ya no hay piso, o «Actualizar» pide un punto.

### OV-04. El poste decide el larguero
1. «Nuevo» › «Torre de picking». En «Rack», en «Poste», mira la lista y lo que dice debajo.
2. En «Larguero de las orillas», elige el de troquel redondo a mano. Después, en «Tipo de cabecera», «Formada».
3. Insértala y mira el corte de los frentes 7 y 21, y la planta del nivel 1.

Debe verse:
- en el 1, los dos canales CPS, y debajo, «De troquel redondo.»; las listas de larguero del piso ofrecen solo los de troquel redondo: el escalón y tus tres;
- en el 2, el poste pasa al omega, «De troquel gota de agua.»; las listas ofrecen los de 3 remaches, y un aviso dice que el larguero elegido volvió a
  «Automático»;
- en el 3, los postes de en medio llevan el **escalón con ángulo** de 3 remaches, con el ángulo hacia el claro entre cabeceras, y las orillas, el escalón.
  Como en el caso 2, hay entrepaños en todos los claros. En el BOM, **90** largueros con ángulo y **12** escalones de peralte 4, y **288** entrepaños: 108 de
  37.06", 72 de 39.94", 54 de 48.94", 36 de 45.06" y 18 de 47.5".

### OV-05. Entrepaños por frente
1. En la torre del caso 4, en «Rack», en «Entrepaños por frente», escribe 8 y `Tab`.
2. Escribe 0 y `Tab`.
3. Pulsa «Descartar».

Debe verse:
- en el 1, tres avisos arriba de las pestañas, uno por nivel: «Frentes 7 y 21, nivel 1: los entrepaños de los dos lados de un larguero con ángulo se enciman.
  Pon menos por frente.»; el corte de la página los sigue dibujando;
- en el 2, los avisos se van y el corte de la página queda sin entrepaños; la cubierta y los largueros siguen;
- en el 3, la torre vuelve a sus tres entrepaños por frente.

Está mal si: un número cambia algo más que los entrepaños, o los avisos no se van.

### OV-06. Con variables
1. Abre la torre del caso 2. En «Avanzado», «Elegir las de los pasillos» y, en «Altura desde el piso», escribe `=ALTO` y Enter. «Actualizar».
2. En «Variables», cambia `ALTO` a 360. «Actualizar».

Debe verse: en el 2, las cabeceras de los pasillos bajan a 360 en todas las vistas del dibujo, sin abrir la torre.

Está mal si: hay que abrir la torre para que cambie, o las demás cabeceras cambian.

### OV-07. RACKRENOMBRAR no renombra una torre
1. Escribe `RACKRENOMBRAR` y elige una vista de la torre del caso 2.

Debe verse: la orden no cambia nada y dice: «Esta orden todavía no renombra una torre de picking: cámbiale el nombre en su página «Torre de picking» y pulsa
«Actualizar».»

Está mal si: renombra solo algunas vistas, o la torre ya no abre.

### OV-08. El dinámico de lado a lado
1. «Nuevo» › «Torre de picking». En «Matriz», mira la leyenda de arriba de la matriz y elige la celda del frente 1, nivel 3. Mira «Qué lleva» y la casilla de
   su sentido.
2. En «Qué lleva», abre la lista.
3. Elige el frente 5 entero y, en «Qué lleva», «Dinámico de lado a lado».
4. Pulsa «Descartar». En «Rack», mira «Posiciones».

Debe verse:
- en el 1, la leyenda dice «→, Dinámico de lado a lado»; la celda dice «→ 18»; «Qué lleva» dice **«Dinámico de lado a lado»**, y la casilla de abajo,
  **«Sentido de lado a lado»**, con «A hacia B»;
- en el 2, la lista dice «Dinámico de lado a lado» donde antes decía «Cama corrida»;
- en el 3, una nota: «El dinámico de lado a lado va en los niveles de arriba: el piso quedó como estaba.»;
- en el 4, la última línea de «Posiciones» dice «Nivel 3, de A hacia B: Dinámico de lado a lado, 32 frentes × 18 = 576.». En la tabla de posiciones que
  insertas en OV-19, ese renglón dice «Dinámico de lado a lado».

Está mal si: en algún texto de la torre sigue diciendo «cama corrida», o una torre de antes abre con otra cosa en esas celdas. La «cama corrida» del Push Back
no cambia: esa sí lo es.

## 3. Las variables (Lote 10)

### OV-09. Números y unidades
1. «Nuevo» › «Torre de picking». En «Rack», en «Fondo de cabecera», escribe `=` y elige `FONDO`.
2. En «Separador», escribe `1[m]` y `Tab`.
3. En «Frentes», escribe `=N` y Enter.
4. En «Cabeceras del lado A», escribe `3[m]` y `Tab`. Después, `Esc`.

Debe verse:
- al escribir `=`, la lista ofrece `FONDO`, `N` y `LARGO` en las dos casillas, la medida y la cantidad;
- el fondo queda en 43.307 in, que son 1.1 m, y el separador, en 39.37 in;
- la torre pasa a 30 frentes;
- en el 4, la casilla dice «Este campo es una cantidad, sin unidad: escribe solo el número.» y la torre no cambia.

Está mal si: una casilla no ofrece una variable de número, o `1[m]` se queda en 1.

### OV-10. La seguridad toma variables
1. Pulsa «Descartar». En «Extremos y seguridad», pulsa el título «Botas». A la derecha, en «Lado general», elige «Variable…», escribe `=LADO` y Enter.
2. Pulsa el título «Defensa lado A». En «Con variable, en el poste», elige P2, y en el lado A escribe `=LARGO` y Enter.
3. Pulsa «Desviadores». En el mismo lugar, elige P3, y en `N2` escribe `=LLEVA` y Enter.
4. En «Matriz», elige la celda del frente 2, nivel 3. Debajo de «Guía de entrada», en su variable, escribe `=LLEVA` y Enter.
5. «Insertar en el dibujo…» con todas las vistas.

Debe verse:
- en la tabla, las botas solo en el lado A, la defensa del P2 en 24 in y el P3 sin desviador en `N2`; el «Lado general» dice «Lado A»;
- en la matriz, la celda del frente 2, nivel 3, sin la «G», y su casilla apagada;
- en el BOM de la torre: **33** botas, **1** defensa de 24", **262** desviadores y **62** guías de entrada.

Está mal si: un campo pide la variable y no cambia nada, o el dibujo y el BOM dicen cosas distintas.

### OV-11. Cambiar las variables cambia la torre del dibujo
1. En «Variables», cambia `LADO` a «Derecha, entrada o posterior», `LARGO` a `0` y `LLEVA` a Sí. «Actualizar».
2. Abre la torre desde la lista y mira «Extremos y seguridad».

Debe verse:
- la torre del dibujo cambia sola, en todas sus vistas, en unos segundos: las botas pasan al lado B, el P2 se queda sin defensa en el lado A, y vuelven el desviador y la
  guía que faltaban;
- en el BOM: **25** botas, ninguna defensa de 24", **264** desviadores y **64** guías de entrada;
- en la página, los campos siguen con su variable, y el «Lado general» dice «Lado B».

Está mal si: hay que abrir la torre y actualizarla para que cambie, o un campo pierde su variable.

### OV-12. Lo que da una variable no se cambia por otro lado
1. En la tabla, en el P2, enciende a mano la defensa del lado A.
2. Pulsa el título «Defensa lado A», elige P2 en «Con variable, en el poste» y, en el lado A, pulsa «Desvincular».
3. Pulsa «Actualizar».

Debe verse: en el 1, la página dice «Defensa en el lado A de P2: la gobierna la variable de proyecto «LARGO»…» y la casilla sigue apagada; en el 2, el
P2 vuelve a su defensa automática, de 36 in, y ya se puede apagar y encender a mano.

Está mal si: el cambio a mano borra la variable sin decirlo.

### OV-13. Una plantilla con su propio peralte
1. «Nuevo» › «Selectivo», con cabeceras formadas, como sale. En «Avanzado» › «Postes y cabeceras», en P1, «Hacer plantilla…» y llámala `CAB`. En
   «Plantillas de dibujo» › `CAB`, en la altura, marca «El que calcula cada poste». «Actualizar».
2. «Nuevo» › «Torre de picking». En «Rack», en «Tipo de cabecera», «Formada»; en «Plantilla de cabecera», `CAB`. «Insertar en el dibujo…».
3. En «Plantillas de dibujo» › `CAB`, marca «El de la plantilla». Pulsa «Modificar cabecera…», pon 4 en «Peralte del poste» y aplícalo a la plantilla.
   Pulsa «Actualizar…» y confirma.

Debe verse: todos los postes de la torre toman ese peralte, también los de las cabeceras que van sobre un túnel, y las líneas de postes se separan lo
mismo que crece el poste.

Está mal si: los postes de arriba de un túnel quedan con otro peralte que los del piso.

## 4. Las pestañas y la seguridad (Lote 9)

### OV-14. Las pestañas
1. «Nuevo» › «Torre de picking». Mira la página tal como abre y recorre sus seis pestañas.
2. En «Matriz», elige la celda del frente 2, nivel 1, y con `Mayús` la del frente 5, nivel 2.

Debe verse:
- arriba, siempre, el nombre, el estado y los botones; abajo, las pestañas **Rack, Matriz, Extremos y seguridad, Avanzado, Partidas del BOM** y
  **Propiedades**, en el mismo orden que en Push Back. La página abre en «Matriz»;
- en «Matriz», la matriz con su inspector al lado y el corte debajo; en «Rack», las medidas, los túneles, los niveles, lo calculado y las vistas; en
  «Avanzado», el fondo de cada cabecera y separador, con el corte;
- en el 2, quedan elegidas ocho celdas.

Está mal si: algo sigue mezclado en una sola página, o un error se ve en una pestaña y no en las otras.

### OV-15. La seguridad de una torre nueva
1. Mira el corte en «Matriz». Abre «Extremos y seguridad».

Debe verse:
- en el corte del frente 1, en verde, el protector lateral al pie de cada lado, los desviadores en la cara de los postes y la defensa en el piso;
- en la tabla «Seguridad por poste», el poste **P1** como extremo: «La reemplaza el protector lateral» en botas, protector en «Ambos lados» y
  defensas de 12 in; el **P2**, con botas en los dos lados y defensas de 36 in;
- abajo, lo que coloca cada familia: botas, **33** en el lado A y **25** en el B; protector lateral, **2** y **2**; desviadores, **140** y **124**;
  defensas, **35** y **27**; y **64** guías de entrada.

Está mal si: falta alguna de las cinco familias, o la tabla y el corte dicen cosas distintas.

### OV-16. Donde pasa un túnel transversal
1. En la tabla, baja hasta el poste **P10** (está entre los frentes 9 y 10, con un túnel transversal en el lado B).
2. En «Matriz», elige una celda del frente 10 y mira el corte.

Debe verse: en el P10, bota y defensa solo en el lado A, y «Sobre el túnel» en el B. En el corte, el lado B no tiene nada en el piso, y sus niveles sí
llevan desviador.

Está mal si: hay una bota o una defensa en el aire, o en medio del túnel.

### OV-17. Cambiar la seguridad
1. En el P5, en «Botas», elige solo el lado A. En el P6, apaga `N2` en «Desviadores». En el P7, escribe 24 en la defensa del lado A y `Tab`.
2. Pulsa el título «Desviadores». A la derecha, en «Variante y medidas», cambia la longitud a 24 y `Tab`.
3. En el P8, en «Protector lateral», elige «Ambos lados».

Debe verse: cada cambio en su fila y en la cuenta de abajo. En el 3, la página dice que el protector «va ahora por poste»; los de los dos extremos se
quedan, y en el P8 el protector reemplaza la bota.

Está mal si: cambia otra fila, o un cambio quita los protectores de los extremos.

### OV-18. La guía de entrada, por celda
1. En «Matriz», elige la celda del frente 1, nivel 3 (es un dinámico de lado a lado; lleva una «G»). Quita «Guía de entrada» en el inspector.
2. Elige la del frente 1, nivel 1 (Push Back).
3. En «Extremos y seguridad», «En todas las celdas».

Debe verse: en el 1, la celda pierde la «G»; en el 2, la casilla está apagada y dice quién la lleva; en el 3, todas las que pueden la vuelven a tener.

### OV-19. Insertarla, y su BOM
1. «Descartar», para empezar con la seguridad de una torre nueva. «Insertar en el dibujo…» con todas las vistas.
2. Acércate al corte de los frentes 1 y 34, a las frontales y a la planta del piso.
3. En la ventana, página «BOM», despliega la torre.

Debe verse:
- **catorce** vistas en fila: seis cortes (frentes 1, 2, 3, 7, 9 y 10), la frontal de cada lado, la planta del piso y la de cada nivel, la tabla de
  posiciones (1,918) y la de piezas;
- las piezas con los bloques de siempre: los protectores laterales a lo largo de cada lado en los dos extremos, las botas y las defensas al pie de los
  postes de los dos lados, los desviadores 6" debajo de cada larguero, y la guía de entrada en el nivel 3, en el lado A;
- en el BOM: **58** botas, **4** protectores laterales, **264** desviadores de 18", **58** defensas de 36" y **4** de 12", y **64** guías de entrada.

Está mal si: una pieza queda separada de su poste, volteada o donde no hay poste; o el BOM no coincide.

### OV-20. Una torre de antes no cambia
1. Solo si conservas un dibujo con una torre de los DLL de los Lotes 7 u 8 (las del 9 al 11 ya traen seguridad): ábrelo en una **copia** y pulsa «Editar aquí».
2. En «Extremos y seguridad», pulsa «Botas» y elige su variante. «Actualizar».

Debe verse: en el 1, la torre abre igual que estaba, sin seguridad y sin cambios que escribir; en el 2, entran las botas y nada más.

Está mal si: al abrirla, la página dice que hay cambios, o el dibujo se mueve.

### OV-21. «Partidas del BOM» y «Propiedades»
1. Abre la torre que insertaste en OV-19. En «Partidas del BOM», «Nueva partida»: elige «Personalizada», escribe «Ancla» y, en la cantidad, `=Rack.PlacasBase*2`.
2. En «Propiedades», agrega una propiedad, por ejemplo «Zona» con el valor «Norte». «Actualizar».
3. Mira la página «BOM». Escribe `RACKPROPIEDADES` y elige una vista de la torre.

Debe verse: la partida dice **1,190** y sale en el BOM de la torre; las propiedades quedan en la torre; y `RACKPROPIEDADES` la abre en su pestaña
«Propiedades».

Está mal si: una de las dos se pierde al actualizar o al insertar otra vista.

## 5. El BOM por partes (Lote 14)

### OV-22. El BOM de la torre, parte por parte
1. En la ventana, página «BOM», pestaña «Racks del dibujo», elige en la tabla la torre que insertaste en OV-19, con su partida «Ancla» de OV-21. Mira el
   cuadro **«Parte»**, arriba de sus componentes, y los títulos de la lista.
2. En «Parte», elige «Push Back de 9 de fondo».
3. Elige otro rack de la tabla, que no sea una torre, y luego otra vez la torre.

Debe verse:
- en el 1, «Parte» con siete opciones: «Todas las partes», «Estructura», «Push Back de 9 de fondo», «Dinámico de 18 de fondo», «Paso de gato»,
  «Seguridad» y «Otras partidas». La lista tiene un título encima del primer componente de cada parte:
  - «Estructura · 1,683 componentes, 10,674 piezas por copia» (las cabeceras, los postes sueltos y los separadores);
  - «Push Back de 9 de fondo · 1,408 componentes, 1,280 piezas por copia» (sus camas, con sus largueros y sus topes);
  - «Dinámico de 18 de fondo · 576 componentes, 544 piezas por copia» (el dinámico de lado a lado del nivel 3);
  - «Paso de gato · 561 componentes, 837 piezas por copia» (los largueros, los entrepaños y las cubiertas de los pisos);
  - «Seguridad · 452 componentes, 452 piezas por copia» (botas, protectores laterales, desviadores, defensas y guías de entrada);
  - «Otras partidas · 1,190 componentes, 1,190 piezas por copia» (el «Ancla»);
- en el 2, solo los cinco componentes del Push Back, con los números del 7 al 11, los mismos que en la lista completa, y arriba dice, tal cual:
  `«Push Back de 9 de fondo»: 1,408 componentes y 1,280 piezas por copia · 1 copia en el dibujo.`;
- en el 3, un rack que no es torre no tiene el cuadro «Parte»; al volver a la torre, sigue elegida «Push Back de 9 de fondo».

Está mal si: un componente aparece en dos partes que no le tocan, o al elegir una parte cambia de cantidad. Las cabeceras y los separadores son siempre
«Estructura»; los largueros de una cama van con su cama; las guías de entrada, en «Seguridad».

### OV-23. El total del dibujo, de una parte
1. Pestaña «BOM total». Mira el pie de la lista y anota el total de piezas.
2. En **«Parte»**, elige «Seguridad», luego «Push Back de 9 de fondo», y luego «Otras partidas». Mira la lista y el pie cada vez.
3. Vuelve a «Todo el dibujo».

Debe verse:
- en el 2, con «Seguridad», solo botas, protectores laterales, desviadores, defensas y guías de entrada; con «Push Back de 9 de fondo», las piezas del
  Push Back de todas las torres del dibujo que lo tienen, con «Sale de» diciendo de qué torre viene cada una; con «Otras partidas», el «Ancla», **1,190**.
  El pie dice «… piezas de «la parte» en …»;
- en el 3, el pie vuelve a decir lo del 1, sin cambiar ni una pieza: la suma de las partes es el total del dibujo.

Está mal si: en una parte sale una pieza de otra, o el total del dibujo cambia al volver.

**Dinos si estos nombres de las partes te sirven para presentarle el desglose al cliente**: «Paso de gato» se puede llamar «Pasillo», y cualquier otro
nombre se cambia fácil.

### OV-24. El Excel del dibujo, con la parte
1. En la página «BOM», «Exportar Excel», el de arriba, que es el del dibujo. Como el dibujo nuevo no está guardado, el archivo va a Documentos: ábrelo con
   «Abrir», en el aviso.
2. Mira las hojas, y en «Por rack», la última columna. En «Resumen», mira los filtros de la tabla dinámica.
3. En «Racks del dibujo», con la torre elegida, «Exportar Excel» de su BOM, y ábrelo.

Debe verse: **cuatro** hojas: «Por rack», «Total del dibujo», **«Por parte»** y «Resumen». En «Por rack», la última columna es **«Parte»**: en las filas de
las torres, su parte; en las de otro sistema, su sistema. En «Por parte», el total del dibujo parte por parte, con «Parte» en la primera columna. En
«Resumen», tres filtros: «Rack», **«Parte»** y «Nivel»; al filtrar por una parte, la tabla da lo mismo que «Por parte». En el 3, la hoja «Lista de
materiales» de siempre, con «Parte» en la última columna.

Está mal si: Excel avisa al abrir que el archivo tiene un problema, o una columna de antes cambió de lugar.

### OV-25. La altura, las unidades y los túneles
1. «Nuevo» › «Torre de picking». En «Rack», «Agregar nivel». Borra ese nivel.
2. En el «Nivel 1» escribe 95 y `Tab`. Regresa a 109.

Debe verse: cada caja de medida dice «in», con los metros al lado; con un nivel más, la altura pasa sola de 324" a **408"** y el corte crece; con el
nivel 1 a 95, dos avisos más arriba de las pestañas: los postes de los túneles bajan para sostener sus largueros.

### OV-26. «Actualizar», «Insertar vista…», «Copiar como nueva» y «Cerrar el editor»
1. Abre «Torre 1». Cambia «Fondo de cabecera» a 44 y `Tab`. «Actualizar». `U` una vez y `REDO`.
2. «Copiar como nueva», y después «Descartar». Abre otra vez «Torre 1», cambia el «Ancho del túnel» a 300 y `Tab`, y «Cerrar el editor».

Debe verse: en el 1, todas las vistas cambian en su lugar, sin pedir ningún punto, y un solo `U` las regresa; en el 2, la copia sale sin nombre y la del
dibujo no cambia, y al cerrar pregunta si descartas los cambios.

### OV-27. La matriz, «Avanzado» y la torre formada
1. «Nuevo» › «Torre de picking». En «Matriz», elige el frente 2, nivel 1, lado A. En «Qué lleva», «Dinámico», y 4 tarimas de fondo.
2. En «Avanzado», escribe 48 en «Cabecera 1» y `Tab`. Bórralo y `Tab`.
3. «Descartar» y, en «Rack», en «Tipo de cabecera», «Formada». Insértala.

Debe verse: en el 1, la celda dice «D 4» y lleva su «G»; en el 2, «Cabecera 8» cambia igual y el protector lateral crece con su lado; en el 3, la misma
torre con postes, celosía y placas formados, y la misma seguridad.

**La misma pregunta de antes:** RackCad cuenta **un riel** por cama. Si una cama real lleva **dos**, anótalo.

### OV-28. Tus dibujos de siempre no cambian
1. Abre una **copia** de un dibujo tuyo con racks, variables y plantillas. Nunca el original.
2. Mira la lista y el «BOM». Edita un Push Back o un Dinámico, cambia algo de su seguridad y actualízalo.
3. Exporta su Excel desde la página «BOM».

Debe verse lo mismo que con tu DLL de siempre: sin torres, la página no tiene el cuadro «Parte» y el Excel tiene sus tres hojas de siempre, sin «Por parte»
ni la columna «Parte». Está mal si un rack falta, cambia de cantidades o sale algún error. Cierra la copia sin guardar.

## 7. Al terminar

Cierra el dibujo nuevo sin guardar, o guárdalo con otro nombre si quieres conservar las torres. La Owner Validation y la integración en main son
tuyas: anota el resultado de cada caso.
