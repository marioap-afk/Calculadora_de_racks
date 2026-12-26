---
schema: rackcad-initiative/v2
id: I-94
title: Protección de ADR-0003 — los paquetes de AutoCAD solo en el trabajo autorizado del CI
type: fix
status: integrated
workflow: V2
conceptual_initiative: I-94
delivery_unit: I-94 (una sola unidad)
archetype: FOUNDATION EVOLUTION
materiality: [M-04, M-08]
branch: fix/proteccion-referencias-autocad-ci
base_branch: main
priority:
size: S
depends_on: [I-13, I-29]
conflicts_with: []
hot_files: [docs/ROADMAP.md, AGENTS.md]
coordination_strategy: rama y worktree propios desde main, en paralelo con G01 e I-79; no se tocan sus ramas ni sus archivos; en docs/ROADMAP.md solo se añade la fila propia
context_packs: [delivery-validation, autocad-plugin, documentation-governance]
consumes: [ADR-0003 y su decisión I-29, ADR-0012, el trabajo build-plugin y eng/ci/verify-autocad-references.ps1 (I-13)]
extends: [la aplicación técnica de ADR-0003]
introduces: []
discovery_ref: docs/automation/evidence/I-94-evidence.md
freeze_ref: docs/initiatives/I-94-proposal-v3.md
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-94-proposal-v3.md
decision_refs: [docs/automation/decisions/I-94.md]
evidence_ref: docs/automation/evidence/I-94-evidence.md
automation_state_path:
requires_ci: true
requires_plugin_build: true
requires_autocad: false
requires_owner_decision: true
requires_owner_validation: false
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-94 — Protección de ADR-0003: los paquetes de AutoCAD solo en el trabajo autorizado del CI

**INTEGRADA** el 2026-12-26, por orden del Owner ([decisión](../automation/decisions/I-94.md) §14). El merge, su CI y la cobertura están en el tag
`integration/I-94`; lo demás, en la [evidencia](../automation/evidence/I-94-evidence.md) §9.11.

## 1. Identidad y agrupación

Una iniciativa y una sola unidad de entrega, de infraestructura de compilación. Abierta por autorización expresa del Owner sin fila previa (caso (d)
de [WORKFLOW](../WORKFLOW.md) §2): [decisión](../automation/decisions/I-94.md) §1. Es independiente de G01.

## 2. Objetivo

Que una orden de restauración o de compilación no pueda descargar ni usar `AutoCAD.NET`, `AutoCAD.NET.Core` ni `AutoCAD.NET.Model` fuera del trabajo
«Build Plugin without AutoCAD» del CI, y que falle de forma explícita antes de pedirlos.

## 3. Problema

`UseAutoCADNuGetReferences=true` activa la vía de paquetes en cualquier máquina. La norma escrita no lo impidió: ADR-0003 se incumplió
([decisión](../automation/decisions/I-94.md) §1).

## 4. Alcance y no-objetivos

Alcance: la guarda preventiva, sus pruebas, `AGENTS.md`, `docs/guias/despliegue.md` y una nota fechada al final de ADR-0003.

**Prohibición vigente, también para esta iniciativa y para todo encargo que salga de ella:** fuera del trabajo `build-plugin` del CI no se usa
`UseAutoCADNuGetReferences=true` para obtener los paquetes ni para compilar el Plugin, tampoco en sesiones en la nube. Fuera del CI, el Plugin se
compila con las DLL de AutoCAD 2025 instaladas en Windows.

Fuera de alcance: ampliar la excepción, cambiar versiones, origen, aislamiento o las catorce restricciones, la lógica del producto, `RackCad.sln`, los
proyectos de pruebas, la geometría de G01, la limpieza de la PC de trabajo y la cuestión jurídica.

## 5. Fundaciones y evolución

```text
Consumes: ADR-0003 (decisión I-29), ADR-0012, build-plugin y verify-autocad-references.ps1 (I-13)
Extends: la aplicación técnica de ADR-0003, con una guarda
Introduces: —
```

**Entrada de FOUNDATIONS ([lifecycle](../INITIATIVE_LIFECYCLE.md) §4.1): no aplica.** Ni se redacta aquí ni se publica en el cierre, por estas razones:

- **No hay entrada que cambiar.** `Extends` no nombra ninguna: dice que I-94 refuerza cómo se aplica ADR-0003. En [FOUNDATIONS](../FOUNDATIONS.md) no hay
  entradas de ADR-0003, de ADR-0012 ni de la verificación de referencias de I-13.
- **Una entrada nueva no sería elegible.** El registro pide un punto de extensión declarado o un consumidor ajeno a la iniciativa que la introdujo. La guarda
  no ofrece extensión: su contexto autorizado es cerrado, y ampliarlo exige revisar ADR-0003. Tampoco hay otro consumidor: vive en el Plugin, y el script que
  llama a su arnés solo lo ejecuta `build-plugin`. Por eso el Discovery aceptado no activa M-05, M-06 ni M-07.
- **El arquetipo no lo cambia.** Es FOUNDATION EVOLUTION por M-04 y M-08: cambia qué falla y añade una nota a un ADR aceptado, no una entrada del registro.

La regla vive en ADR-0003, `AGENTS.md` y la guía de despliegue. Si otra iniciativa abre un punto de extensión, le tocará a ella redactar la entrada.

## 6. Discovery, decisiones y Freeze

- Discovery: aceptado por el Coordinator (INF-R1) con el arquetipo FOUNDATION EVOLUTION; [evidencia](../automation/evidence/I-94-evidence.md)
- Diseño: [Proposal V3](I-94-proposal-v3.md), `Frozen: YES`. No se edita: un cambio pide una enmienda A-n
- Acuerdo: [dictamen de INF-R1](../automation/evidence/I-94/INF-R1-dictamen-v3.md), `AGREED`
- A-n: ninguna
- Historial: la [V1](I-94-proposal-v1.md) y la [V2](I-94-proposal-v2.md) recibieron CHANGES REQUIRED. Paquetes de revisión:
  [V1](I-94-architect-package-v1.md), [V2](I-94-architect-package-v2.md) y [V3](I-94-architect-package-v3.md)
- Decisiones: [decisions/I-94.md](../automation/decisions/I-94.md)
- Paridad de capacidades: no aplica

## 7. Dependencias, archivos calientes y coordinación

Depende de I-13 e I-29, integradas. `docs/ROADMAP.md` y `AGENTS.md` son compartidos: aquí solo se añade lo propio. `docs/HANDOFF.md` no se toca hasta
el cierre.

## 8. Gates funcionales

Uno: **G1, la protección y sus normas** ([Freeze](I-94-proposal-v3.md) §8). **Cerrado:** `GATE PASS` del Coordinator, con una
excepción de orden que el Owner aceptó solo para este gate ([decisión](../automation/decisions/I-94.md) §10). El Owner aceptó también
que el commit de Freeze no lleve su tráiler ([decisión](../automation/decisions/I-94.md) §12). La conformidad final
está emitida y el Candidato, declarado ([decisión](../automation/decisions/I-94.md) §13) e integrado (§14).
[Paquete de revisión](I-94-g1-review-package.md), [evidencia](../automation/evidence/I-94-evidence.md) §9.

## 9. Owner Validation

- Requiere AutoCAD: no; no cambia el dibujo ni el DLL.
- Requiere Owner Validation: no por comportamiento de dibujo. La compilación local con AutoCAD 2025 instalado, ya hecha, y el inventario
  de paquetes de la PC de trabajo, aún abierto, son de una sesión en Windows: [relevo](../automation/evidence/I-94/relevo-windows.md).

## 10. Evidencia y entrega

Evidencia en `docs/automation/evidence/I-94-evidence.md`; tag `integration/I-94`. La integración a `main` exigía la orden expresa del Owner,
dada el 2026-12-26.

## 11. Criterios de aceptación

- Fuera del trabajo autorizado, pedir la vía de paquetes falla con un mensaje propio, antes de la primera solicitud de NuGet por esos paquetes.
- Si el arnés de la guarda falla, `build-plugin` falla sin haber llegado a restaurar los paquetes.
- El modo predeterminado no los incorpora y sigue usando las DLL instaladas.
- `build-plugin` sigue verde con los mismos controles, y los cuatro trabajos obligatorios también, sobre el SHA correspondiente.

## 12. Condiciones para detenerse

Una revisión obligatoria de otra sesión; un diseño que necesite ampliar la excepción u otro cambio material; un cambio de `main` que afecte al trabajo
autorizado; o no poder garantizar el aislamiento de una prueba.

## 13. Hallazgos fuera de alcance

- La fila «Solo se publica cobertura de tests» de ADR-0003 y la cabecera de `ci.yml` ya no describen el CI. No afectan a la guarda y no se corrigen aquí.
- La PC de trabajo puede conservar copias de los paquetes: condición 2 de la [decisión](../automation/decisions/I-94.md). Sigue abierta.
- El resto, en [ideas-futuras](../ideas-futuras.md), «I-94 — después del cierre».
