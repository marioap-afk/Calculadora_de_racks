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
| `7f03bd451b334f0a83931c9eee6dbf3baea0b19b` | Contrato y evidencia, con la identidad del Freeze. De aquí partió la tabla | [51842473911](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51842473911) | Los cuatro trabajos obligatorios, en verde al primer intento |
| `3e9a68f4bedca8b893a844a671c8af7abd0d3bd0` | **La tabla**, publicada por MG-T1. Solo toca `tabla/` | [51854124257](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51854124257) | Los cuatro trabajos obligatorios, en verde al primer intento |
| `e67a2da7bc9ce8111d99ef373015d3e834826d5a` | Evidencia de la tabla y dictamen de MG-R1, antes de A-1 | [51856373325](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51856373325) | Los cuatro trabajos obligatorios, en verde al primer intento |
| `e3c8e8f85ada2f28a62a05a799265b67e12c71e6` | **Enmienda A-1** | [51856430928](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51856430928) | Los cuatro trabajos obligatorios, en verde al primer intento |
| `f5f5ef29ce0d7d45fc2c5292d761aaad4a10abb5` | Cierre de G1 | [51857264905](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51857264905) | Los cuatro trabajos obligatorios, en verde al primer intento |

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

El visor, el comparador y sus pruebas, que no existen. Los errores provocados en el motor. Windows, la suite de interfaz y la compilación local del Plugin. AutoCAD. La página en un navegador o en un teléfono. La limpieza de paquetes
en la PC de trabajo no la hace ni la comprueba esta sesión (apartado 10). **Aprobación humana de geometría: ninguna.**

## 10. Las dos medidas de ADR-0003 que pide G4

Estado al 2026-12-25. **Ninguna está cumplida y G4 sigue abierto.**

| Medida | Estado | Qué falta |
|---|---|---|
| Protección I-94, lista para integrar | Pendiente, en su propia rama | Que INF-01 la termine |
| Inventario de la PC de trabajo y retirada de lo que confirme el Owner | **Declarado por INF-02:** retiró las nueve entradas que confirmó el Owner, que son los tres paquetes extraídos y sus seis entradas de la caché de descargas, y repitió el inventario. De 24 registros quedan 15, que según INF-02 no son copias de esos tres paquetes | Una evidencia publicada y suficiente que se pueda enlazar desde aquí |

- **De dónde sale.** De un resumen de INF-02 que el Owner entregó a MG-04 (SHA-256 `9aaa9fa866bd4e81edd8d0491f19c606f8a2a50deb356e2d6547cfe575b42ba5`). No está publicado. MG-04 no lo ha comprobado ni puede hacerlo desde la nube.
- **Límites.** El propio resumen declara zonas sin revisar, las mismas antes y después. No permite afirmar que el equipo esté limpio.

## 11. La tabla: entrega, dudas, dictamen y comprobación (2026-12-25)

MG-T1 es la sesión que escribió la tabla. MG-R1 la revisó. MG-04 no la ha editado.

### 11.1 Entrega de MG-T1, copia literal

```text
I-93 · G1 · TABLA ENTREGADA Y RAMA DEVUELTA
Revisión de partida: 7f03bd451b334f0a83931c9eee6dbf3baea0b19b
Último commit, con los seis archivos: 3e9a68f4bedca8b893a844a671c8af7abd0d3bd0 (publicado; el remoto refs/heads/architecture/g01-referencia-y-visor apunta a él)
Archivos y blob de cada uno:
  tools/RackCad.StructuralSections.Visor/tabla/caso-1.json  1ec61494d334c4b62d077b6a1946f678abb213c6
  tools/RackCad.StructuralSections.Visor/tabla/caso-2.json  126776ccf7a3a9080bed3df7c928ae92a454ac5d
  tools/RackCad.StructuralSections.Visor/tabla/caso-3.json  38bebd1aa415db92b0d2f51b3b2ad5eb921d3336
  tools/RackCad.StructuralSections.Visor/tabla/caso-4.json  bd6117ecfb6bdefec42c14438bbf329674054057
  tools/RackCad.StructuralSections.Visor/tabla/caso-5.json  6e42d2aa6b9be991a61b4de491a7138dbcafcf6c
  tools/RackCad.StructuralSections.Visor/tabla/caso-6.json  5c08ff1c949556ba02dd6105f4938abbc8fa6359
Archivos que había en mi copia de trabajo: al empezar, solo .git. Al terminar, solo esos seis archivos en tabla/; status --short vacío.
Todo lo que leí: el encargo MG-04-I-93-G1-encargo-tabla.md (partes A y B), con la huella SHA-256 comprobada; .git/HEAD y la ref de la rama, para confirmar la revisión de partida; la salida de las órdenes git autorizadas; partes de mis propios caso-4.json y caso-6.json para revisarlos; mis dos programas. Nada más del repositorio, ni otras ramas, ni historial, ni pruebas, ni CI.
Contexto sobre I-93 que me llegó sin pedirlo: ninguno. Los mensajes del coordinador solo trajeron logística y permisos, sin geometría ni cifras.
¿Leí algo prohibido? Qué y cuándo: no.
Dudas enviadas y respuestas recibidas, completas: ninguna. Tomé tres decisiones de lectura, avisadas a MG-R1: (1) desde H1, el sentido horario recorre primero el arco; (2) la regla 1 funde las líneas largas que caen sobre la misma recta y se tocan o se solapan, también en la isométrica; (3) la regla 2 compara cada línea abierta del hueco con cualquier línea exterior abierta.
Programas propios usados para las cuentas: gen_tabla.py (cálculo con fracciones exactas y escritura de los JSON) y verif_tabla.py (verificación aparte, con las coordenadas de sección escritas a mano y las fórmulas de vista reescritas; resultado: 0 fallos). Los dos son desechables, están fuera del repositorio y no usan RackCad.
Lo que no pude hacer o comprobar: no he visto yo el autor del commit, que comprobó el coordinador; no probé el verificador con un archivo alterado a propósito, aunque detectó y ayudó a corregir dos diferencias de forma reales; la validez JSON la comprobé antes del commit y los archivos no han cambiado desde entonces; la primera orden de shell la denegaron los permisos, y la verificación de la huella se hizo después con la orden autorizada. Los campos de forma variable son nulos o listas vacías: colocación, arco en las rectas y medidas derivadas del ángulo.
Devuelvo la rama. No publicaré nada más hasta que el Owner me devuelva el turno.
```

### 11.2 Dudas y aclaraciones

**Las tres decisiones de lectura.** MG-T1 no pidió respuesta: las tomó y avisó a MG-R1. Son las numeradas (1), (2) y (3) de la entrega. MG-R1 contesta que las tres siguen el texto y que no hace falta enmienda. El cálculo de MG-04 (11.4)
llega a lo mismo.

**E-1.** El texto de la pregunta de MG-R1 no ha llegado a MG-04. Por la respuesta, trata de dónde salieron los tres identificadores del commit de la tabla, que el encargo no daba. Responde quien hizo el relevo. Copia literal:

```text
La doy yo, el coordinador que hizo el relevo. Fui yo quien facilitó a MG-T1 Initiative-Id: I-93, Unit: I-93 y Claim-Id: 3d68be9c-91de-467e-9879-0f89576cdaad. Los tomé del mensaje del commit de partida 7f03bd451b334f0a83931c9eee6dbf3baea0b19b y se los di expresamente como datos logísticos en el turno para hacer el commit, después de que terminó de calcular y verificar la tabla. No envié el mensaje de aquel commit, el historial, datos geométricos o resultados del programa. MG-T1 no tuvo que leer otra fuente. He contrastado los tres identificadores con mi instrucción a MG-T1. El revisor dijo expresamente que bastaba la declaración del coordinador si fue él quien los facilitó.
```

MG-04 comprobó que el commit `7f03bd45` lleva esos tres identificadores en su mensaje, y que el de la tabla repite los mismos. La respuesta no declara ninguna lectura prohibida, así que se cumple la condición de MG-R1 para versionar A-1.

### 11.3 Dictamen de MG-R1: `TABLA CONFORME`

MG-04 ha recibido el bloque de relevo, el apartado 7 del dictamen `MG-R1-revision-tabla-G1.md`, fechado el 2026-12-25 a las 22:08 UTC. El documento completo no está en el repositorio ni lo ha visto MG-04. Copia literal:

```text
MG-R1 → MG-04 | I-93 | G1 | TABLA CONFORME
Commit 3e9a68f4bedca8b893a844a671c8af7abd0d3bd0, padre 7f03bd451b334f0a83931c9eee6dbf3baea0b19b
Freeze 72f58b83d963d113d567067e024dc829473d58eb, blob c2d5167fe92aed0ffc65b22ad318f422993094c3
24 dibujos y 147 trazos conformes. Sin discrepancias.
Las tres decisiones de MG-T1 siguen el texto. No hace falta enmienda por ellas.
TURNO: empieza cuando el Owner te entregue la rama, desde el commit de arriba. Solo para A-1.
A-1: usa los blobs y las huellas del apartado 5 de este dictamen. No cambia nada más.
ANTES DE VERSIONAR A-1: copia en la evidencia la lista de lecturas de MG-T1 y la respuesta a E-1.
Si esa respuesta revela una lectura prohibida, para y devuélvelo a MG-R1.
DESPUÉS DE A-1, no antes: adaptador y comparador. desde_punto y hasta_punto cuentan desde 0.
```

**Declarado además por quien hizo el relevo:** MG-R1 verificó R-01 a R-05 y T-01 a T-09, con 1601 cuentas evaluadas una a una. R-04 descansa en lo que declara MG-T1 y en E-1. MG-R1 había leído el motor en sesiones anteriores, pero no lo abrió, ni
sus resultados, para estas cuentas.

### 11.4 Comprobación de MG-04

| Qué | Resultado |
|---|---|
| Rama, padre y contenido | Un solo commit sobre `7f03bd45`. Añade los seis archivos y nada más. No hay adaptador ni comparador en la rama |
| Blobs y huellas | Los seis blobs de la entrega y las seis huellas comunicadas en el relevo, iguales a los calculados en Git |
| Copia limpia | Dos copias nuevas desde el remoto, una con `core.autocrlf=false` y otra con `true`. Mismos blobs y mismas huellas al pasar los saltos a LF. **Con `true`, el archivo en disco tiene otra huella:** hay que convertir antes de calcularla |
| Huellas de pieza | Las seis de la tabla son las del diseño §6. Las siete se rehicieron desde los textos del apartado 5 |
| Forma | JSON válido, UTF-8 sin BOM, saltos LF y sin claves repetidas. Los mismos campos en los seis; lo que una pieza no tiene va nulo o vacío |
| Cuentas | Las 1607 escritas, evaluadas con fracciones exactas: todos sus pasos dan el valor anotado. Las seis que no estaban en el dictamen de MG-R1 son las del largo de cada caso (11.6) |
| Dibujos | Los 24 deducidos otra vez desde los apartados 2, 3 y 5 del diseño, iguales: papel, cierre, puntos y número. 147 trazos: 11 en Sección, 35 en Longitudinal X, 37 en Longitudinal Y y 64 en Isométrica |
| Arcos | Centro, radio, extremos, sentido, 90° y tangencia a sus dos lados, correctos |
| ¿El cálculo ve los errores? | Diez copias alteradas a propósito, las diez detectadas: coordenada, cuenta, divisor, papel, cierre, orden de puntos, sentido de un arco, línea de más, línea de menos y línea corrida 1e-7 |
| Privacidad | Sin correos, rutas ni nombres de personas |

El programa es desechable, está fuera del repositorio y no llama a RackCad. **No es el comparador y no compara la tabla con el motor.** Tampoco es otra revisión independiente: MG-04 ya había visto la salida del motor. La independiente es la de MG-R1.

### 11.5 Límites

- Lo que leyó MG-T1 es lo que declara. Desde aquí no se puede comprobar.
- Nadie ha comparado todavía estos archivos con el motor. Eso es G2.
- **Aprobación humana de geometría: ninguna.**

### 11.6 Aclaración de MG-R1 (T-05 y E-1)

Llegó después del dictamen, por el mismo relevo. Es sobre el commit `3e9a68f4bedca8b893a844a671c8af7abd0d3bd0` y los mismos seis blobs. El dictamen sigue igual: `TABLA CONFORME`. Copia literal:

```text
T-05: 1607 cuentas escritas, todas conformes. MG-R1 evaluó 1601 en su dictamen y las seis del largo en esta aclaración.
E-1: facilitó a MG-T1 los tres trailers después de la verificación, sin aportar resultados.
```

- **T-05.** El primer comprobador de MG-R1 miraba el valor del largo, pero no el texto de su cuenta. MG-R1 revisó las seis contra el diseño §2, con la z del extremo de todas las esquinas, y repitió el comprobador: 10069 comprobaciones y 0 fallos, con las
  seis nuevas aparte. Lo declara MG-R1, en solo lectura y sin consultar el motor.
- **E-1.** La frase se refiere a quien hizo el relevo. MG-R1 da E-1 por cerrada con esa declaración. No ha comprobado el relevo por su cuenta.

## 12. Cierre de G1 (2026-12-25)

**G1 queda cerrado con la enmienda A-1, en el commit `e3c8e8f85ada2f28a62a05a799265b67e12c71e6`.** Lo revisa la coordinadora, MG-04, contra el diseño §10 y [INITIATIVE_LIFECYCLE](../../INITIATIVE_LIFECYCLE.md) §7.

| Lo que pide el diseño para G1 | Prueba |
|---|---|
| Los seis archivos, versionados por la sesión designada | Commit `3e9a68f4bedca8b893a844a671c8af7abd0d3bd0`, de MG-T1. Siguen igual en el commit de A-1 |
| Sin comparador en la rama | En `tools/RackCad.StructuralSections.Visor/` solo están los seis JSON. La rama no cambia ningún archivo de código, de proyecto ni de prueba |
| Dictamen de MG-R1 sobre ese SHA | `TABLA CONFORME` (11.3) |
| Enmienda A-1 como la fija el apartado 6 | [I-93-A-1.md](../../initiatives/I-93-A-1.md), blob `7304d852291c7065c9f3c422be010b92050ea066`. Los seis blobs y las seis huellas se comprobaron en dos copias nuevas del remoto, con y sin conversión de saltos de línea |
| CI del commit en verde | [51856430928](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51856430928), evento `push`, esta rama y ese SHA |
| Diseño congelado sin tocar | Blob `c2d5167fe92aed0ffc65b22ad318f422993094c3` |

- **Orden de los commits:** diseño congelado `72f58b83`, tabla `3e9a68f4`, evidencia `e67a2da7`, A-1 `e3c8e8f8`. La tabla y sus huellas quedan antes que cualquier línea del adaptador o del comparador.
- **RED→GREEN:** no aplica. G1 solo añade datos, sin comportamiento nuevo. INV-19, la prueba que vigila las huellas, es de G2.
- **Hallazgos:** ninguno abierto. Desviaciones del diseño: ninguna.
- **Lo que no acredita:** que el motor coincida con la tabla.

### 12.1 Punto de partida de G2

G2 no ha empezado. Lo que pide está en el diseño §10. Esto es lo que hay que saber de los archivos para leerlos:

- **Puntos de un lado:** se usan `desde_punto` y `hasta_punto`, que cuentan desde 0. Los textos `desde` y `hasta` son para leer: en los contornos dicen «E1» y en las líneas abiertas, «E1 z=0».
- **Cifras:** van como texto, con punto decimal. En las vistas, `num` y `div`, que es `1`, `√2` o `√6`.
- **Nulos y vacíos:** `arco` en los lados rectos, `colocacion` en los casos 1 a 5 y `medidas_derivadas` en los ángulos.
- **Arcos en la Sección:** `extremo_de_la_pieza` nombra los dos extremos, porque ahí coinciden.
- **Huella:** se calcula después de pasar los saltos a LF. En Windows, Git puede dejar otros bytes en disco.
- **Si el motor y la tabla no coinciden,** G2 se para. A MG-T1 solo se le dan el caso, la vista y el papel (diseño §5.2).
