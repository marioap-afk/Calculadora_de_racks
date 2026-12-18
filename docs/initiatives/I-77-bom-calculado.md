---
schema: rackcad-initiative/v2
id: I-77
title: BOM calculado — partidas con cantidad por fórmula (ID23)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-77
delivery_unit: I-77 (partidas calculadas del BOM del Selectivo: motor, BOM, exportación, ventana RackCad y biblioteca)
archetype: NEW ARCHITECTURE
materiality: [M-02, M-04, M-05, M-06]
branch: architecture/bom-calculado
base_branch: main
priority:
size:
depends_on: [I-49, I-63, I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10, I-74-L11, I-74-L12, I-74-L13, I-74-L14, I-74-L15, I-74-L16, I-74-L17, I-74-L18, I-74-L19]
conflicts_with: [fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md, docs/adr/README.md]
coordination_strategy: rama propia desde main 9bddb466, con el Lote 19 de I-74 apilado; se integra después de los Lotes 02 a 19; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors]
consumes: [Expression Engine (ADR-0038), Computed Parameters & Project Summary (ADR-0049), BOM por componentes]
extends: [Computed Parameters (ADR-0049, la vía de ID23)]
introduces: [Partidas calculadas del BOM, "Métricas del rack para las partidas (fondos, niveles, postes, placas base, largueros y posiciones de tarima)"]
discovery_ref: docs/initiatives/I-77-bom-calculado.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-77-bom-calculado.md §7
decision_refs: [docs/automation/decisions/I-77.md, docs/adr/0063-partidas-calculadas-del-bom.md]
evidence_ref: docs/initiatives/I-77-bom-calculado.md §8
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

# I-77 — BOM calculado: partidas con cantidad por fórmula (ID23)

Proceso corto (CD-L03-05): **este es el único documento del bloque**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-77.md). La decisión de arquitectura: [ADR-0063](../adr/0063-partidas-calculadas-del-bom.md),
aceptado el 2026-12-15.

## 1. Objetivo

El Owner pidió «los campos calculados de BOM» (ID23). Su ejemplo: la cantidad de guías es `Rack.Frentes * 2`.

Cada Selectivo puede llevar **partidas calculadas**: una pieza del catálogo que el rack no dibuja y la fórmula de cuántas son. El BOM del rack, el total
del dibujo y los archivos que se exportan las cuentan, siempre enteras y hacia arriba, y dicen cuáles salen de una fórmula.

## 2. Fuera

- Costos, precios y proveedores. Partidas de texto libre («Flete»): solo piezas del catálogo.
- Condiciones en las fórmulas, como en ADR-0038. Que una variable del proyecto lea `Rack.*` (ADR-0049).
- El editor clásico (ADR-0052). Dinámico, Push Back y Cantiléver, hasta que tengan sus métricas (ADR-0063 §7).

## 3. Cómo funciona

1. **Pestaña «Partidas del BOM»** del Selectivo en la ventana RackCad, antes de «Propiedades»: la pieza se elige en una lista del catálogo, la cantidad
   se escribe como fórmula y al lado se ve lo que da con el borrador como está. El largo es opcional.
2. **Una fórmula** usa números, `+ - * /`, paréntesis, `MIN`, `MAX`, `ABS`, las variables de longitud y de número del dibujo y las medidas del rack:

   | Medida | Qué cuenta |
   |---|---|
   | `Rack.Frentes` | frentes del rack (los del fondo 1), también los vacíos |
   | `Rack.FrentesVacios` | frentes sin ninguna tarima |
   | `Rack.Fondos` | fondos del rack |
   | `Rack.Niveles` | niveles de carga del frente que más tiene, con el del piso |
   | `Rack.Postes` | postes de todas las cabeceras, como en el BOM |
   | `Rack.PlacasBase` | placas base, como en el BOM |
   | `Rack.Largueros` | largueros delanteros y traseros, como en el BOM |
   | `Rack.PosicionesTarima` | tarimas que caben en el rack, las de todos los fondos |

3. **La cantidad no se guarda**: se calcula cada vez que se pide el BOM. Si una no se puede calcular, el rack no tiene BOM y se dice cuál y por qué.
4. **Son parte del borrador**: «Actualizar» e «Insertar» las escriben con el rack, «Descartar» las quita, y una sin corregir no deja escribir.
5. **Viajan con el rack**: al duplicarlo, al copiarlo y a la biblioteca, donde la fórmula va con los nombres de las variables.
6. **Las variables que usan** no se eliminan mientras una partida las use. Cambiar su valor no vuelve a dibujar el rack.
7. **El BOM y el Excel** dicen cuántas son calculadas. Sin partidas, los archivos son los de antes.

## 4. Puntos que toca

`Application/BomItems` (nuevo: piezas, métricas, fórmula, partidas, borrador y variables que usan), `Expressions` y `PersistedBoundExpressionJson` (el
espacio `rack`, solo dentro de una partida), `Bom` (la parte calculada y los cuatro exportadores), `SelectivePalletDesignDocument`, `ProjectVariables` (eliminar
una variable) y la puerta de la ventana. En `RackCad.UI`, el editor del Selectivo, la página «BOM» y la página «Variables». En el Plugin, el BOM del Selectivo,
RACKBOMTOTAL y las órdenes que abren y escriben un Selectivo.

## 5. Coordinación

Se integra después de los Lotes 02 a 19 de I-74, que esperan la validación del Owner.

## 6. Pruebas

Las medidas contra el BOM del mismo rack; la cuenta y su redondeo; los errores y su texto; el BOM, el total y los archivos con y sin partidas; las
variables que usan; guardar, abrir, escribir, insertar, duplicar y la biblioteca; y la pestaña. Suites Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-77-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- Revisión independiente: en las decisiones, §6.
- Candidato, pruebas y DLL: en la guía de validación.
- Sin probar en AutoCAD. Owner Validation e integración sin autorizar.
