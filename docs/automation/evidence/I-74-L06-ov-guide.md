# I-74 Lote 06: guía de la Owner Validation

- **Candidato:** `137f4ca601bc2f36caacc9921f5f9adb1af0e750`.
- **Qué se prueba:** que hay variables Sí/No, y que nueve casillas del Selectivo se pueden vincular a una de ellas por su nombre
  (`=NOMBRE`): mientras la variable las gobierna, la casilla dice lo que dice la variable, no se cambia a mano y el rack dibujado la sigue.
  Son siete casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Antes:** los Lotes 02 a 05 tienen su propia validación. Este DLL los incluye, pero esta guía no los sustituye.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido de la sesión:** la sesión recorrió los siete casos el 2026-12-15 en su propio AutoCAD, con el DLL del Lote 13, que
  contiene este Candidato (un smoke, no la Owner Validation): los siete bien ([contrato §8.1](../../initiatives/I-74-L06-variables-si-no.md)).

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l06-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si pregunta, «Load Once». Si ya tenías cargado
   otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `2F48455F97B7EC1553F2923D619176D4C5D4086163110BCDC3C544094CC10591`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los **gestos que se repiten** (Nuevo rack, Vincular, Insertar 2 vistas, Cerrar, Abrir y BOM) son los del §3 de la
[guía del Lote 03](I-74-L03-ov-guide.md). Lo nuevo:

- **Crear una variable Sí/No.** «Variables» › «Nueva variable Sí/No». Escribe el «Nombre» y pulsa Enter. Debajo sale la casilla «Sí»,
  marcada: déjala marcada para Sí o quítale la marca para No. «Actualizar».
- **Poner PLACA = No** (o Sí). Primero **Cerrar** los editores de los racks del dibujo. «Variables» › «Volver a leer del dibujo». Elige
  la variable, quita o pon la marca de «Sí» y pulsa «Actualizar».
- **Las casillas del rack** están en la pestaña «Rack», en «Poste y anotaciones» (pulsa el título para abrirlo). A la derecha de cada
  casilla sale su campo «Variable Sí/No».
- **Vincular una casilla.** En su campo «Variable Sí/No» selecciona el texto, escribe `=PLACA` (o lo que diga el paso) y pulsa Enter.

## 2. Casos

### OV-01. Crear variables Sí/No
1. **Crear una variable Sí/No** `PLACA` y quítale la marca (No). **Crear una variable Sí/No** `PISO` y déjala en Sí. «Actualizar».
2. «Nueva variable» (la de siempre). Nombre `X`; en «Valor o fórmula» escribe `=PLACA + 1` y pulsa Enter. Después pulsa «Descartar».

Debe verse: en la lista, `PLACA` vale «No» y `PISO` vale «Sí», sin «in». En el 2 sale «PLACA» es una variable Sí/No: no entra en una
fórmula. y `X` no se guarda.
Está mal si: una Sí/No sale con un número o con «in», o `X` se guarda.

### OV-02. Vincular «Dibujar placa base»
1. **Nuevo rack** `S`. En «Rack» › «Poste y anotaciones», «Dibujar placa base» está marcada y su campo dice «Sí».
2. **Vincular** ese campo a `=PLACA`. Haz clic en la casilla.
3. **Insertar 2 vistas**. **Cerrar**.

Debe verse: al vincular, la casilla se desmarca y se pone gris; el campo muestra `=PLACA` y «En vigor: No». El clic no la cambia. En el
dibujo, `S` sale sin placas base.
Está mal si: la casilla sigue marcada, se puede cambiar a mano, o el dibujo trae placas base.

### OV-03. La variable cambia el rack dibujado
1. **Poner PLACA = Sí**. Mira las dos vistas de `S`.
2. En «Variables», elige `PLACA` y mira qué racks la usan.

Debe verse: las dos vistas de `S` dibujan las placas base. La lista dice «S · Dibujar placa base». El BOM no cambia: cuenta las placas base
siempre; la casilla solo decide si se dibujan.
Está mal si: `S` no cambia, o cambia una sola vista.

### OV-04. Desvincular
1. **Abrir** `S`. En el campo de «Dibujar placa base» escribe `No` y pulsa Enter. Haz clic en la casilla dos veces.
2. «Actualizar». **Cerrar**. **Poner PLACA = No**. Mira `S`.

Debe verse: al escribir `No` la casilla se desmarca y vuelve a cambiarse a mano. Tras el 2, `S` queda con la placa base como la dejaste
y no cambia al poner `PLACA` en No: ya no la sigue.
Está mal si: la casilla sigue gris, o `S` sigue a `PLACA`.

### OV-05. «Larguero a piso» de un frente
1. **Abrir** `S`. «Matriz» › clic en la celda F1 · N1. A la derecha de «Larguero a piso en N1» sale su campo «Variable Sí/No».
2. **Vincular** ese campo a `=PISO`. Haz clic en la casilla.
3. Clic en la celda F2 · N1 y mira la casilla. «Actualizar». **Cerrar**. Mira la frontal.

Debe verse: en el 2 la casilla se marca y se pone gris, y el clic no la cambia. F2 sigue sin larguero a piso y su casilla se cambia a mano.
En la frontal, solo F1 lleva larguero a piso.
Está mal si: F2 también lo lleva, o la casilla de F1 se cambia a mano.

### OV-06. Topes y parrillas
1. **Abrir** `S`. «Extremos y seguridad» › tarjeta «Parrillas» (pulsa su cabecera). A la derecha, «Variante»: la primera de la lista.
2. Debajo de «Dibujar en la frontal» sale su campo «Variable Sí/No»: **vincúlalo** a `=PLACA`. Mira la casilla.
3. Haz lo mismo con la tarjeta «Topes» y «Dibujar también en la frontal», con `=PISO`. «Actualizar». **Cerrar**. Mira la frontal.

Debe verse: la casilla de la parrilla se desmarca (`PLACA` es No), se pone gris y dice «La gobierna su variable Sí/No: cámbiala en su
campo, o desvincúlala.». La del tope se marca y también queda gris. En la frontal hay topes y no parrillas.
Está mal si: alguna casilla se cambia a mano mientras está vinculada, o el dibujo no hace caso a la variable.

### OV-07. Lo que un sí/no no admite
1. **Abrir** `S`. En el campo de «Mostrar tarimas» escribe, una cada vez y pulsando Enter: `1`, `=PLACA + 0`, `=TAR`.
2. Pulsa Esc. **Cerrar**.
3. En «Variables», «Más…» › «Abrir el menú clásico (RACKMENU), con la ventana clásica de Variables». Elige `PLACA` en la lista y cierra la
   ventana sin cambiar nada.

Debe verse, en el 1: «Escribe Sí, No o el nombre de una variable Sí/No con «=».», después «Un sí/no solo se vincula a una variable Sí/No:
escribe «=» y su nombre, o elígela en la lista.», y con `=TAR` «Ese nombre no es de una variable Sí/No del dibujo: elige una de la lista.»
(aunque no exista `TAR`). En el 2 el campo vuelve a lo que tenía. La ventana clásica abre y muestra `PLACA` con su tipo, `Boolean`; al elegirla
dice «Valor: No. Es una variable Sí/No: se cambia en la ventana RackCad, en «Variables».». No crea variables Sí/No ni las cambia (ADR-0052).
Está mal si: alguno de los tres se acepta, o la ventana clásica no abre.

## 3. Lo que no recorre esta guía

Las pruebas automáticas cubren las otras casillas del rack («Numerar frentes», «Numerar niveles», «Colocar nombre de rack», «Mostrar
tarimas») y «Dibujar en la lateral» de las parrillas, que funcionan igual; un rack guardado con una fórmula en un sí/no (no abre y dice
por qué); una plantilla con un sí/no vinculado cuyo dibujo no tiene la variable, o la tiene con otro valor; varios frentes con distinto
valor («Varía»); y que una Sí/No no tiene fórmula ni puede pasar a valer otra cosa que Sí o No, tampoco desde la ventana clásica.

## 4. Resultado

| Caso | Qué | Bien | Mal | Nota |
|---|---|---|---|---|
| OV-01 | Crear variables Sí/No | | | |
| OV-02 | Vincular «Dibujar placa base» | | | |
| OV-03 | La variable cambia el rack dibujado | | | |
| OV-04 | Desvincular | | | |
| OV-05 | «Larguero a piso» de un frente | | | |
| OV-06 | Topes y parrillas | | | |
| OV-07 | Lo que un sí/no no admite | | | |
