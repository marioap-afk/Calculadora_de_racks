---
schema: rackcad-initiative/v2
id: I-95
title: La ventana RackCad releva al editor clásico
type: feature
status: active
workflow: V2
conceptual_initiative: I-95
delivery_unit: I-95 (migración); la retirada es otra unidad, I-95-R
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-06, M-08]
branch: feature/i95-ventana-releva-clasico
base_branch: main
priority:
size:
depends_on: [I-64, I-70, I-88, I-90]
conflicts_with: [I-79]
hot_files: [docs/ROADMAP.md, docs/adr/README.md, src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.cs, src/RackCad.UI/VentanaRackCad/RackCadWindowView.xaml, src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Utilities.cs]
coordination_strategy: rama propia desde main 8a95e885c. No incorpora los arreglos locales de plantillas y almacén ni I-79; antes del Candidato se comprueba con merge-tree. RackCadWindowViewModel.Utilities.cs y las plantillas son el cruce probable con esos arreglos.
context_packs: [ui-editors, persistence, autocad-plugin, delivery-validation]
consumes: [puerta numerada de la ventana, RackEmbedDocument, RackProjectStore, plantillas de dibujo, lectura de la selección]
extends: [LargueroDocument, RackCadWindowViewModel, DynamicEditorViewModel, CantileverEditorViewModel]
introduces: []
discovery_ref: docs/automation/evidence/I-95-inventario.md
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-95-ventana-releva-clasico.md §6
decision_refs: [docs/adr/0089-retiro-del-editor-clasico.md]
evidence_ref: docs/automation/evidence/I-95-inventario.md
automation_state_path:
requires_ci: true
requires_plugin_build: true
requires_autocad: true
requires_owner_decision: true
requires_owner_validation: true
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-95 — La ventana RackCad releva al editor clásico

## 1. Identidad

La ordenó el Owner el 2026-12-29, caso (d) de [WORKFLOW](../WORKFLOW.md) §2: pasar a la ventana todo lo que solo conserva el editor clásico, para
retirarlo. Después lo precisó: un clic en un bloque editable debe abrir su editor; con eso comprobado se eliminan RACKMENU, RACKEDITAR y «Editar aquí»,
sin alias, y las pruebas de la ventana vieja.

Son **dos unidades**, porque su límite de rollback es distinto:

- **I-95, migración:** esta rama. No borra ni desvía ninguna ruta clásica.
- **I-95-R, retirada:** rama y reclamo propios. Empieza cuando la paridad esté validada en AutoCAD e integrada.

## 2. Objetivo

Que nada necesite el editor clásico, y que un clic en cualquier vista editable lleve a su editor en la ventana sin tocar el dibujo.

## 3. Alcance, por cortes

| Corte | Resultado | Estado |
|---|---|---|
| G1 | Larguero suelto: dibujar, guardar en la biblioteca y volver a abrir. Parte de `e05c21cfa` | Código y CI |
| G2 | Cabecera de la biblioteca como borrador de la ventana, y guardarla como plantilla | Código y CI |
| G3 | Dinámico: editar la cabecera de un módulo y copiarla a otros; largo y tipo del módulo | Código y CI |
| G4 | Cantilever: configurar e insertar una pieza suelta | Código; CI con G5 |
| G4b | Push Back: cabeceras por línea y altura del poste derivado. Hueco hallado al inventariar | Código; CI con G5 |
| G5 | Un clic en una vista editable abre su editor | Código; CI en curso |
| G6 | Homogeneidad con los demás sistemas y recorrido en AutoCAD | En curso; el recorrido espera turno |
| G7 | Lo que aún remite a RACKEDITAR: vistas con diseños distintos, Selectivo que no se recompone y variable movida al insertar | Código; CI en curso |

Las rutas, las pruebas afectadas y la matriz de cobertura están en el [inventario](../automation/evidence/I-95-inventario.md).

**Fuera:** retirar algo (I-95-R), la torre de picking (I-79) y los arreglos que van por otra rama.

## 4. Invariantes

1. Abrir, elegir o leer no escribe en el dibujo: ni redibuja, ni recalcula lo guardado, ni deja marca de Deshacer.
2. Un borrador con cambios no se pierde ni se reemplaza por un clic.
3. Los formatos anteriores se abren igual. Los campos que esta versión no conoce se conservan.
4. Cada inserción o actualización se deshace con un solo «U».
5. Se reutiliza el código compartido: puerta numerada, lote de cabeceras, constructores de vistas y biblioteca. No hay segundos generadores.
6. Ninguna ruta clásica cambia en esta unidad.

## 5. Pruebas

Cada corte lleva sus pruebas de lógica en Core y de pantalla en la suite de ventanas. G5 y G6 se comprueban además **en AutoCAD, entrada por entrada**: una
prueba de una función auxiliar no acredita la selección. Compilaciones locales, suites completas y AutoCAD esperan turno. La CI de la rama compila y corre las
dos suites en cada push.

## 6. Validación del Owner

Pendiente de guía. Cubrirá los cuatro flujos, la matriz de selección, DWG anteriores, guardar y reabrir, BOM y Deshacer.

## 7. Decisiones abiertas

| Id | Pregunta | Mientras tanto |
|---|---|---|
| D-1 | Un larguero, una pieza de Cantilever o un perfil **sueltos** no guardan su diseño en el dibujo. ¿Siguen así, o el clic debe poder volver a editarlos? | Siguen como piezas no editables, como hoy; el clic lo dice |
| D-2 | El larguero suelto: cómo se apoya la ménsula y si un larguero de RackCad usa el bloque FRONTAL. El Owner dejó ambas para esta iniciativa | Los valores de `e05c21cfa`: placa de 2 in, al ras de arriba, y dibujo esquemático |
| D-3 | Qué hacen al retirar el clásico las demás órdenes que hoy lo abren | Propuesta en [ADR-0089](../adr/0089-retiro-del-editor-clasico.md) |

D-1 y D-2 deben resolverse antes del Candidato. D-3, antes de I-95-R.
