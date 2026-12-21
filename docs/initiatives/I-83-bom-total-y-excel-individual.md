---
schema: rackcad-initiative/v2
id: I-83
title: BOM, «Total del dibujo» sin juntar partidas distintas y Excel del rack con tabla
type: fix
status: integrated
workflow: V2
conceptual_initiative: I-83
delivery_unit: I-83 (una sola unidad funcional; hallazgos H81 y H82 del Owner)
archetype: EXTENSION
materiality: []
branch: codex/i83-bom-excel
base_branch: main
priority:
size:
depends_on: [I-68, I-77]
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde 659ca8e61; cambios mínimos en src/RackCad.Application/Bom y en el texto de la página BOM; pruebas nuevas en archivos nuevos; I-79 (Lote 12) toca RackBomReadingTests.cs en otro método
context_packs: [delivery-validation]
consumes: [I-68 contrato del Excel consolidado (Por rack, Total del dibujo, Resumen)]
extends: []
introduces: []
discovery_ref: docs/automation/evidence/I-83-evidence.md §2
freeze_ref: docs/initiatives/I-83-bom-total-y-excel-individual.md §4
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-83-bom-total-y-excel-individual.md §6
decision_refs: []
evidence_ref: docs/automation/evidence/I-83-evidence.md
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

# I-83 — BOM, «Total del dibujo» sin juntar partidas distintas y Excel del rack con tabla

## 1. Identidad y agrupación

Una iniciativa y una sola unidad de entrega, con un solo gate funcional. Corresponde a los hallazgos H81 y H82 del Owner. Abierta por orden del
Owner en el encargo nocturno del 2026-12-20 (caso (d) de [WORKFLOW](../WORKFLOW.md) §2), con proceso corto.

## 2. Problema

- **H81.** «Total del dibujo» (la pestaña de la página BOM, la hoja del Excel consolidado y el CSV consolidado) une los componentes por categoría,
  longitud y receta de piezas, sin mirar perfil ni descripción, y se queda con la primera descripción. Dos camas de distinto BFR, o dos componentes
  con el mismo largo y distinta descripción, salen como una sola partida. Es el hallazgo ya registrado por I-68 (propuesta v2, §7) y que la
  página señala hoy con «Esta partida junta descripciones distintas».
- **H82.** El Excel del BOM de un solo rack es una hoja plana: sin tabla de Excel ni filtros.

## 3. Objetivo

- **H81.** La partida del total se identifica por categoría, perfil, descripción, longitud y receta (cada pieza con su categoría, perfil,
  descripción, longitud y cantidad). Las partidas de verdad iguales se siguen sumando, multiplicadas una sola vez por las copias de cada rack.
- **H82.** La hoja «Lista de materiales» del Excel de un rack es una tabla nativa de Excel con filtros, con los mismos encabezados y los mismos
  números de hoy. Sin tabla dinámica.

## 4. Alcance, invariantes y no-objetivos

Invariantes:

1. Dos componentes que difieren en perfil o descripción, o en la descripción de alguna pieza, no se juntan en el total. No cuentan como
   diferencia las mayúsculas, los espacios al principio o al final ni varios espacios o saltos de línea seguidos (una pieza personalizada es la
   misma con cualquier mayúscula, I-77 Lote 3, y la etiqueta del catálogo de una pieza dibujada no se compacta, la de una partida sí).
2. Dos componentes iguales en todo eso se juntan, aunque sus piezas vengan en otro orden o una pieza venga partida en dos renglones iguales.
3. La cantidad del total es la suma de cantidad × copias de cada rack; «Calculadas» suma igual. Las cantidades de las piezas no cambian.
4. «Por rack» y «Resumen» del Excel consolidado no cambian (contrato de I-68), ni el CSV consolidado salvo por las partidas que ya no se juntan.
5. Un rack suelto (cabecera o cama sola) es un componente cuya descripción es el nombre del rack: el nombre no es identidad comercial, así que dos
   racks sueltos con las mismas piezas se siguen juntando, como hoy, y la página lo sigue señalando.
6. El Excel de un rack tiene una tabla nativa sobre toda su hoja, con cero, una o muchas filas, con texto con tildes y con números como números.
7. La unión de las partidas del BOM de un rack (`RackBomItems`, I-77) no cambia.

No-objetivos: el Cotizador, la consolidación física (H80), los costos, los editores, la tabla dinámica en el Excel de un rack y el editor clásico.

Límites conocidos (decisiones del Owner, se conserva el comportamiento vigente):

- **Push Back no dice el BFR de sus camas.** Su BOM da a cada cama categoría, perfil y descripción «Cama» y las agrupa solo por longitud, así que dos
  Push Back de distinto BFR y el mismo largo siguen saliendo como una partida. El total no puede separar un dato que el BOM no tiene; arreglarlo es
  cambiar el BOM de Push Back, fuera de este alcance. El Dinámico sí lo dice («Cama · BFR 2"»).
- **El perfil de una cabecera es el de su poste izquierdo.** Una cabecera con postes de distinto perfil a cada lado, girada en un rack y sin girar en
  otro, tiene las mismas piezas y otro perfil: ahora son dos partidas.
- Por usar el mismo exportador, la ventana clásica del BOM de un rack también exporta la tabla, y `RACKBOMTOTAL` usa la clave nueva.

## 5. Coordinación

I-79 (Lote 12) cambia otro método de `tests/RackCad.Tests/Workspace/RackBomReadingTests.cs`. Las otras dos iniciativas de la misma noche (I-82 y la
de variables) no tocan el BOM; las tres añaden una fila en `docs/ROADMAP.md`.

## 6. Validación del Owner

Con el DLL del Candidato, en un dibujo de prueba con dos Dinámicos de distinto BFR y el mismo largo de cama, y varias copias (dos Push Back no
sirven: ver los límites del §4):

| OV | Qué se hace | Qué se espera |
|---|---|---|
| OV-1 | Página BOM › «Total del dibujo» | Las dos camas salen en partidas separadas, cada una con su descripción y su suma |
| OV-2 | Exportar el total a Excel | «Total del dibujo» tiene las mismas partidas que la página; «Por rack» y «Resumen» como hoy |
| OV-3 | Exportar el BOM de un rack a Excel | La hoja es una tabla de Excel con filtros; los números se suman en Excel |

## Cierre conjunto del 2026-12-21

BOM consolidado por identidad de partida y tabla nativa de Excel para un rack. [Validación y alcance final](../automation/evidence/I-82-I-87-conjunta.md).
