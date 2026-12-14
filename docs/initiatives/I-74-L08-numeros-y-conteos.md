---
schema: rackcad-initiative/v2
id: I-74-L08
title: Ampliación del sistema paramétrico — Lote 08, variables de número para los números y conteos del Selectivo
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L08 (Lote 08; los numéricos y conteos de CD-L03-02)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l08
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, feature/selectivo-mezzanine, feature/plantillas-cabecera]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main, apilada sobre la rama del Lote 07 (merge c1fb298c); se integra después de los Lotes 02 a 07; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence]
consumes: [I-74-L07 (READY FOR OWNER VALIDATION, Candidato 8d72cc77; consumido desde su rama, punta 870bf658)]
extends: [Linked Properties — extensión de I-74 Lotes 04 a 07; Project Variables — tipo nuevo]
introduces: [Tipo de variable de proyecto de número; conteos vinculables que cambian la estructura del Selectivo]
discovery_ref: docs/initiatives/I-74-L08-numeros-y-conteos.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L08-numeros-y-conteos.md §7
decision_refs: [docs/automation/decisions/I-74-L08.md]
evidence_ref: docs/initiatives/I-74-L08-numeros-y-conteos.md §8
automation_state_path:
requires_ci: true
requires_plugin_build: true
requires_autocad: true
requires_owner_decision: true
requires_owner_validation: true
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-74-L08 — Variables de número para los números y conteos del Selectivo (ID22) — Lote 08

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L08.md). Decisión de arquitectura:
[ADR-0060](../adr/0060-variables-de-numero-y-conteos.md), **propuesto**.

## 1. Objetivo

El Owner ordenó que nada quede sin variable. Al Selectivo le quedan sus números sin unidad y sus conteos, que hoy no se pueden vincular.
Este lote añade **variables de número** (un número sin unidad, que puede ser una fórmula) y vincula a ellas seis campos del Selectivo en la
ventana RackCad:

| # | Campo | Dónde vive | Qué admite |
|---|---|---|---|
| 1 | Escala de texto | rack | un número mayor que cero |
| 2 | Tarimas por nivel | celda (la pestaña «Rack» escribe todas) | un entero mayor o igual que 1 |
| 3 | Cantidad de parrillas por nivel | familia parrilla | un entero mayor o igual que 1 (vacía = las que quepan, solo a mano) |
| 4 | Fondos | rack | un entero de 1 a 4 |
| 5 | Frentes | fondo («Frentes» de la pestaña «Rack» escribe todos; «Fondo N: frentes», uno) | un entero mayor o igual que 1 |
| 6 | Niveles | frente («Niveles» de la pestaña «Rack» escribe todos; el de la matriz, los elegidos) | un entero mayor o igual que 1 |

Los tres últimos son **conteos**: cambian la forma del rack.

## 2. Fuera

«Todos los postes: Peralte», que no guarda un valor: pone el peralte del rack, que ya se vincula en «Lo esencial». Los tramos del medio
frente (su longitud, «Con largueros» y «Se calcula»), que van con lo que queda de la matriz en el lote siguiente. Las elecciones y los sí/no
que los Lotes 06 y 07 dejaron fuera, «Mostrar cotas en», el tope y la parrilla por celda, el desviador por poste y nivel, y los textos de
«Propiedades». Condiciones. Otros sistemas. El editor clásico (ADR-0052).

## 3. Cómo funciona

1. **Un tipo de variable nuevo, «Número».** En «Variables», «Nueva variable de número» crea una variable cuyo valor es un número mayor que
   cero o una fórmula, como el de una longitud, sin «in». En una fórmula se combinan números y longitudes (`=FRENTES*ANCHO`); un Sí/No y una
   variable de lista siguen fuera de las fórmulas.
2. **Vincular un campo.** Cada campo del §1 gana el «=» de una medida: la misma lista de variables, el mismo «En vigor» y el mismo
   «Desvincular». Solo admite una variable de número, o una fórmula que dé un número. Un campo que escribe varios elementos los vincula todos,
   cada uno con su propio vínculo (ADR-0056 §6), y dice «Varía» cuando no tienen lo mismo.
3. **Lo que pide un entero** (los conteos, las tarimas, las parrillas) rechaza un valor que no lo es, al vincular y al cambiar la variable, y
   dice qué rack lo impide. «Fondos» solo admite de 1 a 4.
4. **Un conteo vinculado cambia el rack como si se escribiera el número en su campo**, desde la ventana o al cambiar la variable: crece por
   el final, y lo nuevo copia el último (un fondo nuevo copia el fondo 1) con los valores que se ven y sin vínculos; encoge por el final, y lo
   que se quita se lleva sus vínculos. Cuando lo hace un cambio de variable, el aviso del cambio dice qué rack cambia de forma y cómo.
5. **Un conteo es la estructura misma**: no guarda un número aparte. Desvincularlo deja el rack como está.
6. **La cantidad de parrillas** vacía sigue siendo «las que quepan» a mano; un vínculo da un entero y, como el campo, rechaza las que no caben.
7. **Compatibilidad.** El formato del rack no cambia: una versión anterior rechaza, sin dañarlo, un rack con uno de estos campos vinculado.
   El registro gana el tipo Número: **una versión anterior no lee las variables de un dibujo que tenga una variable de número**. El editor
   clásico no crea variables de número ni vincula estos campos; las enseña con su valor.

## 4. Puntos que toca

`ProjectVariables/VariableType`, `ProjectVariablesBatch` y `ProjectVariableMutationPreflight` (el tipo Número y sus fórmulas; el rack que
cambia de forma con la variable); `LinkedPropertyDomains` (los enteros); `SelectiveLinkedProperties`, `SelectiveLinkedValues`, `SelectivePlace`
y `Systems/Selective/SelectiveEffectiveDesignResolver` (las filas nuevas y el paso de los conteos); `Persistence/SelectivePalletDesignDocument`
(el documento que sigue la forma); `Systems/Selective/SelectiveChangeReview` (el aviso); `VentanaRackCad/SelectiveDraftEditor` (los campos
como filas y elementos). En `RackCad.UI`, la página «Variables», el editor del Selectivo, el panel de seguridad y la ventana clásica de
variables.

## 5. Coordinación

`feature/selectivo-mezzanine` (I-75) y `feature/plantillas-cabecera` (I-76) tocan el documento del Selectivo y el editor: la unidad que
integre después resuelve los cruces. Se integra después de los Lotes 02 a 07, que esperan la validación del Owner.

## 6. Pruebas

El tipo nuevo (crear, guardar, leer, fórmulas con números y longitudes, que un Sí/No y una lista siguen fuera); cada campo del §1 vinculado,
cambiado por la variable y desvinculado, desde el borrador y desde un rack dibujado; los enteros; los conteos que crecen y encogen, con los
vínculos que se van y los elementos nuevos sin vínculo; el aviso del cambio; plantillas; que una versión que no conoce el tipo no daña el
registro; el clásico. Suites completas Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L08-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

Pendiente.
