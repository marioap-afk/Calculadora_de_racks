# ADR-0062: Los vínculos del tope y la parrilla de cada celda viven en la casilla de la rejilla de seguridad, y cada vista de «Mostrar cotas en» es un sí/no

- **Estado:** aceptado (2026-12-15, por el Owner en el chat; literal en [decisiones](../automation/decisions/I-74-L15.md) §5)
- **Fecha:** 2026-12-14
- **Decisores:** Owner del repositorio. Redactado por la sesión de I-74-L09 (Claude).
- **Iniciativa relacionada:** I-74-L09 — `architecture/ampliacion-sistema-parametrico-l09`
  ([contrato](../initiatives/I-74-L09-si-no-que-faltan.md), [decisiones](../automation/decisions/I-74-L09.md)).
- **Extiende a:** [ADR-0055](0055-propiedades-vinculables-una-fila-validador-unico-e-insercion-acreditada.md),
  [ADR-0056](0056-vinculos-por-elemento-del-selectivo.md) y [ADR-0058](0058-variables-si-no.md). No reemplaza a ningún ADR.

## En pocas palabras

- **Hoy** el tope y la parrilla de cada celda, y las casillas «Mostrar cotas en», no se pueden vincular a una variable.
- **Con esta decisión** se vinculan a una variable Sí/No: las tres casillas de las cotas, cada una por su lado, y el tope y la parrilla en el
  sitio donde ya se guardan, la **casilla** de un frente y un larguero, igual en todos los fondos.
- **Lo que notará quien usa RackCad:**
  - Junto a «Frontal», «Lateral» y «Planta» de «Mostrar cotas en» aparece el campo «Variable Sí/No».
  - En «Matriz», «Seguridad de la celda» gana un campo para vincular el tope y otro para la parrilla de las celdas elegidas. Las casillas
    se nombran por su larguero: «F3 · larguero 2».
  - Mientras una casilla esté vinculada, ni su celda ni «En todas las celdas» ni «En ninguna» la cambian a mano.

## Contexto

ADR-0056 da a cada fondo, separación, frente, celda y poste su propio vínculo. El tope y la parrilla no viven en ninguno de esos sitios: la
familia guarda una lista de las casillas **apagadas** de una rejilla de frente y larguero, común a todos los fondos (la rejilla clásica:
para cada frente, el mayor número de largueros de sus fondos). Su valor depende además de que el rack tenga la familia, que solo el catálogo
de productos sabe reconocer, como las medidas de una familia (ADR-0055). «Mostrar cotas en» es un solo número con una marca por vista; un
rack que nunca eligió vistas no guarda ninguno y dibuja cotas en todas.

## Decisión

1. **Un lugar nuevo, la casilla de la rejilla de seguridad** (`SafetyCell`): un frente y un larguero, contados desde 1, iguales en todos los
   fondos, como los guarda la familia. Se nombra «F3 · larguero 2». Existe cuando algún fondo tiene ese frente con ese larguero; una celda en
   el piso no tiene casilla.
2. **Un caso nuevo del destino de un vínculo**: el campo de un elemento **de una familia** (`FamilyPlace`). Primero se busca la familia, con
   las reglas de ADR-0055 (la primera selección de la familia gobierna; dos, o una pieza desconocida antes, la dejan sin decidir); después,
   la casilla. Sin la familia, el vínculo no tiene a qué aplicarse y lo dice. Es el cuarto caso de una unión cerrada, junto al rack, la
   familia y el elemento.
3. **El tope y la parrilla de cada casilla son sí/no** (ADR-0058): Sí cuando la casilla no está en la lista de apagadas. Escribir No la añade
   a la lista; Sí la quita. Cada casilla guarda su propio vínculo (ADR-0056 §6).
4. **Mientras una casilla esté vinculada**, la casilla de la celda y los botones «En todas las celdas» y «En ninguna» de la tarjeta **rehúsan**
   cambiarla, y dicen qué celda gobierna una variable. No cambian solo las libres.
5. **Lo que se quita se lleva sus vínculos** (ADR-0060 §4): cuando un frente queda con menos largueros (menos frentes, menos niveles o sin
   larguero a piso), los vínculos de las casillas que dejan de existir se van. Los vínculos siguen al número de la casilla, como las marcas.
6. **Cada vista de «Mostrar cotas en» es un sí/no del rack**: el vínculo de «Frontal» pone solo la marca de la frontal y conserva las demás y
   las que esta versión no conoce. Un rack sin vistas elegidas sigue sin ellas mientras las tres digan Sí.
7. **Lo que no cambia.** El formato del rack y del registro. El editor clásico no vincula estos campos (ADR-0052).

## Consecuencias

- Una versión anterior rechaza, sin dañarlo, un rack con uno de estos campos vinculado: no conoce la propiedad.
- Poner el larguero a piso en un frente cambia qué celda es su larguero 1; el vínculo se queda con el número de la casilla, como la marca.
- Quitar la familia en «Extremos y seguridad» se lleva los vínculos de sus casillas, como los de una medida de la familia (ADR-0055).
  «Editar seguridad…» no cambia ni quita una casilla vinculada: lo rehúsa y dice cuál. Un rack guardado cuyo vínculo de casilla no
  encuentra la familia dice que no tiene a qué aplicarse.
- Una plantilla de frente o de nivel (I-76) que pide otra cosa para una casilla vinculada no se aplica: el editor dice que una variable
  gobierna esa casilla y que hay que desvincularla o cambiar la plantilla. Si la variable dice lo mismo que la plantilla, las dos conviven.
- Solo el Selectivo.

## Alternativas descartadas

- **Un vínculo por celda de cada fondo.** El tope y la parrilla no se guardan por fondo: dos fondos con vínculos distintos en la misma casilla
  no tendrían qué dibujar.
- **Nombrar la casilla por el nivel de la matriz** («F3 · N2»). En dos fondos con distinto larguero a piso el mismo larguero es otro nivel, y
  el nombre diría una celda distinta en cada fondo.
- **Que «En todas las celdas» cambie solo las casillas libres.** El resultado dependería de qué casillas están vinculadas, y el botón ya no
  haría lo que dice.
- **Un solo vínculo para las tres vistas de las cotas.** Sería una elección de lista con ocho opciones, y no lo que la ventana enseña: tres
  casillas.
