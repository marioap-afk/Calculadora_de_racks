---
schema: rackcad-initiative/v2
id: I-92
title: Cortes equivalentes en el panel común
type: feature
status: integrated
workflow: V2
conceptual_initiative: I-92
delivery_unit: I-92
archetype: EXTENSION
materiality: []
branch: codex/i92-cortes-equivalentes
base_branch: main
priority:
size: M
depends_on: [I-90]
conflicts_with: [I-91, I-79, I-88]
hot_files: [docs/ROADMAP.md, docs/paridad/A.psv]
coordination_strategy: panel común y pruebas propias. Las cotas de Mezzanine quedan a cargo de I-91. Coordinar el cierre de la matriz.
context_packs: [delivery-validation]
consumes: [I-90]
extends: [I-90]
introduces: []
discovery_ref: docs/initiatives/I-92-cortes-equivalentes.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-92-cortes-equivalentes.md §5
decision_refs: [docs/automation/decisions/I-92.md]
evidence_ref: docs/automation/evidence/I-92-evidence.md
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

# I-92 · Cortes equivalentes

## 1. Apertura

Por orden del Owner, WORKFLOW §2 (d). Reclamo 6d75d8fe sobre 136e9edda. Una única entrega sobre el panel soportado.

**INTEGRADO** el 2026-12-23 dentro del candidato conjunto OV23 `c3b99f0df`, por orden del Owner («integra el candidato conjunto en main junto
con H226») después de su Owner Validation («Ya lo probé y funciona bien todo»). El merge `--no-ff` y su CI están en el tag `integration/I-92`.
Las pruebas, la CI, el DLL y los riesgos están en la [evidencia](../automation/evidence/I-92-evidence.md).

## 2. Alcance

V06 en Selectivo, Dinámico, Push Back de uno y dos sentidos y Cantilever donde se ofrezcan cortes indexados.
Excluir los editores de Mezzanine, Picking, Viga, Marco y clásico. Sin cambios en su persistencia ni en el BOM.
No cambiar la selección inicial ni sustituir Todos los postes o Todas las estaciones.

## 3. Diagnóstico inicial

RackViewInsertChoice ofrece etiquetas y direcciones y permite elegir cada corte. No recibe información para demostrar
que dos cortes se dibujan igual. El agrupamiento debe usar el diseño efectivo de cada sistema con sus excepciones,
geometría y anotaciones. No inferir equivalencia por nombre, longitud o numeración. Si no puede demostrarse, mantener
el corte separado. No confundir índices de poste y de frente.

## 4. Primer incremento

Probar el selector con equivalencias explícitas. Conservar un representante ya elegido, mantener el orden relativo de
las demás vistas y, con Solo las que faltan, omitir un grupo si ya se dibujó un equivalente. La selección individual
y el filtro normal de I-90 conservan sus reglas por dirección. Recalcular grupos al cambiar el borrador.
Antes de conectar cada sistema, verificar los datos que usa para dibujar sus cortes. No publicar grupos ficticios.

## 5. Validación prevista

Comparar los 30 cortes de un caso de tres grupos con los tres representantes. Probar grupos no contiguos, un solo
corte diferente, cambio de plantilla, selección manual del segundo equivalente, todos y ninguno, filtro de faltantes,
orden manual y automático, cancelar, deshacer, guardar y reabrir. Confirmar identidad y BOM. Actualizar V06 por
sistema solo con evidencia. No integrar sin autorización del Owner.

## 6. Implementación

[Decisiones y supuestos](../automation/decisions/I-92.md). Resumen:

- **Regla única.** `RackCutSignature` toma la firma exacta del plan que inserta el Plugin para cada corte. `RackCutSignatures` la obtiene por
  sistema. El plan del corte del Selectivo vive ahora en `SelectiveLateralBuilder.CortePlan`, y el Plugin lo usa para dibujar.
- **Selector.** `RackViewInsertChoice` agrupa los cortes con la misma firma (`CutGroups`, letras A, B, C…) cada vez que el borrador cambia.
  `MarkDistinctCuts` es «Solo los distintos». Un corte sin firma no entra en ningún grupo.
- **Panel.** Cada corte de un grupo lleva su letra y, para UI Automation, «corte A, igual que los postes 3 y 4». Debajo del grupo Lateral, una
  línea dice qué cortes se dibujan iguales. «Solo los distintos» aparece junto a «Todos los postes» o «Todas las estaciones» solo si hay
  cortes iguales.
- **Editores.** Selectivo, Dinámico, Push Back y Cantilever dan la firma de cada corte. Cantilever solo con la línea resuelta.
- **Sin cambios.** Selección inicial, «Todos los postes», «Ninguno», selección individual, «Solo las que faltan», colocación manual o en fila,
  identidad, persistencia, BOM, editor clásico, Mezzanine, Picking, Viga y Marco.

**Diferencias por sistema que quedan.**

| Sistema | Estado del candidato |
|---|---|
| SEL | Agrupa los cortes iguales. Con «Numerar frentes» activado, el número de cada poste no los separa (D-1, resuelta por el Owner): cada corte lo sigue dibujando. |
| DIN | Agrupa los postes cuyo plan coincide; un rack escalonado no tiene grupos. |
| PB1 | Igual que DIN; los fondos distintos separan los cortes. |
| PB2 | Agrupa los cortes del rack compuesto que coinciden. |
| CAN | Agrupa estaciones iguales con la línea resuelta; sin resolver, las ofrece una a una. |
| MEZ, PIC, VIG, CAB, CAM | Fuera de alcance (I-91, I-79, I-88; sin cortes indexados). |

## 7. Guía de validación en AutoCAD

Con el DLL Debug del candidato (la carpeta de validación la indica la evidencia) y [la guía de validación manual](../guias/validacion-manual-autocad.md). En un dibujo de prueba, no en uno
del cliente.

1. **Selectivo de 29 frentes, tres grupos.** Niveles por frente: 2,2,2,2,2, 4,4,4, 2,2,2, 3,3,3,3, 2,2, 4,4, 3,3,3, 2,2,2,2,2,2,2, todos con
   la misma tarima y «Numerar frentes» apagado. En «Insertar vista…» deben salir tres letras: A en los postes 1 a 5, 10, 11, 17 y 24 a 30; B en
   6 a 9 y 18 a 20; C en 12 a 16 y 21 a 23. «Solo los distintos» deja los postes 1, 6 y 12. Insertarlos y comparar a ojo con los otros
   27 cortes, que se pueden insertar con «Todos los postes».
2. **Un solo corte distinto.** Frentes 4,4,3,3,4,4: el poste 4 queda sin letra y los demás son A.
3. **Elección individual.** Tras «Solo los distintos», marcar a mano un segundo corte de A: se añade al final y se inserta.
4. **Representante ya elegido.** Marcar el poste 6 y luego el 3 (los dos A): «Solo los distintos» deja el 6 y quita el 3; las demás vistas no
   se mueven.
5. **«Solo las que faltan».** Con un corte A ya en el dibujo, «Solo los distintos» no añade otro de A.
6. **Cambio del borrador.** Con el panel abierto, cambiar los niveles de un frente: las letras cambian sin perder lo marcado.
7. **Numerar frentes activado (D-1).** Repetir el paso 1 con «Numerar frentes» activado: las mismas tres letras y «Solo los distintos»
   deja los postes 1, 6 y 12. Cada corte insertado lleva encima el número de SU poste (1, 6 y 12, no 1, 1 y 1). Marcar a mano el poste 26 y
   el 20 antes de «Solo los distintos»: quedan 26, 20 y 12, y el 26 se dibuja con «26». Con «Numerar niveles» y el nombre del rack
   activados, los números de nivel y el nombre siguen en cada corte. Frentes 4,4,3,3,4,4 numerados: el poste 4 sigue sin letra.
8. **Dinámico y Push Back.** Uno de frentes iguales muestra letras; uno escalonado, no. En Push Back de dos sentidos comparar un corte A con
   otro A del dibujo.
9. **Cantilever.** Tres estaciones iguales: «Se dibujan iguales: A, estaciones 1 a 3». «Solo los distintos» inserta solo la estación 1.
10. **Ancho mínimo.** Con la ventana estrecha, «Todas las estaciones», «Ninguno» y «Solo los distintos» pasan a la línea siguiente sin cortarse.
11. **Variables.** Con un rack vinculado a una variable de proyecto, cambiarla desde otro rack con el panel abierto y anotar si las letras
    cambian antes de insertar y si los cortes insertados coinciden con lo que decía el panel (S-5).
12. **Lo que no cambia.** Colocación manual y en fila, cancelar a la mitad, `U` y `REDO`, guardar, cerrar y reabrir. Un corte insertado como
    representante es el de ese poste, con la identidad del rack, y el BOM es el mismo con uno o con todos los cortes.
