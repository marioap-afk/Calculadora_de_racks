---
schema: rackcad-initiative/v2
id: I-74-L19
title: Ampliación del sistema paramétrico — Lote 19, variables de texto para las propiedades
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L19 (Lote 19; variables de texto y propiedades que las siguen, de los racks y del proyecto)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l19
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10, I-74-L11, I-74-L12, I-74-L13, I-74-L14, I-74-L15, I-74-L16, I-74-L17, I-74-L18]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, architecture/ampliacion-sistema-parametrico-l09, architecture/ampliacion-sistema-parametrico-l10, architecture/ampliacion-sistema-parametrico-l11, architecture/ampliacion-sistema-parametrico-l12, architecture/ampliacion-sistema-parametrico-l13, architecture/ampliacion-sistema-parametrico-l14, architecture/ampliacion-sistema-parametrico-l15, architecture/ampliacion-sistema-parametrico-l16, architecture/ampliacion-sistema-parametrico-l17, architecture/ampliacion-sistema-parametrico-l18, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md, docs/adr/README.md]
coordination_strategy: rama propia desde main 9bddb466, apilada sobre el Lote 18; se integra después de los Lotes 02 a 18; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, ui-editors]
consumes: [I-74-L18 (tipos de variable de lista y página «Variables»; consumidos desde su rama)]
extends: [Project Variables — el tipo «Texto»; Custom Properties — el vínculo de una propiedad]
introduces: ["Variable de texto; propiedad personalizada que sigue a una variable, en los seis sistemas y en el proyecto"]
discovery_ref: docs/automation/decisions/I-74-L18.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L19-textos-de-propiedades.md §7
decision_refs: [docs/automation/decisions/I-74-L19.md, docs/automation/decisions/I-74-L15.md, docs/adr/0065-variables-de-texto-y-propiedades-que-las-siguen.md, docs/adr/0039-custom-properties-persistencia-autoridad.md]
evidence_ref: docs/initiatives/I-74-L19-textos-de-propiedades.md §8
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

# I-74-L19 — Variables de texto para las propiedades (ID22) — Lote 19

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-74-L19.md). Forma: [ADR-0065](../adr/0065-variables-de-texto-y-propiedades-que-las-siguen.md).

## 1. Objetivo

Que un dato que se repite, como el cliente o la obra, se escriba una vez. El Owner crea una variable de texto en «Variables» y la elige en las
«Propiedades» de cada rack y del proyecto. Al cambiar la variable, cambian todas.

## 2. Fuera

- El nombre del rack, que sigue a mano (decisión 4 del Owner).
- Unir textos («CLIENTE - OBRA») y textos calculados: un texto no tiene fórmula.
- Cambiar una variable de texto, o el vínculo de una propiedad, desde la ventana clásica (ADR-0052).

## 3. Cómo funciona

1. En la página «Variables», «Nueva variable de texto». Lo que se escribe es el texto, también si empieza por «=».
2. Debajo del valor de cada propiedad hay una lista «Variable», en la pestaña «Propiedades» de un rack y en «Propiedades del proyecto». Solo se ve si el
   dibujo tiene alguna variable de texto, o si la propiedad ya sigue una.
3. Al elegir una variable, el valor pasa a ser su texto y no se escribe a mano. Con «(ninguna)» la propiedad se queda con el texto que tenía.
4. Al cambiar la variable y pulsar «Actualizar», cambian las propiedades de todos los racks que la siguen, en todas sus vistas, y las del proyecto. No se
   redibuja nada, y un solo «U» lo deshace.
5. «Eliminar» no se ofrece mientras alguna propiedad la sigue. «Desvincular todos y eliminar…» conserva el texto en cada una.
6. Un rack traído de otro dibujo, cuya variable no está en este, conserva su texto y lo dice. Si la variable está con otro texto, su pestaña queda
   «Modificada» y «Actualizar» escribe el de este dibujo.
7. Un rack que esta versión no puede escribir, o las propiedades de un proyecto de una versión posterior, detienen solo el cambio de la variable que usan,
   y se dice cuál. Los racks de una referencia externa no cuentan.
8. El BOM, el Excel y una versión anterior leen la propiedad como siempre.

## 4. Puntos que toca

`ProjectVariables` (`VariableType`, `ProjectVariableTexts`, `RackPropertyLinks`, `ProjectVariablesBatch`, `MutationPlan`, `RegistryCommit`),
`CustomProperties` (`PropertyTexts`, el borrador y sus cambios), `Persistence` (el registro y la colección de propiedades) y `VentanaRackCad` (la puerta de
«Variables»). En `RackCad.UI`, la página «Variables» y la tabla de propiedades. En el Plugin, la orden que escribe las variables y las que escriben las
propiedades de un rack y del proyecto.

## 5. Coordinación

Se integra después de los Lotes 02 a 18, que esperan la validación del Owner.

## 6. Pruebas

La variable de texto, guardada, leída, cambiada y eliminada; la propiedad vinculada, guardada, leída y desvinculada; el cambio en varias vistas y varios
sistemas, y en el proyecto; lo que se rehúsa y con qué texto; la lista de la tabla al elegir y al volver a leer las variables. Los guardas que separan las
propiedades de las variables siguen, con la única puerta que describe el ADR. Suites Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L19-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- Revisión independiente: en las decisiones, §4.
- Candidato, pruebas y DLL: en la guía de validación.
- Sin probar en AutoCAD. Owner Validation e integración sin autorizar.
