# I-79 Lote 16: guía de la Owner Validation

- **Candidato:** `c0e4526eea9e52f74d1a9d4adf3965ddf5746cfe` (rama `feature/i79-l16-vigas-columnas-marcos`).
- **Qué se prueba:** el acero de los túneles de la torre (**Lote 16**), como el prototipo que aprobaste: los **marcos rígidos** del túnel central o su
  **viga sobre los postes de orilla**, el **marco de transferencia** donde llega cada túnel transversal, los **separadores de marco** a partes iguales, los
  **atiesadores** bajo los postes, el **alto de las vigas** que sale del acero, las **plantillas** que se toman al actualizar y el **BOM** con cada marco como
  «Marco rígido» en «Estructura». Son ocho casos, del OV-01 al OV-08, unos 45 minutos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión, con un solo DLL y en un dibujo nuevo (salvo OV-08, en una copia de un dibujo tuyo).
- **Orden:** haz los casos en este orden: cada uno usa lo que dejó el anterior.
- **Antes:** se dibujó en AutoCAD sin ventana, con este DLL y una copia de tu biblioteca: una torre sin acero dibuja **pieza por pieza lo mismo** que con
  el DLL del Lote 15 (12,047 piezas) y tiene el mismo BOM (13,787 piezas); una torre con marcos y otra con vigas de orilla y vigas recortadas insertan sus
  dieciséis vistas, con el acero en sus dos capas, y su BOM lleva los marcos en «Estructura»; y una «Actualización» con una plantilla de marco de
  transferencia más honda subió la viga de los túneles de 26.55" a 29.6" y volvió a dibujar las dieciséis vistas. Insertar una torre con acero tardó 3.1 a
  4.0 segundos (sin acero, 2.4) y actualizarla, 4.5. **Nadie ha usado todavía dentro de AutoCAD la pestaña «Túneles».**
- **Si algo falla:** anota el caso y el texto exacto, y sigue con el siguiente.
- **Lo de los Lotes 9 a 15:** este DLL lo trae todo, y la [guía del Lote 15](I-79-L15-ov-guide.md) se puede hacer con él (en su preparación, carga este DLL
  en lugar del suyo). Con el acero apagado, la torre es la del Lote 15.
- **Todavía no está:** que los campos del acero tomen variables; el cálculo de cargas de los marcos y las vigas; y lo que el Lote 15 dejó fuera.

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-l16-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once». Su SHA-256 es
   `70472D7D68C5BAC908C230FAD2EAE05BF22A96D4751B31164EE5CE7647C42A02`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`.

## 2. El acero de los túneles (Lote 16)

### OV-01. Las plantillas del acero
1. «Nuevo» › «Marco rígido». En «Marco nuevo», como sale (dos W12X65 y una W21X44 unidas), «Guardar como plantilla…» con el nombre `MR-21`.
2. «Marco nuevo» otra vez. En la pestaña de su viga elige el perfil **W24X55**; si «Uniones» dice que falta algo, «Ver la propuesta» › «Aplicar la
   propuesta». Guárdalo como plantilla `MT-24`.
3. Igual con el perfil **W18X35**: plantilla `MR-18`.
4. «Nuevo» › «Viga» › «Viga nueva»: deja el perfil W21X44 y, en «Extremos», con «Los dos extremos iguales» y «Placa de extremo», escribe **12** en «Alto»
   y **4** en «Filas». «Guardar como plantilla…» `PUNTA-21`.
5. «Viga nueva» otra vez: solo cambia el perfil a **W8X18** (la página ajusta sola su placa de extremo a 6" de alto con 2 filas). Guárdala como `SEP-8`.

Debe verse: cada plantilla en la lista de su página, como siempre. No se inserta nada en el dibujo.

### OV-02. La pestaña «Túneles»
1. «Nuevo» › «Torre de picking». Ve a la pestaña **«Túneles»**, la quinta, entre «Avanzado» y «Partidas del BOM».
2. Marca **«Lleva acero en los túneles»**.
3. En «Túnel central»: «Marco rígido (túnel central)» = `MR-21` y «Separador de marco (túnel central)» = `SEP-8`.
4. En «Túnel transversal 1»: «Marco rígido (túnel 1)» = `MR-18`, «Marco de transferencia (túnel 1)» = `MT-24`, «Punta que llega (túnel 1)» = «La de su
   marco» y «Separador de marco (túnel 1)» = `SEP-8`. Mira «Túnel transversal 2» y los errores, arriba de las pestañas.
5. En «Rack», cambia el «Nivel 1» a **124** y `Tab`. Regresa a «Túneles» y mira otra vez los errores.
6. En «Punta que llega (túnel 1)» elige `PUNTA-21`.

Debe verse:
- en el 1, «Plantillas del dibujo: 3 de marcos rígidos y 2 de vigas.»: la pestaña las lee sola al abrirse; el botón «Leer plantillas del dibujo» las lee
  otra vez;
- en el 2, las listas del túnel central y de los dos túneles transversales, «Túnel transversal 1, lado B, frentes 9 a 13» y «Túnel transversal 2, lado
  B, frentes 23 a 27», cada una con «Elige una plantilla», y arriba los errores que dicen qué plantilla falta;
- en el 4, el túnel 2 toma lo del túnel 1 mientras no le cambies nada. Arriba, dos errores, uno por túnel: «el marco de transferencia queda a 104.76" y
  los marcos del túnel central a 112.38": sus vigas no llegan a su alma. El nivel 1 baja los túneles transversales. Sube ese nivel o elige marcos de
  menos peralte.» El acero es más hondo que la viga de antes, y el Push Back del nivel 1, a 109, queda debajo. También hay avisos del alto libre;
- en el 5, en lugar de esos, otros dos errores: «la placa de la punta de la viga del túnel central (31" de alto) no cabe entre los patines del marco de
  transferencia (22.59"). Elige en «Punta que llega» una plantilla de viga con una placa que sí quepa.» La placa con cartabón de `MR-21` es para el
  patín de una columna;
- en el 6, ningún error ni aviso. En «Rack», «Alto de la viga del túnel» y el del transversal dicen **33.88** y no se pueden escribir: «La da el acero de
  los túneles, en «Túneles».» En «Lo que decide»: las cabeceras de arriba del túnel central empiezan a **120.48"**, las vigas del central bajan **1.25"**
  en cada marco de transferencia, «Paso libre entre las columnas de los marcos del túnel central: 267.8".», «Túnel transversal 1: paso libre entre las
  columnas de sus marcos, 234.27".» (y lo mismo del túnel 2), y «Se dibujan y se cuentan 47 marcos rígidos, 0 vigas y 132 separadores.»

Está mal si: una lista no tiene tus plantillas, el túnel 2 no sigue al 1, o con el nivel 1 a 124 y `PUNTA-21` sigue un error.

### OV-03. Insertarla y ver el acero
1. «Insertar en el dibujo…» con todas las vistas.
2. Acércate al corte del frente 1, sobre el túnel. Después al corte del frente 9, a la cara del lado B y a la planta del piso.
3. Revisa las capas `RACKCAD_TORRE_ACERO` y `RACKCAD_TORRE_ACERO_OCULTAS`, y apágalas y préndelas.

Debe verse:
- en el corte del frente 1, el marco `MR-21` dentro del túnel: sus dos columnas junto a los postes de orilla, su viga con la placa y el cartabón de la
  unión, y los **tres separadores** cortados, a partes iguales, al centro del alma. Los postes de encima se paran sobre la viga, y bajo cada uno hay un
  **atiesador**;
- en el corte del frente 9, el túnel transversal: el marco de transferencia `MT-24` en la fila de orilla, con sus barrenos donde llegan las placas de
  `PUNTA-21`, los marcos `MR-18` en las otras filas y los separadores entre ellos; la viga del central que llega, 1.25" más abajo, sin la columna de ese
  lado;
- en la cara del lado B, el marco de orilla de cada túnel transversal;
- en la planta del piso, todo el acero desde arriba, punteado, salvo las columnas cortadas y sus placas base;
- `RACKCAD_TORRE_ACERO` en azul (5) y `RACKCAD_TORRE_ACERO_OCULTAS` en gris (8) con la línea `RACKCAD_OCULTA`. Al apagarlas se apaga solo el acero.

Está mal si: una pieza del acero cruza un poste o una cabecera, un separador no llega a las dos almas, o un poste no tiene su atiesador.

### OV-04. El BOM del acero
1. En la página «BOM», despliega la torre y su parte «Estructura».

Debe verse, además de lo de siempre (cabeceras, postes reforzados y separadores), cuatro renglones de **«Marco rígido»**:
- 27 de ««MR-21» Columnas W12X65, viga W21X44, placa de extremo con cartabón (troqueles: 12 en el alma); claro 267.8", alto 120.48"»;
- 8 de ««MR-21» Columna W12X65, viga W21X44 (troqueles: 12 en el alma); claro 281.45", alto 119.22", sin la columna del lado B: su viga llega al marco
  de transferencia»;
- 2 de ««MT-24» … (troqueles: 44 en el alma); claro 234.27", alto 120.48", de transferencia»;
- 10 de ««MR-18» … (troqueles: 12 en el alma); claro 234.27", alto 120.48"»;

y cuatro de **«Separador de marco»**, ««SEP-8» W8X18, con 2 placas de extremo», de 51.89", 35.4", 43.45" y 35.45", que suman 132. Los «troqueles» son
los barrenos que la torre le hace a cada viga para atornillar sus separadores: dos marcos con barrenos distintos son dos renglones. Cada marco lleva
dentro las piezas de sus columnas y su viga, como en la página «Marco rígido».

Está mal si: el acero sale fuera de «Estructura», o un marco se cuenta como columnas y viga sueltas.

### OV-05. Las otras opciones
Con la torre de OV-03 abierta en su página, en «Túneles», mira «Lo que decide» y los avisos después de cada paso; no insertes nada:
1. «Cómo llegan las vigas (túnel 1)» = «Recortada, al ras».
2. Regrésala a «Al alma, bajan los postes». «Bajo los marcos de transferencia» = «Más bajo, con aviso».
3. Regrésala a «Respeta el alto libre». «Ancho (túnel central)» = «Libre entre las columnas», y escribe 280 en su caja.
4. Regrésalo a «El de «Rack», entre postes». «Separadores entre marcos (túnel central)» = 0 y, en el túnel 1, 5.
5. Regrésalos a 3. «Cómo se carga (túnel central)» = «Una viga sobre los postes de orilla» y, en «Viga (túnel central)», `PUNTA-21`.
6. Pulsa «Descartar».

Debe verse:
- al abrir la torre en su página, la pestaña lee sola las plantillas del dibujo («Plantillas del dibujo: 3 de marcos rígidos y 2 de vigas.»);
- en el 1, «Lo que decide» ya no dice que bajan: la viga llega al ras, con su patín recortado. Ningún error: la placa de 12" de `PUNTA-21` cabe en lo que
  el recorte deja del alma (con una de 18" saldría un error que lo dice);
- en el 2, el alto de la viga baja a **31** y arriba, un aviso por túnel: «elegiste que el marco de transferencia quede más bajo: bajo el marco de
  transferencia quedan 83.72", 2.88" menos que el alto libre del túnel.»;
- en el 3, al elegir «Libre entre las columnas» su caja empieza en **267.8** (el ancho que ya tenía, menos las dos columnas) y la torre no se mueve; con
  280, el «Ancho del túnel» de «Rack» pasa a **304.2** (280 y las dos columnas) y no se puede escribir: «Lo da el ancho libre entre columnas, en
  «Túneles».»;
- en el 4, «Se dibujan y se cuentan 47 marcos rígidos, 0 vigas y 50 separadores.» y un aviso: «el marco de transferencia del túnel transversal del lado
  B, frentes 9 a 13: hay barrenos que se enciman: los de los separadores caen sobre otros. Cambia cuántos separadores lleva, o la placa de su
  plantilla.» Con 5 separadores, los barrenos de dos de ellos caen sobre los de las placas de `PUNTA-21`;
- en el 5, «12 marcos rígidos, 35 vigas y 132 separadores»: una viga en cada línea del túnel central, de poste de orilla a poste de orilla;
- en el 6, la torre vuelve a lo del dibujo.

### OV-06. La plantilla que cambia en el dibujo
1. En «Viga», abre `SEP-8`, cambia el perfil a **W10X22** y actualiza la plantilla.
2. Regresa a la torre, en «Túneles», y pulsa «Leer plantillas del dibujo». Mira el texto amarillo.
3. «Actualizar». Mira el corte del frente 1 y el BOM.

Debe verse: en el 1, la página ajusta sola la placa de `SEP-8` a la W10X22. En el 2, «La plantilla «SEP-8» cambió en el dibujo: la torre la toma al
actualizar o insertar.»; la torre todavía no cambia, pero «Actualizar» se puede pulsar aunque no hayas cambiado nada más. En el 3, los separadores del
dibujo son W10X22, y en el BOM los cuatro renglones de «Separador de marco» dicen W10X22. El texto amarillo desaparece. Un solo `U` regresa la torre.
«Actualizar todo», en la página del dibujo, también toma la plantilla cambiada.

### OV-07. Quitar un túnel transversal
1. Con la torre abierta en su página, en «Túneles», cambia «Separadores entre marcos (túnel 2)» a 2.
2. En «Rack», quita el túnel transversal 1. Regresa a «Túneles».
3. Pulsa «Descartar».

Debe verse: en el 2, queda un solo túnel transversal, el de los frentes 23 a 27, con **sus** 2 separadores: el acero del túnel quitado se fue con él.

### OV-08. Tus dibujos de siempre no cambian
1. Abre una **copia** de un dibujo tuyo con una torre de un DLL anterior. Nunca el original.
2. Abre la torre en su página y ve a «Túneles». Después «Actualizar» sin cambiar nada.

Debe verse: «Lleva acero en los túneles» sin marcar, y en «Rack» el alto de la viga del túnel que tenía, que se puede escribir. «Actualizar» no cambia
ninguna pieza de la torre ni su BOM. Cierra la copia sin guardar.

## 3. Al terminar

Cierra el dibujo nuevo sin guardar, o guárdalo con otro nombre si quieres conservar las torres. La Owner Validation y la integración en main son
tuyas: anota el resultado de cada caso.
