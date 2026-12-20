---
schema: rackcad-initiative/v2
id: I-80
title: Controles de posicionamiento, tamaño y gestión multimonitor de la ventana RackCad
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-80
delivery_unit: I-80 (una sola unidad funcional; ID78 del Excel y el hallazgo H175)
archetype: EXTENSION
materiality: []
branch: feature/i80-gestion-multimonitor-rackcad
base_branch: main
priority:
size:
depends_on: [I-64]
conflicts_with: []
hot_files: [docs/ROADMAP.md, src/RackCad.UI/VentanaRackCad/RackCadWindowView.xaml]
coordination_strategy: rama propia desde main (a2be103d0); I-78-L05, I-79 e I-74-L25 y L26 no tocan la cabecera de la ventana, el anfitrión de la paleta ni su colocación; aquí la interfaz va en archivos nuevos y en la cabecera, y no se edita el constructor de RackCadWindowViewModel
context_packs: [ui-editors, autocad-plugin]
consumes: [Ventana RackCad (I-64, ADR-0052), anfitrión de la paleta (WorkspacePaletteHost), puertos de la ventana]
extends: [Colocación de la ventana RackCad (RackCadPalettePlacement)]
introduces: []
discovery_ref: docs/automation/evidence/I-80-evidence.md §2
freeze_ref: docs/initiatives/I-80-freeze.md
freeze_delta_ref:
amendment_refs: [docs/initiatives/I-80-A-1.md, docs/initiatives/I-80-A-2.md, docs/initiatives/I-80-A-3.md]
ov_assignment_ref: docs/initiatives/I-80-A-1.md §3.3, docs/initiatives/I-80-A-2.md §3, docs/initiatives/I-80-A-3.md §5
decision_refs: [docs/automation/decisions/I-80.md]
evidence_ref: docs/automation/evidence/I-80-evidence.md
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

# I-80 — Controles de posicionamiento, tamaño y gestión multimonitor de la ventana RackCad

## 1. Identidad y agrupación

Una iniciativa y una sola unidad de entrega. Corresponde al ID78 del Excel del Owner e incluye el hallazgo H175. Arquetipo **EXTENSION**: crece
sobre el anfitrión y la colocación que ya existen, sin autoridad, persistencia ni punto de extensión nuevos (evidencia §2, DC-09).

## 2. Objetivo

Que el usuario mueva, agrande, reparta, acople y recupere la ventana RackCad desde un menú «Posición y tamaño» de su cabecera, con uno o varios
monitores, sin cerrar editores ni perder lo que no ha escrito.

## 3. Problema

- La ventana es una paleta de AutoCAD: solo se coloca arrastrando. No hay maximizar, medias pantallas ni pasar a otro monitor.
- **H175:** la recuperación al abrir (`RackCadPalettePlacement.KeepOnScreen`) deja quieta una paleta casi perdida y en cambio mueve una que está
  entera a la vista entre dos monitores. Reproducido con la regla real: evidencia §3.

## 4. Alcance y no-objetivos

Alcance, invariantes, no-objetivos y matriz de validación: [Freeze](I-80-freeze.md). En corto, el menú mueve a un monitor o al siguiente, maximiza,
restaura, ocupa una mitad, centra, acopla a AutoCAD, desacopla y restablece.

Fuera, para ID79 del Excel (diferido): ventana WPF independiente, sustituir `PaletteSet`, AutoCAD 2027 y .NET 10, barra de título propia, Snap
Layouts, marco nativo de redimensionamiento, perfiles de geometría por monitor, rediseño de la ventana y cambios en los editores.

## 5. Fundaciones y evolución

```text
Consumes: ventana RackCad (I-64, ADR-0052); WorkspacePaletteHost; puertos de la ventana
Extends: RackCadPalettePlacement (colocación de la ventana)
Introduces: —
```

## 6. Discovery, decisiones y Freeze

- Discovery: [evidencia](../automation/evidence/I-80-evidence.md) §2 y §3
- Freeze: [I-80-freeze.md](I-80-freeze.md)
- Freeze delta: ninguno. Enmiendas: [A-1](I-80-A-1.md), el tamaño del usuario y la matriz de Owner Validation; [A-2](I-80-A-2.md), «Allow Docking»
  y OV-03; [A-3](I-80-A-3.md), monitores con escalas distintas
- Decisiones: [decisions/I-80.md](../automation/decisions/I-80.md)

## 7. Dependencias, archivos calientes y coordinación

Depende de I-64, integrada. Ninguna rama activa toca `WorkspacePaletteHost.cs`, `RackCadPalettePlacement.cs` ni la cabecera de la ventana.
`RackCadWindowView.xaml` la editan otras ramas en otras zonas: aquí solo cambia la cabecera. En `docs/ROADMAP.md` solo se añade la fila propia.

## 8. Gate funcional

Uno solo: el menú completo, la corrección de H175 y sus pruebas.

## 9. Owner Validation

- Asignación OV: [enmienda A-1](I-80-A-1.md) §3.3, con OV-03 precisada en la [A-2](I-80-A-2.md) §3 y OV-01 a OV-03 hechas dos veces por la [A-3](I-80-A-3.md) §5
- Requiere AutoCAD: sí, las operaciones reales de la paleta.
- Requiere Owner Validation: sí, es comportamiento visible.

## 10. Evidencia y entrega

Evidencia en `docs/automation/evidence/I-80-evidence.md`; tag esperado `integration/I-80`. La integración a `main` es solo por orden del Owner.

## 11. Criterios de aceptación

Los dieciocho casos del encargo, cada uno con su clase de evidencia (unitaria, interfaz automatizada, simulación multimonitor o física en AutoCAD):
[Freeze](I-80-freeze.md). Un escenario que solo se simuló no se declara validado físicamente.

## 12. Condiciones para detenerse

Una operación de la paleta que AutoCAD 2025 no permita y cambie de verdad lo pedido; que haga falta un mecanismo prohibido por el encargo; un
conflicto de propiedad con otra rama; o no poder correr una suite obligatoria en este equipo.

## 13. Hallazgos fuera de alcance

Ninguno todavía.
