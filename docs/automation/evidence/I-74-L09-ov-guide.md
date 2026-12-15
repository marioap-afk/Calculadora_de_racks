# I-74 Lote 09: guía de la Owner Validation

- **Candidato:** `a07cba240ee54d104ec8a4ab88bffbc89057db2f`.
- **Qué se prueba:** que cinco sí/no más del Selectivo se vinculan a una variable Sí/No: las tres casillas de «Mostrar cotas en» (Frontal,
  Lateral y Planta) y, en «Matriz», el tope y la parrilla de una celda. El tope y la parrilla se vinculan por su **casilla**: un frente y un
  larguero, «F2 · larguero 2», iguales en todos los fondos, porque así los guarda el rack. Son siete casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Antes:** los Lotes 02 a 08 tienen su propia validación. Este DLL los incluye, pero esta guía no los sustituye.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido de la sesión:** la sesión recorrió los siete casos el 2026-12-15 en su propio AutoCAD, con el DLL del Lote 13, que
  contiene este Candidato (un smoke, no la Owner Validation): los siete bien; la guía se precisó en OV-02
  ([contrato §8.4](../../initiatives/I-74-L09-si-no-que-faltan.md)).

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l09-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si pregunta, «Load Once». Si ya tenías cargado
   otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `4A5734A6A391C91FD50F71503C95DD63FF5338B20E046FDB3ED7DD5A103C83E8`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los **gestos que se repiten** (Nuevo rack, Insertar 2 vistas, Cerrar, Abrir) son los del §3 de la [guía del Lote 03](I-74-L03-ov-guide.md),
y los de las variables Sí/No (crearla, ponerla en Sí o No, vincular una casilla) los del §1 de la [guía del Lote 06](I-74-L06-ov-guide.md).
**Insertar 2 vistas** deja la frontal y la planta.

## 2. Casos

### OV-01. Crear las variables
1. **Crea una variable Sí/No** `COTA` y quítale la marca (No). **Crea una variable Sí/No** `TOPE` y quítale la marca (No). «Actualizar».

Debe verse: en la lista, `COTA` y `TOPE` valen «No», sin «in».
Está mal si: alguna sale con un número o con «in».

### OV-02. Las cotas de una sola vista
1. **Nuevo rack** `S`. En «Rack» › «Poste y anotaciones», «Cotas» dice «Ninguna»: elige «Estándar». Sale «Mostrar cotas en» con
   «Frontal», «Lateral» y «Planta» marcadas. A la derecha de cada una sale su campo «Variable Sí/No».
2. **Vincula** el campo de «Frontal» a `=COTA`. Haz clic en la casilla «Frontal». Después quita y vuelve a poner la marca de «Lateral».
3. **Insertar 2 vistas**. **Cerrar**.

Debe verse: al vincular, «Frontal» se desmarca y se pone gris; su campo muestra `=COTA` y «En vigor: No». El clic no la cambia. «Lateral»
sí se cambia a mano. En el dibujo, la frontal de `S` sale sin cotas y la planta con sus cotas.
Está mal si: «Frontal» sigue marcada o se cambia a mano, o la frontal trae cotas.

### OV-03. La variable cambia el rack dibujado
1. **Pon COTA = Sí**. Mira las dos vistas de `S`.
2. En «Variables», elige `COTA` y mira qué racks la usan.

Debe verse: la frontal de `S` sale ahora con sus cotas; la planta no cambia. La lista dice «S · Cotas en la frontal».
Está mal si: la frontal no cambia, o cambia la planta.

### OV-04. El tope de una celda
1. **Abrir** `S`. «Extremos y seguridad» › añade «Topes» y, en su tarjeta, elige la primera «Variante» de la lista. Marca «Dibujar también
   en la frontal».
2. «Matriz» › clic en la celda F2 · N3. En «Seguridad de la celda», «Tope (T)» está marcada y a su derecha sale su campo «Variable Sí/No».
3. **Vincula** ese campo a `=TOPE`. Haz clic en «Tope (T)».
4. Clic en la celda F2 · N1 y mírala. Clic en la celda F1 · N3 y mírala.
5. «Actualizar». **Cerrar**. Mira la frontal.

Debe verse: en el 3, «Tope (T)» se desmarca y se pone gris; el campo muestra `=TOPE` y «En vigor: No»; el clic no la cambia. En el 4,
F2 · N1 dice «Tope: no en el piso sin larguero» y no tiene campo (en un rack nuevo N1 va en el piso); F1 · N3 tiene su tope marcado, se
cambia a mano y su campo dice «Sí». En la frontal, el larguero de N3 de F2 sale sin tope y los demás largueros con el suyo.
Está mal si: «Tope (T)» de F2 · N3 se cambia a mano, F1 · N3 también se apaga, o la frontal no cambia.

### OV-05. Lo que no cambia una casilla vinculada
1. **Abrir** `S`. «Extremos y seguridad» › tarjeta «Topes» › «En todas las celdas». Lee el aviso.
2. «Matriz» › clic en F2 · N3 y mira «Tope (T)».

Debe verse: en el 1 sale «No se cambió nada: una variable de proyecto gobierna el tope de F2 · larguero 2. Escribe Sí o No en su campo
«Variable Sí/No» o desvincula la casilla.» En el 2, «Tope (T)» sigue desmarcada y gris.
Está mal si: «En todas las celdas» pone el tope en F2 · N3, o pone los demás y no avisa.

### OV-06. La variable pone el tope
1. **Cerrar**. **Pon TOPE = Sí**. Mira la frontal de `S`.
2. En «Variables», elige `TOPE` y mira qué racks la usan.

Debe verse: el larguero de N3 de F2 sale con su tope, como los demás. La lista dice «S · Tope de F2 · larguero 2».
Está mal si: la frontal no cambia.

### OV-07. Quitar los topes se lleva el vínculo de la casilla
1. **Abrir** `S`. «Extremos y seguridad» › tarjeta «Topes» › «Variante»: «Sin variante (no se dibuja)». Lee la pregunta.
2. «Quitar topes». Arriba, «Descartar».

Debe verse: la pregunta «¿Quitar topes?» nombra «el vínculo del tope de F2 · larguero 2 a «TOPE»». «Descartar» lo recupera: `S` sigue
con sus topes y el vínculo de F2 · N3.
Está mal si: la pregunta no nombra el vínculo, o «Descartar» no lo recupera.

## 3. Lo que no recorre esta guía

Las pruebas automáticas cubren la parrilla de una celda, que funciona como el tope con su propio campo; dos fondos con distinto larguero a
piso, donde la misma casilla es otro nivel en cada fondo; que bajar frentes o niveles, quitar el larguero a piso (también por una variable)
o quitar la familia se lleva los vínculos de las casillas que dejan de existir; que «Editar seguridad…» no cambia ni quita una casilla
vinculada y dice dónde desvincularla; que una plantilla de frente o de nivel que pide otra cosa para una casilla vinculada no se aplica y lo
dice; que un rack que guarda dos topes no deja vincular sus casillas; que un rack que nunca eligió vistas sigue sin guardarlas; y que el
editor clásico no vincula estos campos.

## 4. Resultado

| Caso | Qué | Bien | Mal | Nota |
|---|---|---|---|---|
| OV-01 | Crear las variables | | | |
| OV-02 | Las cotas de una sola vista | | | |
| OV-03 | La variable cambia el rack dibujado | | | |
| OV-04 | El tope de una celda | | | |
| OV-05 | Lo que no cambia una casilla vinculada | | | |
| OV-06 | La variable pone el tope | | | |
| OV-07 | Quitar los topes se lleva el vínculo de la casilla | | | |
