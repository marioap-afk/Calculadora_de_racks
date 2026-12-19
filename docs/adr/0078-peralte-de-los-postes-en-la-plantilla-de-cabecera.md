# ADR-0078: El peralte de los postes en una plantilla de cabecera, «El de cada rack» o «El de la plantilla»

- **Estado:** aceptado (2026-12-18, por delegación del Owner: decisión 14 de «Acepto todo», en las [decisiones del Lote 15](../automation/decisions/I-74-L15.md) §5.
  El Owner puede corregirlo)
- **Fecha:** 2026-12-18
- **Decisores:** Owner del repositorio (el pedido: «que en la plantilla de el peralte según el rack o según la plantilla, como en el alto, y si está según
  el rack, que el rack pueda usar variables»); la sesión de I-74-L25 (Claude), la forma.
- **Iniciativa relacionada:** I-74-L25 — `feature/i74-l25-peralte-en-plantilla-de-cabecera`
  ([contrato](../initiatives/I-74-L25-peralte-en-plantilla-de-cabecera.md), [decisiones](../automation/decisions/I-74-L25.md)).
- **Modifica a:** la regla de I-76 de que el peralte del poste es «de cada lugar» y nunca de la plantilla ([ADR-0061](0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md)), y la
  lista `OfThePlace` de [ADR-0066](0066-variables-en-las-plantillas-de-dibujo.md), que nunca dejaba una variable en el peralte de una plantilla. Las dos
  siguen valiendo para «El de cada rack», que es lo que tenía toda plantilla. No reemplaza a ninguno.

## En pocas palabras

- **Hoy** el peralte de los postes lo pone siempre cada rack. La plantilla lo dice («lo da cada rack») y no deja ponerle una variable.
- **Con esta decisión** la plantilla de cabecera elige, como ya elige el alto, entre **«El de cada rack»** (lo de siempre) y **«El de la plantilla»**. Con
  el de la plantilla, los postes que la usan llevan ese peralte, y en la plantilla se le puede poner un número o una variable. Con el de cada rack, el
  rack lo da y puede darlo con una variable.
- **Lo que notará quien usa RackCad:** en «Plantillas de dibujo», una opción nueva, «Peralte de los postes». Los dibujos de antes no cambian: toda
  plantilla guardada queda en «El de cada rack», byte por byte.

## Contexto

- I-76 (ADR-0061) hizo de la plantilla de cabecera una receta sin fondo ni peralte: los dos los pone cada lugar.
- El Lote 21 (ADR-0066) dio variables a las plantillas y dejó fuera el tipo, el fondo y el peralte (`OfThePlace`).
- El Owner vio que con una plantilla «nos quedamos sin variable para el peralte»: la plantilla no la acepta porque lo da el rack, y en su rack la
  variable no salía al escribir «=». Lo segundo era un fallo aparte, también de este lote: el Selectivo abierto no tomaba las variables que se crean
  después de abrirlo (decisiones §4).

## Decisión

1. **Un dato nuevo en la plantilla de cabecera, `OwnPostPeralte`.**
   - `false` es lo de siempre, «El de cada rack».
   - `true` es «El de la plantilla»: el peralte es el de su receta (`Cabecera.PostPeralte`).
   - Se guarda como `OwnPostPeralte: true` solo cuando es `true`. Una plantilla de antes se lee igual y se escribe igual, sin el campo.
2. **Solo en una plantilla formada.** En una estructural el peralte es el del canal que pone cada rack, y la opción no se puede elegir.
3. **Qué da a cada sistema.** La regla es una sola, `DrawingCabeceraTemplates.GivenPostPeralte`, que usan el resolvedor y los editores:
   - **Selectivo.** El peralte de una línea de postes es el de la plantilla con peralte propio que use su poste en el primer fondo, contando desde el
     frente. Manda sobre el peralte propio del poste y sobre el del rack. Una línea tiene un solo peralte en todos los fondos. Por eso el borrador
     rechaza que dos plantillas con peraltes propios distintos coincidan en una misma línea, y no escribe nada.
   - **Dinámico y Push Back.** La plantilla es de todo el rack y su peralte manda sobre el del rack, como una plantilla de alto fijo da su alto.
     - El peralte del rack no se borra: vuelve si el rack deja la plantilla.
     - Su variable sigue guardada y no manda mientras la plantilla lo da.
4. **La plantilla en cada sitio** (`ForPlace`) lleva su propio peralte con «El de la plantilla» y el del lugar con «El de cada rack».
5. **Versión.** El modo es parte de la versión de la plantilla (`SameVersion`), igual que el alto. Con «El de la plantilla», su peralte también. Con «El de
   cada rack», el peralte de la receta no cuenta, como antes.
6. **Variables de la plantilla.**
   - Con «El de la plantilla», el campo «Peralte» de «Modificar cabecera…» se abre y acepta un número o una variable (`CabeceraTemplateLinks.Takes`).
   - Con «El de cada rack» sigue cerrado, y la variable que tuviera la plantilla se quita al cambiar de opción, como la del alto con «El que calcula
     cada poste».
7. **Lo que dicen los editores.**
   - **Selectivo:** el campo «Pn: peralte propio» de un poste cuyo peralte da una plantilla queda de solo lectura, con «Lo da la plantilla «X».».
     «Peralte del poste» y «Todos los postes» dicen qué postes llevan el de su plantilla.
   - **Dinámico y Push Back:** «Peralte de poste» queda de solo lectura, con el mismo texto. Una variable de antes se puede desvincular, como en el
     campo del alto.
8. **«Dejar como está».** Si un poste deja la plantilla como cabecera propia, o sale de ella con «Propia, solo aquí», su línea conserva como peralte
   propio el de la plantilla, y el dibujo no cambia. Si el peralte propio de ese poste lo gobierna una variable, manda la variable.
9. **Fuera.** El editor clásico (ADR-0052) no gana la opción. Lee el resultado con el mismo resolvedor.

## Consecuencias

- Una plantilla puede fijar el peralte de los postes en todos los racks que la usan, con un número o con una variable.
- Toda plantilla guardada sigue en «El de cada rack». Los racks de antes dibujan y cuentan igual.
- Un cambio del peralte de la plantilla en «Plantillas de dibujo» llega a sus racks como cualquier otro cambio de la receta. En un Selectivo puede no
  entrar en una línea donde otro fondo usa una plantilla con otro peralte propio. Entonces ese rack lo rechaza con su motivo.
