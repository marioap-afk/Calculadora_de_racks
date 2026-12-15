# I-74 Lote 13: guía de la Owner Validation

- **Candidato:** `cf0a333c97dc6720b8a469992172fe60df7d7300` (sustituye a `23359fa9`, que sustituyó a `af2ec5e4` y a `70e214b0`).
- **Qué se prueba:** que el peralte del larguero de cada celda del Selectivo se vincula a una variable de longitud. Mientras la variable lo
  gobierna, su lista no se cambia a mano. Como a mano, el larguero de la celda (y su trasero propio) tiene que admitir ese peralte en el
  catálogo; lo que no lo admite se rehúsa con el motivo. La lista «Larguero» solo cambia a uno que lo admite. Y que una variable no cambia
  lo que da una plantilla de frente (I-76). Son nueve casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Antes:** los Lotes 02 a 12 tienen su propia validación. Este DLL los incluye, pero esta guía no los sustituye.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido de la sesión:** la sesión recorrió los ocho casos el 2026-12-15 en su propio AutoCAD (un smoke, no la Owner Validation).
  En OV-05 la lista «Larguero» se quedaba mostrando el larguero rehusado; está corregido en este Candidato. La guía se precisó en OV-02 y
  OV-07 ([contrato §8.4](../../initiatives/I-74-L13-peralte-del-larguero.md)). Los smokes de los Lotes 06, 07, 09, 10 y 11 encontraron
  tres fallos de la ventana, también corregidos aquí: «Comprobar» de «Variables» no veía lo que «Actualizar» rehúsa; «Poste» no tenía su
  campo de variable; y el tipo de una variable no salía ([contrato §8.5](../../initiatives/I-74-L13-peralte-del-larguero.md)). De paso, el
  campo de la variable del peralte de todo el rack sale ahora junto a su lista, en «Larguero y holguras».
- **Cambio del Candidato nuevo:** las variables respetan las plantillas de frente y de nivel
  ([contrato §8.6](../../initiatives/I-74-L13-peralte-del-larguero.md)). Lo prueba el caso OV-09, que la sesión todavía no ha recorrido en
  AutoCAD.

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l13-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si pregunta, «Load Once». Si ya tenías cargado
   otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `964489121DDD8CF70A5992B5713B85AB807BF9F5E21F946B1264E596B020BFB9`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los **gestos que se repiten** (Crear variable, Poner X = …, Nuevo rack, Vincular, Insertar, Cerrar, Abrir) son los del §3 de la
[guía del Lote 03](I-74-L03-ov-guide.md), y los de las variables de lista los de la [guía del Lote 07](I-74-L07-ov-guide.md). Lo nuevo:

- **El peralte del larguero de una celda.** En la matriz, haz clic en una celda que no sea N1 (por ejemplo F1 · N2). En el grupo del
  larguero salen «Peralte del larguero» y, debajo, su «Variable del peralte».

## 2. Casos

### OV-01. Crear las variables
1. **Crea dos variables de longitud**: `PERALTE` = 5.5 y `PERALTE7` = 7. **Crea una variable de lista** «Larguero» `TUBO` =
   `LARGUERO_TUBO_1_9_3_REMACHES`. «Actualizar».

Debe verse: las tres en la lista, con su valor.
Está mal si: alguna no se crea.

### OV-02. Vincular el peralte de una celda
1. **Nuevo rack** `T`. Haz clic en F1 · N2. En la «Variable del peralte» escribe `=PERALTE` y pulsa Enter.
2. **Insertar**. El editor se cierra solo.

Debe verse: en el 1, «Peralte del larguero» dice 5.5, en gris, y debajo «Lo decide su variable…». Las demás celdas conservan su peralte. En
el dibujo, el larguero de F1 · N2 tiene 5.5 in de peralte; los demás, el de siempre.
Está mal si: el peralte no cambia, o cambian otras celdas.

### OV-03. La lista no se cambia a mano
1. **Abrir** `T`. Haz clic en F1 · N2. Intenta elegir otro peralte en «Peralte del larguero».

Debe verse: la lista está en gris y no cambia.
Está mal si: deja elegir otro.

### OV-04. Un peralte que el larguero no admite se rehúsa
1. Haz clic en F1 · N3. En su «Variable del peralte» escribe `=PERALTE7` y pulsa Enter.

Debe verse: un aviso que nombra «Peralte del larguero de …» y dice que el larguero no admite un peralte de 7 in en el catálogo. El peralte
de F1 · N3 no cambia.
Está mal si: se acepta.

### OV-05. La lista «Larguero» respeta el peralte
1. Haz clic en F1 · N2. En «Larguero» elige el tubo 1.9".
2. En «Larguero» elige el larguero escalón con ángulo.

Debe verse: en el 1, un aviso que dice que una variable gobierna el peralte del larguero de esa celda y que ese larguero no admite un
peralte de 5.5 in; el larguero no cambia, y la lista vuelve a mostrar el de antes. En el 2, el larguero cambia y el peralte sigue en 5.5.
Está mal si: el 1 se acepta, la lista se queda mostrando el tubo, o en el 2 cambia el peralte.

### OV-06. La variable cambia el rack dibujado
1. **Cerrar** sin guardar el cambio del larguero (si pregunta, descarta). **Pon PERALTE = 6**. Mira el dibujo.

Debe verse: el larguero de F1 · N2 pasa a 6 in de peralte.
Está mal si: el cambio se rehúsa o el dibujo no cambia.

### OV-07. El cambio de variable que no se admite se rehúsa
1. **Pon PERALTE = 7**.

Debe verse: «Actualizar» se apaga y dice «Hay 1 valor no válido.». Pulsa «Comprobar»: el aviso nombra el «Peralte del larguero de …» y
el peralte de 7 in. Pulsa «Descartar»: `PERALTE` sigue en 6.
Está mal si: se acepta.

### OV-08. Un larguero de otra variable
1. **Abrir** `T`. Haz clic en F1 · N2. En la «Variable de lista» de debajo de «Larguero» escribe `=TUBO` y pulsa Enter.

Debe verse: un aviso que dice que el larguero «LARGUERO_TUBO_1_9_3_REMACHES» no admite un peralte de 6 in. El larguero no cambia.
Está mal si: se acepta.

### OV-09. Una variable no cambia lo que da una plantilla
1. **Crea una variable de longitud** `ANCHO` = 44. «Actualizar».
2. **Nuevo rack** `P`. En «Matriz», pulsa el frente F1 › en «Plantilla», «Hacer plantilla con este frente…» › «Frente A» › «Crear plantilla».
3. Haz clic en F1 · N2. En «Ancho de tarima» escribe `=ANCHO` y pulsa Enter.
4. Haz clic en F2 · N2 y haz lo mismo.

Debe verse: en el 3, un aviso empieza «Lo que da una plantilla de frente o de nivel no se cambia aquí…»; F1 conserva su marca «F» y su
tarima. En el 4, el «Ancho de tarima» de F2 · N2 pasa a 44.
Está mal si: F1 pierde la marca «F», o la celda de F2 no se puede vincular.

## 3. Lo que no recorre esta guía

Las pruebas automáticas cubren el peralte de todo el rack desde «Lo esencial»; un trasero propio que no admite el peralte; reparar un
vínculo roto del peralte (vuelve con uno que su larguero admite); el tope y la parrilla de las plantillas cuando una variable da el
larguero a piso, y dos plantillas que chocarían; que cambiar el tipo de cabecera no toca un peralte vinculado que el
larguero nuevo no admite; y que una celda que se va se lleva su vínculo.

## 4. Resultado

Escribe en el chat «OV del Lote 13: pass» o, si algo falló, el caso y lo que salió.
