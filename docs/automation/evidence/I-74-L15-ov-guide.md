# I-74 Lote 15: guía de la Owner Validation

- **Candidato:** `38746ed95370eb5d1a9ce334996a6a17863a9d25`.
- **Qué se prueba:** que los once campos de «Lo esencial» de un **Dinámico** se vinculan a una variable o a una fórmula en la ventana RackCad, como
  los del Selectivo, también frente por frente y celda por celda; y que un cambio en «Variables» redibuja los Dinámicos y los Selectivos a la vez.
  Son ocho casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Antes:** los Lotes 02 a 13 tienen su propia validación. Este DLL los incluye, pero esta guía no los sustituye.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Sin recorrer:** nadie ha abierto este lote en AutoCAD. Los números salen del propio código y del catálogo real, y los textos entre «» son los
  del Candidato.

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l15-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si
   pregunta, «Load Once». Si ya tenías cargado otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `0CA46EDD8FEF260D10595D2CA0634EBE539E42A87658A01D8A4551831C8E3591`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los gestos que se repiten (**Crear variable**, **Poner X = …**, **Cerrar**, **Abrir**, **BOM**) son los del §3 de la
[guía del Lote 03](I-74-L03-ov-guide.md), y el de una variable de número, el de la [guía del Lote 08](I-74-L08-ov-guide.md). Lo nuevo:

- **Nuevo Dinámico X.** «Nuevo» › «Dinámico en esta ventana». «Nombre del rack»: X y Tab.
- **Insertar todas.** «Insertar en el dibujo…» › el botón «Insertar con …» y un clic en un sitio libre por cada vista.

Un Dinámico nuevo trae 1 frente, 3 niveles, 8 posiciones de fondo, tarima de 42 × 48 × 60 in y 1000 kg, claro 6 y peralte de poste 3.

## 2. Casos

### OV-01. Un Dinámico nuevo con variables
1. **Crea dos variables de número**: `FR` = 3 y `NIV` = 4. **Crea una de longitud**: `PROF` = 48. «Actualizar».
2. **Nuevo Dinámico** `D`. En «Rack» › «Lo esencial»: en «Frentes» escribe `=FR` y Enter; en «Niveles», `=NIV`; en «Profundidad de tarima»,
   `=PROF`.
3. **Insertar todas**. **Cerrar**. **BOM de D**.

Debe verse: debajo de cada campo, su variable y «En vigor: 3», «4» y «48 in». La matriz pasa a 3 frentes de 4 niveles. En el BOM, 24 largueros
IN/OUT, 12 camas de 392 in y 16 cabeceras de 276 in.
Está mal si: un campo no acepta la variable, o el dibujo sale con 1 frente.

### OV-02. Cambiar la variable redibuja el Dinámico
1. **Poner PROF = 40**. Mira todas las vistas de `D`. **BOM de D**.
2. **Poner FR = 2**. Lee el final del mensaje. Mira todas las vistas.
3. **Poner FR = 3** y **Poner PROF = 48**.

Debe verse: en el 1, la lateral y la planta se acortan (de 396 a 332 in de largo) y las camas pasan a 328 in. En el 2, el mensaje dice que `D`
cambia su estructura, de 3 frentes a 2, y todas sus vistas quedan con 2. Si tenías colocada una lateral del último poste, se borra.
Está mal si: cambia una sola vista, o el BOM sigue en 392.

### OV-03. Deshacer
1. **Poner PROF = 40**. En AutoCAD, una sola vez, `U`. «Variables» › «Volver a leer del dibujo».

Debe verse: todas las vistas de `D` vuelven a las de antes, y `PROF` vuelve a valer 48.
Está mal si: vuelve solo una parte.

### OV-04. Una celda y un frente distintos
1. **Crea una variable de longitud** `CLARO` = 12. **Abrir** `D`. «Matriz» › clic en la celda F1 · N2. A la derecha, en «Claro libre», escribe
   `=CLARO` y Enter. Mira «Rack» › «Claro libre».
2. «Matriz» › F3: en «Niveles» escribe `2` y Enter. «Actualizar». **Cerrar**.
3. **Poner NIV = 5**. Mira la frontal. **Poner NIV = 4**.

Debe verse: en el 1 solo cambia esa celda, y en «Rack» el claro dice que hay valores distintos. En el 2, F3 queda con 2 niveles y sin variable. En
el 3, F1 y F2 pasan a 5 niveles y F3 sigue en 2.
Está mal si: la variable cambia F3, o el claro de las demás celdas.

### OV-05. Lo que no puede ser se rehúsa y no se escribe nada
1. **Poner NIV = 2.5**. Lee el motivo. Vuelve a poner 4 sin «Actualizar», o «Descartar».
2. **Abrir** `D`. En «Frentes» escribe `=PROF` y Enter. Lee el texto y pulsa Esc. **Cerrar**.

Debe verse: en el 1, el motivo nombra los niveles de `D`, dice «debe ser un entero mayor o igual que 1.» y nada cambia en el dibujo. En el 2, «Esa
variable es de otro tipo: este campo solo se vincula a una de la lista. …», y con Esc el campo vuelve a `=FR`.
Está mal si: se escribe algo, o el motivo no nombra el campo.

### OV-06. Un Selectivo y un Dinámico con la misma variable
1. **Nuevo rack** `S` (Selectivo). En «Lo esencial», «Niveles»: `=NIV`. **Insertar 2 vistas**. **Cerrar**.
2. **Poner NIV = 3**. Mira los dos racks. En AutoCAD, una sola vez, `U`.

Debe verse: los dos pasan a 3 niveles a la vez, y una sola `U` devuelve los dos a 4.
Está mal si: cambia solo uno, o hacen falta dos `U`.

### OV-07. Plantilla de cabecera y peralte de poste
1. **Crea una variable de longitud** `PER` = 4. **Abrir** `D`. En «Peralte de poste» escribe `=PER` y Enter.
2. En «Tipo de cabecera», elige la estructural. Lee el motivo.
3. Si el dibujo tiene una plantilla de cabecera, elígela en «Plantilla de cabecera». «Actualizar». **Cerrar**. **Poner NIV = 5**. **Abrir** `D`.

Debe verse: en el 1, los postes pasan a 4 in. En el 2, «El peralte del poste está vinculado y el rack es estructural: …», y el rack sigue con
su cabecera formada. En el 3, `D` pasa a 5 niveles y conserva la plantilla y sus variables.
Está mal si: la plantilla o un vínculo desaparecen.

### OV-08. Duplicar, desvincular y el editor clásico
1. Con `D` abierto, «Duplicar». Nombre `D2`. En «Profundidad de tarima», «Desvincular». **Insertar todas**. **Cerrar** los dos.
2. **Poner PROF = 40**. Mira `D` y `D2`.
3. Escribe `RACKEDITAR` y elige `D`.

Debe verse: en el 1, `D2` nace con los mismos vínculos, y al desvincular se queda con 48. En el 2 cambia `D` y `D2` no. En el 3, «Este rack tiene
campos gobernados por variables: se edita en la ventana RackCad (comando RACKCAD), no en el editor clásico.»
Está mal si: `D2` nace con números sueltos, o el editor clásico se abre.

## 3. Lo que ya se sabe

- Los demás campos de un Dinámico (peraltes de largueros, cama, avanzado, anotaciones, seguridad) y Push Back no se vinculan todavía: van en los
  lotes siguientes.
- Un Dinámico guardado en la biblioteca lleva sus números, sin variables.
- Al desvincular queda el valor de la variable, no el que había antes de vincular.

## 4. Lo que lo respalda

Las pruebas automáticas del CI sobre este Candidato pasaron completas (ejecución 49710789822: Domain y Application, UI, la compilación de la UI y la del
Plugin), y la revisión independiente dejó seis hallazgos, los seis corregidos con su prueba. El DLL se compiló de una copia limpia del Candidato.

## 5. Resultado

Escribe en el chat «OV del Lote 15: pass» o, si algo falló, el caso y lo que salió.
