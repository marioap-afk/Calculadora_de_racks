# ADR-0070: Las variables de una plantilla de frente o de nivel se escriben en su tabla

- **Estado:** aceptado (2026-12-18, por delegación del Owner: decisión 14 de «Acepto todo», en las [decisiones del Lote 15](../automation/decisions/I-74-L15.md) §5.
  El Owner puede corregirlo)
- **Fecha:** 2026-12-18
- **Decisores:** Owner del repositorio (la idea y el boceto: «no encuentro sentido a que haya básicamente dos formularios de la misma plantilla»); la
  sesión de I-74-L24 (Claude), la forma.
- **Iniciativa relacionada:** I-74-L24 — `feature/i74-l24-variables-en-tabla-de-plantillas`
  ([contrato](../initiatives/I-74-L24-variables-en-la-tabla-de-plantillas.md), [decisiones](../automation/decisions/I-74-L24.md)).
- **Modifica a:** la pantalla de [ADR-0066](0066-variables-en-las-plantillas-de-dibujo.md): la sección «Variables y fórmulas» del Lote 21
  ([contrato](../initiatives/I-74-L21-variables-en-plantillas.md) §3.2). Lo guardado de ADR-0066 no cambia. Aplica a la tabla la opción «Variable…» de
  [ADR-0068](0068-variable-dentro-de-la-lista.md). No reemplaza a ninguno.

## En pocas palabras

- **Hoy** una plantilla de frente o de nivel tiene dos formularios: la tabla de niveles, con números, y aparte la sección «Variables y fórmulas», que
  repite los mismos campos y es la única que acepta variables.
- **Con esta decisión** hay una sola tabla. Una casilla de número acepta «=» y una variable o una fórmula; una lista trae «Variable…» al final. Un primer
  renglón, «Todos», escribe en todos los niveles a la vez.
- **Lo que notará quien usa RackCad:** un solo formulario por plantilla. Los dibujos no cambian: lo que se guarda es lo mismo, byte por byte.

## Contexto

- El Lote 21 (ADR-0066) dio variables a las plantillas. La tabla de niveles venía de I-76 con cajas simples, y el campo con variable no cabía en sus celdas.
  Tampoco había lugar para «todos los niveles a la vez». Por eso las variables fueron a una sección aparte.
- El Lote 23 (ADR-0068) puso la variable de una lista dentro de la lista, con la opción «Variable…».
- Al validar los Lotes 21 a 23, el Owner vio un boceto con las variables dentro de la tabla y pidió hacerlo después de integrar.

## Decisión

1. **Una sola tabla.** Se quita la sección «Variables y fórmulas».
2. **Números.** Frente, Alto, Tarimas, Largo y Claro aceptan en su casilla un número, o «=» y una variable o una fórmula, como en un rack. Un texto que la
   casilla no acepta se queda escrito, con su motivo debajo, y detiene «Guardar» hasta que se corrige o se deshace con Esc, como en cualquier campo con
   variable. Sin las variables del dibujo (§8), la caja de siempre lo rechaza y conserva su valor, como antes.
3. **Listas.** Larguero, Trasero, Peralte, Parrilla y Tope traen «Variable…» al final (ADR-0068). El campo de la variable aparece en la línea de debajo.
4. **La línea de debajo de cada renglón** dice, por columna, lo que gobierna la casilla: su fórmula, «En vigor: …» y «Desvincular»; el campo de una lista
   que sigue o pide una variable; los avisos; y por qué no se tomó un valor.
5. **«Todos».** Con dos niveles o más, el primer renglón es «Todos». Lo que se escribe o se elige en él va a todos los niveles: un número o una variable.
   - Si todos los niveles tienen el mismo valor, y la misma variable o ninguna, «Todos» lo enseña y los niveles lo enseñan en gris. Su línea no lo repite:
     lo dice la de «Todos».
   - Si difieren, la casilla de «Todos» dice «varía», y cada nivel enseña lo suyo.
   - Una casilla de un nivel cambia solo ese nivel.
   - Parrilla y Tope de «Todos» enseñan lo que tienen los niveles con larguero, y escriben en todos los niveles, también en el N1 de un frente sin
     larguero a piso, como escribía la sección. Si después se pone el larguero a piso, el N1 ya lo tiene.
   - Peralte de «Todos» ofrece los peraltes que admiten los largueros de todos los niveles.
6. **Arriba de la tabla,** en una plantilla de frente: «Niveles» y «Elevación del larguero a piso» aceptan «=», y «Larguero a piso» tiene su botón
   «Variable…» (ADR-0068 §6).
7. **La plantilla de nivel** es la misma tabla, con un solo renglón: sin «Todos», sin «Niveles» y sin «Larguero a piso».
8. **Sin las variables del dibujo** (no se pudieron leer), la tabla es la de siempre, con cajas simples. Lo que ya da una variable se enseña y no se cambia,
   y el renglón dice por qué. «Todos» no escribe sobre un nivel al que se lo da una variable.
9. **Lo guardado no cambia.** El registro de plantillas, sus vínculos (`Vinculos`) y los racks se escriben igual que con la sección: la misma edición, hecha
   antes en la sección y ahora en la tabla, da los mismos bytes. Una prueba lo compara con lo que escribía `main` (`bc4b0e80`).
10. **El editor clásico no cambia** (ADR-0052).

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| Dejar la sección y quitar solo los campos repetidos | Seguirían dos formularios. El Owner pidió uno |
| Que un nivel «herede» de «Todos» lo que no tiene escrito | Sería un dato nuevo en lo guardado. «Todos» solo escribe en los niveles, como la sección |
| «Todos» siempre, también con un solo nivel | Repetiría el único renglón |
| Poner «En vigor» dentro de la casilla | No cabe en las columnas de la tabla. Debajo del renglón se lee junto al resto |
| Un texto no válido que vuelve solo al valor de antes, sin detener «Guardar» | Así eran las cajas simples. Un campo con variable conserva lo escrito en toda la ventana RackCad |

## Consecuencias

- Una plantilla de frente o de nivel tiene un solo formulario, con las variables donde está el dato.
- «Añadir nivel» copia los números del nivel de arriba, no su variable, como antes. Si esa columna sigue a una variable, «Todos» dice «varía» hasta que se
  escribe en él.
- Un texto no válido en una casilla detiene «Guardar»; antes la caja simple lo rechazaba y conservaba el valor.
- La guía de validación de los Lotes 21 a 23 que usaba la sección cambia por la tabla.
