# Evidencia — I-88, lote 2 (página «Columna»)

Fecha: 2026-12-22. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el trabajo.

- **Unidad / iniciativa:** I-88-L02 / I-88. **Base:** la rama de la viga, `feature/i88-columnas-y-vigas`, en `9013fbc71`; esa rama sale de `main` `aa6b06bf0`.
- **Contrato:** [I-88](../../initiatives/I-88-columnas-y-vigas.md) §4.2. **Decisión:** [ADR-0086](../../adr/0086-la-columna-suelta-es-un-rack-del-dibujo.md).
- **Guía de la Owner Validation:** [doce casos](I-88-L02-ov-guide.md).

## 1. Órdenes del Owner

Literales en [decisiones](../decisions/I-88.md) §12 y §13. La que pide el boceto: «Con los mismos detalles que hiciste aquí, has el boceto de la página columna incluyendo
investigación». La que abre la programación: «Prográmala». Y la que llegó mientras se programaba: «una columna puede tener varios cartabones, o varias configuraciones» (D-46).

El marco rígido es solo un boceto (D-55 a D-61). No hay código suyo en esta rama.

## 2. El Candidato

- `FINAL_CANDIDATE_SHA`: `eaa76c600d0a521bf3ceabe4a0f41de837cf8146`. El código empieza en `147256bdc`; los arreglos de las revisiones y de las alteraciones son `a5c43a053`, `6ccc6f2df`, `1534d6acb` y el propio Candidato.
- **CI de push:** ejecución `50998461984` sobre ese SHA, todos los trabajos en verde. Antes hubo un rojo, en `a5c43a053` (`50982507825`): el trabajo del Plugin no admite advertencias del compilador y dos pruebas nuevas tenían una (CS8602 y CS8603). Se
  corrigió en `6ccc6f2df`.
- **Core Full en local**, `Category!=Legacy`, con árbol limpio, sobre ese SHA: 23 954 correctas, 403 omitidas, 0 fallos, de 24 357; 14 min 44 s.
- **UI Full en local**, `Category!=Legacy`, con árbol limpio, sobre ese SHA: 4297 correctas, 34 omitidas, 0 fallos, de 4331; 16 min 4 s.
- **Build Debug** de la UI y del Plugin sobre ese SHA, en su propio worktree: 0 advertencias y 0 errores. DLL `D:\i88-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`,
  SHA-256 `20b9bc690f52fa182b7bb76eb0e4a2c2c055f0710bc5a332ab8fc1858a328d88`, ProductVersion `1.0.0+eaa76c600d0a521bf3ceabe4a0f41de837cf8146`. Trae también la página «Viga».
- **Antes del Candidato**, dos Core Full: la primera con 16 fallos, todos de listas que cuentan los tipos de rack y las órdenes, que se pusieron al día; la segunda, sin fallos (23 940 de 24 343, con
  403 omitidas).

## 3. En AutoCAD, con ese DLL

### 3.1 Sin pantalla

En `accoreconsole` aislado, con un dibujo nuevo:

- **229 comprobaciones, 0 fallos y AUDIT con 0 errores.** Inserta una columna con placa base, cartabones, tapa, vigas que recibe, atiesadores y troqueles en sus tres vistas; compara cada bloque con la vista que calcula el programa; la
  cambia en su lugar; un solo «U» la regresa entera; guarda una plantilla, la cambia y se redibujan sus columnas; la renombra y la elimina; cuenta el BOM; copia con el sello de RACKDUPLICAR; con una
  capa bloqueada no deja nada a medias; dibuja un canal, un ángulo y un HSS; y reabre el archivo guardado con las mismas columnas.
- **Las órdenes de verdad**, con su petición en la puerta y los puntos escritos: `RACKCOLUMNAINSERTAR` con un punto y el UCS girado, `RACKCOLUMNAAPLICAR` en su lugar, y `RACKCOLUMNAINSERTAR`
  sin petición, que lo dice y no hace nada.

### 3.2 Con pantalla

En un AutoCAD 2025 abierto por la sesión, sin ningún otro abierto y con la computadora sin uso, con un dibujo nuevo y la página manejada por sus botones:

- `RACKCOLUMNA` abre la página. Se agregaron dos grupos de cartabones, una viga sobre un ángulo de asiento, otra con placa de cortante al alma, atiesadores, un grupo de troqueles y la tapa.
- «Insertar en el dibujo» puso las tres vistas en el punto escrito. «Actualizar» con otro alto las redibujó en su lugar; un solo `U` las regresó y `REDO` las volvió a poner.
- «Volver a leer del dibujo»; «Guardar como plantilla…»; una segunda columna con esa plantilla y otro alto; `RACKEDITAR` sobre la primera; «Actualizar plantilla y su otra columna» cambió las dos, y un solo
  `U` las regresó.
- Las dos salen en la lista de racks, en «BOM y lista de racks» y su plantilla, en «Plantillas de dibujo». La página «Viga» también abre.
- **Vistas en imagen**, no solo leídas: la página en cinco pestañas, el dibujo, el BOM y las plantillas. AutoCAD se cerró sin guardar.

**No se probó** con pantalla: picar puntos con el ratón, la biblioteca, «Copiar como nueva», «Traer la de ahora», los demás perfiles, ni un dibujo con racks de otros sistemas. Después de insertar, la
lista de racks de la ventana espera a «Volver a leer la lista», como con los demás sistemas.

## 4. Las revisiones independientes

- **Sobre `3fcae58ec`**, dos, cada una en su worktree: el modelo, las reglas y el dibujo (11 hallazgos), y la página (8). Los más serios: un grupo de troqueles fuera del perfil tiraba la
  página, las plantillas de viga se daban por leídas sin estarlo, y dos columnas iguales podían salir como dos partidas del BOM. **Todos se corrigieron en `a5c43a053`**, con su prueba.
- **Sobre `a5c43a053`**, los mismos dos revisores comprobaron los arreglos y lo que pudieron romper. Del modelo, 8 cerrados y 3 a medias, por avisos que salían de más, y tres fallos que ya estaban; el
  más importante, la placa de cortante de una viga acostada se dibujaba dentro de su patín. De la página, 7 cerrados y 1 a medias, un error nuevo (voltear la viga y regresarla borraba la pieza
  cambiada a mano) y dos detalles. **Todos se corrigieron en `6ccc6f2df` y `1534d6acb`**, con su prueba. Los revisores no volvieron a ver esos arreglos: los cubren sus pruebas y las alteraciones de abajo.
- **Al mirar los dibujos de esos arreglos**, la sesión halló uno más: una placa de cortante que queda fuera del patín de la columna no avisaba. Ahora avisa.
- **Comprobaciones por fuera del programa:** 886 columnas al azar en las tres vistas contra un cálculo aparte, 5038 parejas de columnas contra la marca del BOM, 4284 combinaciones de columna y viga
  con las piezas ofrecidas, y 7200 pasos al azar en la página contra un dibujo en memoria.
- **Sensibilidad:** el cambio se alteró a propósito 121 veces, una línea a la vez. En 20 ninguna prueba lo notaba: a 18 se les agregó su prueba, y al repetirlas ya se notan. Quedan dos sin prueba, las dos
  menores: que «Copiar como nueva» solo quite el nombre a la columna que se ve en la página y no a otras de «Deshacer», y que el aviso de la placa fuera de la columna no salga además del de «no cabe»
  cuando la viga va entre los patines.

## 5. Desviaciones

1. **Lo que el proceso corto no hace:** Discovery con DC-01 a DC-09, revisión del Architect, conformidad del Coordinator, Freeze, y READY-01 a READY-09.
2. **La sesión probó la página con pantalla solo en lo principal** (§3.2). Los casos CL-01 a CL-12 la prueban completa y son del Owner.
3. **La tabla de barrenos para anclas** sale de una página que reproduce la tabla 14-2 de AISC, no del manual. Solo el renglón de 1" se cotejó con otra fuente. Conviene cotejarla con el manual; el
   barreno se puede escribir a mano.
4. **Código repetido a propósito.** La puerta, las plantillas, la página y el dibujo de la columna copian la forma de los de la viga, porque la viga está en validación y no se debía tocar. Es deuda: se
   unifican cuando las dos estén en `main`.
5. **Lo que decidió la sesión** (D-47 a D-54) se le dice al Owner en la entrega. La D-50, dónde va el atiesador frente a un cartabón con placa, la debe confirmar quien calcula.

## 6. Hallazgos de la viga, sin corregir

Salieron al revisar la columna. La viga está en validación y no se tocó:

- La partida de una viga en el BOM depende del orden en que se describen sus grupos: dos vigas iguales descritas en otro orden salen como dos partidas.
- Lo que la página «Viga» recuerda de un extremo puede volver después de «Deshacer», aunque sea de otra viga.

## 7. Una observación de las pruebas

En 4 de 7 corridas del revisor con las pruebas de la página «Columna», WPF escribió `NullReferenceException` en `DataBindEngine.DoCleanup` después de «Finished», al cerrarse el proceso de
pruebas. No hay código de RackCad en la traza y las corridas cuentan como correctas. No salió en las de esta sesión.

## 8. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
| --- | --- |
| Arquetipo inicial / final y disparadores | NEW ARCHITECTURE / NEW ARCHITECTURE; M-02 y M-06 |
| Rondas de Discovery y EXP | 0 con el formato DC; un boceto con el Owner. Sin EXP |
| Rondas Architect y modo | 0. Dos revisiones independientes, con una segunda vuelta sobre los arreglos (§4) |
| Gates totales / verificables | 4 en el contrato §8, con «Columna» en lugar de «Viga»; se cerraron juntos en el Candidato |
| Full locales | 3 de Core (la primera con 16 fallos, la segunda sin fallos, la del Candidato) y 1 de UI |
| Intentos de Candidato e invalidaciones | 1, sin invalidaciones |
| Intentos de CI y rojos no leídos | 3 ejecuciones con código; 1 rojo, leído y corregido |
| Rondas del Owner | 1 sobre el boceto y 1 aclaración; ninguna todavía sobre el programa |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | No aplica todavía |
| Duración activa del Owner | UNKNOWN (no declarada) |

## 9. Owner Validation e integración

Pendientes. Las dos son del Owner. La columna va encima de la viga: integrarla integra también la viga, así que «Viga» se valida antes o a la vez, con este mismo DLL.
