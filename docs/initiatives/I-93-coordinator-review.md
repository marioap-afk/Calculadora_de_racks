# I-93 — Revisión del Discovery por la sesión coordinadora

- **Quién:** MG-04, Coordinator de I-93. `SAME-SESSION ROLE`: la misma sesión investigó y revisa. Revisor igual a autor: **sí**. No sustituye la revisión de MG-R1.
- **Qué:** [I-93-discovery.md](I-93-discovery.md), DC-01 a DC-09 y las nueve expansiones, sobre la base `2e47ceeccd203490d5af4d57b7bacbdb2660da67`.
- **Fecha:** 2026-12-25. Actualizada el mismo día, tras cada uno de los dos dictámenes de MG-R1 sobre el diseño.
- **Resultado:** Discovery completo. C-1 y C-2 son de clase B, ratificadas por MG-R1; C-2, con condiciones. Sin EXP-01 de clase A abierta.

> **Para la sesión que escriba la tabla:** no uses este documento. Tus fuentes son las del diseño §5.2.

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
| EXP-01 | Dos ADR aceptados contradicen al código | ¿Usa el lote algo de lo contradicho? | Constructor del ángulo y unión de líneas | Clase A o B, con evidencia | Cerrada. C-1 y C-2, clase B, ratificadas por MG-R1 |
| EXP-08 | El visor enseña un defecto que ya existía | ¿En qué dibujos de la página aparece? | Los dibujos que la página puede enseñar | En qué piezas aparece y cómo se dice | Cerrada. La página no usa una lista: el aviso sale del largo repetido |
| EXP-09 | M-08 en duda | ¿El visor contradice ADR-0023 §6 o la decisión 23 de I-36D? | Esas dos normas y el permiso del Owner | M-08 activado o no | Cerrada |

**Negativos.** Se aceptan los de EXP-02 a EXP-07 con su motivo.

**¿Cuál debió activarse y no se activó?** La que más se acerca es EXP-04, por Cantilever: coloca piezas y podría sufrir la línea repetida. No se abre porque el lote no cambia ese contrato ni
usa sus dibujos. La duda se anota para quien corrija el motor. EXP-05 tampoco: la prueba que falta es justo la que escribe este lote.

## 3. Clase de las dos contradicciones

Es la confirmación por escrito que piden la observación L1-5 y el apartado 5.1 de la segunda revisión de MG-R1.

**C-1, punta del ángulo: clase B. Confirmada, y ratificada por MG-R1 el 2026-12-25.** Los casos 3, 5 y 6 piden `Simplified`. Con ese nivel el motor no calcula el filete ni la punta y devuelve seis esquinas vivas
(`AngleSectionGeometryBuilder.cs:85-108`, `:150`). Lo vi en su salida: seis esquinas y ningún aviso de punta. El catálogo queda fuera. Ninguna pieza del lote pasa por la regla contradicha.

**C-2, línea repetida: mantengo la clase B, solo con el caso 6 en el origen (8, 16, 32). MG-R1 no la ratificó sobre la primera redacción, y tenía razón.** Ratificó la segunda el 2026-12-25, con ese origen y sin excepciones en la
comparación. Si la línea aparece en uno de los 24 dibujos con tabla, en Linux o en Windows, el lote se detiene.

| Dibujos | Qué hace el motor | ¿Depende algo del lote? |
|---|---|---|
| Los 24 con tabla | 147 trazos de 147, sin largo repetido. La única pareja de esquinas que comparte recta sale idéntica, y aguanta pequeñas variaciones del último decimal | No. Si la línea reaparece, da rojo, esta clasificación deja de valer y se para |
| Los 312 sin tabla | Repite línea en unos pocos, todos del caso 6. Cuáles son depende del último decimal | **Antes sí:** INV-14 pedía que el paso de 45° fuera igual a la isométrica. **Ahora no:** compara ejes de cámara, y el aviso sale del largo repetido de cada dibujo |

Lo que pesé, porque la duda cuenta como clase A:

- **La página sí enseña la línea repetida.** Es información: el largo y el aviso de defecto conocido. Ningún veredicto, prueba ni cuenta de la portada cambia según qué dibujos la tengan (INV-14 e INV-18).
- **El origen no lo garantiza por diseño.** Por eso la comparación no lleva excepciones, y se repite en Windows antes de cerrar G3.
- **El defecto sigue en el motor.** Está en [ideas futuras](../ideas-futuras.md), con el origen anterior como caso para reproducirlo. No se corrige aquí.

**Lo que se me pasó en la primera revisión**

- Escribí que ningún veredicto dependía de la línea repetida sin contrastarlo con INV-14.
- Di «cuatro dibujos» como lista cerrada. Los medí con una fórmula de la dirección distinta de la que escribe el diseño. Con la del diseño, el motor da tres, los mismos que calculó MG-R1 (Discovery, EXP-08).
- No vi que faltaba la regla de la vista a lo largo de la pieza (F-03) ni que G4 pedía menos de lo que decidió el Owner (F-04).
- Tampoco vi, ni lo señaló MG-R1, que el diseño §2 no decía hacia dónde va el alto del W y del tubo. Salió al dar las fuentes permitidas a un lector nuevo ([evidencia](../automation/evidence/I-93-evidence.md) §8).

## 4. Agrupación y tipo

- **Agrupación.** Una iniciativa y una unidad. El lote da un resultado que el Owner aprueba por sí solo, se revierte por separado y sirve aunque los lotes 2 y 3 no se hagan.
- **Tipo: EXTENSION,** ratificado por MG-R1. Sube si aparece la necesidad de cambiar `src/`, un ADR o un contrato.
- **Autoridad:** el alcance, los verbos, el permiso del visor y las prohibiciones salen de la [decisión del Owner](../automation/decisions/I-93.md). Esta revisión no los amplía.

## 5. Propuestas de MG-R1 que me tocaba revisar

MG-R1 pidió que la coordinadora revisara las dos reglas que propuso (apartado 6 de su segunda revisión).

- **Regla de comparación (5.2): de acuerdo, sin cambios de fondo.** La apliqué a la salida real del motor: verde en los 24 dibujos con el origen nuevo y rojo con el anterior. También a 38 errores
  dibujados a propósito: los 38 dan rojo en algún caso. El diseño concreta lo que dejaba abierto: arcos en la isométrica, largo repetido en contornos y cómo se calcula la cifra que se muestra.
- **Regla del control (5.3): de acuerdo.** El motor da las tres cifras previstas: 0.0350, 0.0286 y 0.0349 in. El diseño añade cómo se fija la huella de una tabla que todavía no existe.
