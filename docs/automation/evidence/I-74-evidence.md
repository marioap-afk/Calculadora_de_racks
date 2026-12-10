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

## 7. Conformidad 1, corrección de AR-I74-13 y AR-I74-14 y nuevo cierre de G1 sobre `f8ef8d45` (2026-12-09)

Clasificación T4: `MEASURED`.

**Conformidad 1 del Architect** sobre `ab566e8d`: NON-CONFORMING, con AR-I74-13, AR-I74-14 y AR-I74-15 REQUIRED.
- Texto literal: [I-74-architect-conf1.md](I-74-architect-conf1.md).
- Disposición: [decisiones](../decisions/I-74.md) §17.
- La ronda de `ab566e8d` (§6) se conserva y ya no es el SHA del gate.

### 7.1 RED→GREEN

Corridas en el worktree de la rama.

| Corrida | Árbol | Selección | Resultado |
|---|---|---|---|
| RED de AR-I74-13 y AR-I74-14 | `ab566e8d` + las 3 pruebas nuevas (después `90398fab`, solo pruebas) | 3 | 3 fallan por aserción: `IsWaitingForAutoCad` false, `IsNewRack` false y `vm.IsDirty` true |
| GREEN focal | `86d6cf94` | 8 clases UI, con las 3 nuevas | 183/183 |
| Refuerzo de AR-I74-14 (criterio literal del Architect), GREEN | `f8ef8d45` | 2 | 2/2 |
| Refuerzo, RED | `f8ef8d45` sin la guarda de `OnDesignWritten` | 2 | 2 fallan: espera e inserción |
| Refuerzo, mutación | `f8ef8d45` sin la guarda y sin las aserciones de espera y escritura | 2 | 2 fallan en propiedades: `Expected ""`, `Actual "Zona=Otro"` |

Árbol restaurado después de la mutación: `git status` limpio salvo el refuerzo, que se commitea en `f8ef8d45`.

### 7.2 Primer intento de cierre sobre `86d6cf94`: CI FAIL

Se siguió el orden de AR-I74-15:
1. Commit con el árbol limpio.
2. Builds: 0 errores y 0 avisos.
3. Core Full: 20872 superadas y 0 fallos (403 omitidas).
4. UI Full: 3581 superadas y 0 fallos (48 omitidas), de 08:15:29Z a 08:31:25Z.
5. Push del SHA solo, a las 08:31:49Z.
6. CI `48261717463`: **FAIL**. Tests (Domain + Application), Build UI y Build Plugin pasan. UI Tests falla en 1 prueba de 3629:
   - `SelectivePostPeralteLinkWindowTests.AReferenceChosenWithTheMouseThatLeavesAMedioFrenteWithNoRoomIsRefusedWithoutException`;
   - `Assert.Single() Failure: The collection contained 5 items`;
   - duración 30 s.

No se relanzó para obtener verde.

**Diagnóstico (G1-D-10).** Duraciones en los TRX del artifact `rackcad-ui-test-diagnostics`:

| Run (SHA) | `AReferenceChosenWithTheMouse…` | `AClickOnAReference…` | `EnterAndTab…` |
|---|---|---|---|
| `48254294889` (`ab566e8d`) | 3.5 s PASS | 63.4 s PASS | 48.2 s PASS |
| `48257513934` (`5edb58c5`) | 0.3 s PASS | 0.6 s PASS | 0.5 s PASS |
| `48261717463` (`86d6cf94`) | 30.1 s **FAIL** | 7.5 s PASS | 1.9 s PASS |
| `48273577847` (`5eaabde7`, con la colección) | 0.27 s PASS | 0.30 s PASS | 0.33 s PASS |

La sonda se ejecutó sobre `86d6cf94`, en un worktree desechable ya borrado.
- **Método:** se activa otra ventana N veces dentro de la prueba y se cuentan los `Refused` del control.

| Activaciones | Rechazos |
|---|---|
| 0 | 1: el del gesto |
| 1, antes del clic | 2 |
| 1, después del clic | 2 |
| 4, después del clic | 5 |

- **Rechazos añadidos:** son siempre «Confirma el cambio de fuente con Enter o cancelalo con Escape.», el rechazo de pérdida de foco del contrato del control (I-48).
- **Mecanismo:**
  - Todos los cuerpos de la suite UI comparten un hilo STA (`StaTestRunner`).
  - El `Pump` de la prueba ejecuta dentro cuerpos de otras clases de las colecciones paralelas, que abren y activan ventanas.
- **Conclusión:** es un defecto de aislamiento de la prueba, no del producto.

**Remedio**, en `5eaabde7`, solo pruebas:
- `RealFocusWindowCollection`, con `DisableParallelization`, para `SelectivePostPeralteLinkWindowTests` (P-11 y P-14) y `HeaderTypeRoundTripUiTests` (P-15). Es el idioma de `RackModalHostWindowCollection`.
- Focal: 16/16.

### 7.3 `5eaabde7`: punto intermedio

Se hizo con el mismo orden: commit limpio → builds → Core Full y UI Full → push del SHA solo → CI.

```text
SHA:                 5eaabde7bdb699351f6e316c4f88edecbe871a2f
Arbol limpio:        SI (09:25:30Z y 09:42:25Z / 09:42:39Z)
Debug UI / Plugin:   PASS / PASS  0 errores, 0 avisos
Core Full local:     PASS  20872 superadas, 0 fallos, 403 omitidas (09:25:49Z-09:31:44Z)
UI Full local:       PASS  3581 superadas, 0 fallos, 48 omitidas (09:31:44Z-09:42:25Z)
Push:                09:42:45Z, solo ese SHA
CI exact SHA:        GREEN  run 48273577847, 4/4 jobs success, UI 3581/0 (3629)
```

No es el SHA del gate: el refuerzo de AR-I74-14 (§7.1) llegó después.

### 7.4 Cierre de G1 sobre `f8ef8d45`

Orden de V5 §15 / AR-I74-15: commit limpio → builds → Core Full y UI Full → push solo del SHA → CI leída → revisión del Coordinator.

```text
Gate SHA:            f8ef8d458f9aa3de418b04876a3da5efe6e4622f
Arbol limpio:        SI (0 lineas al empezar, 09:47:17Z, y al terminar, 10:03:34Z; y antes del push, 10:03:55Z)
SDK resuelto:        8.0.423
Debug UI build:      PASS  0 errores, 0 avisos (avisos re-medidos 10:03:49Z-10:03:55Z, incremental sobre el mismo HEAD)
Debug Plugin build:  PASS  0 errores, 0 avisos
Core Full local:     PASS  20872 superadas, 0 fallos, 403 omitidas, 21275 total (09:47:32Z-09:52:41Z, 4 m 45 s de pruebas)
UI Full local:       PASS  3581 superadas, 0 fallos, 48 omitidas, 3629 total (09:52:41Z-10:03:34Z, 10 m 42 s de pruebas)
Push:                10:03:55Z, despues de todo lo anterior; solo ese SHA (remoto = f8ef8d45 a las 10:03:59Z)
CI exact SHA:        GREEN  run 48277239231, event=push, ref=refs/heads/architecture/ampliacion-sistema-parametrico, head_sha=f8ef8d45, 4/4 jobs success (Tests, UI Tests, Build UI, Build Plugin); UI 3581/0 de 3629 (TRX); leida a las 10:11:42Z
```

## 8. READY sobre `f8ef8d45` y preparación de la Owner Validation (2026-12-09)

Clasificación T4: `MEASURED`. Candidato propuesto: `f8ef8d458f9aa3de418b04876a3da5efe6e4622f`, la punta de producto publicada sola.
`FINAL_CANDIDATE_SHA` se declara en §9, cuando estén acreditados READY-01..09.

**READY-01..05** (Lifecycle §8; la comprobación es de la sesión, Coordinator SAME-SESSION ROLE):

| ID | Estado | Prueba |
|---|---|---|
| READY-01 | OK | Alcance de V5 completo (§§6-7). Sin diferimientos nuevos. Sin A-n: el Freeze no cambió (decisiones §17) |
| READY-02 | OK | G1 cerrado sobre `f8ef8d45` (§7.4, decisiones §17). Decisiones, guía de variables y FOUNDATIONS, versionados |
| READY-03 | OK | AR-I74-13, AR-I74-14 y AR-I74-15 corregidos (§7). Sin discrepancia A ni decisión material u Owner pendiente; G1-D-11 queda sujeta a la conformidad del Architect (READY-06) |
| READY-04 | OK | Fetch a las 09:56:47Z: `origin/main` = `fb862336`, ancestro de `f8ef8d45`. `merge-tree` limpio y sin rebase. Largueros sigue en `e05c21cf` |
| READY-05 | OK | Focales de §7.1 en verde; Core Full, UI Full, builds y CI del SHA exacto en §7.4 |

**Identidad del DLL de la Owner Validation** (READY-08).
- Construido en el worktree desacoplado `D:\i74-ov`, en `f8ef8d45`, con el árbol limpio antes y después.
- Builds: 0 errores y 0 avisos.

```text
DLL para NETLOAD:      D:\i74-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
InformationalVersion:  1.0.0+f8ef8d458f9aa3de418b04876a3da5efe6e4622f   (RackCad.Application, Domain y UI: la misma)
Tamaño:                501760 bytes (escrito 2026-12-09 03:56:30 -06:00)
SHA-256:               89C0D2383CA360B2FD38A8FEB98DD73DABAF798D35E690B0F08AFF141F329C6A
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json)  525149 bytes  SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1
AutoCAD abierto:       ninguno al medir
```

**Guía OV-01..OV-07** (V5 §15).
- Todas las pruebas se ejecutan sobre `FINAL_CANDIDATE_SHA`, además del checklist de §§5-7 de la [guía manual](../../guias/validacion-manual-autocad.md).
- La ejecución y el veredicto son del Owner.

Preparación, una sola vez:
1. Cierra cualquier AutoCAD abierto. Abre AutoCAD 2025 con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. Ejecuta `NETLOAD` y elige el DLL del bloque anterior.
3. `RACKCAD` abre la ventana. `RACKVARIABLES` (alias `RVA`) abre su sección «Variables».

Cómo se escribe el peralte:
- El campo «Peralte del poste» está en «Lo esencial» del editor Selectivo que abre «Editar aquí».
- Una referencia se escribe como `=Nombre` y una fórmula como `=Nombre*1.1`.
- Se confirma con **Enter**.

| OV | Pasos | Resultado esperado |
|---|---|---|
| OV-01 | (1) Inserta dos Selectivos formados. (2) En «Variables», crea `Peralte General` = `3`. (3) Abre cada rack con «Editar aquí», escribe `=Peralte General` en «Peralte del poste», pulsa Enter y luego «Actualizar». (4) En el primer rack, pon a un poste su propio peralte de `4.5` y pulsa «Actualizar». (5) En «Variables», cambia `Peralte General` a `3.5` y aplica. (6) `RACKBOMTOTAL` | En los dos racks, los postes que heredan pasan a 3.5 en todas sus vistas. El poste propio sigue en 4.5. El BOM coincide con el dibujo. Ninguna escritura queda a medias |
| OV-02 | (1) En un rack vinculado, escribe `=Peralte General*1.1` y Enter; el campo muestra «Fórmula», la expresión y el efectivo. «Actualizar». (2) Cambia la fórmula a `=Peralte General*1.2`, Enter y «Actualizar». (3) En «Variables», renombra la variable a `Peralte Base`. (4) Guarda, cierra y reabre el DWG, y abre el rack. (5) Pulsa «Desvincular» y luego «Actualizar» | Tras reabrir, la fuente es una fórmula y la expresión muestra el nombre nuevo. «Desvincular» deja el efectivo completo como literal, no el número redondeado del campo, y el dibujo no cambia de medida |
| OV-03 | Prepara un rack con un medio frente que quepa justo con el peralte actual y deje de caber con uno mayor. (a) Sube la variable hasta romperlo, primero desde «Variables» y después con «Actualizar todo». (b) Haz el mismo cambio en el campo de la ventana. (c) Haz un cambio válido aparte y pulsa `U` (Deshacer) en AutoCAD | (a) Rechazo que nombra el rack y el frente; no se escribe ninguna variable ni vista. En «Actualizar todo», «Variables» falla y lo demás queda sin aplicar. (b) El campo rechaza la edición y no la confirma. (c) Deshacer devuelve todo a como estaba |
| OV-04 | (1) Inserta un Selectivo de cabecera estructural y ábrelo. (2) En un formado con el peralte vinculado, intenta cambiar el tipo de cabecera a estructural. (3) Pulsa «Desvincular» y repite | (1) El campo es de solo lectura y dice «Lo da el poste seleccionado»; el peralte es el del perfil. (2) El cambio se rechaza con el motivo y «Desvincula primero el peralte del poste.»; el tipo no cambia. (3) Ya se permite |
| OV-05 | (1) Abre dos racks vinculados en la ventana y haz un cambio en cada uno sin escribirlo. (2) Cambia el valor de la variable con `RACKVARIABLES`. (3) «Actualizar todo». (4) Cierra y reabre esos racks, repite el cambio y pulsa «Actualizar» | (3) Rechazo que dice que el valor cambió desde que se abrió y pide reabrir; no se escribe ningún borrador (todo o nada). (4) Tras reabrir, escribe |
| OV-06 | En un rack con el peralte vinculado: (1) `RACKEDITAR`, Guardar sin tocar nada. (2) Cambia otra propiedad, por ejemplo una holgura, y Guarda. (3) Cambia la caja del peralte a otro valor y Guarda. (4) Abre un DWG anterior a I-74 con holguras vinculadas, `RACKEDITAR` y Guarda | (1) Vínculo y literal conservados. (2) Escrito, dibujado con el efectivo completo del peralte. (3) Rechazo entero con un motivo que remite a la ventana RackCad; nada escrito. (4) El legacy no cambia |
| OV-07 | (1) En un rack vinculado, «Actualizar»; después cambia la fuente (por ejemplo, de referencia a fórmula) y «Actualizar» otra vez. (2) Edita algo y pulsa «Descartar». (3) «Insertar vista» del rack vinculado. (4) `RACKBOMTOTAL` | (1) Sin falso conflicto en la segunda escritura. (2) «Descartar» vuelve a lo último confirmado en el dibujo. (3) La vista nueva conserva el vínculo (al reabrir, «Variable de proyecto» o «Fórmula»). (4) El BOM coincide con el dibujo |

Si un paso no sale como se espera, anota el número de OV y el texto exacto que aparece. No hace falta medir nada más.

**Asignación** (V5 §15, READY-08):
- Las siete filas siguen asignadas a I-74 Lote 01, la unidad única. No se retira ni se reasigna ninguna.
- Responsable: el Owner, con este DLL.

## 9. Guía OV-01..OV-07 corregida (AR-I74-16 y AR-I74-17, conformidad 2) (2026-12-09)

Clasificación T4: `MEASURED` sobre el código de `f8ef8d45`.
- **Fuentes:** dos lecturas de solo lectura del código; cada texto entre comillas sale del código fuente.
- **Esta guía SUSTITUYE la tabla y las notas de escritura de §8.** §8 se conserva porque la evidencia es append-only. Su preparación, la identidad del DLL y la asignación siguen valiendo.
- **Candidato:** sigue siendo `f8ef8d45`. Solo cambia la documentación.

**Cómo se usa el campo «Peralte del poste»** («Lo esencial» del editor Selectivo que abre «Editar aquí»):
- **Vincular a una variable.**
  1. Selecciona el texto del campo y escribe `=` seguido del principio del nombre, por ejemplo `=Peralte`.
  2. En la lista que se abre, elige la variable con el ratón, o con la flecha abajo y Enter, siempre después de la última tecla.
  3. Bajo la caja aparece «Variable de proyecto «Nombre»» y «En vigor: N in».
  4. Escribir el nombre completo de varias palabras y pulsar Enter, sin elegir en la lista, no vincula: el campo dice «Elige una variable de la lista: el texto solo filtra, no la resuelve.».
- **Fórmula.** Escribe, por ejemplo, `=Peralte General*1.1` y pulsa Enter directamente: no uses la flecha, que elegiría la variable sola. La caja queda en `=Peralte General * 1.1` y debajo dice «Fórmula».
- **Literal.** Escribe un número y pulsa Enter.
- **Precisión.** Ninguna pantalla de RackCad muestra más de tres decimales. Lo guardado se comprueba con el estado «Limpio»/«Modificado» del editor, que compara el valor exacto.

Las OV se pueden hacer en orden en el mismo dibujo. Desde OV-02 la variable se llama `Peralte Base`.

| OV | Pasos | Resultado esperado |
|---|---|---|
| OV-01 | (1) Inserta dos Selectivos formados. (2) `RACKVARIABLES`: crea la variable de longitud `Peralte General` = `3` y pulsa «Actualizar». (3) Abre cada rack con «Editar aquí» y vincula «Peralte del poste» a `Peralte General` eligiéndola en la lista (arriba). Comprueba «Variable de proyecto «Peralte General»» y «En vigor: 3 in». Pulsa «Actualizar». (4) En el primer rack, pon a un poste su propio peralte de `4.5` y pulsa «Actualizar». (5) `RACKVARIABLES`: cambia `Peralte General` a `3.5` y pulsa «Actualizar». (6) `RACKBOMTOTAL` | (3) Los dos racks quedan vinculados y «Limpio» tras «Actualizar». (5) En los dos racks, los postes que heredan pasan a 3.5 en todas sus vistas; el poste propio sigue en 4.5; ninguna escritura queda a medias. (6) El BOM coincide con el dibujo |
| OV-02 | (1) `RACKVARIABLES`: pon `Peralte General` = `3.14159` y pulsa «Actualizar». (2) En un rack vinculado escribe `=Peralte General*1.1` y Enter: «Fórmula», «En vigor: 3.456 in». Pulsa «Actualizar». (3) Cambia a `=Peralte General*1` y Enter: «En vigor: 3.142 in». Pulsa «Actualizar». (4) Cierra el editor. En `RACKVARIABLES`, renombra la variable a `Peralte Base` y pulsa «Actualizar». (5) Guarda, cierra y reabre el DWG; `RACKCAD`; «Editar aquí» en ese rack. (6) Pulsa «Desvincular» y después «Actualizar». (7) Escribe `3.142` y Enter. (8) Escribe `3.14159` y Enter | (5) La caja muestra `=Peralte Base * 1` y «Fórmula»: la fuente y la expresión, con el nombre nuevo, sobreviven a guardar y reabrir. (6) La caja queda en `3.142`, ya sin vínculo, y tras «Actualizar» el editor dice «Limpio». El dibujo no cambia de medida. (7) El estado pasa a «Modificado»: lo guardado no es 3.142. (8) Vuelve a «Limpio»: lo guardado es el efectivo completo, 3.14159, y no su redondeo |
| OV-03 | Prepara un rack con un medio frente que quepa justo con el peralte actual y deje de caber con uno mayor. (a) Sube la variable hasta romperlo: primero desde `RACKVARIABLES` con «Actualizar», y después con «Actualizar todo». (b) Escribe en el campo de la ventana un peralte que lo rompa y pulsa Enter. (c) Haz un cambio válido aparte y pulsa `U` (Deshacer) en AutoCAD | (a) Rechazo que nombra el rack y el frente; no se escribe ninguna variable ni vista. En «Actualizar todo», «Variables» falla y lo demás queda sin aplicar. (b) El campo rechaza la edición y no la confirma. (c) Deshacer devuelve todo a como estaba |
| OV-04 | (1) Inserta un Selectivo de cabecera estructural y ábrelo. (2) En un formado con el peralte vinculado, intenta cambiar el tipo de cabecera a estructural. (3) Pulsa «Desvincular» y repite | (1) El campo es de solo lectura y dice «Lo da el poste seleccionado»; el peralte es el del perfil. (2) El cambio se rechaza con el motivo y «Desvincula primero el peralte del poste.»; el tipo no cambia. (3) Ya se permite |
| OV-05 | Dos racks A y B vinculados a la variable, cerrados en la ventana. **Control:** (0) Abre A con «Editar aquí», haz un cambio sin escribirlo (por ejemplo una altura de nivel) y abre `RACKVARIABLES`. Cambia el valor de la variable y mira «Actualizar», sin pulsarlo. Después pulsa «Descartar» en Variables y «Descartar» en el editor de A. **Prueba:** (1) Abre A y B con «Editar aquí», sin editarlos. (2) `RACKVARIABLES`: cambia el valor de la variable y pulsa «Actualizar». (3) Haz un cambio sin escribirlo en A y otro en B. (4) Pulsa «Actualizar todo» y, a la pregunta de que pueden estar desactualizados, elige «Escribir todo de todos modos». (5) Cierra los dos editores («Cerrar el editor» → «Descartar y cerrar»), ábrelos otra vez con «Editar aquí», repite el cambio en uno y pulsa «Actualizar» | (0) «Actualizar» de Variables está deshabilitado y dice «Antes, escribe o descarta el borrador de …»: la página no cambia la variable con un borrador modificado. (2) Variables actualiza: no hay borradores modificados. (4) «No se escribió nada: no se pueden escribir «A» y «B». La lista dice por qué.». Cada fila dice «No se pudo escribir», y el motivo de cada editor incluye «El valor de lo que gobierna el peralte del poste cambió desde que se abrió el rack aquí: no se escribió nada.». Ningún borrador se escribe: todo o nada. (5) Tras reabrir, escribe |
| OV-06 | En un rack con el peralte vinculado: (1) `RACKEDITAR` y Guardar sin tocar nada. (2) Cambia otra propiedad, por ejemplo una holgura, y Guarda. (3) Cambia la caja del peralte a otro valor y Guarda. (4) Abre un DWG anterior a I-74 con holguras vinculadas, `RACKEDITAR` y Guarda | (1) Vínculo y literal conservados. (2) Escrito y dibujado con el efectivo completo del peralte. (3) Rechazo entero con un motivo que remite a la ventana RackCad; nada escrito. (4) El legacy no cambia |
| OV-07 | (1) «Editar aquí» en un rack vinculado: «Limpio». (2) **Primera escritura:** escribe `=Peralte Base*1` y Enter («Fórmula», «Modificado»), pulsa «Actualizar» y espera a «Limpio». (3) **Segunda edición de fuente**, sin cerrar el editor ni correr órdenes en AutoCAD: escribe `=Peralte Base*1.1` y Enter («Modificado»), y pulsa «Actualizar». (4) Escribe `4` y Enter, y pulsa «Descartar». (5) «Insertar vista…» del rack vinculado; después cierra y abre el rack. (6) `RACKBOMTOTAL` | (2) «Limpio». Es FAIL si sale «AutoCAD escribió el rack, pero no se pudo confirmar cómo quedó; ciérralo y vuelve a abrirlo antes de seguir.». (3) «Limpio», sin falso conflicto. Es FAIL si sale «El vínculo del peralte del poste cambió en el dibujo desde que se abrió el rack aquí: no se escribió nada.». (4) El campo vuelve a `=Peralte Base * 1.1`, lo último confirmado; «Limpio»; «Borrador descartado: se muestra lo último que se leyó del dibujo o se escribió en él desde este editor.». (5) La vista nueva conserva el vínculo: al reabrir, «Fórmula». (6) El BOM coincide con el dibujo |

Si un paso no sale como se espera, anota el número de OV y el texto exacto que aparece. No hace falta medir nada más.

**AR-I74-17 sin A-n.**
- OV-05 conserva el canal de V5 §15: la variable se cambia con `RACKVARIABLES`.
- Lo que cambia es el orden:
  - la variable se cambia con los dos borradores abiertos y todavía sin modificar, que es cuando la página lo permite;
  - los borradores se modifican después, conservando su observación de apertura.
- **Por qué funciona**, según el código de `f8ef8d45`:
  - `VariablesConflictsOf` (`RackCadWindowViewModel.Variables.cs:229-239`) solo cuenta como conflicto un borrador Selectivo abierto que está modificado o escribiendo y que consume la variable.
  - Tras la escritura de Variables, `MarkRedrawnByVariables` (`RackCadWindowViewModel.DrawingChange.cs:99-105`) solo marca los editores limpios: no los recarga ni renueva su observación.
  - «Actualizar todo» pregunta antes de escribir sobre un editor marcado (`RackCadWindowViewModel.UpdateAll.cs:129-138, 170-174`).
  - Después, en AutoCAD, R1 «revalued» de `PlanSelectiveApply` (`RackCadRackDoor.cs:394-399, 420-425`) rechaza el borrador.
  - El conjunto es todo o nada (`RackCadUpdateAll.cs:437-444`).
- El bloqueo de la página con un borrador modificado se conserva como paso de control (0), como pidió el Architect.

## 10. OV-02 corregida (AR-I74-16, conformidad 3) (2026-12-09)

Clasificación T4: `MEASURED` sobre el código de `f8ef8d45`.
- **Qué cambia:** esta fila **SUSTITUYE la fila OV-02 de §9**. El resto de §9 sigue vigente, y §9 se conserva porque la evidencia es append-only.
- **Candidato:** sigue siendo `f8ef8d45`. Solo cambia la documentación.

**Por qué cambia.** Tras «Actualizar», el editor guarda como base lo que envió (`Renew` toma `_baselineJson` y `_baselineStates` del borrador enviado; `SelectiveEditorViewModel.cs:1774`). En ese mismo editor, «Limpio»/«Modificado» compara contra lo enviado, no contra lo que quedó en el dibujo. Para que el contraste parta del literal leído del dibujo:
- el rack se abre **después** de cambiar la variable, para tener una lectura nueva;
- tras «Desvincular» y «Actualizar», el editor se **cierra y se reabre** antes de teclear los valores de prueba.

| OV | Pasos | Resultado esperado |
|---|---|---|
| OV-02 | (1) Cierra el editor de ese rack si está abierto. `RACKVARIABLES`: pon `Peralte General` = `3.14159` y pulsa «Actualizar». (2) Abre el rack vinculado con «Editar aquí». Es una lectura nueva, posterior al cambio de la variable. (3) Escribe `=Peralte General*1.1` y Enter: «Fórmula», «En vigor: 3.456 in». Pulsa «Actualizar». (4) Cambia a `=Peralte General*1` y Enter: «En vigor: 3.142 in». Pulsa «Actualizar». (5) Cierra el editor. En `RACKVARIABLES`, renombra la variable a `Peralte Base` y pulsa «Actualizar». (6) Guarda, cierra y reabre el DWG; `RACKCAD`; «Editar aquí» en ese rack. (7) Pulsa «Desvincular» y después «Actualizar». (8) Cierra el editor y vuelve a abrir el rack con «Editar aquí». (9) Escribe `3.142` y Enter. (10) Escribe `3.14159` y Enter | (3) y (4) Escritos, con «Limpio» tras cada «Actualizar». (6) La caja muestra `=Peralte Base * 1` y «Fórmula»: la fuente y la expresión, con el nombre nuevo, sobreviven a guardar y reabrir. (7) La caja queda en `3.142`, ya sin vínculo, y tras «Actualizar» el editor dice «Limpio». El dibujo no cambia de medida. (8) Al reabrir, la caja muestra `3.142`, sin vínculo, y el editor dice «Limpio». (9) El estado pasa a «Modificado»: el literal leído del dibujo no es 3.142. (10) Vuelve a «Limpio»: el literal guardado en el dibujo es el efectivo completo, 3.14159, y no su redondeo |

## 11. Conformidad 4, READY-06..09 y `FINAL_CANDIDATE_SHA` (2026-12-09)

Clasificación T4: `MEASURED`. Fetch de `origin` a las 2026-12-09T10:31:09Z: `origin/main` = `fb862336`, ancestro del Candidato. Largueros sigue en `e05c21cf`.

**Conformidad (READY-06):**
- Architect (Codex, SEPARATE SESSION): **CONFORMING**. Texto literal en [I-74-architect-conf4.md](I-74-architect-conf4.md).
- Coordinator (sesión Claude, SAME-SESSION ROLE): **CONFORMING**. Disposición en [decisiones](../decisions/I-74.md) §20.

| ID | Estado |
|---|---|
| READY-01..05 | cumplidos: §8, revalidados a las 10:31:09Z. READY-03 queda sin REQUIRED abierto: AR-I74-16 y AR-I74-17 se cerraron en las conformidades 3 y 4 |
| READY-06 | cumplido: Architect y Coordinator `CONFORMING` sobre `f8ef8d45` |
| READY-07 | cumplido: producto en `f8ef8d45`, árbol limpio, sin cambio ni commit de producto pendiente. HEAD = commit de documentos sobre el Candidato |
| READY-08 | cumplido: OV-01..OV-07 de V5 §15, asignados a I-74 Lote 01, todos para este SHA; ningún escenario retirado. DLL identificado en §8; guía corregida en §9 y §10 (AR-I74-16 y AR-I74-17) |
| READY-09 | cumplido: blob acordado `69994eb2`; el Freeze `d598b519` solo cambia la línea 3 (blob `0a571bb9`), igual en `f8ef8d45` y en el HEAD documental; ningún commit tocó V5 desde el Freeze; sin A-n; unidad V2 sin fuente V1; decisiones y evidencia solo con secciones añadidas al final (0 líneas borradas desde `d598b519`) |

```text
Candidate SHA:         f8ef8d458f9aa3de418b04876a3da5efe6e4622f
Arbol limpio:          SI (status-lines 0 al empezar, 09:47:17Z, al terminar, 10:03:34Z, y antes del push, 10:03:55Z)
SDK resuelto:          8.0.423 (%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe)
Core Full local:       PASS  20872 superadas, 0 fallos, 403 omitidas, 21275 total (09:47:32Z-09:52:41Z)
UI Full local:         PASS  3581 superadas, 0 fallos, 48 omitidas, 3629 total (09:52:41Z-10:03:34Z)
Debug UI build:        PASS  0 errores, 0 avisos
Debug Plugin build:    PASS  0 errores, 0 avisos
CI exact SHA:          GREEN  run 48277239231, event=push, ref=refs/heads/architecture/ampliacion-sistema-parametrico, head_sha=f8ef8d45,
                       4 jobs success (Tests, UI Tests, Build UI, Build Plugin); UI 3581/0 de 3629 (TRX)
Cobertura:             según la cadencia de WORKFLOW §11.5 (comprobación de Cobertura del Candidato en el flujo de integración)
Owner validation:      required; pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json), 525149 bytes, 2026-12-08 14:10:28 -06:00,
                       SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1
DLL de la OV:          D:\i74-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
                       InformationalVersion 1.0.0+f8ef8d458f9aa3de418b04876a3da5efe6e4622f
                       SHA-256 89C0D2383CA360B2FD38A8FEB98DD73DABAF798D35E690B0F08AFF141F329C6A
```

```text
FINAL_CANDIDATE_SHA:   f8ef8d458f9aa3de418b04876a3da5efe6e4622f
Owner validation:      pending
```

**Alcance del Candidato:**
- `FINAL_CANDIDATE_SHA` es el SHA de **producto**. Los commits posteriores de la rama solo tocan documentos y no son el Candidato. Es el mismo criterio que I-71 e I-73.
- Esta evidencia vale para la Owner Validation solo mientras sigan iguales el SDK, el árbol limpio, la versión de AutoCAD y la biblioteca de bloques.
- La sesión no hizo smoke técnico en AutoCAD: la orden de §14 no autoriza operar AutoCAD. La Owner Validation OV-01..OV-07, con la guía de §9 y la OV-02 de §10, es del Owner.

**Estado: READY FOR OWNER VALIDATION.** La integración en `main` no está autorizada.

## 12. Owner Validation con el DLL combinado `a44b2557` y cierre (2026-12-09)

Clasificación T4: `MEASURED`. Fetch de `origin` antes del cierre: `origin/main` = `fb862336`, sin avanzar desde la base.

```text
Fusión local de validación:  a44b255756103f933dc652b2f2bf5e3677c8764a (no publicada; worktree desacoplado D:/ov-combo)
  Padres:                    P1=f8ef8d458f9aa3de418b04876a3da5efe6e4622f (Candidato)
                             P2=a3fd6fe141923d8a932921ee3776b33d7a3c1fff (fix/push-back-dos-de-fondo; CI 48380120248, 4/4)
  Árbol:                     68e2d9eba98017d1a06949cc70c794a8e81fe4ac (= git merge-tree --write-tree f8ef8d45 a3fd6fe1; sin conflictos)
  diff f8ef8d45..a44b2557:   17 archivos del arreglo de Push Back: 13 en src/RackCad.Application/Systems/{Dynamic,PushBack},
                             2 en src/RackCad.Domain/Systems/Dynamic, y tests/RackCad.Tests/PushBackClosingPostTests.cs y
                             tests/RackCad.Tests/PushBackTwoDeepSequenceTests.cs. Intersección con los archivos de fb862336..f8ef8d45: ninguna
  Árbol limpio:              SÍ (dirty=0 al empezar, 22:08:48Z, y al terminar, 22:35:48Z)
  Core Full local:           PASS  20895 superadas, 0 fallos, 403 omitidas, 21298 total (22:10:25Z-22:18:23Z)
  UI Full local:             PASS  3581 superadas, 0 fallos, 48 omitidas, 3629 total (22:18:23Z-22:35:47Z)
  Debug UI build:            PASS  0 errores
  Debug Plugin build:        PASS  0 errores (OutDir D:/ov-combo-dll/)
DLL validado por el Owner:   D:\ov-combo-dll\RackCad.Plugin.dll, 501760 bytes
                             InformationalVersion 1.0.0+a44b255756103f933dc652b2f2bf5e3677c8764a
                             SHA-256 AF0297EFF0360BA87A86F4C6FD341DF3899D7CAF9A2F314FC7F7DB6151865A54 (al entregarlo y otra vez tras la aprobación)
DLL del Candidato (§8):      sin cambios, SHA-256 89C0D2383CA360B2FD38A8FEB98DD73DABAF798D35E690B0F08AFF141F329C6A,
                             InformationalVersion 1.0.0+f8ef8d458f9aa3de418b04876a3da5efe6e4622f
AutoCAD:                     acad.exe R25.0.171.0.0
Biblioteca de bloques:       D:\Base_de_datos_AutoCAD_V.0.dwg, 525149 bytes, 2026-12-08 14:10:28 -06:00,
                             SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1 (igual a §11)
SDK:                         8.0.423
Owner Validation:            APROBADA («Todo se ve bien»), OV-01..OV-07, con el DLL combinado (decisiones §21)
Smoke de la sesión:          ninguno
```

**Desviación aceptada por el Owner.** La validación no recae sobre el DLL del SHA exacto del Candidato, que pide WORKFLOW §4.5,
paso 3. El Owner la ordenó así y la aceptó antes de validar (decisiones §21). Lo que cubre la evidencia de producto del Candidato
sigue siendo §11: suites Full locales y CI de push exacta sobre `f8ef8d45`.

**Estado: OWNER VALIDATION APROBADA.** Integración ordenada por el Owner solo para I-74 (decisiones §21). Merge, CI posterior, cobertura y
limpieza en el tag `integration/I-74`.
