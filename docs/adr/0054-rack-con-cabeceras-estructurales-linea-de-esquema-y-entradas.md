# ADR-0054: Un rack con cabeceras estructurales vive en una línea de esquema propia; las entradas que no lo conocen lo rechazan o avisan

- **Estado:** aceptado
- **Fecha:** 2026-12-03 (redacción y aceptación). Revisado ese mismo día con la enmienda A-8, antes de aceptarse.
- **Decisores:** Owner del repositorio (**acepta**, 2026-12-03, en el chat: «Sí, lo acepto», a la pregunta «¿Aceptas ADR-0054 con
  la revisión de "un solo tipo de cabecera por rack"?»; [decisiones §23](../automation/decisions/I-72.md)). Redactado por la sesión
  de I-72 (Claude) por orden del Owner («Aplícalas tú», [decisiones §21](../automation/decisions/I-72.md)) y revisado por la misma
  sesión tras su respuesta del [§22](../automation/decisions/I-72.md).
- **Iniciativa relacionada:** I-72 — `feature/cabecera-estructural-atornillada`
  ([contrato](../initiatives/I-72-cabecera-estructural-atornillada.md), enmiendas [A-6](../initiatives/I-72-A-6.md),
  [A-7](../initiatives/I-72-A-7.md) y [A-8](../initiatives/I-72-A-8.md)).
- **Extiende a:** [ADR-0053](0053-cabecera-estructural-construccion-catalogo-y-frontera-de-persistencia.md), decisiones 2, 4 y 6.
  No lo reemplaza: todo lo que ADR-0053 dice de la cabecera suelta sigue igual.

> ADR-0053 se aceptó con la estructural **solo como cabecera suelta**. La enmienda A-6, autorizada por el Owner
> ([decisiones §§17 y 20](../automation/decisions/I-72.md)), la llevó a Selectivo, Dinámico y Push Back sin un ADR que ampliara las
> tres decisiones que eso toca. Este ADR es esa ampliación. Mientras esté `propuesto`, el código de A-7 y A-8 lo implementa pero
> la rama no puede declararse Candidato.

> **Revisión del 2026-12-03 (A-8).** A la pregunta de si aceptaba este ADR, el Owner respondió: «Podemos simplificar esta
> implementación solo usando un tipo de cabecera por sistema, no mezclar entre formada y estructural»
> ([decisiones §22](../automation/decisions/I-72.md)). El ADR se revisó sin haber sido aceptado: cambian la primera frase del
> contexto y la decisión 1, y se añaden la decisión 7, una alternativa y sus consecuencias. La redacción anterior está en el
> commit `117a7a44`.

## Contexto

Con A-6, un rack declaraba un tipo de cabecera predeterminado y excepciones por cabecera. Desde A-8, un rack declara un solo tipo
y todas sus cabeceras son de ese tipo. Para distinguir un rack estructural, A-6 añadió un campo opcional (`CabeceraVersion`) junto
a las cabeceras y dejó `SchemaVersion` como estaba. La revisión del 2026-12-03 midió cinco hechos:

1. **Un campo opcional no falla cerrado.** Una compilación que no lo conoce lo ignora —los campos desconocidos se conservan, no se
   validan— y lee el rack como formado: lo dibuja, lo cuenta y lo vuelve a guardar sin sus cabeceras estructurales. Es el mismo
   defecto que ADR-0053 descartó para la cabecera suelta (hallazgo AR-01), con un agravante: aquí nadie valida el campo.
2. **`main` ya valida dos versiones en estos diseños.** La del documento del Selectivo (I-47) y la del envoltorio
   `RackProjectDocument`, que es la que llevan Dinámico y Push Back. Un diseño por encima del techo de lectura se rechaza con el
   mensaje de `SchemaGuard`: «… fue creado con una versión más nueva de RackCad (esquema X); actualiza la aplicación para abrirlo.»
   El techo de `main` (`a0e12832`) es `2.0` en ambas.
3. **RACKEDITAR abre el editor clásico** de los tres sistemas. El editor clásico es legacy
   ([ADR-0052](0052-editor-clasico-legacy-ventana-rackcad-soportada.md)), no conoce la cabecera estructural y guardaría el rack como
   formado.
4. **La biblioteca de diseños es un archivo que leen los dos editores**, el clásico y la ventana RackCad.
5. **La puerta de salida no era única para los sistemas.** Los handlers de Selectivo y Dinámico no la consultaban; la composición
   detectaba un rack estructural buscando un texto dentro del JSON y mostraba como motivo cualquier excepción de operación inválida,
   incluidos mensajes internos.

Además, A-6 carga el separador estructural en una lista propia del catálogo, y la decisión 2 de ADR-0053 dice que `ESTRUCTURAL` en
una fila SEPARADOR no se carga.

## Decisión

1. **Un rack con cabeceras estructurales cambia de línea de esquema.** Un diseño de Selectivo, Dinámico o Push Back cuyo rack es
   de cabeceras estructurales se escribe en la línea **`3.0`** de la versión que una compilación anterior **ya valida**: la del
   documento del Selectivo, y la del envoltorio para Dinámico y Push Back. No existe ningún marcador opcional.
   - El escritor decide por contenido: basta cualquier cabecera estructural que el diseño lleve.
   - Se entra por contenido y no se sale: un rack que deja de llevar cabeceras estructurales conserva su línea, como ya ocurre con
     la línea `2.0` de I-47.
   - Un rack formado que nunca llevó una estructural conserva la línea que tenía y se reescribe idéntico.
   - Por debajo de la línea, el contenido estructural se rechaza con su motivo. Nunca se lee como formado.
   - Una versión mayor por encima de `3` se sigue rechazando.

2. **La cabecera suelta no cambia.** Sigue en la ranura `StructuralHeader` con el envoltorio en su versión (decisión 4 de ADR-0053).
   La frase «`SchemaVersion` no cambia en ningún nivel» de esa decisión queda limitada a la cabecera suelta.

3. **Las entradas que no conocen la estructural la rechazan o avisan; ninguna la degrada.**
   - **RACKEDITAR.** Los handlers de Selectivo, Dinámico y Push Back no abren el editor clásico sobre un rack que lleva cabeceras
     estructurales: escriben un aviso que remite a la ventana RackCad y terminan. Se decide por contenido, no por línea: un rack que
     volvió a ser formado se abre como antes. El editor clásico no se modifica.
   - **Biblioteca de diseños.** No guarda ni carga un rack con cabeceras estructurales; lo dice con su motivo. Ese rack vive en el
     dibujo.
   - **Lector de vocabulario cerrado de AUTH-13.** Admite el envoltorio `3.0`, y las cabeceras estructurales anidadas solo en esa
     línea.

4. **La puerta de salida es una sola también para los sistemas.** Extiende la decisión 6 de ADR-0053 (y con ella la 5 de ADR-0049) de
   `cabecera` a Selectivo, Dinámico y Push Back.
   - `RackOutputVerdict` sigue siendo la única composición y los cuatro handlers delegan en ella.
   - Un Selectivo o un Dinámico por debajo de la línea estructural sigue en `Allow` sin leer nada, como en D-27.
   - En la línea, el rack se resuelve: `Deny` **solo** con un motivo de salida tipado (`RackOutputBlockedException`); catálogo no
     disponible, diseño ilegible o cualquier otra excepción es `Undetermined`.
   - El rack estructural se reconoce por la versión de esquema de la raíz del diseño, no por un texto dentro del JSON.

5. **El separador estructural tiene lista propia en el catálogo.** Extiende la decisión 2 de ADR-0053: `ESTRUCTURAL` en una fila de
   rol SEPARADOR carga en `StructuralSpacerProfiles` y nunca entra en `SpacerProfiles`. `ESTRUCTURAL` en una fila LARGUERO sigue sin
   cargarse y es error del validador.

6. **Las plantillas estructurales viajan con el catálogo.** `RackCatalog.StructuralHeaderTemplates` se carga con la carpeta, bajo la
   misma caché que el resto. Un sistema resuelve su cabecera estructural con el catálogo que recibe; ningún cálculo lee el archivo
   de plantillas por su cuenta.

7. **Un rack usa un solo tipo de cabecera.** Un rack de Selectivo, Dinámico o Push Back es de cabeceras formadas o de cabeceras
   estructurales atornilladas, y sus cabeceras personalizadas son de ese tipo.
   - La regla tiene una sola autoridad (`RackHeaderType`) y la preguntan los resolvedores de los tres sistemas: un diseño que
     mezcla los dos tipos no se resuelve.
   - Un diseño guardado que mezcla no se lee, con su motivo. Para la puerta de salida es un diseño ilegible: `Undetermined`.
   - Ningún editor de rack ofrece un tipo por línea, por cabecera ni por poste. El cambio de tipo de un rack que tiene cabeceras
     personalizadas se rechaza con un motivo que dice qué hacer.
   - El separador une postes del mismo tipo: formado con formado, o CPS con CPS.
   - La cabecera suelta no es un rack y conserva su tipo propio (decisión 2).

## Alternativas consideradas

- **El marcador opcional de A-6.** No falla cerrado (hecho 1).
- **Promover la versión de la cabecera anidada.** Nadie la valida: es AR-01 de ADR-0053.
- **Una ranura nueva en el envoltorio, como la cabecera suelta.** Sirve para Dinámico y Push Back, pero el Selectivo guarda su
  propio documento en el dibujo, sin envoltorio; habría dos mecanismos para lo mismo. La versión ya la validan las tres lecturas y
  I-47 dejó el precedente de una línea que se alcanza por contenido.
- **Dejar que el editor clásico abra el rack y avisar al guardar.** El rack ya se habría mostrado como formado, y el editor clásico
  no se modifica.
- **Admitir estructurales en la biblioteca.** Los editores clásicos leen los mismos archivos y los guardarían como formados. Queda
  para cuando la biblioteca tenga una entrada propia.
- **Negar la salida con cualquier excepción.** Convierte un error de programa en un motivo que el usuario lee como regla.
- **Mezclar los dos tipos dentro de un rack, como hizo A-6.** Pedía una unión Omega–CPS sin montaje definido, una regla de
  larguero por frente y un selector de tipo por línea en cada editor. El Owner pidió no mezclar
  ([decisiones §22](../automation/decisions/I-72.md)).

## Consecuencias

- Positivas:
  - Una compilación anterior rechaza un rack estructural con un mensaje que ya existe y que le dice qué hacer.
  - Una sola regla de versión para los tres sistemas, en un solo lugar (`StructuralSystemSchema`).
  - Un rack formado no cambia ni un byte.
  - Un motivo que bloquea la salida es siempre un motivo escrito como tal.
  - Con un solo tipo por rack desaparecen la unión Omega–CPS, que no tenía montaje definido, y la regla de larguero por frente.
- Negativas / costos aceptados:
  - La línea no se abandona: un rack que fue estructural no vuelve a abrirse en una compilación anterior aunque regrese a formado.
  - Un rack con cabeceras estructurales no se puede guardar en la biblioteca de diseños ni cargar desde ella.
  - RACKEDITAR no edita esos racks: avisa. Se editan desde la ventana RackCad.
  - Un rack no combina cabeceras formadas y estructurales.
  - Para cambiar el tipo de un rack que tiene cabeceras personalizadas, antes hay que devolverlas a la calculada.
  - `3.0` deja de ser «una versión futura» en las pruebas de I-11 e I-47; la siguiente función que deba fallar cerrado sobre estos
    documentos usará `4.0`.
- A vigilar:
  - Los diseños guardados con las compilaciones de A-6 (marcador opcional, `SchemaVersion` sin promover) no se migran: el Owner
    confirmó que eran solo de prueba ([decisiones §21](../automation/decisions/I-72.md)). Con A-7 se rechazan con su motivo.
  - Los diseños que mezclan los dos tipos, guardados con las compilaciones de A-6 y A-7, tampoco se migran: no se leen
    ([decisiones §22](../automation/decisions/I-72.md)).
  - Al aceptarse este ADR, ADR-0053 recibe una nota posterior fechada con el enlace.

## Referencias

- [ADR-0053](0053-cabecera-estructural-construccion-catalogo-y-frontera-de-persistencia.md), decisiones 2, 4 y 6, y su alternativa
  AR-01.
- [ADR-0049](0049-parametros-calculados-namespace-rack-y-resumen-de-proyecto.md), decisiones 4 y 5 (D-26 y D-27).
- [ADR-0052](0052-editor-clasico-legacy-ventana-rackcad-soportada.md): el editor clásico es legacy y no se modifica.
- I-47 (línea `2.0` del Selectivo, alcanzada por contenido) e I-11 (una versión menor más alta de la misma línea no se rebaja).
- [Enmienda A-7](../initiatives/I-72-A-7.md) y [evidencia §41](../automation/evidence/I-72-evidence.md).
- [Enmienda A-8](../initiatives/I-72-A-8.md) y [evidencia §42](../automation/evidence/I-72-evidence.md).
