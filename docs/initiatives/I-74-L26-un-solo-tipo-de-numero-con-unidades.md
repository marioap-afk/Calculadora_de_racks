---
schema: rackcad-initiative/v2
id: I-74-L26
title: Ampliación del sistema paramétrico — Lote 26, un solo tipo de variable de número, con pulgadas por defecto en una medida y unidades entre corchetes
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L26 (Lote 26; las variables de longitud y de número son una sola clase, «Número»; una medida la toma en pulgadas y una cantidad sin unidad; [mm], [cm], [m], [in] y [ft] entre corchetes, también sin «=»)
archetype: FOUNDATION EVOLUTION
materiality: [M-04, M-08]
branch: feature/i74-l26-variables-numericas-con-unidades
base_branch: main
priority:
size:
depends_on: [I-74-L08]
conflicts_with: []
hot_files: [docs/ROADMAP.md, docs/adr/README.md]
coordination_strategy: rama propia desde main (a2be103d0); el Lote 25 (READY FOR OV) e I-78 e I-79 trabajan en otras ramas; ADR-0078 está repetido entre I-79-L08 e I-74-L25 y el 0079 queda para renumerar el que entre segundo; el editor clásico no gana funciones (ADR-0052)
context_packs: [ui-editors]
consumes: [I-49 (motor de fórmulas y unidades, ADR-0040), I-74-L08 (variables de número, ADR-0060); desde main]
extends: [Variables de número (ADR-0060), unidades explícitas de las fórmulas (ADR-0040 D3)]
introduces: ["Unidades [cm] y [m]", "Número con su unidad escrito sin «=»"]
discovery_ref: docs/automation/decisions/I-74-L26.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L26-un-solo-tipo-de-numero-con-unidades.md §7
decision_refs: [docs/automation/decisions/I-74-L26.md, docs/automation/decisions/I-74-L15.md, docs/adr/0080-un-solo-tipo-de-numero-y-unidades-entre-corchetes.md]
evidence_ref: docs/automation/evidence/I-74-L26-evidence.md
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

# I-74-L26 — Un solo tipo de variable de número, con unidades — Lote 26

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-74-L26.md). Forma: [ADR-0080](../adr/0080-un-solo-tipo-de-numero-y-unidades-entre-corchetes.md).

## 1. Objetivo

Que las variables de número y las de longitud dejen de ser dos clases. Palabras del Owner: «Hay que unificar, tomar predeterminadamente in para campos
que requieran unidades y nada para los que sean adimensionales, con la opción de colocar, por ejemplo [m] o unidades de ese tipo para definir».

## 2. Fuera

- **Reescribir lo guardado.** Las variables de un dibujo conservan su tipo guardado, y una variable nueva guarda el de la longitud.
- **Comprobar dimensiones.** Una unidad solo dice cuántas pulgadas son (ADR-0060 §1).
- **Unidades en mayúsculas** (`[M]`) y unidades sin corchetes (`3m`, `3 m`).
- **El editor clásico** (ADR-0052).

## 3. Cómo funciona

1. **Una sola clase, «Número».**
   - La página «Variables» tiene un botón «Nueva variable» para todos los números, y dice «Número» de todas.
   - El valor va sin «in».
2. **Un campo de número toma cualquier variable de número,** por su nombre o en una fórmula.
   - Una medida la toma en pulgadas; una cantidad o una escala, sin unidad.
   - Cada campo juzga el valor con su regla: un conteo pide un entero, y la escala un número mayor que cero.
3. **Toda variable de número vale un número mayor o igual que cero.**
4. **Unidades:** `[mm]`, `[cm]`, `[m]`, `[in]` y `[ft]`, entre corchetes, pegadas al número y en minúsculas. `[cm]` y `[m]` son nuevas.
5. **Sin «=»:**
   - **una variable** se define como `2.5[m]` y se queda así;
   - **una medida de un rack** toma `3[m]` como 118.11 in;
   - **una cantidad o una escala** rechaza la unidad, también en su fórmula.

## 4. Puntos que toca

- **`RackCad.Application`:**
  - la regla del tipo: `VariableTypes.Takes`, `Name`, `Admits` y `Bound`;
  - las cinco comprobaciones del nombre de una variable;
  - la tabla de unidades (`LengthUnits`) y `BoundNumber`;
  - un número con su unidad, sin «=» (`ProjectVariableUnits`), en la página y en los campos (`LinkedPropertyEditSession`);
  - la regla de la cantidad sin unidad (`LinkedPropertyExpressionAuthoring`).
- **`RackCad.UI`:**
  - la página «Variables»: un botón, sin «in», la ayuda;
  - los mensajes del campo de un rack.

## 5. Coordinación

- Sale de `main` (`a2be103d0`).
- El Lote 25 (READY FOR OWNER VALIDATION), I-78 (mezzanines) e I-79 (torres de picking) trabajan en otras ramas.
- **ADR-0078 está repetido** entre I-79-L08 e I-74-L25. El 0079 queda para renumerar al que entre segundo, y este lote toma el 0080
  ([decisiones](../automation/decisions/I-74-L26.md) §5).

## 6. Pruebas

- **Pruebas nuevas:** `OneNumberWithUnitsTests` (Core) y las de la página «Variables» (UI).
- **Pruebas que cambian:** las del Lote 08 que fijaban la separación (ADR-0060 §2) y el límite «mayor que cero» (§1). Ahora fijan la regla
  nueva.
- **Suite Core habitual** en local.
- **La suite UI completa** en el CI.

## 7. Validación del Owner

Con el DLL Debug del Candidato, compilado en un worktree aparte, y una guía corta de casos. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- **Estado: OWNER VALIDATION APROBADA** (2026-12-19, «Listo, funciona todo bien»; [decisiones](../automation/decisions/I-74-L26.md) §9), con el DLL
  único de los Lotes 25 y 26. **INTEGRADO** el 2026-12-19 por orden del Owner ([evidencia](../automation/evidence/I-74-L26-evidence.md)), sobre el Candidato
  de la integración, que suma el Lote 25.
- **Candidato:** `8f623bf4d`, CI verde (ejecución 50463191055): Core, UI completa, la UI compilada y el Plugin sin AutoCAD.
- **DLL de la validación:**
  - `D:\i74-l26-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, compilado del Candidato en un worktree aparte;
  - versión `1.0.0+8f623bf4d`;
  - SHA-256 `2E97D1E83AB37A75182F05175F5A0D6F95D602D7608912AEA40A91829C66B2B1`.
- **Guía:** [seis casos](../automation/evidence/I-74-L26-ov-guide.md).
- **Pruebas:**
  - **suite Core completa en local, sin filtro,** sobre el árbol de `8f623bf4d`: 23 319 pruebas = 22 916 correctas, 0 fallos y 403 omitidas, las de
    siempre;
  - **suite UI completa:** en el CI. En local, 488 pruebas de la página y de los editores, sobre `1719de867`, porque la suite completa quita el
    foco en la máquina del Owner.
- **Sensibilidad:** nueve piezas deshechas, una a la vez, y en las nueve falló su prueba ([decisiones](../automation/decisions/I-74-L26.md) §6 y §8).
- **Revisión independiente:** un hallazgo medio y dos bajos ([decisiones](../automation/decisions/I-74-L26.md) §7). El mismo
  revisor leyó los arreglos y los dio por resueltos (§8).
- **En AutoCAD:** lo probó el Owner, con el DLL único. La sesión no hizo una prueba propia.
