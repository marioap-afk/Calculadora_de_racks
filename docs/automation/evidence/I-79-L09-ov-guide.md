# I-79 Lote 9: guía de la Owner Validation

- **Candidato:** `2a18730b343fbbe0a338d116dd73d5ab43d044cd` (rama `feature/i79-l09-seguridad-y-pestanas-de-la-torre`).
- **Qué se prueba:** lo que pediste al recibir el DLL del Lote 8 (las pestañas y los elementos de seguridad), y la torre de picking completa, que
  sigue pendiente de tu validación. Son trece casos: del 1 al 8, lo nuevo; del 9 al 13, lo que ya estaba.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión, con un solo DLL y en un dibujo nuevo (salvo OV-13, en una copia de un dibujo tuyo).
- **Orden:** haz los casos en este orden: cada uno usa la torre del anterior.
- **Recorrido antes:** los casos 1 a 6, 8, 9 y 12 se recorrieron paso por paso con el modelo de la página, y lo que dibujan los casos 3, 4, 6, 7, 8 y 12, en
  AutoCAD sin ventana. **Nadie ha usado todavía esta página dentro de AutoCAD.**
- **Si algo falla:** anota el caso y el texto exacto, y sigue con el siguiente.
- **Reemplaza la guía del Lote 8.** Una torre que hayas insertado con los DLL de los Lotes 7 u 8 abre con este, con los mismos datos y sin
  seguridad (OV-07).
- **Todavía no está:** dibujar las vigas de los túneles (se aparta su lugar), los accesos, la cotización de la torre y las variables en los campos de
  seguridad.

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-l09-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once». Su SHA-256 es
   `345875BB65E737BE8D3DF014BE4AFE235A79AF394235E3BCD16673BA7A7688C9`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`. En la ventana, «Nuevo» › tarjeta «Torre de picking».

## 2. Lo nuevo

### OV-01. Las pestañas
1. Mira la página tal como abre y recorre sus seis pestañas.
2. En «Matriz», elige la celda del frente 2, nivel 1, y con `Mayús` la del frente 5, nivel 2.

Debe verse:
- arriba, siempre, el nombre, el estado y los botones; abajo, las pestañas **Rack, Matriz, Extremos y seguridad, Avanzado, Partidas del BOM** y
  **Propiedades**, en el mismo orden que en Push Back. La página abre en «Matriz»;
- en «Matriz», la matriz con su inspector al lado y el corte debajo; en «Rack», las medidas, los túneles, los niveles, lo calculado y las vistas; en
  «Avanzado», el fondo de cada cabecera y separador, con el corte;
- en el 2, quedan elegidas ocho celdas.

Está mal si: algo sigue mezclado en una sola página, o un error se ve en una pestaña y no en las otras.

### OV-02. La seguridad de una torre nueva
1. Mira el corte en «Matriz». Abre «Extremos y seguridad».

Debe verse:
- en el corte del frente 1, en verde, el protector lateral al pie de cada lado, los desviadores en la cara de los postes y la defensa en el piso;
- en la tabla «Seguridad por poste», el poste **P1** como extremo: «La reemplaza el protector lateral» en botas, protector en «Ambos lados» y
  defensas de 12 in; el **P2**, con botas en los dos lados y defensas de 36 in;
- abajo, lo que coloca cada familia: botas, **33** en el lado A y **25** en el B; protector lateral, **2** y **2**; desviadores, **140** y **124**;
  defensas, **35** y **27**; y **64** guías de entrada.

Está mal si: falta alguna de las cinco familias, o la tabla y el corte dicen cosas distintas.

### OV-03. Donde pasa un túnel transversal
1. En la tabla, baja hasta el poste **P10** (está entre los frentes 9 y 10, con un túnel transversal en el lado B).
2. En «Matriz», elige una celda del frente 10 y mira el corte.

Debe verse: en el P10, bota y defensa solo en el lado A, y «Sobre el túnel» en el B. En el corte, el lado B no tiene nada en el piso, y sus niveles sí
llevan desviador.

Está mal si: hay una bota o una defensa en el aire, o en medio del túnel.

### OV-04. Cambiar la seguridad
1. En el P5, en «Botas», elige solo el lado A. En el P6, apaga `N2` en «Desviadores». En el P7, escribe 24 en la defensa del lado A y `Tab`.
2. Pulsa el título «Desviadores». A la derecha, en «Variante y medidas», cambia la longitud a 24 y `Tab`.
3. En el P8, en «Protector lateral», elige «Ambos lados».

Debe verse: cada cambio en su fila y en la cuenta de abajo. En el 3, la página dice que el protector «va ahora por poste»; los de los dos extremos se
quedan, y en el P8 el protector reemplaza la bota.

Está mal si: cambia otra fila, o un cambio quita los protectores de los extremos.

### OV-05. La guía de entrada, por celda
1. En «Matriz», elige la celda del frente 1, nivel 3 (es una cama que cruza la torre; lleva una «G»). Quita «Guía de entrada» en el inspector.
2. Elige la del frente 1, nivel 1 (Push Back).
3. En «Extremos y seguridad», «En todas las celdas».

Debe verse: en el 1, la celda pierde la «G»; en el 2, la casilla está apagada y dice quién la lleva; en el 3, todas las que pueden la vuelven a tener.

### OV-06. Insertarla, y su BOM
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

### OV-07. Una torre de antes no cambia
1. Solo si conservas un dibujo con una torre de los DLL de los Lotes 7 u 8: ábrelo en una **copia** y pulsa «Editar aquí».
2. En «Extremos y seguridad», pulsa «Botas» y elige su variante. «Actualizar».

Debe verse: en el 1, la torre abre igual que estaba, sin seguridad y sin cambios que escribir; en el 2, entran las botas y nada más.

Está mal si: al abrirla, la página dice que hay cambios, o el dibujo se mueve.

### OV-08. «Partidas del BOM» y «Propiedades»
1. Abre «Torre 1». En «Partidas del BOM», «Nueva partida»: elige «Personalizada», escribe «Ancla» y, en la cantidad, `=Rack.PlacasBase*2`.
2. En «Propiedades», agrega una propiedad, por ejemplo «Zona» con el valor «Norte». «Actualizar».
3. Mira la página «BOM». Escribe `RACKPROPIEDADES` y elige una vista de la torre.

Debe verse: la partida dice **1,190** y sale en el BOM de la torre; las propiedades quedan en la torre; y `RACKPROPIEDADES` la abre en su pestaña
«Propiedades».

Está mal si: una de las dos se pierde al actualizar o al insertar otra vista.

## 3. Lo que ya estaba

### OV-09. La altura, las unidades y los túneles
1. «Nuevo» › «Torre de picking». En «Rack», «Agregar nivel». Borra ese nivel.
2. En el «Nivel 1» escribe 95 y `Tab`. Regresa a 109.

Debe verse: cada caja de medida dice «in», con los metros al lado; con un nivel más, la altura pasa sola de 324" a **408"** y el corte crece; con el
nivel 1 a 95, dos avisos arriba de las pestañas: los postes de los túneles bajan para sostener sus largueros.

### OV-10. «Actualizar», «Insertar vista…», «Copiar como nueva» y «Cerrar el editor»
1. Abre «Torre 1». Cambia «Fondo de cabecera» a 44 y `Tab`. «Actualizar». `U` una vez y `REDO`.
2. «Copiar como nueva», y después «Descartar». Abre otra vez «Torre 1», cambia el «Ancho del túnel» a 300 y `Tab`, y «Cerrar el editor».

Debe verse: en el 1, todas las vistas cambian en su lugar, sin pedir ningún punto, y un solo `U` las regresa; en el 2, la copia sale sin nombre y la del
dibujo no cambia, y al cerrar pregunta si descartas los cambios.

### OV-11. Variables y plantillas
1. En «Variables», crea `FONDO` (medida, 40). En «Torre 1», escribe `=FONDO` en «Fondo de cabecera» y «Actualizar». Cambia `FONDO` a 48.
2. Guarda una plantilla de cabecera **estructural** en el dibujo, como siempre; en «Torre 1», elígela en «Plantilla de cabecera» y «Actualizar».

Debe verse: en el 1, la torre del dibujo cambia sola con la variable; en el 2, sus cabeceras toman la celosía de la plantilla.

### OV-12. La matriz, «Avanzado» y la torre formada
1. «Nuevo» › «Torre de picking». En «Matriz», elige el frente 2, nivel 1, lado A. En «Qué lleva», «Dinámico», y 4 tarimas de fondo.
2. En «Avanzado», escribe 48 en «Cabecera 1» y `Tab`. Bórralo y `Tab`.
3. «Descartar» y, en «Rack», en «Tipo», «Formada». Insértala.

Debe verse: en el 1, la celda dice «D 4» y lleva su «G»; en el 2, «Cabecera 8» cambia igual y el protector lateral crece con su lado; en el 3, la misma
torre con postes, celosía y placas formados, y la misma seguridad.

**La misma pregunta de antes:** RackCad cuenta **un riel** por cama. Si una cama real lleva **dos**, anótalo.

### OV-13. Tus dibujos de siempre no cambian
1. Abre una **copia** de un dibujo tuyo con racks, variables y plantillas. Nunca el original.
2. Mira la lista y el «BOM». Edita un Push Back o un Dinámico, cambia algo de su seguridad y actualízalo.

Debe verse lo mismo que con tu DLL de siempre. Está mal si un rack falta, cambia de cantidades o sale algún error. Cierra la copia sin guardar.

## 4. Al terminar

Cierra el dibujo nuevo sin guardar, o guárdalo con otro nombre si quieres conservar las torres. La Owner Validation y la integración en main son
tuyas: anota el resultado de cada caso.
