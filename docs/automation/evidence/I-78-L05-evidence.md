# Evidencia — I-78-L05 (mezzanine modulado)

Fecha: 2026-12-19. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el trabajo.

- **Unidad / iniciativa:** I-78-L05 / I-78. **Base:** `main` `a2be103d0`, que ya contiene el SHA efectivo de Workflow V2.
- **Contrato:** [I-78-L05](../../initiatives/I-78-L05-mezzanine-modulado.md). **Decisión:** [ADR-0077](../../adr/0077-el-mezzanine-es-racks.md).

## 1. Órdenes del Owner

Literales en [decisiones](../decisions/I-78.md) §8. La que abre el desarrollo: «Está excelente ahora, solo la zona de HSS/IPR no la desarrolles». La que pide el
barandal y los arreglos: «Arregla lo que sea necesario, además, en los finales de pasillo deben de ir separadores […]». La que pide elegir qué hay: «no todos los
finales de pasillo levan barandal ya que puede haber otro tipo de elementos como puertas, elevadores, mezzanines, paredes etc». La de este Candidato, a la pregunta de si en el
último piso el extremo de cada rack también lleva separadores: «Sí, ponlos».

## 2. El Candidato

- `FINAL_CANDIDATE_SHA`: `4666580095c690f3401f65352ebaff06de381cd4`. Reemplaza a `b996099ce`, que el Owner no validó: contestó la pregunta que dejó abierta.
- **CI de push:** ejecución `50495785002` sobre ese SHA, los cuatro trabajos en verde. Core: 23 450 pruebas = 23 047 correctas, 0 fallos, 403 omitidas.
  UI: 4 553 = 4 505 correctas, 0 fallos, 48 omitidas.
- **Core Full en local**, sin filtro, sobre ese SHA con árbol limpio: 23 450 pruebas = 23 047 correctas, 0 fallos, 403 omitidas
  (9 min 22 s; `D:\i78-l05d-ov`, SDK 8.0.423).
- **UI en local:** las pruebas de la página, 37 de 37. **UI Full en local: no se corrió** (§5).
- **Build Debug** del Plugin sobre ese SHA: 0 errores, 0 advertencias. DLL `D:\i78-l05d-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, SHA-256 `D1B3C07593EDE054703683BB23E1F0785B4737519B3DAF2B8BF68331937B9789`.
- **Los Candidatos anteriores,** los tres con CI en verde y Core Full local sin fallos: `fecb565b5` (CI `50411604737`, 23 014 correctas, DLL en `D:\i78-l05-ov`), `37587e8de`
  (CI `50430363956`, 23 034 correctas, DLL en `D:\i78-l05b-ov`) y `b996099ce` (CI `50442913920`, 23 042 correctas, DLL en `D:\i78-l05c-ov`). Sus carpetas siguen sin tocar.

## 3. Sin pantalla, con ese DLL

En `accoreconsole` aislado, con la biblioteca de bloques de siempre y un dibujo nuevo:

- **328 comprobaciones, 0 fallos**, con el separador formado y otra vez con el estructural, y AUDIT sin errores. Inserta 27 vistas del ejemplo, actualiza quitando un piso y una línea (redibuja 22, borra 5, agrega 1), cambia de
  nombre el mezzanine y sus bloques, deshace cada escritura con un solo «U», cuenta el BOM, copia con el sello de RACKDUPLICAR y, con una capa bloqueada, no
  deja nada a medias. Lleva un elevador, una puerta, una pared y otro mezzanine en finales de pasillo: cada uno sale en la planta de su piso, en su capa, en su lugar
  y con su nombre. No cubre la ventana, el punto en pantalla ni un UCS girado.
- **Las alturas del barandal, medidas en los bloques ya dibujados:** la orilla de arriba de los separadores queda a 4.2, 26.2 y 48.2 in del piso terminado en los tres
  pisos, que es lo que dice la página. La de los largueros, que se mide con su ménsula, a un octavo de pulgada de lo que dice.
- **El extremo de cada rack, medido en los bloques ya dibujados:** en el último piso, entre los dos postes de cada cabecera que termina en la celda 1 hay tres separadores, a 4.2, 26.2 y
  48.2 in (a 6.1, 28.1 y 48.1 el estructural). En la planta, el del pasillo ocupa una mitad del poste y el del rack la otra, sin encimarse.
- **Un mezzanine guardado por un Candidato anterior** (medido con el DLL de `b996099ce`; versión 2.0, 19 vistas) se abre igual a como se guardó y se actualiza.
- **Un mezzanine real del mismo tipo, fuera del repositorio** (48 líneas por 29 celdas), medido con el Candidato anterior: la página lo describe con 0 diferencias de piezas y de posiciones contra el plano
  que se dibujó rack por rack; con el barandal nuevo no marca errores, y con este Candidato cierra el extremo de 76 cabeceras en el último piso sin cambiar cuántos cortes son distintos. «Niveles tomados de» baja de 1 104 renglones a 99, con las plantillas que antes no salían. Las 127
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
| Rondas Architect y modo | 0. Cinco revisiones independientes (§4) |
| Gates totales / verificables | Sin gates intermedios (proceso corto) |
| Full locales | Core: 5, la última sobre el Candidato. UI: 0 |
| Intentos de Candidato e invalidaciones | 5: `4c6e7f16d` (CI rojo: las pruebas nuevas no compilaban; el programa sí), `fecb565b5`, `37587e8de` y `b996099ce` (el Owner pidió más antes de validar) y `466658009` |
| Intentos de CI y rojos no leídos | 11 corridas de push con código, 1 roja (`4c6e7f16d`), leída y corregida |
| Rondas del Owner | 3 de producto sobre el boceto, 1 sobre un mezzanine real hecho con la página y 2 sobre el barandal |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | No aplica todavía |
| Duración activa del Owner | UNKNOWN (no declarada) |
