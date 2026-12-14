# I-74 Lote 08: guía de la Owner Validation

- **Candidato:** `3e3d123e51a0da092dc28285be03aa0d668fc3f7` (sustituye a `19cba596`: corrige el nombre de la frontal de OV-06).
- **Qué se prueba:** que hay variables de número, y que seis campos del Selectivo se vinculan a una de ellas (`=NOMBRE` o una fórmula): la
  escala de texto, las tarimas por nivel, la cantidad de parrillas por nivel, los fondos, los frentes y los niveles. Los tres últimos son
  conteos: al cambiar la variable, el rack crece o encoge como si se escribiera el número en su campo. Son ocho casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Antes:** los Lotes 02 a 07 tienen su propia validación. Este DLL los incluye, pero esta guía no los sustituye.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido de la sesión:** el 2026-12-14 la sesión recorrió los ocho casos en su propio AutoCAD con el DLL de `19cba596`, por orden
  del Owner ([contrato §8.1](../../initiatives/I-74-L08-numeros-y-conteos.md)). No es la Owner Validation. Esta guía ya lleva corregido
  lo que allí se vio, y el Candidato nuevo corrige lo único que falló: el nombre de la frontal ([contrato §8.2](../../initiatives/I-74-L08-numeros-y-conteos.md)).
  La sesión comprobó ese arreglo en AutoCAD con el DLL de este Candidato ([contrato §8.3](../../initiatives/I-74-L08-numeros-y-conteos.md)).

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l08-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si pregunta, «Load Once». Si ya tenías cargado
   otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `015C55834411E7F274A36EBA894549BD8F56FB3AAE029E82B0E6EE0F821B5A56`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los **gestos que se repiten** (Nuevo rack, Insertar 2 vistas, Cerrar, Abrir y BOM) son los del §3 de la
[guía del Lote 03](I-74-L03-ov-guide.md). Lo nuevo:

- **Crear una variable de número.** «Variables» › «Nueva variable de número». Escribe el «Nombre» y pulsa Enter; en «Valor o fórmula»
  escribe el número y pulsa Enter. «Actualizar».
- **Cambiar su valor** (por ejemplo `FR = 2`). Primero **Cerrar** los editores de los racks del dibujo. «Variables» › «Volver a leer del
  dibujo». Elige la variable, escribe el valor nuevo en «Valor o fórmula», Enter y «Actualizar».
- **Vincular un campo.** En el campo escribe `=FR` (o lo que diga el paso) y pulsa Enter, como una medida.
- **Desvincular.** El botón de desvincular del campo; el campo se queda con el número que tiene.

## 2. Casos

### OV-01. Crear variables de número
1. **Crear una variable de número** por cada fila, con su valor: `ESC` = 2, `TAR` = 3, `FR` = 3, `NIV` = 5, `FON` = 2 y `PAR` = 1.
2. «Nueva variable» (la de siempre, de longitud). Nombre `L`; en «Valor o fórmula» escribe `=FR*44` y pulsa Enter.
3. **Crear una variable de número** llamada `X` con `=FR*2`. «Actualizar».

Debe verse: en la lista, `FR` vale «3», sin «in»; `L` vale «132 in»; `X` vale «6». Al elegir `FR`, la ayuda bajo «Valor o fórmula» dice
«Un número, sin unidad, o «=» y una fórmula. …». La página no muestra el tipo en otro sitio.
Está mal si: una variable de número sale con «in», o la fórmula que mezcla `FR` con pulgadas no se acepta.

### OV-02. La escala de texto
1. **Nuevo rack** `S`. En «Rack» › «Poste y anotaciones», en «Escala de texto», escribe `=ESC` y pulsa Enter. Marca también
   «Numerar frentes»: con los valores por defecto el rack no lleva ningún texto, y sin textos no hay tamaño que mirar.
2. En el mismo campo escribe `=L` y pulsa Enter. Pulsa Esc.
3. **Insertar 2 vistas**. **Cerrar**.

Debe verse: en el 1 el campo muestra `=ESC` y «En vigor: 2». En el 2 sale «Esa variable es de otro tipo: este campo solo se vincula a una
de la lista. En una fórmula sí se combinan números y longitudes.» y el campo vuelve a `=ESC`. En el dibujo, los números de frente de `S`
miden 12 in de alto: el doble de los 6 in de la escala 1.
Está mal si: `=L` se acepta, o los textos salen del tamaño de siempre.

### OV-03. Tarimas por nivel
1. **Abrir** `S`. En «Rack» › «Lo esencial», en «Tarimas por nivel», escribe `=TAR` y pulsa Enter.
2. «Matriz» › clic en una celda cualquiera y mira su «Tarimas por nivel».
3. «Actualizar». **Cerrar**. Mira la frontal y el BOM.

Debe verse: todas las celdas toman 3 tarimas por nivel; el campo de la celda muestra `=TAR`. Los largueros se alargan para las 3 tarimas
(de 96 a 142 in), en la frontal y en el BOM.
Está mal si: alguna celda se queda con 2, o el larguero no cambia.

### OV-04. Frentes y niveles
1. **Abrir** `S`. En «Lo esencial», en «Frentes (bahías)», escribe `=FR` y pulsa Enter. Después, en «Niveles», escribe `=NIV` y pulsa Enter.
2. Mira la matriz. «Actualizar». **Cerrar**.

Debe verse: la matriz pasa a 3 frentes; el frente nuevo F3 es copia de F2 (mismas tarimas y alturas), y todos los frentes quedan con 5
niveles. Lo nuevo nace sin vínculos: las celdas de F3 llevan un 3 escrito, no `=TAR`, y por eso «Lo esencial» › «Tarimas por nivel»
pasa a «Varía: hay valores con una variable o una fórmula». En el dibujo, las dos vistas de `S` salen con 3 frentes de 5 niveles.
Está mal si: el frente nuevo sale vacío o distinto de F2, o el dibujo no cambia.

### OV-05. La variable cambia la forma del rack dibujado
1. **Cambiar su valor**: `FR = 2`. Después de «Actualizar», lee el mensaje de la página. Mira las dos vistas de `S`.
2. **Cambiar su valor**: `FR = 4`. Lee el mensaje. Mira las dos vistas.

Debe verse: en el 1 el mensaje termina con «S: Cambia su estructura: pasa de 3 frentes a 2 frentes. Lo que se quita se va con sus
vínculos y con sus vistas colocadas.», y las dos vistas quedan con 2 frentes. En el 2 termina con «Lo nuevo es copia de lo que ya había, sin vínculos.», y las dos
vistas quedan con 4 frentes; los dos nuevos son copia de F2, con 5 niveles.
Está mal si: `S` no cambia de forma, cambia una sola vista, o el aviso no lo dice.

### OV-06. Fondos
1. **Abrir** `S`. En «Lo esencial», en «Fondos», escribe `=FON` y pulsa Enter.
2. Mira las filas de los fondos. En «Fondo 2: frentes» escribe `=X` y pulsa Enter.
3. «Actualizar». **Cerrar**.
4. **Abrir** `S`. «Insertar vista…»: el panel sale sin nada marcado; marca solo «Frontal · fondo 2». «Insertar 1 vista» y haz clic en un
   sitio libre del dibujo. **Cerrar**.
5. **Cambiar su valor**: `FON = 1`. Lee el mensaje y mira el dibujo.

Debe verse: en el 1 el rack pasa a 2 fondos, y el fondo 2 es copia del fondo 1. En el 2 el fondo 2 pasa a 8 frentes (`X` = `FR*2` = 8) y
el fondo 1 se queda con 4. En el 3, `S` sale en el dibujo con los dos fondos. En el 5 el mensaje termina con «S: Cambia su estructura: pasa
de 2 fondos a 1 fondo. Lo que se quita se va con sus vínculos y con sus vistas colocadas.»; la vista del fondo 2 desaparece del dibujo, y
las demás vistas de `S` quedan con un fondo. El nombre de la frontal (selecciónala y míralo en «Propiedades») es «S - frente F1» después
del 3, y vuelve a ser «S» después del 5.
Está mal si: el fondo 2 sale vacío o distinto del fondo 1, cambiar el fondo 2 cambia también el fondo 1, en el 5 sale «La operación se
cancela», la vista del fondo 2 se queda en el dibujo, o tras el 5 la frontal sigue llamándose «S - frente F1».

### OV-07. Parrillas por nivel
1. **Abrir** `S`. «Extremos y seguridad» › pulsa la tarjeta «Parrillas»; en «Variante y medidas», en «Variante», elige «Parrilla» (sin
   variante no sale la cantidad). En «Cantidad por nivel» escribe `=PAR` y pulsa Enter.
2. En el mismo campo escribe `=TAR*10` y pulsa Enter. Pulsa Esc.
3. Desvincula el campo y bórralo (vacío) y pulsa Enter. «Actualizar». **Cerrar**.

Debe verse: al elegir la variante, «En el dibujo: 48 parrillas, en 16 de 16 celdas con larguero.»; con `=PAR`, «En vigor: 1» y 16
parrillas. En el 2 sale «No caben 30 por nivel en …» con las celdas, y con Esc el campo vuelve a `=PAR`. En el 3 vuelve a «las que
quepan», como siempre: 48 en la frontal.
Está mal si: `=TAR*10` se acepta, o el campo vacío no vuelve a «las que quepan».

### OV-08. Lo que un conteo no admite
1. **Abrir** `S`. En «Frentes (bahías)» escribe, una cada vez y pulsando Enter: `=L`, `=FR/8`. En «Fondos» escribe `=FR*2`.
2. Pulsa Esc en «Fondos»; haz clic en «Frentes (bahías)» y pulsa Esc otra vez: cada Esc cancela solo el campo en el que estás. **Cerrar**.
3. En «Variables», «Más…» › «Abrir el menú clásico (RACKMENU), con la ventana clásica de Variables». En el menú clásico, «Variables de
   proyecto (ventana clásica)». Elige `FR` en la lista y cierra la ventana sin cambiar nada.

Debe verse, en el 1: con `=L`, «Esa variable es de otro tipo: este campo solo se vincula a una de la lista. En una fórmula sí se combinan
números y longitudes.»; con `=FR/8`, «La fórmula no da un número de frentes del fondo 1 válido: debe ser un entero mayor o igual que 1.»; con `=FR*2`
en «Fondos», «La fórmula no da un número de fondos válido: debe ser un entero de 1 a 4.». Nada cambia en la matriz. La ventana clásica abre y muestra `FR`; al elegirla dice
«Valor evaluado: 4. Es una variable de número: se cambia en la ventana RackCad, en «Variables».». No crea variables de número ni las
cambia (ADR-0052).
Está mal si: alguno se acepta, o la ventana clásica no abre.

## 3. Lo que no recorre esta guía

Las pruebas automáticas cubren los niveles de un solo frente desde la matriz; los frentes que bajan desde un vínculo y se llevan los
vínculos de lo que quitan; el orden de los conteos (primero los fondos, después los frentes de cada fondo y al final los niveles); una
plantilla con un conteo vinculado, que abre con la forma que dice su variable; que el guardado vuelve a comprobar un rack que cambió de
forma; que un cambio de estructura por variable que deja un frente partido sin sitio para sus tramos se rehúsa sin escribir nada, como en
la ventana; que si el cambio quitaría todas las vistas de un rack se cancela; que un dibujo viejo con 5 fondos abre como siempre; que un
número no vincula una medida en pulgadas ni una longitud un conteo; y que la escala, las tarimas y las parrillas rechazan lo que su campo
rechaza.

## 4. Resultado

| Caso | Qué | Bien | Mal | Nota |
|---|---|---|---|---|
| OV-01 | Crear variables de número | | | |
| OV-02 | La escala de texto | | | |
| OV-03 | Tarimas por nivel | | | |
| OV-04 | Frentes y niveles | | | |
| OV-05 | La variable cambia la forma del rack dibujado | | | |
| OV-06 | Fondos | | | |
| OV-07 | Parrillas por nivel | | | |
| OV-08 | Lo que un conteo no admite | | | |
