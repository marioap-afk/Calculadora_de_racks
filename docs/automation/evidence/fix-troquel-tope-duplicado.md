# fix/troquel-tope-duplicado · H05

**Base:** `8a95e885c`. **Estado:** Candidato `2fdf29048` validado; cierre documental hecho. El merge a `main` pide su propia autorización.

**Unidad:** `fix-troquel-tope-duplicado`, un `fix/` puntual (WORKFLOW §2, caso b), sin iniciativa ni commit de reclamo. **Claim-Id:** no tiene.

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

## Candidato: `2fdf29048087eddbe1b74b9c213da1791667d41d`

Todo del 2026-12-30, sobre ese SHA exacto. Lo local, con el árbol limpio antes y después y SDK 8.0.423.

| Evidencia | Resultado |
|---|---|
| Rojo: `ShippedCatalogIntegrityTests` con el catálogo de la base | 6 = 4 pasan, **2 fallan**, las previstas: `DUPLICATE_ID` y dos definiciones donde se exige una |
| Verde: la misma clase con el catálogo del Candidato | 6 = 6/0/0 |
| Focales: `~Catalog`; `~FlowBed`, `~Cama`; `~PushBack`; `~Tope`, `~SelectiveLateral`, `~SelectiveFrontal` | 344/0/0; 121/0/0; 2497/0/7; 588/0/0 |
| **Core completa en local, sin filtro** | 24 697 = 24 294/0/403 |
| **UI completa en local, sin filtro,** en escritorio aislado | 4 923 = 4 875/0/48 |
| **Builds Debug** de UI y de Plugin | 0 errores y 0 advertencias; las DLL llevan el SHA |
| **CI de push** `52776905424`, rama `fix/troquel-tope-duplicado` | Seis trabajos en `success`. Core 24 662 = 24 259/0/403; ventanas 255 = 254/0/1 y 4 217 = 4 184/0/33 |
| **Cobertura** `52790517680` (`workflow_dispatch`) | `success`; `measured-sha.txt` es el Candidato. 98 293 de 105 548 líneas (93.12 %) y 52 217 de 64 077 ramas (81.49 %), solo Core |
| **Revisión independiente** | Conforme y sin defectos, solo leyendo |

Los conteos van como pasan/fallan/omitidas. Las suites locales incluyen las `Legacy`, que la CI y los focales excluyen.

- **Mismas camas:** la dinámica de 120 in (56 piezas) y la Push Back de 120 in (59 piezas) salen idénticas con los dos catálogos en rol, pieza,
  inserción y ancla. Medido con DLL ya hechas, que no cambian ni el validador ni las camas.
- **Validador:** de 1 error y 2 advertencias a 0 errores y 2 advertencias.
- **Plugin con AutoCAD abierto:** había un AutoCAD ajeno sin ninguna DLL de RackCad cargada. Se compiló contra las DLL instaladas, en la carpeta de la rama.
- **Owner Validation en AutoCAD:** no aplica. No cambia `src/` ni ninguna colocación.

## Lo que no lleva un arreglo puntual

Discovery, Freeze, revisión del Architect, READY-01 a READY-09, fila en ROADMAP y tag de integración, como los `fix/` puntuales anteriores.

## Después

Los commits posteriores al Candidato solo tocan `docs/`, y cada uno se acredita con su propia CI de push
([ADR-0083](../../adr/0083-el-cierre-documental-se-acredita-con-su-ci.md)). La CI posterior al merge se lee en la corrida de `push` de `main`.
