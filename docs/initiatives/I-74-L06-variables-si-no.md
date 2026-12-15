---
schema: rackcad-initiative/v2
id: I-74-L06
title: Ampliación del sistema paramétrico — Lote 06, variables Sí/No para los sí/no (Selectivo)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L06 (Lote 06; los sí/no de CD-L03-02)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l06
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, feature/selectivo-mezzanine, feature/plantillas-cabecera]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main, apilada sobre la rama del Lote 05 (merge 7cd47a3b); se integra después de los Lotes 02 a 05; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence]
consumes: [I-74-L05 (READY FOR OWNER VALIDATION, Candidato a1e4a08a; consumido desde su rama)]
extends: [Linked Properties — extensión de I-74 Lotes 04 y 05; Project Variables — tipo nuevo]
introduces: [Tipo de variable de proyecto Sí/No; dominio sí/no de una propiedad vinculable]
discovery_ref: docs/initiatives/I-74-L06-variables-si-no.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L06-variables-si-no.md §7
decision_refs: [docs/automation/decisions/I-74-L06.md]
evidence_ref: docs/initiatives/I-74-L06-variables-si-no.md §8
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

# I-74-L06 — Variables Sí/No para los sí/no (ID22) — Lote 06

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L06.md). Decisión de arquitectura:
[ADR-0058](../adr/0058-variables-si-no.md), **aceptado** por el Owner el 2026-12-13.

## 1. Objetivo

Hoy una variable de proyecto solo guarda una longitud, y solo las medidas se pueden vincular. El Owner pidió variables de verdadero o falso
para los sí/no, y empezar **solo con variables**: cada sí/no se vincula a una variable Sí/No por su nombre (`=DIBUJAR_PLACA`), sin condiciones.
Este lote lo hace en la ventana RackCad para los sí/no del Selectivo:

| # | Sí/no | Dónde vive |
|---|---|---|
| 1 | Dibujar placa base | rack |
| 2 | Numerar frentes | rack |
| 3 | Numerar niveles | rack |
| 4 | Colocar nombre de rack | rack |
| 5 | Mostrar tarimas | rack |
| 6 | Tope: dibujar también en la frontal | familia tope |
| 7 | Parrilla: dibujar en la frontal | familia parrilla |
| 8 | Parrilla: dibujar en la lateral | familia parrilla |
| 9 | Larguero a piso en N1 | frente de un fondo |

## 2. Fuera

Condiciones y fórmulas en un sí/no (`=ALTO > 200`, «y», «o», «no»): para después, si el Owner lo pide. Las elecciones y los conteos
(CD-L03-02). «Mostrar cotas en» (tres casillas guardadas como un solo valor) y los tramos de un medio frente (se escriben juntos con «Aplicar
tramos»): piden su propio trabajo. El tope y la parrilla de cada celda, y el desviador por poste y nivel: viven en una rejilla de frente y
nivel común a todos los fondos, que no es ninguno de los lugares de ADR-0056, y piden un lugar nuevo. Las casillas que solo cambian la ventana. Otros
sistemas. El editor clásico (ADR-0052).

## 3. Cómo funciona

1. **Un tipo de variable nuevo.** En «Variables», «Nueva variable» crea una longitud, como hasta ahora, y «Nueva variable Sí/No» una
   Sí/No, que se elige con una casilla. Una variable Sí/No vale Sí o No; no tiene fórmula, no entra en la fórmula de una longitud y una longitud no se vincula a un sí/no.
2. **Vincular un sí/no.** Cada sí/no del §1 conserva su casilla, que sigue cambiando el valor como hoy, y gana un campo para vincularlo a una
   variable Sí/No (`=NOMBRE`), con la misma lista de variables, el mismo «En vigor» y el mismo «Desvincular» que una medida. Vinculado, la
   casilla muestra el valor de la variable y no se cambia a mano. Solo se admite el nombre de una variable: cualquier otra fórmula se rechaza
   y dice por qué.
3. **Las mismas reglas que una medida** (ADR-0055 a ADR-0057): se vincula desde el borrador y desde un rack ya dibujado; cada frente guarda
   su propio vínculo; un campo con elementos distintos dice «Varía»; al cambiar la variable, los racks que la usan se vuelven a
   dibujar; «Variables» dice qué racks la usan; una plantilla de la biblioteca guarda el vínculo por su nombre.
4. **Compatibilidad.** El formato del rack no cambia: una versión anterior rechaza, sin dañarlo, un rack con un sí/no vinculado, como ya
   rechaza un vínculo que no conoce (Lote 04). El registro de variables gana el tipo `Boolean`: **una versión anterior no lee las
   variables de un dibujo que tenga una Sí/No** (un tipo que no conoce es un error, por diseño). El editor clásico no crea variables Sí/No ni
   vincula sí/no; si una medida o un sí/no vinculado no le deja escribir, lo dice como hoy.

## 4. Puntos que toca

`ProjectVariables/VariableType`, `ProjectVariablesBatch`, `ProjectVariableDefinitionAuthoring` y `ProjectVariableMutationPreflight` (el tipo y
sus valores); `ProjectVariables/LinkedPropertyDomains`, `SelectiveLinkedProperties`, `LinkedPropertyEditSession` y `BindingInspection` (el
dominio sí/no y solo referencia); `VentanaRackCad/SelectiveDraftEditor` (los sí/no del rack como filas). En `RackCad.UI`, la página
«Variables», el control del sí/no vinculable, el editor del Selectivo y el panel de seguridad.

## 5. Coordinación

`feature/selectivo-mezzanine` (I-75) y `feature/plantillas-cabecera` (I-76) tocan el documento del Selectivo y el editor: la unidad que
integre después resuelve los cruces. Se integra después de los Lotes 02 a 05, que esperan la validación del Owner.

## 6. Pruebas

El tipo nuevo (crear, guardar, leer, rechazar valores que no son Sí/No, no entrar en fórmulas de longitudes); cada sí/no del §1 vinculado,
cambiado por la variable y desvinculado, desde el borrador y desde un rack dibujado; elementos que varían; solo referencia; plantillas; que una
versión que no conoce el tipo no daña el registro; el clásico. Suites completas Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L06-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

**READY FOR OWNER VALIDATION** (2026-12-13). `FINAL_CANDIDATE_SHA` = `137f4ca601bc2f36caacc9921f5f9adb1af0e750`. ADR-0058 **aceptado**
por el Owner el 2026-12-13 ([decisiones §5](../automation/decisions/I-74-L06.md)).

- **Entregado:** el §1 y el §3, con nueve sí/no (supuesto 3 de las [decisiones](../automation/decisions/I-74-L06.md)). Una variable Sí/No se
  crea en «Variables» con «Nueva variable Sí/No» y se elige con una casilla. Cada sí/no conserva su casilla y gana a su lado el campo
  «Variable Sí/No», que admite «Sí», «No» o `=NOMBRE`; vinculada, la casilla muestra la variable y queda gris. El formato del rack no cambia.
- **Comprobado sobre ese SHA:** Core Full local 21.762 superadas, 0 fallos, 403 omitidas; UI Full local 3.903 superadas, 0 fallos, 48 omitidas; CI 49197346853
  correcto en sus cuatro trabajos (Core 21.762 y UI Full 3.903 superadas, 0 fallos); en una copia limpia (`D:\i74-l06-ov`), solución en
  Release y Plugin en Debug sin advertencias CS, MSB, NU ni NETSDK. SHA-256 del DLL: `2F48455F97B7EC1553F2923D619176D4C5D4086163110BCDC3C544094CC10591`.
- **Pruebas del lote:** 45 de núcleo (`LinkedYesNoTests`) y 12 de la ventana (`SelectiveYesNoLinksTests`, `SelectiveYesNoLinksWindowTests`,
  una con la ventana real); los censos del catálogo, de la seguridad y de la ventana cambian a las nueve filas nuevas.
- **Sensibilidad:** al quitar «solo referencia directa», fallan 3 pruebas del núcleo; al dejar la casilla vinculada editable y la de la
  familia sin bloquear, fallan 3 de la ventana.
- **Revisión única:** un revisor independiente sobre `8fc8be06` encontró un fallo (una longitud nueva podía leer una Sí/No desde el editor
  clásico), un aviso perdido al quitar una familia y varios textos; todo corregido en `137f4ca6`. Detalle en
  [decisiones §4](../automation/decisions/I-74-L06.md).
- **Cambio de uso:** las claves de los campos de familia pasan a `topeFrontal`, `parrillaFrontal` y `parrillaLateral` (eran «frontal» dos
  veces); el editor clásico enseña una Sí/No pero no la cambia.
- **Sin hacer:** nadie ha recorrido el lote en AutoCAD. La guía sale del código y de las pruebas con sus mismos textos.
- **Fuera de este lote:** condiciones, elecciones, conteos, «Mostrar cotas en», tramos, tope/parrilla por celda y desviador por poste y
  nivel; la Owner Validation de los Lotes 02 a 06 y la integración, que va en ese orden.

### 8.1 Smoke de la sesión (2026-12-15)

Con los lotes siguientes parados en decisiones del Owner, la sesión recorrió la guía en su propio AutoCAD (sin otro AutoCAD abierto), con
el DLL del Lote 13 (`0fd4880e`), que contiene este Candidato, en un dibujo nuevo en pulgadas. **No es la Owner Validation.**

- **Los siete casos, bien.** `PLACA` (No) y `PISO` (Sí) salen en la lista como «No» y «Sí», sin «in», y «=PLACA + 1» se rehúsa porque
  una Sí/No no entra en una fórmula. «Dibujar placa base» vinculada a `PLACA` se apaga y el rack sale sin placas; `PLACA` = Sí redibuja
  el rack con ellas. El larguero a piso de F1 · N1 vinculado a `PISO` se apaga y solo F1 lo lleva. «Parrilla en la frontal» y «Tope en
  la frontal» siguen a sus variables. «Mostrar tarimas» rehúsa «1», «=PLACA + 0» y un nombre que no es de una Sí/No, con los textos de la
  guía, y Esc lo devuelve. La ventana clásica enseña `PLACA` («Valor: No. Es una variable Sí/No: se cambia en la ventana RackCad, en
  «Variables».») sin cambiarla.
- La guía no cambia: un rack nuevo nace con «Cotas» en «Ninguna», pero esta guía no lo usa.

El Candidato de este lote no cambia. La Owner Validation y la integración siguen sin autorizar.
