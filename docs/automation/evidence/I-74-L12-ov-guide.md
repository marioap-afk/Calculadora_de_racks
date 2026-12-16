# I-74 Lote 12: guía de la Owner Validation

- **Candidato:** `961564256d9ae62fec0558afe46c54f468df53ec`.
- **Qué se prueba:** que el larguero trasero de cada celda del Selectivo (I-75) se vincula a una variable de la lista «Larguero». Mientras la
  variable lo gobierna, su lista no se cambia a mano. Como a mano, el trasero tiene que casar con el larguero de adelante (ménsula y
  peralte); lo que no casa se rehúsa con el motivo. Son siete casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Antes:** los Lotes 02 a 11 tienen su propia validación. Este DLL los incluye, pero esta guía no los sustituye.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido de la sesión:** la sesión recorrió los siete casos el 2026-12-15 en su propio AutoCAD, con el DLL del Lote 13, que
  contiene este Candidato (un smoke, no la Owner Validation): los siete bien; la guía se precisó en OV-06
  ([contrato §8.4](../../initiatives/I-74-L12-larguero-trasero.md)).

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l12-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si pregunta, «Load Once». Si ya tenías cargado
   otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `8EE76A743305DEBD77A4E0CD2033B0E670D57DC1C01FF7B4D7048D273C9C5983`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los **gestos que se repiten** (Nuevo rack, Cerrar, Abrir, Insertar) son los del §3 de la [guía del Lote 03](I-74-L03-ov-guide.md), y los
de las variables de lista (crearlas, cambiarlas, vincular una lista) los de la [guía del Lote 07](I-74-L07-ov-guide.md). Lo nuevo:

- **El larguero trasero de una celda.** En la matriz, haz clic en una celda que no sea N1 (por ejemplo F1 · N2). En el grupo del larguero
  salen «Larguero», su «Variable de lista», «Larguero trasero» y, debajo, su propia «Variable de lista».
- **Insertar con la lateral de P1.** «Insertar en el dibujo…». Deja marcada «Poste 1» e inserta. La lateral de P1 muestra el larguero de
  adelante y el de atrás de cada nivel.

## 2. Casos

### OV-01. Crear las variables
1. **Crea una variable de lista** «Larguero» `TRASERO` = `LARGUERO_ESCALON_CON_ANGULO_3_REMACHES`. **Crea otra** `TUBO` =
   `LARGUERO_TUBO_1_9_3_REMACHES`. «Actualizar».

Debe verse: las dos en la lista, con su larguero.
Está mal si: alguna no se crea.

### OV-02. Vincular el larguero trasero
1. **Nuevo rack** `T`. Haz clic en F1 · N2. En la «Variable de lista» de debajo de «Larguero trasero» escribe `=TRASERO` y pulsa Enter.
2. **Insertar con la lateral de P1**. **Cerrar**.

Debe verse: en el 1, «Larguero trasero» dice el larguero escalón con ángulo, en gris, y debajo «Lo decide su variable de lista…». El
«Larguero» de adelante no cambia. En la lateral de P1, el nivel N2 lleva atrás el larguero con ángulo; los demás niveles, el de siempre.
Está mal si: el trasero no cambia, cambia el de adelante, o cambian otros niveles.

### OV-03. La lista no se cambia a mano
1. **Abrir** `T`. Haz clic en F1 · N2. Intenta elegir otro larguero en «Larguero trasero».

Debe verse: la lista está en gris y no cambia.
Está mal si: deja elegir otro.

### OV-04. Uno que no casa se rehúsa
1. Haz clic en F1 · N3. En la «Variable de lista» de «Larguero trasero» escribe `=TUBO` y pulsa Enter.

Debe verse: un aviso que nombra «Larguero trasero de …» y dice que el larguero trasero «LARGUERO_TUBO_1_9_3_REMACHES» no admite el peralte
de la celda. La celda sigue «Igual que el delantero».
Está mal si: se acepta.

### OV-05. La variable cambia el rack dibujado
1. **Cerrar**. **Pon TRASERO** = el larguero de adelante de F1 · N2 (el que dice su lista «Larguero»). Mira la lateral de P1.

Debe verse: el nivel N2 lleva atrás el mismo larguero que adelante.
Está mal si: el cambio se rehúsa o el dibujo no cambia.

### OV-06. El cambio de variable que no casa se rehúsa
1. **Pon TRASERO** = `LARGUERO_TUBO_1_9_3_REMACHES`.

Debe verse: «Actualizar» se apaga y dice «Hay 1 valor no válido.». Pulsa «Comprobar»: el aviso nombra el «Larguero trasero de …» y el
peralte. Pulsa «Descartar»: `TRASERO` sigue como estaba.
Está mal si: se acepta, o el rack se dibuja con el larguero de adelante sin aviso.

### OV-07. Uno de los dos por celda
1. **Abrir** `T`. Haz clic en F1 · N2. En la «Variable de lista» de debajo de «Larguero» (el de adelante) escribe `=TRASERO` y pulsa Enter.

Debe verse: un aviso que dice que no se vincula mientras una variable gobierna el larguero trasero de esa celda, y pide desvincular uno de
los dos. El larguero de adelante no cambia.
Está mal si: se acepta.

## 3. Resultado

Escribe en el chat «OV del Lote 12: pass» o, si algo falló, el caso y lo que salió.
