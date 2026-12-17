# ADR-0068: La variable de una lista o de un sí/no se pide dentro de la lista: la opción «Variable…»

- **Estado:** aceptado (2026-12-17, por delegación del Owner: decisión 14 de «Acepto todo», en las [decisiones del Lote 15](../automation/decisions/I-74-L15.md) §5.
  El Owner puede corregirlo)
- **Fecha:** 2026-12-17
- **Decisores:** Owner del repositorio (la idea y el alcance: la opción dentro de la lista, «Listas y Sí/No»); la sesión de I-74-L23 (Claude), la forma.
- **Iniciativa relacionada:** I-74-L23 — `feature/i74-l23-variable-dentro-de-la-lista`
  ([contrato](../initiatives/I-74-L23-variable-dentro-de-la-lista.md), [decisiones](../automation/decisions/I-74-L23.md)).
- **Modifica a:** [ADR-0059](0059-variables-de-lista.md) §6, que decía que una lista vinculada no se cambia a mano. Cambia también dónde se enseña el campo
  de [ADR-0058](0058-variables-si-no.md), que iba al lado de cada casilla; su regla (§5) sigue igual. No reemplaza a ninguno.

## En pocas palabras

- **Hoy** cada lista y cada casilla Sí/No que puede seguir a una variable tiene a su lado un campo, «Variable de lista» o «Variable Sí/No», que se ve
  siempre. Desde que los seis sistemas tienen variables, son muchos.
- **Con esta decisión** cada lista tiene al final la opción «Variable…». Al elegirla aparece debajo el campo donde se escribe `=NOMBRE`. Cada casilla
  conserva su clic de siempre y tiene al lado o debajo un botón pequeño, «Variable…», que abre el campo. El campo solo se ve si se pide o si ya hay una variable.
- **Lo que notará quien usa RackCad:** menos campos. Una lista que sigue a una variable dice «Variable…», y debajo se ve cuál. Elegir otro valor en esa
  lista quita la variable y pone el valor. Los dibujos no cambian.

## Contexto

- ADR-0058 y ADR-0059 pusieron un campo al lado de cada casilla y de cada lista vinculable. Con los Lotes 16 a 20 llegaron a los seis sistemas, al inspector
  de seguridad y a las plantillas. El Owner: «se saturó de campos de "Variable de lista"».
- ADR-0059 §6 bloqueaba la lista vinculada: para elegir otro valor había que pulsar antes «Desvincular».
- Una lista solo acepta una variable de su misma lista (ADR-0059 §4). Una casilla acepta una variable Sí/No o una condición (ADR-0067).

## Decisión

1. **La opción «Variable…».** Cada lista que puede seguir a una variable la tiene al final. Elegirla enseña el campo debajo, ya con «=», y no cambia nada:
   el rack conserva su valor hasta que se confirma una variable, y el campo lo dice. Sin nada confirmado, el mismo valor de antes, otra opción, «Cancelar» o
   Esc lo cierran. Salir del campo con solo «=» no deja nada pendiente.
2. **Una lista que sigue a una variable** enseña «Variable…». Debajo está el campo con el nombre de la variable y, en su texto, el valor que da.
3. **Otro valor elegido en esa lista** quita la variable y escribe el valor, en un paso. Esto cambia ADR-0059 §6. Si el rack no admite ese valor, la
   variable vuelve y la lista dice por qué. Elegir el mismo valor que da la variable también la quita, y lo conserva. «Desvincular» sigue debajo y hace lo
   de siempre.
4. **Una variable no quita una familia de seguridad** (ADR-0059 §6). «Sin variante» se rehúsa mientras una variable da la variante, y el mensaje pide pulsar
   antes «Desvincular». Otra variante sí se elige, y quita la variable.
5. **Varios elementos a la vez, y solo algunos siguen a una variable** (o siguen a variables distintas): la lista enseña «Variable…» y no se cambia. Dice:
   «Algunos siguen una variable. «Desvincular» los deja con el valor que tienen, y entonces se elige aquí.»
6. **Las casillas Sí/No.** La casilla se queda, con un clic como siempre. Junto a ella, el botón «Variable…» abre el campo, que acepta una variable Sí/No o una
   condición. Con una variable, la casilla enseña su valor y no se cambia a mano (ADR-0058 §5); «Desvincular» la devuelve.
7. **Una lista que ahora no se puede cambiar, pero que sí puede seguir a una variable,** tiene debajo el botón «Variable…»: es la única manera de pedir el
   campo.
8. **Los números no cambian.** Su variable se escribe en su propia casilla, que se ve siempre.
9. **Dónde.** En los seis sistemas de la ventana RackCad (Selectivo, Dinámico, Push Back, Cantiléver, cama suelta y cabecera suelta), en el inspector de
   seguridad y en «Plantillas». Donde una lista o un sí/no no tiene su control al lado, como en «Plantillas», el campo enseña su nombre y el botón
   «Variable…». El editor clásico no cambia (ADR-0052).
10. **Lo guardado no cambia.** El mismo formato y los mismos vínculos: solo cambia la ventana. Un dibujo hecho con la versión anterior se abre igual, y al
    revés.

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| Dejar el campo al lado, plegado en un botón | Seguirían dos controles por lista. El Owner pidió la opción dentro de la lista |
| Que «Variable…» abra una ventana aparte | Una ventana más. El campo debajo enseña el valor y los errores donde se miran |
| Seguir bloqueando la lista vinculada (ADR-0059 §6) | Con la opción dentro de la lista, se espera poder elegir otra. Bloquearla obliga a buscar «Desvincular» |
| Convertir las casillas en listas Sí / No / Variable… | Marcar una casilla dejaría de ser un clic |
| Quitar «Desvincular» debajo de una lista | Es el botón de siempre y conserva el valor sin buscarlo en la lista |

## Consecuencias

- Las ventanas tienen menos controles: el campo aparece solo donde se usa.
- Una lista vinculada se cambia a mano, y eso quita su variable (cambia ADR-0059 §6). La guía de validación cambia en los casos de «Variable de lista».
- En la cabecera suelta, otra plantilla elegida a mano pregunta antes de regenerar, como siempre. Si se responde «no», la variable vuelve.
- Un lector de pantalla llama al botón «Variable de» y el nombre del campo.
