---
schema: rackcad-initiative/v2
id: I-79-L10
title: Torres de picking — Lote 10, las variables de la torre con el cambio de variables de main
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L10 (Lote 10; un solo tipo de número con unidades en la torre, y variables en sus elementos de seguridad)
archetype: EXTENSION
materiality: [persistence, ui]
branch: feature/i79-l10-variables-de-la-torre
base_branch: feature/i79-l09-seguridad-y-pestanas-de-la-torre
priority:
size:
depends_on: [I-79, I-79-L09, I-74-L25, I-74-L26]
conflicts_with: []
hot_files: [src/RackCad.Application/ProjectVariables/SelectivePlace.cs, src/RackCad.Application/ProjectVariables/LinkedRackDesign.cs, src/RackCad.Application/VentanaRackCad/DrawingTemplatesRules.cs, src/RackCad.Application/VentanaRackCad/RackCadRackDoor.cs, src/RackCad.UI/VentanaRackCad/RackCadSafetyPanel.cs, src/RackCad.UI/VentanaRackCad/DraftLinkFields.cs, src/RackCad.Plugin/ProjectVariableMutationExecutor.cs]
coordination_strategy: rama propia apilada sobre la del Lote 9, con main f765cdad unido por merge --no-ff; en las piezas compartidas solo cambia lo de la torre
context_packs: [autocad-plugin]
consumes: [I-79-L09 (la seguridad de la torre), I-74-L26 (un solo tipo de número, con unidades), I-74-L25 (el peralte propio de una plantilla), I-74-L16 (los campos de seguridad con variable del Dinámico)]
extends: [I-79 Lote 9 — las pestañas y los elementos de seguridad]
introduces: ["variables en los elementos de seguridad de la torre", "unidades entre corchetes en las casillas de la torre"]
discovery_ref: docs/automation/decisions/I-79.md §14
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L10-variables-de-la-torre.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/adr/0081-seguridad-y-pestanas-de-la-torre-de-picking.md, docs/adr/0080-un-solo-tipo-de-numero-y-unidades-entre-corchetes.md]
evidence_ref: docs/initiatives/I-79-L10-variables-de-la-torre.md §5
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

# I-79 Lote 10 — Las variables de la torre

Proceso corto (CD-L03-05). El Owner pidió, el 2026-12-19, esperar a que se integrara el cambio de variables de la otra iniciativa y corregir después
las de la torre ([decisiones](../automation/decisions/I-79.md) §14, con sus palabras). Ese cambio son los Lotes 25 y 26 de I-74, que están en main desde
`f765cdad`. No hay ADR nuevo: se aplican [ADR-0080](../adr/0080-un-solo-tipo-de-numero-y-unidades-entre-corchetes.md) y
[ADR-0078](../adr/0078-peralte-de-los-postes-en-la-plantilla-de-cabecera.md), y [ADR-0081](../adr/0081-seguridad-y-pestanas-de-la-torre-de-picking.md)
lleva la nota de los campos de seguridad.

## 1. Qué hace

| Qué cambió en main, o qué faltaba | Cómo queda la torre |
|---|---|
| Un solo tipo de variable, «Número» (Lote 26) | Cada medida y cada cantidad de la torre ofrece todas las variables de número. Una medida la toma en pulgadas; una cantidad, sin unidad y entera |
| Unidades entre corchetes: `[mm]`, `[cm]`, `[m]`, `[in]` y `[ft]` (Lote 26) | Toda casilla de medida de la torre acepta `3[m]` y lo escribe en pulgadas, también las que no toman variable, como las de «Avanzado». Una cantidad con unidad se rechaza, con el mismo texto que en los demás editores |
| La plantilla de cabecera puede traer el peralte de sus postes (Lote 25) | La torre lo usa completo: en las cabeceras del piso, en las que van sobre un túnel, en la separación de las líneas de postes y en las camas |
| Los elementos de seguridad no aceptaban variables (D-91 del Lote 9) | Aceptan las mismas trece que en el Dinámico: variantes, lados, medidas del desviador, defensa de cada poste y lado, desviador de cada poste y nivel, y guía de entrada de cada celda |

«Variables» cambia también la seguridad de las torres del dibujo, en la misma operación que los demás racks.

## 2. Fuera

- **Nombres propios de la torre en la página «Variables»**: la lista de una variable de lado es la misma para todos los racks, así que allí «Izquierda o
  salida» es el lado A, y «Derecha, entrada o posterior», el B. En la página de la torre se lee «Lado A» y «Lado B».
- **Dibujar las vigas de los túneles**: siguen para después, como pidió el Owner.
- Accesos, cotización y la biblioteca de diseños de la torre.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Application | `ProjectVariables/PickTowerSafetyProperties.cs` (nuevo: los trece campos) y las tablas de la torre; `SelectivePlace`: el lugar de un poste y su nivel; las puertas y las plantillas, que ahora reciben el catálogo para una torre con seguridad vinculada; `Systems/PickTower/`: el peralte propio y las reglas de la guía y del protector |
| UI | `VentanaRackCad/`: la página de la torre y sus casillas. En la tabla de seguridad compartida, la casilla de una defensa rechazada vuelve a decir lo que hay, también en el Dinámico |
| Plugin | Abrir, escribir y resolver una torre reciben el catálogo; un cambio de variables que toca una torre reutiliza sus piezas iguales (D-107) |
| Pruebas | Core: los campos, sus lugares, sus rechazos, el peralte; UI: cada familia, la guía, las unidades y una torre del dibujo |

El dato guardado no cambia de forma: un vínculo más en la lista que la torre ya tenía, con el mismo esquema 2.0.

## 4. Pruebas y validación

- **Core y UI**: las de la torre y las de la seguridad de los demás sistemas, en local; las dos suites completas en la CI.
- **Dibujo real**: AutoCAD en modo consola, con la biblioteca de bloques de verdad.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta.

## 5. Resultado

**READY FOR OWNER VALIDATION.** La Owner Validation y la integración en main son del Owner y siguen pendientes. Reemplaza al Lote 9 para esa validación.

- **Candidato:** `13a36aa44451befe0f6bb4ea60faa38433228b40`, el código tras la revisión independiente y el arreglo de velocidad.
- **DLL Debug:** `D:\i79-l10-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256
  `788BECFE044565CE4374583E61036BFABEEA943ADAD0B78F428AF7CDB62EADD2`. Está en un worktree separado, detached en el Candidato. Los DLL de los Lotes 7, 8 y 9 no se tocaron.
- **Guía:** [I-79-L10-ov-guide.md](../automation/evidence/I-79-L10-ov-guide.md), diecisiete casos: cinco de este lote y doce de los anteriores.
- **Decisiones:** D-95 a D-107 ([decisiones](../automation/decisions/I-79.md) §14), aceptadas por delegación.

| Prueba | Resultado |
|---|---|
| Core de la torre y de las tablas de variables, en local | 158 correctas |
| Página de la torre y paneles de seguridad, en local | Correctas |
| CI del Candidato (ejecución 50574317685) | Correcta: Core completa, 23,093 correctas, 0 fallos y 403 omitidas; UI completa, 4,581 correctas, 0 fallos y 48 omitidas |
| Compilación Debug del DLL que se entrega | 0 advertencias y 0 errores |
| Dibujo real: AutoCAD en modo consola, con la biblioteca de bloques de verdad y el DLL que se entrega | Correcto. Una torre con seis campos en variables se dibuja igual que la misma torre hecha a mano en sus 16 vistas, con el mismo BOM de seguridad. Después de cambiar las cuatro variables, las 15 vistas que tiene la torre hecha a mano son iguales, y el BOM también; la otra es un corte que «Actualizar» conserva. El cambio de variables tardó 11.2 segundos e insertar la torre, 9.4, con la computadora compartida |
| Sensibilidad | 47 errores puestos a propósito, uno a la vez, sobre el código del Candidato: 44 detectados. Siete se escaparon al principio (un nivel que no existe, los desviadores al quitar un nivel, la seguridad sin catálogo en tres lugares, los nombres de los lados y un texto sin confirmar); sus pruebas se reforzaron en `191b75016`, que solo cambia pruebas, y ya los detectan. Los tres que quedan no cambian ningún resultado: una defensa de longitud 0 ya es «sin defensa», el peralte llega a las cabeceras de arriba de un túnel por otro camino, y una plantilla no toca la seguridad |
| Revisión independiente | Leyó `ea021ef26`. Sin daño a dibujos guardados ni a los demás sistemas: cuatro menores y cuatro detalles, todos resueltos o explicados (D-103 a D-106). El recorrido de la guía encontró uno más (D-106) |

**Lo que el proceso corto omite:** la suite Core completa corrió en la CI, no en esta computadora, que comparten varias sesiones; las pruebas que
abren ventanas también corren solo en la CI; y hubo una sola revisión, cuyas correcciones, y el arreglo de velocidad (D-107), no se volvieron a revisar
aparte: las cubren sus pruebas, la CI, los errores a propósito y el dibujo real.

**Sin prueba de humo en la pantalla.** El dibujo se comprobó en AutoCAD sin ventana, y los casos 1 a 4 de la guía, con el modelo de la página, paso por
paso. La Owner Validation es la primera vez que alguien usa estas variables en la página dentro de AutoCAD.
