---
schema: rackcad-initiative/v2
id: I-74-L22
title: Ampliación del sistema paramétrico — Lote 22, condiciones en las fórmulas
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L22 (Lote 22; una fórmula compara y elige, y una variable Sí/No o un sí/no de un rack sigue a una condición)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: feature/i74-l22-condiciones-en-formulas
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10, I-74-L11, I-74-L12, I-74-L13, I-74-L14, I-74-L15, I-74-L16, I-74-L17, I-74-L18, I-74-L19, I-74-L20, I-77, I-77-L02]
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde 660bffd61 (I-77-L02, que lleva los Lotes 02 a 20); se integra después de ellos; el editor clásico no gana funciones (ADR-0052); el Lote 21 va en otra rama
context_packs: [architecture-kernel, ui-editors]
consumes: [I-74-L06 (variables Sí/No), I-74-L20 (campos de los seis sistemas), I-77 (partidas del BOM); consumidos desde su rama]
extends: [Motor de fórmulas (ADR-0040 y ADR-0043), variables Sí/No (ADR-0058)]
introduces: ["Comparaciones y funciones SI, Y, O y NO", "Dos clases de resultado de una fórmula: número y condición", "ADR-0067"]
discovery_ref: docs/initiatives/I-74-L22-condiciones-en-formulas.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L22-condiciones-en-formulas.md §7
decision_refs: [docs/automation/decisions/I-74-L22.md, docs/automation/decisions/I-74-L15.md, docs/adr/0067-condiciones-en-las-formulas.md]
evidence_ref: docs/initiatives/I-74-L22-condiciones-en-formulas.md §8
automation_state_path:
requires_ci: true
requires_plugin_build: true
requires_autocad: true
requires_owner_decision: false
requires_owner_validation: true
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-74-L22 — Condiciones en las fórmulas (ID22) — Lote 22

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-74-L22.md). Forma: [ADR-0067](../adr/0067-condiciones-en-las-formulas.md).

## 1. Objetivo

Que una fórmula compare y elija: `=SI(ALTO > 200, 3, 2)` en una medida, una cantidad o una partida del BOM, y `=ALTO > 200` en una variable Sí/No o en un sí/no
de un rack.

## 2. Fuera

- Fórmulas en variables de lista o de texto, y elegir una lista según una medida.
- Variables dentro de las plantillas de dibujo: es el Lote 21, en otra rama.
- Nombres de función en inglés y más funciones. El editor clásico (ADR-0052).

## 3. Cómo funciona

1. **Qué se escribe.** `>`, `<`, `>=`, `<=`, `=` y `<>`; `SI(condición, valor si se cumple, valor si no)`, `Y(…)`, `O(…)` y `NO(…)`. Los argumentos se separan con
   coma y un espacio, como en `MAX`.
2. **Número o condición.** Cada sitio pide una de las dos. Si se escribe la otra, el mensaje dice qué poner: «REFUERZO» da Sí o No, y aquí va un número: usa
   =SI(REFUERZO, 1, 0).
3. **Una variable Sí/No** se marca con su casilla, como siempre, o se escribe en el campo «Sí, No o una condición» de debajo: `Sí`, `No` o `=ALTO > 200`. Con una
   condición, la casilla enseña el valor que da y no se cambia a mano. Escribir `Sí` o `No` la devuelve.
4. **Un sí/no de un rack** acepta la condición en el mismo campo donde se escribe el nombre de su variable, en los seis sistemas.
5. **Las variables «Y», «O», «No» o «SI»** que ya existan siguen siendo variables. Solo con un paréntesis detrás son la función.
6. **Todo lo demás es lo de siempre:** cambiar una variable redibuja los racks que la usan, también por una condición; no se elimina una variable que una condición
   usa; la biblioteca guarda las condiciones por nombre; reparar y desvincular valen igual.

## 4. Puntos que toca

`Expressions` (lectura, clases, cálculo y escritura), `ProjectVariables` (la página «Variables», los campos vinculados y la inspección de lo guardado),
`BomItems` y las fórmulas de la biblioteca. En `RackCad.UI`, la página «Variables», el campo vinculable y la ayuda de las partidas del BOM. El Plugin no cambia.

## 5. Coordinación

Se integra después de los Lotes 02 a 20 y de I-77, que esperan la validación del Owner. El Lote 21 lleva su propio ADR, el 0066.

## 6. Pruebas

Lectura, clases y el texto de cada error; cálculo (solo el lado elegido, decimales, división entre cero en el lado que no se elige); escribir y volver a leer 400
fórmulas al azar; guardado con sus nombres nuevos y sin cambios cuando no hay condiciones; la página «Variables», los campos de un Selectivo, un Dinámico y una
cabecera suelta, las partidas del BOM, la biblioteca, una variable «Y» junto a `Y(…)`, y los modelos de la ventana. Suite Core completa y CI en Release.

## 7. Validación del Owner

En la guía única de lo pendiente, con el DLL que lo reúne todo. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- **Candidato, con el Lote 21:** `85aa22707c`, CI verde (ejecución 50103067775).
- Se entrega en la rama del Lote 21, con una sola revisión para los dos ([decisiones del Lote 21](../automation/decisions/I-74-L21.md) §4). Sin hallazgos en el cálculo, la
  lectura ni lo guardado.
- Prueba de la sesión en AutoCAD, sin terminar: condiciones en una variable de número, en una Sí/No, en tres campos de un Selectivo, en una partida del BOM y en una
  plantilla de frente; un Cantiléver las acepta en sus campos. Faltan los demás sistemas, la biblioteca y un dibujo anterior.
- Owner Validation e integración sin autorizar.
