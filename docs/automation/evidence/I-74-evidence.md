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

## 6. G1: implementación, RED, GREEN y cierre sobre `ab566e8d` (2026-12-09)

Clasificación T4: `MEASURED`.
- SDK 8.0.423 de `%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe`; identidades medidas con `git rev-parse`.
- Las salidas completas están en el scratchpad de la sesión y no se versionan.
- Las corridas de cada WP las hizo su agente en su worktree desacoplado, con el árbol limpio salvo donde se indica.

**Integración.** Cada WP se integró en la rama con `git merge --no-ff <SHA medido>`, de modo que los SHA de RED y GREEN de abajo son los
que se midieron.

| WP | Filas del mapa | RED (SHA: selección / fallan) | GREEN (SHA: resultado) | Merge |
|---|---|---|---|---|
| 0 | P-02; esqueleto de contratos S y entrada de catálogo E | `3401b3b0` (R', después del mapa): Core 6/6 y UI 3/3 | `902f0d8a` (E): Core 6/6 pasan; UI 2/3, con el RED natural que corrige WP-D2 | `4abfb2c9`, `3401b3b0`, `902f0d8a` en la rama |
| C | sesión (P-42) | `6ee78175` en S: 46 / 15 | `949fde63`: 46/46; Core Full 21016, 0 fallos | `a4da7b16` |
| B | propagación (P-06 lote, P-23, P-23j, P-31) | `065ea4fe` en E: 138 / 32; filas C en S: 5 / 4 | `af257925`: 138/138; Core Full 21042, 0 fallos; build Debug del Plugin 0 errores | `4adbd087` |
| R | resolvedor y sitios 1-4 (P-03..P-05, P-06 preflight, P-07..P-10, P-13, P-18..P-20, P-24 s1-4, P-41) | `a1750c56` en S: 32 / 26; en E: 32 / 7 | `6d3cb83a`: 31/31 más 1 omitida (P-20 GUARDAR, habilitada en `7f376fc1` tras WP-A); Core Full 21033, 0 fallos | `32810316` |
| A | carrier y reconciliador (P-03..P-05 rec., P-24 s6, P-25/26 Core, P-27, P-28 rec., P-35, P-36, P-39, P-40, P-45) | `13977e9a` en E: 95 / 16; filas C en S: 95 / 29 | `fc985e57`: 96/96; Core Full 21052, 0 fallos | `47d24062` |
| D1 | puerta (P-16, P-17, P-22, P-24 puerta, P-28 puerta, P-29, P-30/32/34a-e/34l/37/46/47b Core) | `ceb1bb60` en S y en E: 113 / 42 | `2637c52c`: 110/113 (las 3 restantes dependían de R y A, y pasan integradas) | `f54ffe45` |
| D2 | borrador (P-01 Core, P-12, P-14/15 Core, P-24 s5, P-43) | `93c58e67` en E con superficie: 24 / 13; filas C en S: 12 / 11; `0539fc7c`: 1 / 1 | `af46281f` y `92c32247`: 25/25; Core Full 21016, 0 fallos | `5efe6f41` |
| K | clásico, solo pruebas UI (P-19 UI, P-25, P-26, P-37 UI, P-38, P-44, P-47, P-47b UI) | `8bb62d3c`: con el reconciliador y el carrier de E, 11 / 7; con el stub de `SelectiveReconciledSystem` de S, 11 / 2 | `b7c46176` (vacío, sin producto): 11/11 | `fa975f47` |
| F | Plugin (P-31, P-34f, P-34g, P-37 Core, P-46 Core) | `b4b2bd78` en T `5efe6f41`: 10 / 8 (las 2 K pasan) | `8452e1ee`: 10/10; Core Full 21210, 0 fallos; build Debug del Plugin 0 errores | `a054ec19` |
| E | ventana (P-01, P-10 UI, P-11, P-14, P-15, P-24 s7, P-30, P-32, P-33, P-34h..n, P-44) | `b2ca3eae` en T: 228 / 54 (las K pasan) | `8fab61e2`: 228/228; Core Full 21200 y UI Full 3615, 0 fallos | `d885a880` |
| X | matriz P-24 (Core) | por sabotaje, abajo | `7ca3f9a6`: 65/65 una vez integrado E | `2d256193` |
| DOC | guía, ideas futuras, FOUNDATIONS | — | `7a64fb9d` | `2cf4a7db` |

- La primera corrida Core Full de la rama integrada (`f54ffe45`) dio 1 fallo de 21185: el fixture de una K de WP-R entregaba un diseño
  con 3 cuando el efectivo vinculado era 4.5, y la regla de §7.2 de WP-A lo rechazaba con razón. Se corrigió en `02d6a81b` (solo la
  prueba); 5 clases focales, 77/77.
- **P-20 GUARDAR.** WP-R la dejó omitida hasta que WP-A implementara `WithDesign`. Su RED se midió aparte sobre `ab566e8d`, con
  `SelectivePalletDesignDocument.cs` de E (`902f0d8a`): 1 / 1, falla por aserción (`Expected: 3`, `Actual: 4.5`). Después se restauró y
  el árbol quedó limpio.

**RED por sabotaje de WP-X.**
- Hecho sobre T con el archivo de prueba sin commitear; su blob, `024f5497`, es el mismo que quedó en el commit.
- Cada sabotaje fue un reemplazo exacto en un solo archivo y se revirtió con `git checkout`. El árbol estaba limpio antes y después de
  cada uno, salvo el archivo de prueba.

| ID | Sabotaje | Archivo | Filtro (total) | Fallan |
|---|---|---|---|---|
| S0a | la regla ignora la entrada | `SelectiveFormedOnlyBinding.cs` | `LA_REGLA_` (9) | 1 (M7) |
| S0b | presencia convertida en «interpretable» | `SelectiveFormedOnlyBinding.cs` | `LA_REGLA_` (9) | 1 (M9) |
| S1 | sin la invocación de la regla | `SelectiveEffectiveDesignResolver.cs` | sitio 1 + precedencia (10) | 3 |
| S2 | ídem | `RackOutputVerdict.cs` | sitio 2 + precedencia (10) | 3 |
| S3 | ídem | `SelectiveLinkedPropertyKernel.cs` | sitio 3 + precedencia (10) | 3 |
| S4 | ídem | `RestampResult.cs` | sitio 4 + precedencia (10) | 3 |
| S5 | ídem, en `ChangeHeaderType` | `SelectiveDraftEditor.cs` | sitio 5 + precedencia (10) | 2 |
| S6 | ídem | `LinkedPropertyReconciler.cs` | sitio 6 + precedencia (10) | 3 |
| S7 | el predicado copiado en lugar de la regla | `RestampResult.cs` | guarda de fuente (1) | 1 |

La guarda de fuente fallaba en T solo porque faltaba el sitio 7, que cablea WP-E.

**Revalidación de CD-I74-10** antes de que WP-E escribiera `RackCadWindowViewModel.cs`, con fetch a las 05:56:17Z:
- `origin/architecture/workspace-persistente-rackcad-t6-lg` seguía en `e05c21cfa4b46903db2ccd4ec4cc6c7f1fab7ba9`;
- `origin/main` seguía en `fb862336`.

El diff de I-74 en ese archivo son solo los tres tramos del Selectivo: apertura, escritura y confirmación.

**Commit de cierre del gate.**
- `ab566e8df1645424f3368afef194f63212da2e2d`. Solo documentos sobre la integración `2d256193`:
  - la entrada de FOUNDATIONS con el séptimo sitio;
  - el aviso de V5 §6.3 en la guía.
- Diff `fb862336..ab566e8d`:
  - `src`: 34 archivos (+2471 / −214), todos en la allowlist de V5 §13;
  - `tests`: 52 archivos (+8387 / −75): las clases de §12, los pines de §13 y siete archivos de dobles adaptados por D-04 (decisiones
    §15), que se listan en §16 de las decisiones.

**Suites sobre `ab566e8d`**, en el worktree de la rama, después del commit. `git status --porcelain` estaba vacío al empezar y al
terminar.

```text
Gate SHA:            ab566e8df1645424f3368afef194f63212da2e2d
Arbol limpio:        SI (0 lineas antes de los builds y despues de UI Full)
SDK resuelto:        8.0.423
Debug UI build:      PASS  0 errores, 0 avisos (07:42:51Z-07:43:18Z)
Debug Plugin build:  PASS  0 errores, 0 avisos (07:43:18Z-07:43:24Z)
Core Full local:     PASS  20872 superadas, 0 fallos, 403 omitidas, 21275 total (07:43:24Z-07:49:27Z, 5 m 34 s de pruebas)
UI Full local:       PASS  3578 superadas, 0 fallos, 48 omitidas, 3626 total (07:49:27Z-07:59:33Z, 9 m 53 s de pruebas)
CI exact SHA:        run 48254294889, event=push, ref=refs/heads/architecture/ampliacion-sistema-parametrico,
                     head_sha=ab566e8d, conclusion success; 4 jobs success (Tests (Domain + Application),
                     UI Tests (WPF controls, net8.0-windows), Build UI (WPF, valida API de Application),
                     Build Plugin without AutoCAD)
```

Los avisos de los builds se midieron en una segunda compilación incremental sobre el mismo HEAD y con el árbol limpio, porque el
filtro de la primera solo recogía los errores.

**Orden.** El push de `ab566e8d` se hizo justo después del commit, mientras corrían las suites locales, y no después de ellas como
fija V5 §15. La identidad de la evidencia no cambia:
- las suites locales se corrieron después del commit, sobre el mismo SHA y con el árbol limpio;
- la CI es la corrida `push` de ese SHA exacto.

Se registra como desviación G1-D-07 (decisiones §16).
