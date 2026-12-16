# Plantilla de cabecera con claro corto: paneles enteros sin celosía

Rama `fix/plantilla-cabecera-claro-corto`, apilada sobre `feature/i74-l20-cantilever-y-piezas` (`db0d92e3`) porque toca el mismo archivo. Arregla lo que
[I-74-L20](../decisions/I-74-L20.md) §6 dejó pendiente. El fallo está en `main` desde I-76. **Sin integrar y sin recorrer en AutoCAD.**

## 1. Resumen para el Owner

**Qué pasaba.** Una plantilla de dibujo de cabecera con sus paneles más cortos que el claro general, puesta en un poste más alto, crecía con paneles
enteros **sin diagonales**. Faltaban en el dibujo y también en el BOM.

**Ejemplo.** Plantilla estándar con sus dos paneles a 40 in en lugar de 44 (128 in de alto), puesta en un poste de 288 in:

| | Horizontales (in) | Paneles con celosía |
|---|---|---|
| Antes | 4, 44, 84, 104, 144, 184, 224, 264, 284 | Los 2 de abajo, de 8 |
| Ahora | 4, 44, 84, 124, 164, 204, 244, 284 | Los 7 |

**A qué plantillas les pasa.** Las tres cosas a la vez:

- en «Alto de los postes» tienen «El que calcula cada poste» (es lo que trae una plantilla nueva);
- les acortaste el claro de los paneles con celosía, y los paneles de arriba sin celosía miden juntos lo mismo que uno de ellos o más;
- el poste del rack es más alto que la plantilla, con sitio para al menos un panel más.

Las plantillas de alto fijo y las que no tienen el claro cambiado dan lo mismo que antes.

**Qué verás en un dibujo que ya usa una de esas plantillas:**

1. **Al abrir el dibujo, nada cambia.** Los racks siguen dibujados como estaban, sin las diagonales que faltan.
2. **Al abrir el rack en la ventana de RackCad,** la vista previa ya sale con sus diagonales, pero «Actualizar» está apagado («Sin cambios que escribir»), porque
   tú no has cambiado nada. La página «Plantillas de dibujo» también dice «Al día»: compara la plantilla, no el resultado.
3. **El BOM ya cuenta las diagonales nuevas,** aunque el dibujo todavía no las tenga. Hasta que actualices el rack, el BOM y el dibujo no coinciden: tiene
   razón el BOM.
4. **Con cualquier cambio que escribas en ese rack,** el rack se vuelve a dibujar ya corregido. También se mueven las horizontales de arriba.

**Cómo corregir de una vez todos los racks de una plantilla:** «Plantillas de dibujo» › la plantilla › «Modificar cabecera…», escribe una nota en una
horizontal («Notas»), pulsa «Aplicar al borrador» y vuelve. El botón de la plantilla pasa a «Actualizar N racks…», y con él se redibujan todos. La nota no cambia
el dibujo ni el BOM.

Esto sale del código y de las pruebas; nadie lo ha visto todavía en AutoCAD.

**Si ya cotizaste o fabricaste** con una de esas plantillas, compara el BOM de antes con el de ahora: antes faltaban diagonales, y podía sobrar una horizontal.

## 2. La regla

`CabeceraHeightFit.At` conserva la celosía de abajo y solo rehace la parte de arriba. Para saber cuántos paneles de arriba son **cierres** (los que rellenan y no llevan
celosía), sumaba los últimos y paraba al llegar a un claro entero. Con los paneles a 40 in, los dos cierres de 20 suman 40: los tomaba por un panel entero, y
los que añadía salían como ellos.

La regla del Lote 20 (`ClosingPanelsOfVariable`) **no sirve tal cual** para las plantillas. Con claros de 16 in toma por cierre un panel que sí lleva celosía, y
cambia plantillas que hoy salen bien. `At` lleva la suya (`GrowsFromAClosing`), que solo actúa si se cumple todo esto:

- el panel que se deja fuera no tiene celosía y no es más alto que un cierre de los que hace la regla;
- no es un panel entero al que el usuario le quitó la celosía: se reconoce porque mide lo mismo que el de abajo y la regla no daría ese cierre;
- debajo queda un panel con celosía, y en el alto nuevo cabe al menos un panel entero más.

Si no, el resultado es el de siempre. El alto de una variable (`OfVariable`) no cambia.

## 3. Antes y después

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

## 4. Pruebas

- `CabeceraHeightFitTests`: el ejemplo de arriba y el estructural de 144 in con paneles a 36; nueve combinaciones de tipo, alto y claro en todos los altos hasta
  396 in; los altos donde no cabe otro panel, que no cambian; y lo hecho a mano, que se respeta.
- `SelectiveCabeceraTemplatesTests`: la lateral y el BOM del Selectivo dan las mismas diagonales.
- `DynamicCabeceraTemplateTests`: lo mismo en las cabeceras del Dinámico; Push Back usa el mismo camino.
- `DrawingTemplatesRulesTests`: un rack guardado con la plantilla está «Al día», y lo que se escribe después sale corregido.

Sin el arreglo, 14 de estas pruebas fallan; con él, pasan todas.

## 5. Cómo validarlo en AutoCAD

1. «Plantillas de dibujo» › «Nueva cabecera…»: una estándar de 136 in. En «Modificar cabecera…», pon sus dos paneles con celosía a 40 in (el alto baja a 128) y
   «Aplicar al borrador». Deja «El que calcula cada poste» y pulsa «Guardar en el dibujo».
2. Ponla en un Selectivo con postes de 240 in o más e inserta la lateral.

Debe verse: todos los paneles con diagonal, y arriba sin ella como mucho un remate más corto que un panel de 40 in. El BOM cuenta una diagonal por cada panel que la lleva.

## 6. Lo que queda fuera

- **Una plantilla tan baja que no tiene ningún panel con celosía** (unas 50 in o menos) crece toda sin celosía en un poste alto. Es otra causa: no hay ningún panel
  entero que copiar. Comprobado: la estándar de 48 in, en un poste de 240, da seis paneles sin diagonal. Pasa igual en `main`.
- La página «Plantillas de dibujo» no avisa de que un rack dibujado con una versión anterior de RackCad saldría hoy distinto.
