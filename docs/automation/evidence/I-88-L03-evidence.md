# Evidencia — I-88, lote 3 (página «Marco rígido»)

> **Superado el 2026-12-22, sin validar.** El Owner no aceptó el enfoque de este lote: la columna y la viga deben salir enteras de sus motores ([decisiones de I-88](../decisions/I-88.md) §17). El Candidato `6ba654e2c` no se
> valida ni se integra. Lo que sigue queda como registro.

Fecha: 2026-12-22. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el trabajo.

- **Unidad / iniciativa:** I-88-L03 / I-88. **Base:** la rama de la columna, `feature/i88-l02-columna`, en `dbd28e925`, con `main` `136e9edda` (I-90) unido en `09a6ad8e9`, sin conflictos.
- **Contrato:** [I-88](../../initiatives/I-88-columnas-y-vigas.md) §4.3. **Decisión:** [ADR-0087](../../adr/0087-un-marco-rigido-es-un-rack-del-dibujo.md).
- **Guía de la Owner Validation:** [doce casos](I-88-L03-ov-guide.md).

## 1. Órdenes del Owner

Literales en [decisiones](../decisions/I-88.md) §14 y §16. El boceto se aprobó con «Prográmalo», en respuesta a «¿Programo el marco como está en el boceto, o le faltan cambios?».

## 2. El Candidato

- `FINAL_CANDIDATE_SHA`: `6ba654e2cab45e021424e9535f58d74aa11b04e5`. El código empieza en `3ac32aa2a` (modelo), `123c62c11` (órdenes, plantillas y dibujo) y `4bf929db0` (página); los arreglos de la revisión son
  `92f353302` y `7069f5c43`. El Candidato solo agrega pruebas a `7069f5c43`: el programa es el mismo.
- **CI de push:** ejecución `51224062374` sobre ese SHA, los seis trabajos en verde
- **Core Full en local**, `Category!=Legacy`, con árbol limpio, sobre ese SHA: 24 195 correctas, 403 omitidas, 0 fallos, de 24 598. En tres partes a la vez, repartidas por la primera
  letra de la clase; ninguna prueba se repite entre partes y la suma es el total. 11 min.
- **UI Full en local**, `Category!=Legacy`, con árbol limpio, sobre ese SHA: 4381 correctas, 34 omitidas, 0 fallos, de 4415; 20 min, a la vez que Core.
- **Build Debug** del Plugin sobre ese SHA, en su propio worktree: 0 advertencias y 0 errores. DLL `D:\i88-l03-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`,
  SHA-256 `a7e5e5a0c04a620e299f2442ffb3667455d38f568d310f436f6d6bca66fcede2`, ProductVersion `1.0.0+6ba654e2cab45e021424e9535f58d74aa11b04e5`. Trae también las páginas «Viga» y «Columna».
- **Build Release de la solución**, sin incremental: 0 advertencias `CS` y 0 errores.

## 3. En AutoCAD, sin pantalla

En `accoreconsole` aislado, con ese DLL y un dibujo nuevo:

- **757 comprobaciones, 0 fallos y AUDIT con 0 errores.** Inserta marcos con las nueve uniones, con columna abierta y con tubo, con una unión distinta en cada lado y con la columna que sigue o que termina ahí; con la
  viga a ras de su columna y con barrenos que no alcanzan la viga. Compara cada bloque con la vista que calcula el programa; cambia el marco en su lugar; un solo «U» lo regresa entero; guarda una
  plantilla, la cambia y se redibujan sus marcos; la renombra y la elimina; cuenta el BOM; copia con el sello de RACKDUPLICAR; con una capa bloqueada no deja nada a medias; inserta entre dos puntos en
  varias direcciones; y reabre el archivo guardado con los mismos marcos.
- **Las órdenes de verdad**, con su petición en la puerta y los puntos escritos: 5 comprobaciones, 0 fallos. `RACKMARCOINSERTAR` con un punto, con el UCS girado y con dos puntos, entre ejes y entre caras;
  `RACKMARCOAPLICAR` en su lugar; y `RACKMARCOINSERTAR` sin petición, que lo dice y no hace nada.

**Con pantalla en AutoCAD no se probó nada:** la computadora estaba en uso. La página sí se vio en imagen, pestaña por pestaña: con sus nueve uniones, con plantillas, con los dos lados distintos, con la columna que termina en su tapa, con la viga a ras de su columna y en ventana angosta.

## 4. La revisión independiente

Una revisión aparte de quien programó, sobre `4bf929db0`, con código propio para comprobar:

- **Sin hallazgos** en la geometría (unos 7 000 marcos al azar contra un cálculo aparte, y 121 248 combinaciones de las que la página ofrece, ninguna con error), las dos cuentas (5 950), las vistas (452), el
  BOM por unión, lo que se guarda, ni en unos 14 600 pasos al azar de la página, 9 400 de ellos contra un dibujo imitado.
- **Tres hallazgos medianos:** al insertar con dos puntos, «Deshacer» o un cambio hecho mientras AutoCAD preguntaba regresaba el claro de la página, y «Actualizar» encogía el marco; con el vuelo en 0 algunas
  uniones «Encima» daban error aunque la página dice que se puede; y algunos errores nombraban grupos de barrenos y atiesadores que el usuario no hizo.
- **Seis menores:** la palabra «barrenoes»; dos columnas para otra ancla contadas como iguales; dos columnas espejo sin decir por qué salen aparte; las anclas afuera de los patines, que una placa angosta no
  aceptaba; un perfil con una posición imposible, que lanzaba una excepción; y la medida «Libre», que no cuenta la tapa.

Los nueve se corrigieron en `92f353302`, cada uno con su prueba. «Libre» se dejó como en el boceto y la nota de la página dice la diferencia (D-78). El mismo
revisor vio los arreglos: ninguno grave ni mediano, el claro entre dos puntos no se pierde en 7 200 pasos contra el dibujo imitado, y dos detalles menores con medidas absurdas, corregidos en `7069f5c43`: el
error del atiesador de abajo proponía subir la columna, y un cartabón casi plano no avisaba. Ese último cambio ya no lo vio.

**Cambios al azar en el código:** se alteró el código línea por línea, al azar, para ver si alguna prueba del marco lo notaba. De 84 cambios, 34 pasaban sin que ninguna los viera. Se agregaron pruebas y se
repitieron los 34 sobre el código del Candidato: 29 ya se notan. De los otros cinco, uno era de una línea que se quitó, porque no hacía nada, y cuatro no cambian lo que se ve: uno es una diferencia de
millonésimas, en dos el dato malo lo detiene de todos modos otra comprobación, y el último es de un texto que ningún aviso usa.

## 5. Desviaciones

1. **Lo que el proceso corto no hace:** Discovery con DC-01 a DC-09, revisión del Architect, conformidad del Coordinator, Freeze, y READY-01 a READY-09.
2. **La sesión no probó la página dentro de AutoCAD.** Los casos MR-01 a MR-12 la prueban y son del Owner.
3. **Código repetido a propósito.** La puerta, las plantillas y la página del marco copian la forma de las de la viga y la columna, que están en validación. Es la misma deuda de
   [L02](I-88-L02-evidence.md) §5: se unifican cuando estén en `main`.
4. **Lo que decidió la sesión** (D-69 a D-79) se le dice al Owner en la entrega. D-65, por dónde pasan los tornillos cuando la viga lleva placa, entró con la orden de programar y se le pide confirmarla en MR-04.
5. **Cambios en archivos de los lotes anteriores:** casillas y dibujos de la columna que el marco usa pasaron a ser compartidos dentro de la UI, y las páginas «Viga» y «Columna» le avisan al marco cuando
   escriben una plantilla. Sus pruebas pasan sin cambios.

## 6. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
| --- | --- |
| Arquetipo inicial / final y disparadores | NEW ARCHITECTURE / NEW ARCHITECTURE; M-02 y M-06 |
| Rondas de Discovery y EXP | 0 con el formato DC; tres bocetos con el Owner. Sin EXP |
| Rondas Architect y modo | 0. Revisión independiente: 2, la segunda sobre los arreglos |
| Gates totales / verificables | 4 en el contrato §8, con «Marco rígido» en lugar de «Viga»; se cerraron juntos en el Candidato |
| Full locales | UI: 2 completas, sobre `7069f5c43` y sobre el Candidato. Core: 1 completa, sobre el Candidato; un intento antes, sobre `7069f5c43`, no llegó a correr ninguna prueba porque otra sesión tenía la máquina ocupada |
| Intentos de Candidato e invalidaciones | 2; `7069f5c43` se reemplazó para agregar pruebas, sin cambiar el programa |
| Intentos de CI y rojos no leídos | 3, todos en verde; ninguno sin leer |
| Rondas del Owner | 3 sobre los bocetos; la validación, pendiente |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | No aplica todavía |
| Duración activa del Owner | UNKNOWN (no declarada) |

## 7. Owner Validation e integración

Pendientes. Las dos son del Owner. El marco va encima de la columna y de la viga: integrarlo integra las tres páginas, así que «Viga» y «Columna» se validan antes o a la vez, con este mismo DLL.
