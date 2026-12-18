# I-78 — bloques provisionales

Bloques que RackCad inserta y que todavía nadie ha dibujado. Cada uno tiene el nombre que le daría el catálogo (`pieza_VISTA`) y una
geometría provisional, dibujada por código, que solo se usa **cuando ni el dibujo ni la biblioteca de bloques tienen un bloque con ese
nombre**.

**Cómo reemplazarlos sin tocar código:** dibuja el bloque con el mismo nombre en la biblioteca de bloques de RackCad (el DWG de la
biblioteca, como los demás bloques del catálogo); los dibujos nuevos lo toman de ahí. En un dibujo donde ya se insertó la geometría
provisional, el bloque ya existe con ese nombre: redefínelo ahí (o bórralo y purga antes de insertar), y las inserciones que ya estaban
se actualizan solas porque apuntan al bloque por su nombre. Respeta el punto base y los ejes que dice la tabla: la X corre a lo largo de
la orilla y la +Y apunta hacia dentro del piso.

| Bloque | Qué es | Medidas provisionales | Punto base y ejes | Dónde se usa |
|---|---|---|---|---|
| `BARANDAL_POSTE_PLANTA` | Poste de barandal, en planta | Cuadrado de 2" x 2" | Al centro del poste | Cada poste del barandal de la página «Mezzanine» (y de la torre, cuando use estas piezas) |
| `PUERTA_TARIMA_PLANTA` | Puerta de tarima de doble barrera, en planta | Claro de 60" a lo largo de la orilla; barrera de afuera en la orilla y la de adentro a 56" | Esquina de la barrera de afuera, al inicio del claro; X a lo largo de la orilla, +Y hacia dentro | Cada «Puerta de tarima» de la página; se estira en X al ancho del claro (60" = escala 1) |
| `ESCALA_MARINA_PLANTA` | Escala marina con jaula, en planta | 18" de ancho; largueros a 8" por fuera de la orilla; jaula de 28" | Al inicio del claro, en la orilla; X a lo largo de la orilla, −Y hacia fuera | Cada «Escala marina» de la página; se estira en X al ancho (18" = escala 1) |
| `MEZZANINE_COLUMNA_PLANTA` | Columna del mezzanine de estructura propia, en planta | Cuadrado de 6" x 6" con una diagonal | Al centro de la columna | Cada columna de un piso con «Estructura propia» |

La escalera no es un bloque: se dibuja con líneas (tramos, huellas, descansos y la flecha «SUBE») porque cambia con la altura del piso.

Cuando el mezzanine sea un sistema guardado (con BOM calculado), estos bloques tendrán su fila en `assets/catalogs/blocks.csv` con estos
mismos nombres.
