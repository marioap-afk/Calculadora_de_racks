# I-74 Lote 04: guía de la Owner Validation

- **Candidato:** `958ca0105f33c1b8348027e3adf58c349876b57f` (antes `922308c3`).
- **Qué se prueba:** que cada fondo, frente, celda y poste puede seguir su propia variable o fórmula, y también el ancho de la parrilla. Son diez casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL.
- **Antes:** los Lotes 02 y 03 tienen su propia validación. Este DLL los incluye, pero esta guía no los sustituye.
- **Orden:** haz los casos en este orden. Cada uno usa los racks y los valores que dejó el anterior.
- **Números:** salen del propio código y del catálogo real. Los textos entre «» son los de la ventana.
- **Corregida el 2026-12-12:** la sesión recorrió los diez casos en AutoCAD ([contrato §8.1](../../initiatives/I-74-L04-vinculos-por-elemento.md)) y solo cambió OV-10, que prometía algo que el programa no hace. Ese recorrido no es la Owner Validation.
- **Actualizada el 2026-12-13:** nuevo Candidato y nuevo DLL, con los cuatro avisos de ese recorrido corregidos ([contrato §8.2](../../initiatives/I-74-L04-vinculos-por-elemento.md)). Cambian lo que debe verse en OV-07 y los pasos 2 a 4 de OV-10.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l04-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si pregunta, «Load Once». Si ya tenías cargado otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `27DA4F4EBE1BE7E2BF64410447FB48913495E686F3103711942DE1E8A755BC1B`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.
3. En «Variables» crea cinco y pulsa «Actualizar» una sola vez: `TAR` = 42 (ancho de tarima), `CLA` = 80 (claro), `FON` = 48 (profundidad), `SEP` = 10 (separación) y `PAR` = 40 (parrilla).

Los **gestos que se repiten** (Crear variable, Poner X = …, Nuevo rack, Vincular, Insertar 2 vistas, Cerrar, Abrir y BOM) son los del §3 de la [guía del Lote 03](I-74-L03-ov-guide.md).
Lo nuevo: **vincular** funciona igual en las cajas de la tabla «Fondos», del inspector de «Matriz» y de la tabla «Postes y cabeceras».

Los decimales se escriben con punto (`42.5`): con coma, el campo lo rechaza y lo dice.

Un rack nuevo trae 2 frentes, 4 niveles, 1 fondo, tarima de 42 × 60 × 48 y largueros de 96 in.

## 2. Casos

### OV-01. Todo el rack con una variable
1. **Nuevo rack** `A`. «Rack» › «Tarima»: vincula «Ancho» a `=TAR`. **Insertar 2 vistas**. **Cerrar**. **BOM de A**.
2. **Poner TAR = 44**. Mira las dos vistas. **BOM de A**. En «Variables», elige `TAR` y mira qué racks la usan.

Debe verse: los 12 largueros pasan de 96 a 100 in y las dos vistas se ensanchan. La lista dice «A · Ancho de tarima (8 celdas)».
Está mal si: cambia una sola vista, o algún larguero sigue en 96.

### OV-02. Una sola celda
1. **Abrir** `A`. «Matriz» › clic en la celda F1 · N3. «Claro debajo»: vincula a `=CLA`. «Actualizar». **Cerrar**. Mira la frontal.
2. **Poner CLA = 90**. Mira la frontal.

Debe verse: con 80, en F1 suben 10 in el larguero de N3 y el de encima; F2 no se mueve. Con 90 suben otras 10. En «Variables», `CLA` dice «A · Claro debajo de F1 · N3 del fondo 1».
Está mal si: se mueve F2, o no se mueve nada.

### OV-03. Varias celdas, «Varía» y desvincular
Antes: `TAR` 44.
1. **Abrir** `A`. «Matriz» › clic en F2 · N2. «Ancho de tarima»: escribe 50 y Enter. Esa celda deja de seguir a `TAR`.
2. Con F2 · N2 elegida, Ctrl+clic en F2 · N3. Mira «Ancho de tarima». Pulsa «Desvincular» debajo.
3. «Actualizar». **Cerrar**. **Poner TAR = 42**. **BOM de A**.

Debe verse: en el paso 2, la caja vacía y «Varía: hay valores con una variable o una fórmula». Al desvincular, N2 se queda con 50 y N3 con 44. Con `TAR` 42, los 6 largueros de F1 vuelven a 96 y los 6 de F2 miden 112, porque manda la tarima de 50.
Está mal si: al desvincular las dos celdas quedan iguales, o F2 sigue a `TAR`.

### OV-04. Fondos: profundidad y separación
1. **Nuevo rack** `B`. «Fondos»: 2 y Enter. En la tabla «Fondos»: en el Fondo 2, «Profundidad de tarima» `=FON`; en el Fondo 1, «Separación al siguiente» `=SEP`.
2. Inserta la frontal de un fondo y la planta. **Cerrar**.
3. **Poner FON = 44**: mira la planta. **Poner SEP = 14**: mira la planta. **BOM de B**.

Debe verse: con `FON`, solo el fondo 2 se hace menos profundo, y su cabecera pasa a 38 in (tarima − 6) sin tocarla. Con `SEP`, los fondos se separan y los separadores miden 14.
Está mal si: cambia el fondo 1, o la separación no se mueve.

### OV-05. Un fondo que se quita y vuelve
1. **Abrir** `B`. «Fondos»: 1 y Enter. Después 2 y Enter. Mira la fila del Fondo 2 y la separación.
2. «Actualizar». **Cerrar**. En «Variables», elige `FON`.

Debe verse: el fondo 2 vuelve con números (48 de profundidad y 12 de separación), sin variable. `FON` dice «Ningún rack la usa todavía.».
Está mal si: el fondo nuevo nace siguiendo a una variable.

### OV-06. Altura de un frente y peralte de un poste
Antes: `CLA` 90, `TAR` 42.
1. **Abrir** `A`. «Matriz» › cabecera de columna «F1». «Altura manual de cabecera»: `=CLA * 3.5`. Debajo sale «Fórmula» y «En vigor: 315 in».
2. «Avanzado» › poste P2 › «Peralte propio»: `=TAR / 10.5`. Sale «En vigor: 4 in». «Actualizar».
3. Todavía en «Avanzado», «Aplicar a todos». Mira P2. Arriba, «Descartar». Vuelve a mirar P2. **Cerrar**.
4. **Poner CLA = 80**. Mira la frontal.

Debe verse: P1 y P2 llegan a 315 in y P3 no. «Aplicar a todos» quita el peralte propio y su fórmula; «Descartar» los recupera. Con `CLA` 80, los dos postes bajan a 280.
Está mal si: P3 cambia de altura, o «Descartar» no recupera la fórmula.

### OV-07. Medio frente que deja de caber
1. **Nuevo rack** `C`. «Rack»: «Ancho» `=TAR`. «Matriz» › «F1» › «Medio frente» › «Partir el frente»; tramo 1 = 90; «Aplicar tramos». **Insertar 2 vistas**.
2. «Rack» › «Ancho»: escribe `=TAR - 2` y Enter. Lee el motivo y pulsa Esc. **Cerrar**.
3. **Poner TAR = 40**. Lee el motivo. Deja `TAR` en 42.

Debe verse: en el 2, en rojo, «No se aplicó el ancho de tarima de 40 in en 8 celdas: el medio frente de F1 dejaría de caber, …». En el 3, el mismo motivo
empezando por «El rack «C» no admite…», y «No se escribió nada» una sola vez.
Está mal si: el dibujo cambia, el motivo no nombra F1, o sale un código largo de letras y números en lugar del nombre del rack.

### OV-08. Ancho de la parrilla
1. **Abrir** `C`. «Extremos y seguridad» › tarjeta «Parrillas» › «Variante»: «Parrilla». «Cantidad por nivel»: 2. «Ancho de cada parrilla»: `=PAR`. «Actualizar». **Cerrar**. Mira la frontal.
2. **Poner PAR = 36**: mira la frontal. **Poner PAR = 60**: lee el motivo y deja `PAR` en 36.

Debe verse: con 36, las parrillas se estrechan. Con 60, «… No caben 2 por nivel en …» y no se escribe nada: es la misma regla que si escribieras 60 a mano.
Está mal si: se escribe 60, o el motivo no dice dónde no caben.

### OV-09. El editor clásico no rompe los vínculos
1. `RACKEDITAR` sobre `A`. Sin tocar nada, «Actualizar». Después **Abrir** `A` en la ventana: «Matriz» › F1 · N3 y «Claro debajo». **Cerrar**.
2. `RACKEDITAR` sobre `A`. Clic en la celda F1 · N2, «Frente tarima (in)» = 60, «Celda» y «Actualizar». Lee la línea de órdenes.

Debe verse: en el 1, la celda sigue con `CLA`. En el 2 no se escribe: el motivo nombra el ancho de tarima de esa celda y pide editar el rack en la ventana RackCad.
Está mal si: se pierde un vínculo en el 1, o el 2 cambia el dibujo.

### OV-10. Duplicar, y la variable que desaparece
1. `RACKDUPLICAR` sobre la frontal de `A` y coloca la copia; Enter para terminar. Sale `A - copia`. En «Variables», vuelve a leer del dibujo y elige `CLA`: salen los dos racks.
2. Lee «Racks que la usan» y el texto que hay debajo de los botones. Intenta pulsar «Desvincular todos y eliminar…».
3. **Abrir** `A`. «Matriz» › «F1» › «Altura manual de cabecera»: «Desvincular» (queda 280). «Actualizar». **Cerrar**. Lo mismo en `A - copia`.
4. En «Variables», «Más…» › «Volver a leer del dibujo» y elige `CLA`. «Desvincular todos y eliminar…» › «Desvincular y eliminar», y «Actualizar».
5. **Abrir** `A` y después `A - copia`. Mira F1 · N3 y la altura manual de F1. **Cerrar**.

Debe verse: la copia nace con todos sus vínculos. En el 2, cada rack nombra su altura manual con «(en una fórmula)»; «Desvincular todos y eliminar…» está
apagado, y debajo dice que `A` y `A - copia` usan `CLA` dentro de una fórmula y que hay que desvincular antes ese campo en cada rack. No poder eliminar
de una vez una variable que entra en una fórmula es una regla anterior a este lote. En el 4 se elimina: los dos racks se quedan con 80 y 280 como números, y el dibujo no cambia.
Está mal si: en el 2 se puede pulsar «Desvincular todos y eliminar…», cambia el dibujo, o alguno de los dos no abre.

## 3. Resultado

| Caso | Qué | Bien | Mal | Nota |
|---|---|---|---|---|
| OV-01 | Todo el rack con una variable | | | |
| OV-02 | Una sola celda | | | |
| OV-03 | Varias celdas, «Varía» y desvincular | | | |
| OV-04 | Fondos: profundidad y separación | | | |
| OV-05 | Un fondo que se quita y vuelve | | | |
| OV-06 | Altura de un frente y peralte de un poste | | | |
| OV-07 | Medio frente que deja de caber | | | |
| OV-08 | Ancho de la parrilla | | | |
| OV-09 | Editor clásico | | | |
| OV-10 | Duplicar, y la variable que desaparece | | | |
