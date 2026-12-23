# Evidencia — I-88 (página «Viga»)

Fecha: 2026-12-21. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el trabajo.

- **Unidad / iniciativa:** I-88 / I-88. **Base:** `main` `aa6b06bf0`, que ya contiene el SHA efectivo de Workflow V2. **Reclamo:** `551b270b6`.
- **Contrato:** [I-88](../../initiatives/I-88-columnas-y-vigas.md) §4.1. **Decisión:** [ADR-0085](../../adr/0085-la-viga-suelta-es-un-rack-del-dibujo.md).
- **Guía de la Owner Validation:** [doce casos](I-88-ov-guide.md).

## 1. Órdenes del Owner

Literales en [decisiones](../decisions/I-88.md) §1 a §10. La que abre la iniciativa: «Para poder poner las columnas y vigas, me gustaría hacer un módulo separado de los pickings
que alimente esta sección». La que abre la programación, sobre el séptimo boceto: «Creo que con eso es suficiente, quedó excelente, pasemos a la programación». Y la que
acota: «no es necesario ampliar el alcance a productos propios, con los del catálogo es suficiente».

## 2. El Candidato

- `FINAL_CANDIDATE_SHA`: `c868e6a9c35ae0cb087d197adcce32f4e7753e78`. Son `c18eff856` (la viga, su guardado, sus plantillas y su dibujo), `da6f3ca6a` (la página) y los arreglos y las pruebas que pidieron las revisiones, `5c2c49bd0`, `2e3346805`, `ad829754f`, `a7a8b1120`, `7e00f3fbc` y `c868e6a9c`.
- **CI de push:** ejecución `50940815191` sobre ese SHA, todos los trabajos en verde. Antes hubo un rojo, en `5c2c49bd0` (`50930009272`): el trabajo del Plugin no admite
  advertencias del compilador y una prueba nueva tenía una (CS8602). Se corrigió en `2e3346805`.
- **Core Full en local**, `Category!=Legacy`, con árbol limpio, sobre ese SHA: 23 863 correctas, 403 omitidas, 0 fallos, de 24 266; 10 min 24 s.
- **UI Full en local**, `Category!=Legacy`, con árbol limpio, sobre ese SHA: 4232 correctas, 34 omitidas, 0 fallos, de 4266; 18 min 49 s.
- **Build Debug** de la UI y del Plugin sobre ese SHA, en su propio worktree: 0 advertencias y 0 errores. DLL `D:\i88-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`,
  SHA-256 `d5fd9f77cb2fde054c7d37d1295b3a12b7372d8158b6e4ff05e3758cb16869e2`, ProductVersion `1.0.0+c868e6a9c35ae0cb087d197adcce32f4e7753e78`.
- **La primera Core Full**, antes del primer commit de código, dio 17 fallos de 24 207: todos de listas que cuentan los tipos de rack y las órdenes. Se pusieron al día.

## 3. Sin pantalla, con ese DLL

En `accoreconsole` aislado, con un dibujo nuevo:

- **276 comprobaciones, 0 fallos y AUDIT con 0 errores.** Inserta una viga con placa de extremo, ángulos, despatinado, atiesadores, cartabón con placa y troqueles en el alma y en
  los patines, en sus cuatro vistas; compara cada bloque con la vista que calcula el programa (cuántas líneas, cuántas ocultas, sus límites, sus capas y su lugar); la cambia de perfil,
  largo y nombre en su lugar; un solo «U» la regresa entera; la pone entre dos puntos, de derecha a izquierda; guarda una plantilla, la cambia y se redibujan sus dos vigas, y un «U»
  regresa las vigas y el registro; la renombra y la elimina; agrega una segunda planta y le cambia el nombre con dos vistas iguales; cuenta el BOM; copia con el sello de
  RACKDUPLICAR; con una capa bloqueada no deja nada a medias; dibuja un canal, un ángulo, un HSS y un canal volteado; y reabre el archivo guardado con las mismas vigas.
- **Las órdenes de verdad**, con su petición en la puerta y los puntos escritos: `RACKVIGAINSERTAR` con un punto, `RACKVIGAINSERTAR` con dos puntos y el UCS girado 90 grados,
  `RACKVIGAAPLICAR` en su lugar, y `RACKVIGAINSERTAR` sin petición, que lo dice y no hace nada.
- **No cubre** la ventana dentro de AutoCAD con pantalla, `REDO`, ni un dibujo con racks de otros sistemas.

## 4. Las revisiones independientes

- **Sobre `da6f3ca6a`**, dos, cada una en su worktree: el modelo, el guardado y el dibujo (11 hallazgos: 1 alto, 6 medios y 4 bajos), y la página (18: 5 altos, 6 medios y 7 bajos). El alto del modelo
  y uno de la página son el mismo: en un perfil volteado, «arriba» quedaba abajo. **Todos se corrigieron en `5c2c49bd0`**, cada uno con su prueba. De las dudas que dejaron se
  atendieron tres (el canal como viga que recibe, el nombre de la copia y el texto que cuenta las vigas de una plantilla). Las otras: una plantilla que esta versión no lee deja sin leer todo el
  registro, como en las demás listas; y «Plantillas de dibujo» dice «Al día» en todas las de viga.
- **Sobre `5c2c49bd0`**, los mismos dos revisores comprobaron los arreglos y lo que pudieron romper: de los 29 hallazgos, 26 cerrados y tres a medias, más 11 nuevos, uno
  medio y los demás bajos. Los más serios: leer otra vez del dibujo apagaba la marca «El dibujo cambió» sin haber leído la viga y vaciaba «Deshacer», y una plantilla que
  solo llevaba una viga se perdía al quitársela. **Todos se corrigieron en `2e3346805`**, cada uno con su prueba.
- **Sobre `ad829754f`**, el revisor de la página hizo una tercera vuelta corta: todo cerrado y nada nuevo. Simuló un AutoCAD con dos dibujos y 24 000 pasos al azar con la lógica real de la
  escritura: 0 problemas, y 16 en la versión anterior. Los arreglos del modelo de esa vuelta no los volvió a ver su revisor; los cubren sus pruebas y las alteraciones de abajo.
- **Después de esa vuelta** solo cambió, fuera de las pruebas, el nombre accesible de una caja de la página (`7e00f3fbc`).
- **Sensibilidad:** el cambio se alteró a propósito 123 veces, una línea a la vez. En 24 ninguna prueba lo notaba: se agregó su prueba y se repitieron. Dos de ellas ya no se pueden repetir, porque el código
  que alteraban cambió.

## 5. Desviaciones

1. **Lo que el proceso corto no hace:** Discovery con DC-01 a DC-09, revisión del Architect, conformidad del Coordinator, Freeze, y READY-01 a READY-09.
2. **La página no se probó dentro de AutoCAD con pantalla.** El Owner tiene abierto el suyo, y abrir otro le quita el foco. La página se probó fuera de AutoCAD, dibujada en imágenes, y las
   órdenes sin pantalla (§3). Los casos VG-01 a VG-12 la prueban ahí.
3. **Las cotas y medidas de inicio** (L4X4X3/8, tornillo de 3/4" cada 3", gramil de 2 1/4", holgura de 1/2") son de la sesión: el Owner aprobó el boceto con ellas y no dijo otras.

## 6. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
| --- | --- |
| Arquetipo inicial / final y disparadores | NEW ARCHITECTURE / NEW ARCHITECTURE; M-02 y M-06 |
| Rondas de Discovery y EXP | 0 con el formato DC; siete bocetos con el Owner, el último aprobado. Sin EXP |
| Rondas Architect y modo | 0. Dos revisiones independientes, con una segunda vuelta sobre los arreglos (§4) |
| Gates totales / verificables | 4 en el contrato §8; se cerraron juntos en el Candidato |
| Full locales | 2 de Core (la primera, antes del primer commit de código, con 17 fallos; la del Candidato) y 1 de UI |
| Intentos de Candidato e invalidaciones | 1, sin invalidaciones |
| Intentos de CI y rojos no leídos | 5 ejecuciones con código; 1 rojo, leído y corregido |
| Rondas del Owner | 7 sobre los bocetos; ninguna todavía sobre el programa |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | No aplica todavía |
| Duración activa del Owner | UNKNOWN (no declarada) |

## 7. Lo que la torre de picking necesitará de aquí

Para el lote de I-79 que tome sus vigas de este módulo (la torre no se tocó):

- **Elegir la viga:** `SteelBeamTemplates.Of(registro, vigas)` da las plantillas de viga del dibujo con su `Id`; la torre guarda ese `Id` y una copia del contenido, como hace una viga.
- **Su alto:** `SteelBeamSection.Of(contenido, catálogo).Height`, en lugar de los 21" y 18" escritos hoy.
- **Su largo:** la torre pone el claro entre caras en `SteelBeam.Length`; `SteelBeamParts.CutLength` da el corte del perfil, sin las placas ni la holgura de los ángulos.
- **Si cabe:** `SteelBeamRules.ErrorsOf`, y `LengthNoticesOf` para lo que solo se sabe con ese largo.
- **Su dibujo:** `SteelBeamViews.Build` da la frontal, la planta y las laterales como líneas y círculos, con su cero en el extremo izquierdo, arriba. La torre decide dónde va cada una.
- **Su BOM:** `SteelBeamBom.Build` da un componente «Viga» con sus piezas; la torre lo multiplica y le pone su parte.
- **Falta por decidir con el Owner:** si la torre redibuja sus vigas al cambiar la plantilla o al abrirla, y las columnas, que son otro lote.

## 8. Owner Validation e integración

APROBADA e integrada el 2026-12-23, junto con «Columna» y «Marco rígido», por orden del Owner («Integra las tres»). El detalle, el Candidato que se integró y sus pruebas están en la
[evidencia del marco](I-88-L03-evidence.md) §7.
