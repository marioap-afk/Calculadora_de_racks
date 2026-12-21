# Evidencia — I-78-L05 (mezzanine modulado)

Fecha: 2026-12-19; puesta al día el 2026-12-20 con los entrepaños del piso. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el trabajo.

- **Unidad / iniciativa:** I-78-L05 / I-78. **Base:** `main` `a2be103d0`, que ya contiene el SHA efectivo de Workflow V2.
- **Contrato:** [I-78-L05](../../initiatives/I-78-L05-mezzanine-modulado.md). **Decisión:** [ADR-0077](../../adr/0077-el-mezzanine-es-racks.md).

## 1. Órdenes del Owner

Literales en [decisiones](../decisions/I-78.md) §8. La que abre el desarrollo: «Está excelente ahora, solo la zona de HSS/IPR no la desarrolles». La que pide el
barandal y los arreglos: «Arregla lo que sea necesario, además, en los finales de pasillo deben de ir separadores […]». La que pide elegir qué hay: «no todos los
finales de pasillo levan barandal ya que puede haber otro tipo de elementos como puertas, elevadores, mezzanines, paredes etc». El estándar completo:
«Hay que manejar el siguiente estándar, postes solos de igual manera todos reforzados […] los barandales también deberían de tener celosía a menos que solo sean de un lado, en
ese caso un diagonal […] primer nivel de postes solos también lleva larguero de barandal […] agrega otra opción por distancia […] La sección de barandal me gusta pero
considerala por nivel». Y las de este Candidato: «Existe alguna opción para elegir el frente en el que llevará barandal? De los postes, porque también puede haber entradas por ese
sentido», «un mezzanine no tiene por qué ser una fila sencilla, pueden ser dos fondos o X fondos» y «algo que sería muy útil sería medir los m2 de piso».
Y la de los entrepaños, con su bloque y sus tablas: «el programa debe de tomar la Y de inicio perfil y la X del escalón o ángulo», y a «¿Empiezo a meter el entrepaño al programa?»:
«Sí, empieza».
Y la que aprueba e integra: «Listo, funciona bien la versión preliminar, aún le falta mucho pero está usable, integra en main».

## 2. El Candidato

- `FINAL_CANDIDATE_SHA`: `c02652bc31d006b31a0fce8cd1fe8c5bbe35bcb9`. Es `55d6e933f` con los entrepaños del piso (decisión 26): `426a9b469` (la pieza, su regla, vistas, BOM y
  documentos), `4e4eebfd6` (con otro número de cada lado, el segundo se corre a donde sus ganchos no tocan; lo encontró la prueba en AutoCAD, §3), `fc594f944` (una prueba de la
  página que esperaba el barandal una décima más alto; el programa no cambia) y `c02652bc3` (los avisos que pidió la revisión independiente, §4; el dibujo no cambia).
- **CI de push:** ejecución `50716239619` sobre ese SHA, todos los trabajos en verde (Core, Build UI, las dos partes de UI, su resumen y Build Plugin). La de `fc594f944` (`50710556237`), todos los trabajos en verde. Las de `426a9b469` (`50707942639`) y `4e4eebfd6`
  (`50709386370`) salieron rojas en la misma prueba de la página, `RackCadMezzaninePageTests.TheRailingSaysWhatEachLevelHas`; se leyeron y se corrigió en `fc594f944`. Lo demás de
  esas dos, en verde.
- **Core Full en local**, sin filtro, con árbol limpio: sobre `c02652bc3`, en la carpeta del DLL, 24 026 pruebas = 23 623 correctas, 0 fallos, 403 omitidas (10 min 1 s, con el humo de AutoCAD a la vez). Antes: sobre `4e4eebfd6` (el programa y las pruebas Core de
  `fc594f944`), 24 026 pruebas = 23 623 correctas, 0 fallos, 403 omitidas (11 min 55 s); sobre `426a9b469`, lo mismo (10 min 37 s). La primera, antes del commit, dio un fallo:
  `CT59_11_ALL_CURRENT_SOURCE_ROLES_HAVE_THE_FROZEN_TOTAL_MAPPING` con el rol nuevo; se corrigió antes de `426a9b469`.
- **UI en local:** las pruebas de la página, 41 de 41, sobre `fc594f944` (`c02652bc3` no toca la UI). **UI Full en local: no se corrió** (§5).
- **Build Debug** del Plugin sobre ese SHA, en su propio worktree: 0 errores, 0 advertencias. DLL `D:\i78-l05k-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`,
  SHA-256 `C5CCFEFE67D576EC9705829DB628A6EBB0EFAFBDB7629C51769D9E7480CAEFA7`, ProductVersion `1.0.0+c02652bc31d006b31a0fce8cd1fe8c5bbe35bcb9`. Los DLL de `426a9b469`
  (`D:\i78-l05h-ov`), `4e4eebfd6` (`D:\i78-l05i-ov`) y `fc594f944` (`D:\i78-l05j-ov`, SHA-256 `785588C8…B2A0AABC`) fueron para la prueba en AutoCAD; no son para la
  Owner Validation.
- **Los Candidatos anteriores,** los ocho con CI en verde y Core Full local sin fallos: `fc594f944` (CI `50710556237`, 23 623 correctas), `55d6e933f` (CI `50684010941`, 23 616 correctas, DLL en `D:\i78-l05g-ov`, SHA-256
  `92BDF2A7…F2A4A2`; es `c93032153` con `main` `03177bafd`), `fecb565b5` (CI `50411604737`, 23 014 correctas, DLL en `D:\i78-l05-ov`), `37587e8de`
  (CI `50430363956`, 23 034 correctas, DLL en `D:\i78-l05b-ov`), `b996099ce` (CI `50442913920`, 23 042 correctas, DLL en `D:\i78-l05c-ov`), `466658009` (CI `50495785002`,
  23 047 correctas, DLL en `D:\i78-l05d-ov`), `7c1781072` (CI `50571487818`, 23 060 correctas, DLL en `D:\i78-l05e-ov`) y `c93032153` (CI `50587357604`, 23 110 correctas,
  DLL en `D:\i78-l05f-ov`, SHA-256 `63E21E6F…59048F14`; sin el `main` del 2026-12-20). Sus carpetas siguen sin tocar.

## 3. Sin pantalla, con ese DLL

En `accoreconsole` aislado, con la biblioteca de bloques de siempre y un dibujo nuevo:

- **Con el DLL de `c02652bc3`:** las mismas dos corridas, 561 y 751 comprobaciones, 0 fallos, AUDIT con 0 errores. El dibujo es el de `fc594f944`; cambian solo los avisos.
- **Con el DLL de `fc594f944`:** las mismas dos corridas, ahora con 561 y 751 comprobaciones (las nuevas son de los entrepaños), 0 fallos y AUDIT con 0 errores. En cada vista se
  miden los entrepaños que AutoCAD dibujó contra los que puso el programa: los mismos (386 en cada planta del Piso 1 y 2 de la primera corrida); cada uno con su LONGITUD, y su
  bloque de verdad estirado (lo que mide de punta a punta es su LONGITUD más sus ganchos, 3.509 in, en todas las vistas); en los cortes, cada campo colgado de los apoyos de sus
  dos largueros con su lámina sobre el larguero, y la cubierta encima; en las frontales, su punta de 2.97 in; en las plantas, cada uno en su lugar a lo largo de la celda y
  ninguno encimado con otro. El BOM del manejador cuenta los dibujados: 1 342 y 1 534.
- **Con el DLL de `426a9b469` la primera dio 8 fallos, todos del programa:** con los pasillos por distancia (6 por frente) y el rack con 4, los ganchos de los dos lados de
  un larguero con ángulo se encimaban en las plantas (38, 38 y 204 en los tres pisos). Se corrigió en `4e4eebfd6`, con su prueba, y con su DLL las dos corridas salieron sin fallos.

- **Repetidas con el DLL de `55d6e933f`:** las mismas dos corridas, con los mismos resultados: 381 y 508 comprobaciones, 0 fallos y AUDIT con 0 errores.
- **Dos corridas, 0 fallos y AUDIT sin errores:** 381 comprobaciones con el separador formado y racks de un fondo, y 508 con el estructural y dos racks de varios fondos (uno de 3 y uno de 2, 39 vistas).
  Las dos llevan además una entrada, paredes, un elevador, una puerta y otro mezzanine en frentes, y cubiertas de losacero y Resindek. Los metros cuadrados del título de cada planta son los de la regla.
  La primera vez que se corrió la segunda dio cuatro fallos, todos de la comprobación y no del programa: esperaba siempre 27 vistas, y separadores en un piso donde ningún pasillo los lleva. Se corrigió
  la comprobación y se repitieron las dos. La primera inserta 27 vistas del ejemplo, actualiza quitando un piso y una línea (redibuja 22, borra 5, agrega 1), cambia de
  nombre el mezzanine y sus bloques, deshace cada escritura con un solo «U», cuenta el BOM, copia con el sello de RACKDUPLICAR y, con una capa bloqueada, no
  deja nada a medias. Lleva un elevador, una puerta, una pared y otro mezzanine en finales de pasillo: cada uno sale en la planta de su piso, en su capa, en su lugar
  y con su nombre. No cubre la ventana, el punto en pantalla ni un UCS girado.
- **Las alturas del barandal, medidas en los bloques ya dibujados,** con un Piso 2 distinto de los otros (4 separadores y 2 largueros hasta 60 in): la orilla de arriba de los
  separadores queda donde dice la página en cada piso. La de los largueros, que se mide con su ménsula, a un cuarto de pulgada o menos de lo que dice; los de la planta baja,
  con un claro de 36 in, son tres.
- **Arriba del último piso, medido en los bloques ya dibujados:** en los cortes de las celdas 1 y 3 cada cabecera lleva lo que le toca: dos horizontales y una diagonal de celosía, una
  diagonal sola o nada. Todo queda entre sus postes y debajo de su punta.
- **Los postes solos, medidos en las cuatro plantas:** 13 postes de 3 in y, detrás de cada uno, su refuerzo de 3 in.
- **Un mezzanine guardado por un Candidato anterior** (medido con el DLL de `b996099ce` y versión 2.0; no se repitió con este) se abre igual a como se guardó y se actualiza. Que
  este lee las versiones 1.0 a 4.0 lo prueban las pruebas automáticas.
- **Un mezzanine real del mismo tipo, fuera del repositorio** (48 líneas por 29 celdas), medido con Candidatos anteriores: la página lo describe con 0 diferencias de piezas y de posiciones contra el plano
  que se dibujó rack por rack; con el barandal nuevo no marca errores, y con `466658009` cerraba el extremo de 76 cabeceras en el último piso sin cambiar cuántos cortes son distintos. «Niveles tomados de» baja de 1 104 renglones a 99, con las plantillas que antes no salían. Las 127
  vistas (4 plantas, 29 cortes y la frontal y la lateral de cada línea) entran sin encimarse en 80 s, medido con el código de `ac85148cc` y otras tareas a la vez; solo
  10 de los 29 cortes son distintos.
- **Un cierre no explicado, del Candidato anterior.** La primera corrida grande terminó a los 17 minutos con un error interno de Windows en `accoreconsole`. No se ha
  repetido en ninguna corrida posterior. La causa queda sin conocer.

## 4. Las revisiones independientes

- **Sobre `378294d0b`**, dos, en un worktree aparte: reglas y datos (9 medios y 10 bajos), y la página y AutoCAD (6 medios y 7 bajos). Ningún hallazgo alto. Corregidos en
  `4c6e7f16d`, menos uno de dibujo que quedó anotado. Sin prueba automática quedan tres: lo escrito que se entrega al picar en AutoCAD, el catálogo que se vuelve a leer y
  el punto con un UCS girado.
- **Sobre `ac85148cc`**, una, del barandal, los grupos, las marcas y el acomodo, con 600 mezzanines al azar. 14 hallazgos: 12 corregidos en `942c36ca8`, cada uno con su
  prueba, y 2 anotados (el extremo de cada rack en el último piso, que es pregunta al Owner, y un separador que no sale en ningún corte). Siete de las correcciones se
  quitaron una por una: en todas falló su prueba.
- **Sobre `c93127d20`**, una, de los finales de pasillo: con 700 mezzanines al azar. Ningún hallazgo alto, 4 medios y 3 bajos, todos corregidos
  en `b996099ce`; los de código, con su prueba. Once reglas de este cambio y cuatro de las
  correcciones se alteraron una por una: en todas falló su prueba.
- **Sobre `f959961ff`**, una, del extremo de cada rack: con 3 200 mezzanines al azar. Ningún hallazgo alto, 3 medios y 5 bajos; seis corregidos en `466658009` y dos anotados.
  El cambio y sus correcciones se alteraron 33 veces, una por una: 28 las notó alguna prueba; las otras cinco llevaron una prueba nueva, que ahora las nota.

- **Sobre `8f1e0f33e`**, una, del estándar completo: con 3 000 mezzanines al azar y 372 documentos de las versiones anteriores. Ningún hallazgo alto, 1 medio y 8 bajos, todos
  corregidos en `30876373c`, cada uno con su prueba. El cambio y sus correcciones se alteraron 50 veces, una por una: 47 las nota alguna prueba (ocho, después de completar una), dos no
  cambian ninguna pieza y una queda sin prueba (decisiones §8.2). El sondeo se repitió sobre lo corregido con otros 3 000: sin excepciones, y lo que todavía señala es lo que las decisiones dejan
  dicho.

- **Sobre `fdae07ec2`**, una, de los frentes y los fondos: con 919 mezzanines al azar. Ningún hallazgo alto, 3 medios y 8 bajos; corregidos en `c93032153`, cada uno con su prueba, menos dos
  detalles anotados. El cambio se alteró 51 veces y las correcciones, con los metros cuadrados, 33, una por una: todas las nota alguna prueba (unas diez, después de agregar la que faltaba), menos una
  que no se pudo probar así.

- **Sobre `fc594f944`**, una, de los entrepaños: leyó el cambio y lo probó con 9 sondas propias en un worktree aparte, y corrió ahí la suite Core completa (23 623 / 0). Ningún
  hallazgo alto, 2 medios y 3 bajos. Corregidos en `c02652bc3`, con su prueba: el aviso de que los dos lados se enciman pedía «el mismo número» aunque ya lo fuera; si son más
  de los que caben en la celda se enciman entre ellos sin aviso; el aviso de un larguero no decía su cara. Anotado en la decisión 26: la cubierta tiene una sola altura, 0.0747 in
  sobre la viga IPR donde no hay entrepaños. Lo último, que el entrepaño podría quedar corrido 1.5 in en planta y en las frontales, no pasa: en planta la prueba en AutoCAD mide
  el centro de cada uno dibujado, y el bloque frontal está centrado en su origen (de −1.30 a +1.30 in).
  La prueba de sensibilidad alteró el cambio 22 veces, una por una: 18 las notó alguna prueba; las otras cuatro (el reflejo del troquel en la planta de la cara de abajo, el lugar
  más cercano del segundo lado, los pasillos con IPR y el larguero sin apoyo a la izquierda) llevaron una prueba nueva. Sobre lo corregido, esas cuatro y tres de los avisos
  nuevos: las siete las nota alguna prueba.

El detalle está en las [decisiones](../decisions/I-78.md) §8.2.

## 5. Desviaciones

1. **UI Full en local:** la suite abre ventanas y quita el foco de la computadora que el Owner está usando. Cuenta la del CI sobre el mismo SHA.
   La prueba de la página que la CI de `426a9b469` encontró se pudo haber visto antes corriendo las pruebas de la página en local, que no abren ventanas; ahora se corrieron.
2. **Lo que el proceso corto no hace:** Discovery con DC-01 a DC-09, revisión del Architect, Freeze, y READY-01 a READY-09 con su conformidad.
3. **Las correcciones de las revisiones no tuvieron una segunda revisión independiente.** Llevan sus pruebas.
4. **Owner Validation sin detalle caso por caso.** El Owner aprobó la versión preliminar con el DLL del Candidato y no dijo cuáles de los 19 casos probó.
5. **Sin commit de reclamo.** El lote abrió con su contrato (`f5b8350af`), como el proceso corto; no tiene `Claim-Id`.
6. **`main` se trajo con un merge** (`7b30decde`) y no con un rebase, porque la rama ya estaba publicada. Después `main` no avanzó: el merge a `main` no tiene choques.

## 6. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
| --- | --- |
| Arquetipo inicial / final y disparadores | FEATURE / FEATURE; M-01, M-02, M-03, M-04 y M-08 |
| Rondas de Discovery y EXP | 0 con el formato DC; tres bocetos con el Owner, el último aprobado. Sin EXP |
| Rondas Architect y modo | 0. Siete revisiones independientes (§4) |
| Gates totales / verificables | Sin gates intermedios (proceso corto) |
| Full locales | Core: 13; la última, sobre el Candidato, en la carpeta de su DLL. UI: 0 |
| Intentos de Candidato e invalidaciones | 10: `4c6e7f16d` (CI rojo: las pruebas nuevas no compilaban; el programa sí), `fecb565b5`, `37587e8de`, `b996099ce`, `466658009` y `7c1781072` (el Owner pidió más antes de validar), `c93032153`, `55d6e933f` (el mismo, con `main`), `fc594f944` (con los entrepaños; `426a9b469` y `4e4eebfd6` no llegaron a Candidato: CI roja) y `c02652bc3` (los avisos de la revisión) |
| Intentos de CI y rojos no leídos | 23 corridas de push con código, 4 rojas (`4c6e7f16d`, el merge `7b30decde`, `426a9b469` y `4e4eebfd6`), leídas y corregidas |
| Rondas del Owner | 3 de producto sobre el boceto, 1 sobre un mezzanine real hecho con la página, 3 sobre el barandal, 1 sobre entradas, fondos y piso, y 1 sobre el entrepaño (bloque, tablas y regla) |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | No aplica todavía |
| Duración activa del Owner | UNKNOWN (no declarada) |

## 7. Owner Validation e integración

- **Owner Validation: APROBADA** (2026-12-20), en el chat: «Listo, funciona bien la versión preliminar, aún le falta mucho pero está usable, integra en main». Con el DLL de `D:\i78-l05k-ov`, el del Candidato `c02652bc31d006b31a0fce8cd1fe8c5bbe35bcb9`
  (SHA-256 `C5CCFEFE67D576EC9705829DB628A6EBB0EFAFBDB7629C51769D9E7480CAEFA7`). Es la misma frase la que ordena integrar.
- **Cierre documental:** este commit; solo toca `docs/` frente al Candidato y se acredita con su CI (ADR-0083).
- **Merge, CI de `main` y cobertura del Candidato:** en el tag anotado `integration/I-78-L05`, que se crea después de las dos compuertas.
