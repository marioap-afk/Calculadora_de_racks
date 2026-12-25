# I-93 — Evidencia

Registro de lo comprobado, con su fecha y su versión. Contrato: [I-93](../../initiatives/I-93-referencia-y-visor.md). Diseño: [I-93-freeze.md](../../initiatives/I-93-freeze.md).

> **Para la sesión que escriba la tabla:** no uses este documento. Contiene coordenadas y recuentos que ya se compararon con el motor. Tus fuentes son las del diseño §5.2.

## 1. Publicaciones y CI

| Commit | Qué es | Corrida del CI (push) | Resultado |
|---|---|---|---|
| `908d54127c9134eb99783a21d1e2f857f09d15f4` | Reclamo del ID | [51820179962](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51820179962) | Los cuatro trabajos obligatorios, en verde |
| `71c8d4059eed53cb7c8951964be326be5a632301` | Contrato, decisión y fila del ROADMAP | [51820382691](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51820382691) | Los cuatro trabajos obligatorios, en verde |
| `d2ab5e93668c7348893863fe486dfab41cc0961e` | Discovery, revisión de la coordinadora y primera redacción del diseño | [51822611940](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51822611940) | Los cuatro trabajos obligatorios, en verde |
| `70c685d83ed86ae87a684ed984b64c704198765d` | Primera redacción del diseño, revisada por MG-R1: `CHANGES REQUIRED` | [51822721384](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51822721384) | Los cuatro trabajos obligatorios, en verde |
| `b49b7d8fb99f390fd20b6c1509a8dadb46cca04e` | Paquete v1 | [51823594484](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51823594484) | En verde al segundo intento. En el primero falló una prueba de interfaz, `H200RenameWindowTests.ALineIsLookedAtAgainWhenItChangesAndTheTakenOutWithAReasonStay`. El commit solo cambia documentos. Se repitió una vez lo fallido |
| `b3b6d9e8c45ec5331ccb005b1d362bb29407105e` | Segunda redacción del diseño, la que se somete a MG-R1 | [51830068143](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51830068143) | Los cuatro trabajos obligatorios, en verde al primer intento |
| `9a49e99689946905064f89c2d2b17efecbf098ab` | Paquete v2. El diseño no cambia | [51830970586](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51830970586) | Los cuatro trabajos obligatorios, en verde al primer intento |
| `04813fd9ff3967c4cc71caa4268f252f4083897f` | Dictamen `AGREED` de MG-R1. El diseño no cambia | [51841588040](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51841588040) | Los cuatro trabajos obligatorios, en verde al primer intento |
| `72f58b83d963d113d567067e024dc829473d58eb` | **Freeze** | [51841606019](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51841606019) | Los cuatro trabajos obligatorios, en verde al primer intento |

La corrida de cada publicación se anota en la siguiente: un commit no puede llevar su propio resultado.

**Identidad del Freeze**

| | |
|---|---|
| Versión acordada | Commit `b3b6d9e8c45ec5331ccb005b1d362bb29407105e`, blob `729f74b0b80f15e9176f0be8f0d5604c54bb536e` |
| Commit de Freeze | `72f58b83d963d113d567067e024dc829473d58eb`. Solo toca ese archivo |
| Blob congelado de `docs/initiatives/I-93-freeze.md` | `c2d5167fe92aed0ffc65b22ad318f422993094c3` |
| Diferencia con la versión acordada | Dos líneas, la 3 (`Frozen`) y la 4 (`Estado`), con el texto del §6 del dictamen |

## 2. Cómo se midió

- **Fecha y equipo:** 2026-12-25, en Linux, con el SDK de .NET 8. Base `2e47ceeccd203490d5af4d57b7bacbdb2660da67`, sin modificar.
- **Programa que llama al motor.** Usa `StructuralSectionGeometryFactory.Build`, `PrismaticSectionInstance.Create` y `StructuralSectionPlanBuilder.Build` de `RackCad.Application`, y escribe lo que devuelven.
- **Cuentas aparte.** Un cálculo en Python que parte de las medidas y no llama al motor. Con él se aplicó la regla del diseño §5.3 y se dibujaron los errores del §7.1.
- **Los dos son desechables.** No están en el repositorio. No son la tabla, el comparador ni el visor.
- **No se usó** `UseAutoCADNuGetReferences=true`, ni se compiló el Plugin.

## 3. Los seis casos contra el motor

| Comprobación | Resultado |
|---|---|
| 24 dibujos con la regla del diseño, caso 6 en (8, 16, 32) | Pasan los 24. 147 trazos entregados de 147: 11 en Sección, 35 en Longitudinal X, 37 en Longitudinal Y y 64 en Isométrica |
| Diferencia máxima en tramos rectos | 7.6e-15 in |
| Mayor separación entre un tramo y su arco | 0.00095 in |
| Caso 6 en (10, 20, 30), isométrica | **Falla:** 6 líneas largas donde hay 5, 9.3897 in de largo repetido. Las otras tres vistas pasan |

**Qué es de quién.** El origen (8, 16, 32) lo propuso MG-R1 a partir de cuentas propias que imitan el motor. La reproducción en el motor es de esta sesión.

**Sensibilidad del origen nuevo**

| Prueba | Resultado |
|---|---|
| Giro de 90° movido hasta 16 pasos del último decimal en cada sentido, cuatro vistas: 132 dibujos | 130 bien. Repiten línea la isométrica a −15 y a −16 pasos |
| Lo mismo, sin colocar la pieza: 132 dibujos | Ninguno repite |
| 1 728 orígenes con los mismos ejes (12 valores por eje) | 807 repiten línea |

**Esquinas del caso 6 en el mundo,** en X = 8 y en X = 20

| | E1 | E2 | E3 | E4 | E5 | E6 |
|---|---|---|---|---|---|---|
| (Y, Z) | (18, 33) | (18, 29) | (17.5, 29) | (17.5, 32.5) | (12, 32.5) | (12, 33) |

A mano, para E2 en z = 0: la esquina (3, −2) pasa a (−3, −2) con el espejo y a (2, −3) con el giro. Con la colocación, (8 + 0, 16 + 2, 32 − 3) = (8, 18, 29).

**Tamaño y trazos por vista.** Contornos o perfiles, líneas largas y, en el tubo, líneas largas del hueco.

| Caso | Sección | Longitudinal X | Longitudinal Y | Isométrica |
|---|---|---|---|---|
| 1 | 6 × 10; 1 | 24 × 10; 2 y 6 | 24 × 6; 2 y 6 | 11.3137 × 26.1279; 2 y 14 |
| 2 | 3 × 8; 1 | 18 × 8; 2 y 6 | 18 × 3; 2 y 4 | 7.7782 × 19.1877; 2 y 9 |
| 3 | 4 × 6; 1 | 12 × 6; 2 y 3 | 12 × 4; 2 y 3 | 7.0711 × 12.4516; 2 y 5 |
| 4 | 4 × 8; 2 | 24 × 8; 2, 4 y 2 | 24 × 4; 2, 4 y 2 | 7.6569 × 24.0166; 4, 6 y 6 |
| 5 | 6 × 4; 1 | 12 × 4; 2 y 3 | 12 × 6; 2 y 3 | 7.0711 × 12.4516; 2 y 5 |
| 6 | 12 × 6; 2 y 3 | 4 × 6; 1 | 4 × 12; 2 y 3 | 12.7279 × 10.6145; 2 y 5 |

**Papeles y rectas de canto,** con el motor, para las cuatro reglas del diseño §3 (medido al preparar la segunda redacción)

| Vista | Qué entrega el motor |
|---|---|
| A lo largo: Sección en 1 a 5, Longitudinal X en 6 | Un contorno cerrado, con papel de contorno. En el tubo, además el hueco, cerrado y con papel de hueco. Ninguna línea larga |
| De canto: Longitudinal X en 1 a 5, Longitudinal Y en todos, Sección en 6 | Dos rectas abiertas con papel de perfil del extremo. En el tubo, ninguna del hueco: caen sobre las exteriores |
| Isométrica | Dos perfiles cerrados. En el tubo, además dos del extremo del hueco |
| Longitudinal Y del caso 6 | Rectas de canto horizontales: de (29, 8) a (33, 8) y de (29, 20) a (33, 20) |

## 4. Todos los dibujos de la página

336 dibujos: por caso, cuatro giros con y sin espejo en las cuatro vistas, y 24 pasos de cámara en su posición. Los 24 con tabla no repiten línea. De los 312 sin tabla repiten unos pocos, todos del caso 6.

**Medido en el motor, en Linux.** El resultado cambia según cómo se escriba la misma dirección de cámara, con a = k · 15°:

| Dirección del paso k | Repiten | Cuáles |
|---|---|---|
| **(cos a · √(2/3), sen a · √(2/3), 1/√3), la del diseño §3** | **3** | Isométrica sin espejo a 0° y a 180°, y paso de 135°. 9.3897 in cada uno |
| Con la inclinación e = arcotangente de 1/√2: (cos a · cos e, sen a · cos e, sen e) | 4 | Las dos isométricas y el paso de 45°, 9.3897; y el paso de 180°, 4.0705 |
| (√2 · cos a, √2 · sen a, 1) | 4 | Los mismos que la anterior |
| (cos a, sen a, 1/√2) | 3 | Las dos isométricas y el paso de 45°, 9.3897 |

- **Corrección.** La primera redacción daba «cuatro» con la segunda fila, que no es la dirección que escribe el diseño.
- **Ejes de cámara.** En las cuatro formas, los tres ejes del paso de 45° difieren de los de la isométrica en 1.1e-16 como mucho. Con 1e-9 de tolerancia, INV-14 pasa.
- **Conjunto mayor.** Con la vuelta en todas las posiciones son 1 344 dibujos. Con las dos primeras formas repiten 15, pero no los mismos 15.
- El control no repite ninguna línea.

**Declarado por MG-R1, en un cálculo suyo que imita el motor.** También 15 de 1 344, y tres en la página: los mismos que da el motor con la dirección del diseño. Probó la dirección de 45° escrita de seis maneras, y en cuatro
aparece la línea repetida. No es una ejecución del motor.

**Windows:** sin medir.

## 5. Textos de las huellas

Los siete, separados por una línea en blanco que no forma parte del texto. Cada uno acaba en un salto de línea. Los identificadores se obtuvieron de `StructuralSectionId.Create`.

```text
pieza=CASO-1
seccion=PRUEBA-W-W_10X6
familia=W
detalle=Tabulated
medidas=alto=10;patin=6;alma=0.5;espesor_patin=0.75;k=1.25
centroide=simetria
largo=24
espejo=no
giro=0
origen=0;0;0
eje_x=1;0;0
eje_y=0;1;0
eje_z=0;0;1

pieza=CASO-2
seccion=PRUEBA-C-C_8X3
familia=Channel
detalle=Tabulated
medidas=alto=8;patin=3;alma=0.25;espesor_patin=0.5;k=1
centroide=0.9;0
largo=18
espejo=no
giro=0
origen=0;0;0
eje_x=1;0;0
eje_y=0;1;0
eje_z=0;0;1

pieza=CASO-3
seccion=PRUEBA-L-L_6X4
familia=Angle
detalle=Simplified
medidas=ala_corta=4;ala_larga=6;espesor=0.5;k=1
centroide=1;2
largo=12
espejo=no
giro=0
origen=0;0;0
eje_x=1;0;0
eje_y=0;1;0
eje_z=0;0;1

pieza=CASO-4
seccion=PRUEBA-HSS-RECT-HSS_8X4
familia=HssRectangular
detalle=Tabulated
medidas=alto=8;ancho=4;plano_alto=6;plano_ancho=2;pared_nominal=0.5;pared_diseno=0.465
centroide=simetria
largo=24
espejo=no
giro=0
origen=0;0;0
eje_x=1;0;0
eje_y=0;1;0
eje_z=0;0;1

pieza=CASO-5
seccion=PRUEBA-L-L_6X4
familia=Angle
detalle=Simplified
medidas=ala_corta=4;ala_larga=6;espesor=0.5;k=1
centroide=1;2
largo=12
espejo=si
giro=90
origen=0;0;0
eje_x=1;0;0
eje_y=0;1;0
eje_z=0;0;1

pieza=CASO-6
seccion=PRUEBA-L-L_6X4
familia=Angle
detalle=Simplified
medidas=ala_corta=4;ala_larga=6;espesor=0.5;k=1
centroide=1;2
largo=12
espejo=si
giro=90
origen=8;16;32
eje_x=0;1;0
eje_y=0;0;1
eje_z=1;0;0

pieza=CONTROL-1
seccion=PRUEBA-HSS-RECT-HSS_8X4_CONTROL
familia=HssRectangular
detalle=Tabulated
medidas=alto=8;ancho=4;plano_alto=6;plano_ancho=2;pared_nominal=0.465;pared_diseno=0.465
centroide=simetria
largo=24
espejo=no
giro=0
origen=0;0;0
eje_x=1;0;0
eje_y=0;1;0
eje_z=0;0;1
```

## 6. El tubo de control

Pared nominal 0.465 contra las cuentas del caso 4, con el motor:

| Vista | Papel | Diferencia |
|---|---|---|
| Sección | Hueco | 0.0350 |
| Longitudinales | Líneas largas del hueco | 0.0350 |
| Isométrica | Líneas largas del hueco | 0.0286 |
| Isométrica | Perfil del extremo del hueco | 0.0349 |

El número de trazos no cambia: 2, 8, 8 y 16. Lo delatan «sobra» y «falta».

## 7. Errores del diseño §7.1

Los 38 se dibujaron a partir de las medidas y se les aplicó la regla. Los 38 dan rojo en los casos que indica el diseño. **No se provocaron en el motor:** eso toca en G2, con la tabla ya versionada.

**E-19, cómo se calculó.** Cada línea larga de la isométrica sale de su esquina con x e y por 0.99, medidas desde el origen de la sección. Los perfiles de los extremos no cambian. Repetido el 2026-12-25: 0.0572 en el caso 1, 0.0438
en el 2 y 0.0374 en los demás. MG-R1 no lo pudo reproducir porque el diseño no decía respecto a qué se corría.

La lista de quince errores de MG-03 se leyó completa en el registro de su sesión. El que faltaba por identificar es «Longitudinal Y un 1 % más alta».

## 8. ¿Basta el texto para escribir la tabla?

Prueba del 2026-12-25 para F-03. Un lector nuevo, un agente que lanzó MG-04, recibió solo los apartados 2, 3, 5 y 6 del diseño, ADR-0005 y ADR-0022, en una carpeta aparte. Tenía prohibido el repositorio y no sabía el resultado.

| Paso | Resultado |
|---|---|
| Deducir los 24 dibujos con la primera versión de las reglas nuevas | Papeles, cierre, recuentos (11, 35, 37 y 64), rectas de canto y esquinas del caso 6, iguales a los del motor |
| Decir qué tuvo que suponer | Hacia dónde va el alto del W y del tubo, la altura del origen del canal, si patín y alas son medidas totales, y qué arco es cada redondeo. También señaló textos ambiguos |
| Corregir el diseño y volver a preguntarle | Sus 14 puntos, cerrados. Sin nada más que suponer para coordenadas, papeles, cierre y arcos. Cuatro retoques más, ya hechos |

El motor confirma lo que ahora dice el texto: W de −3 a 3 en X y de −5 a 5 en Y; canal de −0.9 a 2.1 y de −4 a 4; ángulo de −1 a 3 y de −2 a 4; tubo de −2 a 2 y de −4 a 4.

**Límites.** No es una revisión independiente: lo lanzó MG-04. Al arrancar heredó el mensaje del Owner, que adelanta en palabras parte de las reglas 3 y 4, sin coordenadas ni recuentos. En la segunda pasada ya no era un lector nuevo.
No es la tabla ni la sustituye, y quien la escriba no debe ver esta sección.

## 9. Sin ejecutar

El visor, la tabla, el comparador y sus pruebas, que no existen. Los errores provocados en el motor. Windows, la suite de interfaz y la compilación local del Plugin. AutoCAD. La página en un navegador o en un teléfono. La limpieza de paquetes
en la PC de trabajo no la hace ni la comprueba esta sesión (apartado 10). **Aprobación humana de geometría: ninguna.**

## 10. Las dos medidas de ADR-0003 que pide G4

Estado al 2026-12-25. **Ninguna está cumplida y G4 sigue abierto.**

| Medida | Estado | Qué falta |
|---|---|---|
| Protección I-94, lista para integrar | Pendiente, en su propia rama | Que INF-01 la termine |
| Inventario de la PC de trabajo y retirada de lo que confirme el Owner | **Declarado por INF-02:** retiró las nueve entradas que confirmó el Owner, que son los tres paquetes extraídos y sus seis entradas de la caché de descargas, y repitió el inventario. De 24 registros quedan 15, que según INF-02 no son copias de esos tres paquetes | Una evidencia publicada y suficiente que se pueda enlazar desde aquí |

- **De dónde sale.** De un resumen de INF-02 que el Owner entregó a MG-04 (SHA-256 `9aaa9fa866bd4e81edd8d0491f19c606f8a2a50deb356e2d6547cfe575b42ba5`). No está publicado. MG-04 no lo ha comprobado ni puede hacerlo desde la nube.
- **Límites.** El propio resumen declara zonas sin revisar, las mismas antes y después. No permite afirmar que el equipo esté limpio.
