---
schema: rackcad-initiative/v2
id: I-79-L07
title: Torres de picking — Lote 7, la torre por frente, con los bloques que ya existen
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L07 (Lote 7; la torre se describe frente por frente en una matriz, con túneles y «Avanzado», y se arma con las cabeceras, separadores, largueros y camas de RackCad)
archetype: EXTENSION
materiality: [persistence, drawing-format, ui]
branch: feature/i79-l07-la-torre-por-frente
base_branch: feature/i79-l06-las-camas-de-los-carriles
priority:
size:
depends_on: [I-79, I-79-L06]
conflicts_with: []
hot_files: [src/RackCad.Plugin/Systems/Shared/RackUpdateAllScope.cs, src/RackCad.Plugin/Drawing/LateralHeaderDrawer.cs]
coordination_strategy: rama propia apilada sobre la del Lote 6, con main mezclado; los motores del Dinámico y del Push Back se usan tal como están
context_packs: [autocad-plugin]
consumes: [I-79 Lotes 1 a 6 (READY FOR OWNER VALIDATION), I-76 (la memoria de piezas de «Actualizar todas»)]
extends: [I-79 Lote 4 — la torre guardada, I-79 Lote 5 — la torre en la ventana]
introduces: ["la torre de picking por frente", "el esquema 2.0 de la torre", "el «Avanzado» de la torre"]
discovery_ref: docs/initiatives/I-79-torres-de-picking.md §5 y §7
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L07-la-torre-por-frente.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/adr/0076-la-torre-de-picking-por-frente.md]
evidence_ref: docs/initiatives/I-79-L07-la-torre-por-frente.md §5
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

# I-79 Lote 7 — La torre por frente, con los bloques que ya existen

Proceso corto (CD-L03-05). El rumbo lo dio el Owner el 2026-12-18 y lo confirmó sobre una muestra de la página
([decisiones](../automation/decisions/I-79.md) §11, con sus palabras). Reemplaza la descripción de la torre de los Lotes 1 a 6, que era un solo
corte para todos los frentes. La decisión de fondo está en [ADR-0076](../adr/0076-la-torre-de-picking-por-frente.md).

## 1. Qué hace

1. **La torre se arma con los bloques de RackCad**: cabeceras formadas o estructurales, separadores, largueros, camas con sus rodillos y frenos, y
   tarimas. Ninguna geometría propia ni bloque provisional.
2. **Una matriz por frente**: cada columna es un frente y cada renglón un nivel, con el piso abajo. Se eligen una o varias celdas, o un frente o
   nivel entero, y se dice qué lleva cada lado: Push Back, Dinámico, tarimas en el piso, nada, o una cama de Dinámico que cruza la torre. Un
   frente puede ser de tarimas, pasillo o estar en blanco, y tener su propio ancho.
3. **El túnel**: ancho, alto libre, alto de la viga y fondo de las cabeceras de arriba; o una torre sin túnel central.
4. **Túneles transversales**: los que hagan falta, cada uno de un lado y de un frente a otro.
5. **«Avanzado»**: el fondo de cada cabecera y de cada separador, uno por uno, sobre una tira que los enseña en orden. Una caja vacía vuelve al
   fondo calculado.
6. **Las vistas**: un corte por cada grupo de frentes iguales, la vista frontal de cada lado, una planta por nivel, la tabla de posiciones y la
   de piezas de la estructura. La página enseña dos mientras se edita.
7. **El BOM** sale de los mismos motores: cabeceras, postes sueltos, separadores, largueros y camas con sus piezas.
8. **Lo guardado** pasa al esquema 2.0. Una torre de los Lotes 4 a 6 no se abre, y lo dice.

## 2. Fuera

- **La viga del túnel**: su alto aparta el lugar, pero no se dibuja ni se cuenta. El Owner: «la colocación de esas vigas de túneles las podemos dejar
  para después».
- Seguridad, accesos y cotización de la torre.
- El alto de una cabecera sola, y cambiar una pieza de cabecera por separador o al revés: «Avanzado» solo cambia fondos.
- La capacidad de carga: la torre no guarda el peso de la tarima.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Domain | `Systems/PickTower/PickTowerRack.cs`: la torre como valor (reemplaza a `PickTowerSection.cs`) |
| Application | `Systems/PickTower/`: la fila de módulos (`PickTowerLayout`), las reglas, los motores y el dibujo (`PickTowerPlans`, `PickTowerViews`), el BOM, la edición y el ejemplo; `Persistence/PickTowerDocument.cs`: esquema 2.0; las puertas de la ventana |
| UI | `VentanaRackCad/`: la página «Torre de picking» nueva, sus renglones y su vista previa |
| Plugin | `Drawing/PickTower/`, el manejador, la puerta y RACKTORRE. **Compartidos:** `RackUpdateAllScope` (la memoria de piezas se puede usar fuera de «Actualizar todas») y `LateralHeaderDrawer` (la pregunta que hace a esa memoria) |
| Pruebas | Core: diseño, reglas, edición, vistas, BOM y fuente del Plugin; UI: la página |

## 4. Pruebas y validación

- **Core**: todo lo de arriba sin AutoCAD; suite Core completa en local.
- **UI**: la página (modelo y vista); las que abren ventanas corren en CI.
- **Dibujo real**: AutoCAD en modo consola, con la biblioteca de bloques de verdad: insertar la torre estructural y la formada, reabrirla,
  cambiarla en «Avanzado» y actualizarla, y mirar cada vista en una imagen.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta.

## 5. Resultado

**Reemplazado para la Owner Validation por el [Lote 8](I-79-L08-la-torre-como-los-demas-editores.md).** El Owner usó este DLL el 2026-12-18 en una
revisión rápida y encontró cinco puntos; el Lote 8 los corrige y trae todo lo de este lote. Esa revisión no es una Owner Validation, que sigue
pendiente, igual que la integración en main: las dos son del Owner. Lo de abajo es el resultado con el que se entregó.

- **Candidato:** `8fd1c1601192bdf4b8d834effe019236dacf9afd`, el código tras la revisión independiente, con `main` (`a2be103d0`) mezclado.
- **DLL Debug:** `D:\i79-l07-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256
  `5D1F3D7C8CB56DBA139D8D717862DA942632194C497CC2B0E9A11253DE626854`. Está en un worktree separado, detached en el Candidato. Ya trae lo de `main`; no trae la rama de mezzanines modulados.
- **Guía:** [I-79-L07-ov-guide.md](../automation/evidence/I-79-L07-ov-guide.md), once casos: diez en un dibujo nuevo y uno en una copia de un
  dibujo del Owner. Reemplaza las guías de los Lotes 1 a 6.
- **Decisiones:** D-53 a D-67 ([decisiones](../automation/decisions/I-79.md) §11; la D-66 es lo que encontró la revisión), aceptadas por delegación.
  [ADR-0076](../adr/0076-la-torre-de-picking-por-frente.md).

| Prueba | Resultado |
|---|---|
| Core de la torre (`PickTower`), en local | 73 correctas |
| Página de la torre (`RackCadPickTowerPageTests`), en local | 50 correctas |
| CI del Candidato (ejecución 50373027376) | Correcta en los 4 trabajos: Core completa, 22,976 correctas, 0 fallos y 403 omitidas; UI completa, 4,517 correctas, 0 fallos y 48 omitidas |
| Dibujo real: AutoCAD en modo consola, con la biblioteca de bloques de verdad y el DLL que se entrega | Correcto. Insertar la torre estructural tardó 8.1 segundos y la formada 3.9, trece vistas cada una, sin ningún bloque faltante; reabrir da la misma torre; cambiar el fondo de una cabecera y de un separador, quitar un nivel y actualizar tardó 2.3 segundos (12 vistas redibujadas y 1 borrada) |
| Sensibilidad | 41 errores puestos a propósito, uno a la vez, y los 41 detectados: 37 sobre `d0f8457bb` (el código tras la revisión) y 4 sobre el Candidato. Dos se escaparon al principio (la tolerancia de 2" con la que una cama llega a su poste y el tope visto de punta) y sus pruebas se reforzaron |
| Revisión independiente | Sin daño a dibujos: 3 mayores y 8 menores, todos corregidos y con su prueba (D-66) |

**Lo que el proceso corto omite:** la suite Core completa corrió en la CI, no en esta computadora, que comparten tres sesiones; las pruebas que
abren ventanas también corren solo en la CI; y hubo una sola revisión, cuyas correcciones, y el cambio D-67, no se volvieron a revisar
aparte (los cubren sus pruebas, la CI y el dibujo real).

**Sin prueba de humo en la pantalla.** El dibujo se comprobó en AutoCAD sin ventana. La página se comprobó con sus pruebas y con su modelo, paso por
paso, en los casos 3 a 7 de la guía. La Owner Validation es la primera vez que alguien usa la página nueva dentro de AutoCAD.
