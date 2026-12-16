---
schema: rackcad-initiative/v2
id: I-74-L15
title: Ampliación del sistema paramétrico — Lote 15, variables en Dinámico, la base y «Lo esencial»
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L15 (Lote 15; la base de ADR-0064 para Dinámico)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l15
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10, I-74-L11, I-74-L12, I-74-L13, I-74-L14]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, architecture/ampliacion-sistema-parametrico-l09, architecture/ampliacion-sistema-parametrico-l10, architecture/ampliacion-sistema-parametrico-l11, architecture/ampliacion-sistema-parametrico-l12, architecture/ampliacion-sistema-parametrico-l13, architecture/ampliacion-sistema-parametrico-l14, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main 9bddb466, apilada sobre la punta del Lote 14 (merge abd7d0a0); se integra después de los Lotes 02 a 14; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-dynamic-flowbed, ui-editors, persistence]
consumes: [I-74-L14 (ADR-0064 aceptado; consumido desde su rama, punta 9d2b2dde)]
extends: [Linked Properties — extensión de I-74 a Dinámico; Project Variables — consumidores Dinámico]
introduces: [Catálogo de propiedades vinculables de Dinámico; resolvedor de Dinámico]
discovery_ref: docs/initiatives/I-74-L14-variables-dinamico-push-back.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L15-dinamico-base.md §7
decision_refs: [docs/automation/decisions/I-74-L15.md, docs/adr/0064-variables-en-dinamico-y-push-back.md]
evidence_ref: docs/initiatives/I-74-L15-dinamico-base.md §8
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

# I-74-L15 — Variables en Dinámico: la base y «Lo esencial» (ID22) — Lote 15

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L15.md). Decisión de arquitectura:
[ADR-0064](../adr/0064-variables-en-dinamico-y-push-back.md), **aceptado** por el Owner el 2026-12-15.

## 1. Objetivo

Un Dinámico no tenía ningún campo vinculable. Este lote pone la base (catálogo, guardado, cálculo, cambio de variables y ventana) y la usa en
los once campos de «Lo esencial», en la ventana RackCad:

| # | Campo | Dónde vive | Qué admite |
|---|---|---|---|
| 1 | Profundidad de tarima | rack | una longitud mayor que cero |
| 2 | Ancho de tarima | celda | una longitud mayor que cero |
| 3 | Alto de tarima | celda | una longitud mayor que cero |
| 4 | Peso de tarima | celda | un número, cero o más |
| 5 | Frentes | rack | un entero mayor o igual que 1 |
| 6 | Carriles por frente | frente | un entero mayor o igual que 1 |
| 7 | Niveles | frente | un entero mayor o igual que 1 |
| 8 | Posiciones de fondo | frente | un entero mayor o igual que 2 |
| 9 | Inicio del 1er larguero | frente | una longitud, cero o más |
| 10 | Claro libre | celda | una longitud, cero o más |
| 11 | Peralte de poste | rack | una longitud mayor que cero |

«Lo esencial» escribe todos los elementos; las mismas medidas del inspector de «Matriz», los elegidos. Las dos vinculan.

## 2. Fuera

- Los demás campos de Dinámico, que van en los lotes siguientes (Lote 14, §5): peraltes de los largueros, «Inicio en fondo», largo manual,
  frente en blanco, guía de entrada, cama, avanzado, anotaciones, cotas, cabecera y seguridad.
- Push Back. Sigue sin vínculos, y un cambio de variables no lo toca.
- **Vínculos en la biblioteca.** Un Dinámico guardado en la biblioteca lleva sus números, sin vínculos. En el Selectivo los conserva desde el
  Lote 05; en Dinámico queda para un lote posterior.
- Condiciones. El editor clásico (ADR-0052) y Cantiléver.

## 3. Cómo funciona

1. **Vincular un campo.** Como en el Selectivo: «=» y el nombre de una variable, o una fórmula; debajo, quién lo gobierna, el valor en vigor y
   «Desvincular». Cada frente y cada celda tiene su vínculo (ADR-0056). Un campo que escribe varios los vincula todos, y dice «Varía» cuando
   no tienen lo mismo.
2. **El número guardado es el que se dibuja.** A diferencia del Selectivo, un Dinámico no guarda aparte el número de antes: el vínculo gobierna
   el número del rack, y desvincular deja el que tiene.
3. **Escribir a mano hace lo de siempre.** Un número en un campo vinculado quita su vínculo. Un cambio que dejaría un campo vinculado con otro
   número se rehúsa, y dice qué variable lo gobierna y las dos salidas: escribir en su campo o desvincular.
4. **Un conteo vinculado cambia la forma del rack.** «Frentes» y «Niveles» crecen y encogen por el final. Lo nuevo copia el último, con número
   y sin vínculo; lo que se quita se lleva sus vínculos. Un número a mano en «Frentes» copia el frente seleccionado, como siempre.
5. **«Variables» ve los Dinámicos.** Cuenta los que usan una variable, los redibuja con todas sus vistas en la misma operación que los
   Selectivos (una «U» lo deshace todo), avisa si el rack cambia de forma, y rehúsa todo, sin escribir nada, si uno no puede con el valor
   nuevo. La vista lateral de un poste que desaparece se borra, como con «Actualizar».
6. **Abrir, insertar y actualizar.** Un Dinámico nuevo espera las variables del dibujo, como el Selectivo. Uno del dibujo abre con los valores
   de ahora: si cambiaron, sale «Modificado» y dice cuáles. Si una variable ya no da su valor, no abre y dice por qué: nunca se usa el número
   viejo en silencio. Al escribir se vuelven a leer las variables; si cambiaron, no se escribe nada.
7. **«Duplicar» y «Volver a abrir»** conservan los vínculos con los valores de ahora. Un borrador nuevo toma los valores en cuanto la ventana
   vuelve a leer las variables.
8. **Cabecera estructural.** Su peralte lo da el poste: no se vincula, y un rack con el peralte vinculado no pasa a estructural hasta
   desvincularlo. Es la misma regla, con el mismo texto, que en el Selectivo.
9. **Plantillas (I-76).** Una plantilla de cabecera y los vínculos viven juntos: cambiar la variable conserva la plantilla, y elegir, actualizar
   o soltar la plantilla conserva los vínculos. «Plantillas» no escribe un Dinámico que tiene cambios sin escribir en la ventana, como ya hacía con
   un Selectivo.
10. **La cubicación y las demás salidas** usan los números de ahora, o dicen qué campo no da su valor. `RACKEDITAR` no abre un Dinámico
    vinculado en el editor clásico, que perdería los vínculos al guardar: dice que se edita en la ventana RackCad.
11. **Compatibilidad.** Los vínculos van en el documento del Dinámico. El primero sube su esquema a 4.0: una versión anterior de RackCad
    rechaza ese rack sin dañarlo. Un Dinámico sin vínculos no cambia de esquema. Todos conservan
    ahora los datos de una versión posterior que esta no conoce (ADR-0064 §3); antes se perdían al guardar.

## 4. Puntos que toca

`ProjectVariables` (`DynamicLinkedProperties`, `DynamicLinks`, `DynamicVariableRacks`, y el barrido, el plan, el lote y el preflight),
`Systems/Dynamic/DynamicEffectiveDesign`, `Persistence` (el documento de Dinámico y `RackProjectStore`), `Bom/BomAuthoredAuthority`,
`ComputedParameters/RackOutputVerdict` y `VentanaRackCad` (`DynamicDraftEditor.Links`, `DrawingTemplatesRules`, las puertas). En el Plugin, el
manejador de Dinámico, `ProjectVariableMutationExecutor.Dynamic` y las puertas de la ventana. En `RackCad.UI`, el editor de Dinámico
(`DynamicEditorViewModel.Links`) con los mismos campos y el mismo control que el Selectivo, y la ventana (borradores, variables, plantillas).

## 5. Coordinación

`fix/push-back-dos-de-fondo` toca el resolvedor de Dinámico: la unidad que integre después resuelve los cruces. Se integra después de los
Lotes 02 a 14, que esperan la validación del Owner.

## 6. Pruebas

Los once campos vinculados, cambiados por la variable y desvinculados, en el borrador, en la ventana y en el plan de «Variables»; que un número
a mano hace exactamente lo de siempre, con variables o sin ellas; los conteos; los vínculos rotos; el esquema; la biblioteca; las plantillas; la
cubicación; y los borradores nuevos, copiados y vueltos a abrir. Suites Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L15-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- Revisión independiente: dos hallazgos mayores y cuatro menores, los seis corregidos con su prueba (decisiones §6).
- Candidato, pruebas y DLL: en [la guía de validación](../automation/evidence/I-74-L15-ov-guide.md).
- Sin probar en AutoCAD. Owner Validation e integración sin autorizar.
