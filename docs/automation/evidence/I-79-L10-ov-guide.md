# I-79 Lote 10: guía de la Owner Validation

- **Candidato:** `13a36aa44451befe0f6bb4ea60faa38433228b40` (rama `feature/i79-l10-variables-de-la-torre`).
- **Qué se prueba:** las variables de la torre con el cambio que ya está en main (un solo «Número», con unidades) y las variables nuevas en los
  elementos de seguridad; y la torre de picking completa, que sigue pendiente de tu validación. Son diecisiete casos: del 1 al 5, lo de este lote; del
  6 al 13, las pestañas y la seguridad del Lote 9; del 14 al 17, lo que ya estaba.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión, con un solo DLL y en un dibujo nuevo (salvo OV-17, en una copia de un dibujo tuyo).
- **Orden:** haz los casos en este orden: cada uno usa lo que dejó el anterior.
- **Antes:** lo que dibujan los casos 2 y 3 se comprobó en AutoCAD sin ventana, contra la misma torre hecha a mano. **Nadie ha usado todavía estas
  variables en la ventana, dentro de AutoCAD.**
- **Si algo falla:** anota el caso y el texto exacto, y sigue con el siguiente.
- **Reemplaza la guía del Lote 9.** Una torre que hayas insertado con los DLL de los Lotes 7, 8 o 9 abre con este, con los mismos datos.
- **Todavía no está:** dibujar las vigas de los túneles (se aparta su lugar), los accesos y la cotización de la torre.

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-l10-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once». Su SHA-256 es
   `788BECFE044565CE4374583E61036BFABEEA943ADAD0B78F428AF7CDB62EADD2`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`.
4. En la página «Variables», crea estas cinco y pulsa «Actualizar»:

| Botón | Nombre | Valor |
|---|---|---|
| «Nueva variable» | `FONDO` | `1.1[m]` |
| «Nueva variable» | `N` | `30` |
| «Nueva variable» | `LARGO` | `24` |
| «Nueva variable Sí/No» | `LLEVA` | No |
| «Nueva variable de lista» › «Lado» | `LADO` | Izquierda o salida |

## 2. Lo de este lote

### OV-01. Números y unidades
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

### OV-02. La seguridad toma variables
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

### OV-03. Cambiar las variables cambia la torre del dibujo
1. En «Variables», cambia `LADO` a «Derecha, entrada o posterior», `LARGO` a `0` y `LLEVA` a Sí. «Actualizar».
2. Abre la torre desde la lista y mira «Extremos y seguridad».

Debe verse:
- la torre del dibujo cambia sola, en todas sus vistas, en unos segundos: las botas pasan al lado B, el P2 se queda sin defensa en el lado A, y vuelven el desviador y la
  guía que faltaban;
- en el BOM: **25** botas, ninguna defensa de 24", **264** desviadores y **64** guías de entrada;
- en la página, los campos siguen con su variable, y el «Lado general» dice «Lado B».

Está mal si: hay que abrir la torre y actualizarla para que cambie, o un campo pierde su variable.

### OV-04. Lo que da una variable no se cambia por otro lado
1. En la tabla, en el P2, enciende a mano la defensa del lado A.
2. Pulsa el título «Defensa lado A», elige P2 en «Con variable, en el poste» y, en el lado A, pulsa «Desvincular».
3. Pulsa «Actualizar».

Debe verse: en el 1, la página dice «Defensa en el lado A de P2: la gobierna la variable de proyecto «LARGO»…» y la casilla sigue apagada; en el 2, el
P2 vuelve a su defensa automática, de 36 in, y ya se puede apagar y encender a mano.

Está mal si: el cambio a mano borra la variable sin decirlo.

### OV-05. Una plantilla con su propio peralte
1. «Nuevo» › «Selectivo», con cabeceras formadas, como sale. En «Avanzado» › «Postes y cabeceras», en P1, «Hacer plantilla…» y llámala `CAB`. En
   «Plantillas de dibujo» › `CAB`, en la altura, marca «El que calcula cada poste». «Actualizar».
2. «Nuevo» › «Torre de picking». En «Rack», en «Tipo de cabecera», «Formada»; en «Plantilla de cabecera», `CAB`. «Insertar en el dibujo…».
3. En «Plantillas de dibujo» › `CAB`, marca «El de la plantilla». Pulsa «Modificar cabecera…», pon 4 en «Peralte del poste» y aplícalo a la plantilla.
   Pulsa «Actualizar…» y confirma.

Debe verse: todos los postes de la torre toman ese peralte, también los de las cabeceras que van sobre un túnel, y las líneas de postes se separan lo
mismo que crece el poste.

Está mal si: los postes de arriba de un túnel quedan con otro peralte que los del piso.

## 3. Las pestañas y la seguridad (Lote 9)

### OV-06. Las pestañas
1. «Nuevo» › «Torre de picking». Mira la página tal como abre y recorre sus seis pestañas.
2. En «Matriz», elige la celda del frente 2, nivel 1, y con `Mayús` la del frente 5, nivel 2.

Debe verse:
- arriba, siempre, el nombre, el estado y los botones; abajo, las pestañas **Rack, Matriz, Extremos y seguridad, Avanzado, Partidas del BOM** y
  **Propiedades**, en el mismo orden que en Push Back. La página abre en «Matriz»;
- en «Matriz», la matriz con su inspector al lado y el corte debajo; en «Rack», las medidas, los túneles, los niveles, lo calculado y las vistas; en
  «Avanzado», el fondo de cada cabecera y separador, con el corte;
- en el 2, quedan elegidas ocho celdas.

Está mal si: algo sigue mezclado en una sola página, o un error se ve en una pestaña y no en las otras.

### OV-07. La seguridad de una torre nueva
1. Mira el corte en «Matriz». Abre «Extremos y seguridad».

Debe verse:
- en el corte del frente 1, en verde, el protector lateral al pie de cada lado, los desviadores en la cara de los postes y la defensa en el piso;
- en la tabla «Seguridad por poste», el poste **P1** como extremo: «La reemplaza el protector lateral» en botas, protector en «Ambos lados» y
  defensas de 12 in; el **P2**, con botas en los dos lados y defensas de 36 in;
- abajo, lo que coloca cada familia: botas, **33** en el lado A y **25** en el B; protector lateral, **2** y **2**; desviadores, **140** y **124**;
  defensas, **35** y **27**; y **64** guías de entrada.

Está mal si: falta alguna de las cinco familias, o la tabla y el corte dicen cosas distintas.

### OV-08. Donde pasa un túnel transversal
1. En la tabla, baja hasta el poste **P10** (está entre los frentes 9 y 10, con un túnel transversal en el lado B).
2. En «Matriz», elige una celda del frente 10 y mira el corte.

Debe verse: en el P10, bota y defensa solo en el lado A, y «Sobre el túnel» en el B. En el corte, el lado B no tiene nada en el piso, y sus niveles sí
llevan desviador.

Está mal si: hay una bota o una defensa en el aire, o en medio del túnel.

### OV-09. Cambiar la seguridad
1. En el P5, en «Botas», elige solo el lado A. En el P6, apaga `N2` en «Desviadores». En el P7, escribe 24 en la defensa del lado A y `Tab`.
2. Pulsa el título «Desviadores». A la derecha, en «Variante y medidas», cambia la longitud a 24 y `Tab`.
3. En el P8, en «Protector lateral», elige «Ambos lados».

Debe verse: cada cambio en su fila y en la cuenta de abajo. En el 3, la página dice que el protector «va ahora por poste»; los de los dos extremos se
quedan, y en el P8 el protector reemplaza la bota.

Está mal si: cambia otra fila, o un cambio quita los protectores de los extremos.

### OV-10. La guía de entrada, por celda
1. En «Matriz», elige la celda del frente 1, nivel 3 (es una cama que cruza la torre; lleva una «G»). Quita «Guía de entrada» en el inspector.
2. Elige la del frente 1, nivel 1 (Push Back).
3. En «Extremos y seguridad», «En todas las celdas».

Debe verse: en el 1, la celda pierde la «G»; en el 2, la casilla está apagada y dice quién la lleva; en el 3, todas las que pueden la vuelven a tener.

### OV-11. Insertarla, y su BOM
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

### OV-12. Una torre de antes no cambia
1. Solo si conservas un dibujo con una torre de los DLL de los Lotes 7 u 8 (las del 9 ya traen seguridad): ábrelo en una **copia** y pulsa «Editar aquí».
2. En «Extremos y seguridad», pulsa «Botas» y elige su variante. «Actualizar».

Debe verse: en el 1, la torre abre igual que estaba, sin seguridad y sin cambios que escribir; en el 2, entran las botas y nada más.

Está mal si: al abrirla, la página dice que hay cambios, o el dibujo se mueve.

### OV-13. «Partidas del BOM» y «Propiedades»
1. Abre «Torre 1». En «Partidas del BOM», «Nueva partida»: elige «Personalizada», escribe «Ancla» y, en la cantidad, `=Rack.PlacasBase*2`.
2. En «Propiedades», agrega una propiedad, por ejemplo «Zona» con el valor «Norte». «Actualizar».
3. Mira la página «BOM». Escribe `RACKPROPIEDADES` y elige una vista de la torre.

Debe verse: la partida dice **1,190** y sale en el BOM de la torre; las propiedades quedan en la torre; y `RACKPROPIEDADES` la abre en su pestaña
«Propiedades».

Está mal si: una de las dos se pierde al actualizar o al insertar otra vista.

## 4. Lo que ya estaba

### OV-14. La altura, las unidades y los túneles
1. «Nuevo» › «Torre de picking». En «Rack», «Agregar nivel». Borra ese nivel.
2. En el «Nivel 1» escribe 95 y `Tab`. Regresa a 109.

Debe verse: cada caja de medida dice «in», con los metros al lado; con un nivel más, la altura pasa sola de 324" a **408"** y el corte crece; con el
nivel 1 a 95, dos avisos arriba de las pestañas: los postes de los túneles bajan para sostener sus largueros.

### OV-15. «Actualizar», «Insertar vista…», «Copiar como nueva» y «Cerrar el editor»
1. Abre «Torre 1». Cambia «Fondo de cabecera» a 44 y `Tab`. «Actualizar». `U` una vez y `REDO`.
2. «Copiar como nueva», y después «Descartar». Abre otra vez «Torre 1», cambia el «Ancho del túnel» a 300 y `Tab`, y «Cerrar el editor».

Debe verse: en el 1, todas las vistas cambian en su lugar, sin pedir ningún punto, y un solo `U` las regresa; en el 2, la copia sale sin nombre y la del
dibujo no cambia, y al cerrar pregunta si descartas los cambios.

### OV-16. La matriz, «Avanzado» y la torre formada
1. «Nuevo» › «Torre de picking». En «Matriz», elige el frente 2, nivel 1, lado A. En «Qué lleva», «Dinámico», y 4 tarimas de fondo.
2. En «Avanzado», escribe 48 en «Cabecera 1» y `Tab`. Bórralo y `Tab`.
3. «Descartar» y, en «Rack», en «Tipo de cabecera», «Formada». Insértala.

Debe verse: en el 1, la celda dice «D 4» y lleva su «G»; en el 2, «Cabecera 8» cambia igual y el protector lateral crece con su lado; en el 3, la misma
torre con postes, celosía y placas formados, y la misma seguridad.

**La misma pregunta de antes:** RackCad cuenta **un riel** por cama. Si una cama real lleva **dos**, anótalo.

### OV-17. Tus dibujos de siempre no cambian
1. Abre una **copia** de un dibujo tuyo con racks, variables y plantillas. Nunca el original.
2. Mira la lista y el «BOM». Edita un Push Back o un Dinámico, cambia algo de su seguridad y actualízalo.

Debe verse lo mismo que con tu DLL de siempre. Está mal si un rack falta, cambia de cantidades o sale algún error. Cierra la copia sin guardar.

## 5. Al terminar

Cierra el dibujo nuevo sin guardar, o guárdalo con otro nombre si quieres conservar las torres. La Owner Validation y la integración en main son
tuyas: anota el resultado de cada caso.
