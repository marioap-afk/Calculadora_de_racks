# I-93 — Diseño: tabla de referencia y visor local de seis secciones inventadas

Frozen: NO
Estado: espera la revisión de MG-R1.

Unit: `I-93`. Workflow: V2. Archetype: EXTENSION. Rama `architecture/g01-referencia-y-visor`, base `2e47ceeccd203490d5af4d57b7bacbdb2660da67`.
Contrato: [I-93-referencia-y-visor.md](I-93-referencia-y-visor.md). Decisiones: [decisions/I-93.md](../automation/decisions/I-93.md). Discovery: [I-93-discovery.md](I-93-discovery.md).
Revisión de la coordinadora: [I-93-coordinator-review.md](I-93-coordinator-review.md). Cifras de comprobación: [evidencia](../automation/evidence/I-93-evidence.md).

Hasta el Freeze no se escribe código ni la tabla. Una vez congelado es inmutable: todo cambio posterior es una enmienda `A-n` en el registro de decisiones.
Las secciones 1 a 10 son las que se congelan. La 11 es informativa: habla del futuro y no obliga a nada en este lote.

## 1. Autoridad

- **El dibujo lo calcula RackCad.** `RackCad.Application` da contornos, posiciones y dibujos, como manda ADR-0022 §7. El visor llama a sus funciones públicas y no repite ninguna cuenta.
- **La tabla es una referencia escrita aparte.** Sale de las medidas y de las normas, no del motor. Es un dato de prueba: nada de `src/` la lee.
- **El comparador solo mide.** Dice cuánto se separan el dibujo del motor y la tabla. No produce ni corrige el dibujo del motor. Lo único que traza es la tabla, para poder superponerla.
- **El navegador no calcula geometría.** Elige entre dibujos ya hechos, enciende o apaga líneas, amplía, desplaza y enseña medidas ya calculadas.
- **No nace otro inspector.** Es una herramienta de `tools/`, fuera del producto y del paquete, con permiso escrito del Owner (ADR-0023 §6 y decisión 23 de I-36D).

| Pieza | Lugar | Hace |
|---|---|---|
| Tabla | `tools/RackCad.StructuralSections.Visor/tabla/`, un archivo JSON por caso | Coordenadas de referencia, cada una con su cuenta |
| Adaptador | El mismo proyecto, un solo archivo de código | El único que conoce los tipos de RackCad. Los convierte en datos neutrales |
| Comparador | El mismo proyecto, sin tipos de RackCad | Aplica la regla del apartado 5 |
| Exportador y página | El mismo proyecto, sin tipos de RackCad | Escribe un único HTML |
| Pruebas | Una carpeta propia en `tests/RackCad.Tests/` | Las del apartado 8 |

## 2. Las piezas

Todo en pulgadas (ADR-0005). La sección vive en XY y el largo va sobre Z (ADR-0022 §1). El origen es el centroide declarado o el centro de simetría (§2). Todas son inventadas: sin peso, sin
catálogo y con un identificador que empieza por `PRUEBA`.

| Caso | Identificador | Medidas | Detalle | Largo | Posición |
|---|---|---|---|---|---|
| **1. Perfil W** | `PRUEBA-W-W_10X6` | Alto 10, patín 6, alma 0.5, espesor de patín 0.75, k de diseño 1.25 | `Tabulated` | 24 | Sin mover. Origen por simetría |
| **2. Canal** | `PRUEBA-C-C_8X3` | Alto 8, patín 3, alma 0.25, espesor de patín 0.5, k de diseño 1. Centroide declarado a 0.9 de la espalda del alma | `Tabulated` | 18 | Sin mover |
| **3. Ángulo** | `PRUEBA-L-L_6X4` | Ala corta 4, ala larga 6, espesor 0.5, k de diseño 1. Centroide declarado en (1, 2) desde el talón | `Simplified` | 12 | Sin mover |
| **4. Tubo** | `PRUEBA-HSS-RECT-HSS_8X4` | Alto 8, ancho 4, partes planas de 6 y 2, pared nominal 0.5, pared de diseño 0.465 | `Tabulated` | 24 | Sin mover. Origen por simetría |
| **5. Ángulo espejado y girado** | La del caso 3 | Las del caso 3 | `Simplified` | 12 | Espejo y giro de 90° |
| **6. Ángulo colocado** | La del caso 3 | Las del caso 3 | `Simplified` | 12 | Espejo, giro de 90° y colocación: origen **(8, 16, 32)**; eje X de la pieza hacia +Y, eje Y hacia +Z y largo hacia +X |

- **Postura de partida.** Canal: espalda del alma hacia −X y patines hacia +X. Ángulo: talón abajo a la izquierda, ala corta hacia +X y larga hacia +Y.
- **Redondeos.** Filete de W y canal: k menos el espesor del patín, o sea 0.5 en los dos. Tubo: radio exterior (8 − 6)/2 = 1, e interior 1 − 0.5 = 0.5, con la pared nominal (ADR-0022 §9 y §12). La
  punta del patín del canal sale viva, sin redondear, y no se representa la inclinación del patín.
- **Ángulo.** Seis esquinas vivas. La punta redondeada queda fuera (C-1 del Discovery).

**Orden de las operaciones,** el mismo que usa el motor: espejo `x → −x`; giro antihorario; posición `z` a lo largo, en 0 y en el largo; colocación `origen + x·ejeX + y·ejeY + z·ejeZ`.

| Caso | Punto (x, y) de la sección, a la altura z | Punto en el mundo |
|---|---|---|
| 1 a 4 | Sin cambios | (x, y, z) |
| 5 | (−x, y) y después (−y, −x) | (−y, −x, z) |
| 6 | Como el 5 | (8 + z, 16 − y, 32 − x) |

El origen anterior del caso 6, (10, 20, 30), sale del lote. Queda en [ideas futuras](../ideas-futuras.md) como caso para reproducir la línea repetida.

**Otras dos piezas, solo para pruebas.** El **tubo de control**, del apartado 6. Y un **tubo de esquinas vivas** de 4 × 4, pared 0.5 y largo 4 (`PRUEBA-HSS-RECT-HSS_4X4_VIVO`), para comprobar que la distancia
se mide en 3D. Este último no aparece en la página.

### Nombres de las esquinas

`E` es el contorno exterior, en sentido antihorario. `H` es el hueco, en sentido horario. Donde hay redondeo no hay vértice: se nombran los dos puntos donde empieza y acaba el arco.

- **W, canal y ángulo:** E1 es la esquina de abajo a la izquierda de la postura de partida. En el ángulo, el talón.
- **Tubo:** E1 y H1 son el extremo izquierdo de la parte plana de abajo.
- **Con espejo, giro o colocación,** cada esquina conserva su nombre aunque cambie de sitio.
- La página añade la altura: E2 en z = 0 y E2 en z = 12 son dos puntos.

## 3. Las vistas y las posiciones

X, Y y Z son las del mundo, ya con espejo, giro y colocación. La página dice en cada vista desde qué lado se mira.

| Vista | Horizontal | Vertical | Se mira desde |
|---|---|---|---|
| Sección | X | Y | +Z |
| Longitudinal X | Z | Y | −X |
| Longitudinal Y | Z | X | +Y |
| Isométrica | (Y − X)/√2 | (2Z − X − Y)/√6 | (1, 1, 1) |

**Qué se dibuja** (ADR-0022 §13 a §15.b): proyección ortográfica, sin ocultar líneas. Los contornos de los dos extremos y las líneas largas, con el hueco aparte. ADR-0022 no detalla tres cosas, y la
tabla las necesita. Este diseño las fija así, que es como dibuja hoy el motor:

1. Hay una línea larga por cada esquina con nombre, también en los arranques de arco. Las que caen sobre la misma recta y se tocan o se solapan son una sola.
2. Si una línea del hueco cae sobre una exterior, se dibuja solo la exterior.
3. Un contorno visto de canto es una sola recta, abierta, del punto más bajo al más alto. Si es el del hueco y cae sobre el exterior, se aplica la regla 2.

**Giro y espejo.** Cada caso se puede ver girado 0, 90, 180 o 270° y con o sin espejo, en las cuatro vistas. Son valores absolutos: el caso 5 es la posición «espejo sí, 90°».

**Vuelta de cámara de 15°.** Solo en la posición propia de cada caso.

- **Eje:** el Z del mundo, el mismo para todas las piezas, estén colocadas o no.
- **Inclinación:** la de la isométrica, 35.2644° sobre el plano XY (seno 1/√3).
- **Pasos:** 24. El paso k mira desde el ángulo a = k · 15°, contado desde +X hacia +Y. La dirección es (cos a · √(2/3), sen a · √(2/3), 1/√3) y la vertical de la imagen es +Z. Es una vista ortográfica, por
  `SectionViewpoint.Custom`.
- **Control:** el paso 3 (45°) mira desde (1, 1, 1) y tiene que coincidir con la isométrica.

**Dónde hay tabla:** solo en los seis casos, en su posición y en las cuatro vistas. En cualquier otra posición o paso de cámara, la página dice «sin tabla, solo inspección», enseña el largo repetido
y no da veredicto. En cuatro de esos dibujos, todos del caso 6, el motor repite una línea (EXP-08 del Discovery): la página lo dice como defecto conocido del motor.

## 4. Comportamiento observable

Un solo archivo HTML, sin conexión, que se abre con doble clic.

| Control | Qué hace |
|---|---|
| Pieza | Elige uno de los seis casos o el control |
| Giro y Espejo | Cambian la posición de la pieza |
| Cámara | Elige una de las cuatro vistas o un paso de la vuelta. No mueve la pieza |
| Líneas | Enciende o apaga cada papel: contorno, hueco, extremos, líneas largas y líneas largas del hueco |
| Tabla | Superpone la tabla y lista las diferencias |
| Medir | Se eligen dos esquinas por su nombre. Da la distancia real en 3D y sus coordenadas. En las cuatro vistas de la posición propia, también la distancia en el dibujo |
| Ampliar y desplazar | Solo cambian el encuadre. Las coordenadas no se tocan |

La distancia real y la del dibujo llevan rótulos distintos. En un redondeo se miden sus arranques, y la página lo dice. El largo se llama «largo geométrico».

**Qué lleva escrito cada página**

- **Procedencia:** SHA completo del código, y si había cambios sin confirmar o no se pudo comprobar; huella de cada pieza y de cada archivo de la tabla; tolerancias; sistema operativo y versión de .NET. **Sin
  fecha ni hora,** para que dos generaciones den el mismo archivo.
- **Nivel de detalle** junto a cada pieza. En los ángulos: «Esta página usa `Simplified`, con esquinas vivas. RackCad abre los ángulos en `Tabulated`, con curvas. Sus radios no se prueban aquí.»
- **Avisos del motor,** con una nota: están escritos para secciones de AISC, y estas son inventadas. En el canal añade que la punta dibujada es viva, aunque el aviso hable de una redondeada.
- **El veredicto** de cada vista con tabla, y las diferencias.

**Qué no lleva:** rutas, nombres de usuario o de equipo, direcciones de internet, recursos externos, pesos ni datos de clientes.

**Cuándo falla**

| Situación | Qué pasa |
|---|---|
| El motor no coincide con la tabla | La página se genera y dice «No coincide» en esa vista y en la portada. El programa termina con error. No se puede aprobar |
| La huella de una pieza no es la que declara su tabla | No hay página. El programa dice qué caso y las dos huellas |
| Falta un archivo de la tabla, está incompleto o usa un papel que no existe | No hay página |
| El motor rechaza una pieza | No hay página. El programa dice cuál |
| El control no da las diferencias previstas | La página lo dice en la portada. El programa termina con error |
| Git no está disponible | La página se genera y dice que no se pudo comprobar si había cambios |

El HTML se escribe entero o no se escribe. No se cambia ningún fallo del producto.

## 5. La tabla y la regla de comparación

### 5.1 Cómo es la tabla

- **Un archivo por caso.** Lleva la huella de su pieza, sus esquinas y los trazos de sus cuatro vistas. Cada trazo dice su papel, si es cerrado y sus puntos en orden.
- **Coordenadas del mundo:** decimal exacto. **Coordenadas de cada vista:** numerador exacto y divisor, que es 1, √2 o √6. Así no se pierde precisión al escribirlas.
- **Arcos:** centro, radio, extremos y en qué extremo de la pieza están.
- **Cada coordenada lleva la cuenta que la produce,** desde las medidas del apartado 2.
- **Papeles con nombre propio,** no los de RackCad: contorno, hueco, perfil del extremo, perfil del extremo del hueco, línea larga y línea larga del hueco. El adaptador los traduce.

### 5.2 Por qué es independiente

1. La escribe la sesión que designa el Owner, distinta de MG-04 y de MG-R1, con los apartados 2, 3, 5 y 6 y los ADR. No usa la salida del motor, el código de la geometría, la evidencia de esta iniciativa,
   la propuesta G01 ni ninguna otra tabla.
2. Queda versionada antes que el comparador. Lo demuestra el orden de los commits.
3. La revisa MG-R1, que deduce otra vez los ejes desde las normas y comprueba cada cuenta. No la corrige: devuelve observaciones.
4. Después solo cambia con otra revisión de MG-R1.

### 5.3 La regla

Dos palabras: **trazo de la tabla** es una línea o un contorno de la tabla; **trazo entregado**, una curva que da el motor. En cada vista, y por separado para cada papel, la comparación pasa si se cumplen las tres
condiciones:

1. **Nada sobra.** Cada tramo recto del motor cae entero sobre una misma línea de la tabla, a 1e-9 in o menos. Si es un tramo de arco, sus extremos caen sobre el arco, a 1e-9 in o menos, y el tramo no se separa de él más
   de 0.001 in.
2. **Nada falta.** Los tramos del motor cubren cada trazo de la tabla de punta a punta, sin huecos, con las mismas tolerancias.
3. **Nada se repite ni se parte.** El motor entrega tantos trazos como la tabla, y el largo repetido es 0, con 1e-7 in de tolerancia. El largo repetido es la suma de los largos entregados menos el largo que cubren. Cada
   contorno cerrado llega marcado como cerrado y recorre una sola vez cada lado del suyo en la tabla.

**Excepciones: ninguna.** Añadir una exige otra revisión. El dibujo del motor se compara tal como llega, sin limpiarlo, ordenarlo ni quitarle líneas. Es la regla que propuso MG-R1.

**Lo que este diseño concreta**

| Asunto | Cómo queda |
|---|---|
| Arcos en la isométrica | Se deshace la proyección en el plano de ese extremo y se compara con el círculo, con las mismas tolerancias. Las fórmulas se fijan aquí, no se toman del motor. Para un punto (h, v) de la vista en el extremo z: `w = v − 2z/√6`; `x = −(√2·h + √6·w)/2`; `y = (√2·h − √6·w)/2`. Solo hacen falta en los casos 1, 2 y 4, que no están colocados |
| Qué tramo es de arco | El que cae sobre un lado de la tabla que es un arco |
| Dibujar la tabla encima | .NET traza sus arcos con esas mismas fórmulas, a menos de 0.00001 in. No entra en el veredicto |
| Largo repetido de un contorno | Se mide en el plano de la sección; en un arco, ángulo por radio. En las líneas, sobre el dibujo |
| De dónde salen las tolerancias | 1e-9 es `GeometryTolerance.Length`; 0.001, la tolerancia de cuerda del motor; 1e-7, la que usa para unir líneas |

**La diferencia que se enseña** es la mayor distancia de un punto de un dibujo al trazo más cercano del mismo papel en el otro, medida a lo largo de los trazos y en los dos sentidos. Se calcula en .NET, con un error
máximo de 0.00001 in, y se escribe con cuatro decimales.

- Va una cifra por papel. **Un contorno con redondeos da hasta 0.0010 sin que haya error,** porque el motor dibuja cada arco con tramos rectos. Todo lo demás da 0.0000. La página lo explica.
- Si a uno de los dos le falta un papel, la página dice cuál y no da distancia.
- **El veredicto sale de la regla, no de esa cifra.** Una línea repetida da diferencia 0 y, aun así, no coincide.

## 6. Huellas y tubo de control

**Huella de una pieza.** SHA-256 de un texto en UTF-8 con saltos LF, una línea `clave=valor` por dato, en este orden y con punto decimal: `pieza`, `seccion`, `familia`, `detalle`, `medidas`, `centroide`, `largo`, `espejo`,
`giro`, `origen`, `eje_x`, `eje_y`, `eje_z`. El texto sale de los mismos datos que recibe el motor. Los siete textos completos están en la [evidencia](../automation/evidence/I-93-evidence.md) §5.

**Huella de la tabla.** SHA-256 de cada archivo, con los saltos de línea convertidos a LF, porque Git puede cambiarlos en Windows.

| Pieza | Huella |
|---|---|
| `CASO-1` | `aecfd8bf07d74e7ccf650c1d8a2b02c431702ade16a5db4ab220d394d3c8865c` |
| `CASO-2` | `d2c41f06ba6dfca51b475ccebc2e804eebfeaec9cdf79bff9e501f564600435c` |
| `CASO-3` | `7fa80a4e551bfc9c09d07ebabdbad58b0c731ef1b0a906fc7cdb4c5c6449eb84` |
| `CASO-4` | `fc5a54e6d46f30e22b3009aee3075910da1781b8e09639c7638fa07dca2b0ff3` |
| `CASO-5` | `6156c448158fd05687ce0aef3466fdc979159f7dfda288dc978a5a9eb587d9d5` |
| `CASO-6` | `bb10c9a5f64178b0f53017a0e556a73eaa8035153f1439c747d72ab9dc2a9054` |
| `CONTROL-1` | `68edf507d8962327843612f16c0a8aad2982339052006f318a8b5795f04e05c7` |

Comparar una pieza con una tabla que declara otra huella **se rechaza siempre, salvo en el control**.

**El control** es una sola pareja: la pieza `CONTROL-1` y la tabla del caso 4. `CONTROL-1` es el tubo del caso 4 con la pared nominal en 0.465 (`PRUEBA-HSS-RECT-HSS_8X4_CONTROL`), solo en su posición y en las cuatro vistas.

- Sus dos huellas quedan escritas. La de la pieza es la de arriba. La de la tabla del caso 4 no puede existir todavía: se anota en la enmienda A-1 cuando MG-R1 apruebe la tabla, y antes de programar el comparador.
- Lleva siempre el rótulo **«Control: tiene que dar diferencias»**. Nunca cuenta como comparación aprobada ni entra en la suma de la portada.
- Falla si no da estas diferencias, con ±0.0001 in, y ninguna más:

| Vista | Papel | Diferencia |
|---|---|---|
| Sección | Hueco | 0.0350 |
| Longitudinal X y Longitudinal Y | Líneas largas del hueco | 0.0350 |
| Isométrica | Líneas largas del hueco | 0.0286 |
| Isométrica | Contorno del hueco, en sus redondeos | 0.0349 |

- Las esquinas con nombre del hueco se separan 0.0350 en la Sección y 0.0286 en la isométrica.
- El contorno exterior y sus líneas largas coinciden, y el número de trazos no cambia.
- Una prueba pide la misma pareja por la vía normal, y se rechaza.

## 7. Errores que la prueba tiene que detectar

Lista cerrada. Después del Freeze, cada uno se provoca en una copia desechable, con la tabla ya versionada. **Hoy ninguno se ha provocado en el motor:** las separaciones se calcularon dibujando cada error a partir de las
medidas y aplicándole la regla del apartado 5. Están en pulgadas. «Papel» quiere decir que la pieza sale de frente donde iba de canto, o que falta un papel.

### 7.1 En el motor

| ID | Error | Casos que lo detectan | Separación |
|---|---|---|---|
| E-01 | Espejo ignorado | 5 y 6 | 2; isométrica, 1.871 |
| E-02 | Espejo sobre el otro eje de la sección | 5 y 6 | De 2 a 2.5; isométrica, 2.475 |
| E-03 | Giro antes que espejo | 5 y 6 | Igual que E-02 |
| E-04 | Giro en sentido contrario | 5 y 6 | Igual que E-02 |
| E-05 | Espejo y giro después de la colocación | 6 | Sección, 43.6; isométrica, 26.5; papel en las otras dos |
| E-06 | Origen de la colocación ignorado | 6 | De 17.28 a 35.78 |
| E-07 | Ejes de la colocación traspuestos | 6 | Sección, 11.7; isométrica, 10.68; papel en las otras dos |
| E-08 | Largo en sentido contrario | Todos | De 9.798 a 24 |
| E-09 | Origen en el centroide calculado, no en el declarado | 2, 3, 5 y 6 | Caso 2, 0.0795 e isométrica 0.0649. Ángulos, de 0.0107 a 0.0186 |
| E-10 | Alto y ancho cambiados | Todos | De 1.633 a 5.59 |
| E-11 | Pared de diseño en vez de la nominal | 4 | 0.0350; isométrica, 0.0349 en el hueco y 0.0286 en sus líneas largas |
| E-12 | Filete con radio k, sin restar el patín | 1 y 2 | Sección: 0.311 y 0.207. Longitudinales: 0.75 y 0.5. Isométrica: 0.612 y 0.408 |
| E-13 | Arcos cambiados por una recta | 1, 2 y 4 | 0.146 con radio 0.5; 0.293 con radio 1 |
| E-14 | Hueco dibujado encima del contorno exterior | 4 | 0.5, y papel |
| E-15 | Hueco ausente | 4 | Papel |
| E-16 | Faltan todas las líneas largas del hueco | 4 | Papel |
| E-17 | Falta una sola línea larga, probada esquina por esquina | Todos, en la isométrica; además, dos esquinas del canal en Longitudinal X | De 0.354 a 1.414 |
| E-18 | Una línea larga de más | Todos | De 0.25 a 1.5; donde cae sobre otra, largo repetido de 12 a 24 |
| E-19 | Líneas largas corridas un 1 % en la isométrica | Todos | De 0.037 a 0.057 |
| E-20 | Línea repetida entera | Todos | 0. Largo repetido, de 9.798 a 24 |
| E-21 | Línea repetida en una cuarta parte | Todos | 0. Largo repetido, de 2.4495 a 6 |
| E-22 | Línea partida en dos | Todos | 0. Solo cambia el número de trazos |
| E-23 | Línea con un hueco de la mitad de su largo | Todos | De 0.177 a 6 |
| E-24 | Contorno cerrado entregado dos veces | Todos | 0. Largo repetido, de 19.14 a 42.14 |
| E-25 | Contorno entregado sin cerrar | Todos | De 0.020 a 0.5 |
| E-26 | Líneas largas del hueco con el papel de las exteriores | 4 | 0.5; isométrica, 0.408; papel |
| E-27 | Isométrica un 1 % mayor | Todos | De 0.110 a 0.229 |
| E-28 | Isométrica 1.8 veces mayor | Todos | De 8.84 a 18.3 |
| E-29 | Longitudinal X un 1 % más alta | Todos | De 0.03 a 0.18 |
| E-30 | Longitudinal Y un 1 % más alta | Todos | De 0.02 a 0.20 |
| E-31 | Sección reflejada de arriba abajo | 3, 5 y 6 | 3.5, 2 y 30 |
| E-32 | Longitudinal X reflejada de arriba abajo | 3, 5 y 6 | 2.5, 2 y 30.2 |
| E-33 | Longitudinal Y reflejada de arriba abajo | 2, 3, 5 y 6 | 1.2, 2, 2.5 y 28 |
| E-34 | Longitudinal X vista desde el otro lado | Todos | De 12 a 62.24 |
| E-35 | Longitudinal Y vista desde el otro lado | Todos | De 12 a 62 |
| E-36 | Isométrica vista desde (−1, 1, 1) | Todos | De 2.16 a 25.35 |
| E-37 | Isométrica vista desde (−1, −1, 1) | 2, 3, 5 y 6 | De 1.096 a 26.46 |
| E-38 | Todas las vistas de cabeza | Todos | De 1.2 a 30.2 |

- En E-20, E-21, E-22 y E-24 la distancia no ve nada: da lo mismo que un dibujo correcto. Los delatan el número de trazos y el largo repetido.
- E-02, E-03 y E-04 dan el mismo dibujo en los casos 5 y 6. La prueba detecta los tres, pero no dice cuál de ellos es.
- **Los quince errores de MG-03 están aquí:** E-01, E-02, E-03, E-11, E-13, E-16, E-17, E-18, E-19, E-27, E-29, E-30, E-31, E-32 y E-36.
- **Qué no cubre:** el ángulo redondeado, la familia S, el catálogo y las vigas, columnas y marcos de I-88, que dibujan con otro código.

### 7.2 En la página

| ID | Error | Lo detecta |
|---|---|---|
| P-01 | La vertical sale sin invertir | HTML contra plan |
| P-02 | Una curva pierde o cambia su papel | HTML contra plan |
| P-03 | Un contorno pierde la marca de cerrado, o una línea la gana | HTML contra plan |
| P-04 | Falta una curva o sobra una | HTML contra plan |
| P-05 | Las coordenadas salen con coma decimal | Prueba de idioma |
| P-06 | La distancia real se toma en el dibujo | Tubo de 4 × 4 |
| P-07 | Los nombres de las esquinas salen en otro orden | Nombre de cada esquina |
| P-08 | El control se acepta por la vía normal, o cuenta como aprobado | Pruebas del control |
| P-09 | Falta la procedencia, el nivel de detalle o un aviso | Prueba de contenido |
| P-10 | Se cuela una ruta, un nombre del equipo o una dirección de internet | Prueba de privacidad |
| P-11 | La página lleva cuentas de geometría | Guarda de la página |

## 8. Obligaciones: invariante → prueba

Todas en `tests/RackCad.Tests`, que el CI ya ejecuta en Linux y la suite Core en Windows. Una prueba filtrada que selecciona cero casos cuenta como fallo.

| ID | Invariante | Prueba | RED esperado |
|---|---|---|---|
| INV-01 | El motor coincide con la tabla en los seis casos y las cuatro vistas | Las 24 comparaciones con la regla del apartado 5 | Cada E de 7.1, provocado en una copia desechable, falla en todos los casos que dice su fila |
| INV-02 | El comparador ve lo que la distancia no ve | Trazos sintéticos: repetido entero y en parte, partido, con hueco, contorno doble, sin cerrar, papel cambiado o ausente, y arco por recta | Quitar cada una de las tres condiciones deja pasar alguno |
| INV-03 | Cada esquina conserva su nombre (prueba 1) | La coordenada del motor para cada nombre es la de la tabla | Cambiar el orden del contorno |
| INV-04 | La esquina que se mide está en el dibujo (prueba 2) | En las cuatro vistas, cada esquina proyectada cae donde toca: sobre el contorno si se ve de frente, sobre el perfil de su extremo en la isométrica, y sobre el extremo de una línea si se ve de canto | Proyectar las esquinas con otra vista |
| INV-05 | La página enseña el dibujo del motor (prueba 3) | Se leen del HTML las curvas de todas las vistas y posiciones: mismos puntos con la vertical invertida, mismo papel, mismo cierre y mismo número | P-01 a P-04 |
| INV-06 | La distancia real es la de 3D (prueba 4) | En el tubo de 4 × 4, de (−2, −2, 0) a (2, 2, 4) da 6.9282, aunque en la isométrica coincidan | P-06, que daría 0 |
| INV-07 | La página no calcula geometría (prueba 5) | Guarda sobre el HTML: sin raíces, trigonometría, potencias ni matrices | P-11 |
| INV-08 | El control falla como debe, y solo él puede comparar huellas distintas | Las diferencias del apartado 6; el rechazo por la vía normal; que no cuenta como aprobado | Ponerle pared 0.5; dejar pasar huellas distintas |
| INV-09 | Sin la huella correcta o con la tabla incompleta no hay página | Una medida cambiada, un archivo de menos y un papel desconocido | Ignorar la huella |
| INV-10 | Cada página dice de dónde sale y qué detalle usa | Se busca cada dato del apartado 4 en el HTML | P-09 |
| INV-11 | La página no lleva datos ajenos | Se buscan rutas, usuario, equipo y direcciones de internet en el HTML generado | P-10 |
| INV-12 | El idioma del equipo no cambia nada | Se genera en dos culturas y se compara el archivo | P-05 |
| INV-13 | Dos generaciones en el mismo equipo dan el mismo archivo | Igualdad exacta | Escribir la hora |
| INV-14 | La vuelta de cámara es la del apartado 3 | 24 direcciones, el paso 3 igual a la isométrica, el rótulo «sin tabla» y el largo repetido | Cambiar el eje o la inclinación |
| INV-15 | El visor queda fuera del producto | Guarda: `net8.0`, sin paquetes, solo depende de Application, está en la solución y en las pruebas, ni `src/` ni `deploy/` lo nombran, y nada de `src/` lee la tabla | Añadir un paquete o una referencia desde el Plugin |
| INV-16 | Solo el adaptador conoce RackCad | Guarda: ningún otro archivo del visor nombra `RackCad.Application` ni `RackCad.Domain` | Usar un tipo de RackCad en el comparador |
| INV-17 | Una diferencia nunca pasa desapercibida | Con una pieza que no coincide con su tabla: «No coincide» en la vista y en la portada, y el programa termina con error | Que la portada diga «Coincide» |

Ninguna prueba lleva límite de tiempo.

## 9. Owner Validation

Una página, un doble clic, sin conexión y sin AutoCAD. Si un punto falla, no se aprueba. Todas son de la unidad `I-93`.

| ID | Escenario | Qué tiene que verse |
|---|---|---|
| OV-01 | Caso 3, Sección | Las alas se juntan abajo a la izquierda y la larga sube |
| OV-02 | Caso 5, Sección | Se juntan arriba a la derecha y la larga va hacia la izquierda |
| OV-03 | Caso 3, Isométrica: medir de E2 en z = 0 a E6 en z = 12 | 14.0000 in reales y 11.4310 en el dibujo |
| OV-04 | La misma medida en los casos 5 y 6 | 14.0000 in reales y 12.7541 en el dibujo |
| OV-05 | Caso 4: apagar y encender el hueco | Desaparecen y vuelven solo sus líneas |
| OV-06 | Encender la tabla en los seis casos y las cuatro vistas | «Coincide» en las 24. Diferencia 0.0000, salvo en los contornos con redondeos (casos 1, 2 y 4, Sección e Isométrica), que dan 0.0010 como mucho |
| OV-07 | Control | El rótulo «Control: tiene que dar diferencias». Señala 0.0350 en Sección y longitudinales; en la isométrica, 0.0286 en las líneas largas y 0.0349 en el hueco |
| OV-08 | Una posición o un paso de cámara fuera de los seis casos | «Sin tabla, solo inspección» |
| OV-09 | Leer la procedencia y los avisos | SHA, huellas, detalle de la pieza y, en los ángulos, que RackCad los abre con curvas |

OV-03 se comprueba a mano: de (3, −2, 0) a (−1, 4, 12) hay −4, 6 y 12, y √(16 + 36 + 144) = 14.

El Owner aprueba una página concreta. Su SHA-256 se anota en la evidencia. La integración es otro permiso.

## 10. Pasos, alcance y no-objetivos

Cada paso cierra con su resultado observado, el CI de su propio commit en verde y la revisión de la coordinadora, antes de abrir el siguiente.

| Paso | Resultado verificable |
|---|---|
| **G1. La tabla** | Los seis archivos versionados por la sesión designada, sin comparador en la rama. Dictamen de MG-R1 sobre ese SHA. Enmienda A-1 con las seis huellas de la tabla, incluida la del control |
| **G2. Motor contra tabla** | Adaptador, lector, comparador y control. INV-01 a INV-04, INV-06, INV-08, INV-09, INV-15 e INV-16 en verde. Los 38 errores de 7.1 provocados en una copia desechable, con el resultado de cada uno en la evidencia. Suite Core completa en Linux |
| **G3. La página** | Exportador, HTML y guía. INV-05, INV-07, INV-10 a INV-14 e INV-17 en verde. Los 11 errores de 7.2 provocados. La página se abre sin conexión. Suite Core completa en Linux |
| **G4. Cierre** | READY-01 a READY-09 de [INITIATIVE_LIFECYCLE](../INITIATIVE_LIFECYCLE.md), con merge donde piden rebase, por excepción del Owner. En este orden: las dos medidas de ADR-0003 (protección I-94 lista para integrar e inventario de la PC de trabajo, documentado); merge de `origin/main`; CI verde sobre el SHA exacto; conformidad de MG-R1 y de la coordinadora sobre ese SHA; en Windows, suites Core y UI completas y compilación de la interfaz y del Plugin con las DLL de AutoCAD 2025 instaladas; aprobación de la página con su SHA-256. Después, y por separado, la orden de integrar |

**Quién hace qué**

| Tarea | Responsable |
|---|---|
| Coordinación, adaptador, comparador, página, pruebas y guía | MG-04 |
| Archivos de la tabla | La sesión que abra el Owner después del Freeze. Solo escribe en `tabla/` |
| Revisión del diseño, de la tabla y conformidad final | MG-R1 |
| Cierre en Windows | Una sesión local con AutoCAD 2025 |
| Aprobar la página e integrar | El Owner |

**Archivos.** Nuevos: el proyecto del visor con su tabla, su carpeta de pruebas, una guía en `docs/guias/` y los documentos de I-93. Existentes que se editan: `RackCad.sln`, `tests/RackCad.Tests/RackCad.Tests.csproj`,
`docs/ROADMAP.md`, `docs/ideas-futuras.md` y, solo al cerrar, `docs/HANDOFF.md`. La lista se comprueba al cerrar contra el diff real. Cualquier otro archivo devuelve el diseño a revisión.

**No-objetivos.** Cambiar `src/`, `assets/`, `deploy/`, `eng/`, `.github/` o un ADR. Corregir la línea repetida, la punta del ángulo o cualquier otro defecto del motor. Canal de patines desiguales, familia S, catálogo, Cantilever,
BOM, cotizador, RAM Elements y RACKSECCION. Giro libre, sólidos y líneas ocultas. Publicar el visor en internet, montar servicios o cambiar el CI. Los lotes 2 y 3.

**Persistencia y compatibilidad.** Ningún documento de RackCad cambia. La página no se versiona. La tabla es un dato de prueba y no promete compatibilidad. **Puntos de extensión:** ninguno.

**Marcha atrás:** revertir la integración. Nada instalado ni guardado depende de este lote.

**Paquetes de AutoCAD.** Fuera del trabajo «Build Plugin without AutoCAD» del CI no se usa `UseAutoCADNuGetReferences=true` para obtener los paquetes ni para compilar el Plugin, tampoco en la nube. Vale para todo encargo que salga de este diseño.

**Cuándo se para.** Si reaparece una línea repetida en uno de los 24 dibujos. Si el motor y la tabla difieren y el error no es de la tabla. Si hace falta tocar un archivo fuera de la lista, un ADR o una excepción.

## 11. Evolución futura (informativa, no se congela)

El Owner quiere que el motor geométrico llegue a ser una biblioteca independiente de AutoCAD, WPF, Windows y Excel ([decisión](../automation/decisions/I-93.md) §2). Esta sección dice qué falta y qué cuida este lote para no estorbar. **No hay ninguna
decisión de esa arquitectura que sea imprescindible tomar ahora.** Las del lote 2 las toma el Owner antes de registrarlo.

### 11.1 Qué se puede hacer ya, y dónde

| Dónde | Qué |
|---|---|
| **Linux, hoy** | Todo el cálculo de `RackCad.Domain` y `RackCad.Application`: geometría, sistemas, BOM y la suite Core. Con este lote, también ver y medir seis piezas en una página |
| **Linux, pero solo a través de `RackCad.Application`** | El motor geométrico. Está en dos carpetas. En la general, solo un archivo conoce a RackCad; en la de secciones, ocho reciben la definición de la sección del catálogo. No se puede usar sin arrastrar todo Application |
| **Windows** | La interfaz WPF, sus pruebas y la compilación local del Plugin |
| **AutoCAD 2025** | Dibujar, los comandos y probar el paquete instalado |

### 11.2 Qué podría estorbar, y cómo lo evita este lote

| Riesgo | Qué se hace |
|---|---|
| Que el visor quede atado a los tipos de RackCad | Un solo archivo adaptador los conoce (INV-16). Con una biblioteca, solo cambia ese archivo |
| Que la tabla hable el idioma del motor | Papeles y esquinas con nombre propio. La tabla sirve igual para otro motor |
| Que nazca una segunda cuenta | El visor no calcula geometría, y el comparador solo mide |
| Que las pruebas no se puedan llevar a otro proyecto | Van en su carpeta. Las del comparador y la tabla no usan tipos de RackCad |
| Que la página pida un programa instalado | Un solo archivo, sin servicios, pensado también para pantalla táctil y ancho de teléfono. Se probará en Chromium. En un teléfono real no se ha probado, y publicarla en internet no está autorizado |

### 11.3 Hacia dónde apuntan las dependencias

Cada flecha va de quien usa a quien es usado. El núcleo no conoce a nadie.

```text
  visor de revisión        adaptador de AutoCAD
          │                        │
          └───────────┬────────────┘
                      ▼
               representaciones
     (vistas, cámara, papeles, dibujo neutral)
                      │
                      ▼
  generadores ─► piezas resueltas ◄─ ─ cotizador, RAM Elements
  de sistemas         │                (posibles, sin diseñar)
                      ▼
               núcleo geométrico
  (puntos, contornos, marcos, transformaciones)
```

Las representaciones y los generadores también usan el núcleo directamente. Los generadores no conocen las representaciones, y ni el núcleo ni las piezas conocen AutoCAD, WPF, Windows ni Excel. Hoy todo lo que está bajo el visor y el adaptador vive junto en `RackCad.Application`.

### 11.4 Lote 2: las dos formas de separar el núcleo

- **A. Mismas fuentes, compiladas dos veces:** dentro de `RackCad.Application` y, aparte, en un proyecto suelto.
- **B. Biblioteca .NET independiente,** que `RackCad.Application` referencia. Es la quinta DLL.

| Criterio | A | B |
|---|---|---|
| Independencia comprobable | Sí, si el CI compila el proyecto suelto | Sí. El compilador impide que conozca a RackCad |
| Simplicidad | Nada nuevo que instalar, pero dos copias compiladas de lo mismo | Una sola copia. Una DLL más |
| Identidad de los tipos | Dos tipos `Contorno` distintos con el mismo nombre | Uno solo |
| Usar la biblioteca y RackCad a la vez | **No compila.** Lo comprobé: error CS0433 | Sí |
| Pruebas y CI en Linux | Sí. Las pruebas de la copia suelta no prueban la que se instala | Sí. Se prueba la misma DLL que se instala |
| Compatibilidad con lo guardado | Igual | Igual. Ningún documento guarda estos tipos |
| Instalación | No cambia | Cambian seis listas de archivos y hay que instalar y probar en AutoCAD. Un paquete sin esa DLL pasa hoy las verificaciones |
| Normas | ADR nuevo | ADR nuevo, revisar ADR-0003 (su paquete «de cuatro DLL»), ADR-0012 y [ARCHITECTURE](../ARCHITECTURE.md) |
| Mantenimiento | Cada cambio se compila y prueba dos veces | Un proyecto con su versión y su contrato |
| Marcha atrás | Revertir | Revertir y reinstalar el paquete de cuatro |
| Ensayado | La parte de cuatro DLL (MG-01). El proyecto suelto, no | El cálculo: 48 528 y 1 120 dibujos idénticos en Linux. En AutoCAD, no |

**Recomendación: B.** Cambia lo que decía la propuesta G01 v2, y el motivo es la dirección del Owner. A era mejor mientras nadie más usara el motor. Si lo van a usar el visor, los sistemas, el cotizador o RAM Elements, A falla
justo ahí: un programa no puede usar a la vez el motor suelto y RackCad. B cuesta más una sola vez, en la instalación.

**Qué falta demostrar antes de elegir B:** que AutoCAD 2025 carga el paquete de cinco DLL; que la verificación detecta si falta una, sacando la lista de las referencias reales; que se puede instalar el de cuatro, el de cinco y
otra vez el de cuatro; y que ninguna rama abierta queda rota. **Si la carga en AutoCAD falla,** queda A.

### 11.5 Reparto futuro entre sesiones

| Módulo | Contrato común | Depende de | Punto de reunión |
|---|---|---|---|
| Núcleo geométrico | Contornos, marcos, transformaciones y tolerancias | Nada | La tabla y la comparación de dibujos antes y después |
| Piezas resueltas | Identidad, sección, largo y colocación | Núcleo | Lista de piezas de un sistema de prueba |
| Cada sistema (Selectivo, Cantilever…) | Entrada del diseño → piezas | Piezas y núcleo | Sus dibujos y BOM de referencia |
| Representaciones | Piezas → curvas con papel | Piezas y núcleo | La tabla |
| Visor | Curvas → página | Representaciones | La aprobación del Owner |
| Adaptador de AutoCAD | Curvas → entidades | Representaciones | Instalación y prueba en AutoCAD |

Un responsable por módulo y por contrato. Un contrato cambia primero, en su propia entrega, y los demás lo reciben después. Así dos sesiones no escriben el mismo archivo.

### 11.6 Qué prueba haría falta para cada cambio

Propuesta para discutir. **Hoy no cambia nada:** cada gate y cada Candidato pasan todo lo que piden [AGENTS](../../AGENTS.md) y [WORKFLOW](../WORKFLOW.md).

| Prueba | Cuándo la pediría |
|---|---|
| Rápida del módulo | En cada cambio del módulo |
| De compatibilidad entre módulos | Al cambiar un contrato o consolidar entregas |
| Suite Core completa | Al consolidar, y en todo Candidato |
| WPF | Si cambia la interfaz o un contrato que usa, y en todo Candidato |
| Compilar el Plugin | Si cambia el adaptador o un contrato que usa, y en todo Candidato |
| AutoCAD real | Si cambia el dibujo, un comando o el paquete |

**Al consolidar varias entregas:** comparación de dibujos y BOM antes y después, la tabla en verde, suites completas sobre el SHA unido y la lista de DLL del paquete. **Qué normas habría que revisar:** AGENTS (Core completa en cada gate), WORKFLOW (cuatro
trabajos obligatorios del CI en cada push), ADR-0006, ADR-0012, ARCHITECTURE y el propio CI. Cada una, con decisión del Owner.

### 11.7 Cómo medir si se gana tiempo

- **Tiempo transcurrido:** de la primera publicación de una rama a su integración, y duración de cada trabajo del CI, leídos de GitHub.
- **Corridas repetidas:** cuántas veces corre una suite completa sobre un cambio que no toca su módulo, y cuántas se repiten sin cambiar código.
- **Fallos detectados:** en qué prueba apareció cada uno, y cuáles escaparon hasta AutoCAD o el Owner. Es el control: si los escapes suben, el ahorro no vale.

**Medido hoy,** en tres corridas del CI: la suite Core tarda de 335 a 394 s; la de interfaz, en dos partes, de 206 a 348 s cada una; la interfaz, de 69 a 93 s; y el Plugin, de 99 a 159 s. Corren a la vez. **No hay ninguna medida de lo que ahorraría separar módulos,** y
aquí no se estima.
