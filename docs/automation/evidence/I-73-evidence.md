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

## 4. Revisión del Architect y acuerdo de la Proposal V4 (2026-12-07)

Clasificación T4: `MEASURED` (veredictos tal como los emitió el revisor; identidades por `git rev-parse`).

- **Revisor.** Subagente Architect de solo lectura, con el mismo modelo que la sesión autora (decisiones §6). En la ronda 1 tuvo
  contexto limpio; en las rondas 2 a 4 fue el mismo subagente, con el contexto resumido de las anteriores, y así lo declaró en cada
  veredicto. No redactó ninguna propuesta y no escribió en el worktree.

| Ronda | Versión revisada | Veredicto | REQUIRED que cerró | REQUIRED que abrió |
|---|---|---|---|---|
| 1 | V1, `fa610bae95165d779ddce8dba3aaa66f1e91545f` | `BLOCKED — OWNER DECISION` | — | AR-01..AR-10 (AR-02 del Owner) |
| 2 | V2, `403f8d807818026ebd2c52f3cac35b4cdcba5cc1` | `CHANGES REQUIRED` | AR-01..AR-10 | AR-17 |
| 3 | V3, `c03275393a1f658ff60baf786d8d9de219f24e55` | `CHANGES REQUIRED` | AR-17 | AR-22 |
| 4 | V4, `51e243b464e6867ce230e1b7179ad2da1082f553` | **`AGREED`** | AR-22 | ninguno |

- **Decisiones del Owner durante la revisión:** AR-02, en [decisiones](../decisions/I-73.md) §8; precisión de su lectura en §9. No
  queda ninguna decisión del Owner pendiente.
- **OPTIONAL.** AR-11..AR-16, AR-18..AR-21, AR-23 y AR-24 están incorporados. AR-25 (ronda 4) pide escribir en INV-09 lo que guarda
  «Las dos caras»; no se aplica al texto para no invalidar el acuerdo, que está ligado al blob. La prueba de INV-09 sigue §3.5, que ya lo
  dice: «Las dos caras» guarda `TopeFondo = −1` y deja compartido sin cambio.
- **Versión acordada:** commit `51e243b464e6867ce230e1b7179ad2da1082f553`, ruta `docs/initiatives/I-73-proposal-v4.md`, blob
  `d51d567d33ab88a4d4916f08bd3aa88ed67c11ae`.
- **Acuerdo del Coordinator.** Lo da esta misma sesión (`SAME-SESSION ROLE`, decisiones §6) sobre esa versión exacta: el diff contra la
  V3 es el que la V4 §13 describe, cada hallazgo tiene su disposición en §14 de la V2, la V3 y la V4, y ninguna EXP-01 clase A está
  abierta. La orden de decisiones §6 autoriza el Freeze de la versión acordada y la implementación de G1; no autoriza integrar, usar
  AutoCAD ni la Owner Validation.

## 5. Freeze (2026-12-07)

Clasificación T4: `MEASURED` (`git rev-parse`).

- **Versión acordada:** commit `51e243b464e6867ce230e1b7179ad2da1082f553`, ruta `docs/initiatives/I-73-proposal-v4.md`, blob
  `d51d567d33ab88a4d4916f08bd3aa88ed67c11ae` (§4). El blob de esa ruta era el mismo en el padre del commit de Freeze.
- **Commit de Freeze:** `0fbc9234ada47010eee4fbcc1779fee0d19c9d67`, «I-73: Freeze (Frozen: YES)». Solo cambia la línea `Frozen`
  (`NO` → `YES`). Blob congelado: `3bcc9f85315b2b71745967da6204292561fc6e29`. Trailers: `Freeze: I-73
  docs/initiatives/I-73-proposal-v4.md`, `Initiative-Id: I-73`, `Unit: I-73`, `Claim-Id` de la unidad y `Co-Authored-By`.
- **Desde aquí** la Proposal V4 es inmutable; un cambio posterior a algo congelado es una enmienda A-n.

## 6. G1: implementación, RED por sabotaje y GREEN (2026-12-08)

Clasificación T4: `MEASURED` (SDK 8.0.423 de `%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe`; identidades por `git rev-parse`; salidas
completas en el scratchpad de la sesión, no versionadas).

- **Commits.** `7534c9be3d96b2b85311221d06c076b929dd2e11`: nota posterior de ADR-0014 (M-08), antes del producto, como pide la V4 §4;
  solo documentos. `3098b5806b681a1a5dc288c94d9a37c141bac23a`: producto y pruebas, subido sin force.
- **Diff `a0e12832..3098b580` sobre `src` y `tests`:** 21 archivos, 1484 inserciones y 62 borrados, todos dentro de la escritura
  prevista de la V4 §10. Producto: `SelectiveSafetyConfig.cs` (Domain); `SafetySelectionDocuments.cs`,
  `SelectivePalletDesignDocument.cs` (solo la propiedad `TopeFace`), `AuthoredRawReader.Shapes.cs`, `AuthoredCanonical.cs`,
  `AuthoredTypedValues.cs`, `SelectiveSafetyPlacement.cs` (solo `TopeSpots`), `SelectiveDraftEditor.cs` (solo `SetFondoCount`) y el
  nuevo `SelectiveTopePosition.cs` (Application); `RackCadSafetyPanel.cs` (UI). Pruebas nuevas: `SelectiveTopeFaceRuleTests`,
  `SelectiveTopeFaceDrawingTests`, `SelectiveTopeFondoCountTests` y `SelectiveTopeFaceAuthorityTests`. Pruebas existentes que la V4
  nombra: los cuatro censos (`I58F1DomainOracle.cs`, `PushBackEditableStateCopyTests.cs`, `PushBackFullDraftLoadTests.cs`,
  `WorkspaceDraftPilotStateTests.cs`, INV-07), `ClassicSafetyAcceptTests.cs` (INV-11), `RackCadSafetyPanelTests.cs` y
  `SelectiveSafetyTabTests.cs` (INV-12). No se tocan los STOP, `SelectiveTopePlan.cs`, `SelectivePalletDesign.cs` ni el Plugin.

**RED natural (INV-07).** La primera Core Full con el producto y sin tocar los censos dio 2 fallos: los censos de la selección de
seguridad no clasificaban el campo nuevo `SelectiveTopeConfig.Face`. Se clasificó en los cuatro censos.

**RED por sabotaje**, sobre `3098b580` con el árbol limpio antes y después de cada uno. Cada sabotaje es un reemplazo exacto en un solo
archivo, se corre el filtro de su prueba y se revierte con `git checkout`; el resumen se escribió con `HEAD` = `3098b580` y terminó en
`DONE` sin ningún `ABORT`:

| ID | Sabotaje | Obligación | Filtro (total) | Fallan |
|---|---|---|---|---|
| S1 | «Las dos caras» activa con 2 o más fondos (`TopeSpots`) | INV-01, INV-02 | `SelectiveTopeFaceRuleTests` (16) | 9: entre ellas `Each_face_draws_its_post_with_any_number_of_fondos` (n = 2…5) y `Without_a_face_the_spots_are_exactly_those_of_before` |
| S2 | la frontal deja de dibujarse si hay cara (`SelectiveTopePlan`, solo el sabotaje) | INV-04 | `SelectiveTopeFaceDrawingTests` (21) | 3: `The_frontal_does_not_change` (2 Left, 2 Right, 3 Left) |
| S3 | sin `WhenWritingNull` en `TopeFace` | INV-05, INV-14 | Drawing + Authority (24) | 2: `Dynamic_and_push_back_do_not_write_the_face`, `The_face_is_copied_and_round_trips_and_none_is_not_written` |
| S4 | `k−1` literal en un hueco, en vez de `idx(k−1)` | INV-09 | `SelectiveTopeFaceRuleTests` (16) | 3: `The_central_gap_is_stored_automatic`, `The_central_gap_on_the_default_tope_leaves_the_default_tope`, `What_the_panel_writes_is_drawn_and_reads_back_the_same` |
| S5 | «Número de fondos» no conserva la cara (sin `KeepFace`) | INV-15 | `SelectiveTopeFondoCountTests` (13) | 5: n0 = 1…5 |
| S6 | la comparación tipada de AUTH-13 no compara la cara | INV-06 | `SelectiveTopeFaceAuthorityTests` (3) | 1: `Auth13_reads_the_face_and_its_absence_is_no_face` |
| S7 | el canónico de AUTH-13 acepta un valor fuera del enum | INV-06 | Authority (3) | 1: la misma |
| S8 | el lector crudo de AUTH-13 no conoce el miembro | INV-06, INV-07 | Authority + censo del lector crudo (6) | 2: la misma y `EveryMemberThatTheSafetyDocumentsWriteIsKnownToTheRawReader` |
| S9 | el resumen dice «en la cara posterior» | INV-13 | `SelectiveTopeFaceRuleTests` (16) | 1: `The_summary_says_the_words_of_the_choice` |
| S10 | «Contra qué fondo» también en una cara (UI) | INV-12 | `RackCadSafetyPanelTests` (29) | 4: n = 1…4 |
| S11 | «Cara derecha» guarda solo la cara | INV-11 | `ClassicSafetyAcceptTests` (38) | 2: los dos casos «R» del Aceptar del clásico |

**GREEN.** Sin sabotaje, las cuatro clases nuevas de Core (53 pruebas: 16 + 21 + 13 + 3, según los totales de las corridas de
arriba), los censos y las clases de UI de INV-11 e INV-12 pasan. Lo que cuenta son las suites completas sobre el commit (§7), con 0
fallos.

**Suites.**

| Corrida | Árbol | Resultado | ¿Cuenta? |
|---|---|---|---|
| Core Full, antes del commit | con el producto sin commitear | 19747 superadas, 0 fallos, 403 omitidas (9 m 1 s) | no: exploratoria |
| UI Full, antes del commit | igual | 3430 superadas, 0 fallos, 48 omitidas (18 m 40 s) | no: exploratoria |
| Build del Plugin, antes del commit | igual | 0 errores, 0 avisos | no: exploratoria |
| Core Full, UI Full y builds Debug sobre `3098b580` | limpio | §7 | sí |

**CI.** Run `48002740128`, `event=push`, `ref=refs/heads/feature/tope-doble-profundidad`, `head_sha=3098b580`, conclusión
`success`, con los 4 jobs en `success`: «Tests (Domain + Application)», «Build UI (WPF, valida API de Application)», «UI Tests (WPF
controls, net8.0-windows)» y «Build Plugin without AutoCAD».

**Residuales**, sin efecto en el comportamiento: AR-25 (ronda 4, §4); AR-26, AR-27 y AR-28 de la conformidad
([decisiones](../decisions/I-73.md) §11), solo comentarios, que pasan a `docs/ideas-futuras.md` en el cierre.

## 7. Ronda del Candidato y READY sobre `3098b580` (2026-12-08)

Clasificación T4: `MEASURED`. Las corridas de esta sección se hicieron **después** del commit, en el worktree de la rama, con
`git status --porcelain` vacío al empezar y al terminar.

```text
Candidate SHA:         3098b5806b681a1a5dc288c94d9a37c141bac23a
Arbol limpio:          SI (status-lines 0 antes de Core Full y despues de los builds)
SDK resuelto:          8.0.423 (%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe)
Core Full local:       PASS  19747 superadas, 0 fallos, 403 omitidas, 20150 total (00:37:12-00:44:03 UTC-6, 6 m 30 s)
UI Full local:         PASS  3430 superadas, 0 fallos, 48 omitidas, 3478 total (empieza 00:44:03 UTC-6, 11 m 19 s de pruebas)
Debug UI build:        PASS  0 errores, 0 avisos
Debug Plugin build:    PASS  0 errores, 0 avisos (termina 00:55:54 UTC-6)
CI exact SHA:          run 48002740128, event=push, ref=refs/heads/feature/tope-doble-profundidad, head_sha=3098b580,
                       4 jobs success (Tests, Build UI, UI Tests, Build Plugin)
Owner validation:      required; pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json), 525620 bytes, 2026-12-06 12:57:27,
                       SHA-256 027F8A27E8E1E8B32BA61CED46B1F8BB9635C9AC8E2735A9EAF8C63AF9DA7AAF
```

**READY-01..READY-09**, en orden; fetch de `origin` a las 00:56 UTC-6 (06:56Z):

| ID | Estado |
|---|---|
| READY-01 | cumplido: Freeze completo ([Proposal V4](../../initiatives/I-73-proposal-v4.md), `0fbc9234`); sin diferimientos ni A-n |
| READY-02 | cumplido: G1 con `GATE PASS` del Coordinator ([decisiones](../decisions/I-73.md) §11); decisiones y documentos versionados; la nota posterior de ADR-0014 está en `7534c9be` |
| READY-03 | cumplido: sin REQUIRED abierto (el Architect dio `CONFORMING` sin REQUIRED), sin discrepancia A y sin decisión del Owner pendiente |
| READY-04 | cumplido: `origin/main` = `a0e12832`, ancestro del Candidato y sin commits nuevos (`HEAD..origin/main` = 0): no hace falta rebase. Las ramas que se cruzan siguen donde estaban: I-72 `bf2df7e3`, I-69 `b8ee58fa`, Largueros `e05c21cf` |
| READY-05 | cumplido: las focales y las suites completas sobre `3098b580` en verde (§6 y arriba) y el CI propio del SHA, run `48002740128`, con los 4 jobs en `success` |
| READY-06 | cumplido: Architect `CONFORMING` y Coordinator `CONFORMING` sobre `3098b580` ([decisiones](../decisions/I-73.md) §11) |
| READY-07 | cumplido: producto en `3098b580`, árbol limpio, sin cambio ni commit de producto pendiente |
| READY-08 | cumplido: OV-1..OV-10 de la V4 §9 asignados a I-73, todos para este SHA; ningún escenario retirado |
| READY-09 | cumplido: blob acordado `d51d567d` = blob de la V4 en `51e243b4` y en el padre de `0fbc9234`; `0fbc9234` solo cambia la línea `Frozen` (blob `3bcc9f85`), que sigue igual en `3098b580`; sin A-n; unidad V2 sin fuente V1; decisiones y evidencia solo con secciones añadidas al final |

```text
FINAL_CANDIDATE_SHA:   3098b5806b681a1a5dc288c94d9a37c141bac23a
Owner validation:      pending
```

`FINAL_CANDIDATE_SHA` es el SHA de **producto**. Los commits posteriores de la rama solo tocan documentos y no son el Candidato (mismo
criterio que I-71). Esta evidencia se reutiliza para el smoke y la Owner Validation solo mientras sigan iguales el SDK, el árbol
limpio, la versión de AutoCAD y la biblioteca de bloques.

## 8. Smoke técnico sobre `3098b580`: FAIL, AutoCAD abortó al elegir una cara (2026-12-08)

Clasificación T4: `MEASURED`, salvo lo marcado `INFERENCE`. Orden del Owner: [decisiones](../decisions/I-73.md) §10. Lo hizo la sesión;
no sustituye la Owner Validation, que sigue pendiente. La decisión que sigue está en [decisiones](../decisions/I-73.md) §12.

```text
Candidato:          3098b5806b681a1a5dc288c94d9a37c141bac23a, DLL Debug del worktree de la rama
AutoCAD:            2025, ACADVER 25.0s, build 25.0.171.0.0; un proceso por fase, creado por COM desde un anfitrión en segundo
                    plano que comprobó que era nuevo (fase A pid 36444, fase B pid 37648); ningún AutoCAD del Owner abierto
Carga:              NETLOAD por la línea de órdenes; el aviso de seguridad, «Load Once», contestado con un clic de pantalla
Biblioteca:         la de §7, sin cambios
Evidencia local:    D:\i73-smoke\20261208\ (dibujos, volcados de COM, informe de error de AutoCAD). No se versiona.
```

DLL leídos de los archivos, sin cargarlos (versión de producto, tamaño, hora de escritura y SHA-256):

| Fase | DLL | Versión | Bytes | Escrito | SHA-256 |
|---|---|---|---|---|---|
| A (base) | `RackCad.Plugin.dll` | `1.0.0+a0e12832…` | 495616 | 2026-12-08 00:58:24 | `C42167549A1934ADB6EEE2A28F1916C9EEBDF2645B784B3EA41B623FFF52E529` |
| A (base) | `RackCad.UI.dll` | `1.0.0+a0e12832…` | 2948096 | 2026-12-08 00:58:21 | `077F837EE21DE0B45257B2E00B224F72F576B74298A3695F4EAB12604C5F1138` |
| A (base) | `RackCad.Application.dll` | `1.0.0+a0e12832…` | 3480064 | 2026-12-08 00:58:03 | `4F24230B078448B94126126146E67A04E25935E167536357EC9B5FE3C545EE04` |
| A (base) | `RackCad.Domain.dll` | `1.0.0+a0e12832…` | 127488 | 2026-12-08 00:57:53 | `1FC5DFCFBA7B3F9E8A4270113F8582BE856510784BD27209F69E0C4CF804CECE` |
| B (Candidato) | `RackCad.Plugin.dll` | `1.0.0+3098b580…` | 495616 | 2026-12-08 00:55:52 | `D031B179B741D2B5F79C3F3708BF81A8ED9AEAAA697D394C7E1AE57F29D13E0D` |
| B (Candidato) | `RackCad.UI.dll` | `1.0.0+3098b580…` | 2947584 | 2026-12-08 00:44:13 | `296D977EECAEBFF517536123D8A62511C3AB1065E60D8AA44F9CABFC28C40001` |
| B (Candidato) | `RackCad.Application.dll` | `1.0.0+3098b580…` | 3488256 | 2026-12-08 00:37:22 | `1916B505110E84918A82AF128A3293DF3D8A68B501603B078F898B048C28B6C6` |
| B (Candidato) | `RackCad.Domain.dll` | `1.0.0+3098b580…` | 127488 | 2026-12-08 00:30:33 | `98CDF4447F9FC947ACBCE6DAB6A09A52CE054095118D31130037681B88784AFA` |

La fase A usó un worktree aparte de la rama base (`a0e12832`, árbol limpio) solo para dibujar los racks «de antes» de OV-6 y OV-7.

**Fase A, build base.** En un dibujo nuevo, por la ventana, dos racks de 2 fondos con la seguridad guardada como antes de I-73, cada uno
con 3 vistas (frontal F1, lateral 1 y planta): A1 con «Fondo 2» + «Ambos», uno por fondo, y A2 con «Fondo 2» + «Derecha». Topes medidos
en las definiciones: A1, lateral X = 54.875 (3) y 95.125 (3), planta 54.875 en espejo y 95.125; A2, lateral y planta X = 95.125.

**Fase B, Candidato**, sobre una copia de ese dibujo:

| OV | Resultado | Medido |
|---|---|---|
| OV-6 | PASS | El panel mostró A1 como «Entre fondo 1 y fondo 2 y cara derecha». «Actualizar» dibujó lo mismo: lateral X = 54.875 (3) y 95.125 (3), planta 54.875 en espejo y 95.125, y las mismas piezas por definición. El rack se renombró a «A1 Fondo2 Ambos R» para poder actualizar: un borrador sin cambios deja «Actualizar» deshabilitado. |
| OV-7, rack de antes | PASS | A2 se mostró como «Cara derecha». Al pasar a 3 fondos en la ventana siguió en la cara derecha: lateral X = 149.125 (3) y planta X = 149.125 (2). |
| OV-1 | FAIL | AutoCAD abortó al elegir «Cara izquierda» (abajo). No llegó a dibujarse. |
| OV-2, OV-3, OV-4, OV-5, OV-7 con rack nuevo, OV-8, OV-9, OV-10 | NO EJECUTADOS | El proceso abortó. Sobre un Candidato que hay que rehacer no se siguen. |

**El fallo.** En un dibujo nuevo, «Nuevo» → «Selectivo en esta ventana», rack «B1 Cara izquierda» de 2 fondos con la variante de tope
`Poste tope de 3 x 1 5/8`, que queda por omisión en «Entre fondo 1 y fondo 2» con «Uno compartido». En «Extremos y seguridad», familia
Topes, se abrió con el ratón la lista «Dónde va el tope» y se pulsó «Cara izquierda». El primer clic no cambió nada visible; con el segundo,
a las 01:35:05 (UTC-6), AutoCAD mostró «FATAL ERROR: Unhandled e0434352h Exception at A8F356CAh» y abortó. El informe de error de AutoCAD
dice código `0xE0434352` (excepción de .NET no manejada) en `KERNELBASE.dll`, dibujo `ov-nuevos.dwg`, build `25.0.171.0.0`, y su pila
administrada es:

```text
System.Windows.Controls.Primitives.Selector.OnSelectedItemsCollectionChanged
System.Windows.Controls.SelectedItemCollection.InsertItem
System.Windows.Controls.Primitives.Selector.UpdateSelectedItems
System.Windows.Controls.Primitives.Selector.UpdatePublicSelectionProperties
System.Windows.Controls.Primitives.Selector.SelectionChanger.End
System.Windows.Controls.Primitives.Selector.SelectionChanger.SelectJustThisItem
System.Windows.Controls.ComboBox.NotifyComboBoxItemMouseUp
System.Windows.Controls.ComboBoxItem.OnMouseLeftButtonUp
(enrutado de WPF y bucle de mensajes)
Excepción: System.InvalidOperationException: Can only change SelectedItems collection in multiple selection modes.
           Use SelectedItem in single select modes.
```

La sesión copió el informe a la carpeta local, cerró el anfitrión y terminó el proceso 37648 (comprobado como el que había creado el
anfitrión) y el diálogo de informe de AutoCAD, sin enviar el informe.

**Causa.** La V4 §3.1 y §5 hacen que «Contra qué fondo» solo exista en un hueco. Al elegir una cara o un hueco en «Dónde va el tope»,
la lista de campos del inspector cambia de claves, y `RackCadSafetyInspector.MergeFields` (`RackCadSafetyPanel.cs`) la reemplazaba
entera. Eso pasa dentro de la escritura que WPF hace del `SelectedValue` enlazado mientras aún aplica la elección (`UpdatePublicSelectionProperties`):
el contenedor del propio combo se desenlaza a mitad de su selección, la lista se vacía, empieza y termina una selección anidada, y al
volver WPF lanza la excepción. Medido con la sonda de abajo; el detalle del mecanismo dentro de WPF es `INFERENCE`, coherente con la
pila. Antes de I-73 los campos del tope tenían las mismas claves para un número de fondos dado.

Las pruebas de G1 no lo vieron: INV-12 maneja el modelo de vista (`SelectedValue` del elemento), no el combo de WPF.

**Reproducción.** Una sonda temporal, no versionada y ya fuera del worktree, sobre `3098b580` con la vista real del Selectivo:

| Caso | Resultado |
|---|---|
| `SelectedIndex` por código, vista sin mostrar, 2 fondos, hueco → cara | no lanza |
| Ventana mostrada, lista abierta, mouse-up en el elemento, 2 fondos, «Entre fondo 1 y fondo 2» → «Cara izquierda» | lanza la misma `InvalidOperationException` |
| Igual, «Cara derecha» → «Entre fondo 1 y fondo 2» (el campo vuelve) | lanza |
| Igual, 3 fondos, «Entre fondo 2 y fondo 3» → «Cara izquierda» | lanza |
| Igual, 1 fondo, «Las dos caras» → «Cara izquierda» (sin «Contra qué fondo») | no lanza |
| Igual, 2 fondos, la combinación de antes «gR» → «Cara izquierda» (la opción sale de la lista; las claves no cambian) | no lanza |

**Arreglo propuesto**, sin commit, a la espera del Owner ([decisiones](../decisions/I-73.md) §12). Vale solo para la familia de topes
del Selectivo, como pidió el Architect (AR-29). En esa familia, `RackCadSafetyInspector.MergeFields` quita solo los campos que se van,
inserta solo los que llegan y refresca los demás en su sitio. Si las claves se repiten o cambian de orden, la lista se sigue
reemplazando. En cualquier otra familia del Selectivo, del Dinámico y del Push Back, el inspector hace lo mismo que en `3098b580`.

Una primera versión fundía por partes en todas las familias, y se descartó. Dejaba con la etiqueta vieja un campo que se queda pero
cambia de nombre: en las botas de Push Back, «Ubicación general» no pasaba a «Ubicación general · lado A» al encender «Rack de dos
sentidos».

Pruebas nuevas:

- `SelectiveTopeWhereMouseTests` (INV-16, UI), en una ventana mostrada, con la lista abierta y el mouse-up en el elemento:
  - 2 fondos: del hueco por omisión a «Cara izquierda», al hueco y a «Cara derecha»;
  - 3 fondos: lo mismo con el hueco del centro;
  - 2 fondos: de «gR» y de «Ninguno», que solo salen al leer, a un hueco;
  - 1 fondo, sin «Contra qué fondo», como control;
  - con teclado: flechas con la lista cerrada e Intro con la lista abierta, y el foco sigue en la lista tras cada tecla (AR-32);
  - «Fondos» de 2 a 1 y otra vez a 2 con la lista de los topes a la vista: el combo es el mismo y sus opciones siguen al número de
    fondos (AR-33).

  Comprueba que el combo es el mismo objeto, el valor, la lista cerrada, la cara del borrador y las claves de los campos. En el cambio
  de fondos no comprueba la cara del borrador, porque lo guardado no se reescribe (V4 §3.6).
- `RackCadPushBackEditorTests.TheBootsOfAPushBackShowTheLabelOfTheSideWhenTheRackGoesTwoWayAndBack` (guarda de AR-29): con Botas en
  el inspector, se enciende y se apaga «Rack de dos sentidos», y la etiqueta de «Ubicación general» sigue al número de lados.

Medido con el árbol **sucio** (el arreglo sin commit), así que **no es evidencia de Candidato**:

```text
Sin arreglo (producto 3098b580):
  INV-16, ratón: 2 fondos, 3 fondos, «gR» → hueco, «Ninguno» → hueco   4 de 4 fallan con la misma InvalidOperationException
  INV-16, ratón, 1 fondo (control)                                      pasa
  INV-16, teclado                                                       falla: no lanza, pero el combo se rehace (otro objeto)
  INV-16, cambio de fondos 2 → 1 → 2                                    falla: no lanza, pero el combo se rehace al pasar a 1
  Guarda de AR-29                                                       pasa
Con la versión general descartada (sin los casos de AR-32 y AR-33):
  INV-16                                                                6 de 6 pasan
  Guarda de AR-29                                                       falla: «Ubicación general» en vez de «Ubicación general · lado A»
Con el arreglo propuesto:
  INV-16 (7 casos, con AR-32 y AR-33) y guarda de AR-29                 8 de 8 pasan
  Panel de seguridad, su pestaña del Selectivo y editor de Push Back    89 de 89 pasan (antes de AR-32 y AR-33)
  UI Full (prevalidación, antes de AR-32 y AR-33)                       3437 pasan, 0 fallan, 48 omitidas (3485), 10,9 min
Versión general, con la prueba de entonces (2 casos), UI Full:          3432 pasan, 0 fallan, 48 omitidas (3480), 17 m 47 s
```

El parche, las pruebas y las salidas completas de las dos UI Full están en la carpeta local del smoke, `arreglo-propuesto\`.

Estado: el smoke de `3098b580` queda en **FAIL**. Ese Candidato no pasa a la Owner Validation. Después de la medición, el worktree de la
rama volvió a quedar limpio en `030641bf`; el arreglo y las pruebas se guardaron fuera del repositorio.

## 9. Ronda del Candidato con A-1 y READY sobre `c30c503d` (2026-12-08)

Clasificación T4: `MEASURED`. La ronda la autorizó el Owner ([decisiones](../decisions/I-73.md) §13). Usa el SDK 8.0.423 de
`%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe` y toma las identidades por `git rev-parse`. Las salidas completas están en el scratchpad
de la sesión y no se versionan.

**Commits**, los dos subidos sin force:

- `06972974c0e593d2735c459b55941226ae8a69c7`: A-1 vigente ([I-73-A-1.md](../../initiatives/I-73-A-1.md), blob `7ccd6327`), decisiones §13 y
  el contrato. Solo documentos, antes de cualquier evidencia de esta ronda.
- `c30c503d952f33256fd775bd096f5ef6f0e57e95`: producto y pruebas.

**Diff `a0e12832..c30c503d` sobre `src` y `tests`:** 23 archivos, con 1804 inserciones y 74 borrados. Frente a `3098b580` cambian 8:

- `RackCadSafetyPanel.cs`: el inspector (`Set`, `MergeFields` y los ayudantes nuevos `Merges` y `Refresh`) y la llamada a
  `Inspector.Set` de `RefreshInspector`, como dice A-1;
- las dos pruebas nuevas de A-1, `SelectiveTopeWhereMouseTests` y `RackCadPushBackEditorTests.I73.cs`;
- AR-26 (solo el comentario XML de `SelectiveSafetyConfig.cs`);
- AR-28 (las cabeceras de las cuatro pruebas de I-73).

No se tocan los STOP, `SelectiveTopePlan.cs`, `SelectivePalletDesign.cs` ni el Plugin.

**Respecto de la prueba propuesta en §8**, `SelectiveTopeWhereMouseTests` lleva dos cambios ([decisiones](../decisions/I-73.md) §13):

- **AR-34:** con 2 y 3 fondos, las secuencias del ratón son «L,R,g1» y «L,R,g2», es decir, hueco → cara, cara → cara y cara → hueco;
- **AR-36:** con el teclado, el foco también se comprueba entre Arriba e Intro con la lista abierta.

**RED por sabotaje**, sobre `c30c503d` con el árbol limpio antes y después de cada uno, por el mismo método que en §6. El resumen se
escribió con `HEAD` = `c30c503d` y terminó en `DONE`, sin ningún `ABORT`.

| ID | Sabotaje | Obligación | Filtro (total) | Fallan |
|---|---|---|---|---|
| S12 | el sabotaje de INV-16 de A-1, aplicado en el argumento `byParts` de la llamada a `Inspector.Set` de `RefreshInspector`, que pasa a `false`: la lista del tope se vuelve a reemplazar entera en `MergeFields`, el camino exacto de `3098b580` (AR-39) | INV-16 | `SelectiveTopeWhereMouseTests` (7) | 6: los 4 casos con ratón que cambian de claves (2 fondos, 3 fondos, «gR» → hueco y «Ninguno» → hueco) con la misma `InvalidOperationException` del smoke; el teclado y el cambio de fondos 2 → 1 → 2 por `Assert.Same` (el combo se rehace). Pasa el control de 1 fondo |
| S13 | `byParts` verdadero por omisión y en la llamada: fusión por partes en todas las familias | guarda de AR-29 | `RackCadPushBackEditorTests` (32) | 1: la guarda (esperado «Ubicación general · lado A», real «Ubicación general») |
| S10 | «Contra qué fondo» también en una cara | INV-12 | `RackCadSafetyPanelTests` (29) | 4: n = 1…4, como en §6 |
| S11 | «Cara derecha» guarda solo la cara | INV-11 | `ClassicSafetyAcceptTests` (38) | 2: los dos casos «R», como en §6 |

Los sabotajes S1 a S9 son de Core, sobre archivos que no cambian desde `3098b580`. No se repiten: sus pruebas pasan en la Core Full de
abajo.

**GREEN.** Las focales de UI (`SelectiveTopeWhereMouseTests`, `RackCadPushBackEditorTests`, `RackCadSafetyPanelTests` y
`SelectiveSafetyTabTests`) dieron 90 de 90 antes del commit, con el mismo contenido; esa corrida no cuenta como evidencia. Lo que
cuenta son las suites completas sobre el commit, de abajo, con 0 fallos.

```text
Candidate SHA:         c30c503d952f33256fd775bd096f5ef6f0e57e95
Arbol limpio:          SI (status-lines 0 antes de los sabotajes, de Core Full y despues de los builds)
SDK resuelto:          8.0.423 (%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe)
Core Full local:       PASS  19747 superadas, 0 fallos, 403 omitidas, 20150 total (empieza 06:45:02 UTC-6, 5 m 43 s de pruebas)
UI Full local:         PASS  3438 superadas, 0 fallos, 48 omitidas, 3486 total (empieza 06:51:20 UTC-6, 29 m 50 s de pruebas)
Debug UI build:        PASS  0 errores, 0 avisos
Debug Plugin build:    PASS  0 errores, 0 avisos (termina 07:21:56 UTC-6)
CI exact SHA:          run 48062372032, event=push, ref=refs/heads/feature/tope-doble-profundidad, head_sha=c30c503d,
                       4 jobs success (Tests, Build UI, UI Tests, Build Plugin)
Owner validation:      required; pending
Biblioteca de bloques: la de §7, sin cambios (525620 bytes, 2026-12-06 12:57:27, SHA-256 027F8A27...9AF8C63AF9DA7AAF)
```

La UI Full tiene 8 pruebas más que en §7 (3486 frente a 3478): las 7 de INV-16 y la guarda.

**READY-01..READY-09**, en orden; fetch de `origin` a las 07:25 UTC-6 (13:25Z):

| ID | Estado |
|---|---|
| READY-01 | cumplido: Freeze completo ([Proposal V4](../../initiatives/I-73-proposal-v4.md), `0fbc9234`) con [A-1](../../initiatives/I-73-A-1.md), versionada en `06972974` antes de esta evidencia; sin diferimientos |
| READY-02 | cumplido: G1 cerrado de nuevo con `GATE PASS` del Coordinator sobre `c30c503d`, con INV-01..INV-16 ([decisiones](../decisions/I-73.md) §14); A-1, decisiones y documentos versionados |
| READY-03 | cumplido: sin REQUIRED abierto (Architect `CONFORMING`; AR-38 y AR-39 `NON-MATERIAL`, aceptados; AR-34 y AR-36 cerrados en la prueba; AR-35 y AR-37 registrados), sin discrepancia A y sin decisión del Owner pendiente (A-1 autorizada, decisiones §13) |
| READY-04 | cumplido: `origin/main` = `a0e12832`, ancestro del Candidato y sin commits nuevos (`HEAD..origin/main` = 0): no hace falta rebase. Las ramas que se cruzan siguen donde estaban: I-72 `bf2df7e3`, I-69 `b8ee58fa`, Largueros `e05c21cf` |
| READY-05 | cumplido: los sabotajes y las suites completas sobre `c30c503d` en verde (arriba) y el CI propio del SHA, run `48062372032`, con los 4 jobs en `success` |
| READY-06 | cumplido: Architect `CONFORMING` y Coordinator `CONFORMING` sobre `c30c503d` contra V4 + A-1 ([decisiones](../decisions/I-73.md) §14) |
| READY-07 | cumplido: producto en `c30c503d`, árbol limpio, sin cambio ni commit de producto pendiente |
| READY-08 | cumplido: OV-1..OV-10 de la V4 §9, que A-1 no cambia, asignados a I-73 y todos para este SHA; ningún escenario retirado |
| READY-09 | cumplido: blob acordado `d51d567d` = blob de la V4 en `51e243b4` y en el padre de `0fbc9234`; `0fbc9234` solo cambia la línea `Frozen` (blob `3bcc9f85`), que sigue igual en `c30c503d`; una sola A-n, A-1, primera de la secuencia, con `Applies-to: I-73`, Freeze identificado y las tres autoridades versionadas antes de esta evidencia; unidad V2 sin fuente V1; decisiones y evidencia solo con secciones añadidas al final |

```text
FINAL_CANDIDATE_SHA:   c30c503d952f33256fd775bd096f5ef6f0e57e95
Owner validation:      pending
```

`3098b580` deja de ser el Candidato: su smoke quedó en FAIL (§8). Como en §7, `FINAL_CANDIDATE_SHA` es el SHA de **producto**, y los
commits posteriores de la rama que solo tocan documentos no son el Candidato. Esta evidencia se reutiliza para el smoke y la Owner
Validation solo mientras sigan iguales el SDK, el árbol limpio, la versión de AutoCAD y la biblioteca de bloques.

## 10. Smoke técnico sobre `c30c503d`: PASS (2026-12-08)

Clasificación T4: `MEASURED`, salvo lo marcado `INFERENCE`. Orden del Owner: [decisiones](../decisions/I-73.md) §10 y §13. Lo hizo la
sesión, desde el principio, con el ratón y con el teclado; no sustituye la Owner Validation, que sigue pendiente. La decisión que sigue
está en [decisiones](../decisions/I-73.md) §15.

```text
Candidato:          c30c503d952f33256fd775bd096f5ef6f0e57e95, DLL Debug del worktree de la rama (los builds de §9)
AutoCAD:            2025, ACADVER 25.0s; un proceso creado por COM desde un anfitrión en segundo plano que comprobó que era nuevo
                    (pid 39264, ver «Interrupción»); ningún AutoCAD del Owner abierto
Carga:              NETLOAD por la línea de órdenes, con SECURELOAD = 1; no apareció el aviso de seguridad (abajo)
Biblioteca:         la de §7 y §9, sin cambios
Evidencia local:    D:\i73-smoke\20261208-r2\ (dibujos, volcados de COM y de UI Automation, 11 capturas en capturas\). No se versiona.
```

DLL leídos de los archivos, sin cargarlos (versión de producto, tamaño, hora de escritura y SHA-256):

| DLL | Versión | Bytes | Escrito | SHA-256 |
|---|---|---|---|---|
| `RackCad.Plugin.dll` | `1.0.0+c30c503d…` | 495616 | 2026-12-08 07:21:54 | `0003DF418A22331BF4295C1C3E098142A5BAB6DA71D9AC3BC41DFD34392063F9` |
| `RackCad.UI.dll` | `1.0.0+c30c503d…` | 2948608 | 2026-12-08 06:51:33 | `EB0D65CA036DE04A6EEA968BE68BD5189146A9D9EF30E5FC06D15AAA45184B53` |
| `RackCad.Application.dll` | `1.0.0+c30c503d…` | 3488256 | 2026-12-08 06:45:11 | `D1193B150F3B29582D98EC241B4561F2A06BDB521D4F7CA3130D86F44B68BBEB` |
| `RackCad.Domain.dll` | `1.0.0+c30c503d…` | 127488 | 2026-12-08 06:42:58 | `80257782179B1A2091463136C5CD407A6F14977D0404BA74DB5CD3DFF8A14616` |

**Interrupción.** El smoke empezó a las 07:31 (UTC-6) con el proceso 32840. Tras el NETLOAD, el Owner pidió la computadora y la sesión se
detuvo sin hacer ningún OV. Al reanudar, por orden del Owner, a las 09:03, el proceso 32840 ya no existía y el registro de Aplicación de
Windows no tenía ningún evento de fallo de AutoCAD. La sesión no lo cerró; por qué terminó no se sabe. Se cerró el anfitrión viejo, se
archivó su cola y otro anfitrión creó el proceso 39264, comprobado como nuevo. Se reabrió la copia del dibujo y se cargó otra vez el DLL
del Candidato. Todo lo de abajo es de ese proceso.

**Aviso de seguridad.** Con SECURELOAD = 1 y la carpeta del DLL fuera de TRUSTEDPATHS, el NETLOAD no mostró el aviso de carga. El DLL
quedó cargado: los módulos del proceso lo listan y las órdenes de RackCad responden. No se pulsó nada en ningún aviso ni se cambió ningún
ajuste. La causa no se investigó.

**Cómo se operó.**

- La ventana RackCad estaba en un monitor secundario y se manejó con el ratón y el teclado de la pantalla. Antes de cada tanda de clics se
  comprobó que el punto pertenecía al proceso del smoke.
- El monitor principal, con la ventana de AutoCAD y los diálogos del editor clásico, lo cubría la ventana de la aplicación de la sesión,
  que no sale en las capturas. Los primeros clics sobre el diálogo clásico, y un texto tecleado, cayeron en esa ventana y no llegaron a
  AutoCAD. Desde entonces los diálogos del editor clásico se operaron por UI Automation (pulsar botones y elegir en una lista), y las
  órdenes `RACKEDITAR`, `RACKDUPLICAR`, abrir y guardar se mandaron por COM.
- Todo lo que la V4 y A-1 piden con el ratón, que es elegir en «Dónde va el tope» y en «Contra qué fondo», se hizo con el ratón en la
  ventana RackCad.
- Las posiciones se midieron por COM en las definiciones de bloque de cada vista (X del punto de inserción de cada tope; «en espejo» =
  escala X −1).

**Dibujo de antes (OV-6, OV-7).** Copia `ov67-legacy-r2.dwg` del dibujo de la fase A de §8, hecho con el build base `a0e12832`: A1 con
«Fondo 2» + «Ambos» y A2 con «Fondo 2» + «Derecha», los dos de 2 fondos.

**Dibujo nuevo** (`ov-nuevos-r2.dwg`, creado para el smoke). Racks nuevos en la ventana, con la variante de tope `Poste tope de 3 x 1 5/8`,
fondos de 42" y 3 niveles con larguero por frente.

| OV | Resultado | Medido |
|---|---|---|
| OV-6 | PASS | El panel mostró A1 como «Entre fondo 1 y fondo 2 y cara derecha». Renombrado a «A1 Fondo2 Ambos R» para poder actualizar, como en §8, «Actualizar» dibujó lo mismo que antes: lateral X = 54.875 (3) y 95.125 (3); planta 54.875 (2, en espejo) y 95.125 (2); las mismas piezas por definición. |
| A1, «gR» → hueco, ratón | PASS | De «Entre fondo 1 y fondo 2 y cara derecha» a «Entre fondo 1 y fondo 2», que trae «Contra qué fondo» = «Los dos» (V4 §3.5, por «Ambos»); después hueco → «Cara izquierda» → «Cara derecha» → hueco. Sin aborto. Borrador descartado. |
| OV-7, rack de antes | PASS | A2 se mostró como «Cara derecha». Con 3 fondos siguió en la cara derecha: lateral X = 149.125 (3), planta 149.125 (2). |
| OV-1 | PASS | «B1 Cara izquierda», 2 fondos: por omisión «Entre fondo 1 y fondo 2» + «Uno compartido». Lista abierta con el ratón y un clic en «Cara izquierda», el caso exacto del aborto de §8: cambió al primer clic, sin aborto. Insertado: lateral X = 0.875 (3), planta 0.875 (2, en espejo). BOM del rack: Tope × 6. |
| Teclado | PASS | «B2 Teclado derecha», 2 fondos: con la lista cerrada, flechas; con la lista abierta, Alt+Abajo, flechas e Intro. El valor siguió a cada tecla y el foco se quedó en la lista. Quedó en «Cara derecha». |
| OV-2 | PASS | B2 insertado: lateral X = 95.125 (3), planta 95.125 (2). |
| OV-7, rack nuevo | PASS | En B2, con Topes en el inspector, «Fondos» 2 → 1 → 3: siguió en «Cara derecha». Actualizado: lateral X = 149.125 (3), planta 149.125 (2). |
| OV-3 | PASS | «B3 Tres fondos»: por omisión «Entre fondo 2 y fondo 3» + «Uno compartido». Con el ratón: «Cara izquierda», «Cara derecha», «Entre fondo 2 y fondo 3» y «Contra qué fondo» = «Los dos». Insertado: lateral X = 95.125 (3) y 108.875 (3, en espejo); planta 95.125 (2) y 108.875 (2, en espejo). |
| OV-4 | PASS | «B4 Cuatro fondos»: por omisión «Entre fondo 2 y fondo 3» + «Uno compartido»; la lista tiene 5 opciones, las dos caras y los tres huecos. Con el ratón, a «Entre fondo 3 y fondo 4», sin aborto. No se insertó: el borrador se descartó. |
| OV-5 | PASS | «B5 Un fondo»: por omisión «Las dos caras», sin «Contra qué fondo». Con el ratón: «Cara izquierda», «Cara derecha» y «Las dos caras». Insertado con las dos: lateral X = 0.875 (3) y 41.125 (3); planta 0.875 (2, en espejo) y 41.125 (2). |
| OV-9 | PASS | En B1, «Dibujar también en la frontal» y la vista frontal del fondo 2: las frontales F1 y F2 dibujan 6 topes cada una (X = 1.5 y 101, 3 de cada); lateral y planta siguen en 0.875. |
| OV-8 | PASS | Guardar, cerrar y reabrir: B1 sigue en «Cara izquierda» con la frontal. «Insertar vista» lateral 2: X = 0.875 (3). `RACKDUPLICAR` de las 5 vistas de B1: la copia «B1 Cara izquierda - copia» se lee como «Cara izquierda» y dibuja lo mismo: laterales 0.875 (3 + 3), planta 0.875 (2, en espejo), frontales 6 + 6. |
| OV-10 | PASS | `RACKEDITAR` sobre la copia, «Aceptar» en su diálogo de seguridad y «Actualizar» del clásico: laterales X = 41.125 (3 + 3), planta 41.125 (2), frontales 6 + 6. El panel, tras «Volver a leer el dibujo»: «Entre fondo 1 y fondo 2» con «Contra qué fondo» = «Fondo 1 (el de la izquierda)»; la tarjeta dice «entre fondo 1 y fondo 2, contra el fondo 1 · en la frontal: sí». Es la limitación aceptada. |
| B2, «Ninguno» → hueco, ratón | PASS | `RACKEDITAR` sobre B2 (3 fondos) y, en la rejilla de topes del clásico, «Lado: Ninguno»: el dibujo quedó sin topes. El panel lo leyó como «Ninguno (no se dibuja)», 0 topes. Con el ratón, a «Entre fondo 1 y fondo 2», que trae «Contra qué fondo» = «Los dos» (12 topes en el resumen), y la opción «Ninguno» sale de la lista; después a «Cara derecha». Sin aborto. Actualizado: lateral X = 149.125 (3), planta 149.125 (2), como antes del caso. |

Con 42" de fondo y 12" entre fondos, las X medidas caen en el poste que nombra cada opción: 0.875 y 41.125 con 1 fondo, 95.125 en la
cara derecha con 2 fondos, 149.125 con 3, y 95.125 y 108.875 en el hueco entre los fondos 2 y 3.

En ningún paso AutoCAD abortó ni mostró un error. Al terminar, el proceso 39264 respondía y los dos dibujos quedaron guardados.

Una observación sin relación con I-73: tras «Actualizar», las definiciones internas de las piezas llevan en su nombre el de la vista
(«A1 Fondo2 Ambos R - lateral 1_Tope_9» en vez de «A1 Fondo2 Ambos_Tope_9»), con el mismo contenido. Ese nombre lo pone el Plugin, que
I-73 no toca (`INFERENCE`).

Estado: el smoke técnico de `c30c503d` queda en **PASS**: OV-1..OV-10 y los dos casos de INV-16 que solo salen al leer un rack. La Owner
Validation sigue pendiente.

## 11. Owner Validation aprobada sobre `48ed5f01`; G1 de A-2, CI y READY después de la OV (2026-12-08)

Clasificación T4: `MEASURED`, salvo lo marcado `INFERENCE`. Orden del Owner y su lectura: [decisiones](../decisions/I-73.md) §16
(sin smoke de la sesión; G1, READY y el Candidato después de la OV; A-2 §4 y §11). Lo que se decide con esta evidencia está en
[decisiones](../decisions/I-73.md) §17.

**Owner Validation.** A la pregunta «¿Apruebas la Owner Validation sobre el DLL de 48ed5f01?», el Owner contestó en el chat «OV aprobada».
Después de esa respuesta la sesión volvió a leer el DLL de la ruta entregada, sin cargarlo (AR-51):

```text
DLL:                src/RackCad.Plugin/bin/Debug/net8.0-windows/RackCad.Plugin.dll del worktree de la rama
Versión:            1.0.0+48ed5f01823d038f78472581e03c00ff96b8e181
Bytes / escrito:    495616 / 2026-12-08 10:33:19 (UTC-6)
SHA-256:            B15E331634885F1018EDCC7C572A00ADC5E998DBBE82598A5967A4AD2423081A (el mismo de decisiones §16)
Compilado:          desde 48ed5f01, sin cambios en archivos con seguimiento; un solo archivo sin seguimiento, el borrador de A-2 en
                    docs/initiatives/, que no es de ningún proyecto
AutoCAD:            AutoCAD 2025, acad.exe R25.0.171.0.0, el único instalado (AR-55); al volver a leer el DLL no había ningún acad.exe
                    abierto; la sesión no abrió ni tocó ningún AutoCAD en esta ronda
Biblioteca:         D:\Base_de_datos_AutoCAD_V.0.dwg cambió respecto de §7 y §9: 585663 bytes, escrita 2026-12-08 10:36:32,
                    SHA-256 36B36CD9F5FACAE27A6C0BCBB10926865D37D72201E9B0AE13513AB814E15B6E. El cambio es de fuera de la sesión
```

`INFERENCE`: el DLL que cargó el Owner es ese. La sesión no ve qué cargó; es el único DLL de la ruta entregada y no cambió entre la entrega
y la respuesta. La biblioteca se escribió después de entregar el DLL, así que la OV pudo hacerse con la biblioteca nueva; se registra sin
investigar, porque no hay smoke de la sesión que dependa de ella.

**RED por sabotaje**, por el método de §6, sobre `48ed5f01` desacoplado (AR-52), con el árbol limpio antes y después de cada uno. El
resumen terminó en `DONE`, sin ningún `ABORT`:

| ID | Sabotaje | Obligación | Filtro (total) | Fallan |
|---|---|---|---|---|
| S14 | «Uno compartido» vuelve a la lista y `WriteAgainst` vuelve a aceptar `shared` | INV-17 | `SelectiveTopeFaceRuleTests` (18) | 3: `Against_offers_three_options_without_uno_compartido`, `An_option_that_does_not_belong_is_refused_without_writing`, `What_the_panel_writes_is_drawn_and_reads_back_the_same` |
| S15 | un tope compartido se lee «Los dos» | INV-17, INV-08 | `SelectiveTopeFaceRuleTests` (18) | 5: `A_shared_tope_in_a_gap_reads_as_the_left_one_and_stays_shared`, `What_the_panel_reads_is_what_is_drawn`, `What_the_panel_writes_is_drawn_and_reads_back_the_same`, `The_central_gap_on_the_default_tope_leaves_the_default_tope`, `The_line_per_cell_says_the_positions_of_the_choice` |
| S16 | elegir «Fondo k (el de la izquierda)» quita «compartido» | INV-17, INV-09 | `SelectiveTopeFaceRuleTests` (18) | 3: `A_shared_tope_in_a_gap_reads_as_the_left_one_and_stays_shared`, `The_central_gap_on_the_default_tope_leaves_the_default_tope`, `What_the_panel_writes_is_drawn_and_reads_back_the_same` |
| S1 | «Las dos caras» activa con 2 o más fondos | INV-01, INV-02 | `SelectiveTopeFaceRuleTests` (18) | 9, como en §6 |
| S4 | `k−1` literal en un hueco | INV-09 | `SelectiveTopeFaceRuleTests` (18) | 4: los 3 de §6 y `A_shared_tope_in_a_gap_reads_as_the_left_one_and_stays_shared` |
| S5 | «Número de fondos» no conserva la cara | INV-15 | `SelectiveTopeFondoCountTests` (13) | 5: n0 = 1…5, como en §6 |
| S9 | el resumen dice «en la cara posterior» | INV-13 | `SelectiveTopeFaceRuleTests` (18) | 1, como en §6 |
| S10 | «Contra qué fondo» también en una cara | INV-12 | `RackCadSafetyPanelTests` (29) | 4: n = 1…4, como en §6 |
| S11 | «Cara derecha» guarda solo la cara | INV-11 | `ClassicSafetyAcceptTests` (38) | 2: los dos casos «R» del Aceptar del clásico, como en §6 |

`SelectiveTopeFaceRuleTests` tiene 18 pruebas: las 16 de §6 y las dos de INV-17. La misma tanda, corrida antes sobre `d44b2207` (A-2 versionada encima
de `48ed5f01`, solo documentos), dio exactamente las mismas pruebas en rojo; queda como observación, no como evidencia del Candidato (AR-52).

**GREEN y suites**, en el worktree de la rama puesto en `48ed5f01` (desacoplado) con el árbol limpio, una sola corrida de `dotnet` a la
vez y sin escrituras durante ellas; al terminar, el worktree volvió a la rama:

```text
Candidate SHA:         48ed5f01823d038f78472581e03c00ff96b8e181 (desacoplado en el worktree de la rama)
Arbol limpio:          SI (status-lines 0 al desacoplar, despues de Core Full y despues de los builds)
SDK resuelto:          8.0.423 (%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe)
Core Full local:       PASS  19749 superadas, 0 fallos, 403 omitidas, 20152 total (empieza 10:57:39 UTC-6, 12 m 53 s de pruebas)
UI Full local:         PASS  3438 superadas, 0 fallos, 48 omitidas, 3486 total (empieza 11:12:29 UTC-6, 29 m 2 s de pruebas)
Debug UI build:        PASS  0 errores, 0 avisos
Debug Plugin build:    PASS  0 errores, 0 avisos (termina 11:43:52 UTC-6)
DLL del Plugin:        reescrito a las 11:43:51 con el mismo SHA-256 B15E3316...2423081A del DLL de la OV: byte a byte el mismo
```

**CI del SHA exacto**, run `48107461344`, event=push, ref=refs/heads/feature/tope-doble-profundidad, head_sha=`48ed5f01`:

- **Intento 1:** UI Tests en rojo por una sola prueba, `SelectiveTopeWhereMouseTests.Choosing_where_the_tope_goes_with_the_keyboard_keeps_the_list_and_the_draft_takes_it`,
  línea 200: `Assert.True(where.IsKeyboardFocusWithin)` entre Arriba e Intro con la lista abierta (AR-36), en 16 s. 3437 superadas, 1 fallo, 48
  omitidas. Los otros 3 jobs en `success`.
- **Antes de relanzar,** la sesión corrió esa clase en local sobre el mismo producto: 7 de 7, tres veces seguidas.
- **El CI de `d44b2207`** (run `48108886131`, solo documentos sobre `48ed5f01`): los 4 jobs en `success`, UI Tests incluido.
- **Intento 2** (relanzado solo el job que falló): `completed` / `success`, los 4 jobs en `success` sobre `48ed5f01`.
- **Diagnóstico del intento 1:** artefacto `rackcad-ui-test-diagnostics` 16190470887 (`ui.trx`): la prueba en `Failed`, 16.275 s, máquina
  `runnervmadfh8`; el log del job 147622993727 da la aserción de la línea 200 y los conteos de arriba. Un rojo y un verde sobre el mismo SHA son
  una señal de no determinismo (AGENTS.md): se registra así, no como equivalencia, y pasa a `docs/ideas-futuras.md` (AR-53, AR-54).
- A-2 no toca esa prueba ni el camino del foco: cambia las opciones de «Contra qué fondo», no la lista «Dónde va el tope».

**READY-01..READY-09**, en orden; fetch de `origin` a las 11:51 UTC-6 (17:51Z):

| ID | Estado |
|---|---|
| READY-01 | cumplido: Freeze completo ([Proposal V4](../../initiatives/I-73-proposal-v4.md), `0fbc9234`) con [A-1](../../initiatives/I-73-A-1.md) y [A-2](../../initiatives/I-73-A-2.md), versionada en `d44b2207` antes de esta evidencia; sin diferimientos |
| READY-02 | cumplido: G1 cerrado de nuevo con `GATE PASS` del Coordinator sobre `48ed5f01`, con INV-01..INV-17 ([decisiones](../decisions/I-73.md) §17) |
| READY-03 | cumplido: sin REQUIRED abierto (A-2 `AGREED`; AR-40..AR-48 cerrados; AR-49 a `docs/ideas-futuras.md`; AR-52 y AR-53 cerrados; AR-54 y AR-55 registrados), sin discrepancia A y sin decisión del Owner pendiente |
| READY-04 | cumplido: `origin/main` = `a0e12832`, ancestro del Candidato y sin commits nuevos (`HEAD..origin/main` = 0): no hace falta rebase. Las ramas que se cruzan siguen donde estaban: I-72 `bf2df7e3`, I-69 `b8ee58fa`, Largueros `e05c21cf` |
| READY-05 | cumplido: los sabotajes y las suites completas sobre `48ed5f01` en verde (arriba) y el CI propio del SHA, run `48107461344`, con el intento 2 aceptado por el Coordinator ([decisiones](../decisions/I-73.md) §17) |
| READY-06 | cumplido: Architect `CONFORMING` y Coordinator `CONFORMING` sobre `48ed5f01` contra V4 + A-1 + A-2 ([decisiones](../decisions/I-73.md) §17) |
| READY-07 | cumplido: producto en `48ed5f01`, árbol limpio, sin cambio ni commit de producto pendiente |
| READY-08 | cumplido: OV-1..OV-10 de la V4 §9, con OV-3 según A-2, asignados a I-73 y validados por el Owner sobre este SHA; ningún escenario retirado |
| READY-09 | cumplido: la V4 sigue en el blob `3bcc9f85`; A-1 (`7ccd6327`) y A-2 (`73c25b2a`), en secuencia, con `Applies-to: I-73`, Freeze identificado y sus autoridades versionadas antes de esta evidencia; decisiones y evidencia solo con secciones añadidas al final |

```text
FINAL_CANDIDATE_SHA:   48ed5f01823d038f78472581e03c00ff96b8e181
Owner validation:      APPROVED sobre este SHA («OV aprobada», 2026-12-08), sin smoke de la sesión en esta ronda (orden del Owner)
```

`c30c503d` dejó de ser el Candidato con A-2 (decisiones §16). Como en §7 y §9, `FINAL_CANDIDATE_SHA` es el SHA de **producto**; los
commits posteriores de la rama que solo tocan documentos no son el Candidato y no anulan la OV (A-2 §4).
