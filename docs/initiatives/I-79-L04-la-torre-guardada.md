---
schema: rackcad-initiative/v2
id: I-79-L04
title: Torres de picking — Lote 4, la torre guardada
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L04 (Lote 4; la torre insertada se guarda en el dibujo como un rack con nombre e identidad, sale en la lista de la ventana y en el BOM, y se copia con RACKDUPLICAR; reabrirla y actualizarla es el Lote 5)
archetype: EXTENSION
materiality: [persistence, drawing-format]
branch: feature/i79-l04-la-torre-guardada
base_branch: feature/i79-l03-la-estructura
priority:
size:
depends_on: [I-79, I-79-L03]
conflicts_with: []
hot_files: [src/RackCad.Domain/Systems/Shared/RackSystemKind.cs, src/RackCad.Application/Systems/Shared/SystemRegistry.Default.cs, src/RackCad.Application/Persistence/RackEmbedDocument.cs, src/RackCad.Application/Persistence/RackProjectDocument.cs, src/RackCad.Application/Systems/Shared/AuthoredRawReader.cs, src/RackCad.Plugin/KindHandlers/KindHandlerRegistry.cs]
coordination_strategy: rama propia apilada sobre la del Lote 3 (punta a273c4944); los registros compartidos (enum, SystemRegistry, KindHandlerRegistry, envoltura) se tocan solo para AGREGAR al final; la rama de mezzanines no agrega ningún tipo de rack
context_packs: [persistence, autocad-plugin, ui-editors]
consumes: [I-79 Lote 3 (READY FOR OWNER VALIDATION, Candidato 6cdbe0c3; consumido desde su rama, punta a273c4944)]
extends: [I-79 Lote 3 — la torre con su estructura]
introduces: ["RackSystemKind.PickTower", "Envoltura «picktower» en cada vista de la torre", "PickTowerDocument 1.0", "BOM de la estructura de la torre", "Nombre automático «Torre N»"]
discovery_ref: docs/initiatives/I-79-torres-de-picking.md §5 y §7
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L04-la-torre-guardada.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/adr/0073-la-torre-de-picking-como-rack-guardado.md]
evidence_ref: docs/initiatives/I-79-L04-la-torre-guardada.md §5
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

# I-79 Lote 4 — La torre guardada

Proceso corto (CD-L03-05), por la orden nocturna del Owner ([decisiones](../automation/decisions/I-79.md) §6 y §8). La propuesta de la
iniciativa está en [I-79](I-79-torres-de-picking.md) §1–§7. Este documento es solo el contrato del Lote 4. La decisión de arquitectura está en
[ADR-0073](../adr/0073-la-torre-de-picking-como-rack-guardado.md).

## 1. Qué hace

1. **La torre se guarda en el dibujo.** Al insertarla, cada una de sus vistas lleva los datos de la torre: su tipo, su identidad, su nombre y
   su corte. Es lo que ya llevan los demás racks de RackCad (ADR-0009). Todas las vistas de una inserción son la misma torre.
2. **Su nombre.** El de la página; si se deja en blanco, el automático, «Torre 1», «Torre 2»…, como los demás racks (I-60). Los títulos y los
   nombres de los bloques de las vistas llevan ese mismo nombre (D-27).
3. **Sale en la lista de la ventana** como «Torre de picking», con su nombre.
4. **Sale en el BOM** (la página «BOM» de la ventana y RACKBOMTOTAL): un componente «Línea de cabeceras», tantas veces como líneas tiene la
   torre, con las piezas de una línea, las de la tabla de piezas (D-28).
5. **Se copia** con RACKDUPLICAR, como cualquier rack: la copia es otra torre, con otra identidad y otro nombre.
6. **RACKEDITAR** sobre una torre explica que todavía no se reabre y cómo hacer otra. Reabrirla en la ventana y actualizarla en su lugar es el
   Lote 5 (D-24). RACKPROYECTAR la rechaza: la torre no tiene vistas de rack que proyectar (D-29).

Las torres que se insertaron con los Lotes 1 a 3 no llevan datos: siguen siendo esquemas sueltos y no se convierten.

## 2. Fuera

- Reabrir la torre en la ventana («Editar aquí»), actualizarla en su lugar («Actualizar») e insertar vistas enlazadas: **Lote 5**.
- La biblioteca de diseños (guardar una torre en un archivo), los borradores y «Actualizar todo».
- Proyectar sus vistas (RACKPROYECTAR) y llevarla al almacén.
- La viga del túnel como perfil del catálogo, con su peso (D-19): pasa al lote de cotización, con los pesos y los precios (D-30).
- Variables (I-74) y partidas del BOM (I-77): lote de cotización.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Domain | `Systems/Shared/RackSystemKind.cs`: `PickTower` al final |
| Application | `Persistence/PickTowerDocument.cs` (nuevo); `RackProjectDocument`, `RackProject`, `RackDesignValidation`, `RackEmbedDocument`, `RackListBuilder`, `AuthoredRawReader`, `RackLogicalNameAllocator`, `SystemRegistry.Default`; `Systems/PickTower/`: el BOM de la estructura, la envoltura de cada vista y el nombre de la hoja; `VentanaRackCad/PickTowerDoor.cs` y `RackBomPage.cs`: textos y etiqueta |
| Plugin | `KindHandlers/PickTowerKindHandler.cs` (nuevo) y su registro; `Drawing/PickTower/PickTowerMaterializer.cs` y `RackTorreCommands.cs`: identidad, nombre y envoltura en la misma transacción |
| UI | La fila «Torre de picking» de la lista de la ventana |
| Pruebas | Core: ida y vuelta del documento, nombres congelados, registro, envoltura, BOM, copia; las pruebas que cuentan los tipos de rack |

**Coordinación.** Los registros compartidos solo crecen al final. La rama de mezzanines no agrega ningún tipo de rack hoy; si lo hace, el
conflicto es de una línea por registro.

## 4. Pruebas y validación

- **Core**: ida y vuelta del documento, nombres congelados (tipo, envoltura, etiquetas), un documento de versión mayor se rechaza, la envoltura
  en cada vista, el BOM de la estructura, la copia con otro nombre, y que los demás tipos no cambian sus bytes; suite Core completa en local.
- **UI**: la fila de la lista y del BOM; suite UI completa en el CI.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta.

## 5. Resultado

**READY FOR OWNER VALIDATION.** La Owner Validation y la integración en main son del Owner.

- **Candidato:** `9940d08cb931fe9a72db5d36f1ffc1a672199754`, el código tras la revisión independiente y la prueba de sensibilidad.
- **DLL Debug:** `D:\i79-l04-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256
  `766DE00D68B2F2C181E3F1D231034A27543A92ABBD41D8A7B08CD6D04093F065`. Está en un worktree separado, detached en el Candidato, y ya trae los
  Lotes 1, 2 y 3. No trae la rama de mezzanines.
- **Guía:** [I-79-L04-ov-guide.md](../automation/evidence/I-79-L04-ov-guide.md), ocho casos: siete en un dibujo nuevo y uno en una copia de un
  dibujo del Owner.
- **Decisiones:** D-24 a D-30 ([decisiones](../automation/decisions/I-79.md) §8), D-31 a D-35 (la revisión, §8.1) y D-36 (los nombres de las
  piezas no entran a `blocks.csv`). Arquitectura: [ADR-0073](../adr/0073-la-torre-de-picking-como-rack-guardado.md), aceptado por delegación.

| Prueba | Resultado |
|---|---|
| Core de la torre (`PickTower`) | 160 correctas: las 140 de los Lotes 1 a 3, ajustadas a los textos nuevos, y 20 de `PickTowerSavedTests` |
| Página de la torre (`RackCadPickTowerPageTests`), en local | 26 correctas |
| Core completa (`Category!=Legacy`) sobre el Candidato, en local | 22976 correctas, 0 fallos, 403 omitidas |
| CI del Candidato (ejecución 50274039144) | Correcta en los 4 trabajos |
| Sensibilidad | 14 de 14 errores puestos a propósito detectados. El primer recorrido detectó 13; el que faltaba (quitar la guarda del tipo de carril) se rechazaba más adelante, y la prueba ahora fija su aviso |
| Revisión independiente | Sin bloqueantes: 1 mayor (el nombre del ejemplo), menores y detalles; corregidos o aceptados con motivo (§8.1) |

La suite completa y la CI del primer código encontraron cuatro censos que un tipo nuevo de rack tiene que agregar: la composición de su
envoltura (T-GRD-02 y T-ENV-12) y su ranura en el mapa de dueños de Push Back. Se agregaron con la revisión.

**Limitaciones que quedan** (D-34 y D-35): RACKPROYECTAR no dibuja nada con una torre, pero su aviso es el general; los títulos de una copia de
RACKDUPLICAR siguen diciendo el nombre de la original; el BOM toma el diseño de la primera vista sin comparar las demás. Las dos últimas son del
Lote 5, que reabre y vuelve a dibujar la torre.

**Sin prueba de humo en AutoCAD.** La torre se inserta desde la ventana, y no hay un kit para insertarla sin la pantalla. La pantalla se comparte
con otras dos sesiones. La Owner Validation es la primera vez que la torre guardada se ve en AutoCAD.
