# fix/troquel-tope-duplicado · H05

**Base:** `8a95e885c`. **Estado:** corregido en local; compilación y suites pendientes de turno.

## Fallo

`connection-points.csv` definía `TROQUEL_TOPE` dos veces: una con rol `Poste` y otra con rol `FlowBed`. `FindConnectionPoint` lee
solo la primera, así que la segunda nunca se usaba, y el validador daba por no válido el catálogo distribuido (`DUPLICATE_ID`).
La prueba de integridad aceptaba ese error.

## Arreglo

- **Una sola definición,** la de `Poste`, que ya era la que leían todas las búsquedas. Su descripción nombra el poste y el riel.
- **`connection-layout.csv` no cambia:** cada pieza conserva su posición del punto.
- **El identificador no cambia:** los diseños guardados y las DLL anteriores lo siguen encontrando.
- La prueba de integridad exige ahora cero errores, y otra fija la definición única y las dos posiciones.

Se descartó dar otro identificador al riel: cambiaría también `connection-layout.csv` y una constante, y una DLL con un catálogo de otra
versión no encontraría el punto.

## Excepción que hay que aceptar

[WORKFLOW](../../WORKFLOW.md) §7 pide que los catálogos solo reciban filas nuevas al final. Este arreglo **quita una fila repetida y
cambia una descripción**. No reordena el resto ni cambia la codificación. Ninguna corrección de un identificador repetido cabe en esa regla.

## Comprobado sin compilar

Con DLL ya hechas de `3485da4b0`, que no cambia el validador, los catálogos ni las camas respecto a la base:

| | Antes | Después |
|---|---|---|
| Validador | 1 error, 2 avisos, no válido | 0 errores, 2 avisos, válido |
| Cama dinámica de 120 in | 56 piezas, `A777D97FF09F18B8` | Igual |
| Cama Push Back de 120 in | 59 piezas, `097B3C7984C1071A` | Igual |

La huella cubre rol, pieza, inserción y ancla de cada pieza.

## Pendiente

Compilar; prueba en rojo con el catálogo anterior y en verde con este; focales de catálogos, camas, Push Back y topes; suites completas,
CI y revisión independiente. AutoCAD no se ha abierto.
