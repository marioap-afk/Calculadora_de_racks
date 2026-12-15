# I-74 Lote 11: guía de la Owner Validation

- **Candidato:** `d87ef8348f3f181d8040ab6dc5a9c1668c0b8544`.
- **Qué se prueba:** que el barandal de los postes del Selectivo (I-75) se vincula a una variable de longitud: «Barandal adelante (in)» y
  «Barandal atrás (in)» de cada poste, en la tabla de postes de «Avanzado». Solo donde el poste sube (cabecera «Formada»). 0 quita el
  barandal. Mientras uno esté vinculado, el rack no pasa a cabecera estructural. Son siete casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Antes:** los Lotes 02 a 10 tienen su propia validación. Este DLL los incluye, pero esta guía no los sustituye.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido de la sesión:** no hay. La sesión no recorrió estos casos en AutoCAD; los cubren las pruebas automáticas
  ([contrato §8](../../initiatives/I-74-L11-barandal-de-los-postes.md)).

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l11-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si pregunta, «Load Once». Si ya tenías cargado
   otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `FF9013CAF7777711D93BCEECBFC5579DE5A13265C9DE6906875BA69726711C9E`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los **gestos que se repiten** (Nuevo rack, Cerrar, Abrir) son los del §3 de la [guía del Lote 03](I-74-L03-ov-guide.md), y los de las
variables (crearlas, cambiarlas, vincular un campo, «Desvincular») los de las guías de los Lotes 04 y 06. Lo nuevo:

- **La tabla de postes** está en la pestaña «Avanzado». Cada fila es un poste (P1, P2…) con sus columnas «Barandal adelante (in)» y
  «Barandal atrás (in)».
- **Insertar con la lateral de P1.** «Insertar en el dibujo…». Deja marcada «Poste 1» e inserta. Haz clic en sitios libres del dibujo, uno
  por vista. La lateral de P1 muestra su poste de adelante y su poste de atrás.

## 2. Casos

### OV-01. Crear la variable
1. **Crea una variable de longitud** `BARANDAL` = `36`. «Actualizar».

Debe verse: en la lista, `BARANDAL` vale «36 in».
Está mal si: no se crea o sale con otro valor.

### OV-02. Vincular el barandal de adelante
1. **Nuevo rack** `S`. En «Rack» › «Estructura», «Tipo de cabecera» dice «Formada».
2. «Avanzado» › tabla de postes, fila P1: en «Barandal adelante (in)» escribe `=BARANDAL` y pulsa Enter.
3. **Insertar con la lateral de P1**. **Cerrar**.

Debe verse: en el 2, el campo muestra `=BARANDAL` y «En vigor: 36 in». En la lateral de P1, el poste de adelante sube 36 in sobre la
cabecera; el de atrás no sube.
Está mal si: el campo no acepta la variable, o en la lateral no sube ningún poste o suben los dos.

### OV-03. La variable cambia el rack dibujado
1. **Pon BARANDAL = 24**. Mira la lateral de P1.
2. En «Variables», elige `BARANDAL` y mira qué racks la usan.

Debe verse: el poste de adelante de P1 sube ahora 24 in. La lista dice «S · Barandal adelante de P1».
Está mal si: el dibujo no cambia, o cambia el poste de atrás.

### OV-04. El barandal de atrás
1. **Abrir** `S`. «Avanzado» › tabla de postes, fila P1: en «Barandal atrás (in)» escribe `=BARANDAL` y pulsa Enter. «Actualizar».
   **Cerrar**.

Debe verse: en la lateral de P1 suben los dos postes, 24 in cada uno.
Está mal si: solo sube uno.

### OV-05. Cero quita el barandal
1. **Pon BARANDAL = 0**. Mira la lateral de P1.

Debe verse: ningún poste de P1 sube; la lateral queda como sin barandal.
Está mal si: el cambio se rehúsa o algún poste sigue subiendo.

### OV-06. Sin cabecera estructural mientras está vinculado
1. **Abrir** `S`. «Rack» › «Estructura» › «Tipo de cabecera»: elige «Estructural atornillada».

Debe verse: el tipo sigue en «Formada». Sale un aviso que empieza «No se cambió el tipo de cabecera: en una cabecera estructural los
postes no suben como barandal.» y nombra un barandal de P1 que gobierna `BARANDAL` y cómo salir.
Está mal si: el rack pasa a estructural.

### OV-07. Desvincular y pasar a estructural
1. «Avanzado» › tabla de postes, fila P1: pulsa «Desvincular» en «Barandal adelante (in)» y en «Barandal atrás (in)».
2. «Rack» › «Estructura» › «Tipo de cabecera»: elige «Estructural atornillada».
3. «Avanzado» › tabla de postes.

Debe verse: en el 2 el tipo cambia. En el 3, las columnas del barandal están en gris y no ofrecen variable.
Está mal si: el cambio se rehúsa, o el barandal se puede vincular en un rack estructural.

## 3. Resultado

Escribe en el chat «OV del Lote 11: pass» o, si algo falló, el caso y lo que salió.
