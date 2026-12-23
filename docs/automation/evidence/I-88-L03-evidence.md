# Evidencia — I-88, lote 3 (página «Marco rígido»)

Fecha: 2026-12-23. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el trabajo.

- **Unidad / iniciativa:** I-88-L03 / I-88. **Base:** la rama de la columna, `feature/i88-l02-columna`, en `dbd28e925`, con `main` `136e9edda` (I-90) unido en `09a6ad8e9`, sin conflictos.
- **Contrato:** [I-88](../../initiatives/I-88-columnas-y-vigas.md) §4.3. **Decisión:** [ADR-0087](../../adr/0087-un-marco-rigido-es-un-rack-del-dibujo.md).
- **Guía de la Owner Validation:** [doce casos](I-88-L03-ov-guide.md).

## 1. Órdenes del Owner

Literales en [decisiones](../decisions/I-88.md) §14 a §18.

- El primer marco se programó con «Prográmalo», sobre el tercer boceto. Al probarlo, el Owner no aceptó el enfoque: «la columna y la viga se deben de generar desde el motor que genera las columnas y las vigas,
  no directamente en marco rígido […] No programes aún». Ese Candidato es `6ba654e2c` y **no se valida ni se integra** (§8).
- Este se programó con «Sí, prográmalo», sobre el cuarto boceto. La pregunta decía que con eso, sin más, las dos dudas abiertas quedaban como en el boceto: el arreglo empieza en «Solo en este marco» (D-84), y con la viga
  encima y su propia placa los tornillos van a los lados del patín (D-65).

## 2. El Candidato

- `FINAL_CANDIDATE_SHA`: `87839f0a5ee10e47f67bf40da43471be5b6fb322`. El código es `23b76eb7e` (lo que «Columna» aprende), `d76db6713` (el marco de nuevo) y `0fdd43bf9` (los arreglos de las dos revisiones). El propio Candidato
  solo agrega documentos.
- **CI de push:** ejecución `51264049504` sobre ese SHA, los seis trabajos en verde.
- **Core Full en local**, `Category!=Legacy`, con árbol limpio, sobre ese SHA: 24 152 correctas, 403 omitidas, 0 fallos, de 24 555. En tres partes a la vez, repartidas por la primera letra de la clase; ninguna prueba se repite entre partes y la suma
  es el total. **La tercera parte se corrió dos veces:** la primera, con la UI Full y las otras dos a la vez y la computadora al 100 %, tuvo un fallo, `SteelBeamPlacedTests.ManyStiffenersAreLookedAtOnce`, que pide menos de 10 s y
  tardó 11.6 s. Repetida completa sobre el mismo SHA y los mismos binarios, sin las otras partes de Core: 15 486 correctas, 0 fallos, y esa prueba en 1.1 s. Es una prueba de la página «Viga», cuyo cálculo no cambió; su límite queda
  justo con mucha carga y conviene subirlo en la próxima vuelta.
- **UI Full en local**, `Category!=Legacy`, con árbol limpio, sobre ese SHA: 4398 correctas, 34 omitidas, 0 fallos, de 4432; 21 min, a la vez que Core.
- **Build Debug** del Plugin sobre ese SHA, en su propio worktree: 0 advertencias y 0 errores. DLL `D:\i88-l03-ov2\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`,
  SHA-256 `50a54a900bc9e12d8131951a8137618bd06e3db59e50c36b6d49feda4e419171`, ProductVersion `1.0.0+87839f0a5ee10e47f67bf40da43471be5b6fb322`. Trae también las páginas «Viga» y «Columna».
- **Build Release de la solución**, sin incremental: 0 advertencias `CS` y 0 errores.

## 3. En AutoCAD, sin pantalla

En `accoreconsole` aislado, con ese DLL y un dibujo nuevo:

- **898 comprobaciones, 0 fallos y AUDIT con 0 errores.** Inserta marcos con las nueve uniones, con columna abierta y con tubo, con los dos lados distintos y con uniones sin arreglar; compara cada bloque con la vista que
  calcula el programa; cambia el marco en su lugar; un solo «U» lo regresa entero; guarda una plantilla de marco, la cambia y se redibujan sus marcos; escribe el arreglo en la plantilla de una pieza, que
  redibuja las piezas sueltas que la siguen, no toca los otros marcos y también se regresa con un solo «U»; cuenta el BOM; copia con el sello de RACKDUPLICAR; con una capa bloqueada no deja nada a medias;
  inserta entre dos puntos en varias direcciones; y reabre el archivo guardado con los mismos marcos.
- **Las órdenes de verdad**, con su petición en la puerta y los puntos escritos: 5 comprobaciones, 0 fallos. `RACKMARCOINSERTAR` con un punto, con el UCS girado y con dos puntos; `RACKMARCOAPLICAR` en su
  lugar; y `RACKMARCOINSERTAR` sin petición, que lo dice y no hace nada.

**Con pantalla en AutoCAD no se probó nada.** La página sí se vio en imagen: sus pestañas, con plantillas, con las piezas abiertas dentro del marco, y la de «Uniones» con lo que falta, con barrenos que no caen
juntos, con uniones distintas, con la viga encima, con una columna distinta de cada lado y con los atiesadores fuera de su lugar.

## 4. Las revisiones independientes

Dos sobre `d76db6713`, cada una aparte de quien programó, en su propio worktree y con código propio para comprobar:

- **La página:** cinco hallazgos importantes y ocho menores. Los más serios: una medida cambiada y regresada quedaba marcada como cambio, y el marco dejaba guardar su pieza encima de una plantilla que alguien había cambiado
  después. Sus 17 comprobaciones quedaron como pruebas del repositorio.
- **El motor:** ninguno grave, seis importantes y cinco menores. Los importantes: la placa de cortante del lado contrario al alma de un canal se daba por buena; el apoyo de una viga longitudinal o dos barrenos para colgar
  algo cambiaban lo que el marco entendía por la unión; una propuesta quitaba lo que la columna o la viga traían para otra cosa; y con una viga de otro peralte los atiesadores quedaban fuera de su lugar sin decirlo.
- **Lo que comprobaron por fuera del programa:** 7 000 marcos y 17 658 propuestas al azar sin una excepción, el BOM de 18 marcos igual a la suma de las páginas de sus piezas, lo guardado igual al reabrir, y menos de
  30 ms por marco para sacar las propuestas.

**Todos se corrigieron en `0fdd43bf9`**, con su prueba (D-96 a D-99). Los revisores no volvieron a ver los arreglos. Lo que sí se hizo fue correr otra vez las comprobaciones del segundo sobre el código corregido: los mismos 7 000
marcos y 17 658 propuestas, sin excepciones, sin piezas encimadas que antes no lo estuvieran, y con los casos de sus once hallazgos ya corregidos.

## 5. Desviaciones

1. **Lo que el proceso corto no hace:** Discovery con DC-01 a DC-09, revisión del Architect, conformidad del Coordinator, Freeze, y READY-01 a READY-09.
2. **La sesión no probó la página dentro de AutoCAD.** Los casos MR-01 a MR-12 la prueban y son del Owner.
3. **Código repetido a propósito.** La puerta, las plantillas y la página del marco copian la forma de las de la viga y la columna, que están en validación. Es la misma deuda de
   [L02](I-88-L02-evidence.md) §5: se unifican cuando estén en `main`. Los campos de las piezas no se repiten: el marco usa las mismas páginas.
4. **Lo que decidió la sesión** (D-87 a D-99) se le dice al Owner en la entrega.
5. **Cambia «Columna», que está en validación:** en esta rama aprende las placas en los patines, los cartabones debajo de la tapa y el ángulo de arriba de la ménsula (D-85), y sus vistas ya no repiten una línea encima de
   otra. El Candidato de «Columna», `25b007fdc`, no cambia.
6. **Los marcos dibujados con el DLL rechazado no se abren** (D-87). Eran de prueba.

## 6. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
| --- | --- |
| Arquetipo inicial / final y disparadores | NEW ARCHITECTURE / NEW ARCHITECTURE; M-02 y M-06 |
| Rondas de Discovery y EXP | 0 con el formato DC; cuatro bocetos con el Owner. Sin EXP |
| Rondas Architect y modo | 0. Revisiones independientes: 2 en el Candidato rechazado y 2 en este |
| Gates totales / verificables | 4 en el contrato §8, con «Marco rígido» en lugar de «Viga»; se cerraron juntos en el Candidato |
| Full locales | Sobre `d76db6713`: Core sin fallos y UI con uno, de una lista de plantillas que ganó dos renglones, corregido. Sobre el Candidato: UI completa y Core completa, con su tercera parte repetida (§2) |
| Intentos de Candidato e invalidaciones | 2 del enfoque rechazado y 1 de este |
| Intentos de CI y rojos no leídos | 6 en verde, ninguno sin leer: 5 antes de la nueva orden y 1 sobre este Candidato |
| Rondas del Owner | 4 sobre los bocetos y 1 rechazo; la validación, pendiente |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | No aplica todavía |
| Duración activa del Owner | UNKNOWN (no declarada) |

## 7. Owner Validation e integración

Pendientes. Las dos son del Owner. El marco va encima de la columna y de la viga: integrarlo integra las tres páginas, así que «Viga» y «Columna» se validan antes o a la vez, con este mismo DLL.

## 8. El Candidato rechazado, `6ba654e2c`

`6ba654e2cab45e021424e9535f58d74aa11b04e5`, del 2026-12-22, sobre el tercer boceto. Tenía CI en verde (`51224062374`), Core Full y UI Full en local sin fallos, 757 comprobaciones en `accoreconsole` y una revisión independiente
cerrada. Ninguna de esas pruebas podía ver el problema, porque todas medían contra el boceto: el marco armaba la unión él mismo, quitaba lo que la columna traía para la viga y cambiaba los extremos de la viga de
plantilla. Lo vio el Owner con su propia columna. El detalle de ese Candidato está en la historia de este archivo.
