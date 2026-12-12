---
schema: rackcad-initiative/v2
id: I-74-L04
title: Ampliación del sistema paramétrico — Lote 04, vínculos por elemento (Selectivo)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L04 (Lote 04; la «U2» de CD-L03-26)
archetype: NEW ARCHITECTURE
materiality: [M-01, M-02, M-03, M-04, M-05, M-06, M-07, M-08]
branch: architecture/ampliacion-sistema-parametrico-l04
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, feature/selectivo-mezzanine, feature/plantillas-cabecera]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main, apilada sobre la rama del Lote 03 (merge 5091df02); se integra después de los Lotes 02 y 03; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence, autocad-plugin]
consumes: [I-74-L03 (READY FOR OWNER VALIDATION, Candidato cd50e3af; consumido desde su rama)]
extends: [Linked Properties — extension de I-74 Lote 03 (catálogo de una fila por medida)]
introduces: [Lugar de un vínculo (SelectivePlace)]
discovery_ref: docs/initiatives/I-74-L04-vinculos-por-elemento.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L04-vinculos-por-elemento.md §7
decision_refs: [docs/automation/decisions/I-74-L04.md]
evidence_ref: docs/initiatives/I-74-L04-vinculos-por-elemento.md §8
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

# I-74-L04 — Vínculos por elemento (ID22) — Lote 04

Proceso corto (CD-L03-05, confirmado por el Owner: «Hay que terminar el lote 03, luego usamos el proceso corto»): **este es el único documento
del lote**, con pruebas automáticas, una sola revisión al final y la validación del Owner. Riesgo declarado al Owner: un error puede aparecer
más tarde que con rondas intermedias. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L04.md). Decisión de
arquitectura: [ADR-0056](../adr/0056-vinculos-por-elemento-del-selectivo.md), **aceptado** por el Owner el 2026-12-12.

## 1. Objetivo

Hasta el Lote 03 solo se vinculan medidas de todo el rack o de una familia de seguridad (6). Este lote permite que **cada fondo, separación,
frente, celda y poste guarde su propio vínculo**, y activa de una vez las medidas numéricas que viven ahí (10) y el ancho de parrilla (1).

| # | Medida | Dónde vive | Números válidos | Vacío |
|---|---|---|---|---|
| 1 | Ancho de parrilla | familia parrilla | mayor que cero | ancho de la tarima |
| 2 | Profundidad de tarima | fondo | mayor que cero | — |
| 3 | Profundidad de cabecera | fondo | mayor que cero | tarima − 6 in |
| 4 | Separación entre fondos | separación | mayor que cero | — |
| 5 | Elevación del larguero a piso | frente de un fondo | cero o más | — |
| 6 | Altura manual de cabecera | frente de un fondo | mayor que cero | calculada |
| 7 | Ancho de tarima | celda | mayor que cero | — |
| 8 | Alto de tarima | celda | mayor que cero | — |
| 9 | Largo de larguero | celda | mayor que cero | calculado |
| 10 | Claro debajo | celda | mayor que cero | automático |
| 11 | Peralte propio de un poste | poste | mayor que cero | el del rack |

## 2. Fuera

Longitud de los tramos de «Medio frente» (se escriben juntas con «Aplicar tramos» y deben sumar el ancho del frente: piden su propia regla);
medidas de las cabeceras personalizadas; defensas por poste; peralte del larguero (es una elección del catálogo); elecciones, sí/no y conteos
(CD-L03-02); escala de texto (no es una longitud); plantillas de biblioteca con vínculos (U3, con su ADR); otros sistemas; el editor clásico.

## 3. Cómo funciona

1. **Una fila, muchos lugares.** Cada medida sigue siendo una fila del catálogo (ADR-0055). Si vive en un elemento, su vínculo se guarda con el
   lugar: `selective.cell.palletFront@1.3.2` es el ancho de tarima de N2 del frente 3 del fondo 1. Solo se admite la forma canónica; cualquier
   otra es una propiedad desconocida y el rack no se abre, como hoy.
2. **La posición identifica al elemento** porque el Selectivo solo crece y mengua por el final.
3. **El formato guardado no cambia**: mismo mapa de vínculos y misma línea de esquema «2.0». Una versión anterior rechaza el rack con vínculos que
   no conoce, sin dañarlo.
4. **Quitar el elemento quita su vínculo; uno nuevo nace con número** (CD-L03-04), aunque copie las medidas del vecino.
5. **Un campo de la ventana escribe en varios lugares a la vez** (la selección × los fondos de la vista, o todo el rack). Si coinciden, muestra el
   vínculo; si difieren, «Varía». Vincular con varias celdas elegidas da a cada una su propio vínculo. Desvincular deja a cada una con el valor
   que tenía.
6. **Una medida vinculada no cambia por otro camino sin decirlo**: los cambios que la pisarían se rechazan con el motivo. Los dos que quitan la
   medida propia a propósito («Aplicar a todos» del peralte y «Restaurar layout…») quitan también su vínculo, y los dos lo dicen
   antes de hacerlo («con vínculo»).
7. **Las reglas son las mismas que a mano** (CD-L03 «Misma regla que a mano»): la guarda de medio frente se dispara también con las medidas por
   elemento que entran en ella, y el ancho de parrilla lleva su regla de «cuántas caben» al validador común.

## 4. Puntos que toca

`ProjectVariables/` (catálogo, lugares, valores, conciliación, etiquetas), `Systems/Selective/` (resolver, apertura, observación),
`Persistence/SelectivePalletDesignDocument`, `VentanaRackCad/` (borrador, puerta, guarda, inserción) y la ventana en `RackCad.UI`. El editor
clásico solo conserva los vínculos y rechaza el guardado que los pisaría, como en ADR-0055 §7.

## 5. Coordinación

`feature/selectivo-mezzanine` (I-75) y `feature/plantillas-cabecera` (I-76) tocan el documento, el borrador y la ventana: la unidad que integre
después resuelve los cruces. Se integra después de los Lotes 02 y 03, que esperan la validación del Owner.

## 6. Pruebas

Las de contrato del catálogo recorren cada fila nueva en cada lugar: ida y vuelta, resolución, conciliación, borrador, puerta, duplicado y
ventana. Además: forma canónica del lugar, altas y bajas de elementos, campos de varias celdas, vacío = automático, y medio frente. Suites
completas Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: [I-74-L04-ov-guide](../automation/evidence/I-74-L04-ov-guide.md) (se escribe con el candidato). No la ejecuta ni la aprueba la sesión.

## 8. Resultado

**READY FOR OWNER VALIDATION** (2026-12-12). `FINAL_CANDIDATE_SHA` = `922308c35fcac10575f971b19f24e5ac4b73b776`. ADR-0056 **aceptado**
por el Owner el 2026-12-12 ([decisiones §5](../automation/decisions/I-74-L04.md)).

- **Entregado:** las 11 medidas del §1, en la ventana RackCad, desde el borrador y desde un rack ya dibujado. El formato guardado no cambia.
- **Comprobado sobre ese SHA, en una copia limpia:** Core Full 21.685 superadas, 0 fallos, 403 omitidas; UI Full 3.880 superadas, 0 fallos, 48
  omitidas; solución en Release y Plugin en Debug sin advertencias CS, MSB, NU ni NETSDK; CI 49023837937 correcto.
- **Sensibilidad:** nueve sabotajes sobre `1f3fa275`, todos detectados; y las pruebas de las correcciones del Coordinator fallan sin ellas.
- **Tamaño** (medido en `1f3fa275`): en un rack de 480 celdas con 1.923 vínculos, cada gesto tarda como mucho 0,11 s y confirmar, 0,2 s.
- **Revisión única:** Architect APPROVE WITH COMMENTS y Coordinator CHANGES REQUIRED sobre `1f3fa275`; corregido, y el Coordinator da APPROVE
  sobre `92940662`. Después solo cambiaron dos cosas, sin revisión aparte: su comentario menor (`3dd180cd`) y una prueba antigua que suponía que
  la profundidad de tarima no se vincula (`922308c3`). Detalle en [decisiones §4](../automation/decisions/I-74-L04.md).
- **Cambio de uso:** los once campos, cuando se pueden vincular, piden punto decimal, como los demás vinculables; antes admitían también la coma.
- **Sin hacer:** nadie ha recorrido el lote en AutoCAD. La guía sale del código y del catálogo reales, no de una sesión en pantalla.
- **Fuera de este lote:** la Owner Validation de los Lotes 02, 03 y 04, y la integración, que va en ese orden.
