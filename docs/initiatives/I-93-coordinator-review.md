# I-93 — Revisión del Discovery por la sesión coordinadora

- **Quién:** MG-04, Coordinator de I-93. `SAME-SESSION ROLE`: la misma sesión investigó y revisa. Revisor igual a autor: **sí**. No sustituye la revisión de MG-R1.
- **Qué:** [I-93-discovery.md](I-93-discovery.md), DC-01 a DC-09 y las nueve expansiones, sobre la base `2e47ceeccd203490d5af4d57b7bacbdb2660da67`.
- **Fecha:** 2026-12-25.
- **Resultado:** Discovery completo. Ninguna contradicción de clase A abierta. Se puede diseñar.

## 1. DC-01 a DC-09

| ID | Completo | Observación |
|---|---|---|
| DC-01 | Sí | El caso 6 en (8, 16, 32) está reproducido en el motor, no solo calculado. Lo que haga Windows queda como `UNKNOWN` y se cierra allí |
| DC-02 | Sí | Un dueño por regla. Un solo plan |
| DC-03 | Sí | El lote no lee ni escribe documentos de RackCad |
| DC-04 | Sí | El visor entra por funciones públicas que ya existen |
| DC-05 | Sí, con un hueco declarado | La búsqueda es por nombre de tipo. Basta, porque el lote no cambia ningún contrato |
| DC-06 | Sí | El hueco principal está medido: ninguna prueba de hoy mira líneas repetidas en la isométrica ni en piezas colocadas |
| DC-07 | Sí | Solo `docs/ROADMAP.md` se comparte con otras ramas |
| DC-08 | Sí | Sin entrada en FOUNDATIONS. Verificado contra ADR, código y pruebas |
| DC-09 | Sí | Ningún M activado ni en `UNKNOWN` |

## 2. Expansiones autorizadas

| ID | Disparador | Pregunta | Área | Criterio de salida | Estado |
|---|---|---|---|---|---|
| EXP-01 | Dos ADR aceptados contradicen al código | ¿Usa el lote algo de lo contradicho? | Constructor del ángulo y unión de líneas | Clase A o B, con evidencia | Cerrada |
| EXP-08 | El visor enseña un defecto que ya existía | ¿En qué dibujos de la página aparece? | Los dibujos que la página puede enseñar | Lista cerrada y cómo se dice | Cerrada |
| EXP-09 | M-08 en duda | ¿El visor contradice ADR-0023 §6 o la decisión 23 de I-36D? | Esas dos normas y el permiso del Owner | M-08 activado o no | Cerrada |

**Negativos.** Se aceptan los de EXP-02 a EXP-07 con su motivo.

**¿Cuál debió activarse y no se activó?** La que más se acerca es EXP-04, por Cantilever: coloca piezas y podría sufrir la línea repetida. No se abre porque el lote no cambia ese contrato ni
usa sus dibujos. La duda se anota para quien corrija el motor. EXP-05 tampoco: la prueba que falta es justo la que escribe este lote.

## 3. Clase de las dos contradicciones

Es la confirmación por escrito que piden la observación L1-5 y el apartado 5.1 de la segunda revisión de MG-R1.

**C-1, punta del ángulo: clase B. Confirmada.** Los casos 3, 5 y 6 piden `Simplified`. Con ese nivel el motor no calcula el filete ni la punta y devuelve seis esquinas vivas
(`AngleSectionGeometryBuilder.cs:85-108`, `:150`). Lo vi en su salida: seis esquinas y ningún aviso de punta. El catálogo queda fuera. Ninguna pieza del lote pasa por la regla contradicha.

**C-2, línea repetida: clase B. Confirmada, solo con el caso 6 en el origen (8, 16, 32).** En los 24 dibujos que se comparan con la tabla, el motor entrega 147 trazos de 147, sin largo repetido.
La única pareja de esquinas que comparte recta sale idéntica, y el resultado aguanta pequeñas variaciones del último decimal. Ningún veredicto del lote depende de ella.

Lo que pesé antes de decidir, porque la duda cuenta como clase A:

- **La página sí enseña la línea repetida** en cuatro dibujos sin tabla. No cambia lo que se ve ni decide nada: la página muestra el largo repetido y dice que es un defecto conocido.
- **El origen no lo garantiza por diseño.** Por eso la comparación no lleva excepciones. Si la línea reaparece en uno de los 24 dibujos, en Linux o en Windows, da rojo, esta clasificación deja de
  valer y el trabajo se detiene.
- **El defecto sigue en el motor.** Está anotado en [ideas futuras](../ideas-futuras.md), con el origen anterior como caso para reproducirlo. No se corrige aquí.

MG-R1 confirmó la clase B de las dos en su segunda revisión, la segunda con esta misma condición. Falta que lo ratifique sobre este Discovery.

## 4. Agrupación y tipo

- **Agrupación.** Una iniciativa y una unidad. El lote da un resultado que el Owner aprueba por sí solo, se revierte por separado y sirve aunque los lotes 2 y 3 no se hagan.
- **Tipo: EXTENSION.** Sube si aparece la necesidad de cambiar `src/`, un ADR o un contrato.
- **Autoridad:** el alcance, los verbos, el permiso del visor y las prohibiciones salen de la [decisión del Owner](../automation/decisions/I-93.md). Esta revisión no los amplía.

## 5. Propuestas de MG-R1 que me tocaba revisar

MG-R1 pidió que la coordinadora revisara las dos reglas que propuso (apartado 6 de su segunda revisión).

- **Regla de comparación (5.2): de acuerdo, sin cambios de fondo.** La apliqué a la salida real del motor: verde en los 24 dibujos con el origen nuevo y rojo con el anterior. También a 38 errores
  dibujados a propósito: los 38 dan rojo en algún caso. El diseño concreta lo que dejaba abierto: arcos en la isométrica, largo repetido en contornos y cómo se calcula la cifra que se muestra.
- **Regla del control (5.3): de acuerdo.** El motor da las tres cifras previstas: 0.0350, 0.0286 y 0.0349 in. El diseño añade cómo se fija la huella de una tabla que todavía no existe.
