# I-73 — Evidencia de la unidad (tope en la cara exterior del Selectivo de doble profundidad)

Unit / Initiative / Workflow: `I-73` / I-73 / V2. Claim-Id `32333b46-e5a9-45d1-b8fb-9037b0ca0ef9`.
Reclamo `99ecc2879444ad4bdb55a016466a87982611c91f`, base `origin/main` `a0e12832f636eebf8787171d81db420641a67561`.

Cada afirmación se etiqueta `MEASURED`, `RECONSTRUCTED`, `INFERENCE` o `UNKNOWN` (LIFECYCLE §4).

## 1. Reclamo y clasificación

- MEASURED: `git fetch` el 2026-12-07; `origin/main` = `a0e12832` (merge de I-71).
- MEASURED: antes del reclamo, `I-73` no tenía rama, contrato, evidencia ni tag en `origin`. La búsqueda de `I-73` como palabra dio
  cero resultados en `origin/main` y en las seis ramas remotas, no había ningún tag con `I-73` y ninguna rama remota tenía «tope» en
  el nombre.
- MEASURED: el push del reclamo fue aceptado sin force (`[new branch]`).
- MEASURED: `integration/I-56` es un tag anotado con `WORKFLOW_V2_EFFECTIVE_SHA` y la pausa terminada (`end=2026-09-17T22:30:00Z`);
  `8a021fb6` es ancestro de la base.
- **Clasificación T4**: reclamo posterior a la activación, base que contiene el SHA efectivo, sin pausa. Si el Discovery muestra que
  la unidad consume un diseño V1 integrado, pasa a T7; en los dos casos es V2.
- Sesión: `claude-opus-5-5`, effort `xhigh` (observado con `get_session("self")`; ver [decisiones](../decisions/I-73.md) §2).

## 2. Ramas activas e intersecciones observadas en el reclamo (preliminar, no es DC-07)

MEASURED sobre `origin` el 2026-12-07, con `git diff --name-only origin/main...origin/<rama>`. La columna central busca los archivos de
la seguridad y del tope del Selectivo, su persistencia (`SelectivePalletDesign`, `SafetySelectionDocuments`, `AuthoredCanonical`,
`AuthoredTypedValues`) y el BOM:

| Rama | Unidad | Archivos del tope o de la seguridad del Selectivo | Otras intersecciones |
|---|---|---|---|
| `feature/cabecera-estructural-atornillada` | I-72 | `SelectiveSafetyPlacement.cs`, `SelectiveTopePlan.cs`, `SelectiveSafetyEnds.cs`, `SelectiveSafetyView.cs`, `RackCadSafetyPanel.cs`; pruebas `StructuralSelectiveTopeTests.cs`, `StructuralSelectiveTopeUiTests.cs`, `RackCadSafetyPanelTests.cs` | `docs/ROADMAP.md`: fila I-72 en el mismo punto de la tabla; `PushBackRearTopeBuilder.cs` y sus pruebas, fuera del alcance de I-73 |
| `feature/selectivo-catalogo-componentes` | I-69 | ninguno en su punta (un solo archivo cambiado, su evidencia) | su contrato declara caliente `SelectivePalletDesign.cs`, donde vive `SelectiveSafetySelection` |
| `architecture/workspace-persistente-rackcad-t6-lg` | Largueros (I-64 T6) | ninguno | `LargueroBomBuilder.cs` (BOM de largueros, no del tope) |
| `architecture/portabilidad-coordinador-principal` | I-62 | ninguno | `docs/ROADMAP.md` |
| `feature/rackmirror-espejo-semantico` | I-52 | ninguno | `docs/ROADMAP.md`, `docs/HANDOFF.md` |
| `fix/placedclone-copia-anotaciones` | I-66 | ninguno | `docs/ROADMAP.md` |

La única intersección de producto es I-72, en los archivos del tope. Se resuelve al integrar la segunda de las dos, como dice el
contrato §7; desde I-73 no se toca la rama de I-72.

## 3. Discovery: corrida de referencia e intersecciones (2026-12-07)

Soporta el [Discovery](../../initiatives/I-73-discovery.md). Clasificación T4: `MEASURED`.

- **Corrida de referencia.** Worktree de la rama en `b66e91fc` (código de producto = `a0e12832`), SDK 8.0.423, `dotnet test
  tests/RackCad.Tests/RackCad.Tests.csproj --filter "FullyQualifiedName~SelectiveTope|FullyQualifiedName~SelectivePerFondoTests|FullyQualifiedName~SelectiveMedioFrenteTests|FullyQualifiedName~SafetySelectionDocumentsTests|FullyQualifiedName~AuthoredRawReaderSafetyCensusTests"`:
  `Correctas! - Con error: 0, Superado: 186, Omitido: 0, Total: 186`. No se corrió la suite de UI ni se abrió AutoCAD.
- **Intersecciones.** Tras `git fetch`, `origin/main` = `a0e12832`. Para cada rama remota no integrada, `git diff --name-only
  origin/main...<rama>` sobre los ocho archivos que I-73 escribiría y dos vecinos (`SelectivePalletDesign.cs`, `SelectiveTopePlan.cs`):
  solo `origin/feature/cabecera-estructural-atornillada` (I-72) aparece, con ocho de los diez. Sus hunks en `SelectiveSafetyPlacement.cs`
  son de la bota (A-12) y en `SelectiveTopePlan.cs` añaden `Available` (A-11); ninguno toca `TopeSpots` ni los campos del tope.
- **Preguntas al Owner** durante el Discovery y sus respuestas: [decisiones](../decisions/I-73.md) §7.
