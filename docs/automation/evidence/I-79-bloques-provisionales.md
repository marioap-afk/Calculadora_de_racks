# I-79 — bloques provisionales de la torre de picking

> **Ya no hacen falta (Lote 7, 2026-12-18).** La torre se dibuja con los bloques que RackCad ya tiene y no crea ninguno provisional
> ([ADR-0076](../../adr/0076-la-torre-de-picking-por-frente.md)). Este documento queda como registro del Lote 3; no hay que dibujar esta lista.

Bloques que RackCad inserta en la torre de picking y que todavía nadie ha dibujado. Cada uno tiene un nombre al estilo del catálogo
(`pieza_VISTA`) **con su medida dentro**, y una geometría provisional, dibujada por código, que solo se usa **cuando ni el dibujo ni la
biblioteca de bloques tienen un bloque con ese nombre** ([decisiones](../decisions/I-79.md) D-18).

## Cómo los toma RackCad

Al insertar una torre, para cada pieza:

1. Si el dibujo ya tiene un bloque con ese nombre, usa ese, tal como está.
2. Si no, lo busca en la biblioteca de bloques (`blocks-library.dwg`, junto a los catálogos) y lo copia al dibujo.
3. Si tampoco está ahí, lo crea con la geometría provisional de la tabla.

**RackCad nunca redefine un bloque que ya existe.** Lo que tú hayas dibujado no se pisa.

## Cómo reemplazarlos sin tocar código

- **Para los dibujos nuevos:** dibuja el bloque con el mismo nombre en `blocks-library.dwg` (o en la plantilla con la que empiezas los
  dibujos). Las torres que insertes después toman el tuyo.
- **En un dibujo que ya tiene torres:** redefine el bloque con el mismo nombre en ese dibujo, por ejemplo insertando tu DWG con ese nombre y
  aceptando redefinirlo. Las torres que ya estaban se actualizan solas, porque cada pieza apunta al bloque por su nombre.

Respeta el punto base y los ejes, iguales en todos: el **punto base es la esquina inferior izquierda** de la pieza vista en la lateral. La
**X corre a lo largo del fondo de la torre**, de la cara izquierda hacia la derecha. La **+Y apunta hacia arriba**. Las medidas van en pulgadas.

**Dibuja cada pieza como va en el bloque izquierdo**, con su cara de afuera hacia la izquierda. Las piezas del **bloque derecho** (sus cabeceras,
sus separadores y su poste de orilla) usan el mismo bloque **en espejo**: RackCad lo inserta en la esquina inferior derecha de la pieza con
escala X = −1, para que quede con su cara de afuera hacia la derecha ([decisiones](../decisions/I-79.md) D-23). La viga, las cabeceras sobre
viga y sus separadores no van en espejo.

Las piezas van en la capa 0 y con color «por bloque» dentro del bloque de la lateral. Dibuja las tuyas igual, para que tomen la capa y el
color de la torre.

## La lista

`{F}` es el fondo de la pieza y `{A}` su altura, en pulgadas, redondeadas a centésimas y escritas como en las medidas de la página (`41.5`,
no `41,5`; `41.67`, no `41.6666`). Una medida distinta, hasta la centésima, es otro bloque, para que una pieza de otra medida nunca tome un
dibujo que no le corresponde. Una pieza de menos de una centésima no se dibuja.

| Bloque | Qué es | Geometría provisional | Medida del ejemplo de la página | Dónde se usa |
|---|---|---|---|---|
| `TORRE_CABECERA_PARA_PICKEO_{F}_X_{A}_LATERAL` | Cabecera de los bloques de picking, vista de lado | Dos postes de 3" (o la cuarta parte del fondo, si es menor), horizontales a 8" del piso y a 8" de arriba (o a la cuarta parte de la altura, si es menor), y diagonales alternadas | `TORRE_CABECERA_PARA_PICKEO_50_X_305_LATERAL` | Lateral de la torre: en cada bloque, desde la cara exterior, cuantas quepan con su separador. Fondo = «Fondo de cabecera». Altura = la de los postes |
| `TORRE_CABECERA_SOBRE_VIGA_{F}_X_{A}_LATERAL` | Cabecera que se apoya en la viga del túnel, vista de lado | Igual que la cabecera para pickeo | `TORRE_CABECERA_SOBRE_VIGA_42_X_204_LATERAL` | Lateral: sobre la viga del túnel, si hay niveles arriba de la viga. Fondo = «Fondo de cabecera sobre viga». Altura = de la parte de arriba de la viga a la de los postes |
| `TORRE_POSTE_DE_ORILLA_DE_TUNEL_{F}_X_{A}_LATERAL` | Poste en la orilla del túnel, del lado de cada bloque | Su contorno y una línea al centro | `TORRE_POSTE_DE_ORILLA_DE_TUNEL_4_X_305_LATERAL` | Lateral: uno en cada orilla del túnel. Fondo de 4", o menos si el bloque es más angosto. Si un lado no tiene bloque, su poste queda dentro del túnel, en la cara de la torre, y mide 4" o el ancho del túnel si es menor. El del lado derecho va en espejo |
| `TORRE_VIGA_DE_TUNEL_{P}_X_{L}_LATERAL` | Viga que cruza el túnel, vista de lado | Su contorno y las líneas de sus dos patines | `TORRE_VIGA_DE_TUNEL_14_X_292_LATERAL` | Lateral: sobre el claro libre del túnel, de poste a poste. `{P}` = peralte de la viga. `{L}` = ancho del túnel, menos el poste del lado que no tiene bloque. **El punto base es su esquina inferior izquierda; X a lo largo de la viga, +Y hacia arriba** |
| `TORRE_SEPARADOR_DE_CABECERA_{L}_LATERAL` | Separador que une dos cabeceras, a la altura de un nivel | Un rectángulo de `{L}` × 2" | `TORRE_SEPARADOR_DE_CABECERA_46_LATERAL` (en los bloques) y `TORRE_SEPARADOR_DE_CABECERA_41.5_LATERAL` (sobre el túnel) | Lateral: uno en cada hueco entre cabeceras (y entre cabecera y poste), justo debajo de cada nivel que lo cruza; su parte de arriba queda a la altura del nivel. Un nivel sin lugar abajo (a menos de 2" del piso, o de la parte de arriba de la viga sobre el túnel) se apoya ahí y no lleva separador. Los del bloque derecho van en espejo |

La vista «Piezas de la estructura» cuenta estas mismas piezas: cuántas van en una línea de cabeceras, cuántas líneas tiene la torre (una más
que frentes) y el total.

Desde el Lote 4 la torre es un rack guardado, y su BOM lleva estos mismos nombres en la columna de perfil (D-28): cada medida es una fila.
Los nombres **no** entran al catálogo de bloques (`blocks.csv`), porque llevan la medida y no hay una lista fija (D-36). RackCad ya los busca
por nombre en el dibujo y en la biblioteca. La viga del túnel como perfil del catálogo llega con la cotización, en el Lote 10 (D-30).
