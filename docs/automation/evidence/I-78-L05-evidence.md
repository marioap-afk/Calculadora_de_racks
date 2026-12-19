# Evidencia — I-78-L05 (mezzanine modulado)

Fecha: 2026-12-18. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el trabajo.

- **Unidad / iniciativa:** I-78-L05 / I-78. **Base:** `main` `a2be103d0`, que ya contiene el SHA efectivo de Workflow V2.
- **Contrato:** [I-78-L05](../../initiatives/I-78-L05-mezzanine-modulado.md). **Decisión:** [ADR-0077](../../adr/0077-el-mezzanine-es-racks.md).

## 1. Órdenes del Owner

Literales en [decisiones](../decisions/I-78.md) §8. La que abre el desarrollo: «Está excelente ahora, solo la zona de HSS/IPR no la desarrolles». La que pide el
barandal y los arreglos: «Arregla lo que sea necesario, además, en los finales de pasillo deben de ir separadores […]». La de este Candidato: «no todos los
finales de pasillo levan barandal ya que puede haber otro tipo de elementos como puertas, elevadores, mezzanines, paredes etc».

## 2. El Candidato

- `FINAL_CANDIDATE_SHA`: `b996099ce5d5e2b043734ad24e474a9320415cd8`. Reemplaza a `37587e8de`, que el Owner no validó: pidió elegir qué hay en cada final de pasillo.
- **CI de push:** ejecución `50442913920` sobre ese SHA, los cuatro trabajos en verde. Core: 23 445 pruebas = 23 042 correctas, 0 fallos, 403 omitidas.
  UI: 4 553 = 4 505 correctas, 0 fallos, 48 omitidas.
- **Core Full en local**, sin filtro, sobre ese SHA con árbol limpio: 23 445 pruebas = 23 042 correctas, 0 fallos, 403 omitidas
  (39 min con otra suite a la vez, segunda corrida: la primera la cortó un reinicio de la computadora; `D:\i78-l05c-ov`, SDK 8.0.423).
- **UI en local:** las pruebas de la página, 37 de 37. **UI Full en local: no se corrió** (§5).
- **Build Debug** del Plugin sobre ese SHA: 0 errores, 0 advertencias. DLL `D:\i78-l05c-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, SHA-256 `BC5857E9DBDA186849CE3F4509552C4F9D75FC3695B0252B5E7CEA3D58B83774`.
- **Los Candidatos anteriores,** los dos con CI en verde y Core Full local sin fallos: `fecb565b5` (CI `50411604737`, 23 014 correctas, DLL en `D:\i78-l05-ov`) y `37587e8de`
  (CI `50430363956`, 23 034 correctas, DLL en `D:\i78-l05b-ov`). Sus carpetas siguen sin tocar.

## 3. Sin pantalla, con ese DLL

En `accoreconsole` aislado, con la biblioteca de bloques de siempre y un dibujo nuevo:

- **311 comprobaciones, 0 fallos**, y AUDIT sin errores. Inserta 27 vistas del ejemplo, actualiza quitando un piso y una línea (redibuja 22, borra 5, agrega 1), cambia de
  nombre el mezzanine y sus bloques, deshace cada escritura con un solo «U», cuenta el BOM, copia con el sello de RACKDUPLICAR y, con una capa bloqueada, no
  deja nada a medias. Lleva un elevador, una puerta, una pared y otro mezzanine en finales de pasillo: cada uno sale en la planta de su piso, en su capa, en su lugar
  y con su nombre. No cubre la ventana, el punto en pantalla ni un UCS girado.
- **Las alturas del barandal, medidas en los bloques ya dibujados:** la orilla de arriba de los separadores queda a 4.2, 26.2 y 48.2 in del piso terminado en los tres
  pisos, que es lo que dice la página. La de los largueros, que se mide con su ménsula, a un octavo de pulgada de lo que dice.
- **Un mezzanine guardado por el Candidato anterior** (versión 2.0, 19 vistas) se abre igual a como se guardó y se actualiza.
- **Un mezzanine real del mismo tipo, fuera del repositorio** (48 líneas por 29 celdas), medido con el Candidato anterior: la página lo describe con 0 diferencias de piezas y de posiciones contra el plano
  que se dibujó rack por rack; con el barandal nuevo no marca errores. «Niveles tomados de» baja de 1 104 renglones a 99, con las plantillas que antes no salían. Las 127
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
| Rondas Architect y modo | 0. Cuatro revisiones independientes (§4) |
| Gates totales / verificables | Sin gates intermedios (proceso corto) |
| Full locales | Core: 4, la última sobre el Candidato. UI: 0 |
| Intentos de Candidato e invalidaciones | 4: `4c6e7f16d` (CI rojo: las pruebas nuevas no compilaban; el programa sí), `fecb565b5` y `37587e8de` (el Owner pidió más antes de validar) y `b996099ce` |
| Intentos de CI y rojos no leídos | 9 corridas de push con código, 1 roja (`4c6e7f16d`), leída y corregida |
| Rondas del Owner | 3 de producto sobre el boceto, 1 sobre un mezzanine real hecho con la página y 1 sobre el barandal |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | No aplica todavía |
| Duración activa del Owner | UNKNOWN (no declarada) |
