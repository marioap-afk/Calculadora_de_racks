# I-93 — Evidencia

Registro de lo comprobado, con su fecha y su versión. Contrato: [I-93](../../initiatives/I-93-referencia-y-visor.md). Diseño: [I-93-freeze.md](../../initiatives/I-93-freeze.md).

> **Para la sesión que escriba la tabla:** no uses este documento. Contiene coordenadas y recuentos que ya se compararon con el motor. Tus fuentes son los apartados 2, 3, 5 y 6 del diseño y los ADR que cita.

## 1. Publicaciones y CI

| Commit | Qué es | Corrida del CI (push) | Resultado |
|---|---|---|---|
| `908d54127c9134eb99783a21d1e2f857f09d15f4` | Reclamo del ID | [51820179962](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51820179962) | Los cuatro trabajos obligatorios, en verde |
| `71c8d4059eed53cb7c8951964be326be5a632301` | Contrato, decisión y fila del ROADMAP | [51820382691](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51820382691) | Los cuatro trabajos obligatorios, en verde |
| `d2ab5e93668c7348893863fe486dfab41cc0961e` | Discovery, revisión de la coordinadora y primera redacción del diseño | [51822611940](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51822611940) | Los cuatro trabajos obligatorios, en verde |
| `70c685d83ed86ae87a684ed984b64c704198765d` | **Diseño que revisa MG-R1** | [51822721384](https://github.com/marioap-afk/calculadora_de_racks/actions/runs/51822721384) | Los cuatro trabajos obligatorios, en verde |

La corrida de cada publicación se anota en la siguiente: un commit no puede llevar su propio resultado.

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

## 4. Todos los dibujos de la página

336 dibujos: por caso, cuatro giros con y sin espejo en las cuatro vistas, y 24 pasos de cámara en su posición. Solo cuatro repiten línea, todos del caso 6 y sin tabla:

| Posición | Cámara | Largo repetido |
|---|---|---|
| Sin espejo, 0° | Isométrica | 9.3897 |
| Sin espejo, 180° | Isométrica | 9.3897 |
| La suya | Paso de 45° | 9.3897 |
| La suya | Paso de 180° | 4.0705 |

Los cinco casos sin colocar y el control no repiten ninguna. El paso de 45° mira en la misma dirección que la isométrica, que sale bien: la diferencia está en el último decimal.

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
| Isométrica | Contorno del hueco | 0.0349 |

El número de trazos no cambia: 2, 8, 8 y 16. Lo delatan «sobra» y «falta».

## 7. Errores del diseño §7.1

Los 38 se dibujaron a partir de las medidas y se les aplicó la regla. Los 38 dan rojo en los casos que indica el diseño. **No se provocaron en el motor:** eso toca en G2, con la tabla ya versionada.

La lista de quince errores de MG-03 se leyó completa en el registro de su sesión. El que faltaba por identificar es «Longitudinal Y un 1 % más alta».

## 8. Sin ejecutar

El visor, la tabla, el comparador y sus pruebas, que no existen. Los errores provocados en el motor. Windows, la suite de interfaz y la compilación local del Plugin. AutoCAD. La página en un navegador o en un teléfono. La limpieza de paquetes
en la PC de trabajo. **Aprobación humana de geometría: ninguna.**
