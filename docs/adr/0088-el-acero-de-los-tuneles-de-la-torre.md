# ADR-0088: El acero de los túneles de la torre son marcos rígidos y vigas de I-88, puestos por la torre

- **Estado:** propuesto. El Owner aprobó el prototipo de los túneles («Así está bien») y mandó programarlo («Empieza») el 2026-12-23 ([decisiones de I-79](../automation/decisions/I-79.md) §20)
- **Fecha:** 2026-12-23
- **Decisores:** Owner (definió las piezas y sus opciones, aprobó el prototipo y mandó programar); sesión de I-79 (redactó)
- **Iniciativa relacionada:** I-79, Lote 16, rama `feature/i79-l16-vigas-columnas-marcos`

## Contexto

Hasta el Lote 15 la torre guardaba solo el alto de la viga de cada túnel (`TunnelBeam` y `CrossTunnelBeam`) para dejarle su lugar; la viga no se dibujaba ni se contaba. El Owner pidió un módulo aparte de
columnas y vigas «que alimente esta sección», y ese módulo es I-88: la viga, la columna y el marco rígido, cada uno con su motor, su página y su plantilla ([ADR-0085](0085-la-viga-suelta-es-un-rack-del-dibujo.md),
[ADR-0086](0086-la-columna-suelta-es-un-rack-del-dibujo.md) y [ADR-0087](0087-un-marco-rigido-es-un-rack-del-dibujo.md)).

Con el prototipo el Owner fijó cómo van esas piezas en la torre: en el túnel central, marcos rígidos dentro del túnel o una viga sobre los postes de orilla; en un túnel transversal, marcos en cada fila de
postes y, donde se junta con el central, un marco de transferencia al que llegan las vigas del central; vigas separadoras entre marco y marco («normalmente se usan 3, esto debe de ser paramétrico»), al
centro, con placa soldada en la punta y barrenos en el alma; atiesadores donde caen los postes; y que el marco de transferencia pueda quedar más bajo «si así lo elijo, con un aviso». «Pero todo eso debe de
ser paramétrico, por eso es el motor de vigas». En el BOM, «debe de venir como marco rígido, en estructura».

## Decisión

1. **La torre no tiene un motor de acero propio.** Cada pieza la hace el motor de I-88: `SteelFrameParts` hace cada marco (sus columnas y su viga, con sus uniones) y `SteelBeamParts` cada viga suelta y cada
   separador. La torre solo decide dónde va cada uno, de qué largo y de qué alto, y qué barrenos y atiesadores lleva por estar ahí.
2. **Las piezas vienen de las plantillas del dibujo.** La torre elige plantillas de marco rígido y de viga de I-88 y guarda una copia de cada una (`PickTowerFrameChoice` y `PickTowerBeamChoice`: su id, su
   nombre y su contenido), así se dibuja y se cuenta sola. Cuando la plantilla cambia en el dibujo, la torre la toma con «Actualizar» o «Insertar», como pidió el Owner; mientras tanto la página lo dice.
3. **El acero es un dato de la torre** (`PickTowerRack.Steel`, `PickTowerSteel`), apagado en una torre nueva y en una de antes. Su documento se escribe solo cuando dice algo, así una torre de antes, abierta
   y actualizada sin cambios, escribe lo mismo. Un dato desconocido hace ilegible la torre, como en el resto de su documento.
4. **Lo que el acero decide se decide antes que todo lo demás** (`PickTowerSteelSizes`, entre el largo y la altura de las cabeceras): el alto de las vigas de los túneles es el de lo más hondo que debe
   respetar el alto libre (los marcos, con lo que sus uniones tienen debajo, y los de transferencia si no pueden quedar más bajos); con el ancho medido entre columnas, el ancho del túnel; y cuánto bajan las
   vigas del central que llegan al alma de un marco de transferencia, con los postes de encima (`PickTowerLayout.DropAt`). Así las cabeceras, los niveles y las cotas se calculan como antes.
5. **Dónde va cada pieza lo dice un plan** (`PickTowerSteelPlan`), como el piso de los pasillos: los marcos centrales en cada línea de postes, con las columnas junto a los postes de orilla; los transversales
   en cada fila de postes del lado del túnel; el de transferencia en la fila de orilla; en las líneas que se juntan, el marco central sin la columna de ese lado y su viga hasta el alma del de transferencia,
   o recortada al ras; los separadores a partes iguales. A cada pieza le pone los barrenos de lo que se le atornilla y los atiesadores bajo los postes, como grupos de barrenos y atiesadores de su viga: el
   motor de vigas los dibuja y los cuenta. Lo que no cabe es un error del plan, que no deja dibujar; lo que el Owner puede elegir así (el marco de transferencia más bajo) es un aviso.
6. **Se dibuja con el motor de vistas de I-88** (`SteelColumnViews`, con lo que queda detrás oculto): en el corte de cada frente, el marco de su línea, los separadores que corta y las vigas del túnel
   transversal que atraviesa; en la cara de cada lado, el marco de orilla de cada túnel transversal; y en la planta del piso, todo desde arriba, oculto, salvo las columnas cortadas y sus bases. Son líneas de
   la vista, en dos capas propias (`RACKCAD_TORRE_ACERO` y `RACKCAD_TORRE_ACERO_OCULTAS`, con el tipo de línea de las páginas de I-88), no bloques.
7. **En el BOM, cada marco es un «Marco rígido» en «Estructura»**, con las piezas de sus columnas y de su viga como las cuentan sus páginas; la viga sin columnas, una «Viga»; los separadores, «Separador de
   marco». Los iguales son un renglón.

## Consecuencias

- Una regla nueva de la viga, de la columna o del marco vale en la torre sin tocarla, y una pieza de la torre se ve y se cuenta igual que en su página.
- La torre depende del catálogo de secciones. Sin él, o sin una plantilla elegida, el plan lo dice y la torre no se dibuja.
- Las plantillas viven en el registro del dibujo: la página las lee con «Plantillas de dibujo», y una torre copiada a otro dibujo lleva las suyas.
- Las cotas, los niveles y las alturas de la torre no cambian de regla: el acero solo les da los números de los túneles que antes se escribían.
- Queda fuera de este ADR: las variables de los campos del acero y el cálculo de cargas de sus piezas.
