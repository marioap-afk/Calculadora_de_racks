# Evidencia — I-78-L05 (mezzanine modulado)

Fecha: 2026-12-18. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el trabajo.

- **Unidad / iniciativa:** I-78-L05 / I-78. **Base:** `main` `a2be103d0`, que ya contiene el SHA efectivo de Workflow V2.
- **Contrato:** [I-78-L05](../../initiatives/I-78-L05-mezzanine-modulado.md). **Decisión:** [ADR-0077](../../adr/0077-el-mezzanine-es-racks.md).

## 1. Órdenes del Owner

Literales en [decisiones](../decisions/I-78.md) §8. La que abre el desarrollo: «Está excelente ahora, solo la zona de HSS/IPR no la desarrolles».

## 2. El Candidato

- `FINAL_CANDIDATE_SHA`: `fecb565b50b189035cd3ecf745358be467278d34`.
- **CI de push:** ejecución `50411604737` sobre ese SHA, los cuatro trabajos en verde. Core: 23 417 pruebas = 23 014 correctas, 0 fallos, 403 omitidas. UI:
  4 547 = 4 499 correctas, 0 fallos, 48 omitidas.
- **Core Full en local**, sin filtro, sobre ese SHA con árbol limpio: 23 417 pruebas = 23 014 correctas, 0 fallos, 403 omitidas (13 min, `D:\i78-l05-ov`, SDK 8.0.423).
- **UI en local:** las pruebas de la página y las de las plantillas, 43 de 43. **UI Full en local: no se corrió** (§5).
- **Build Debug** de la solución sobre ese SHA: 0 errores. DLL `D:\i78-l05-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, SHA-256 `E3655B6D8FF35986723902C45376AFF999AB043DBEBF08A94281A75D57B9E2DA`.

## 3. Sin pantalla, con ese DLL

En `accoreconsole` aislado, con la biblioteca de bloques de siempre y un dibujo nuevo:

- 246 comprobaciones, 0 fallos. Inserta las 26 vistas del ejemplo, actualiza quitando un piso y una línea (redibuja 21, borra 5, agrega 1), cambia de nombre
  el mezzanine y sus bloques, dibuja la red y los entrepaños, deshace cada escritura con un solo «U», cuenta el BOM, copia con el sello de RACKDUPLICAR y, con
  una capa bloqueada, no deja nada a medias. No cubre la ventana, el punto en pantalla ni un UCS girado.
- **Un mezzanine muy grande** (46 celdas por 29 líneas, 18 vistas, unas 31 000 piezas; medido con el código de las correcciones): 28.6 s insertar y 28.5 s
  actualizar. RackCad usa unos 2 s de cada uno; el resto es AutoCAD al guardar y regenerar. El BOM tarda 1.4 s.
- **Un cierre no explicado.** La primera corrida grande del 2026-12-18, con el código anterior, terminó a los 17 minutos con un error interno de Windows en
  `accoreconsole`. Siete corridas posteriores no lo repitieron: cinco terminaron, una pasó el límite de tiempo con el equipo cargado y otra se cortó al
  suspenderse la computadora. La causa queda sin conocer.

## 4. Las dos revisiones independientes

Sobre `378294d0b`, en un worktree aparte: una de reglas y datos, otra de la página y AutoCAD. Ningún hallazgo alto.

Reglas y datos: 9 medios y 10 bajos. Página y AutoCAD: 6 medios y 7 bajos. Corregidos en `4c6e7f16d`, menos uno de dibujo que quedó anotado.
Casi todos llevan su prueba. Sin prueba automática quedan tres de la página y AutoCAD: lo escrito que se entrega al picar en AutoCAD, el catálogo que se vuelve a
leer y el punto con un UCS girado (este solo se revisa en el código). El detalle está en las [decisiones](../decisions/I-78.md) §8.2.

## 5. Desviaciones

1. **UI Full en local:** la suite abre ventanas y quita el foco de la computadora que el Owner está usando. Cuenta la del CI sobre el mismo SHA.
2. **Lo que el proceso corto no hace:** Discovery con DC-01 a DC-09, revisión del Architect, Freeze, y READY-01 a READY-09 con su conformidad.
3. **Las correcciones de las revisiones no tuvieron una segunda revisión independiente.** Llevan sus pruebas.

## 6. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
| --- | --- |
| Arquetipo inicial / final y disparadores | FEATURE / FEATURE; M-01, M-02, M-03, M-04 y M-08 |
| Rondas de Discovery y EXP | 0 con el formato DC; tres bocetos con el Owner, el último aprobado. Sin EXP |
| Rondas Architect y modo | 0. Dos revisiones independientes (§4) |
| Gates totales / verificables | Sin gates intermedios (proceso corto) |
| Full locales | Core: 2, sobre el código anterior a las revisiones y sobre el Candidato. UI: 0 |
| Intentos de Candidato e invalidaciones | 2: `4c6e7f16d` (CI rojo: las pruebas nuevas no compilaban; el programa sí) y `fecb565b5` |
| Intentos de CI y rojos no leídos | 3 corridas de push con código, 1 roja (`4c6e7f16d`), leída y corregida |
| Rondas del Owner | 3 de producto sobre el boceto |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | No aplica todavía |
| Duración activa del Owner | UNKNOWN (no declarada) |
