# I-74 Lote 05: guía de la Owner Validation

- **Candidato:** `a1e4a08af281f3d78e4b2690a75830618d194d7e`.
- **Qué se prueba:** que una plantilla del Selectivo guardada en la biblioteca conserva sus vínculos, y que al abrirla en un dibujo cada
  vínculo busca la variable del mismo nombre; si falta, la medida entra con el número de la plantilla y la ventana lo dice. Son seis casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Hacen falta tres dibujos nuevos.
- **Antes:** los Lotes 02, 03 y 04 tienen su propia validación. Este DLL los incluye, pero esta guía no los sustituye.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido de la sesión:** la sesión recorrió los seis casos el 2026-12-15 en su propio AutoCAD, con el DLL del Lote 13, que
  contiene este Candidato (un smoke, no la Owner Validation): los seis bien ([contrato §8.1](../../initiatives/I-74-L05-plantillas-con-vinculos.md)).

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l05-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si pregunta, «Load Once». Si ya tenías cargado
   otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `F5F0AF7815FDB6805D1667B8794BF836D6B9E12530F4EE08D6A54885FD554C9E`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.
3. En «Variables» crea dos y pulsa «Actualizar» una sola vez: `TAR` = 42 (ancho de tarima) y `HOL` = 8.

Los **gestos que se repiten** (Crear variable, Poner X = …, Nuevo rack, Vincular, Insertar 2 vistas, Cerrar y BOM) son los del §3 de la
[guía del Lote 03](I-74-L03-ov-guide.md). Lo nuevo:

- **Guardar como plantilla.** En el editor del rack, «Más» › «Guardar en biblioteca…». Escribe el nombre y pulsa «Guardar».
- **Abrir la plantilla.** «Biblioteca de diseños», elige la plantilla y pulsa «Abrir como nuevo en esta ventana».
- **Otro dibujo.** En AutoCAD, un dibujo nuevo en pulgadas y `RACKCAD`. No hace falta volver a cargar el DLL.

Un rack nuevo trae 2 frentes, 4 niveles, 1 fondo, tarima de 42 × 60 × 48 y largueros de 96 in.

## 2. Casos

### OV-01. Guardar una plantilla con vínculos
1. **Nuevo rack** `P`. «Rack» › «Tarima»: vincula «Ancho» a `=TAR`. En «Larguero y holguras», vincula «Holgura horizontal» a `=HOL / 2`.
2. **Guardar como plantilla** con el nombre `Plantilla L05`.

Debe verse: «Guardado en la biblioteca: «Plantilla L05.rackcad.json», con lo que ves en el editor (borrador incluido). No toca el dibujo.».
`P` sigue abierto y sin insertar.
Está mal si: no deja guardar, o pide algo más.

### OV-02. Abrirla con otro valor de la variable
1. **Poner TAR = 44**. El borrador `P` puede seguir abierto.
2. **Abrir la plantilla** `Plantilla L05`.

Debe verse: un borrador nuevo cuyo aviso dice «Todavía no está en el dibujo.» y «Ancho de tarima (8 celdas)» pasó de 42 a 44 in.
«Ancho» muestra `=TAR` con «En vigor: 44 in», y «Holgura horizontal» muestra `=HOL / 2` con «En vigor: 4 in». El borrador sale como
modificado: sus vínculos son cambios sobre los números de la plantilla, como en una copia.
Está mal si: entra con 42 y sin vínculo, o no dice que cambió.

### OV-03. La plantilla insertada sigue a su variable
1. En ese borrador escribe `Q` en «Nombre del rack». **Insertar 2 vistas**. **Cerrar**.
2. **Poner TAR = 46**. Mira las dos vistas. **BOM de Q**. En «Variables», elige `TAR` y mira qué racks la usan.

Debe verse: las dos vistas de `Q` se ensanchan y sus 12 largueros pasan de 100 a 104 in. La lista dice «Q · Ancho de tarima (8 celdas)».
Está mal si: `Q` no cambia, o cambia una sola vista.

### OV-04. Otro dibujo con las mismas variables
1. **Otro dibujo**. En «Variables» crea `TAR` = 40 y `HOL` = 8, y «Actualizar».
2. **Abrir la plantilla** `Plantilla L05`.

Debe verse: el aviso dice «Ancho de tarima (8 celdas)» pasó de 42 a 40 in, y «Ancho» muestra `=TAR` con «En vigor: 40 in». La plantilla se
une a las variables de este dibujo por su nombre.
Está mal si: entra con 42, o con un vínculo que no se ve.

### OV-05. Un dibujo que no tiene la variable
1. **Otro dibujo**. En «Variables» crea solo `HOL` = 8 y «Actualizar».
2. **Abrir la plantilla** `Plantilla L05`.
3. Mira «Ancho» y «Holgura horizontal». Escribe `=HOL` en «Ancho» y pulsa Enter.

Debe verse: el aviso dice «Ancho de tarima (8 celdas)» queda con 42 in: su fórmula «=TAR» nombra una variable que no existe en este dibujo.
«Ancho» muestra 42, como número; «Holgura horizontal» sigue en `=HOL / 2`. En el 3, «Ancho» se vincula a mano como en cualquier rack nuevo.
Está mal si: no abre, abre sin decir nada, o «Ancho» no se puede vincular.

### OV-06. Una plantilla de antes y el editor clásico
1. En el mismo dibujo, **abre** una plantilla del Selectivo guardada antes de este lote, si tienes alguna. Vincula «Holgura horizontal» a `=HOL`.
2. Escribe `RACKBIBLIOTECA`, elige `Plantilla L05` y ábrela. Mira el ancho de tarima y la holgura horizontal. Cierra el editor clásico sin insertar.

Debe verse: la plantilla antigua abre como siempre, con sus números, y ahora su campo se puede vincular. El editor clásico abre
`Plantilla L05` con 42 y 4, sin vínculos: no los conoce (ADR-0052).
Está mal si: alguna de las dos no abre.

## 3. Lo que no recorre esta guía

Las pruebas automáticas cubren lo que es difícil de montar a mano: una plantilla cuyo medio frente dejaría de caber con los valores del
dibujo (abre con sus números y dice por qué), una fórmula que no da un valor válido, una medida de un elemento (fondo, frente, celda o poste),
una fórmula que lee dos variables del mismo nombre (no deja guardar y dice cuál), «Descartar» y «Duplicar» sobre una plantilla abierta (como
en una copia), «Reemplazar» en la biblioteca tras esperar a las variables, y que nada de la plantilla llega al dibujo.

## 4. Resultado

| Caso | Qué | Bien | Mal | Nota |
|---|---|---|---|---|
| OV-01 | Guardar una plantilla con vínculos | | | |
| OV-02 | Abrirla con otro valor de la variable | | | |
| OV-03 | La plantilla insertada sigue a su variable | | | |
| OV-04 | Otro dibujo con las mismas variables | | | |
| OV-05 | Un dibujo que no tiene la variable | | | |
| OV-06 | Una plantilla de antes y el editor clásico | | | |
