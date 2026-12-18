# I-79 Lote 2: guía de la Owner Validation

- **Candidato:** `19f48a0833d7447b40a8db3837f13783eda49011` (rama `feature/i79-l02-vistas-a-lo-largo`).
- **Qué se prueba:** la página «Nuevo › Torre de picking» inserta, además de la vista lateral del Lote 1:
  - la cara izquierda y la cara derecha de la torre;
  - la planta de cada nivel;
  - la tabla de posiciones.

  Cada vista va en su propio bloque suelto, de izquierda a derecha. No se guarda nada y no se tocan los racks del dibujo. Son seis casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión, con un solo DLL y en un dibujo nuevo.
- **Orden:** haz los casos en este orden.
- **Si algo falla:** anota el caso y el texto exacto, y sigue con el siguiente.
- **Este DLL ya incluye el Lote 1.** Si no has validado el Lote 1, puedes hacer primero su guía, `I-79-L01-ov-guide.md`, con este mismo DLL. Lo
  único que cambia es el texto del botón y el de la ayuda.
- **Recorrido antes:** las pruebas automáticas (117 de la torre, 25 de la página y la suite completa) y la CI pasan. **No se hizo prueba de humo en AutoCAD**: la torre se inserta desde la ventana y esta sesión no manejó la pantalla. Esta guía es la primera vez que las vistas nuevas se ven en AutoCAD.

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once». Su SHA-256 es `65AD399C17347DAD388690FF7E01C6B242CB6096510593E4F1930DAB477A15F0`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`. En la ventana, «Nuevo» › tarjeta «Torre de picking».

## 2. Casos

### OV-01. El ancho de frente y las vistas
1. Mira los campos de la torre.
2. Mira «Vistas a insertar» y «Vista previa».

Debe verse:
- en el 1, después de «Frentes» (20), un campo nuevo: «Ancho de frente (in)», en 45;
- en el 2, cuatro casillas marcadas: «Lateral (corte)», «Cara izquierda y cara derecha», «Planta de cada nivel» y «Tabla de posiciones». Debajo, una
  lista con la vista que se ve, «Lateral (corte)», y la vista previa de la lateral, igual que en el Lote 1.

Está mal si: falta el campo, o alguna casilla sale sin marcar.

### OV-02. Cada vista en la vista previa
En la lista de «Vista previa», elige una por una las ocho vistas.

Debe verse:
- **«Cara izquierda»:**
  - 21 postes, cuatro niveles con 20 tarimas cada uno, y a la izquierda «N1» a «N4»;
  - a la derecha de cada nivel: «Dinámico 4 · carga», «Push Back 6 · carga y descarga» (N2 y N3) y «Dinámico 13 · carga»;
  - abajo, «45"» y «Largo 900" (20 frentes de 45")»;
  - arriba, «Torre 1: cara izquierda · 20 frentes de 45"».
- **«Cara derecha»:** lo mismo para N1 a N3. N4 no tiene tarimas y dice «sin carril en esta cara»: su carril de 13 no llega hasta esa cara.
- **«Planta del nivel 1»:**
  - la torre vista desde arriba, con sus dos bloques;
  - en cada bloque, un carril dividido en 4 posiciones de fondo por 20 frentes;
  - en medio, «Túnel de picking»; arriba, la flecha de cada carril y el título «Torre 1: planta del nivel 1 (6") · 160 posiciones»;
  - a la izquierda, «Largo 900"»; abajo, las cotas de fondo, como en la lateral.
- **«Planta del nivel 2»:** dos carriles de Push Back de 6 posiciones, que entran al túnel, con flechas de dos puntas.
- **«Planta del nivel 4»:** un solo carril de 13 posiciones, desde la izquierda.
- **«Tabla de posiciones»:**
  - las columnas Nivel, Elevación, Lado, Tipo, Frentes, Fondo y Total, con una fila por nivel y lado;
  - al final, «Dinámico» 420, «Push Back» 480 y «Toda la torre» 900;
  - el título «Torre 1: posiciones por nivel · 900 posiciones».

Está mal si: una vista sale vacía, un texto queda encima de otro, o los totales no dan 420, 480 y 900.

### OV-03. La vista elegida se queda
1. Deja elegida «Tabla de posiciones».
2. Cambia «Frentes» a 10.
3. Cambia «Ancho de frente» a 50 y elige «Planta del nivel 1».
4. Regresa los frentes a 20 y el ancho a 45.
5. Elige «Planta del nivel 4» y, en la tabla de niveles, pulsa «Quitar» en la fila N4.

Debe verse:
- en el 2, la vista previa sigue en la tabla, y el total pasa a 450;
- en el 3, la planta mide «Largo 500"»;
- en el 5, la lista pierde «Planta del nivel 4» y la vista previa vuelve a «Lateral (corte)».

Al final pulsa «Volver al ejemplo».
Está mal si: la vista previa salta a otra vista al escribir, o se queda en blanco.

### OV-04. Reglas nuevas
1. «Ancho de frente»: escribe 0, después `x`, y después regrésalo a 45.
2. «Frentes»: escribe 500, después 501, y después regrésalo a 20.
3. Quita la marca de las cuatro casillas y vuelve a marcarlas.

Debe verse:
- en el 1, «Ancho de frente: debe ser mayor que 0.» y después «Ancho de frente: escribe una medida en pulgadas.»;
- en el 2, «Largo de la torre: 500 frentes de 45" miden 22500"; como máximo 20000".» y después «Frentes: como máximo 500.»;
- en el 3, sin ninguna casilla, «Insertar en el dibujo…» se apaga y dice «Elige al menos una vista para insertar.».

Está mal si: deja insertar con alguno de esos errores.

### OV-05. Insertar las vistas
1. Con las cuatro casillas marcadas, «Insertar en el dibujo…» y haz clic en el dibujo.
2. `ZOOM` › `E`.
3. Escribe `U` hasta que las vistas desaparezcan. AutoCAD guarda el `ZOOM` como un paso más, así que el primer `U` puede solo regresar la
   vista; el siguiente deshace la inserción.

Debe verse:
- en el 1, AutoCAD pide «Punto de insercion de la torre (esquina izquierda, al nivel de piso):». Después del clic, la ventana dice «AutoCAD
  insertó la torre en 8 bloques: «RACKCAD_TORRE_Torre_1», «RACKCAD_TORRE_Torre_1_CARA_IZQUIERDA», «RACKCAD_TORRE_Torre_1_CARA_DERECHA» y 5 más. Son
  esquemas sueltos, sin datos de rack: no salen en la lista de la ventana ni se reabren. Un «U» los deshace todos.». La línea de órdenes dice
  «RackCad: torre insertada en 8 bloques ('RACKCAD_TORRE_Torre_1', 'RACKCAD_TORRE_Torre_1_CARA_IZQUIERDA', 'RACKCAD_TORRE_Torre_1_CARA_DERECHA' y 5
  mas; esquemas, sin datos de rack). 900 posiciones.»;
- en el 2, las ocho vistas en fila, de izquierda a derecha, sin encimarse y con el mismo piso. La lateral está en el punto donde hiciste clic, y
  cada vista es igual a su vista previa. Las líneas de la tabla, los textos, las flechas y las cotas van en la capa `RACKCAD_ANOTACIONES`; lo demás,
  en la capa del bloque;
- en el 3, el `U` que deshace la inserción quita las ocho vistas a la vez.

Está mal si: dos vistas se enciman, falta alguna, o el «U» deja restos.

### OV-06. Solo algunas vistas, dos veces
1. Quita la marca de «Lateral (corte)» y de «Planta de cada nivel».
2. «Insertar en el dibujo…» y haz clic en el dibujo. `ZOOM` › `E`.
3. Vuelve a marcar «Lateral (corte)». «Insertar en el dibujo…» otra vez y haz clic más abajo, lejos de las primeras.
4. Escribe `U`, uno por uno, hasta que no quede ninguna de las dos inserciones. Los `ZOOM` también cuentan como pasos: el `U` que deshace uno
   solo regresa la vista.
5. Deja marcada solo «Tabla de posiciones», pulsa «Insertar en el dibujo…» y, cuando AutoCAD pida el punto, pulsa `Esc`.

Debe verse:
- en el 2, solo tres bloques: la cara izquierda, en el punto donde hiciste clic, la cara derecha y la tabla;
- en el 3, cuatro bloques más, **todos** terminados en `_2`: «RACKCAD_TORRE_Torre_1_2», «…_CARA_IZQUIERDA_2», «…_CARA_DERECHA_2» y
  «…_POSICIONES_2». La lateral también lleva `_2` aunque su nombre estaba libre: las vistas de una misma inserción comparten el número;
- en el 4, un `U` quita los cuatro de la segunda inserción a la vez, y otro `U`, más adelante, los tres de la primera a la vez. Ningún `U`
  deja una inserción a medias;
- en el 5, AutoCAD pide «Punto de insercion de la torre (esquina inferior izquierda de la tabla):». Con `Esc`, la ventana dice «No se insertó
  nada: se canceló el punto de inserción. El dibujo no cambió.».

Está mal si: aparece una vista que quitaste, o en el 3 unas vistas llevan `_2` y otras no.

Al final vuelve a marcar las cuatro casillas.

## 3. Al terminar

Si el dibujo es solo de prueba, ciérralo sin guardar. Nada de este lote se guarda en el dibujo, salvo las vistas que hayas dejado insertadas.
