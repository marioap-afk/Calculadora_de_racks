# ADR-0087: Un marco rígido es un rack del dibujo que une una columna y una viga hechas por sus motores

- **Estado:** propuesto; en `main` desde el 2026-12-23, con la página validada por el Owner. El Owner mandó programarlo sobre su cuarto boceto el 2026-12-22 ([decisiones de I-88](../automation/decisions/I-88.md) §18)
- **Fecha:** 2026-12-22
- **Decisores:** Owner (corrigió el enfoque y mandó programar); sesión de I-88 (redactó)
- **Iniciativa relacionada:** I-88, rama `feature/i88-l03-marco`

> Esta versión reemplaza a la primera, que el Owner no aceptó. En aquella el marco guardaba la unión y la base de cada lado y las ponía él en las piezas; una columna guardada con sus cartabones perdía los
> suyos al entrar al marco ([decisiones](../automation/decisions/I-88.md) §17).

## Contexto

El [ADR-0085](0085-la-viga-suelta-es-un-rack-del-dibujo.md) y el [ADR-0086](0086-la-columna-suelta-es-un-rack-del-dibujo.md) hicieron de la viga y de la columna sueltas racks del dibujo, cada una con su
motor, su página y su plantilla. Un marco son dos columnas y una viga unidas. Lo nuevo es la unión, que toca dos piezas a la vez.

El Owner lo fijó así: «la columna y la viga se deben de generar desde el motor que genera las columnas y las vigas, no directamente en marco rígido», y pidió «ver que las uniones coincidan, si no, proponer
arreglarlo».

## Decisión

1. **Un marco es UN rack del dibujo**, no tres: con su clase (`RackSystemKind.SteelFrame`, 11), su envoltura (`marco`), su lugar en `RackProjectDocument` y su página, por el mismo camino de la viga y
   la columna.
2. **Las piezas entran enteras.** El marco guarda el contenido completo de cada columna y de la viga, tal como lo escriben sus páginas, y se lo da a `SteelColumnParts` y a `SteelBeamParts`. No les quita ni
   les pone nada. Una regla nueva de la columna o de la viga vale en el marco sin tocarlo.
3. **El marco solo tiene lo que es de las tres piezas juntas:** el claro y si va de eje a eje o entre caras, la altura y si es arriba de la viga o libre, y cuánto sigue la columna cuando ella no lo dice.
   El largo de la viga y el alto de las columnas se calculan y no se guardan.
4. **La unión no es un dato.** `SteelFrameCheck` lee de cada pieza lo que trae para la otra (placa, ángulos, asiento, ménsula, tapa, barrenos), pone los barrenos de las dos en el mismo plano y dice si caen
   juntos, y si los atiesadores de la columna quedan frente a donde empuja la viga. Así un marco no puede guardar una unión que sus piezas no traen. Lo que una pieza trae para otra cosa no cuenta.
5. **Arreglar una unión es cambiar una pieza.** `SteelFrameFixes` hace el marco como quedaría, con el contenido cambiado de la columna o de la viga, y solo lo ofrece si al revisarlo coincide. La página
   enseña el antes y el después, y nada cambia hasta aplicarlo.
6. **El enlace a las plantillas es por pieza** (ADR-0061): el marco lleva una copia y el `Id` de la plantilla de cada columna y de la viga. Si la plantilla cambia, el marco no: la página lo dice. Un cambio
   hecho en el marco se queda en su copia, que guarda también lo que traía la plantilla al tomarla, o se escribe en una plantilla nueva o en la misma. Entonces la orden del marco escribe también lo que haría la
   página de esa pieza, en una sola transacción. Encima de una plantilla que cambió después no se escribe.
7. **Coordenadas del marco:** X de la columna A a la B, con cero en el centro de la A; Y hacia arriba, con cero abajo de las placas base; Z al frente. La columna B es la A girada media vuelta.
8. **Las vistas salen del motor de sólidos con líneas ocultas de la columna** (ADR-0086, punto 6), con los sólidos de las tres piezas juntos.
9. **El BOM junta el de cada pieza:** la columna, una vez con cantidad 2 si son iguales o dos por separado, y la viga.
10. **La página usa las páginas de las piezas.** Los campos de la columna y de la viga dentro del marco son la misma página de «Columna» y de «Viga», sin su encabezado; no hay otra copia de esos campos.
11. **La plantilla de marco** entra al registro de plantillas del dibujo (ADR-0061) en su lista `Marcos`. No guarda el claro, la altura ni el nombre.

## Alternativas consideradas

- **El marco arma la unión sobre las dos piezas** (la primera versión de este ADR). Los barrenos se escriben una vez, pero el marco pisa lo que las piezas ya traen y repite sus campos. No la aceptó el Owner.
- **Tres racks sueltos con un grupo.** Se podrían mover y cambiar por separado, y la unión dejaría de cuadrar.
- **Un marco que solo enlaza a sus plantillas.** Cambiaría solo al cambiar la plantilla y no se podría dibujar sin ella. La copia es la regla de ADR-0061.
- **Impedir que se inserte un marco cuyas uniones no coinciden.** Estorba a quien todavía está haciendo las piezas; se avisa (D-86).

## Consecuencias

- Positivas: una sola geometría, unas solas reglas y un solo BOM por pieza; lo que se guardó en una plantilla llega entero al marco.
- Los barrenos de una unión están en las dos piezas y pueden dejar de coincidir. Por eso se revisan siempre, y la revisión sale en la pestaña, al insertar y en la lista de avisos.
- «Columna» tuvo que aprender lo que antes solo hacía el marco: placas en los patines, cartabones debajo de la tapa y ángulo de arriba de la ménsula (ADR-0086).
- Costos aceptados: la puerta, las plantillas y la página repiten la forma de las de la viga y la columna hasta que las tres estén en `main`; otra clase en los censos compartidos;
  `RACKRENOMBRAR`, `RACKPROYECTAR` y el almacén tampoco toman un marco todavía, y lo dicen.
- Los datos son de la versión 2.0. La 1.x fue solo de prueba, nunca estuvo en `main`, y se rechaza con su mensaje.
- RackCad no calcula: una unión que deja girar a la viga se permite y se avisa.

## Referencias

- [Contrato de I-88](../initiatives/I-88-columnas-y-vigas.md) §4.3 y [decisiones](../automation/decisions/I-88.md) §14 a §18.
- [ADR-0061](0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md), [ADR-0085](0085-la-viga-suelta-es-un-rack-del-dibujo.md), [ADR-0086](0086-la-columna-suelta-es-un-rack-del-dibujo.md).
