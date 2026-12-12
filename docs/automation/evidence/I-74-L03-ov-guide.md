# I-74 Lote 03: guía de la Owner Validation

- **Candidato:** `cd50e3af16f66ebd9f77c5a3c30b12f0e54ee08b`.
- **Qué se prueba:** quince casos (OV-01 a OV-15). Son los de la [Proposal V3-R1](../../initiatives/I-74-L03-proposal-v3.md), §16.2, con la [corrección A-3](../../initiatives/I-74-L03-A-3.md).
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Otra persona puede hacer antes la Parte A.
- **Aviso:** si el Lote 02 no está integrado cuando se haga esta prueba, habrá que repetirla después (Proposal §16.2, CD-L03-44).
- **Además:** esta guía no sustituye la lista de §§5 a 7 de la [guía manual](../../guias/validacion-manual-autocad.md), que también se hace.
- **Orden:** haz los casos en el orden de esta guía, no en el de su número. Cada caso usa los racks y los valores que dejó el anterior.
- **Números:** salen del propio código y del catálogo real, con pruebas desechadas que no se guardaron. Los textos entre «» son los del candidato.
- **Ya recorrida:** la sesión hizo los quince casos el 2026-12-12, con este mismo DLL, y los quince salieron bien
  ([evidencia §8](I-74-L03-evidence.md)). Los pasos que no coincidían con la ventana están corregidos aquí. No sustituye tu validación.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.

## 1. Parte A: el dibujo hecho con la versión anterior (para OV-08 y OV-10)

Se hace con el DLL del Lote 02 (`fb59d858`): es la versión sobre la que se hizo este lote y ya deja vincular las holguras en la ventana.

1. Cierra AutoCAD. Ábrelo con un dibujo nuevo en pulgadas. `NETLOAD` › `D:\i74-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Escribe `RACKCAD`.
2. En «Variables», crea `HL` = 4, `VL` = 6 y `PL` = 3 (gesto **Crear variable**, §3).
3. **Nuevo rack** `L`, sin vincular nada. **Insertar 2 vistas**. **Cerrar**. **Abrir** `L`.
4. Pestaña «Rack»: vincula «Holgura horizontal» a `=HL`, «Holgura vertical» a `=VL` y «Peralte del poste» a `=PL`.
5. Pestaña «Extremos y seguridad»: en la tabla, pulsa «Desviadores (niveles)». A la derecha, «Variante»: «Desviador A para poste de 3"». No toques «Longitud» (18) ni «Primer nivel sobre el primer troquel» (18).
6. «Actualizar». **Cerrar**.
7. «Nuevo» › «Dinámico en esta ventana». «Nombre del rack»: `DIN` y Tab. «Insertar en el dibujo…» › «Insertar con …» y un clic por vista. **Cerrar**. Ya trae desviadores.
8. Lo mismo con «Push Back en esta ventana», de nombre `PB`. Ya trae desviadores y tope posterior.
9. Haz una captura de la frontal de `L` y otra de las vistas de `DIN` y `PB`. Guarda el dibujo como `OV-08.dwg`.
10. **Cierra AutoCAD del todo.** Un mismo AutoCAD no puede tener los dos DLL.

## 2. Preparación (una sola vez)

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l03-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si pregunta, «Load Once».
2. Escribe `RACKCAD`: se abre la ventana.
3. En «Variables», crea estas seis (puedes crearlas todas y pulsar «Actualizar» una sola vez): `HOLG` = 3 (holgura horizontal), `PER` = 2 (para el peralte del poste), `HV` = 6 (holgura vertical), `SAQ` = 3 (saque del tope), `DESV` = 18 (longitud del desviador) y `PN` = 18 (primer nivel del desviador).

Un rack nuevo trae 2 frentes, 4 niveles, holgura horizontal 4, holgura vertical 6 y peralte 3.

## 3. Gestos que se repiten

- **Crear variable.** «Variables» › «Nueva variable». Escribe el «Nombre»; en «Valor o fórmula» escribe el valor y pulsa Enter. «Actualizar».
- **Poner HOLG = 4** (o cualquier otra). Primero **Cerrar** los editores de los racks del dibujo; los racks nuevos sin insertar pueden seguir abiertos.
  1. «Variables». Pulsa «Volver a leer del dibujo» y espera a que termine. Si ese botón no se ve, pulsa antes «Más…» para que salga.
  2. Elige la variable. En «Valor o fórmula» escribe el número y pulsa Enter.
  3. «Actualizar».
- **Nuevo rack X.** «Nuevo». Si hay un borrador abierto, «Todos los borradores». Pulsa «Selectivo en esta ventana». Escribe X en «Nombre del rack» y pulsa Tab.
- **Vincular.** Haz clic en la caja, selecciona su texto, escribe `=HOLG` (o lo que diga el paso) y pulsa Enter. Debajo sale «Variable de proyecto «HOLG»» y «En vigor: … in». Con una fórmula sale «Fórmula».
  - Las holguras están en la pestaña «Rack», «Larguero y holguras». «Peralte del poste» está al lado, en «Peralte de poste».
- **Insertar 2 vistas.** «Insertar en el dibujo…». Quita la marca de «Poste 1» y deja la frontal y la planta. «Insertar con 2 vistas». Haz clic en dos sitios libres del dibujo, uno por vista.
  La ventana vuelve a «Nuevo» con el aviso verde «AutoCAD insertó el rack nuevo «X» con 2 vistas. …»: pulsa «Entendido». El editor de X sigue abierto, pero ya no está a la vista.
- **Cerrar.** «Cerrar el editor». Después de insertar, antes hay que sacarlo: «Volver a leer la lista» y elige X en la lista.
  - Si lo dejas abierto y cambias una variable, su punto de la lista se pone rojo («posiblemente obsoleto»). No es un fallo: ciérralo.
- **Abrir X.** «Volver a leer la lista», elige X en la lista y pulsa «Editar aquí».
- **Volver a un rack sin insertar.** En la lista de la izquierda sale debajo de «Nuevo»: pulsa su nombre.
- **Editor de cabecera.** Se abre en la pestaña «Alzado». «Alto» y «Plantilla» están en su pestaña «Cabecera».
- **BOM de X.** «BOM y lista de racks» › «Calcular» (o «Calcular de nuevo»). Elige X en la tabla: a la derecha salen sus piezas.

## 4. Parte B: un dibujo, con el DLL de este lote

### OV-01. Rack nuevo vinculado
Antes: `HOLG` 3, `PER` 2. Dibujo vacío.
1. **Nuevo rack** `A`. Vincula «Holgura horizontal» a `=HOLG` y «Peralte del poste» a `=PER*1.5`.
2. **Insertar 2 vistas**. «Volver a leer la lista», elige `A` y mira el estado del editor. **Cerrar**. **BOM de A**: mira el «Larguero escalón…».
3. **Poner HOLG = 3.5**. Mira las dos vistas. **BOM de A** otra vez.

Debe verse: en el paso 1, «En vigor: 3 in» en los dos campos. Al insertar, «AutoCAD insertó el rack nuevo «A» con 2 vistas. …» y «Limpio». Con 3.5, las dos vistas se ensanchan juntas y los 12 largueros pasan de 93 a 94.5 in.
Está mal si: entra con el número suelto, cambia una sola vista o el BOM sigue en 93.

### OV-02. Duplicar y desvincular solo una cosa
Antes: `HOLG` 3.5, `PER` 2.
1. **Nuevo rack** `B`. Vincula `=HOLG` y `=PER*1.5`, como en `A`. Arriba, pulsa «Duplicar».
2. Se abre la copia, sin nombre. Escribe `C` en «Nombre del rack» y pulsa Tab. Mira sus dos campos. **Insertar 2 vistas**. **Cerrar**.
3. «Nuevo»: en la lista, «Abrir» en `B`. **Insertar 2 vistas**. **Cerrar**.
4. **Abrir** `C`. Bajo «Holgura horizontal», «Desvincular». «Actualizar». **Cerrar**.
5. **Poner HOLG = 4**. **BOM de B** y **BOM de C**.
6. **Poner PER = 3**. Abre `B` y `C`, mira «Peralte del poste» y ciérralos.
7. **Poner PER = 2**, para dejarlo como estaba.

Debe verse: la copia nace con los dos vínculos. Con `HOLG` 4, los largueros de `B` (y `A`) miden 96 y los de `C` siguen en 94.5. Con `PER` 3, `B` **y** `C` dicen «En vigor: 4.5 in».
Está mal si: `C` cambia con `HOLG`, o `C` no cambia con `PER`.

### OV-13. La variable cambia antes de insertar
Antes: `HOLG` 4.
1. **Nuevo rack** `E1` con «Holgura horizontal» `=HOLG`. **Nuevo rack** `E2`, igual. No insertes ninguno.
2. **Poner HOLG = 3.5**.
3. «Nuevo» › «Todos los borradores» › «Abrir» en `E1`. «Insertar en el dibujo…» y el botón «Insertar con …». Haz lo mismo con `E2`.
4. En `E1`: «Volver a abrir». **Insertar 2 vistas**. **Cerrar**.
5. En `E2`: «Desvincular» bajo «Holgura horizontal». **Insertar 2 vistas**. **Cerrar**.

Debe verse: en el paso 3, los dos dicen ««Holgura horizontal» cambió desde que se abrió el borrador. Pulsa «Volver a abrir» para seguir con 3.5, o desvincula «Holgura horizontal» para quedarte con 4. No se insertó nada.» En el 4, «… «Holgura horizontal» pasó de 4 a 3.5 in.», sigue llamándose `E1` y entra con 3.5. En el 5, `E2` entra con 4, «Literal».
Está mal si: se inserta algo en el paso 3, o `E1` pierde su nombre.

### OV-09. Medio frente que deja de caber
Antes: `HOLG` 3.5.
1. **Nuevo rack** `D`. «Matriz» › cabecera de columna «F1» › «Medio frente» › «Partir el frente». En el tramo 1, «Longitud (in)»: 91.5. «Aplicar tramos». Debe decir «(resto) ≈ 1 in».
2. «Rack»: en «Holgura horizontal» escribe `=HOLG` y Enter. Lee el motivo. Con el cursor en la caja, pulsa Esc.
3. «Matriz» › «F1»: tramo 1 = 90, «Aplicar tramos». «Rack»: vincula `=HOLG`. Ahora entra.
4. **Poner HOLG = 3**. Vuelve a `D` en «Nuevo» y pulsa «Duplicar».
5. «Descartar el borrador» de `D` y confírmalo.

Debe verse: en el 2, en rojo bajo el campo, «No se aplicó la holgura horizontal de 3.5 in: el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. …». En el 4, «No se pudo copiar el diseño: El medio frente de F1 dejaría de caber. …», y no aparece otro borrador.
Está mal si: el campo queda vinculado en el paso 2, el motivo no nombra F1, o nace una copia.

### OV-15. Cancelar a mitad de la inserción
Antes: `HOLG` 3.
1. **Nuevo rack** `F` con «Holgura horizontal» `=HOLG`. Pulsa «Insertar con 2 vistas», como siempre. Coloca la primera y, cuando pida la segunda, pulsa Esc. **Cerrar**.
2. **Poner HOLG = 3.5**. **BOM de F**.

Debe verse: «AutoCAD insertó el rack nuevo «F» con 1 vista. …». Con 3.5 esa vista se redibuja y los largueros miden 94.5.
Está mal si: no queda ninguna vista, o la que queda no sigue a `HOLG`.

### OV-14. Variable creada con un rack nuevo abierto
Antes: `HOLG` 3.5. No existe `NUEVA`.
1. **Nuevo rack** `G`. Déjalo abierto. **Crear variable** `NUEVA` = 5. Vuelve a «Nuevo» y no escribas nada: mira los botones de arriba.
2. «Rack»: en «Holgura horizontal» escribe `=NUEVA` y Enter. Lee el texto y pulsa Esc. «Volver a abrir».
3. Vincula `=NUEVA`. **Insertar 2 vistas**. **Cerrar**.
4. **Nuevo rack** `G2`. «Avanzado» › «Postes y cabeceras» › poste P2 › «Editar cabecera…» › pestaña «Cabecera». Cambia «Alto» a 252 y pulsa Enter. **No** pulses «Aplicar al borrador».
5. **Crear variable** `NUEVA2` = 5. Vuelve a «Nuevo» y pulsa «Volver a abrir».
6. Sal de la cabecera con el botón «‹ G2» › «Volver sin aplicar». «Volver a abrir». Vincula «Holgura horizontal» a `=NUEVA2`. **Insertar 2 vistas**. **Cerrar**.

Debe verse: en el 1, «Volver a abrir» **ya está**. En el 2, «No está entre las variables que había al abrir este borrador. Si la acabas de crear, pulsa Esc y después «Volver a abrir». Si no, elige una de la lista.» En el 3, «En vigor: 5 in». En el 5, «Aplica al borrador los cambios de la cabecera que tienes abierta, o ciérrala sin ellos, antes de volver a abrir.», y la cabecera sigue con su 252.
Está mal si: dice que la variable no existe, el borrador cambia de puesto o se pierde el cambio de la cabecera en el paso 5.

### OV-03. Avisos de cabecera al subir la holgura vertical
Antes: rack `B`, con holgura vertical 6, «Literal». `HV` 6.
1. **Abrir** `B`. «Avanzado» › P2 › «Editar cabecera…» › pestaña «Cabecera». «Alto» = 210 y Enter. «Aplicar al borrador». Sale un aviso de que difiere del alto (240): es normal. «Actualizar».
2. **(a) A mano.** «Rack» › «Holgura vertical»: 7 y Enter. Lee el aviso bajo los botones. «Actualizar». Después escribe 8 y Enter: sin aviso. Vincula `=HV`. «Actualizar». **Cerrar**.
3. **(b) Desde Variables.** **Poner HV = 7**: lee el final del mensaje. **Poner HV = 8**: sin aviso. **Poner HV = 6**.
4. **(c) Con «Actualizar todo».** Haz **Poner HV = 7**, pero en vez de «Actualizar» pulsa «Actualizar todo (1)», arriba. Tarda unos 10 segundos. Si pregunta, «Escribir todo de todos modos». Lee la lista y pulsa «Entendido». **Poner HV = 6**.
5. **Cabecera distinta, pero no corta.** **Abrir** `B`. «Avanzado» › P2 › «Volver a la calculada». Después «Editar cabecera…», pestaña «Cabecera», «Plantilla»: «Compacta (2 paneles)», «Aplicar al borrador». «Actualizar».
6. Repite los pasos 2, 3 y 4 con **9** en lugar de 7 y **10** en lugar de 8.
7. Al acabar: **Abrir** `B`, P2 › «Volver a la calculada», «Actualizar», **Cerrar**. `HV` queda en 6.

Debe verse: con 7, por las tres vías, «Cabeceras por debajo del nivel de carga superior: F1, Poste 2 (210 in; nivel a 212.61 in). …», una sola vez, y se escribe igual. Con 9, «Cabeceras que difieren del alto resuelto: F1, Poste 2 (240 in; resuelto 252 in). …». En (c) sale en la fila «Variables», «Escrito, con avisos».
Está mal si: una vía no avisa, no se escribe, el aviso sale dos veces, o vuelve a salir con 8 o con 10.

### OV-04. Tope y desviador vinculados
Antes: rack `A`. `HOLG` 3.5, `SAQ` 3, `DESV` 18, `PN` 18.
1. **Abrir** `A`. «Extremos y seguridad» › tarjeta «Topes» (pulsa su cabecera). A la derecha, «Variante»: «Larguero tope de 3». Vincula «Saque» a `=SAQ`.
2. En la tabla, pulsa «Desviadores (niveles)». «Variante»: «Desviador A para poste de 3"». Vincula «Longitud» a `=DESV` y «Primer nivel sobre el primer troquel» a `=PN`.
3. «Actualizar». **Cerrar**. **BOM de A**.
4. **Poner SAQ = 6**: mira la planta. **Poner DESV = 24**: mira la frontal. **Poner PN = 24**: mira la frontal. Tras cada uno, **BOM de A**.

Debe verse: con `SAQ`, el tope sobresale más en la planta. Con `DESV`, los desviadores son más largos. Con `PN`, el primero de cada poste sube 6 in. En el BOM solo cambia la longitud de los 24 desviadores, de 18 a 24, y solo con `DESV`.
Está mal si: alguna no cambia el dibujo, o el BOM cambia con `SAQ` o con `PN`.

### OV-05. Valores que no valen para el desviador
Antes: rack `A`, `DESV` 24.
1. Haz **Poner DESV = 19** hasta el Enter. Mira «Actualizar». Pulsa «Comprobar» (está en «Más…») y lee el motivo.
2. Cambia 19 por 10.5, Enter, y «Comprobar» otra vez.
3. Cambia 10.5 por 20, Enter, y «Actualizar».

Debe verse: con 19 y con 10.5, «Hay 1 valor no válido.», «Actualizar» apagado y un motivo que acaba en «debe ser un entero par mayor de 8.»; el dibujo no cambia. Con 20 se escribe y los desviadores miden 20. El texto rojo de «Comprobar» sigue ahí hasta que actualizas, aunque 20 ya valga.
Está mal si: se escribe 19 o 10.5, o no se dice el motivo.

### OV-07. El editor clásico no rompe los vínculos
Antes: rack `A`, con su editor cerrado, `SAQ` 6.
1. `RACKEDITAR`, elige una vista de `A`. «Elementos de seguridad…» (el botón lleva un número entre paréntesis) y, sin tocar nada, «Aceptar». «Actualizar»: la ventana clásica se cierra sola. Después **Abrir** `A` en la ventana, mira «Saque», «Longitud» y «Primer nivel…», y **Cerrar**.
2. `RACKEDITAR` sobre `A` › «Elementos de seguridad…» › en «Topes», «Configurado ✓…». «Saque (in)»: 7. «Aceptar», «Aceptar» y «Actualizar». La ventana se cierra y el motivo sale en la línea de órdenes.
3. `RACKEDITAR` sobre `A` › «Elementos de seguridad…» › en «Topes», elige «Ninguno». «Aceptar» y «Actualizar». Lee la línea de órdenes.

Debe verse: en el 1, los tres siguen con su variable. En el 2, «… el diseño editado trae 7 y el valor vigente es 6. Para cambiar ese valor, edita el rack en la ventana RackCad.» En el 3, «… Para quitarlo, edita el rack en la ventana RackCad.» El tope no cambia.
Está mal si: se pierde un vínculo en el 1, o se escribe algo en el 2 o en el 3.

### OV-11. Avisos de desviador y de parrilla
Antes: rack `A`. `HOLG` 3.5, `HV` 6, `DESV` 20, `PN` 24.
1. **Abrir** `A`. «Rack»: vincula «Holgura vertical» a `=HV`.
2. «Extremos y seguridad» › tarjeta «Parrillas». «Variante»: «Parrilla». «Dibujar en la frontal» debe estar marcada. «Ancho de cada parrilla»: 94 y Enter. «Actualizar». **Cerrar**.
3. **Poner DESV = 36**: sin aviso. **Poner HV = 4**: lee el final del mensaje.
4. **Poner HOLG = 3**: lee el final del mensaje.

Debe verse: en el 3, «A: Nota: el claro mínimo entre niveles con desviador es de 34 in en P1, menor que la longitud de 36 in. …». En el 4, «A: No cabe ninguna parrilla en F1 · larguero 1, … F2 · larguero 3: ahí no se dibuja ninguna.» Los dos cambios se escriben.
Está mal si: falta un aviso, no dice el poste o las celdas, o el cambio no se escribe.

### OV-06. Quitar un tope vinculado
Antes: rack `A`, con el saque del tope en `=SAQ` (6).
1. **Abrir** `A`. «Extremos y seguridad» › tarjeta «Topes» › «Variante»: «Sin variante (no se dibuja)». Lee la pregunta. «Quitar topes».
2. Arriba, «Descartar». Vuelve a la tarjeta «Topes» y mira «Saque».
3. «Variante»: «Poste tope de 3 x 1 5/8». Mira «Saque».
4. «Variante»: «Sin variante (no se dibuja)» › «Quitar topes». «Actualizar». **Cerrar**.
5. «Variables»: vuelve a leer del dibujo y elige `SAQ`.

Debe verse: la pregunta «¿Quitar topes?» nombra «el vínculo del saque del tope a «SAQ»». «Descartar» lo recupera y la otra variante lo conserva. Al final no hay tope en el dibujo y `SAQ` dice «Ningún rack la usa todavía.».
Está mal si: la pregunta no nombra el vínculo, o `SAQ` sigue con el rack `A`.

### OV-10. Dinámico y Push Back, sin cambios
Se hace en la Parte C, con los racks `DIN` y `PB` de la Parte A.

### OV-12. La variable desaparece
Antes: `HOLG` 3. Es el último del dibujo, porque borra `HOLG`.
1. **Nuevo rack** `H` con «Holgura horizontal» `=HOLG`. No lo insertes.
2. «Variables»: vuelve a leer del dibujo y elige `HOLG`. «Desvincular todos y eliminar…» › «Desvincular y eliminar» › «Actualizar».
3. Vuelve a `H` en «Nuevo». Pulsa «Duplicar» y lee. Después «Insertar en el dibujo…» › «Insertar con …» y lee.
4. «Desvincular» bajo «Holgura horizontal». «Duplicar»: sale la copia. Pulsa en ella «Descartar el borrador» y confírmalo.
5. Vuelve a `H` e **Insertar 2 vistas**.

Debe verse: en el 3, ni copia ni inserción. El motivo dice que la variable «no existe en este dibujo» y acaba en «Para seguir, desvincula «Holgura horizontal».» o «Para insertarlo, desvincula «Holgura horizontal». No se insertó nada.» El motivo trae también un código interno largo: es feo, pero no es un fallo de este caso. En el 4 queda 3, «Literal», y los dos gestos funcionan.
Está mal si: se copia o se inserta antes de desvincular, o después queda otro número.

## 5. Parte C: el dibujo de la versión anterior

### OV-08. Abre, edita y sigue a las variables
Antes: el mismo AutoCAD de la Parte B y `OV-08.dwg`, con el rack `L`.
1. Abre `OV-08.dwg` y escribe `RACKCAD`. Compara la frontal con la captura de la Parte A.
2. **Abrir** `L`. Mira los tres campos vinculados y, en «Desviadores (niveles)», las dos medidas.
3. Cambia «Nombre del rack» a `L2`, Tab, «Actualizar». **Cerrar**. Compara otra vez con la captura.
4. **Poner HL = 3.5**, **Poner VL = 9** y **Poner PL = 4**, una por una. Después, **BOM de L2**.

Debe verse: abre sin avisos, con `HL`, `VL` y `PL` vinculadas. El desviador dice 18 y 18, «Literal», y se dibuja igual que en la captura. Con `HL` los largueros pasan de 96 a 94.5; con `VL` los niveles se separan más; con `PL` los postes son más anchos. Los desviadores siguen midiendo 18.
Está mal si: no abre, se pierde un vínculo, o el desviador cambia de medida.

### OV-10. Dinámico y Push Back, sin cambios
Antes: `OV-08.dwg`, con los racks `DIN` y `PB`.
1. Compara sus vistas con la captura de la Parte A.
2. **Abrir** `DIN`. «Extremos y seguridad» › «Desviadores (niveles)». Mira «Longitud» y «Primer nivel sobre el primer troquel». **Cerrar**.
3. Lo mismo con `PB`. Mira también «Saque del tope», en «Tope posterior».

Debe verse: se dibujan igual. Las cajas muestran su número: 18 y 18 en los desviadores y 3 en el saque. Debajo no sale «Literal», ni «En vigor», ni «Desvincular».
Está mal si: cambia el dibujo o un número, o alguna de esas medidas se puede vincular.

## 6. Resultado

| Caso | Qué | Bien | Mal | Nota |
|---|---|---|---|---|
| OV-01 | Rack nuevo vinculado | | | |
| OV-02 | Duplicar y desvincular solo una cosa | | | |
| OV-03 | Avisos de cabecera | | | |
| OV-04 | Tope y desviador vinculados | | | |
| OV-05 | Valores que no valen | | | |
| OV-06 | Quitar un tope vinculado | | | |
| OV-07 | Editor clásico | | | |
| OV-08 | Dibujo de la versión anterior | | | |
| OV-09 | Medio frente que deja de caber | | | |
| OV-10 | Dinámico y Push Back | | | |
| OV-11 | Avisos de desviador y parrilla | | | |
| OV-12 | La variable desaparece | | | |
| OV-13 | La variable cambia antes de insertar | | | |
| OV-14 | Variable creada con un rack abierto | | | |
| OV-15 | Cancelar a mitad de la inserción | | | |
