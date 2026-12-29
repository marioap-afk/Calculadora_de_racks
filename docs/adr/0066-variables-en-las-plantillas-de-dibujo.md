# ADR-0066: Variables en las plantillas de dibujo

- **Estado:** aceptado (2026-12-17, por delegación del Owner: decisión 14 de «Acepto todo», en las [decisiones del Lote 15](../automation/decisions/I-74-L15.md) §5.
  El Owner puede corregirlo)
- **Fecha:** 2026-12-17
- **Decisores:** Owner del repositorio (que las plantillas tengan variables: «haz las variables de plantilla y condiciones en formula»); la sesión de
  I-74-L21 (Claude), la forma.
- **Iniciativa relacionada:** I-74-L21 — `feature/i74-l21-variables-en-plantillas`
  ([contrato](../initiatives/I-74-L21-variables-en-plantillas.md), [decisiones](../automation/decisions/I-74-L21.md)).
- **Complementa a:** [ADR-0061](0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md) (plantillas de dibujo) y
  [ADR-0064](0064-variables-en-dinamico-y-push-back.md) (un catálogo de campos por sistema). No reemplaza a ninguno.

## En pocas palabras

- **Hoy** una plantilla de cabecera, de frente o de nivel guarda números escritos a mano.
- **Con esta decisión** un campo de la plantilla puede seguir a una variable o a una fórmula. Al cambiar la variable cambian la plantilla y todos los racks
  que la usan, en una sola orden y con un solo «U».

## Contexto

- Una plantilla vive en el registro del dibujo, y cada rack lleva su propia copia (ADR-0061): el rack se abre y se dibuja sin el registro.
- Cada lector de una plantilla, dentro de un rack o en la página «Plantillas», lee números. Son muchos, en tres sistemas.
- Lo que gobierna un campo de un rack está en el rack (ADR-0064). Lo que da una plantilla al rack no se puede vincular en él.

## Decisión

1. **Los vínculos están en el registro del dibujo, al lado de la plantilla y no dentro.** Es un mapa opcional, `Vinculos`, por identificador de plantilla y
   campo. La plantilla guarda el número que su variable da ahora. Un registro sin vínculos se escribe byte por byte como antes.
2. **La copia que lleva cada rack tiene solo números.** Ni el rack, ni la biblioteca, ni otro dibujo saben que la plantilla sigue a una variable.
3. **Qué se puede vincular es todo lo que da la plantilla.** De una cabecera, los campos de la cabecera suelta, menos el tipo, la profundidad y el peralte del
   poste, que los pone cada rack, y menos el alto cuando cada poste usa el suyo. De un frente, sus niveles, el larguero a piso y su elevación. De cada nivel,
   los diez campos de su celda. Con los mismos tipos, límites y reglas que el mismo campo en un rack.
4. **Guardar escribe los números de ese momento.** Si las variables del dibujo dan otros que los que la página enseñó, se rehúsa y se pide volver a leer.
5. **Cambiar la variable lleva consigo la plantilla y sus racks, o no cambia nada.** Se actualizan los racks que la tenían como estaba en el dibujo. Uno con otra
   versión conserva la suya, y la página «Plantillas» lo dice, como ya pasaba. Si un rack no puede tomar el valor nuevo, se rehúsa todo con su nombre.
6. **Eliminar la variable sigue la regla de los racks.** «Eliminar» no se ofrece si una plantilla la sigue. «Desvincular todos y eliminar…» deja en la plantilla el
   número de ahora. Dentro de una fórmula no hay número que conservar, y hay que cambiarla antes.
7. **Quien no sabe de plantillas no las deja atrás.** Una orden que cambia variables sin escribir las plantillas (la ventana clásica) se rehúsa si alguna quedaría
   con otro valor, y dice dónde hacerlo (ADR-0052).
8. **Un vínculo que esta versión no conoce se conserva como está**, y la plantilla dice que sus variables no dan un valor. Una fórmula que no se puede leer deja
   el registro sin leer, y nunca se escribe encima.

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| Guardar los vínculos dentro de la plantilla, y que cada rack los evalúe | Dos autoridades para el mismo número. En otro dibujo o en la biblioteca la variable no existe |
| Que la plantilla cambie solo al guardarla otra vez | Tras cambiar una variable habría racks nuevos y plantillas viejas en el mismo dibujo |
| Actualizar la plantilla y dejar los racks para después | El dibujo quedaría a medias, y el usuario tendría que recordarlo |
| Permitir vincular en el rack lo que da su plantilla | El rack dejaría de seguir a la plantilla sin decirlo |

## Consecuencias

- Una versión anterior de RackCad lee la plantilla con sus números y conserva el mapa. Si cambia un número que tenía vínculo, la página «Plantillas» avisa de que
  las variables dan otro valor.
- Cambiar una variable puede redibujar muchos racks: todos los que usan la plantilla. La página «Variables» los nombra antes de escribir.
- Que un rack no pueda tomar el valor nuevo se sabe al escribir, no mientras se escribe el borrador.

## Notas posteriores

**2026-12-29 — nota aprobada por el Owner. El registro sigue aceptado.**

**Los vínculos de una plantilla que no se puede leer se conservan con ella (H264).** Mientras siga así, no se elimina una variable que
esos vínculos nombren. Cambiar una variable sí se permite, con aviso de que esa plantilla no toma el valor nuevo si la sigue; las demás
sí lo toman. **Es una excepción al punto 5** («lleva consigo la plantilla y sus racks, o no cambia nada»). Los vínculos que no se pueden
leer siguen dejando el registro completo sin leer (punto 8).
