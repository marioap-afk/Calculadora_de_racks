# ADR-0070: El larguero de una celda del Selectivo puede ir de un solo lado

- **Estado:** aceptado (decisión de detalle de la sesión, por la decisión 14 del Lote 15 de I-74; el Owner puede corregirla)
- **Fecha:** 2026-12-17
- **Decisores:** Owner (pidió la función, «por celda»); sesión de I-78 (redactó)
- **Iniciativa relacionada:** I-78 (Mezzanines), rama `feature/i78-larguero-de-un-lado`

## Contexto

Un mezzanine sobre racks apoya su piso en los largueros de un nivel del Selectivo. En la fila de la orilla, o en la cara que da a un muro o a
otra estructura, el piso solo necesita el larguero del lado del pasillo: el del otro lado no carga nada y se compra, se cuenta y se instala de
más. Hasta ahora cada nivel llevaba siempre los dos largueros. I-75 ([ADR-0061](0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md))
ya permitía que el de atrás fuera distinto del de adelante, pero no que faltara uno.

## Decisión

1. **Cada celda dice de qué lados lleva larguero:** los dos (lo de siempre), solo adelante o solo atrás. Se elige por celda; un nivel entero es
   una fila de la matriz y se elige de una vez.
2. **La altura del nivel no cambia.** El larguero de adelante sigue gobernando el troquel, el largo, el peralte y la pila de niveles, aunque el
   nivel solo lleve el de atrás (el de atrás comparte troquel, largo, peralte y ménsula, I-75).
3. **Cada vista y el BOM cuentan solo el lado que hay.** La frontal es la cara de adelante: un nivel «solo atrás» no enseña larguero ahí; la
   lateral y la planta enseñan cada lado donde está. El BOM cuenta el perfil y sus dos ménsulas solo donde hay larguero.
4. **Un nivel con un solo larguero no carga tarima.** No se dibuja tarima, no cuenta posiciones de tarima, no lleva parrilla ni tope. Las
   casillas de parrilla y tope que ya tenía no se borran: al volver a «Los dos lados» regresa todo.
5. **Lo guardado:** un número opcional en la celda (`BeamSides`: 1 = solo adelante, 2 = solo atrás). «Los dos lados» no se escribe, así que un
   dibujo de antes conserva exactamente sus bytes; un número que esta versión no conozca se lee como los dos lados.
6. **Variable:** la lista «Lados del larguero» tiene su propio tipo de variable y la opción «Variable…» (ADR-0068). Una variable no cambia una
   celda que da una plantilla.
7. **Plantillas:** todavía no guardan los lados. Una plantilla da sus niveles con los dos lados; no se hace una plantilla con un nivel de un
   solo lado (se rehúsa con un mensaje), y una celda de un solo lado no «sigue» su plantilla de nivel.

## Alternativas consideradas

- **Quitar el larguero con un largo manual de 0 o con «sin larguero»** — mezclaba el largo con la presencia y rompía la pila del nivel.
- **Un nivel de un solo lado sigue cargando tarima** — un piso de mezzanine no es un nivel de tarimas, y una tarima sobre un solo larguero no
  es segura; contarla inflaría las posiciones del BOM calculado.
- **La frontal enseña el larguero de atrás cuando falta el de adelante** — dibujaría en la cara de adelante una pieza que no está ahí.
- **Guardar los dos lados como dos booleanos** — permitía «ningún lado», que no es un nivel.

## Consecuencias

- Positivas: el piso de un mezzanine se dibuja y se cotiza sin largueros de más; los dibujos de antes no cambian.
- Negativas / costos aceptados: una versión anterior de RackCad que reescriba el rack pierde el campo (como `BackBeamId`); las plantillas
  todavía no guardan los lados; `RACKMIRROR` (I-52, no integrada) tendrá que intercambiar los lados al espejar (la regla ya existe:
  `SelectiveBeamSidesRules.Mirror`).

## Referencias

- [Contrato de I-78](../initiatives/I-78-mezzanines-larguero-de-un-lado.md) y [decisiones](../automation/decisions/I-78.md).
- I-75 (larguero trasero), ADR-0061, ADR-0068 (la variable dentro de la lista), ADR-0052 (el editor clásico no gana funciones).
