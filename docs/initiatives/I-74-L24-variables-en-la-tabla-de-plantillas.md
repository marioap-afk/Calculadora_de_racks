---
schema: rackcad-initiative/v2
id: I-74-L24
title: Ampliación del sistema paramétrico — Lote 24, las variables de una plantilla dentro de su tabla
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L24 (Lote 24; las variables de una plantilla de frente o de nivel se escriben en su tabla, y desaparece la sección aparte «Variables y fórmulas»)
archetype: FOUNDATION EVOLUTION
materiality: [M-04, M-08]
branch: feature/i74-l24-variables-en-tabla-de-plantillas
base_branch: main
priority:
size:
depends_on: [I-74-L21, I-74-L22, I-74-L23]
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main (bc4b0e80), que ya lleva integrados los Lotes 02 a 23 de I-74 e I-77; el editor clásico no gana funciones (ADR-0052)
context_packs: [ui-editors]
consumes: [I-74-L21 (las variables de las plantillas, ADR-0066), I-74-L23 (la opción «Variable…» de las listas, ADR-0068); desde main]
extends: [Variables en las plantillas de dibujo (ADR-0066), la variable dentro de la lista (ADR-0068)]
introduces: ["Renglón «Todos» de la tabla de una plantilla de frente"]
discovery_ref: docs/initiatives/I-74-L24-variables-en-la-tabla-de-plantillas.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L24-variables-en-la-tabla-de-plantillas.md §7
decision_refs: [docs/automation/decisions/I-74-L24.md, docs/automation/decisions/I-74-L15.md, docs/adr/0070-variables-en-la-tabla-de-las-plantillas.md]
evidence_ref: docs/initiatives/I-74-L24-variables-en-la-tabla-de-plantillas.md §8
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

# I-74-L24 — Las variables de una plantilla, dentro de su tabla (ID22) — Lote 24

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-74-L24.md). Forma: [ADR-0070](../adr/0070-variables-en-la-tabla-de-las-plantillas.md).

## 1. Objetivo

Que una plantilla de frente o de nivel tenga un solo formulario. Palabras del Owner: «no encuentro sentido a que haya básicamente dos formularios de
la misma plantilla, una con variables y otra sin ellas».

## 2. Fuera

- Lo guardado: el registro de plantillas del dibujo, sus vínculos (`Vinculos`) y los racks quedan igual, byte por byte.
- La plantilla de cabecera: «Modificar cabecera…» ya acepta variables en sus campos.
- El editor clásico (ADR-0052).

## 3. Cómo funciona

1. **Se quita la sección «Variables y fórmulas».**
2. **En la tabla de niveles:**
   - los números (Frente, Alto, Tarimas, Largo y Claro) aceptan «=» y una variable o una fórmula, en su misma casilla;
   - las listas (Larguero, Trasero, Peralte, Parrilla y Tope) traen «Variable…» al final;
   - lo que da cada variable («En vigor: …») y los mensajes de cada nivel van en la línea de debajo de su renglón.
3. **Un primer renglón, «Todos»,** escribe en todos los niveles un número o una variable. Los niveles enseñan en gris el valor que les da «Todos». Una
   casilla de un nivel cambia solo ese nivel. Si los niveles difieren, la casilla de «Todos» dice «varía».
4. **Arriba de la tabla:** «Niveles» y la elevación del larguero a piso aceptan «=», y «Larguero a piso» tiene su botón «Variable…».
5. **La plantilla de nivel** queda igual que la de frente, sin «Niveles» ni «Larguero a piso».

## 4. Puntos que toca

Solo `RackCad.UI`: la página «Plantillas de dibujo» (`TemplatesPageView`, `SystemTemplatesViewModel` y su parte nueva `.Table.cs`, `TemplateCellItem`) y
dos ajustes de pantalla del control del campo vinculable (`IsBoxOnly`, `IsMuted`). Ni `Application`, ni el Plugin, ni lo guardado.

## 5. Coordinación

Sale de `main` (`bc4b0e80`), que ya lleva integrados los Lotes 02 a 23 de I-74 e I-77. No hay otra rama abierta sobre estos archivos.

## 6. Pruebas

Cada casilla de la tabla con un número, una variable y una fórmula; cada lista con «Variable…»; el renglón «Todos» con niveles iguales y distintos; la
plantilla de nivel; lo guardado, byte por byte, con la misma edición hecha antes en la sección y ahora en la tabla. Suite Core completa en local,
pruebas de la página sin ventana en local, y la suite UI completa en el CI.

## 7. Validación del Owner

Con el DLL Debug del Candidato y una [guía corta](../automation/evidence/I-74-L24-ov-guide.md) de seis casos. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- **Estado: OWNER VALIDATION APROBADA** (2026-12-18, «Listo, funciona bien»; [decisiones](../automation/decisions/I-74-L24.md) §8). **INTEGRADO** el 2026-12-18 por orden del Owner ([evidencia](../automation/evidence/I-74-L24-evidence.md)).
- **Candidato:** `b0ac955da`, CI verde (ejecución 50240624139). El primer commit del lote, `a56006fd2`, también (ejecución 50237207769).
- **DLL de la validación:** `D:\i74-l24-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, compilado del Candidato en un worktree
  aparte. SHA-256 `956B98156DA063D4C3C8E83001C6A277D07FEEEFF1C88B8F7B6E80A572AABC3D`.
- **Lo guardado no cambia:** seis ediciones hechas en `main` (`bc4b0e80`) con la sección y ahora en la tabla dan las mismas líneas, byte por byte
  ([decisiones](../automation/decisions/I-74-L24.md) §5).
- **Pruebas:** suite Core completa en local sobre `a56006fd2`, 22 849 correctas y 0 fallos (403 omitidas, las de siempre); se repitió sobre el Candidato
  al integrar ([evidencia](../automation/evidence/I-74-L24-evidence.md)). Pruebas de la página sin ventana: 57 de 57. La
  suite UI completa, con la ventana y la lista abierta con el ratón, en el CI.
- **Revisión independiente:** sin bloqueos; tres hallazgos corregidos y dos que quedan como límites ([decisiones](../automation/decisions/I-74-L24.md) §6).
- **Smoke de la sesión** en su propio AutoCAD con ese DLL: los seis casos de la guía, PASS, manejando la ventana por UI Automation. La lista abierta con
  el ratón la cubre el CI ([decisiones](../automation/decisions/I-74-L24.md) §7).
- Integración: «Sí, intégralo» ([decisiones](../automation/decisions/I-74-L24.md) §9).
