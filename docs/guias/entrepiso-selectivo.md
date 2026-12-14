# Entrepiso (mezzanine) con el Selectivo

Guía práctica que sale del primer proyecto real de entrepiso hecho con RackCad (diciembre de 2026, I-75):
cómo se modela, cómo se planta en el layout, cómo se verifica y qué falta. Las tres funciones que el
proyecto pidió viven en I-75: el larguero trasero por celda, el poste de barandal y la cabecera tipo del
dibujo. Aquí se cuenta cómo se usan juntas; el detalle de cada función está en el código y sus pruebas.

Nada de esta guía es del cliente: los nombres, medidas y archivos del proyecto se quedan fuera del
repositorio, que es público.

## 1. Cómo se modela

Cada fila del entrepiso es **un rack Selectivo**. Un piso del entrepiso es un **nivel** con larguero en
todos los frentes de la fila; los niveles de carga que quedan debajo son niveles normales.

### 1.1 Alturas

- Los pisos van a la **misma altura en todos los racks**. Se fijan con la altura de cada nivel, no con
  el reparto automático: si un rack reparte distinto, el piso deja de ser continuo.
- El nivel vacío va **arriba**: el piso superior es el último nivel del rack.
- La cabecera lleva **altura manual**. Termina en el entero más cercano al ras de la cara superior del
  larguero del piso superior, no en la altura nominal del nivel.

### 1.2 Tres clases de frente

El mapeo marca cada frente con una de tres clases, y cada clase es un contenido de frente distinto:

| Clase | Qué lleva |
|---|---|
| Módulo | Niveles de carga y los pisos |
| Paso | Solo los pisos: es un pasillo cubierto |
| Columna | Ningún nivel de carga, solo el piso: un frente angosto entre dos estructuras |

Dentro de los módulos hay varias **configuraciones** de pisos (qué carga va en cada piso). Cada
configuración es un contenido de frente distinto y conviene nombrarla en el mapeo, porque es la unidad
con la que se edita (ver la sección 6).

### 1.3 Larguero por lado

Cada celda puede llevar un **larguero trasero** distinto del delantero (I-75). Debe tener la misma ménsula
y el mismo peralte; lo que cambia es la forma del escalón. La regla del proyecto, confirmada por el Owner:

- pisos intermedios: frente con niveles → **escalón invertido**; paso o columna → **con ángulo**;
- piso superior: **con ángulo** en todos los frentes.

Lección: la regla es **por piso**. Copiar la del piso superior a los demás costó una ronda completa del
plano. Confírmala con el Owner en cada proyecto antes de generar los diseños.

### 1.4 Barandal

El poste de barandal es una **extensión por poste**: sube N pulgadas sobre la cabecera. El delantero sube
en el primer fondo y el trasero en el último. Solo aplica a cabeceras formadas.

- A lo largo de la fila, en las orillas, sube **solo el poste del lado de la orilla** en cada cabecera.
- En los extremos de cada fila sube **la cabecera completa**.
- Las caras que dan a otra estructura, o a un pasillo cuyos postes no se dibujan, van **sin barandal**.
- Los largueros del barandal no se dibujan (fuera de alcance).

### 1.5 Cabecera tipo

Todas las cabeceras del entrepiso son iguales, así que se usa una **cabecera tipo del dibujo**: una
cabecera con nombre que siguen todos los postes sin cabecera propia. Una edición cambia todas;
`RACKCABECERATIPO` lleva el cambio a los demás racks del dibujo que usan un tipo con el mismo nombre. El
tipo se rechaza si queda por debajo del nivel de carga superior de algún poste que lo sigue.

## 2. El mapeo va primero

El Excel de mapeo es la fuente de los diseños, no al revés.

- Un renglón por frente: fila, número de frente, clase y configuración.
- Una hoja por línea de rack, una de configuraciones, una de parámetros con su fuente y una de largueros
  de piso con la columna «Piso».
- Los diseños de RackCad se generan del mapeo. Antes de entregar, el BOM de RackCad se coteja contra el
  mapeo: **cero diferencias**.
- Escribe en el mapeo la orientación. Con las plantas a 270°, el lado delantero de RackCad es el lado
  «Arriba» del mapeo, y el trasero, «Abajo».

## 3. Plantar en el layout

- **Paso del frente** = largo del larguero + poste. El largo del larguero se ajusta para que el paso caiga
  en la retícula de celdas del layout: el centro de la celda es el centro del fondo.
- El punto de inserción de cada fila se calcula: origen de la retícula + primera celda × paso.
- Cada rack lleva cuatro vistas en una rejilla aparte: frontal, lateral del poste 1, lateral del primer
  poste junto al pasillo y planta.
- Camino del producto: la primera fila se dibuja en la ventana RackCad. Cada fila nueva sale de
  `RACKDUPLICAR` (rack independiente); se le cambia el nombre, se edita en la ventana y se pulsa
  «Actualizar», que también renombra el bloque. Las laterales se agregan con «Insertar vistas del rack».
- RackCad crece **a la derecha** y conserva el punto de inserción. Si se agrega un frente a la izquierda
  (una columna), la planta hay que moverla un paso a la izquierda con `MOVE`.
- Al agregar frentes cambia la numeración de los postes. Revisa cuál lateral es la del pasillo.

## 4. Verificar

- Las cuatro vistas de un rack deben llevar el mismo diseño.
- Para contar rápido, haz un inventario por bloque con LISP (`tblnext "BLOCK"` + `entnext`): tarda unos
  segundos. Recorrer el modelo por COM tardó más de 10 minutos sin terminar.
- Coteja el dibujo contra el mapeo: los largueros del frontal y los postes de las laterales.
- Haz una copia antes de cada cambio y guarda respaldos con fecha en una carpeta aparte.

## 5. Peso del plano

- Un entrepiso de unas 40 filas dibuja cerca de **10 millones de primitivas**. El 85 % está en las vistas
  frontales: el poste con troquel dibuja miles de arcos y líneas.
- Pon las frontales en una **capa propia** para congelarlas mientras se trabaja: REGEN bajó de unos 7 s a
  unos 2 s. Una frontal que se inserte nueva cae en la capa actual y hay que moverla a mano.
- `ISAVEPERCENT=0` fuerza el guardado completo. Los guardados incrementales habían dejado el archivo al
  doble de su tamaño.
- No uses `WBLOCK` ni `OVERKILL` sobre las vistas. Los datos de RackCad viven en los Xrecords de los
  bloques y en el diccionario del dibujo.

## 6. Plantillas de dibujo

Las plantillas de dibujo (I-76) se aplicaron después, sobre una **copia** del plano terminado: 46 racks,
184 vistas. El dibujo funciona con ellas.

### 6.1 Qué plantillas hacen falta

- **Una plantilla de cabecera**: la cabecera tipo de I-75. No hay que hacerla, porque al abrir el rack se
  convierte sola en plantilla de cabecera con el mismo nombre, y los 46 racks comparten la misma.
- **Una plantilla de frente por contenido de frente**:
  - una por cada configuración de pisos de los módulos (en el proyecto fueron cinco);
  - «Pasillo» para los frentes de paso;
  - «Columna» para las columnas. Hoy tiene el mismo contenido que «Pasillo», pero va aparte para seguir
    al mapeo y poder cambiarla sola.
- Plantillas de nivel: no hicieron falta.

La plantilla de frente lleva los niveles de cada frente que la usa: tarimas, larguero delantero y trasero,
peralte, largo y si cada nivel lleva parrilla y tope. Siguen siendo de cada rack: el fondo, los postes, las
cabeceras, el barandal (una extensión por poste), las holguras, la altura manual y el medio frente.

### 6.2 Cómo se aplican

En la pestaña «Matriz» del Selectivo:

1. En el primer rack de cada clase, se eligen los frentes iguales y se pulsa «Hacer plantilla con este
   frente…».
2. En los demás racks se usa «Plantilla del frente».

La selección de varios frentes pide Ctrl+clic, que no se puede automatizar. Por eso, en el proyecto las
plantillas se aplicaron con un programa que recorre el mismo código de la ventana: abre el rack como lo
abre la página, hace o usa la plantilla, recompone y escribe. Después se comprobó que ningún rack cambiara
en nada más que el enlace a sus plantillas.

### 6.3 Lo que se midió

- La página «Plantillas de dibujo» lee las ocho plantillas con sus usos: la cabecera en 46 racks, y cada
  plantilla de frente en sus racks y frentes. Todas quedan «Al día».
- Se cambió la parrilla de un piso en «Pasillo» y se pulsó «Actualizar 46 racks». Tardó **unos 30 s**.
  Cambiaron solo las piezas esperadas: las parrillas nuevas en los 46 frontales y una pieza en las 46
  laterales del pasillo. Las otras 92 vistas quedaron idénticas.
- Al volver el cambio con otra actualización, las **184 vistas quedaron idénticas al plano original**. El
  producto reescribió los 46 racks sin mover nada más.
- Un «U» deshace una actualización completa: dos «U» dejaron el dibujo como estaba.
- La primera actualización guarda en el dibujo el registro de plantillas de frente. Hasta entonces, la
  página las lee de las copias que lleva cada rack.

Lección: compara el inventario de bloques antes y después de cada prueba (sección 4). Así se ve en
segundos si una actualización tocó algo que no debía.

## 7. Lo que falta

- **Cortes en planta por nivel.** Se simularon con bloques sueltos para que el Owner los viera; no hay
  función. Idea: «corte en planta a una altura», con iniciativa propia.
- No hay largueros de barandal ni cotas de la altura del barandal.
- `RACKMIRROR` no intercambia las extensiones delantera y trasera del barandal.
- Un RackCad anterior a I-75 que reescriba un rack pierde el larguero trasero, porque no hay promoción de
  esquema. Los campos de raíz sí sobreviven.
