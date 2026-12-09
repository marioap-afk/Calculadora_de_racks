# I-74 — Evidencia de la unidad (Lote 01, peralte general de poste formado vinculable en Selectivo)

Unit / Initiative / Workflow: `I-74` (Lote 01) / I-74 / V2. Claim-Id `f08184d4-20d4-4dba-b62e-c5232a31b4fe`.
Reclamo `2dfee0686421ed4d05a504af567ec07c7bccc56b`, base `origin/main` `fb862336d2df84517ab4570c533ee3061a7b523e`.

Cada afirmación se etiqueta `MEASURED`, `RECONSTRUCTED`, `INFERENCE` o `UNKNOWN` (LIFECYCLE §4).

## 1. Reclamo y clasificación

- MEASURED: `git fetch` el 2026-12-08; `origin/main` = `fb862336` (merge de I-72), igual al main que observó el Coordinador.
- MEASURED: antes del reclamo no había rama, tag ni commit en `origin/main` con `I-74` o `ampliacion-sistema-parametrico`, ni fila en
  ROADMAP ni decisión versionada.
- MEASURED: el push del reclamo fue aceptado sin force (`[new branch]`).
- MEASURED: `integration/I-56` registra `WORKFLOW_V2_EFFECTIVE_SHA` = `8a021fb6` y la pausa terminada (`end=2026-09-17T22:30:00Z`);
  `8a021fb6` es ancestro de la base.
- **Clasificación T4**: reclamo posterior a la activación, base que contiene el SHA efectivo, sin pausa. Si el Discovery muestra que el
  lote consume un diseño V1 fuera de I-49/I-52/I-55 pasa a T7; en ambos casos es V2.

## 2. Ramas activas e intersecciones observadas en el reclamo (preliminar, no es DC-07)

MEASURED con el Git local (`git diff --name-only $(git merge-base origin/main origin/<rama>) origin/<rama>`), sin depender de comparaciones
remotas truncadas. Filtro: `ProjectVariables/`, `VentanaRackCad/`, resolutores y diseño del Selectivo, `LinkedProperty*`,
`RackDesignValidation` y sus pruebas. Los cinco worktrees locales estaban limpios (`git status --short` vacío).

| Rama | Unidad | Archivos en el filtro | Total |
|---|---|---|---|
| `architecture/workspace-persistente-rackcad-t6-lg` | Largueros (I-64 T6) | `RackCadWindowViewModel.cs`, `RackCadWindowView.xaml`, `RackCadRackDoorPort.cs`, `RackDesignValidation.cs`, `SelectiveEditorOpenTests.cs` y archivos `Larguero*` | 31 |
| `feature/selectivo-catalogo-componentes` | I-69 | ninguno (su único archivo es su evidencia) | 1 |
| `architecture/portabilidad-coordinador-principal` | I-62 | ninguno (pruebas `tests/RackCad.Tests/I62*`) | 3422 |
| `feature/rackmirror-espejo-semantico` | I-52 | ninguno (sin `src/` ni `tests/`) | 626 |
| `fix/placedclone-copia-anotaciones` | I-66 | ninguno (`src/RackCad.Application/Drawing`) | 37 |

La allowlist candidata del Coordinador no contiene ningún archivo de la rama de Largueros. Si el lote necesitara alguno, se presenta la
intersección antes de modificar.

## 3. Discovery y revisión

- MEASURED: Discovery `c03c6fc4cfb2c8013c2f2146eb04486ca2ec473c` (`docs/initiatives/I-74-discovery.md`).
- MEASURED: revisión del Coordinador CHANGES REQUIRED (`SEPARATE SESSION`) y autorizaciones del Owner para CD-I74-01/02:
  [decisiones](../decisions/I-74.md) §§3-4.
- Discovery delta y Proposal V1: `docs/initiatives/I-74-discovery-delta.md` y `docs/initiatives/I-74-proposal-v1.md`; su SHA va en el cuerpo
  del commit que los publica.

## 4. Revisiones del Architect

| Ronda | Versión revisada | Veredicto | Texto literal |
|---|---|---|---|
| R1 | Proposal V1, blob `a8d6a46b2c4d9e213cd507ceb506a13340f884dc` (commit `8bfbf1d9`) | CHANGES REQUIRED | [I-74-architect-r1.md](I-74-architect-r1.md) |
| R2 | Proposal V2, blob `2b3125e7a56a15ecd062e9930236c481f4233492` (commit `4ac459a1`) | CHANGES REQUIRED | [I-74-architect-r2.md](I-74-architect-r2.md) |
| R3 | Proposal V3, blob `f678c3c32b3cb946c1d256fe73c0a2f1538e4b7c` (commit `af9d1db8`) | CHANGES REQUIRED | [I-74-architect-r3.md](I-74-architect-r3.md) |
| R4 | Proposal V4, blob `1e2872f55f992371534dddf2f3b50746b3361cd0` (commit `84025735`) | CHANGES REQUIRED | [I-74-architect-r4.md](I-74-architect-r4.md) |
| R5 | Proposal V5, blob `69994eb2a17d51f0f9dbe968c74116b650001820` (commit `c375c5f2`) | CHANGES REQUIRED; pasa a AGREED sobre el mismo blob cuando el Coordinador registre E-1 y X-1 aceptadas | [I-74-architect-r5.md](I-74-architect-r5.md) |
| R6 | Proposal V5, blob `69994eb2a17d51f0f9dbe968c74116b650001820` (comprobación mínima sobre `59e22c8d`) | **AGREED** | [I-74-architect-r6.md](I-74-architect-r6.md) |

Transporte de todas: Codex por CLI en solo lectura, hilo `01a2588f-0525-72a0-8014-876c5b715237`, `SEPARATE SESSION`, revisor ≠ autor.

## 5. G1: mapa ejecutable (paso 1)

Clasificación T4: `MEASURED` (rutas y líneas medidas en `c3fc7769`).

- Mapa: [I-74-g1-map.md](I-74-g1-map.md), versionado antes de cualquier RED.
  - Lo redactó un subagente Claude de solo lectura de la sesión, que no escribió en ningún repositorio. La sesión lo revisó.
  - 211 métodos: 114 C, 77 C\* y 20 K.
  - Las 61 identificaciones de V5 §12 tienen método. P-21 queda absorbida, sin método.
  - Contando una vez en cada columna las filas mixtas, son 51 obligaciones conductuales y 14 caracterizaciones.
- Paquetes de trabajo:
  - WP-0: esqueleto de contratos S, RED de P-02 y entrada de catálogo E.
  - Ola 1: A (carrier y reconciliador), R (resolvedor y sitios 1-4), B (propagación), C (sesión), D1 (puerta) y D2 (borrador).
  - Ola 2: E (UI) y F (Plugin).
  - Ola 3: X (la matriz de P-24).
  - Cada WP es dueño exclusivo de sus archivos y trabaja en un worktree desacoplado. Primero hace el RED, después el GREEN.
  - La sesión integra cada WP con `merge --no-ff` (decisiones §14).
- Las discrepancias D-01..D-15 del mapa, y su disposición, están en [decisiones](../decisions/I-74.md) §15.
