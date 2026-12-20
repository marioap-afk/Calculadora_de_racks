# Evidencia — I-78-L05 (mezzanine modulado)

Fecha: 2026-12-19. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el trabajo.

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

## 2. El Candidato

- `FINAL_CANDIDATE_SHA`: `55d6e933f4fb18a4b8b91dac907c4d02cbc487a0`. Es `c93032153` con `main` `03177bafd` (merge `7b30decde`, por orden del Owner: «haz un pull de main para
  que tenga esta rama las nuevas implementaciones») y lo que la CI del merge pidió: dónde guarda su nombre el mezzanine (decisión 27) y la ayuda con 22 órdenes. El mezzanine no cambia.
- **CI de push:** ejecución `50684010941` sobre ese SHA, todos los trabajos en verde (Core, Build UI, las dos partes de UI, su resumen y Build Plugin). La del merge,
  `50680104722`, salió roja: `I81DesignNameTests.EveryKindOfTheEnvelopeHasDecidedWhereItsNameIs` y dos conteos de la ayuda. Se leyó y se corrigió en `55d6e933f`.
- **Core Full en local**, sin filtro, sobre ese SHA con árbol limpio: 24 019 pruebas = 23 616 correctas, 0 fallos, 403 omitidas
  (11 min 53 s, con el humo de AutoCAD a la vez; `D:\i78-l05g-ov`, SDK 8.0.423).
- **UI en local:** `RackCadUtilitiesTests`, el censo de la ayuda y las pruebas de la página, 124 de 124. **UI Full en local: no se corrió** (§5); en la CI, verde.
- **Build Debug** del Plugin sobre ese SHA: 0 errores, 0 advertencias. DLL `D:\i78-l05g-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, SHA-256 `92BDF2A7D5C5338A29D395AF84C7C91F8CB83B6F3EAF0C1B8F5B1CD6D2F2A4A2`.
  El Release del Plugin, 0 advertencias.
- **Los Candidatos anteriores,** los seis con CI en verde y Core Full local sin fallos: `fecb565b5` (CI `50411604737`, 23 014 correctas, DLL en `D:\i78-l05-ov`), `37587e8de`
  (CI `50430363956`, 23 034 correctas, DLL en `D:\i78-l05b-ov`), `b996099ce` (CI `50442913920`, 23 042 correctas, DLL en `D:\i78-l05c-ov`), `466658009` (CI `50495785002`,
  23 047 correctas, DLL en `D:\i78-l05d-ov`), `7c1781072` (CI `50571487818`, 23 060 correctas, DLL en `D:\i78-l05e-ov`) y `c93032153` (CI `50587357604`, 23 110 correctas,
  DLL en `D:\i78-l05f-ov`, SHA-256 `63E21E6F…59048F14`; sin el `main` del 2026-12-20). Sus carpetas siguen sin tocar.

## 3. Sin pantalla, con ese DLL

En `accoreconsole` aislado, con la biblioteca de bloques de siempre y un dibujo nuevo:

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

El detalle está en las [decisiones](../decisions/I-78.md) §8.2.

## 5. Desviaciones

1. **UI Full en local:** la suite abre ventanas y quita el foco de la computadora que el Owner está usando. Cuenta la del CI sobre el mismo SHA.
2. **Lo que el proceso corto no hace:** Discovery con DC-01 a DC-09, revisión del Architect, Freeze, y READY-01 a READY-09 con su conformidad.
3. **Las correcciones de las revisiones no tuvieron una segunda revisión independiente.** Llevan sus pruebas.

## 6. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
| --- | --- |
| Arquetipo inicial / final y disparadores | FEATURE / FEATURE; M-01, M-02, M-03, M-04 y M-08 |
| Rondas de Discovery y EXP | 0 con el formato DC; tres bocetos con el Owner, el último aprobado. Sin EXP |
| Rondas Architect y modo | 0. Siete revisiones independientes (§4) |
| Gates totales / verificables | Sin gates intermedios (proceso corto) |
| Full locales | Core: 9, la última sobre el Candidato. UI: 0 |
| Intentos de Candidato e invalidaciones | 8: `4c6e7f16d` (CI rojo: las pruebas nuevas no compilaban; el programa sí), `fecb565b5`, `37587e8de`, `b996099ce`, `466658009` y `7c1781072` (el Owner pidió más antes de validar), `c93032153` y `55d6e933f` (el mismo, con `main`) |
| Intentos de CI y rojos no leídos | 19 corridas de push con código, 2 rojas (`4c6e7f16d` y el merge `7b30decde`), leídas y corregidas |
| Rondas del Owner | 3 de producto sobre el boceto, 1 sobre un mezzanine real hecho con la página, 3 sobre el barandal y 1 sobre entradas, fondos y piso |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | No aplica todavía |
| Duración activa del Owner | UNKNOWN (no declarada) |
