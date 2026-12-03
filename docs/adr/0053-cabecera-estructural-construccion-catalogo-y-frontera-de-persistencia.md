# ADR-0053: La cabecera declara su construcción; el catálogo legado reparte por `construccion` y una estructural se rechaza por defecto

- **Estado:** aceptado
- **Fecha:** 2026-11-29 (redacción y aceptación)
- **Decisores:** Owner del repositorio (**acepta**, 2026-11-29, en el chat: «Acepto el Adr»). Redactado por la sesión de I-72
  (Claude) como proyección de la Proposal V6 congelada.
- **Iniciativa relacionada:** I-72 — `feature/cabecera-estructural-atornillada`
  ([contrato](../initiatives/I-72-cabecera-estructural-atornillada.md), [Proposal V6](../initiatives/I-72-proposal-v6.md), Freeze
  `8f20352f`).
- **Delimita a:** [ADR-0020](0020-catalogo-neutral-de-secciones-estructurales.md), decisión 4 (la Proposal la cita como
  «ADR-0020 §4»). **Extiende a:** [ADR-0049](0049-parametros-calculados-namespace-rack-y-resumen-de-proyecto.md), decisiones 4 y 5.
  No reemplaza a ninguno.

> Este ADR es una proyección de la Proposal V6 congelada de I-72 (§2, §4, §6, §10 y §12). No añade ni cambia nada de ella. El
> detalle —geometría, resolvedor, invariantes, matriz de validación y gates— vive en la Proposal y en sus enmiendas `A-n`; aquí
> quedan solo las decisiones que restringen trabajo futuro fuera de I-72.

## Contexto

RackCad solo arma cabeceras **formadas**: poste omega con la celosía en troqueles del poste. El Owner fabrica además una cabecera de
perfil estructural: poste de canal con placas soldadas («placa M») y celosía de ángulo atornillada a esas placas. I-72 la añade como
categoría nueva, solo como cabecera suelta y solo en la ventana RackCad
([ADR-0052](0052-editor-clasico-legacy-ventana-rackcad-soportada.md)).

Cuatro hechos obligan a decidir antes de implementar:

1. **Las piezas son piezas con bloque del Owner, no secciones de norma.** El poste de canal de 3 in está medido sobre la pieza real y
   el catálogo AISC hoy no trae el ángulo de 1-1/2 in. El Owner decidió declararlas en el catálogo legado (`secciones.csv`,
   `base-plates.csv`, `blocks.csv`) y dejar AISC para después. La decisión 4 de ADR-0020 dice que `secciones.csv` «permanece como
   catálogo legado de los miembros actuales, sin cambio funcional»: una familia nueva de miembros y una columna que cambia el
   reparto lo contradicen.
2. **Los selectores leen las listas del catálogo.** Los selectores de poste de Selectivo, Dinámico y Push Back, y los de poste,
   celosía y placa base del configurador de cabecera —el clásico, que abren los tres sistemas, y la ventana RackCad—, leen
   `PostProfiles`, `TrussProfiles` y `BasePlates`. Ninguno filtra: una fila estructural que entrara en esas listas se ofrecería en
   todos ellos.
3. **La placa M no cabe en ninguna colección.** Es una pieza física que el BOM cuenta. `base-plates.csv` alimenta los selectores de
   placa base, y el validador de catálogos marca error en una fila de `connection-layout.csv` cuya pieza no está en ninguna lista de
   piezas. Ese validador corre hoy en las pruebas del catálogo distribuido, no dentro de AutoCAD.
4. **Una compilación anterior no debe leer una estructural como formada.** El envoltorio en el que se guarda el diseño de una
   cabecera suelta valida su propia versión de esquema y no la de la cabecera que lleva dentro: una marca de versión en la cabecera
   no la haría fallar, y la dibujaría, editaría o duplicaría con las reglas de la formada. Además el lector de AUTH-13 es de
   vocabulario cerrado: un miembro nuevo escrito en un diseño que ya existe lo vuelve ilegible para el lector AUTH-13 de una
   compilación anterior.

I-63 dejó además integradas dos decisiones que I-72 toca (ADR-0049, decisiones 4 y 5): un lector de diseño por kind (D-26) y
`RackOutputVerdict` como único sitio que compone la puerta de salida, hoy solo para Push Back (D-27).

## Decisión

1. **La construcción de una cabecera es un dato explícito.** `RackFrameConfiguration.Construction` vale `Formed` o
   `StructuralBolted`; ausente significa `Formed`. Es la autoridad de qué reglas aplican a una cabecera.

2. **El catálogo legado reparte las piezas por una columna `construccion`.**
   - `secciones.csv` y `base-plates.csv` reciben la columna `construccion`: vacía o `FORMADA` (todas las filas de `main`), o
     `ESTRUCTURAL`. El `rol` no cambia.
   - Un solo clasificador decide. El proveedor manda las filas `ESTRUCTURAL` de rol POSTE y CELOSIA, y las placas base
     `ESTRUCTURAL`, a listas propias: `StructuralPostProfiles`, `StructuralTrussProfiles` y `StructuralBasePlates`.
   - `PostProfiles`, `TrussProfiles` y `BasePlates` no reciben ninguna fila `ESTRUCTURAL`: con los datos de I-72 contienen
     exactamente lo que contienen en `main`.
   - Un valor desconocido, o `ESTRUCTURAL` en una fila LARGUERO o SEPARADOR, no carga la fila y es error del validador.

3. **Las placas de celosía tienen colección propia:** `lattice-plates.csv` → `RackCatalog.LatticePlates`, dentro del mismo sistema
   de catálogos. No entran en `base-plates.csv`.

4. **Una cabecera estructural se rechaza por defecto en la frontera de persistencia.** Solo la cabecera suelta puede abrir una
   estructural; cualquier otra lectura de datos guardados la rechaza con su motivo en vez de tratarla como formada.
   - La estructural suelta viaja en una ranura nueva, `StructuralHeader`, del envoltorio `RackProjectDocument`, con `Header` en
     nulo. `SchemaVersion` no cambia en ningún nivel.
   - La ranura y los campos nuevos de la cabecera no se escriben cuando son nulos: una cabecera formada, suelta o anidada en un
     documento de sistema, se reescribe idéntica.
   - Las lecturas que ya existen rechazan con su motivo una cabecera estructural. Solo la entrada de cabecera suelta la acepta;
     exige que la ranura y el campo `Construction` digan lo mismo y rechaza un envoltorio con `Header` y `StructuralHeader` a la
     vez.
   - La copia en memoria (`DeepCopy`) conserva la construcción: copia lo que ya está en memoria y no es una lectura.
   - Una compilación anterior no conoce la ranura, no encuentra `Header` y rechaza ese diseño como no utilizable: no puede
     dibujarlo, editarlo ni duplicarlo como formada.

5. **La decisión 4 de ADR-0020 queda delimitada, no reemplazada.** Es la expansión EXP-01 del Discovery de I-72, de clase A,
   resuelta por decisión del Owner y del Coordinador.
   - `secciones.csv` sigue siendo el catálogo legado. Desde I-72 recibe una familia nueva de miembros con bloque y una columna que
     cambia el reparto de sus filas.
   - Para los miembros que ya existían no hay cambio funcional: sus listas y sus selectores quedan como están, y el reparto por
     `rol` de ADR-0008 sigue igual para las filas vacías o `FORMADA`.
   - Las listas nuevas de `RackCatalog` son de piezas con bloque del catálogo legado; las que salen de `secciones.csv` conservan su
     `rol`. No son secciones del catálogo neutral: la decisión 3 de ADR-0020 y su «A vigilar» siguen intactos, y el catálogo neutral
     no se toca.
   - Las demás decisiones de ADR-0020 no cambian, incluida la adopción por configurador de su decisión 7.

6. **Las decisiones 4 y 5 de ADR-0049 se extienden solo para `cabecera`.**
   - Lector de diseño (D-26): para `cabecera`, `RackMetricDesignReader` usa la entrada de cabecera suelta. Una estructural es
     legible y cuenta en la población, igual que la acepta el handler del BOM.
   - Puerta de salida (D-27): `RackOutputVerdict` sigue siendo la única composición y recibe la rama de `cabecera`. Si el diseño se
     lee como cabecera estructural, la resuelve: sin motivos, `Allow`; con motivos, `Deny` con el motivo; catálogo no disponible o
     excepción, `Undetermined`. Cualquier otro diseño de `cabecera`, formada o ilegible, sigue en `Allow` sin leer más.
   - El handler de `cabecera` delega en ella con la correspondencia que ya existe: `Deny` bloquea con su motivo y lo demás no
     bloquea.
   - D-27 (Proposal V3 de I-63, §10) decía «los demás kinds → `Allow`, sin leer nada»: se extiende solo para una cabecera que se
     lee como estructural.

## Alternativas consideradas

- **Declarar las piezas en el catálogo neutral AISC.** El Owner eligió piezas con bloque del catálogo legado: son piezas medidas y
  AISC hoy no trae el ángulo. AISC queda diferido.
- **Añadir las filas sin columna.** Aparecerían en los selectores de todos los sistemas; la decisión D-02 del Coordinador lo impide.
- **Un `rol` nuevo para la estructural.** El `rol` de estas filas sí es POSTE o CELOSIA.
- **Clasificar por prefijo del nombre o filtrar en cada sistema.** D-02 pide una autoridad explícita y común, sin filtros dispersos
  y sin tocar el editor clásico.
- **Poner la placa M en `base-plates.csv`.** Ese archivo alimenta los selectores de placa base (D-01).
- **Marcar la estructural con una versión de esquema nueva en la cabecera.** Fue el diseño de las Proposals V1 a V3. No falla
  cerrado: el envoltorio no valida la versión de `Header` (hallazgo AR-01 del Architect).
- **Elegir la regla por construcción dentro de los constructores que comparten los sistemas.** También de V1 a V3. Un sistema que
  recibiera una estructural la dibujaría en vez de rechazarla (AR-03). Con el rechazo por defecto, una entrada olvidada falla
  cerrado.
- **Componer el bloqueo de salida en el handler de `cabecera`.** Rompe la autoridad única de D-27 (AR-19).

## Consecuencias

- Positivas:
  - la formada no cambia: mismas listas, mismos selectores y mismos bytes en disco;
  - la categoría nueva entra sin modificar el editor clásico y sin filtros por sistema: los sistemas ofrecen y dibujan lo mismo
    que hoy, y sus lecturas solo ganan el rechazo de una estructural;
  - una compilación anterior falla cerrado ante una estructural;
  - la puerta de salida del BOM y de la población sigue en un solo sitio.
- Negativas / costos aceptados:
  - `secciones.csv` y `base-plates.csv` cambian su fila de encabezado (la columna `construccion` en los dos y la del sobrante de
    extremo en `secciones.csv`) y son archivos calientes de solo anexión: es un cambio coordinado, y quien integre segundo entre
    I-69 e I-72 resuelve el conflicto;
  - el catálogo legado crece, cuando la decisión 4 de ADR-0020 preveía retirarlo o reducirlo: lo que entra ahora es lo que una
    migración futura tendrá que mover;
  - una cabecera estructural guardada no se puede dibujar, editar ni duplicar en una compilación anterior. «Diseño» es aquí lo que
    se guarda de esa cabecera (lo que la Proposal llama «proyecto»), no el archivo DWG;
  - una estructural que no resuelve bloquea `RACKBOMTOTAL` del dibujo, por la política vigente de I-42;
  - la biblioteca de diseños y las plantillas de usuario no admiten estructurales.
- A vigilar (invariantes de la Proposal V6 §8):
  - ninguna fila `ESTRUCTURAL` llega a las listas legadas (INV-02, INV-03);
  - la ranura y los campos nuevos nunca se escriben nulos (INV-12, INV-22);
  - ninguna lectura acepta una estructural fuera de la entrada de cabecera suelta (INV-12, INV-15);
  - la puerta de salida no se compone fuera de `RackOutputVerdict` (INV-27).
- Al aceptarse, ADR-0020 y ADR-0049 reciben una nota posterior fechada con el enlace a este ADR. La entrada «Computed Parameters &
  Project Summary» de [FOUNDATIONS](../FOUNDATIONS.md) se actualiza en el cierre de I-72.
- La aceptación no amplía el alcance de I-72 (Proposal V6 §7): no autoriza la cabecera estructural dentro de un rack, el poste de
  4 in, el catálogo AISC, la tornillería, el análisis estructural ni cambios al editor clásico.

## Referencias

- [Proposal V6](../initiatives/I-72-proposal-v6.md), congelada: §2 (autoridades A-1, A-2, A-3 y A-7), §4 (persistencia y
  compatibilidad), §6 (semántica de fallo), §10 (archivos calientes y este ADR) y §12 (decisiones de I-63 que se extienden).
- [Discovery de I-72](../initiatives/I-72-discovery.md): §10 (M-08), §11 (EXP-01, clase A resuelta por decisión), §13 (D-01, D-02
  y D-08) y §15 (persistencia real y entradas de los sistemas).
- [Decisiones de I-72](../automation/decisions/I-72.md): §3.1 (el Owner elige piezas con bloque del catálogo legado), §4 (orden del
  Coordinador con D-01…D-08), §8 (rondas del Architect y Freeze) y §9 (apertura de G1 y revisión de este ADR).
- [ADR-0020](0020-catalogo-neutral-de-secciones-estructurales.md), decisión 4, que este ADR delimita, y
  [ADR-0008](0008-secciones-unificadas-por-rol.md), que describe el reparto por `rol`.
- [ADR-0049](0049-parametros-calculados-namespace-rack-y-resumen-de-proyecto.md), decisiones 4 y 5, que este ADR extiende, y la
  [Proposal V3 de I-63](../initiatives/I-63-proposal-v3.md) §10, con el texto de D-26 y D-27.
- [ADR-0007](0007-catalogos-csv-excel-first.md): el medio CSV no cambia.
- [ADR-0052](0052-editor-clasico-legacy-ventana-rackcad-soportada.md): la estructural solo se edita en la ventana RackCad.

## Notas posteriores

- **2026-12-03 — Extendido por [ADR-0054](0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md)** (I-72, enmiendas
  A-7 y A-8), que el Owner aceptó ese mismo día. ADR-0053 permanece `aceptado` y no es reemplazado. ADR-0054 extiende las
  decisiones 2, 4 y 6 para los racks de Selectivo, Dinámico y Push Back: un rack de cabeceras estructurales se escribe en la línea
  de esquema `3.0`, el separador estructural tiene lista propia en el catálogo y la puerta de salida única cubre también a los
  sistemas. Un rack usa un solo tipo de cabecera. Lo que este registro dice de la cabecera suelta no cambia.
