---
schema: rackcad-initiative/v2
id: I-88
title: Columnas y vigas — un módulo separado de las torres de picking que les da sus columnas y vigas
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-88
delivery_unit: I-88 (boceto al Owner y primer lote del módulo)
archetype: NEW ARCHITECTURE
materiality: [M-02, M-06]
branch: feature/i88-columnas-y-vigas
base_branch: main
priority:
size:
depends_on: [I-36, I-64]
conflicts_with: [I-79, I-78]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main aa6b06bf0; no cambia el código de la torre (I-79) ni el del mezzanine (I-78); lo que toque en las listas compartidas de la ventana RackCad (tarjetas de «Nuevo», ayuda, censos) va en líneas añadidas, y quien integre después las une
context_packs: []
consumes: [I-36 (catálogo de secciones estructurales AISC y su geometría), I-64 (ventana RackCad y su página «Perfil estructural»)]
extends: []
introduces: [Módulo «Columnas y vigas»]
discovery_ref: docs/initiatives/I-88-columnas-y-vigas.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-88-columnas-y-vigas.md §9
decision_refs: [docs/automation/decisions/I-88.md]
evidence_ref:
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

# I-88 — Columnas y vigas

## 1. Identidad y agrupación

Una sola unidad de entrega: el boceto del módulo para el Owner y, con su respuesta, el primer lote. Se abre por orden directa del Owner (caso (d) de
[WORKFLOW](../WORKFLOW.md) §2), con el proceso corto de los lotes que él pide (CD-L03-05): un documento de decisiones, pruebas automáticas, una revisión
al final y su validación. El arquetipo propuesto es NEW ARCHITECTURE porque el módulo nace para que otros sistemas lo consuman (M-06) y guarda sus datos
en el dibujo (M-02); se confirma cuando el Owner apruebe el boceto.

## 2. Objetivo

Que RackCad tenga columnas y vigas propias, definidas una vez con perfiles del catálogo de secciones estructurales, para que la torre de picking (I-79),
y después probablemente el mezzanine (I-78), las tomen de ahí: por ejemplo, las vigas del túnel central y de los túneles transversales de una torre,
que hoy solo apartan su lugar.

Orden del Owner, literal: «Para poder poner las columnas y vigas, me gustaría hacer un módulo separado de los pickings que alimente esta sección».

## 3. Problema

- La torre de picking guarda la viga de cada túnel solo como un alto (21" la del central y 18" la de los transversales en su ejemplo). No la dibuja ni
  la cuenta: el Owner la dejó para después (I-79, D-58 y D-68).
- El mezzanine de `main` dibuja su viga de pasillo como un rectángulo fijo, «Viga IPR 6×4», sin perfil del catálogo; y las zonas HSS / IPR de su boceto
  quedaron fuera por decisión del Owner.
- RackCad ya tiene el catálogo AISC (W, HSS rectangular, C, L y S, con medidas y peso por longitud) y la página «Nuevo › Perfil estructural», que dibuja
  una sección suelta sin datos de rack ni BOM. Falta una pieza con nombre que un sistema pueda tomar, dibujar y contar.

## 4. Alcance y no-objetivos

- **Fase 1, este paso:** un boceto del módulo para el Owner (qué es, su página, cómo una torre toma una columna o una viga y qué va en el BOM), con las
  preguntas que él debe contestar. Sin código de producto.
- **Fase 2:** el primer lote del módulo, con el alcance que fije la respuesta del Owner. Se escribe aquí, como enmienda, antes de programar.
- **Fuera:** cambiar el código de la torre o del mezzanine. Que la torre tome sus vigas del módulo será un lote posterior de I-79, cuando la torre esté en
  `main`. También quedan fuera el cálculo estructural, los precios y la Owner Validation y la integración, que son del Owner.

## 5. Fundaciones y evolución

```text
Consumes: catálogo de secciones estructurales (I-36, ADR-0020 a ADR-0023); ventana RackCad (I-64)
Extends:
Introduces: módulo «Columnas y vigas» (se precisa con el boceto aprobado)
```

## 6. Discovery, decisiones y Freeze

- Discovery: §3 de este contrato.
- Freeze: no aplica con el proceso corto; el boceto aprobado hace sus veces y se cita en las decisiones.
- Decisiones del Owner: [decisiones de I-88](../automation/decisions/I-88.md).

## 7. Dependencias, archivos calientes y coordinación

- Depende de I-36 (catálogo de secciones) e I-64 (ventana RackCad), las dos en `main`.
- Se estorba con I-79 y con I-78 solo en las listas compartidas de la ventana (tarjetas de «Nuevo», ayuda y censos de pruebas). Las sesiones de las tres
  iniciativas se avisan en su carpeta de notas.

## 8. Gates funcionales

Se fijan con el alcance de la fase 2.

## 9. Owner Validation

- Asignación OV: la guía del lote, en la evidencia.
- Requiere AutoCAD: sí, si el lote dibuja.
- Requiere Owner Validation: sí.

## 10. Evidencia y entrega

- Evidencia por unidad: `docs/automation/evidence/I-88-evidence.md`
- Tag esperado: `integration/I-88`
