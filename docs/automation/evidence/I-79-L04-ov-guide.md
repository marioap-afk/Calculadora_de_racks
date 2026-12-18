# I-79 Lote 4: guía de la Owner Validation

- **Candidato:** `9940d08cb931fe9a72db5d36f1ffc1a672199754` (rama `feature/i79-l04-la-torre-guardada`).
- **Qué se prueba:** la torre insertada ya es un **rack del dibujo**. Tiene su nombre («Torre N» si lo dejas en blanco o como abre la página),
  sale en la lista de la ventana y en el BOM, y RACKDUPLICAR la copia. Todavía **no se reabre** para editarla: eso es el Lote 5. Son ocho
  casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión, con un solo DLL y en un dibujo nuevo (salvo OV-08, en una copia de un dibujo tuyo).
- **Orden:** haz los casos en este orden.
- **Si algo falla:** anota el caso y el texto exacto, y sigue con el siguiente.
- **Este DLL ya incluye los Lotes 1, 2 y 3.** Sus guías se pueden hacer con este mismo DLL. Lo único distinto: el mensaje de la página después
  de insertar ya no dice «esquema suelto, sin datos de rack», y los títulos llevan el nombre del rack.
- **Recorrido antes:** las pruebas automáticas (160 de la torre, 26 de la página y la suite Core completa, 22976 correctas) y la CI pasan. **No se hizo prueba de humo en AutoCAD**: la torre se inserta desde la ventana, y esta sesión no manejó
  la pantalla. Esta guía es la primera vez que la torre guardada se ve en AutoCAD.
- **Las torres que insertaste con los DLL de los Lotes 1 a 3 no cambian**: siguen siendo bloques sueltos, sin datos de rack, y no salen en
  la lista.

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-l04-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once». Su SHA-256 es `766DE00D68B2F2C181E3F1D231034A27543A92ABBD41D8A7B08CD6D04093F065`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`. En la ventana, «Nuevo» › tarjeta «Torre de picking».

## 2. Casos

### OV-01. Una torre sin nombre se llama «Torre 1»
1. En la página, borra el «Nombre» y déjalo en blanco. Deja marcadas todas las «Vistas a insertar».
2. «Insertar en el dibujo…» y da un punto en el dibujo.
3. `ZOOM` › `E` y mira el título de la lateral.

Debe verse:
- en el 2, en la página: «AutoCAD insertó la torre «Torre 1» en 9 bloques: … Ya es un rack del dibujo: sale en la lista de la ventana y en el
  BOM, y RACKDUPLICAR la copia; esta versión todavía no la reabre para editarla. Un «U» los deshace todos.» Los nombres de los bloques
  empiezan con `RACKCAD_TORRE_Torre_1`;
- en la línea de órdenes: «RackCad: torre 'Torre 1' insertada en 9 bloques (…). 900 posiciones.»;
- en el 3, el título de la lateral empieza con «Torre 1: corte esquemático», igual que el de las demás vistas.

Está mal si: el mensaje todavía dice «esquema suelto», o el título dice otro nombre.

### OV-02. La torre en la lista de la ventana
Ve a la lista de racks de la ventana (la columna de la izquierda).

Debe verse un grupo **«Torre de picking»** con una fila, «Torre 1». Sus vistas: «cara ×2, corte, estructura, planta-nivel ×4, posiciones».
Al elegirla:
- la ventana no ofrece «Editar aquí»: esta versión no la reabre;
- «Llevar al almacén…» queda apagado, y al pasar el ratón dice «La torre de picking todavía no se acomoda en el almacén (RACKLAYOUT): no tiene
  una planta de rack, solo la de cada nivel.»;
- si la pestaña «Propiedades» lista las vistas, las nombra como la página: «Lateral (corte)», «Cara izquierda», «Planta del nivel 1»…

Está mal si: la torre no sale, sale como «picktower» o en otro grupo, aparece una fila por cada vista, o una vista se llama «Vista frontal».

### OV-03. El nombre que escribas, y el siguiente automático
1. En la página, escribe «Torre Norte» en el «Nombre» e inserta la torre a la derecha de la primera.
2. Borra otra vez el «Nombre» e inserta una tercera.
3. Pulsa «Ejemplo» (el «Nombre» vuelve a «Torre 1») e inserta una cuarta.

Debe verse en la lista: «Torre 1», «Torre Norte», «Torre 2» y «Torre 3». El «Torre 1» con que abre la página vale como «sin nombre»: la
torre toma el siguiente número libre. Los títulos de cada una dicen su nombre.

Está mal si: dos torres se llaman igual, o «Torre Norte» sale con otro nombre.

### OV-04. El BOM
1. En la ventana, página «BOM».
2. Escribe `RACKBOMTOTAL` en la línea de órdenes.

Debe verse, en los dos, cada torre con su tipo, «Torre», y un componente «Línea de cabeceras de la torre (684" de fondo)» **21 veces** (las 20
filas de frentes más una). Sus piezas son las de la tabla «Piezas de la estructura» de la lateral, con «Por línea» como cantidad por
componente; el total de piezas de cada fila es el «Total» de esa tabla. La columna de perfil lleva el nombre del bloque de cada pieza
(`TORRE_…_LATERAL`). No hay pesos ni precios.

Está mal si: una torre falta, RACKBOMTOTAL se detiene con «tipo de rack no reconocido», o las cantidades no son las de la tabla de piezas.

### OV-05. RACKDUPLICAR copia la torre
1. `RACKDUPLICAR`. Selecciona con una ventana **todas** las vistas de «Torre 1». Enter.
2. Punto base: cualquier punto de la torre. Destino: un punto libre arriba de las torres.
3. Mira la lista y la página «BOM».

Debe verse:
- en la línea de órdenes, «RackCad: copia 'Torre 1 - copia' colocada.» o un texto equivalente;
- en la lista, una torre más, «Torre 1 - copia», con las mismas nueve vistas;
- en el BOM, una torre más con las mismas 21 líneas de cabeceras.

Los títulos dibujados de la copia siguen diciendo «Torre 1»: RACKDUPLICAR copia los bloques tal como están; lo que cambia es el nombre del rack
y el de su corte guardado.

Está mal si: RACKDUPLICAR rechaza la torre, la copia no sale en la lista, o sale con el mismo nombre que la original.

### OV-06. RACKEDITAR y RACKLAYOUT explican lo que todavía no hacen
1. `RACKEDITAR` y elige la lateral de «Torre Norte».
2. `RACKLAYOUT` y elige cualquier vista de «Torre Norte».

Debe verse en la línea de órdenes:
- en el 1: «RackCad: la torre de picking 'Torre Norte' todavia no se reabre para editarla en esta version. Para cambiarla, describe el corte
  en la pagina 'Torre de picking' (RACKTORRE), inserta la nueva y borra la anterior.»;
- en el 2: «RackCad: la torre de picking todavía no se acomoda en el almacén (RACKLAYOUT): no tiene una planta de rack, solo la de cada
  nivel.» No se abre ninguna ventana.

En los dos, el dibujo no cambia.

Está mal si: se abre otro editor o la ventana del almacén, sale un error, o el dibujo cambia.

### OV-07. Un «U» se lleva la torre con sus datos
1. Inserta una torre más desde la página, sin hacer `ZOOM` ni nada después.
2. Escribe `U` una vez.
3. Mira la lista.

Debe verse: la torre recién insertada desaparece del dibujo y de la lista. Las otras siguen.

Recuerda: si haces un `ZOOM` entre la inserción y el `U`, el primer `U` solo regresa la vista; el segundo deshace la inserción.

Está mal si: quedan bloques de esa torre, o la lista sigue mostrándola.

### OV-08. Tus dibujos de siempre no cambian
1. Abre una **copia** de un dibujo tuyo que tenga racks de RackCad (Selectivo, Dinámico, Push Back…). Nunca el original.
2. Mira la lista de la ventana y la página «BOM», y escribe `RACKBOMTOTAL`.

Debe verse lo mismo que con tu DLL de siempre: los mismos racks, los mismos grupos y las mismas cantidades. No aparece ningún grupo «Torre de
picking».

Está mal si: un rack falta, cambia de grupo o de cantidades, o sale algún error. Cierra la copia sin guardar.

## 3. Al terminar

Cierra el dibujo nuevo sin guardar, o guárdalo con otro nombre si quieres conservar las torres. La Owner Validation y la integración en main son
tuyas: anota el resultado de cada caso.
