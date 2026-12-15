# I-74 Lote 10: guía de la Owner Validation

- **Candidato:** `ffbb31b335da2ff8a8f2405db9b438ad165f9dad`.
- **Qué se prueba:** que los tramos del medio frente del Selectivo se vinculan a una variable: la longitud de cada tramo (variable de
  longitud) y su «Con largueros» (variable Sí/No), en «Variables de los tramos», debajo de la tabla de tramos. El tramo calculado no tiene
  longitud que vincular. Y un arreglo: el campo «Variable de lista» del larguero de la celda vuelve a verse. Son seis casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Antes:** los Lotes 02 a 09 tienen su propia validación. Este DLL los incluye, pero esta guía no los sustituye.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido de la sesión:** la sesión recorrió los seis casos el 2026-12-15 en su propio AutoCAD, con el DLL del Lote 13, que
  contiene este Candidato (un smoke, no la Owner Validation): los seis bien; la guía se precisó en OV-05
  ([contrato §8.4](../../initiatives/I-74-L10-tramos-del-medio-frente.md)).

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l10-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si pregunta, «Load Once». Si ya tenías cargado
   otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `9C3D8FD8262B9536FE20B52E85DA583BE24BBE0A96392BF36431F543117810DB`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los **gestos que se repiten** (Nuevo rack, Insertar 2 vistas, Cerrar, Abrir) son los del §3 de la [guía del Lote 03](I-74-L03-ov-guide.md),
y los de las variables (crearlas, cambiarlas, vincular un campo) los del §1 de la [guía del Lote 06](I-74-L06-ov-guide.md).
**Insertar 2 vistas** deja la frontal y la planta.

## 2. Casos

### OV-01. Crear las variables
1. **Crea una variable de longitud** `TRAMO` = `40`. **Crea una variable Sí/No** `CARGA` y quítale la marca (No). «Actualizar».

Debe verse: en la lista, `TRAMO` vale «40 in» y `CARGA` vale «No».
Está mal si: alguna no se crea o sale con otro valor.

### OV-02. Partir un frente y vincular sus tramos
1. **Nuevo rack** `S`. «Matriz» › clic en una celda de F2. En «Medio frente», «Partir el frente»: salen dos tramos, el 2 marcado en «Se
   calcula». Escribe `30` en la longitud del tramo 1 y pulsa «Aplicar tramos».
2. Debajo de la tabla sale «Variables de los tramos» con tres campos: «Tramo 1 · longitud», «Tramo 1 · con largueros: Variable Sí/No» y
   «Tramo 2 · con largueros: Variable Sí/No». El tramo 2 no tiene campo de longitud.
3. **Vincula** «Tramo 1 · longitud» a `=TRAMO` y «Tramo 2 · con largueros» a `=CARGA`.
4. **Insertar 2 vistas**. **Cerrar**.

Debe verse: en el 3, la tabla dice 40 en el tramo 1 y el tramo 2 queda sin «Con largueros». En la frontal de `S`, F2 sale partido con un
poste intermedio: el tramo 1 de 40 in con sus largueros y el tramo 2 sin largueros.
Está mal si: el tramo 2 tiene campo de longitud, la tabla no cambia, o la frontal no lo muestra.

### OV-03. La variable cambia el rack dibujado
1. **Pon TRAMO = 34**. Mira la frontal de `S`.
2. En «Variables», elige `TRAMO` y mira qué racks la usan.

Debe verse: el tramo 1 de F2 se acorta a 34 in y el tramo 2 crece lo mismo; el poste intermedio se mueve. La lista dice
«S · Longitud de F2 · tramo 1 del fondo 1».
Está mal si: el dibujo no cambia, o cambia otro frente.

### OV-04. «Aplicar tramos» no cambia un tramo vinculado
1. **Abrir** `S`. «Matriz» › clic en una celda de F2. En la tabla de tramos escribe `30` en la longitud del tramo 1 y pulsa «Aplicar
   tramos».
2. Pulsa «Descartar tramos». Marca «Con largueros» del tramo 2 y pulsa «Aplicar tramos».
3. Pulsa «Descartar tramos». Pulsa «Sin medio frente».

Debe verse: las tres veces sale un aviso que empieza «No se aplicaron los tramos:» y nombra el tramo que gobierna una variable («Longitud
de F2 · tramo 1 del fondo 1» o «Con largueros de F2 · tramo 2 del fondo 1») y cómo salir (cambiar la variable o desvincularlo). Los tramos no
cambian.
Está mal si: algún cambio se aplica.

### OV-05. Una variable que no cabe
1. Con `S` abierto, **Cerrar**. **Pon TRAMO = 300**.
2. Arriba, «Descartar».

Debe verse: en el 1, el cambio no se aplica. El aviso dice que «el medio frente de F2 dejaría de caber», «porque los tramos se reparten el
frente», y «No se escribió nada». La página sigue mostrando 300 como cambio sin escribir; el dibujo sigue con 34. En el 2, `TRAMO` vuelve a
34.
Está mal si: el cambio se aplica, o F2 sale entero sin aviso.

### OV-06. El larguero de la celda tiene su campo de variable
1. **Abrir** `S`. «Matriz» › clic en la celda F1 · N2.

Debe verse: en el grupo del larguero, justo después de «Larguero», sale el campo «Variable de lista»; después vienen «Larguero trasero» y
«Peralte».
Está mal si: no sale el campo «Variable de lista».

## 3. Resultado

Escribe en el chat «OV del Lote 10: pass» o, si algo falló, el caso y lo que salió.
