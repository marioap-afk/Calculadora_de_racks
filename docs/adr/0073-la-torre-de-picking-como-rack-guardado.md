# ADR-0073: La torre de picking es un rack guardado, con su tipo, su envoltura y su documento

- **Estado:** aceptado por delegación (decisión 14 de las «Quince decisiones»; orden nocturna del Owner del 2026-12-17, citada en las
  [decisiones de I-79](../automation/decisions/I-79.md) §6 y §8). El Owner puede corregirlo.
- **Fecha:** 2026-12-18
- **Decisores:** Owner (pidió el módulo de picking completo); sesión de I-79 (redactó)
- **Iniciativa relacionada:** I-79 (Torres de picking), Lote 4, rama `feature/i79-l04-la-torre-guardada`

## Contexto

Hasta el Lote 3, la torre de picking es una página de la ventana que inserta vistas como **esquemas sueltos**: bloques sin datos de rack, que
no salen en la lista, ni en el BOM, ni se reabren. Para que la torre sea un módulo como los demás, cada torre del dibujo tiene que saber qué es,
quién es y cómo es. Los demás racks lo hacen con tres piezas:
- un valor de `RackSystemKind`;
- una envoltura `RackEmbedDocument` en cada bloque de vista (ADR-0009, la identidad por GUID);
- el documento de su diseño, versionado (ADR-0028 D1).

Cantiléver (ADR-0028) es el último tipo que se agregó así.

Una torre se inserta en varias vistas a la vez: la lateral, las caras, una planta por nivel, la tabla de posiciones y la de piezas. Las vistas no
son las del códec de vistas de los racks (frontal, lateral, planta por posición), y la torre no tiene todavía un editor que la reabra.

## Decisión

1. **Un tipo nuevo, al final:** `RackSystemKind.PickTower`, después de `Cantilever`. Los números de los siete anteriores no cambian. El nombre
   del miembro queda **congelado**: el archivo de diseño lo escribe por nombre.
2. **La envoltura, en cada vista.** Cada bloque de vista de una inserción lleva la misma `RackEmbedDocument`:
   - `Kind = "picktower"`, **congelado** desde la primera vez que se guarda;
   - el mismo `Id` (un GUID nuevo por inserción);
   - el mismo `Name`;
   - el mismo `Design`.

   Lo único que cambia de una vista a otra es `View` y `Section`, con palabras que ningún otro rack usa, **congeladas**:
   - `corte`, la lateral;
   - `cara` con 0 (izquierda) o 1 (derecha);
   - `planta-nivel` con el número del nivel;
   - `posiciones`;
   - `estructura`.

   El códec de vistas de los racks no conoce el tipo, así que RACKPROYECTAR rechaza la torre. «Lateral» y «planta» no se usan porque ya
   significan algo para los racks: «Llevar al almacén» busca la planta de un rack.
3. **El documento es la intención, no el dibujo.** `PickTowerDocument` (`SchemaVersion` "1.0") guarda el corte tal como lo escribe la página:
   - el nombre, los frentes y el ancho de frente;
   - los dos bloques y el túnel con su viga;
   - el alto de carga y los dos fondos de cabecera;
   - cada nivel, con su elevación, su fondo de posición y su carril de cada lado.

   Sus campos son nulables y conserva los desconocidos (`JsonExtensionData`, I-11). Un documento de versión mayor no se lee: falla cerrado.
   La estructura, las vistas y el BOM se calculan del documento, nunca se guardan.
4. **En la envoltura va el envoltorio del archivo de diseño** (`RackProjectDocument` con `Kind = PickTower`), como en Cantiléver: el dibujo y
   un archivo de diseño de la biblioteca, cuando llegue, leen lo mismo, con la misma guarda de versión. La torre tiene su ranura, `PickTower`,
   que **no se escribe cuando está vacía**: los archivos de los demás tipos no cambian ni un byte. El documento copia el corte campo por campo,
   con nombres propios en disco, y una prueba recorre el corte para que un campo nuevo no se olvide.
5. **Un manejador** (`IRackKindHandler`) desde el primer día, porque un tipo con envoltura y sin manejador es un error visible (ADR-0028 D2):
   - **BOM:** las piezas de la estructura de una línea, por las líneas de la torre;
   - **copia:** RACKDUPLICAR le pone a la copia su nombre también dentro del documento;
   - **RACKEDITAR:** dice que la torre todavía no se reabre. Reabrirla y actualizarla en su lugar es el Lote 5, que reemplaza ese mensaje.
6. **El nombre automático** es «Torre N» (I-60): el prefijo es la etiqueta del BOM, «Torre». Los títulos y los nombres de bloque de las vistas
   llevan el nombre del rack.
7. **Las torres de los Lotes 1 a 3 no se convierten.** No tienen envoltura y siguen siendo esquemas sueltos.

## Alternativas consideradas

- **Guardar la torre en el NOD o en un archivo aparte.** RackCad ya identifica cada rack por la envoltura de sus bloques (ADR-0009). Otro
  lugar obligaría a mantener dos fuentes en sincronía.
- **Una envoltura solo en la lateral.** Al borrar la lateral se perdería la torre, aunque sus otras vistas siguieran ahí. Con la envoltura en
  cada vista, cualquier vista basta para reconocerla, como en los demás racks.
- **Reusar los nombres de vista de los racks** (frontal, lateral, planta). Significan otra cosa: la planta de un rack es su huella, y
  «Llevar al almacén» la busca por ese nombre; la lateral de un rack es un corte en un poste. Con esos nombres, el código común tomaría las
  vistas de la torre por vistas de rack.
- **Solo el documento en la envoltura, como la cama.** Es más corto, pero la biblioteca y el dibujo leerían dos formatos distintos, y la guarda
  de versión del envoltorio no lo cubriría. Cantiléver, el tipo más reciente, guarda el envoltorio.
- **Guardar también la geometría.** Se calcula del corte. Guardarla daría dos verdades que se pueden separar (ADR-0028 D1).
- **Hacer todo en un lote, con reabrir y actualizar.** Es el doble de código en los registros compartidos y en las puertas de la ventana. Se
  separa para que cada lote tenga una revisión y una validación del Owner de tamaño razonable.

## Consecuencias

- **Positivas:**
  - la torre sale en la lista, en el BOM y en RACKDUPLICAR con lo que ya existe;
  - el Lote 5 solo agrega las puertas de la ventana.
- **Costos aceptados:**
  - Una versión anterior de RackCad que abra un dibujo con torres no las conoce. RACKBOMTOTAL de esa versión se detiene y RACKDUPLICAR las
    rechaza. Es el mismo costo que tuvo Cantiléver.
  - El nombre `PickTower`, la marca `picktower` y los nombres de vista quedan congelados.
  - Mientras no exista el Lote 5, una torre guardada se corrige insertando otra.
- **Después de la revisión independiente** (decisiones D-31 a D-35 del registro de I-79):
  - el nombre con que abre la página vale como «sin nombre», como el de una plantilla de cabecera;
  - la copia cambia solo el nombre sobre el JSON tal como está, así que los campos desconocidos sobreviven a cualquier profundidad;
  - la envoltura de cada vista recibe el sobre anterior como parámetro, como la de los demás tipos.

## Referencias

- ADR-0009 (identidad por GUID), ADR-0010 («Actualizar» e «Insertar»), ADR-0028 (Cantiléver: D1, D2 y D5), I-11 (campos desconocidos), I-60
  (nombre automático).
- [I-79](../initiatives/I-79-torres-de-picking.md) §5 y §7; [contrato del Lote 4](../initiatives/I-79-L04-la-torre-guardada.md).
