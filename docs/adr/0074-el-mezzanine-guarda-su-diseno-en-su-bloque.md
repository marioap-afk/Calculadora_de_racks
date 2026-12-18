# ADR-0074: El mezzanine guarda su diseño en su bloque y se actualiza en su lugar, todavía sin ser un sistema de rack

- **Estado:** aceptado por delegación (decisión 14 de las «Quince decisiones»; orden del Owner del 2026-12-17, citada en las
  [decisiones de I-78 Lote 3](../automation/decisions/I-78-L03.md) §1). El Owner puede corregirlo.
- **Fecha:** 2026-12-18
- **Decisores:** Owner (pidió el módulo de mezzanine completo); sesión de I-78 (redactó)
- **Iniciativa relacionada:** I-78 (Mezzanines), Lote 3, rama `feature/i78-l03-mezzanine-guardado` (sobre el Lote 2)
- **Número:** el 0073 lo reservó I-79 para «la torre de picking como sistema guardado»; este toma el siguiente libre.

## Contexto

En el Lote 2 la página «Mezzanine» dibuja la planta como un bloque suelto que no se puede volver a abrir. Para cambiar un piso había que
describirlo otra vez e insertar otro bloque. Un sistema de RackCad (`RackSystemKind`) sí se reabre, pero entrar ahí toca unos 30 archivos
y sus censos: las vistas, la proyección, la biblioteca, los borradores y el BOM calculado. Eso es un lote por sí solo, y lo hace mejor
quien después le dé al mezzanine su BOM.

## Decisión

1. **El bloque guarda el diseño.** La definición del bloque del mezzanine (`RACKCAD_MEZZANINE_<nombre>`) lleva el diseño del piso como
   texto JSON, en un Xrecord de su diccionario de extensión, con la clave **`RACKCAD_MEZZANINE`**.
   - Va en la **definición** y no en la referencia: todas las copias del bloque son el mismo piso.
   - La clave es propia y no la de los racks (`RACKCAD_SELECTIVE`). Así ningún lector de racks lo toma por un rack, y nada de la lista de
     racks, del BOM ni de RACKEDITAR cambia.
   - Se escribe con la misma primitiva de los racks (`RackBlockData`, en trozos de 255), con la clave como parámetro.
2. **El formato es propio y versionado.** `MezzanineFloorCodec` escribe `{"Schema":"rackcad-mezzanine/v1","Floor":{…}}`.
   - Los nombres van en PascalCase y las opciones por nombre, nunca por número.
   - Un texto sin ese esquema, de otra versión o con una opción desconocida no se lee: se dice, no se adivina.
   - Un número que falta se lee como 0, y la página lo marca como error.
3. **«Traer del dibujo…»** (`RACKMEZZANINEABRIR`) pide elegir un bloque y solo lee: abre la lectura sin bloquear el dibujo ni escribir
   nada. Si el bloque guarda un mezzanine, su diseño pasa a la página. Si no, la página no cambia.
4. **«Actualizar en el dibujo»** (`RACKMEZZANINEACTUALIZAR`) redibuja en su lugar el bloque al que está ligada la página.
   - **Antes de importar o escribir nada**, comprueba que el bloque sigue en el dibujo y que guarda un mezzanine. Un bloque que no lo
     guarda nunca se toca.
   - Borra solo las entidades de esa definición y vuelve a dibujar la planta. Los bloques anidados (postes, puertas, columnas: los del
     usuario y los provisionales) nunca se abren.
   - Reasigna la posición de cada referencia (medida de I-64 F4) y marca sus gráficos, para que «U» y «REDO» refresquen la pantalla.
   - Todo va en una transacción, así que un «U» lo deshace.
5. **La página queda ligada a un bloque y a su dibujo.** Es el bloque que insertó, trajo o actualizó la última vez.
   - En otro dibujo, «Actualizar» se apaga y dice por qué.
   - «Volver al ejemplo» la desliga.
   - El nombre del bloque no cambia al actualizar, aunque cambie el nombre del piso.
6. **Las tres acciones usan una sola puerta**, con las reglas de las demás puertas de la ventana: una petición a la vez, numerada,
   «Dejar de esperar» y la respuesta solo para su número. Cada orden solo toma una petición de su propia acción: una orden escrita a mano
   nunca se come la de otra.

## Alternativas consideradas

- **Hacerlo ya un `RackSystemKind`.** Es el destino, cuando el mezzanine entre al BOM calculado. Hoy duplicaría el riesgo en archivos
  calientes (vistas, proyección, biblioteca) sin dar nada más que «reabrir». Queda para un lote propio, con su ADR.
- **Guardar en la referencia, como los racks.** Las copias de un mismo bloque podrían quedar con diseños distintos y una sola geometría.
- **Guardar con la clave de los racks.** Los lectores de racks lo tomarían por un rack roto.
- **RACKEDITAR para el mezzanine.** Toca el flujo de los racks. La página ya tiene su puerta.

## Consecuencias

- **Positivas:**
  - un mezzanine se cambia y se redibuja sin perder su lugar, sus copias ni los bloques del usuario;
  - el formato se puede migrar cuando el mezzanine sea un sistema.
- **Negativas / costos aceptados:**
  - un RackCad anterior a este lote ve el bloque como un bloque cualquiera, y su diseño se queda guardado sin uso;
  - si el usuario explota el bloque o lo copia con otro nombre, la copia ya no guarda el diseño;
  - el mezzanine todavía no entra al BOM de RackCad.

## Referencias

- [ADR-0072](0072-piezas-de-acceso-compartidas.md) (las piezas compartidas).
- [Contrato de I-78 Lote 3](../initiatives/I-78-L03-mezzanine-guardado.md).
- [Decisiones de I-78 Lote 3](../automation/decisions/I-78-L03.md).
