# ADR-0067: Condiciones en las fórmulas

- **Estado:** aceptado (2026-12-17, por delegación del Owner: decisión 14 de «Acepto todo», en las [decisiones del Lote 15](../automation/decisions/I-74-L15.md) §5.
  El Owner puede corregirlo)
- **Fecha:** 2026-12-17
- **Decisores:** Owner del repositorio (que haya condiciones: «haz las variables de plantilla y condiciones en formula»); la sesión de I-74-L22 (Claude), la
  forma.
- **Iniciativa relacionada:** I-74-L22 — `feature/i74-l22-condiciones-en-formulas`
  ([contrato](../initiatives/I-74-L22-condiciones-en-formulas.md), [decisiones](../automation/decisions/I-74-L22.md)).
- **Extiende a:** ADR-0040 y su sucesor vigente [ADR-0043](0043-motor-expresiones-parametricas-causas-multiples-y-recuperacion-segura.md), cuya D7 dejó fuera `IF`, `AND`, `OR` y los comparadores «salvo nueva
  razón aprobada»: la orden del Owner es esa razón. También a [ADR-0058](0058-variables-si-no.md) (§1 y §3: una Sí/No no tenía fórmula, y un sí/no solo se vinculaba
  a una variable por su nombre) y a ADR-0060, que las había descartado. No reemplaza a ninguno.

## En pocas palabras

- **Hoy** una fórmula solo suma, resta, multiplica, divide y usa `MIN`, `MAX` y `ABS`.
- **Con esta decisión** también compara y elige: `=SI(ALTO > 200, 3, 2)` en una medida o en una cantidad, y `=ALTO > 200` en un Sí/No.
- **Lo que notará quien usa RackCad:** una variable Sí/No se marca como siempre, o se escribe su condición en el campo de debajo. Una versión anterior de
  RackCad no lee un dibujo con condiciones, y no lo daña.

## Contexto

- El motor calcula con un solo tipo de valor, un número. Una variable Sí/No se guarda como 1 o 0 (ADR-0058), y por eso no podía entrar en una fórmula: nada
  impedía multiplicarla por doce.
- Los dibujos que existen pueden tener variables que se llaman «Y», «O», «No» o «SI».

## Decisión

1. **Comparaciones.** `>`, `<`, `>=`, `<=`, `=` y `<>` entre dos cuentas. También se leen `≥`, `≤` y `≠`. Se calculan al final, después de sumas y restas. No
   se encadenan: en vez de `100 < ALTO < 200` se escribe `Y(100 < ALTO, ALTO < 200)`, y el mensaje lo dice.
2. **Cuatro funciones:** `SI(condición, valor si se cumple, valor si no)`, `Y(…)` y `O(…)` con dos o más condiciones, y `NO(…)`. Los nombres son en español, en
   mayúsculas o minúsculas, y `SÍ(` se lee `SI(`. **No quedan reservados**: «Y» sola sigue siendo la variable que se llama así, y solo «Y(» es la función. Ninguna
   fórmula de hoy cambia.
3. **Dos clases de resultado, número y condición,** que se comprueban al escribir la fórmula, no al calcularla. Una longitud y un número son números; una
   variable Sí/No es una condición. Las cuentas, `MIN`, `MAX`, `ABS` y los dos lados de una comparación piden números. `Y`, `O`, `NO` y el primer lugar de `SI`
   piden condiciones. Los dos valores de `SI` son de la misma clase, que es la de `SI`. Lo que no encaja se rehúsa con un texto que dice qué escribir. Una
   variable de lista o de texto sigue sin entrar en ninguna fórmula.
4. **Cómo se calcula.** Una condición vale 1 o 0. `SI` solo calcula el valor que elige, así que `SI(N > 0, L / N, 0)` no falla con N = 0. `Y` y `O` calculan todo
   lo suyo. Una variable sin valor deja sin valor a toda la fórmula, también si está en el lado que no se elige, y los ciclos se buscan en los dos lados. Dos
   números son iguales si su diferencia no pasa de 1e-9 veces el mayor (o de 1e-9, si son menores que 1): así `0.1 * 3 = 0.3` se cumple.
5. **Dónde va cada clase.** Un número: las variables de longitud y de número, las medidas y cantidades de cualquier rack, y la cantidad de una partida del BOM.
   Una condición: una variable Sí/No y los sí/no de cualquier rack. La inspección de un vínculo guardado comprueba lo mismo: una fórmula de la otra clase, que
   solo puede venir de un archivo editado a mano, no se dibuja, dice por qué y se puede reparar.
6. **Persistencia.** Nodos nuevos `gt`, `lt`, `ge`, `le`, `eq` y `ne`, y funciones nuevas `SI`, `Y`, `O` y `NO`, en la misma lista cerrada. No sube ninguna versión
   de documento, como en ADR-0060 y ADR-0065: una fórmula sin condiciones se escribe byte por byte como antes, y una versión anterior rechaza lo que no
   conoce. `≥`, `≤` y `≠` se guardan y se enseñan como `>=`, `<=` y `<>`.
7. **Solo en la ventana RackCad** (ADR-0052). El editor clásico enseña estas variables y no gana controles. Como comparte el motor, `SI` escrito en la fórmula de
   una longitud vale también ahí.

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| Reservar los nombres `SI`, `Y`, `O` y `NO` | Una variable «Y» de un dibujo de hoy dejaría de leerse, o sus fórmulas cambiarían de aspecto |
| Dejar que un Sí/No valga 1 o 0 en una cuenta | `REFUERZO * 12` es casi siempre un error. `SI(REFUERZO, 12, 0)` dice lo mismo y se entiende |
| Un tipo de valor nuevo dentro del cálculo | Toda la cadena (registro, vínculos, BOM) trabaja con números. La clase solo hace falta al escribir |
| Nombres en inglés (`IF`, `AND`) además de los españoles | Dos maneras de escribir lo mismo. Los mensajes dicen los nombres que hay |
| Palabras `Sí` y `No` como valores de una fórmula | Una condición ya los da: `=ALTO > 200`. Una variable puede llamarse «No» |

## Consecuencias

- Una versión anterior de RackCad no lee el registro de un dibujo que tenga una variable con condiciones: ninguna de sus variables, no solo esa. Tampoco abre
  un rack con una condición en un campo. No daña ninguno de los dos. Es la regla de cada cosa nueva (ADR-0058, ADR-0059).
- Un diseño de la biblioteca guarda sus condiciones por nombre (ADR-0057). Si en el dibujo donde se abre un nombre es de otra clase, se abre con sus números y
  el aviso dice por qué.
- Las listas y los textos siguen sin fórmula. Elegir un perfil o una etiqueta según una medida sigue siendo a mano.
