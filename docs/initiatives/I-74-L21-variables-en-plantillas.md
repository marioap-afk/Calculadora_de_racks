---
schema: rackcad-initiative/v2
id: I-74-L21
title: Ampliación del sistema paramétrico — Lote 21, variables en las plantillas de dibujo
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L21 (Lote 21; los campos de una plantilla de cabecera, de frente o de nivel siguen a una variable o a una fórmula, y sus racks con ella)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-05]
branch: feature/i74-l21-variables-en-plantillas
base_branch: main
priority:
size:
depends_on: [I-76, I-74-L20, I-77-L02]
conflicts_with: [feature/i77-l02-bom-otros-sistemas, feature/i74-l22-condiciones-en-formulas, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia apilada sobre I-77-L02, que lleva I-74 hasta el Lote 20 e I-77; se integra después de ellos; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, ui-editors]
consumes: [I-76 (plantillas de dibujo, en main), I-74-L17 (la base de vínculos de los borradores), I-74-L20 (los campos de la cabecera suelta); los dos últimos desde su rama]
extends: [Plantillas de dibujo (ADR-0061), Project Variables — catálogos de campos por sistema (ADR-0064)]
introduces: ["Mapa `Vinculos` en el registro de plantillas del dibujo", "Catálogos `template.frente.*` y `template.level.*`"]
discovery_ref: docs/initiatives/I-74-L21-variables-en-plantillas.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L21-variables-en-plantillas.md §7
decision_refs: [docs/automation/decisions/I-74-L21.md, docs/automation/decisions/I-74-L15.md, docs/adr/0066-variables-en-las-plantillas-de-dibujo.md]
evidence_ref: docs/initiatives/I-74-L21-variables-en-plantillas.md §8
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

# I-74-L21 — Variables en las plantillas de dibujo (ID22) — Lote 21

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-74-L21.md). Forma: [ADR-0066](../adr/0066-variables-en-las-plantillas-de-dibujo.md).

## 1. Objetivo

Los campos de una plantilla de cabecera, de frente o de nivel siguen a una variable o a una fórmula. Al cambiar la variable cambian la plantilla y todos los
racks que la usan, en una orden.

## 2. Fuera

- **Las plantillas de cabecera del usuario**, que están en su computadora y no en el dibujo.
- **De una plantilla de cabecera**, lo que pone cada rack: el tipo, la profundidad y el peralte del poste. Y cada panel, como en la cabecera suelta.
- **Las condiciones en las fórmulas**: son el Lote 22.
- El editor clásico (ADR-0052).

## 3. Cómo funciona

1. **Plantilla de cabecera.** En «Plantillas», «Modificar cabecera…» abre el editor de siempre con un campo de variable por cada dato que da la plantilla. La
   plantilla dice qué campos tienen variable.
2. **Plantilla de frente o de nivel.** Su página tiene la sección «Variables y fórmulas». Los campos del nivel se aplican a todos los niveles o a uno. Lo que da una
   variable no se escribe a mano en la tabla, y el renglón dice por qué.
3. **El número de niveles puede ser una variable.** Si baja, los niveles que se quitan se van con sus vínculos.
4. **Guardar** («Actualizar») escribe los números de ahora en la plantilla y en sus racks.
5. **Cambiar la variable** en «Variables» escribe la plantilla y redibuja los racks que la tienen como está en el dibujo. La página los nombra antes, avisa si alguno
   tiene un borrador abierto, y no deja escribir un valor que la plantilla no admite.
6. **«Variables» lista las plantillas** junto a los racks que usan cada variable, con «Abrir».
7. **Eliminar la variable** conserva el número en la plantilla con «Desvincular todos y eliminar…». Si está dentro de una fórmula, hay que cambiarla antes.
8. **Duplicar** una plantilla duplica sus variables. Un rack, la biblioteca u otro dibujo reciben solo los números.
9. **La ventana clásica** no cambia una variable que siga una plantilla: dice que se haga en la ventana RackCad.

## 4. Puntos que toca

`Persistence` (el registro de plantillas), `ProjectVariables` (el catálogo de campos de una plantilla, cómo se evalúa y el plan de cambios), `VentanaRackCad` (las
reglas de las plantillas y la puerta de «Variables»). En `RackCad.UI`, las páginas «Plantillas» y «Variables». En el Plugin, la orden que escribe las variables,
«Actualizar todo» y el que redibuja al cambiar una variable.

## 5. Coordinación

Se integra después de I-74 hasta el Lote 20, de I-77 y de I-77-L02, que esperan la validación del Owner. El Lote 22 sale de la misma base y se junta con este
antes de la revisión. Corrige de paso los claros de una plantilla nueva, que decían «0 in» (decisiones §3.8).

## 6. Pruebas

El catálogo contra lo que da una plantilla; cada campo con su variable; el registro con y sin vínculos, byte por byte; guardar, cambiar, desvincular y eliminar; racks
con la misma versión, con otra y con dos plantillas a la vez; un rack que no puede tomar el valor; las dos páginas de la ventana y los editores abiertos. Suites Core
y UI, y CI en Release.

## 7. Validación del Owner

En la guía única de lo pendiente, con el DLL que lo reúne todo. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- **Candidato, con el Lote 22:** `85aa22707c`, CI verde (ejecución 50103067775).
- Junto con el Lote 22, en la rama de este. Suite Core completa sobre la unión (`c49db5c0f`): 22 752 pruebas, 0 fallos. CI verde.
- Revisión independiente: seis hallazgos; cinco corregidos y uno registrado como límite ([decisiones](../automation/decisions/I-74-L21.md) §4).
- Prueba de la sesión en AutoCAD, sin terminar: una plantilla de cabecera con `=ALTO` y una de frente con niveles, larguero a piso y alto de tarima por variable y por
  condición; el cambio redibuja sus racks en una orden, «U» lo deshace y un rack que no admite el valor lo rehúsa todo. Faltan las correcciones de la revisión, la
  ventana clásica y guardar y volver a abrir.
- Owner Validation e integración sin autorizar.
