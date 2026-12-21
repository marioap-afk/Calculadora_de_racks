# ADR-0082: Los pasillos de la torre llevan piso, y el troquel del poste elige sus largueros

- **Estado:** aceptado por delegación (decisión 14 de las «Quince decisiones»; los tres puntos los pidió el Owner el 2026-12-19, citado en las
  [decisiones de I-79](../automation/decisions/I-79.md) §15). El Owner puede corregirlo.
- **Fecha:** 2026-12-19; enmendado el 2026-12-20 por el Lote 12 (abajo)
- **Decisores:** Owner (pidió los cambios y dijo cómo son los postes y los largueros); sesión de I-79 (redactó)
- **Iniciativa relacionada:** I-79 (Torres de picking), Lote 11, rama `feature/i79-l11-alturas-y-pisos-de-pasillo`

## Contexto

En una torre de picking alguien camina por los pasillos en cada nivel: en los frentes de pasillo van largueros para un piso, como en un mezzanine. Además,
las cabeceras junto a un pasillo a veces son más altas que las demás. La torre guardaba una sola altura y en un pasillo no ponía nada.

Los largueros de piso se cuelgan del poste, y su ménsula tiene que ser la de su troquel. El Owner lo explicó: hoy están cargados un poste omega de gota de agua y
largueros de 3 remaches, pero también existe el poste omega de **troquel redondo, igual que los canales**, y sus largueros llevan ménsula de troquel redondo.
Él va a anexar esas piezas; el programa tiene que quedar listo.

El repositorio ya tenía media regla: en una cabecera estructural, el Selectivo solo acepta el larguero de troquel redondo. Pero la ligaba al **tipo de
cabecera**, y un omega de troquel redondo es una cabecera formada.

## Decisión

1. **El troquel es del poste, no del tipo de cabecera.** Un solo lugar, `RackTroqueles`, lo lee del catálogo: la columna `perforacion` de `secciones.csv` en el
   poste, y la ménsula en el larguero. De ahí salen qué largueros van en un poste y cada cuánto se cuelgan: 2 in en gota de agua y 4 in en redondo.
2. **Una pieza nueva entra por el catálogo, sin cambiar el programa.** La columna `perforacion` ya existía, vacía. Vacía, un canal CPS es redondo, un poste
   cuyo id dice «REDONDO» también, y los demás son gota de agua: ningún catálogo de hoy cambia de significado. No se agregan filas de piezas sin bloque; la
   [guía](../guias/piezas-troquel-redondo.md) trae las filas listas para pegar.
3. **La torre guarda su poste** (`PostId`), porque ya puede haber más de uno. Sin él, el de su tipo de cabecera, como siempre. Una plantilla de cabecera con
   poste propio manda sobre él.
4. **Los pisos de los pasillos son un dato de la torre** (`Floors`): uno por nivel en cada frente de pasillo, con su elevación, cubierta, cargadores y barandal.
   Se pueden quitar de un pasillo o de un nivel. Los nombres, las medidas y las reglas del barandal son los del mezzanine (I-78), para que los dos productos
   digan lo mismo, pero la torre no depende de su código.
5. **Los largueros del piso van en cada poste de las dos líneas del pasillo**: el escalón en las orillas y el escalón con ángulo en los de en medio, que cargan de
   los dos lados. «Automático» los elige por el troquel; si el catálogo no tiene la forma, pone el escalón y la página lo dice. Uno elegido a mano que no va
   en el poste nunca se cambia en silencio al dibujar: la torre no sale, y dice por qué. Solo si el poste se cambia en la página vuelven a «Automático», con su
   aviso.
6. **La cubierta y los cargadores no tienen bloque**: en el dibujo son líneas, en dos capas propias, y en el BOM, piezas con los nombres del mezzanine.
7. **Cada cabecera puede tener su altura** (`HeaderHeights`), por línea de postes y cabecera. La cabecera se nombra por su lado y su número desde la cara, así
   que agregar tarimas o túneles no cambia de cuál se habla. Un separador llega a la más baja de las dos que une.
8. **El esquema guardado sigue en 2.0.** Los tres datos son opcionales: una torre guardada antes abre sin pisos, con todas sus cabeceras iguales y el poste de
   su tipo, y se dibuja igual.

## Consecuencias

- Cuando el Owner agregue el poste y los largueros de troquel redondo, la torre los ofrece y los elige sola. Hay una prueba que lo hace con una copia del catálogo.
- `RackTroqueles` es de todos los racks, pero hoy lo usa la torre. El mezzanine y los demás editores pueden tomarlo; mientras no lo hagan, en ellos un poste
  formado sigue siendo de gota de agua.
- **Las camas de la torre también esperan esa regla**: las arman los motores del Dinámico y del Push Back, que en un poste formado cuelgan cada 2 in. Con un omega de
  troquel redondo, la página lo avisa en lugar de callarlo (D-126).
- Cada corte dibuja una de las dos líneas de postes de su frente. Con alturas propias, el corte cambia de línea cuando ninguno mostraría una de ellas (D-124); sin
  alturas propias, los cortes son los de antes.
- La torre de ejemplo, que es la que aparece al abrir la página, ahora trae piso en sus pasillos.

## Costos aceptados

- La cubierta se cuenta en m² por nivel, sin corte de hojas.
- El cargador es una pieza genérica y **provisional**, igual que en el mezzanine: el Owner anexará el bloque de su polín, que va encima del larguero, y con él cambia la
  altura a la que se camina (D-122).
- Un piso pide largueros en todos los postes de su pasillo, aunque la separación permitiera menos. Es como está en el dibujo de referencia.

## Enmienda del Lote 12 (2026-12-20): los entrepaños del mezzanine

El punto 6 y el segundo costo aceptado cambian, y el 4 y el 5 se precisan; lo demás sigue igual. Con el Lote 5 de I-78 en main, el piso de un pasillo **se apoya en los entrepaños del
mezzanine** ([ADR-0077](0077-el-mezzanine-es-racks.md)): la misma pieza del catálogo, colgada de los puntos `APOYO_ESCALON` y `APOYO_ANGULO` de los largueros con
las reglas de `MezzaninePanels`. Ya no hay cargadores dibujados con líneas. La cubierta sigue sin bloque y va sobre los entrepaños, 0.0747 in más arriba. Se
quita así la parte provisional de D-122. El dato guardado y su variable conservan su nombre (`Joists`). Mientras el catálogo no tenga el larguero con ángulo de
troquel redondo, sobre los claros de una torre de troquel redondo no van entrepaños, y la página lo dice (D-131 a D-137, en las
[decisiones](../automation/decisions/I-79.md) §16).

Del punto 4: los nombres, las medidas y las reglas del barandal siguen siendo los del mezzanine, y desde esta enmienda la torre **sí usa su código** para los
entrepaños (`MezzaninePanels`: la pieza, su ancho, su espesor y sus puntos). Del punto 5: cuando «Automático» pone el escalón porque falta el de ángulo, lo dicen
la nota de «Larguero de en medio» y, si por eso un claro se queda sin entrepaños, el aviso del piso, que nombra la pieza que falta (D-141).

## Referencias

- [ADR-0076](0076-la-torre-de-picking-por-frente.md) (la torre por frente), [ADR-0079](0079-la-torre-de-picking-se-edita-como-los-demas-racks.md) (altura y
  plantillas) y ADR-0053 y ADR-0054 (la cabecera estructural y su larguero).
- [Contrato del Lote 11](../initiatives/I-79-L11-alturas-y-pisos-de-pasillo.md) y [contrato del Lote 12](../initiatives/I-79-L12-entrepanos-del-piso.md).
