# fix/troquel-tope-duplicado · H05

**Base:** `8a95e885c`. **Estado:** corregido en local; excepción de catálogo aprobada; faltan las pruebas sobre la punta final.

## Fallo

`connection-points.csv` definía `TROQUEL_TOPE` dos veces: una con rol `Poste` y otra con rol `FlowBed`. `FindConnectionPoint` lee
solo la primera, así que la segunda nunca se usaba, y el validador daba por no válido el catálogo distribuido (`DUPLICATE_ID`).
La prueba de integridad aceptaba ese error.

## Arreglo

- **Se quita la fila repetida y nada más.** La de `Poste`, que ya era la que leían todas las búsquedas, queda literal.
- **`connection-layout.csv` no cambia:** cada pieza conserva su posición del punto.
- **El identificador no cambia:** los diseños guardados y las DLL anteriores lo siguen encontrando.
- La prueba de integridad exige ahora cero errores, y otra fija la definición única y las dos posiciones.
- **Sin efecto visible:** las listas de puntos ya descartaban el identificador repetido y mostraban la primera fila (`UiSupport.ToOptions`, `Points`).

Se descartó dar otro identificador al riel: cambiaría también `connection-layout.csv` y una constante, y una DLL con un catálogo de otra
versión no encontraría el punto.

## Excepción

Aprobada por el Owner y limitada a esa fila: [decisión](../decisions/fix-troquel-tope-duplicado.md).

Comprobación: `git diff --numstat 8a95e885c -- assets` da `0 1 assets/catalogs/connection-points.csv`, y el archivo coincide byte a byte
con el de la base sin su línea 9.

## Ronda anterior: `cc033cf50e5b7f80ce2f9120531524d71f627685`

Esa punta cambiaba además la descripción de la fila conservada. No era imprescindible y se retiró. Sus resultados se conservan como
historia y **no acreditan** la punta actual:

| Paso, 2026-12-30, árbol limpio | Pasan | Fallan | Omitidas |
|---|---|---|---|
| Compilación Debug de `tests/RackCad.Tests` | 0 errores | | |
| Rojo: `ShippedCatalogIntegrityTests` con el catálogo de `8a95e885c` | 4 | 2, las previstas | 0 |
| Verde: la misma clase con el catálogo de esa punta | 6 | 0 | 0 |
| `~Catalog` | 344 | 0 | 0 |
| `~FlowBed`, `~Cama` | 121 | 0 | 0 |
| `~PushBack` | 2497 | 0 | 7, retiradas por I-64 |
| `~Tope`, `~SelectiveLateral`, `~SelectiveFrontal` | 588 | 0 | 0 |

Los focales excluyen `Category=Legacy`.

## Punta actual, comprobado sin compilar

Con DLL ya hechas de `3485da4b0`, que no cambia el validador, los catálogos ni las camas respecto a la base:

| | Base | Con este catálogo |
|---|---|---|
| Validador | 1 error, 2 avisos, no válido | 0 errores, 2 avisos, válido |
| Cama dinámica de 120 in | 56 piezas, `A777D97FF09F18B8` | Igual |
| Cama Push Back de 120 in | 59 piezas, `097B3C7984C1071A` | Igual |

La huella cubre rol, pieza, inserción y ancla de cada pieza.

## Pendiente

Sobre la punta final: compilar, repetir rojo, verde y focales, revisión independiente, suites completas, builds Debug de UI y Plugin y CI.
No se ha abierto AutoCAD: el cambio no altera ninguna colocación.