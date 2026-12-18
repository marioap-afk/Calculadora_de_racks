---
schema: rackcad-initiative/v2
id: I-79-L05
title: Torres de picking — Lote 5, la torre en la ventana
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L05 (Lote 5; una torre guardada se reabre en la página «Torre de picking» desde la lista de la ventana y con RACKEDITAR, y «Actualizar en el dibujo» la vuelve a dibujar en su lugar)
archetype: EXTENSION
materiality: [drawing-format, ui]
branch: feature/i79-l05-la-torre-en-la-ventana
base_branch: feature/i79-l04-la-torre-guardada
priority:
size:
depends_on: [I-79, I-79-L04]
conflicts_with: []
hot_files: [src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.cs, src/RackCad.UI/VentanaRackCad/RackCadWindowView.xaml, src/RackCad.Application/VentanaRackCad/RackCadShortcuts.cs]
coordination_strategy: rama propia apilada sobre la del Lote 4 (punta 5774f1d4a); en los archivos compartidos de la ventana solo se AGREGAN ramas para la torre; las órdenes nuevas viven junto a RACKTORREINSERTAR, fuera de la carpeta de la puerta
context_packs: [autocad-plugin, ui-editors]
consumes: [I-79 Lote 4 (READY FOR OWNER VALIDATION, Candidato 9940d08c; consumido desde su rama, punta 5774f1d4a)]
extends: [I-79 Lote 4 — la torre guardada]
introduces: ["RACKTORREABRIR", "RACKTORREAPLICAR", "«Editar aquí» de una torre", "RACKEDITAR abre la torre en la ventana", "«Actualizar en el dibujo» de la página «Torre de picking»"]
discovery_ref: docs/initiatives/I-79-torres-de-picking.md §5 y §7
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L05-la-torre-en-la-ventana.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/adr/0073-la-torre-de-picking-como-rack-guardado.md]
evidence_ref: docs/initiatives/I-79-L05-la-torre-en-la-ventana.md §5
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

# I-79 Lote 5 — La torre en la ventana

Proceso corto (CD-L03-05), por la orden nocturna del Owner ([decisiones](../automation/decisions/I-79.md) §6 y §9). La propuesta de la
iniciativa está en [I-79](I-79-torres-de-picking.md) §1–§7. Este documento es solo el contrato del Lote 5. El formato guardado es el del
Lote 4 ([ADR-0073](../adr/0073-la-torre-de-picking-como-rack-guardado.md)); este lote no lo cambia.

## 1. Qué hace

1. **Reabrir una torre.** En la lista de la ventana, una torre ofrece «Editar aquí». RACKEDITAR sobre cualquier vista de una torre abre la
   ventana en ella. Los dos leen la torre del dibujo y la cargan en la página «Torre de picking», que dice «Editando la torre «N» del dibujo»
   (D-37).
2. **Actualizar en su lugar.** «Actualizar en el dibujo» vuelve a dibujar cada vista que la torre tiene, en su bloque y en su lugar, con el
   corte de la página. Una planta de un nivel que ya no existe se borra. El nombre de la página pasa a la torre y a sus títulos. Las
   propiedades personalizadas de la torre se conservan. Un «U» lo deshace (D-38).
3. **Antes de abrir o actualizar**, todas las vistas de la torre deben guardar el mismo corte; si no, no se abre ni se escribe (D-39).
4. **«Insertar en el dibujo…»** con una torre abierta inserta una torre NUEVA, independiente; si la página conserva el nombre de la torre
   abierta, la nueva recibe el siguiente «Torre N» (D-40).
5. **«Dejar de editarla»** suelta la torre: la página se queda con el corte, como una torre nueva, todavía sin escribir. «Volver al
   ejemplo» descarta lo que tiene la página y también la suelta. Los dos se apagan mientras AutoCAD responde (D-44).
6. **Cambios sin escribir.** Con cambios sin escribir (de la torre abierta, o un corte nuevo sin insertar), la página no abre otra torre
   encima: lo dice (D-37). La misma torre abierta con cambios solo se muestra. Lo que se escribe mientras AutoCAD responde no se pierde (D-44).

## 2. Fuera

- «Actualizar todo», las marcas de «el dibujo cambió», la pestaña «Propiedades» de la torre y la biblioteca de diseños (D-41).
- Agregar vistas a una torre que ya existe (insertar vistas enlazadas): se inserta otra torre.
- Las torres insertadas con los DLL de los Lotes 1 a 3: no tienen datos, no se abren.
- Camas, aberturas, seguridad, accesos y cotización: Lotes 6 a 10.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Application | `VentanaRackCad/PickTowerDoor.cs`: la lectura, la actualización y sus reglas puras; `Systems/PickTower/`: qué vista de la torre nueva corresponde a cada vista guardada; `RackCadShortcuts.cs`: el atajo de RACKEDITAR y la lectura dentro de la orden |
| Plugin | `RackTorreCommands.cs`: RACKTORREABRIR y RACKTORREAPLICAR; `VentanaRackCad/RackCadRackDoorPort.PickTower.cs`: la puerta; `Drawing/PickTower/`: volver a dibujar una vista en su bloque; `KindHandlers/PickTowerKindHandler.cs`: RACKEDITAR abre la ventana |
| UI | La página «Torre de picking» (modo «editando»), la oferta «Editar aquí» de la lista, el atajo y las rutas de la ventana |
| Pruebas | Core: las reglas de abrir y actualizar, el plan de vistas, las órdenes por su fuente, los censos de órdenes y de lecturas dentro de la orden; UI: la página y la oferta |

## 4. Pruebas y validación

- **Core**: las reglas puras de abrir y actualizar (tipo, vistas que no coinciden, corte ilegible, vistas que sobran), el plan de vistas, las
  órdenes por su fuente; suite Core completa en local.
- **UI**: la página en modo «editando» y la oferta de la lista; suite UI completa en el CI.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta.

## 5. Resultado

**READY FOR OWNER VALIDATION.** La Owner Validation y la integración en main son del Owner.

- **Candidato:** `8ee9dcec74bb4eee0500253424c588a42ed22f9d`, el código tras la revisión independiente y la prueba de sensibilidad.
- **DLL Debug:** `D:\i79-l05-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256
  `73BF8FDAFAC8C330799C0CEED564C9A9C0D2A51872283D660CD740B8C98253F6`. Está en un worktree separado, detached en el Candidato, y ya trae los Lotes 1 a 4. No trae la rama de mezzanines.
- **Guía:** [I-79-L05-ov-guide.md](../automation/evidence/I-79-L05-ov-guide.md), nueve casos: ocho en un dibujo nuevo y uno en una copia de un
  dibujo del Owner.
- **Decisiones:** D-37 a D-43 ([decisiones](../automation/decisions/I-79.md) §9) y D-44 (lo que encontró la revisión), aceptadas por delegación
  con la orden nocturna del Owner.

| Prueba | Resultado |
|---|---|
| Core de la torre (`PickTower`) | 176 correctas: las 160 del Lote 4, ajustadas, y 12 de `PickTowerEditTests` con las fuentes nuevas de `PickTowerPluginSourceTests` |
| Página de la torre (`RackCadPickTowerPageTests`), en local | 44 correctas: las 26 de antes y 18 nuevas (12 del código y 6 de la revisión) |
| Core completa (`Category!=Legacy`) sobre el Candidato, en local | 22992 correctas, 0 fallos, 403 omitidas |
| CI del Candidato (ejecución 50288577300) | Correcta en los 4 trabajos |
| Sensibilidad | 15 de 15 errores puestos a propósito detectados: la comparación de vistas, el nombre en blanco, la vista que queda, el nivel de una planta, el repintado del «U», la envoltura anterior, la lectura abandonada, y en la página las lecturas, inserciones y cambios mientras AutoCAD responde |
| Revisión independiente | Sin daño a dibujos: 1 mayor (el «U» no repintaba la torre de antes), 4 menores y detalles; todos corregidos (D-44) |

**Lo que queda del Lote 4** (D-35): los títulos de una copia de RACKDUPLICAR se corrigen al pulsar «Actualizar» en la copia (D-38). El BOM
sigue tomando el diseño de la primera vista; abrir o actualizar una torre cuyas vistas no dicen lo mismo se rechaza con su aviso.

**Fuera de este lote** (D-41): «Actualizar todo», las marcas de cambio, la pestaña «Propiedades», la biblioteca y el veto al cerrar.

**Sin prueba de humo en AutoCAD.** La pantalla se comparte con otras dos sesiones y no hay un kit para reabrir la torre sin la pantalla. La
Owner Validation es la primera vez que «Editar aquí» y «Actualizar en el dibujo» se ven en AutoCAD.
