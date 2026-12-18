---
schema: rackcad-initiative/v2
id: I-79-L02
title: Torres de picking — Lote 2, las vistas a lo largo y la tabla de posiciones
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L02 (Lote 2; la página «Torre de picking» inserta, además de la lateral, la frontal de cada cara, la planta de cada nivel y la tabla de posiciones, como bloques sueltos)
archetype: EXTENSION
materiality: []
branch: feature/i79-l02-vistas-a-lo-largo
base_branch: feature/i79-torres-de-picking
priority:
size:
depends_on: [I-79]
conflicts_with: []
hot_files: [src/RackCad.Application/Systems/PickTower/PickTowerSchematic.cs, src/RackCad.Application/VentanaRackCad/PickTowerDoor.cs, src/RackCad.UI/VentanaRackCad/PickTowerPageViewModel.cs]
coordination_strategy: rama propia apilada sobre la del Lote 1 (punta 780a0d12); solo archivos PickTower de I-79; nada se guarda
context_packs: [ui-editors, autocad-plugin]
consumes: [I-79 Lote 1 (READY FOR OWNER VALIDATION, Candidato 0e382412; consumido desde su rama, punta 780a0d12)]
extends: [I-79 Lote 1 — el corte de la torre]
introduces: ["Vista frontal de cada cara de la torre", "Planta de cada nivel con sus posiciones", "Tabla de posiciones por nivel y lado", "Ancho de frente"]
discovery_ref: docs/initiatives/I-79-torres-de-picking.md §2 y §6
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L02-vistas-a-lo-largo.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/automation/decisions/I-74-L15.md]
evidence_ref: docs/initiatives/I-79-L02-vistas-a-lo-largo.md §5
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

# I-79 Lote 2 — Las vistas a lo largo y la tabla de posiciones

Proceso corto (CD-L03-05), por la orden nocturna del Owner ([decisiones](../automation/decisions/I-79.md) §6). La propuesta de la iniciativa está en
[I-79](I-79-torres-de-picking.md) §1–§7; este documento es solo el contrato del Lote 2.

## 1. Qué hace

1. En la página «Torre de picking», un campo nuevo: **ancho de frente** (pulgadas, 45 por omisión). El largo de la torre es frentes × ancho.
2. **«Vistas a insertar»**, cuatro casillas, todas marcadas al abrir:
   - **Lateral (corte)**: la del Lote 1;
   - **Frontal de cada cara**: la cara izquierda y la cara derecha, a lo largo de la torre; los postes de cada frente, y por nivel una tarima por
     frente donde un carril de ese nivel llega a esa cara, con el nivel, su tipo y si en esa cara se carga o se descarga;
   - **Planta de cada nivel**: el nivel visto desde arriba, con el túnel, cada carril dividido por posición y por frente, y cuántas posiciones tiene;
   - **Tabla de posiciones**: un renglón por nivel y lado (Nivel, Elevación, Lado, Tipo, Frentes, Fondo, Total) y el total de la torre, como la de
     las solicitudes de cotización, sin precios.
3. La **vista previa** enseña una vista a la vez; una lista elige cuál.
4. **«Insertar en el dibujo…»** pide un solo punto y pone las vistas elegidas de izquierda a derecha, cada una en su **bloque suelto**, en una sola
   inserción: un «U» las deshace todas.

**Reglas nuevas:**
- el ancho de frente es mayor que 0 y como máximo 20000";
- como máximo **500 frentes** (antes 10,000): la frontal y la planta dibujan una pieza por frente;
- el largo de la torre (frentes × ancho de frente) es como máximo 20000", el tope de todas las medidas;
- hay que elegir al menos una vista.

## 2. Fuera

- Nada se guarda, como en el Lote 1. La torre como sistema guardado (`RackSystemKind`) va después ([I-79](I-79-torres-de-picking.md) §7, tabla
  revisada).
- Aberturas, pasillos con escalera y frentes distintos en un mismo nivel: la frontal y la planta suponen todos los frentes iguales (D-04).
- La estructura real (cabeceras, viga del túnel como perfil): Lote 3.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Domain | `Systems/PickTower/PickTowerSection.cs`: el ancho de frente |
| Application | `Systems/PickTower/`: las reglas, las vistas nuevas, el acomodo de las vistas; `VentanaRackCad/PickTowerDoor.cs`: la petición lleva las vistas |
| UI | `VentanaRackCad/PickTowerPage*`: el campo, las casillas y la lista de la vista previa |
| Plugin | `Drawing/PickTower/PickTowerMaterializer.cs` y `RackTorreCommands.cs`: un bloque por vista |
| Pruebas | Core: vistas, tabla, acomodo, reglas y puerta; UI: la página |

**Coordinación.** Solo archivos de I-79. Ninguna otra rama los toca.

## 4. Pruebas y validación

- **Core**: cada vista (piezas y textos en su lugar), la tabla (renglones y total), el acomodo (sin encimarse), las reglas nuevas y la puerta;
  suite Core completa en local.
- **UI**: el campo, las casillas, la lista de la vista previa y la inserción; suite UI completa en el CI.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta.

## 5. Resultado

**READY FOR OWNER VALIDATION** (2026-12-18).

- **Candidato:** `19f48a0833d7447b40a8db3837f13783eda49011`.
- **DLL Debug:** `D:\i79-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, compilado en una copia aparte del
  repositorio en ese commit. SHA-256 `65AD399C17347DAD388690FF7E01C6B242CB6096510593E4F1930DAB477A15F0`. Incluye el Lote 1.
- **Guía:** [I-79-L02-ov-guide.md](../automation/evidence/I-79-L02-ov-guide.md), seis casos.
- **Pruebas:**

  | Comprobación sobre el Candidato | Resultado |
  |---|---|
  | Núcleo completo (sin Legacy), en local | 22932 correctas, 0 fallos, 403 omitidas |
  | Pruebas de la torre, en local | 117 correctas |
  | Página de la torre, en local | 25 correctas |
  | CI del Candidato (incluye la ventana completa) | ejecución 50253383632, correcta en los 4 trabajos |

- **Revisión independiente:** sin bloqueantes ni defectos mayores; todo lo que encontró se corrigió ([decisiones](../automation/decisions/I-79.md)
  §6.2). Seis comprobaciones de sensibilidad del Lote 2 y seis de la revisión.
- **Sin prueba de humo en AutoCAD:** la torre se inserta desde la ventana y esta sesión no manejó la pantalla. La Owner Validation es la primera
  vez que las vistas nuevas se dibujan en AutoCAD.

La Owner Validation y la integración en `main` son del Owner.
