# Plantillas de cabecera que crecían sin celosía: claro corto y plantilla muy baja

Rama `fix/plantilla-cabecera-claro-corto`, apilada sobre `feature/i74-l20-cantilever-y-piezas` (`f16a16e5`) porque toca el mismo archivo. Arregla lo que
[I-74-L20](../decisions/I-74-L20.md) §6 dejó pendiente (claro corto) y, por orden del Owner («Sí, arréglalo»), las plantillas tan bajas que no tienen ningún
panel con celosía. Los dos fallos están en `main` desde I-76. **Sin integrar en `main`; falta la Owner Validation.** El smoke de la
sesión en AutoCAD salió bien (§5).

## 1. Resumen para el Owner

**Qué pasaba.** Dos clases de plantilla de dibujo de cabecera, puestas en un poste más alto, crecían con paneles enteros **sin diagonales**. Faltaban en el dibujo
y también en el BOM:

- **Con claro corto:** les acortaste los paneles con celosía, y los paneles de arriba sin celosía miden juntos lo mismo que uno de ellos o más.
- **Muy bajas:** unas 50 in o menos. No cabe ningún panel entero, así que no tienen ninguna diagonal.

| Ejemplo | | Horizontales (in) | Paneles con celosía |
|---|---|---|---|
| Estándar de 136 in con sus dos paneles a 40 (queda en 128), en un poste de 288 | Antes | 4, 44, 84, 104, 144, 184, 224, 264, 284 | Los 2 de abajo, de 8 |
| | Ahora | 4, 44, 84, 124, 164, 204, 244, 284 | Los 7 |
| Estándar de 48 in, en un poste de 240 | Antes | 4, 48, 92, 136, 180, 224, 236 | Ninguno, de 6 |
| | Ahora | Las mismas | Los 5 enteros; el remate de 12 in no lleva |

Solo pasa si en «Alto de los postes» la plantilla tiene «El que calcula cada poste» (es lo que trae una plantilla nueva) y en el poste cabe al menos un panel entero
más. Las plantillas de alto fijo, y las demás, dan lo mismo que antes.

**Qué celosía lleva ahora una plantilla muy baja:** la de la estándar de la que salió, es decir, diagonal sencilla, o X en «Alta (4 paneles, X)». Con una estándar hecha por
ti, diagonal sencilla: las tuyas viven en tu computadora, y el dibujo tiene que salir igual en todas.

**Qué verás en un dibujo que ya usa una de esas plantillas:**

1. **Al abrir el dibujo, nada cambia.** Los racks siguen dibujados como estaban, sin las diagonales que faltan.
2. **Al abrir el rack en la ventana de RackCad,** la vista previa ya sale con sus diagonales, pero «Actualizar» está apagado («Sin cambios que escribir»), porque
   tú no has cambiado nada. La página «Plantillas de dibujo» también dice «Al día»: compara la plantilla, no el resultado.
3. **El BOM ya cuenta las diagonales nuevas,** aunque el dibujo todavía no las tenga. Hasta que actualices el rack, el BOM y el dibujo no coinciden: tiene
   razón el BOM.
4. **Con cualquier cambio que escribas en ese rack,** el rack se vuelve a dibujar ya corregido. Con claro corto también se mueven las horizontales de arriba.

**Cómo corregir de una vez todos los racks de una plantilla:** «Plantillas de dibujo» › la plantilla › «Modificar cabecera…», escribe una nota en una
horizontal («Notas»), pulsa «Aplicar al borrador» y vuelve. El botón de la plantilla pasa a «Actualizar N racks…», y con él se redibujan todos. La nota no cambia
el dibujo ni el BOM.

Los puntos 1 y 3, y la corrección de todos los racks a la vez, ya se vieron en AutoCAD (§5).

**Si ya cotizaste o fabricaste** con una de esas plantillas, compara el BOM de antes con el de ahora: antes faltaban diagonales, y con claro corto
podía sobrar una horizontal.

## 2. La regla

### Claro corto

`CabeceraHeightFit.At` conserva la celosía de abajo y solo rehace la parte de arriba. Para saber cuántos paneles de arriba son **cierres** (los que rellenan y no llevan
celosía), sumaba los últimos y paraba al llegar a un claro entero. Con los paneles a 40 in, los dos cierres de 20 suman 40: los tomaba por un panel entero, y
los que añadía salían como ellos.

La regla del Lote 20 (`ClosingPanelsOfVariable`) **no sirve tal cual** para las plantillas. Con claros de 16 in toma por cierre un panel que sí lleva celosía, y
cambia plantillas que hoy salen bien. `At` lleva la suya (`GrowsFromAClosing`), que solo actúa si se cumple todo esto:

- el panel que se deja fuera no tiene celosía y no es más alto que un cierre de los que hace la regla;
- no es un panel entero al que el usuario le quitó la celosía: se reconoce porque mide lo mismo que el de abajo y la regla no daría ese cierre;
- debajo queda un panel con celosía, y en el alto nuevo cabe al menos un panel entero más.

Si no, el resultado es el de siempre.

### Plantilla muy baja

Si toda la celosía de la plantilla mide menos que un claro entero, no hay ningún panel entero que copiar, y los que se añadían copiaban un cierre. Ahora siguen
copiando de él el perfil, la cara y la dirección, y toman el tipo de celosía de la plantilla estándar que dice `StandardBaselineId`, de las que trae RackCad. Si a ese
primer panel se le puso celosía a mano, manda la suya, como antes.

El alto de una variable (`OfVariable`) no cambia en ninguno de los dos casos.

## 3. Antes y después

### Claro corto

Comparación de las dos versiones de la clase, fuera del repositorio: 48 124 plantillas (formadas y estructurales; 11 a 12 altos iniciales, claros generales de
36, 44 y 52 in, 12 claros cortos en cinco repartos y 13 cambios a mano), cada una en unos 25 altos.

| Medida | Antes | Ahora |
|---|---|---|
| Ajustes comparados | 1 199 675 | 1 199 675 |
| Ajustes que se rehúsan | los mismos | los mismos |
| Con un panel entero o más sin celosía encima del último con celosía | 92 839 | 2 920 |
| Ajustes que cambian | | 91 898 |
| · de ellos, el fallo corregido | | 89 919 |
| · de ellos, otros | | 1 979 |

**Los 1 979 que cambian sin ser claramente el fallo** (el 0,16 %) son plantillas con el claro corto y, casi siempre, algo más hecho a mano:

- 1 797: al último panel entero se le quitó la celosía a mano, y mide justo lo que mediría un cierre. No se puede saber si es una cosa o la otra; ahora la
  plantilla crece con celosía.
- 182: un cierre con celosía puesta a mano, o una estructural donde el panel entero cabe por muy poco. Salen con un panel entero con celosía donde antes había
  uno algo más corto sin ella.

**Los 2 920 que siguen con un panel sin celosía** también tienen algo a mano: una horizontal movida hasta que el cierre mide lo mismo que el panel,
celosía puesta en el cierre de arriba, o el primer panel sin celosía. Dan lo mismo que antes.

Se probó una condición más para los 1 797. Evitaba unos 200, pero dejaba 220 casos del fallo sin corregir, así que no se puso.

### Plantilla muy baja

Otra comparación, ya con el arreglo del claro corto puesto: 16 540 plantillas de 18 a 300 in (las cuatro estándar, claros generales de 36, 44, 52 y 60 in, y 34 cambios a
mano), cada una en 95 altos de 20 a 396 in.

| Medida | Antes | Ahora |
|---|---|---|
| Ajustes comparados | 1 571 300 | 1 571 300 |
| Plantilla baja con un panel entero sin celosía | 405 105 | 0 |
| Ajustes que cambian | | 405 105: los mismos |
| Cambios en plantillas que no son bajas | | 0 |
| Cambios en algo que no sea la celosía de un panel entero añadido | | 0 |

Un caso que ahora cambia y quizá alguien quería: una plantilla que mide en total menos que un panel entero, con su único panel acortado **y** sin celosía a mano, también
crece con diagonales. Para una cabecera sin celosía, la plantilla tiene que medir al menos un panel entero (52 in la formada).

## 4. Pruebas

- `CabeceraHeightFitTests`: el ejemplo de arriba y el estructural de 144 in con paneles a 36; nueve combinaciones de tipo, alto y claro en todos los altos hasta
  396 in; los altos donde no cabe otro panel, que no cambian; y lo hecho a mano, que se respeta.
- `CabeceraHeightFitTests`, plantilla muy baja: cada estándar de 24 a 50 in, llevada a cualquier alto de 20 a 340, es idéntica a la estándar de ese alto; también la
  estructural. Lo hecho a mano se conserva.
- `SelectiveCabeceraTemplatesTests`: la lateral y el BOM del Selectivo dan las mismas diagonales, con las dos clases de plantilla.
- `DynamicCabeceraTemplateTests`: lo mismo en las cabeceras del Dinámico; Push Back usa el mismo camino.
- `DrawingTemplatesRulesTests`: un rack guardado con la plantilla está «Al día», y lo que se escribe después sale corregido.

Sin el arreglo del claro corto fallan 14 de estas pruebas, y sin el de las plantillas bajas, 8. Con los dos, pasan todas.

## 5. En AutoCAD

**Guía de la Owner Validation:** [fix-plantilla-cabecera-claro-corto-ov-guide.md](fix-plantilla-cabecera-claro-corto-ov-guide.md), tres casos. Usa el DLL Debug de
`72e64aca` (SHA-256 `e230fbcb9fccae25be5ba538f0c7ceae645b77736f541b48d891a870b45b6996`) y un dibujo local hecho con el DLL del Lote 20, que tiene el fallo.

**Smoke de la sesión I-74, 2026-12-17, con ese DLL: los tres casos bien.** No es la Owner Validation. Piezas por cabecera, en el dibujo y en el BOM:

| Rack | Alto | Plantilla | Antes: horizontales / diagonales | Ahora |
|---|---|---|---|---|
| Selectivo | 240 | Estándar de 132 in con sus dos paneles a 36 | 9 / 2 | 8 / 6 |
| Dinámico | 204 | La misma | 8 / 2 | 7 / 5 |
| Selectivo | 240 | Estándar de 48 in | 7 / 0 | 7 / 5 |
| Push Back | 192 | La misma | 6 / 0 | 6 / 4 |

Un dibujo de antes no cambia al abrirlo. La nota en una horizontal y «Actualizar 2 racks…» corrigen los racks de la plantilla; una `U` los regresa y `REDO` los vuelve a corregir.

**Para repetir el fallo con una plantilla nueva:** «Nueva cabecera…» con la estándar formada mide 132 in. Con sus dos paneles a 40 el fallo no aparece, porque los dos remates, de 18, suman 36 y no llegan
a 40. Con los paneles a 36 sí, y también con la estándar llevada antes a 136 in y los paneles a 40, que es el ejemplo del §1.

## 6. Lo que queda fuera

- La página «Plantillas de dibujo» no avisa de que un rack dibujado con una versión anterior de RackCad saldría hoy distinto.
