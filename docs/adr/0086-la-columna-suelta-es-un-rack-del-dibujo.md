# ADR-0086: Una columna suelta es un rack del dibujo, y guarda la viga que recibe

- **Estado:** propuesto; en `main` desde el 2026-12-23, con la página validada por el Owner. El producto lo pidió programar el Owner sobre un boceto el 2026-12-21 ([decisiones de I-88](../automation/decisions/I-88.md) §13)
- **Fecha:** 2026-12-21
- **Decisores:** Owner (pidió vigas y columnas sueltas en módulos separados y mandó programar la página); sesión de I-88 (redactó)
- **Iniciativa relacionada:** I-88, rama `feature/i88-l02-columna`

## Contexto

El [ADR-0085](0085-la-viga-suelta-es-un-rack-del-dibujo.md) hizo de la viga suelta un rack del dibujo y anunció que la columna tendría su propia clase. Una columna tiene
algo que la viga no: recibe a otras piezas. Sus barrenos, sus asientos y sus atiesadores dependen de las vigas que llegan, que pueden venir de una plantilla de viga
del dibujo.

## Decisión

1. **Una columna es UN rack del dibujo**, con su clase (`RackSystemKind.SteelColumn`, 10), su envoltura (`columna`), su lugar en `RackProjectDocument` y su página, por el
   mismo camino de la viga. Guarda la intención, no lo calculado.
2. **Coordenadas de la columna:** Y hacia arriba, con cero abajo de la placa base; X a la derecha y Z al frente, con cero en el centro del perfil. El alto llega hasta la
   punta, con las dos placas; el grout queda abajo de cero.
3. **La columna guarda una copia completa de cada viga que recibe**, el `Id` de su plantilla y el extremo con el que llega. Con eso se dibuja y se cuenta sola, sin leer la
   viga. Si la plantilla cambia, la columna no: la página lo dice y el usuario decide.
4. **Dos formas de decir un lugar.** Lo que se suelda o se barrena en el perfil se guarda por parte del perfil (primer patín, alma, puntas) y gira con él. Lo que llega de
   afuera se guarda por lado de la columna.
5. **Una sola geometría.** `SteelColumnParts` coloca cada pieza como un sólido (un contorno plano llevado por un vector) con sus barrenos. Las vistas del dibujo, las de la
   página, las de tres dimensiones, el BOM y los avisos leen de ahí.
6. **Las vistas salen de los sólidos con líneas ocultas**, en vez de dibujarse pieza por pieza como en la viga: en una columna casi todo tapa a algo. El corte de la planta es
   el contorno del motor de secciones (ADR-0022).
7. **La plantilla de columna** entra al registro de plantillas del dibujo (ADR-0061) en su lista `Columnas`, con las reglas de la de viga: no guarda el alto ni el nombre, y
   actualizarla escribe todas sus columnas en una sola transacción.
8. **Las anclas y el grout se dibujan y no se cuentan** (D-43), y cada uno se puede quitar (D-66 y D-67): sin las anclas quedan a la vista sus barrenos redondos. El barreno y la rondana de cada ancla salen de la tabla 14-2 del manual de AISC, 15.ª edición, copiada en el
   código.
9. **Lo que una columna trae para un marco es suyo** (D-85, 2026-12-22): las placas que toman los patines de la viga, los cartabones debajo de la tapa y el ángulo de arriba de la ménsula se escriben en la
   columna, con su vista previa y su BOM, y el marco ([ADR-0087](0087-un-marco-rigido-es-un-rack-del-dibujo.md)) solo los lee. Una columna sin ellos se guarda igual que antes.

## Alternativas consideradas

- **Guardar solo el enlace a la viga.** Una columna no se podría dibujar sin la viga, y cambiaría sola al cambiar la plantilla. La copia es la regla de ADR-0061.
- **Compartir el código de la puerta, las plantillas y la página con la viga.** Es lo que conviene al final. Se dejó aparte a propósito: la viga está en validación del Owner y
  no debe cambiar mientras tanto. Queda como deuda declarada en la evidencia, para unirse cuando las dos estén en `main`.
- **Dibujar las vigas que llegan junto con la columna.** Se contarían dos veces y estorbarían en el plano de la pieza.

## Consecuencias

- Positivas: el marco rígido parte de piezas que ya saben recibirse; el motor de sólidos con líneas ocultas le sirve igual.
- Costos aceptados: código repetido entre la viga y la columna hasta que se unan; otra clase en los censos compartidos; `RACKRENOMBRAR`, `RACKPROYECTAR` y el almacén
  tampoco toman una columna todavía, y lo dicen.
- La tabla de anclas se tomó de una página que la reproduce, porque el sitio de AISC no se dejó leer: conviene cotejarla con el manual.

## Referencias

- [Contrato de I-88](../initiatives/I-88-columnas-y-vigas.md) §4.2 y [decisiones](../automation/decisions/I-88.md).
- [ADR-0020](0020-catalogo-neutral-de-secciones-estructurales.md), [ADR-0061](0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md), [ADR-0085](0085-la-viga-suelta-es-un-rack-del-dibujo.md).
