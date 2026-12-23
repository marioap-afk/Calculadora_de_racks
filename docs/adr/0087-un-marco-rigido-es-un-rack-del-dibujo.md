# ADR-0087: Un marco rígido es un rack del dibujo, armado con copias de su columna y de su viga

- **Estado:** propuesto. El producto lo pidió programar el Owner sobre un boceto el 2026-12-22 ([decisiones de I-88](../automation/decisions/I-88.md) §16)
- **Fecha:** 2026-12-22
- **Decisores:** Owner (pidió el marco y mandó programar la página); sesión de I-88 (redactó)
- **Iniciativa relacionada:** I-88, rama `feature/i88-l03-marco`

> **Por cambiar:** el Owner no aceptó el 2026-12-22 el punto 5 de la decisión, ni que el marco guarde la unión y la base de cada lado (punto 3). La unión no se arma en el marco: cada pieza trae lo suyo desde su motor y el marco revisa y propone
> ([decisiones de I-88](../automation/decisions/I-88.md) §17, D-80 a D-86). Este ADR se reescribe cuando se programe el nuevo enfoque.

## Contexto

El [ADR-0085](0085-la-viga-suelta-es-un-rack-del-dibujo.md) y el [ADR-0086](0086-la-columna-suelta-es-un-rack-del-dibujo.md) hicieron de la viga y de la columna sueltas racks del dibujo. Un marco son
dos columnas y una viga unidas. Lo nuevo es la unión: sus barrenos y sus placas pertenecen a dos piezas a la vez y dependen de los perfiles de las dos.

## Decisión

1. **Un marco es UN rack del dibujo**, no tres: con su clase (`RackSystemKind.SteelFrame`, 11), su envoltura (`marco`), su lugar en `RackProjectDocument` y su página, por el mismo camino de la viga y
   la columna.
2. **Guarda una copia completa de su viga y de cada columna**, con el `Id` de su plantilla. Se dibuja y se cuenta solo. Si la plantilla cambia, el marco no: la página lo dice.
3. **Guarda la intención, no lo calculado:** el claro y si va de eje a eje o entre caras, la altura y si es arriba de la viga o libre, y de cada lado su unión, su base y cómo termina la columna. El
   largo de la viga y el alto de las columnas se calculan.
4. **Una medida propuesta no se guarda.** Las medidas de la unión que nadie escribió quedan vacías en el dato y se calculan para la viga y la columna que haya.
5. **La unión se resuelve sobre las dos piezas.** `SteelFrameParts` toma el contenido de la viga y el de la columna, les agrega lo que la unión pone en cada una, y pide a los motores de la viga y de la
   columna que las armen. Así un barreno se escribe una vez y las reglas, las vistas y el BOM de esas piezas valen sin repetirlos.
6. **Coordenadas del marco:** X de la columna A a la B, con cero en el centro de la A; Y hacia arriba, con cero abajo de las placas base; Z al frente. La columna B es la A girada media vuelta.
7. **Las vistas salen del motor de sólidos con líneas ocultas de la columna** (ADR-0086, punto 6), con los sólidos de las tres piezas juntos.
8. **El BOM lleva dos o tres componentes:** la columna, una vez con cantidad 2 si son iguales o dos por separado, y la viga. Lo soldado en taller va con la pieza a la que se suelda.
9. **La plantilla de marco** entra al registro de plantillas del dibujo (ADR-0061) en su lista `Marcos`. No guarda el claro, la altura ni el nombre.

## Alternativas consideradas

- **Tres racks sueltos con un grupo.** Se podrían mover y cambiar por separado, y la unión dejaría de cuadrar.
- **Un marco que solo enlaza a sus plantillas.** Cambiaría solo al cambiar la plantilla y no se podría dibujar sin ella. La copia es la regla de ADR-0061.
- **Escribir los extremos de la viga y lo que recibe la columna a mano, en sus plantillas.** Los barrenos de una pieza y de la otra se escribirían dos veces y podrían no cuadrar.

## Consecuencias

- Positivas: la geometría, las reglas y el BOM de la viga y de la columna se usan como están; una unión nueva es una función que dice qué pone en cada pieza.
- Costos aceptados: la puerta, las plantillas y la página repiten la forma de las de la viga y la columna hasta que las tres estén en `main`; otra clase en los censos compartidos;
  `RACKRENOMBRAR`, `RACKPROYECTAR` y el almacén tampoco toman un marco todavía, y lo dicen.
- RackCad no calcula: una unión que deja girar a la viga se permite y se avisa.

## Referencias

- [Contrato de I-88](../initiatives/I-88-columnas-y-vigas.md) §4.3 y [decisiones](../automation/decisions/I-88.md) §14 a §16.
- [ADR-0061](0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md), [ADR-0085](0085-la-viga-suelta-es-un-rack-del-dibujo.md), [ADR-0086](0086-la-columna-suelta-es-un-rack-del-dibujo.md).
