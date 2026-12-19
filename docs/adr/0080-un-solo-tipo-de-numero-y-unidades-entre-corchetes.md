# ADR-0080: Un solo tipo de variable de número, en pulgadas en una medida y sin unidad en una cantidad, y unidades entre corchetes

- **Estado:** aceptado (2026-12-18, por delegación del Owner: decisión 14 de «Acepto todo», en las [decisiones del Lote 15](../automation/decisions/I-74-L15.md) §5.
  El Owner puede corregirlo)
- **Fecha:** 2026-12-18
- **Decisores:** Owner del repositorio (el pedido: «Hay que unificar, tomar predeterminadamente in para campos que requieran unidades y nada para los que
  sean adimensionales, con la opción de colocar, por ejemplo [m] o unidades de ese tipo para definir»); la sesión de I-74-L26 (Claude), la forma.
- **Iniciativa relacionada:** I-74-L26 — `feature/i74-l26-variables-numericas-con-unidades`
  ([contrato](../initiatives/I-74-L26-un-solo-tipo-de-numero-con-unidades.md), [decisiones](../automation/decisions/I-74-L26.md)).
- **Modifica a:** [ADR-0060](0060-variables-de-numero-y-conteos.md):
  - **§1:** una variable de número ya no tiene que ser mayor que cero;
  - **§2:** una variable de un tipo numérico sí se vincula a la propiedad del otro.

  Modifica también la lista cerrada de unidades de [ADR-0040](0040-motor-expresiones-parametricas-y-guarda-de-complejidad-sintactica.md) D3, que suma `[cm]` y `[m]`. No reemplaza a ninguno.

## En pocas palabras

- **Hoy** hay dos clases de variable para un número, y confunden:
  - **«Longitud»,** en pulgadas, para las medidas;
  - **«Número»,** sin unidad, para las cantidades y la escala.

  Cada campo solo ofrece las de su clase, y hay dos botones para crearlas. Las fórmulas ya las mezclan, y ya aceptan `[mm]`, `[in]` y `[ft]`.
- **Con esta decisión** hay una sola clase, «Número»:
  - **en una medida,** el número va en pulgadas;
  - **en una cantidad o una escala,** el número va sin unidad;
  - **otra unidad** se escribe entre corchetes, pegada al número: `2.5[m]`, `30[cm]`, `100[mm]`, `2[ft]`.
- **Lo que notará quien usa RackCad:**
  - un solo botón, «Nueva variable», para todos los números;
  - cada campo de número ofrece todas las variables de número;
  - una variable se puede definir como `2.5[m]` y se queda así;
  - en la medida de un rack, `3[m]` se escribe como 118.11 in.

## Contexto

- **ADR-0060 (Lote 08)** separó las variables de número de las de longitud:
  - cada propiedad pedía su tipo;
  - una variable de un tipo no se vinculaba por su nombre a la propiedad del otro;
  - en una fórmula sí se combinaban, porque el motor no comprueba unidades.
- **El Owner, el 2026-12-18:** «Lo que sí considero bastante confuso son las variables de número y normales de unidad, podemos dejar todas igual?».
- **La sesión revisó** dónde se separan:
  - tres comprobaciones del nombre de una variable contra el tipo de la propiedad;
  - el límite de cada tipo, «mayor o igual que cero» o «mayor que cero»;
  - la página «Variables»: dos botones, «Longitud» o «Número», «in» o nada.
- **Las unidades ya existían** desde I-49 (ADR-0040 D3): `[mm]`, `[in]` y `[ft]`, en fórmulas, guardadas con su unidad en el árbol de la fórmula.

## Decisión

1. **Una sola clase de variable de número.**
   - La página dice «Número» de una variable de longitud y de una de número.
   - Su valor va sin unidad.
   - «Nueva variable» la crea, y el botón «Nueva variable de número» desaparece.
   - **Por dentro, nada guardado se reescribe:**
     - una variable nueva guarda el tipo de la longitud, el que lee toda versión;
     - una variable de número que ya tiene un dibujo conserva su tipo.
2. **Un campo de número toma cualquier variable de número,** por su nombre o en una fórmula.
   - Una medida la toma en pulgadas; una cantidad o una escala, sin unidad.
   - Cada campo sigue juzgando el valor con su dominio:
     - un conteo pide un entero;
     - la escala, un número mayor que cero;
     - «Fondos», de 1 a 4.
   - Modifica ADR-0060 §2.
3. **Toda variable de número vale un número mayor o igual que cero.**
   - Antes, una de número tenía que ser mayor que cero (ADR-0060 §1).
   - Lo que no admite el 0 lo dice su campo.
4. **Las unidades son `[mm]`, `[cm]`, `[m]`, `[in]` y `[ft]`.**
   - Van entre corchetes, pegadas al número y en minúsculas, como las decidió P1.6: `[M]` no es una unidad.
   - `[cm]` y `[m]` son nuevas.
   - Un número con su unidad vale sus pulgadas: `2.5[m]` vale 98.425.
   - El motor sigue sin comprobar dimensiones (ADR-0060 §1): una unidad solo dice cuántas pulgadas son.
5. **Un número con su unidad, escrito sin «=».**
   - **En una variable** es su definición, como la fórmula `=2.5[m]`. La página la enseña como se escribió, `2.5[m]`, y su valor es el número.
   - **En una medida de un rack** es el número del campo, en pulgadas: `3[m]` se escribe como 118.11, y no es una fórmula. `=3[m]` sigue siendo una
     fórmula, como antes.
   - **En una cantidad o una escala, una unidad se rechaza:** «Este campo es una cantidad, sin unidad: escribe solo el número.».
     - Vale también para una unidad escrita en su fórmula.
     - Una variable que la fórmula nombra no se juzga: el motor no sabe si es una medida.
6. **Lo que no cambia:**
   - el formato de los racks y del registro, salvo una fórmula con `[cm]` o `[m]`, que guarda esa unidad;
   - las variables Sí/No, de texto y de lista;
   - el editor clásico (ADR-0052), que sigue mostrando los dos tipos como antes.

## Consecuencias

- **Una versión anterior no lee una fórmula con `[cm]` o `[m]`.**
  - Si está en el registro, la versión anterior no lee ninguna variable del dibujo.
  - Si está en un rack, no abre ese rack.
  - No los daña.
- **Una versión anterior rechaza, sin dañarlo, un rack con un campo vinculado a una variable del otro tipo:**
  - una medida que sigue a una variable de número de antes;
  - una cantidad que sigue a una variable nueva, porque las nuevas guardan el tipo de la longitud.
- **Una variable de número de antes puede bajar a 0** si sus campos lo admiten.
- **Para una variable con unidad, la página da el valor en pulgadas:** «2.5[m]» vale 98.425. Lo que no dice es si quien la sigue es una medida: eso
  lo dice cada campo, con su «in».

## Alternativas descartadas

- **Pasar todas las variables guardadas a un solo tipo.** Reescribe datos guardados, y una versión anterior dejaría de leer algunas.
- **Comprobar dimensiones** (que `2[m]/1[m]` sea una cantidad). ADR-0060 §1 ya decidió que el motor no comprueba unidades. Hacerlo pediría un tipo
  por magnitud.
- **Pasar `2.5[m]` a 98.425 en la variable.** Se perdería cómo se escribió, que es lo que el Owner pidió poder usar «para definir».
- **Aceptar mayúsculas, `[M]`.** P1.6 decidió tokens exactos, y el lector de lo guardado los compara así. El mensaje dice cuáles son.
- **Dejar `3[m]` como fórmula en la medida de un rack.** El campo quedaría vinculado a una fórmula sin variables. Con «=» sigue siendo posible.

## Notas posteriores

- **2026-12-18, revisión independiente del lote.** El punto 5, «Vale también para una unidad escrita en su fórmula», queda así:
  - se rechaza la fórmula que es solo un número con su unidad, `=3[m]` o `=-3[m]`;
  - una unidad dentro de una fórmula mayor no es la unidad de la cantidad, y se acepta: `=SI(Alto > 2[m], 3, 2)` o `=Alto / 1[m]`;
  - una fórmula que una plantilla guardó antes no se juzga por su unidad: la plantilla la conserva.

  Detalle en las [decisiones del lote](../automation/decisions/I-74-L26.md) §7.
