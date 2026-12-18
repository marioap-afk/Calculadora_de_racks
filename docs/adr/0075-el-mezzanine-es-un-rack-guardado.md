# ADR-0075: El mezzanine es un rack guardado: su tipo, su envoltura y un BOM de un piso con sus piezas

- **Estado:** aceptado por delegación (decisión 14 de las «Quince decisiones»; orden nocturna del Owner del 2026-12-17, citada en las
  [decisiones de I-78 Lote 4](../automation/decisions/I-78-L04.md) §1). El Owner puede corregirlo.
- **Fecha:** 2026-12-18
- **Decisores:** Owner (pidió el módulo de mezzanine completo); sesión de I-78 (redactó)
- **Iniciativa relacionada:** I-78 (Mezzanines), Lote 4, rama `feature/i78-l04-mezzanine-sistema` (sobre el Lote 3)
- **Reemplaza en parte a:** [ADR-0074](0074-el-mezzanine-guarda-su-diseno-en-su-bloque.md) §1 y §2 (dónde y cómo guarda el bloque su diseño).
  Lo demás del ADR-0074 sigue en pie.

## Contexto

En el Lote 3 el bloque del mezzanine guarda su diseño con una clave propia (`RACKCAD_MEZZANINE`), para reabrirlo y redibujarlo desde la
página, sin ser un rack. Así no sale en la lista de racks de la ventana, ni en el BOM, ni se copia con RACKDUPLICAR. El ADR-0074 dejó el
paso a sistema para «un lote propio, con su ADR», cuando el mezzanine tuviera BOM.

La torre de picking (I-79 Lote 4, [ADR-0073](0073-la-torre-de-picking-como-rack-guardado.md)) acaba de hacer ese mismo paso. Este lote toma
su patrón y su rama (merge de sus commits publicados), para que las dos no repitan código ni se pisen en los registros compartidos.

## Decisión

1. **Un tipo nuevo, al final:** `RackSystemKind.Mezzanine = 8`, después de `PickTower = 7`. Los números anteriores no cambian. Quedan
   **congelados**:
   - el nombre del miembro (el archivo de diseño lo escribe por nombre);
   - la clase de la envoltura, `"mezzanine"`;
   - la palabra de su vista, `"mezzanine-planta"`, con la sección `-1`.
2. **Una sola fuente de verdad: la envoltura de los racks.** La definición del bloque del mezzanine lleva una `RackEmbedDocument` (la clave de
   los racks, `RACKCAD_SELECTIVE`, ADR-0009) con:
   - el `Id`: el mismo GUID que el Lote 3 daba al diseño, nuevo en cada inserción y conservado al actualizar;
   - el `Name`: el nombre del rack;
   - el diseño: el contenedor de proyecto de siempre (`RackProjectDocument`) con un lugar nuevo, `Mezzanine`, que se escribe **solo** para
     un mezzanine (`WhenWritingNull`: los archivos de los demás tipos conservan sus bytes). Su documento, `MezzanineDocument` 1.0, tiene un
     campo por cada dato del piso, con los mismos nombres; las opciones van por nombre. Un campo que falta, una opción que esta versión no
     nombra o una versión mayor posterior **no se leen** y se dice, nunca se toma un piso de ceros. Los campos que no conoce se conservan; los
     que una versión posterior guarde **dentro de un acceso** se conservan mientras la página deje los mismos accesos (cuántos y de qué tipo,
     en su orden). Si los cambió, «Actualizar» se niega y lo dice, en vez de adivinar a qué acceso van o perderlos.
3. **El Lote 3 se sigue leyendo, y su clave se retira.**
   - La clave propia `RACKCAD_MEZZANINE` ya no se escribe.
   - Se lee solo si el bloque no tiene envoltura (un bloque del Lote 3).
   - «Actualizar en el dibujo» sobre un bloque del Lote 3 lo vuelve un rack (escribe su envoltura) y borra la clave vieja, en la misma
     transacción.
   - Si el bloque tiene una envoltura, ella manda. Una envoltura de otro tipo dice «no es un mezzanine». Una que dice mezzanine pero no se
     puede leer (versión posterior, identidad que no es un GUID, diseño dañado) dice «no se puede leer» y no cae a la clave vieja.
4. **El nombre.**
   - Al insertar: el de la página, o el automático «Mezzanine N» (I-60) si va en blanco, con el nombre del ejemplo tal cual
     («MEZZANINE 1», en mayúsculas) o con el de un rack que ya está en el dibujo (por ejemplo, la página trajo «Mezzanine 2» e inserta
     otro: es otro rack, con otro nombre).
   - Al actualizar un rack: el de la página, o el que ya tenía. Nunca le da otro automático.
   - El título dibujado en la planta es ese nombre, así que RACKDUPLICAR lo cambia en la copia (como el rótulo de los racks).
5. **Actualizar conserva lo que el bloque ya tenía:** las propiedades personalizadas, los campos de la envoltura que esta versión no conoce y
   lo que el contenedor de proyecto traía (por ejemplo, las partidas del BOM). Es lo que hace `RackEmbedComposer.Compose` con la envoltura de
   origen.
6. **El BOM: un mezzanine con las piezas de su planta.** Un componente por mezzanine, categoría «Mezzanine», cantidad 1, que dice su
   tamaño, su altura, su piso y su apoyo, con las piezas que la página ya lista:
   - el piso (paneles);
   - con estructura propia: columnas, placas base, anclas, vigas principales y secundarias;
   - el barandal (postes, pasamanos, intermedio, rodapié);
   - las escaleras (zancas, huellas, pasamanos y descansos), las puertas de tarima y las escalas marinas.

   Sin pesos, sin precios y sin perfiles dimensionados (las cargas las difirió el Owner). Dos mezzanines distintos son dos partidas, también
   en el total del dibujo: el panel lleva como pieza su tipo de piso y su tamaño (`MEZZANINE_PANEL_<PISO>_<L>X<A>`), porque el total junta
   las partidas con las mismas piezas sin leer sus descripciones (I-68).
7. **Lo que todavía no hace, con un aviso claro:**
   - RACKEDITAR dice dónde se cambia: la página «Mezzanine», con «Traer del dibujo…» y «Actualizar en el dibujo».
   - El almacén y RACKLAYOUT no lo acomodan: es un piso sobre los racks, no un rack con su planta.
   - RACKPROYECTAR lo rechaza con el aviso general de la proyección (como a la torre, D-34 de I-79).
   - La biblioteca de diseños no lo guarda.
   - La pestaña «Propiedades» nombra su vista «Planta del mezzanine».

## Alternativas consideradas

- **Seguir con la clave propia y agregar una envoltura aparte.** Dos copias del diseño en un bloque pueden quedar distintas. Se descartó por
  tener una sola fuente de verdad.
- **Volver a dibujar los bloques del Lote 3 al abrir el dibujo.** Cambiaría dibujos sin que el usuario lo pida. Se convierten solo al
  actualizarlos.
- **Un BOM por pieza suelta (sin componente).** El BOM de RackCad agrupa por rack; un componente con sus piezas es lo que hacen la torre y
  los demás sistemas.
- **Reabrir con RACKEDITAR.** Toca el flujo de los racks. La página ya tiene su puerta (ADR-0074 §6).

## Consecuencias

- **Positivas:**
  - el mezzanine sale en la lista de racks, en el BOM y en RACKBOMTOTAL, y se copia con RACKDUPLICAR;
  - un solo lugar guarda su diseño, con el formato de los demás racks;
  - los bloques del Lote 3 siguen sirviendo y se convierten al actualizarlos.
- **Negativas / costos aceptados:**
  - un RackCad anterior a este lote no conoce el tipo: un tipo sin manejador da un error visible y no se toca;
  - un RackCad del Lote 3 no reabre un mezzanine de este lote (busca su clave propia, que ya no existe);
  - el BOM cuenta piezas, no pesa ni cotiza;
  - los números del piso salen del mismo cálculo de la página: si la página cambia su cálculo, el BOM cambia con ella.

## Referencias

- [ADR-0009](0009-identidad-guid-embebida-en-dwg.md) (la identidad por GUID), [ADR-0028](0028-cantilever-persistencia-vistas-editor-y-dibujo.md) (Cantiléver),
  [ADR-0073](0073-la-torre-de-picking-como-rack-guardado.md) (la torre), [ADR-0074](0074-el-mezzanine-guarda-su-diseno-en-su-bloque.md).
- [Contrato de I-78 Lote 4](../initiatives/I-78-L04-mezzanine-sistema.md).
- [Decisiones de I-78 Lote 4](../automation/decisions/I-78-L04.md).
