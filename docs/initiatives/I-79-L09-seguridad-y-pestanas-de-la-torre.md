---
schema: rackcad-initiative/v2
id: I-79-L09
title: Torres de picking — Lote 9, las pestañas de los demás editores y los elementos de seguridad
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L09 (Lote 9; la página en seis pestañas, botas, protectores laterales, desviadores, defensas y guías de entrada, partidas del BOM y propiedades)
archetype: EXTENSION
materiality: [persistence, ui]
branch: feature/i79-l09-seguridad-y-pestanas-de-la-torre
base_branch: feature/i79-l08-la-torre-como-los-demas-editores
priority:
size:
depends_on: [I-79, I-79-L08]
conflicts_with: []
hot_files: [src/RackCad.UI/VentanaRackCad/RackCadSafetyPanel.cs, src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Shortcuts.cs, src/RackCad.Application/BomItems/RackItemMetrics.cs, src/RackCad.Plugin/VentanaRackCad/RackCadUpdateAllCommands.cs]
coordination_strategy: rama propia apilada sobre la del Lote 8; la torre se agrega como un sistema más en las piezas compartidas, sin cambiar lo que hacen con los otros
context_packs: [autocad-plugin]
consumes: [I-79-L08 (la torre como los demás editores), I-77 (partidas calculadas del BOM), I-64 (seguridad y propiedades en la ventana)]
extends: [I-79 Lote 8 — la torre como los demás editores]
introduces: ["la torre con elementos de seguridad", "la página de la torre en pestañas", "las partidas y las propiedades de la torre"]
discovery_ref: docs/automation/decisions/I-79.md §13
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L09-seguridad-y-pestanas-de-la-torre.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/adr/0080-seguridad-y-pestanas-de-la-torre-de-picking.md]
evidence_ref: docs/initiatives/I-79-L09-seguridad-y-pestanas-de-la-torre.md §5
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

# I-79 Lote 9 — Las pestañas y los elementos de seguridad de la torre

Proceso corto (CD-L03-05). El alcance son los dos puntos que el Owner pidió al recibir el DLL del Lote 8
([decisiones](../automation/decisions/I-79.md) §13, con sus palabras). La decisión de fondo está en
[ADR-0080](../adr/0080-seguridad-y-pestanas-de-la-torre-de-picking.md).

## 1. Qué hace

| Lo que pidió el Owner | Cómo queda |
|---|---|
| «está todo mezclado en una sola ventana, en los otros sistemas está separado por pestañas» | Seis pestañas, con los nombres y el orden de los demás editores: Rack, Matriz, Extremos y seguridad, Avanzado, Partidas del BOM y Propiedades. El nombre, los botones, los errores y los avisos quedan arriba, a la vista en todas |
| «Partidas del bom, propiedades» | Las dos pestañas de los demás editores, que la torre no tenía: piezas propias en el BOM, con fórmulas sobre las medidas de la torre, y propiedades personalizadas. RACKPROPIEDADES sobre una torre abre su pestaña |
| «hacen falta los elementos de seguridad, botas, laterales, desviadores, defensas, guías de entrada» | Se eligen por poste en «Extremos y seguridad», con la tabla y el inspector de los demás editores; la guía de entrada, por celda. Se dibujan en los cortes, las frontales y las plantas, se cuentan en el BOM y se guardan con la torre |
| «replica lo máximo posible la interfaz» | Además: el inspector al lado de la matriz, `Mayús` para elegir un rango, la marca «G» en las celdas con guía y la lista de datos calculados |

Una torre guardada antes abre sin seguridad y se dibuja igual; cada familia se agrega en su inspector.

## 2. Fuera

- **Variables en los campos de seguridad** (D-91). Las demás cajas de la torre las siguen aceptando.
- **Dibujar las vigas de los túneles**: siguen para después, como pidió el Owner.
- Accesos, cotización y la biblioteca de diseños de la torre.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Domain | `Systems/PickTower/PickTowerRack.cs`: la lista de seguridad |
| Application | `Systems/PickTower/`: las reglas (`PickTowerSafetyRules`), la colocación (`PickTowerSafetyPlan`), las vistas y el BOM; `Persistence/PickTowerDocument.cs`: dato opcional, mismo esquema 2.0; `BomItems/`: las medidas de la torre; `VentanaRackCad/`: la tabla por poste (`PickTowerSafetyTable`) y las puertas, con las partidas y las propiedades |
| UI | `VentanaRackCad/`: la página en pestañas y la torre en el panel compartido de seguridad |
| Plugin | Insertar, abrir, «Actualizar», «Actualizar todo» y el BOM, con las partidas y las propiedades |
| Pruebas | Core: reglas, colocación contra el Dinámico, BOM, partidas, puertas y fuente del Plugin; UI: la página y la ventana |

**Compartido con otras ramas:** el panel de seguridad y las medidas del BOM reciben un sistema más. No cambia lo que hacen con los demás racks.

## 4. Pruebas y validación

- **Core y UI**: las de la torre y las de la seguridad de los demás sistemas, en local; las dos suites completas en la CI.
- **Dibujo real**: AutoCAD en modo consola, con la biblioteca de bloques de verdad: insertar, reabrir, cambiar la seguridad y actualizar.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta.

## 5. Resultado

**READY FOR OWNER VALIDATION.** La Owner Validation y la integración en main son del Owner y siguen pendientes. Reemplaza al Lote 8 para esa validación.

- **Candidato:** `2a18730b343fbbe0a338d116dd73d5ab43d044cd`, el código tras la revisión independiente.
- **DLL Debug:** `D:\i79-l09-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256
  `345875BB65E737BE8D3DF014BE4AFE235A79AF394235E3BCD16673BA7A7688C9`. Está en un worktree separado, detached en el Candidato. Los DLL de los Lotes 7 y 8 no se tocaron.
- **Guía:** [I-79-L09-ov-guide.md](../automation/evidence/I-79-L09-ov-guide.md), trece casos: doce en un dibujo nuevo y uno en una copia de un dibujo
  del Owner.
- **Decisiones:** D-79 a D-93 ([decisiones](../automation/decisions/I-79.md) §13; D-92 y D-93 son lo que encontraron la revisión y el recorrido de la
  guía), aceptadas por delegación. [ADR-0080](../adr/0080-seguridad-y-pestanas-de-la-torre-de-picking.md).

| Prueba | Resultado |
|---|---|
| Core de la torre, en local | 121 correctas |
| Página de la torre (`RackCadPickTower…`), en local | 87 correctas |
| CI del Candidato (ejecución 50446740233) | Correcta en los 4 trabajos: Core completa, 23,024 correctas, 0 fallos y 403 omitidas; UI completa, 4,554 correctas, 0 fallos y 48 omitidas |
| Compilación Release | 0 advertencias y 0 errores |
| Dibujo real: AutoCAD en modo consola, con la biblioteca de bloques de verdad y el DLL que se entrega | Correcto, sin bloques faltantes. Insertar la torre estructural tardó 4.9 segundos y la formada 6.4, catorce vistas cada una, con la computadora compartida. Las piezas de seguridad dibujadas son las del BOM: 58 botas, 4 protectores laterales, 264 desviadores, 62 defensas y 64 guías de entrada. La torre sin seguridad se dibuja igual que la que la lleva, menos esas piezas, y sobre los túneles transversales no hay nada en el piso. «Insertar vista…» sobre una torre anterior, con seguridad y una partida: de 5 a 14 vistas, una sola identidad y un solo diseño. «Actualizar» sin defensas, con desviadores solo en el lado A y dos partidas: 14 vistas redibujadas en 7.1 segundos, un solo diseño y sin avisos |
| Sensibilidad | 47 errores puestos a propósito, uno a la vez, sobre el código del Candidato: 46 detectados. Tres se escaparon al principio (el larguero que manda al desviador entre dos camas distintas, el inicio de otro rango con `Mayús`, y las partidas en «Actualizar todo»); sus pruebas se reforzaron y ya los detectan. El que queda no cambia ningún resultado: marcar la guía en un Push Back, cuyo motor no la lee |
| Revisión independiente | Sin daño a dibujos guardados ni a los demás sistemas: 1 mayor y 2 menores, todos resueltos y con su prueba (D-92 y D-93). El recorrido de la guía encontró uno más, también resuelto (D-93) |

**Lo que el proceso corto omite:** la suite Core completa corrió en la CI, no en esta computadora, que comparten varias sesiones; las pruebas que
abren ventanas también corren solo en la CI; y hubo una sola revisión, cuyas correcciones no se volvieron a revisar aparte (las cubren sus
pruebas, la CI, los errores a propósito y el dibujo real).

**Sin prueba de humo en la pantalla.** El dibujo se comprobó en AutoCAD sin ventana, y la página, con sus pruebas y con su modelo, paso por paso, en
los casos 1 a 6, 8, 9 y 12 de la guía. La Owner Validation es la primera vez que alguien usa la página nueva dentro de AutoCAD.
