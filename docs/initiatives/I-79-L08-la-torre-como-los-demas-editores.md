---
schema: rackcad-initiative/v2
id: I-79-L08
title: Torres de picking — Lote 8, la torre se edita como los demás racks
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L08 (Lote 8; altura calculada, postes que llegan a su larguero, medidas en pulgadas, los botones de los demás editores, variables y plantillas)
archetype: EXTENSION
materiality: [persistence, ui]
branch: feature/i79-l08-la-torre-como-los-demas-editores
base_branch: feature/i79-l07-la-torre-por-frente
priority:
size:
depends_on: [I-79, I-79-L07]
conflicts_with: []
hot_files: [src/RackCad.Application/ProjectVariables/LinkedRackDesign.cs, src/RackCad.Application/VentanaRackCad/DrawingTemplatesRules.cs, src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.cs, src/RackCad.Plugin/VentanaRackCad/RackCadUpdateAllCommands.cs]
coordination_strategy: rama propia apilada sobre la del Lote 7; la torre se agrega como un tipo más en los motores comunes, sin cambiar lo que hacen con los otros
context_packs: [autocad-plugin]
consumes: [I-79-L07 (la torre por frente), I-74 (variables del proyecto), I-76 (plantillas de dibujo)]
extends: [I-79 Lote 7 — la torre por frente]
introduces: ["la torre con variables", "la torre con plantillas de cabecera", "la altura calculada de la torre"]
discovery_ref: docs/automation/decisions/I-79.md §12
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L08-la-torre-como-los-demas-editores.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/adr/0078-la-torre-de-picking-se-edita-como-los-demas-racks.md]
evidence_ref: docs/initiatives/I-79-L08-la-torre-como-los-demas-editores.md §5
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

# I-79 Lote 8 — La torre se edita como los demás racks

Proceso corto (CD-L03-05). El alcance son los cinco puntos que el Owner encontró al usar el DLL del Lote 7
([decisiones](../automation/decisions/I-79.md) §12, con sus palabras). La decisión de fondo está en
[ADR-0078](../adr/0078-la-torre-de-picking-se-edita-como-los-demas-racks.md).

## 1. Qué hace

| Lo que encontró el Owner | Cómo queda |
|---|---|
| «al agregar niveles no recalcula cabecera» | La altura la calculan los niveles, con la regla del Dinámico y del Push Back. La caja «Altura de las cabeceras» vacía es la calculada; una medida escrita se queda fija, y borrarla regresa a la calculada |
| «en los túneles transversales el poste queda arriba del larguero» | Cada tipo de túnel tiene el alto de su viga, y los postes se apoyan en ella. Si un nivel bajo deja su larguero más abajo, los postes bajan hasta él y la página avisa |
| «debería de indicar que es en in la que se introduce» | Cada caja de medida dice «in»; los metros siguen al lado, como antes |
| «los botones se encuentran debajo en lugar de arriba y no hay botón de actualizar» | La página lleva arriba lo mismo que los demás editores: nombre, estado, «Actualizar», «Insertar en el dibujo…» o «Insertar vista…», «Descartar», «Copiar como nueva» y «Cerrar el editor». La torre abierta participa en «Actualizar todo», en el aviso al cerrar la ventana y en «El dibujo cambió…» |
| «No se están aceptando variables ni plantillas de ningún tipo» | Cada número acepta «=» con una variable o una fórmula; el tipo de cabecera, el túnel central y las tarimas, una variable de su lista. La torre acepta las plantillas de cabecera del dibujo. Las páginas «Variables» y «Plantillas» también cambian las torres |

Una torre guardada con el DLL del Lote 7 abre con los mismos datos: su altura se lee como escrita a mano, y su viga, la misma para todos los
túneles. Su dibujo no cambia hasta que se escribe; entonces sus postes de arriba de los túneles bajan hasta su larguero, que es lo que se corrigió.

## 2. Fuera

- **Dibujar las vigas de los túneles**: siguen para después, como pidió el Owner. Su alto aparta su lugar.
- **Las plantillas de frente y de nivel**: guardan celdas de otros sistemas y no tienen una celda de torre.
- Variables en los fondos de «Avanzado», en los frentes de un túnel transversal o en lo que lleva una celda.
- Seguridad, accesos, cotización, la pestaña «Propiedades» y la biblioteca de diseños de la torre.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Domain | `Systems/PickTower/PickTowerRack.cs`: plantilla, vínculos, altura calculada y viga transversal |
| Application | `Systems/PickTower/`: la altura (`PickTowerHeights`), la base de los postes (`PickTowerLayout`), la plantilla (`PickTowerCabeceraTemplate`); `ProjectVariables/`: la torre en la tabla de campos, en su valor efectivo y en «Variables»; `VentanaRackCad/`: su borrador, las puertas, «Plantillas» y «Actualizar todo»; `Persistence/PickTowerDocument.cs`: datos opcionales, mismo esquema 2.0 |
| UI | `VentanaRackCad/`: la página, y la torre en los parciales de la ventana (variables, plantillas, «Actualizar todo», cambios del dibujo) |
| Plugin | «Insertar vista…» y «Actualizar» de la torre; la torre en «Actualizar todo» y en los cambios de variables |
| Pruebas | Core: altura, base de los postes, variables, plantillas, documento, puertas y fuente del Plugin; UI: la página y la ventana |

**Compartido con otras ramas:** los motores de variables y plantillas reciben un tipo más. No cambia lo que hacen con los demás racks.

## 4. Pruebas y validación

- **Core y UI**: las de la torre en local; las dos suites completas en la CI.
- **Dibujo real**: AutoCAD en modo consola, con la biblioteca de bloques de verdad: insertar, «Insertar vista…» con un nivel más y una plantilla,
  reabrir, cambiar, actualizar y mirar los postes de los túneles.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta.

## 5. Resultado

**READY FOR OWNER VALIDATION.** La Owner Validation y la integración en main son del Owner y siguen pendientes. Reemplaza al Lote 7 para esa validación.

- **Candidato:** `6e63cad29f52fb6a8c06d0a2f553555b25bbf67c`, el código tras la revisión independiente, con `main` (`a2be103d0`) ya dentro.
- **DLL Debug:** `D:\i79-l08-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256
  `395AD3B27691D8931EF64072A756488B312B0DB55DF2BCFDFDBB94105FB4A2A8`. Está en un worktree separado, detached en el Candidato. El DLL del Lote 7 no se tocó.
- **Guía:** [I-79-L08-ov-guide.md](../automation/evidence/I-79-L08-ov-guide.md), doce casos: once en un dibujo nuevo y uno en una copia de un dibujo
  del Owner.
- **Decisiones:** D-68 a D-78 ([decisiones](../automation/decisions/I-79.md) §12; D-77 y D-78 son lo que encontró la revisión), aceptadas por
  delegación. [ADR-0078](../adr/0078-la-torre-de-picking-se-edita-como-los-demas-racks.md).

| Prueba | Resultado |
|---|---|
| Core de la torre, de «Actualizar todo» y de las vistas de un rack, en local | 185 correctas |
| Página de la torre (`RackCadPickTower…`), en local | 68 correctas |
| CI del Candidato (ejecución 50415468349) | Correcta en los 4 trabajos: Core completa, 23,005 correctas, 0 fallos y 403 omitidas; UI completa, 4,535 correctas, 0 fallos y 48 omitidas |
| Dibujo real: AutoCAD en modo consola, con la biblioteca de bloques de verdad y el DLL que se entrega | Correcto, sin bloques faltantes: insertar la torre estructural tardó 2.8 segundos y la formada 3.6, trece vistas cada una; reabrir da la misma torre; actualizar con fondos propios y un nivel menos tardó 2.3 segundos (12 vistas redibujadas y 1 borrada); «Insertar vista…» con un nivel más y una plantilla (9 vistas agregadas, una sola identidad y un solo diseño); «Insertar vista…» con un nivel menos (5 agregadas, 1 borrada, y lo dice); y con el nivel 1 a 95", los postes bajan a 98.4" sobre el túnel central y a 90.8" sobre los transversales, hasta sus largueros |
| Sensibilidad | 42 errores puestos a propósito, uno a la vez, y los 42 detectados: 17 sobre `7bfb1595f` (el código antes de la revisión), 24 sobre `046b9d7e7` (tras la revisión, el mismo código del Candidato) y 1 sobre el Candidato. Dos se escaparon al principio (quitar un nivel que tiene su propia variable, y volver al dibujo que sí tiene la variable que faltaba) y sus pruebas se reforzaron |
| Revisión independiente | Sin daño a dibujos: 3 mayores y 6 menores, todos resueltos y con su prueba (D-70, D-77 y D-78) |

**Lo que el proceso corto omite:** la suite Core completa corrió en la CI, no en esta computadora, que comparten tres sesiones; las pruebas que
abren ventanas también corren solo en la CI; y hubo una sola revisión, cuyas correcciones no se volvieron a revisar aparte (las cubren sus
pruebas, la CI, los errores a propósito y el dibujo real).

**Sin prueba de humo en la pantalla.** El dibujo se comprobó en AutoCAD sin ventana, y la página, con sus pruebas y con su modelo, paso por paso, en
los casos 1 a 7 de la guía. La Owner Validation es la primera vez que alguien usa la página nueva dentro de AutoCAD.
