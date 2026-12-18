# I-79 Lote 1: guía de la Owner Validation

- **Candidato:** `0e382412dd4b2096e0b452637ad9a697f7f3525f`.
- **Qué se prueba:** la página «Nuevo › Torre de picking» de la ventana RackCad. En ella describes el corte de una torre de picking: los dos bloques, el
  túnel y los niveles, cada uno con un carril a cada lado. La página cuenta las posiciones y dibuja la vista lateral como un esquema suelto.
  No guarda nada y no toca los racks del dibujo. Son siete casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido antes:** la sesión no abrió AutoCAD para este lote: lo probó con las pruebas automáticas, también las de la ventana, en el CI. Esta
  validación es la primera vez que el esquema se dibuja en AutoCAD.

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once».
   Su SHA-256 es `580A2175D8706F10C27886BEADB12A46F44C5E9B44E1FD13573E92C843F868B7`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`: se abre la ventana.

## 2. Casos

### OV-01. La página y el ejemplo
1. «Nuevo» › tarjeta «Torre de picking».

Debe verse: la página trae una torre de ejemplo, «Torre 1», de 20 frentes:
- los bloques son de 196 y 196, el túnel de 292 de ancho, con 87 de alto libre y una viga de 14;
- tiene cuatro niveles:
  - N1, a 6: Dinámico 4 y Dinámico 4;
  - N2, a 105: Push Back 6 y Push Back 6;
  - N3, a 175: Push Back 6 y Push Back 6;
  - N4, a 245: Dinámico 13 a la izquierda y nada a la derecha.

Bajo la tabla, una línea por nivel y el total: «Total de la torre: 900 posiciones (45 por frente × 20 frentes).» y «Dinámico: 420 · Push
Back: 480». A la derecha o abajo, la vista previa del esquema: cuatro postes, la viga del túnel, las tarimas de cada carril, y las flechas que
dicen hacia dónde corre la carga.
Haz la ventana más angosta: los textos se parten en varias líneas, y solo la tabla de niveles se desplaza a los lados.
Está mal si: falta la vista previa, el total no es 900, o un texto se sale de la ventana.

### OV-02. Un carril que no cabe
1. En N1, cambia las posiciones de la izquierda de 4 a 5.
2. Regrésalas a 4.

Debe verse: en el 1, bajo la fila N1 sale en rojo «Nivel 1, izquierda: 5 posiciones miden 245" y el bloque izquierdo tiene 196"; este nivel
queda bajo la viga del túnel (6" es menos que 101") y no puede entrar al túnel.». La vista previa desaparece y «Insertar en el dibujo…» se
apaga. El total sigue la tabla: 920. En el 2 todo vuelve a como estaba.
Está mal si: deja insertar con el error.

### OV-03. Arriba del túnel un carril sí cruza
1. Mira N4: su carril de la izquierda tiene 13 posiciones de 49, que miden 637, más que los 196 del bloque izquierdo.
2. En N4, cambia la izquierda de 13 a 14.
3. Regrésala a 13.

Debe verse: en el 1 no hay error. N4 está arriba de la viga del túnel, así que su carril puede cruzar la torre, y cabe en los 684 de fondo
(196 + 292 + 196). En el 2 sale «Nivel 4: los dos carriles juntos miden 686" y la torre tiene 684" de fondo.». En el 3 se va.
Está mal si: con 13 sale un error, o con 14 no sale.

### OV-04. Niveles, tipos y frentes
1. «Agregar nivel». Sale N5, a 315, sin carriles.
2. En N5, elige «Célula de picking» a la derecha. Las posiciones pasan a 1.
3. En N5, cambia la derecha a 3 posiciones. Elige «—» y después otra vez «Célula de picking».
4. «Frentes»: escribe 10. Después escribe -3, y regrésalo a 10.
5. «Quitar» en la fila N5. «Volver al ejemplo».

Debe verse: en el 1 sale un aviso, no un error: «Nivel 5: no tiene carriles.», y el botón sigue encendido. En el 2 el aviso se va y el reparto dice
también «Célula de picking: 20». En el 3, con «—» las posiciones pasan a 0, y al volver al tipo regresan las 3. En el 4, con 10 frentes,
«Total de la torre: 480 posiciones (48 por frente × 10 frentes).»; con -3 sale «Frentes: pon al menos 1 frente.». En el 5 vuelve el ejemplo
de 900.
Está mal si: el aviso apaga el botón, las 3 posiciones se pierden, o «Volver al ejemplo» deja algo de lo que escribiste.

### OV-05. Insertar el esquema
1. «Insertar en el dibujo…». AutoCAD pide el punto en la línea de órdenes: haz clic en el dibujo.
2. `ZOOM` › `E`. Mira el esquema.
3. Escribe `U` hasta que el esquema desaparezca. AutoCAD guarda el `ZOOM` como un paso más, así que el primer `U` puede solo regresar la vista;
   el siguiente deshace la inserción.

Debe verse: en el 1 la página dice «AutoCAD insertó la torre como el bloque «RACKCAD_TORRE_Torre_1». Es un esquema suelto, sin datos de rack: no
sale en la lista de la ventana ni se reabre. Un «U» lo deshace.» En el 2 se ve la vista lateral:
- los postes, la viga del túnel, las tarimas de cada nivel y sus flechas (las de Push Back con dos puntas);
- a la izquierda de cada nivel, «N1», «N2»…, y a la derecha, la cuenta de cada nivel;
- abajo, las cotas de los bloques y del túnel, y «Fondo total 684"»;
- arriba, el título: «Torre 1: corte esquemático · 900 posiciones (45 por frente × 20 frentes)»;
- en medio del túnel, «Túnel de picking» y su alto libre.

Los textos, las flechas y las cotas están en la capa `RACKCAD_ANOTACIONES`; lo demás, en la capa del bloque. En el 3, el `U` que deshace la inserción quita el esquema entero de una vez.
Está mal si: algo queda fuera de su sitio (una tarima fuera de su bloque, un texto encima de otro), o «U» deja restos.

### OV-06. Cancelar el punto
1. «Insertar en el dibujo…». Cuando AutoCAD pida el punto, pulsa Esc.

Debe verse: «No se insertó nada: se canceló el punto de inserción. El dibujo no cambió.»
Está mal si: el dibujo cambia, o la ventana se queda esperando.

### OV-07. La orden y la ayuda
1. Cambia a la página «BOM». En la línea de órdenes, escribe `RACKTORRE`.
2. En la ventana, «Ayuda» (órdenes y atajos). Busca `RACKTORRE` y pulsa su enlace a la ventana.

Debe verse: en el 1 la ventana vuelve a «Nuevo › Torre de picking», con lo que tenías, y la línea de órdenes dice «RackCad: «Nuevo» › «Torre de
picking» en la ventana RackCad.». En el 2 la ayuda la lista en «Diseñar», sin atajo, y el enlace lleva a la misma página.
Está mal si: `RACKTORRE` no existe, o abre otra cosa.

## 3. Al terminar

Si el dibujo es solo de prueba, ciérralo sin guardar. Nada de este lote se guarda en el dibujo, salvo el esquema que hayas dejado insertado.
