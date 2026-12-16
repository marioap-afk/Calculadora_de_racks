---
schema: rackcad-initiative/v2
id: I-74-L16
title: Ampliación del sistema paramétrico — Lote 16, variables en Dinámico, el resto del rack
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L16 (Lote 16; el resto de los campos de Dinámico)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l16
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10, I-74-L11, I-74-L12, I-74-L13, I-74-L14, I-74-L15]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, architecture/ampliacion-sistema-parametrico-l09, architecture/ampliacion-sistema-parametrico-l10, architecture/ampliacion-sistema-parametrico-l11, architecture/ampliacion-sistema-parametrico-l12, architecture/ampliacion-sistema-parametrico-l13, architecture/ampliacion-sistema-parametrico-l14, architecture/ampliacion-sistema-parametrico-l15, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main 9bddb466, apilada sobre la punta del Lote 15 (merge 7e32ee3d, puesta al día con cd26b0a9 y c6032d54); se integra después de los Lotes 02 a 15; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-dynamic-flowbed, ui-editors, persistence]
consumes: [I-74-L15 (catálogo y resolvedor de Dinámico; consumidos desde su rama, punta 59922f63)]
extends: [Linked Properties — extensión de I-74 a Dinámico; Project Variables — consumidores Dinámico]
introduces: [Variable de lista «Rodillo»; variable de lista «Lado de seguridad»; vínculos de un Dinámico en la biblioteca]
discovery_ref: docs/initiatives/I-74-L14-variables-dinamico-push-back.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L16-dinamico-resto.md §7
decision_refs: [docs/automation/decisions/I-74-L16.md, docs/automation/decisions/I-74-L15.md, docs/adr/0064-variables-en-dinamico-y-push-back.md, docs/adr/0057-plantillas-de-la-biblioteca-con-vinculos.md]
evidence_ref: docs/initiatives/I-74-L16-dinamico-resto.md §8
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

# I-74-L16 — Variables en Dinámico: el resto del rack (ID22) — Lote 16

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-74-L16.md). Decisión de arquitectura:
[ADR-0064](../adr/0064-variables-en-dinamico-y-push-back.md), aceptado.

## 1. Objetivo

El Lote 15 vinculó los once campos de «Lo esencial» de un Dinámico. Este termina el sistema: los demás campos de la ventana RackCad que escriben
un dato del rack, y las variables de un Dinámico guardado en la biblioteca. Con él son 47 campos.

| Dónde | Campos | Variable |
|---|---|---|
| «Rack» | poste | lista «Poste» |
| «Avanzado» | altura manual, cantidad y separación de separadores, refuerzo del segundo poste (sí o no, y su medida) | longitud, número, Sí/No |
| «Anotaciones» | tamaño del texto, numerar frentes, numerar niveles, nombre del rack, cotas y las tres vistas de «Mostrar cotas en» | número, Sí/No, lista «Cotas» |
| «Matriz», por frente | inicio en fondo, largo manual del larguero, frente en blanco, rodillo, paso, frenos, pendiente | número, longitud, Sí/No, lista «Rodillo» |
| «Matriz», por celda | peralte del larguero IN/OUT y del intermedio, guía de entrada | longitud, Sí/No |
| «Extremos y seguridad», todo el rack | variante de la bota, del protector lateral y del desviador; lado general de las botas y del desviador; longitud y primer nivel del desviador | listas «Bota», «Protector lateral», «Desviador» y «Lado de seguridad»; longitud |
| «Extremos y seguridad», por poste | lado de la bota, lado del protector lateral, desviador de cada nivel, defensa en salida y en entrada | lista «Lado de seguridad», Sí/No, longitud |

## 2. Fuera

- **Tipo de cabecera y estilo de cota** (decisiones 7 y 8 del Owner): van para los tres sistemas a la vez, con lo que falta del Selectivo.
- **Los textos de «Propiedades»** (decisión 4): igual.
- Push Back, que es el lote siguiente. Sigue sin vínculos.
- La guía y la defensa no tienen lista de variantes: el catálogo solo trae una de cada.
- Las plantillas de cabecera, que se eligen de la lista del dibujo. Condiciones. El editor clásico (ADR-0052) y Cantiléver.

## 3. Cómo funciona

1. **Lo del Lote 15 vale igual**: un vínculo por elemento, el número guardado es el que se dibuja, escribir a mano hace lo de siempre, y un
   cambio que se saltaría un vínculo se rehúsa con el nombre de la variable.
2. **Campos «automáticos».** Altura manual, separadores, largo manual, frenos, pendiente y defensas pueden estar vacíos. Con variable toman su
   valor; al desvincular vuelven a automático (ADR-0064, Q-3). En una defensa, 0 es «sin defensa».
3. **Un valor que el rack no puede tener se rehúsa**, y dice por qué: un paso menor que el que pide el rodillo, un peralte que el catálogo no da,
   un poste que no es formado, un frente en blanco que sería el último con tarimas. Nada se ajusta en silencio.
4. **La pareja rodillo y paso se mira junta.** Si los dos llevan variable, se ponen los dos antes de juzgar.
5. **Seguridad.** Los campos salen donde están los de mano: los de toda la familia en «Variante y medidas», y los de cada poste debajo de la lista
   «Con variable, en el poste». La guía, en el inspector de «Matriz», para las celdas elegidas. Quitar una familia quita sus vínculos, y lo
   dice antes de confirmar. Un vínculo de un poste que desaparece se va con él.
6. **«Automático» en un lado** es el lado general, y solo lo tiene el poste de la bota. El lado general, el lateral y el desviador lo rechazan. El
   desviador rechaza además «Ninguno»: para quitarlo de un poste se apagan sus niveles.
7. **Un desviador anterior a I-72**, cuyo último poste leía la columna del de al lado, pasa a leerse por poste en cuanto se vincula uno de
   sus campos. Dibuja lo mismo.
8. **Biblioteca.** Un Dinámico con variables se guarda en la biblioteca con sus números y, aparte, con cada fórmula escrita con los nombres de
   las variables, como el Selectivo (ADR-0057). Al abrirlo, cada campo vuelve a vincularse con las variables de ese dibujo. Lo que no se puede
   vincular queda con el número de la plantilla, y la ventana dice qué fue y por qué. Corrige el §2 del contrato del Lote 15, que lo dejaba
   para después.
9. **Compatibilidad.** Como en el Lote 15: el primer vínculo sube el esquema del Dinámico a 4.0. El archivo de la biblioteca no cambia de
   esquema: una versión anterior lo abre con sus números.

## 4. Puntos que toca

`ProjectVariables` (`DynamicLinkedProperties`, `DynamicSafetyProperties`, `DynamicLinks`, `DynamicTemplateFormulas`, los tipos de lista
`ChoiceRoller` y `ChoiceSide`, `SelectivePlace`), `Systems/Dynamic` (`DynamicEffectiveDesign`, `DynamicBedRules`), `Persistence`
(`RackProject`, `RackProjectStore`) y `VentanaRackCad/DynamicDraftEditor`. En `RackCad.UI`, el editor de Dinámico (`Boxes`, `Links`, `Seg`) y el
panel de seguridad que comparten los tres sistemas. El Plugin solo cambia donde lee la biblioteca.

## 5. Coordinación

`fix/push-back-dos-de-fondo` toca el resolvedor de Dinámico: la unidad que integre después resuelve los cruces. Se integra después de los
Lotes 02 a 15, que esperan la validación del Owner.

## 6. Pruebas

Los 47 campos, uno por uno: vinculados, guardados, leídos, cambiados por su variable y escritos de nuevo sin cambio. Además los que se vacían, las
reglas que rehúsan, la seguridad por familia, por poste y por nivel, el desviador anterior, lo que se va con un frente, la biblioteca, las
plantillas de cabecera, y la ventana sin variables, que queda como estaba. Suites Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L16-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- Revisión independiente: en las decisiones, §4.
- Candidato, pruebas y DLL: en la guía de validación.
- Sin probar en AutoCAD. Owner Validation e integración sin autorizar.
