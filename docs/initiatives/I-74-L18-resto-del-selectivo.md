---
schema: rackcad-initiative/v2
id: I-74-L18
title: Ampliación del sistema paramétrico — Lote 18, las elecciones que faltaban del Selectivo, Dinámico y Push Back
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L18 (Lote 18; lado de las botas, sitio del tope, desviador por poste, tipo de cabecera, estilo de cota y longitud 0)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l18
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10, I-74-L11, I-74-L12, I-74-L13, I-74-L14, I-74-L15, I-74-L16, I-74-L17]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, architecture/ampliacion-sistema-parametrico-l09, architecture/ampliacion-sistema-parametrico-l10, architecture/ampliacion-sistema-parametrico-l11, architecture/ampliacion-sistema-parametrico-l12, architecture/ampliacion-sistema-parametrico-l13, architecture/ampliacion-sistema-parametrico-l14, architecture/ampliacion-sistema-parametrico-l15, architecture/ampliacion-sistema-parametrico-l16, architecture/ampliacion-sistema-parametrico-l17, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main 9bddb466, apilada sobre el Lote 17 (merges aca972b3, db233ac4 y el de 4460aba5); se integra después de los Lotes 02 a 17; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, system-dynamic-flowbed, ui-editors]
consumes: [I-74-L17 (campos y resolvedor de Push Back; consumidos desde su rama, punta 4460aba5)]
extends: [Linked Properties — los campos de elección que faltaban; Project Variables — listas nuevas y longitud 0]
introduces: ["Variables de lista «Dónde va el tope», «Contra qué fondo», «Tipo de cabecera» y «Estilo de cota»; la lista cuyas opciones son las del dibujo"]
discovery_ref: docs/automation/decisions/I-74-L13.md §7
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L18-resto-del-selectivo.md §7
decision_refs: [docs/automation/decisions/I-74-L18.md, docs/automation/decisions/I-74-L15.md, docs/adr/0059-variables-de-lista.md, docs/adr/0060-variables-de-numero-y-conteos.md, docs/adr/0064-variables-en-dinamico-y-push-back.md]
evidence_ref: docs/initiatives/I-74-L18-resto-del-selectivo.md §8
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

# I-74-L18 — Las elecciones que faltaban (ID22) — Lote 18

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-74-L18.md).

## 1. Objetivo

Los campos que quedaron esperando una decisión del Owner ([Lote 13](../automation/decisions/I-74-L13.md) §7) se vinculan a una variable:

| Campo | Sistemas | Variable |
|---|---|---|
| Lado de las botas, del rack y de cada poste | Selectivo | lista «Lado de seguridad», con «Automático» |
| Lado del protector lateral de un poste | Selectivo | lista «Lado de seguridad» |
| Lado del desviador | Selectivo | lista «Lado de seguridad» |
| Desviador de un poste en un nivel | Selectivo | Sí/No |
| «Dónde va el tope» y «Contra qué fondo» | Selectivo | listas «Dónde va el tope» y «Contra qué fondo» (nuevas) |
| Tipo de cabecera | Selectivo, Dinámico y Push Back | lista «Tipo de cabecera» (nueva) |
| Estilo de cota | Selectivo | lista «Estilo de cota» (nueva), con los estilos del dibujo |

Además, **una variable de longitud puede valer 0**.

## 2. Fuera

- **Los textos de «Propiedades»** (decisión 4): necesitan un tipo de variable de texto y se guardan en otro sitio del rack. Van en el Lote 19.
- Los desviadores de los postes intermedios de un medio frente, que siguen a mano (decisión 9).
- El estilo de cota de Dinámico y Push Back: sus editores no tienen ese campo.
- Condiciones en las fórmulas. El editor clásico (ADR-0052), Cantiléver y las piezas sueltas.

## 3. Cómo funciona

1. **Una variable no pone ni quita una familia de seguridad.** Dice el lado, el sitio o el nivel de una que ya está.
2. **Lado de las botas.** «Automático» es una opción más de la lista y significa lo mismo que en el campo. El protector lateral y el desviador no lo admiten.
3. **Sitio del tope.** Los huecos van numerados («Hueco 1 (entre el fondo 1 y el 2)»). Si el rack no tiene ese hueco, se rehúsa y lo dice.
4. **Desviador por poste y nivel.** Cada poste del rack tiene su casilla por nivel. Si cambian los frentes, los niveles siguen a su poste, y los de un
   poste que se va se van con él.
5. **Tipo de cabecera.** La variable elige «Formada» o «Estructural atornillada», y el rack toma el poste y el peralte propios de ese tipo. Se rehúsa si algo
   vinculado no cabe en el otro tipo: el poste, su peralte, un barandal o una cabecera personalizada.
6. **Estilo de cota.** Las opciones son «(Automático)» y los estilos del dibujo, leídos cada vez que se leen las variables. No se escribe ningún rack con un
   estilo que el dibujo no tiene: ni al cambiar la variable, ni al actualizar, ni al insertar. **Abrir el rack siempre se puede**, para elegir otro.
7. **Longitud 0.** Sirve donde el campo lo admite: una holgura, un claro, un barandal («sin barandal») o una defensa («sin defensa»). Una tarima o un
   peralte siguen pidiendo más de 0, y el cambio se rehúsa con el nombre del rack y del campo. La excepción es el peralte del poste de Push Back, donde 0
   es «el de la cabecera», como dice su campo. Una variable de número sigue siendo mayor que 0.
8. **Biblioteca.** Las fórmulas de estos campos se guardan como las demás (ADR-0057).

## 4. Puntos que toca

`ProjectVariables` (`SelectiveSafetyProperties`, `TopePositions`, `HeaderTypes`, `DrawingDimensionStyles`, `ChoiceCodes`, `VariableType`,
`SelectiveChoiceOffers`, `SelectiveLinkedContext`, `ProjectVariablesBatch`), `Systems/Selective` (`SelectiveDesviadorColumns`) y los tres borradores de
`VentanaRackCad`. En `RackCad.UI`, los editores de los tres sistemas, el panel de seguridad y la página «Variables». En el Plugin, las órdenes que leen las
variables y las que escriben un Selectivo, que ahora llevan los estilos del dibujo.

## 5. Coordinación

Se integra después de los Lotes 02 a 17, que esperan la validación del Owner.

## 6. Pruebas

Cada campo vinculado, guardado, leído, cambiado por su variable y desvinculado; lo que se rehúsa y con qué texto; los racks con varios fondos y medios
frentes; el tipo de cabecera en los tres sistemas; un estilo que desaparece del dibujo; el 0 en los campos que lo admiten y en los que no; y la biblioteca.
Suites Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L18-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- Revisión independiente: en las decisiones, §4.
- Candidato, pruebas y DLL: en la guía de validación.
- Sin probar en AutoCAD. Owner Validation e integración sin autorizar.
