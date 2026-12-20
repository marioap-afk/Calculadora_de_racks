# ADR-0076: La torre de picking se describe frente por frente y se arma con los bloques que ya existen

- **Estado:** aceptado por delegación (decisión 14 de las «Quince decisiones»; el rumbo lo dio el Owner el 2026-12-18, citado en las
  [decisiones de I-79](../automation/decisions/I-79.md) §11). El Owner puede corregirlo.
- **Fecha:** 2026-12-18
- **Decisores:** Owner (pidió los bloques que ya existen, más parámetros, los túneles transversales, la matriz por frente y el «Avanzado»);
  sesión de I-79 (redactó)
- **Iniciativa relacionada:** I-79 (Torres de picking), Lote 7, rama `feature/i79-l07-la-torre-por-frente`

## Contexto

Los Lotes 1 a 6 describen la torre con **un solo corte**, igual en todos sus frentes: dos bloques de carriles, un túnel y sus niveles. El dibujo
es un esquema de polilíneas, y lo guarda el esquema 1.0 de [ADR-0073](0073-la-torre-de-picking-como-rack-guardado.md).

El Owner lo vio y pidió otra cosa (el texto completo está en las decisiones, §11):
- usar los bloques que RackCad ya tiene;
- dar más parámetros: el tamaño del túnel y si hay túneles transversales;
- una matriz como la de los otros editores, **por frente**;
- usar las cabeceras de siempre, formadas o estructurales.

Después vio una muestra de la página, la aprobó, y pidió además el «Avanzado»: poder cambiar el fondo de cada cabecera y de cada separador.

Un solo corte no puede decir nada de eso: un pasillo, un túnel transversal o un frente sin tarimas en el piso son cosas de **un frente**.

## Decisión

1. **La torre es una lista de frentes.** Cada frente dice qué es (con tarimas, pasillo o en blanco), su ancho si es distinto al de la torre, y
   una celda por nivel, con el piso como nivel 0. Una celda lleva una cama por lado, o una que cruza la torre de cara a cara.
2. **Su estructura es una sola fila de cabeceras y separadores**, del lado A al lado B, la misma en todos los frentes. Se calcula de pocos
   campos: cabeceras por lado, fondo de cabecera y de separador, ancho del túnel central y fondo de las cabeceras de arriba del túnel.
3. **«Avanzado» guarda solo lo escrito a mano**: el fondo de una pieza, por su posición desde el lado A. Lo demás sigue calculado. Los
   fondos escritos sobre el túnel cambian su ancho real.
4. **Los túneles transversales** son de un lado y van de un frente a otro. Lo que está arriba de un túnel, central o transversal, se apoya en
   el alto de su viga. La viga todavía no se dibuja ni se cuenta: el Owner la dejó para después.
   *([ADR-0079](0079-la-torre-de-picking-se-edita-como-los-demas-racks.md), punto 4: cada tipo de túnel tiene el alto de su viga, y los postes
   llegan a su larguero.)*
5. **Nada se dibuja con geometría propia.** Los motores del Dinámico y del Push Back de RackCad arman las cabeceras, los separadores, los
   largueros y las camas; la torre los llama con su fila de módulos y acomoda el resultado. El BOM sale de los mismos motores.
6. **Lo guardado pasa al esquema 2.0**, en el mismo lugar (`RackProjectDocument.PickTower`), con la misma envoltura (`picktower`) y las mismas
   palabras de vista de ADR-0073. Cambia el significado de la sección de `corte`: ahora es el número del frente que se corta.
7. **Un documento de esquema 1.x no se abre.** Dice que la torre es de la primera versión de prueba y que se inserte otra vez. No se convierte:
   ninguna versión publicada lo escribió, solo los DLL de prueba de los Lotes 4 a 6.

## Alternativas consideradas

- **Seguir con un solo corte y agregar excepciones por frente.** Es más corto hoy, pero cada pasillo, túnel transversal o celda distinta sería una
  excepción con sus reglas. La matriz que pidió el Owner es, justamente, una celda por frente y nivel.
- **Guardar cada módulo con su fondo.** Se perdería lo que se calcula: cambiar el ancho del túnel obligaría a reescribir todas las piezas. Con
  lo escrito a mano aparte, la torre sigue siendo unos cuantos campos y unas pocas correcciones.
- **Dibujar la torre con geometría propia**, como los Lotes 1 a 6. Es lo que el Owner pidió cambiar.
- **Bloques provisionales para la torre** (los del Lote 3). Ya no hacen falta: todo lo que lleva la torre existe en la biblioteca de bloques.
- **Convertir los documentos 1.x.** Un corte de esquema 1 no dice qué cabeceras lleva ni dónde va cada una; la conversión tendría que
  inventarlo. Un rack mal adivinado en un dibujo es peor que uno que se inserta otra vez.
- **Guardar la torre como una lista de racks Dinámico y Push Back.** Compartirían postes y cabeceras, que entonces se contarían varias veces.

## Consecuencias

- **Positivas:**
  - la torre usa los bloques, el catálogo y las reglas de siempre, así que un arreglo en el Dinámico o en el Push Back también le llega;
  - una torre sale con su celosía, sus placas, sus largueros, sus rodillos y sus tarimas, en vistas laterales, frontales y en planta;
  - lo que cambia de un frente a otro se escribe donde va.
- **Costos aceptados:**
  - Los Lotes 1 a 6 no se pueden integrar sin el 7: un dibujo hecho con ellos no se abre después. Se validan con el DLL del Lote 7.
  - Una torre grande lleva muchas piezas. Para que insertar no tarde, las vistas de una misma inserción copian las piezas ya configuradas (la
    misma memoria de piezas de «Actualizar todas las de este dibujo»).
  - Mientras la viga del túnel no se dibuje, su lugar queda vacío, y los largueros del primer nivel pueden quedar en ese lugar.

## Referencias

- [ADR-0073](0073-la-torre-de-picking-como-rack-guardado.md) (la torre como rack guardado: se modifica su punto 3, el corte, y la sección de
  `corte`; lo demás sigue), ADR-0009, ADR-0010, I-72 (un rack tiene un solo tipo de cabecera).
- [Contrato del Lote 7](../initiatives/I-79-L07-la-torre-por-frente.md).
