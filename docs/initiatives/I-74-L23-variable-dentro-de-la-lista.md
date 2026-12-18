---
schema: rackcad-initiative/v2
id: I-74-L23
title: Ampliación del sistema paramétrico — Lote 23, la variable dentro de la lista
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L23 (Lote 23; la variable de una lista se pide con la opción «Variable…» de la lista, y la de un sí/no con un botón junto a su casilla)
archetype: FOUNDATION EVOLUTION
materiality: [M-04, M-08]
branch: feature/i74-l23-variable-dentro-de-la-lista
base_branch: main
priority:
size:
depends_on: [I-74-L06, I-74-L07, I-74-L16, I-74-L17, I-74-L18, I-74-L20, I-74-L21, I-74-L22]
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia apilada sobre la del Lote 21 (c3884c7c5), que lleva los Lotes 02 a 22 e I-77; se integra después de ellos; el editor clásico no gana funciones (ADR-0052)
context_packs: [ui-editors]
consumes: [I-74-L06 (casillas Sí/No), I-74-L07 (listas), I-74-L16 a I-74-L20 (los campos de los seis sistemas), I-74-L21 (plantillas); desde su rama]
extends: [Variables Sí/No (ADR-0058), variables de lista (ADR-0059)]
introduces: ["Opción «Variable…» de las listas", "ADR-0068"]
discovery_ref: docs/initiatives/I-74-L23-variable-dentro-de-la-lista.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L23-variable-dentro-de-la-lista.md §7
decision_refs: [docs/automation/decisions/I-74-L23.md, docs/automation/decisions/I-74-L15.md, docs/adr/0068-variable-dentro-de-la-lista.md]
evidence_ref: docs/initiatives/I-74-L23-variable-dentro-de-la-lista.md §8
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

# I-74-L23 — La variable dentro de la lista (ID22) — Lote 23

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-74-L23.md). Forma: [ADR-0068](../adr/0068-variable-dentro-de-la-lista.md).

## 1. Objetivo

Que las ventanas no se llenen de campos «Variable de lista» y «Variable Sí/No». El campo de la variable aparece solo donde se pide o donde ya hay una.

## 2. Fuera

- Los campos de número: su variable ya se escribe en su propia casilla.
- Lo guardado en los dibujos, que no cambia. El editor clásico (ADR-0052).

## 3. Cómo funciona

1. **Una lista** tiene al final la opción «Variable…». Al elegirla aparece debajo el campo, con «=», y el rack no cambia hasta que se confirma una variable.
2. **Una lista vinculada** dice «Variable…», y debajo se ve la variable. Otro valor de la lista quita la variable y lo pone. «Desvincular» sigue debajo.
3. **Una casilla Sí/No** se marca con un clic, como siempre. Junto a ella, el botón «Variable…» abre el campo, que admite una variable Sí/No o una condición.
4. **Varios elementos y solo algunos con variable:** la lista dice «Variable…», no se cambia y explica que antes hay que pulsar «Desvincular».
5. **En los seis sistemas, en el inspector de seguridad y en «Plantillas».**

## 4. Puntos que toca

Solo `RackCad.UI`: el campo vinculable (`SelectiveLinkedFieldItem` y su control), las listas y casillas de los seis editores y del panel de seguridad, y sus
vistas. Ni `Application` ni el Plugin cambian.

## 5. Coordinación

Se integra después de los Lotes 02 a 22 y de I-77, que esperan la validación del Owner. Cambia ADR-0059 §6.

## 6. Pruebas

La opción «Variable…» sobre un campo de prueba (abrir, confirmar, otro valor, un valor que el rack rehúsa, «=» solo); cada lista y cada casilla de los seis
sistemas, del inspector y de las plantillas; varios elementos con y sin variable; «Sin variante»; la plantilla de la cabecera suelta con la pregunta de
regenerar; y cuántos controles dibuja cada vista. Suite UI y CI en Release.

## 7. Validación del Owner

En la guía única de lo pendiente, con el DLL que lo reúne todo. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- **Candidato:** `bdf94c54a`, CI verde (ejecución 50185022024).
- Revisión independiente: cinco hallazgos, todos corregidos ([decisiones](../automation/decisions/I-74-L23.md) §5). CI encontró antes dos pruebas que la sesión no
  había corrido; corregidas.
- Pruebas de los vínculos de la ventana, sin abrir ventanas, sobre la copia combinada de todo lo pendiente: 522 de 522.
- Prueba de la sesión en AutoCAD (2026-12-17), con el DLL de la copia combinada `6d84b37b6`: PASS en los seis editores, también con el clic sobre la lista
  abierta; nada que corregir ([decisiones](../automation/decisions/I-74-L23.md) §6).
- Owner Validation e integración sin autorizar.
