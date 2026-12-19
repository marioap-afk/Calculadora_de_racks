---
schema: rackcad-initiative/v2
id: I-74-L25
title: Ampliación del sistema paramétrico — Lote 25, el peralte de los postes en la plantilla de cabecera, y el Selectivo abierto toma las variables
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L25 (Lote 25; la plantilla de cabecera elige el peralte de sus postes, «El de cada rack» o «El de la plantilla», y un Selectivo abierto ofrece las variables creadas después de abrirlo)
archetype: FOUNDATION EVOLUTION
materiality: [M-04, M-08]
branch: feature/i74-l25-peralte-en-plantilla-de-cabecera
base_branch: main
priority:
size:
depends_on: [I-74-L21, I-74-L24]
conflicts_with: []
hot_files: [docs/ROADMAP.md, docs/adr/README.md]
coordination_strategy: rama propia desde main (a2be103d0); I-78 e I-79 trabajan en otras ramas y otros archivos, y ya tomaron los ADR 0072 a 0077; el editor clásico no gana funciones (ADR-0052)
context_packs: [ui-editors]
consumes: [I-76 (plantillas de dibujo, ADR-0061), I-74-L21 (variables en las plantillas, ADR-0066); desde main]
extends: [Plantillas de dibujo (ADR-0061), variables en las plantillas de dibujo (ADR-0066)]
introduces: ["Opción «Peralte de los postes» de la plantilla de cabecera"]
discovery_ref: docs/automation/decisions/I-74-L25.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L25-peralte-en-plantilla-de-cabecera.md §7
decision_refs: [docs/automation/decisions/I-74-L25.md, docs/automation/decisions/I-74-L15.md, docs/adr/0078-peralte-de-los-postes-en-la-plantilla-de-cabecera.md]
evidence_ref: docs/automation/evidence/I-74-L25-evidence.md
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

# I-74-L25 — El peralte de los postes en la plantilla de cabecera — Lote 25

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-74-L25.md). Forma: [ADR-0078](../adr/0078-peralte-de-los-postes-en-la-plantilla-de-cabecera.md).

## 1. Objetivo

Que el peralte de los postes nunca quede sin variable cuando se usa una plantilla de cabecera. Palabras del Owner: «debe de poderse hacer dos cosas,
que en la plantilla de el peralte según el rack o según la plantilla, como en el alto, y si está según el rack, que el rack pueda usar variables».

## 2. Fuera

- Lo guardado de antes: toda plantilla guardada queda en «El de cada rack». Los racks y el registro del dibujo se leen y se escriben igual, byte por byte.
- El editor clásico (ADR-0052).
- Que un Selectivo con cambios tome los valores nuevos de sus variables: solo toma las variables que puede elegir (decisiones §4).

## 3. Cómo funciona

1. **El Selectivo abierto toma las variables.**
   - Una variable creada en «Variables» con el rack abierto sale al escribir «=» en sus campos, sin cerrarlo.
   - Era la causa del reporte: lo confirmó la sesión en el AutoCAD del Owner (decisiones §3).
2. **«Peralte de los postes»** en la plantilla de cabecera, debajo de «Alto de los postes»:
   - **«El de cada rack»,** lo de siempre. El rack da el peralte, con un número o una variable.
   - **«El de la plantilla: N in».** Los postes que la usan llevan ese peralte. En «Modificar cabecera…» el peralte se abre y acepta un número o una
     variable.
   - Solo en plantillas formadas: en una estructural el peralte es el canal de cada rack.
3. **Selectivo.**
   - La línea de postes lleva el peralte de su plantilla, y «Pn: peralte propio» dice «Lo da la plantilla «X».».
   - Dos plantillas con peraltes propios distintos no pueden coincidir en una misma línea.
   - «Dejar como está» conserva el peralte.
4. **Dinámico y Push Back.** «Peralte de poste» dice «Lo da la plantilla «X».». Una variable de antes se queda sin efecto y se puede desvincular.

## 4. Puntos que toca

- **`RackCad.Domain`:** el dato `OwnPostPeralte` de `DrawingCabeceraTemplate`.
- **`RackCad.Application`:**
  - su documento y su comparación;
  - las reglas de la plantilla: `DrawingCabeceraTemplates`, `CabeceraTemplateLinks`, `DrawingTemplateFacts` y `DrawingTemplatesText`;
  - los resolvedores del Selectivo y del Dinámico;
  - las plantillas en el borrador del Selectivo.
- **`RackCad.UI`:**
  - la página «Plantillas de dibujo»;
  - los campos de peralte de los editores del Selectivo, el Dinámico y el Push Back;
  - el reparto de las variables a los Selectivos abiertos.

## 5. Coordinación

- Sale de `main` (`a2be103d0`).
- I-78 (mezzanines) e I-79 (torres de picking) trabajan en otras ramas.
- Ya tomaron los ADR 0072 a 0077; por eso este es el 0078.
- No hay otra rama abierta sobre las plantillas de cabecera.

## 6. Pruebas

- Las de las [decisiones](../automation/decisions/I-74-L25.md) §6.
- Suite Core habitual en local.
- La suite UI completa en el CI.

## 7. Validación del Owner

Con el DLL Debug del Candidato, compilado en un worktree aparte, y una guía corta de casos. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- **Estado: OWNER VALIDATION APROBADA** (2026-12-19, «Listo, funciona todo bien»; [decisiones](../automation/decisions/I-74-L25.md) §8), con el DLL
  único de los Lotes 25 y 26. **INTEGRADO** el 2026-12-19 por orden del Owner ([evidencia](../automation/evidence/I-74-L25-evidence.md)).
- **Candidato:** `125c27e4a`, CI verde (ejecución 50425263823): Core, UI completa, la UI compilada y el Plugin sin AutoCAD.
- **DLL de la validación:**
  - `D:\fix-peralte-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, compilado del Candidato en un worktree aparte;
  - versión `1.0.0+125c27e4a`;
  - SHA-256 `D17BF0EA0BB162A627CEEB73D1BBFFB5D9A8422D1B451C521606973C13D47087`.
- **Guía:** [seis casos](../automation/evidence/I-74-L25-ov-guide.md).
- **Pruebas:**
  - **suite Core completa en local, sin filtro,** sobre el árbol de `125c27e4a`: 23 322 pruebas = 22 919 correctas, 0 fallos y 403 omitidas, las de
    siempre;
  - **suite UI completa:** en el CI. En local solo las pruebas de la página y de los editores que no abren ventanas, porque la suite completa quita el
    foco en la máquina del Owner.
- **Sensibilidad:** sin cada arreglo, fallan sus pruebas.
  - Sin el resolvedor del Selectivo y del Dinámico: 5 de 13.
  - Sin los arreglos de la revisión: las 5 nuevas.
  - Sin el reparto de variables al Selectivo: la prueba de la ventana.
- **Revisión independiente:** dos bloqueos, dos menores y dos notas. Todos corregidos, salvo una nota que queda como límite. El mismo revisor
  verificó los arreglos ([decisiones](../automation/decisions/I-74-L25.md) §7).
- **Lo guardado de antes no cambia:** una plantilla sin el dato nuevo se lee y se escribe igual, byte por byte. La compara una prueba.
