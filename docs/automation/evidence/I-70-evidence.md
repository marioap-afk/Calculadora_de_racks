# I-70 (H83) — evidencia

Unidad `I-70`, Claim-Id `b1255419-4fb5-48a6-ac90-8393c2e66556`, Workflow V2, EXTENSION. Base `origin/main` = `1ee24159315ab25e3993c96c18142d8f823f2bc6`;
reclamo `459a3aeb` (primer push aceptado, sin force). Candidato de producto: **`cf111fab58da01c9b347027bda2ce9d01ff27544`**.
Rama `claude/editor-clasico-legacy-tests-g9u4wj` (nombre fijado por la sesión en la nube, no el de WORKFLOW §1).
Inventario por clase con su razón: [I-70/inventario-clases.tsv](I-70/inventario-clases.tsv); métodos/clases anotados: [legacy-anotadas.tsv](I-70/legacy-anotadas.tsv);
identidades Legacy declaradas: `ids-core-legacy.txt`, `ids-ui-legacy.txt`; procedimiento reproducible: `inventario-declaradas.py.txt`
(identidad `ruta::clase::método`, se corre contra `git show <base>:` y contra el árbol) y `aplicar-trait.py.txt`.

## 1. Discovery (hechos que contradicen o precisan el mandato)
- **No existía ningún `Trait("Category", …)`** en el repo (solo `Trait("Gate", …)`); se usa `Category` igualmente: es el nombre que el filtro `Category=` reconoce en xUnit.
- Versiones: xunit 2.9.2, xunit.runner.visualstudio 2.8.2, Microsoft.NET.Test.Sdk 17.11.1; Core `net8.0`, UI `net8.0-windows`. `global.json` pide SDK 8.0.423.
- CI (`ci.yml`): Core y UI corren **sin `--filter`** y siguen así (no se modificó `ci.yml`).
- Entradas clásicas reales (Plugin): RACKMENU; RACKNUEVO; RACKBIBLIOTECA; RACKBIBLIOTECAABRIR (la usa la ventana RackCad para abrir un diseño en el editor
  clásico); RACKSELECTIVO/RS, RACKPUSHBACK/RPB, RACKCANTILEVER/RCT; y RACKEDITAR (por los seis `Edit*` del kind-handler). RACKCABECERA y las
  demás ya abren la ventana RackCad; `RackCabeceraClassic` está sin registrar y nada lo llama (no lleva aviso).

## 2. Entorno de validación local y límites (declarados, no ocultos)
- El contenedor es Linux con SDK **8.0.134** (apt; dot.net bloqueado). Se cambió `global.json` **localmente** (`git update-index --skip-worktree`, nunca commiteado)
  para poder correr; **el SDK resuelto local no es el pin 8.0.423**, así que esta evidencia local es «Linux / 8.0.134», no equivalente a la del CI.
- **UI no se pudo compilar ni correr en local** (falta el SDK WindowsDesktop). UI Full/Habitual/Legacy locales: **NO EJECUTADO**. Evidencia UI = solo CI exacto.
  Los Trait de UI son aditivos y se verificaron estáticamente (cada inserción precede a `[Fact]/[Theory]/[Collection]` o a un modificador de clase) y por CI.
- Plugin: no compila en Linux; evidencia = job `Build Plugin without AutoCAD` del CI.
- Core corrido en Debug, `--no-build`, 4 CPU. Las corridas baseline y Habitual-1 coincidieron con agentes de lectura en paralelo (CPU compartida).

## 3. Inventario de declaraciones (`^\s*\[(Fact|Theory)`; un Theory = 1 declaración)
| | Baseline | Final | Habitual | Legacy | Full | Añadidas | Eliminadas |
|---|---|---|---|---|---|---|---|
| Core | 9889 | 9892 | 9871 | 21 | 9892 | 3 (`LegacyEditorAdvisoryGuardTests`, Habitual) | 0 |
| UI | 2904 | 2904 | 2482 | 422 | 2904 | 0 | 0 |

Candidatas revisadas por agentes de lectura (archivos que mencionan una ventana clásica): Core 52 archivos/639 declaraciones, UI 136/1247. De ellas Legacy: Core 21, UI 422;
el resto **Habitual** (compartido/soportado o ambiguo). Tres pruebas que el revisor marcó Legacy «sin certeza» se devolvieron a Habitual por la regla de la duda
(`NingunaVentanaReconstruyeGeometriaDePreview`, `LaReglaBaseFollowsColumnNoVuelveAlCodeBehind`, `FirstViewEditorsConsumeTheSharedExposurePolicy`: guardias de regla de arquitectura/política compartida).
Limitación: los revisores clasificaron los archivos grandes de `Workspace/` por las fuentes que leen, no cuerpo por cuerpo; todos quedaron Habitual.
Conjuntos (declaradas, por identidad `ruta::clase::método`): H∩L = ∅ (0 coincidencias); H∪L = F; |H|+|L| = |F|; el multiconjunto de identidades baseline
= el final salvo las 3 añadidas en Core, y el de UI es idéntico (0 eliminadas).

## 4. Casos descubiertos / ejecutados (Core, local; poblaciones distintas de las declaraciones)
| | Descubiertos (`--list-tests`, filas) | Ejecutados | Passed | Failed | Skipped | NotExecuted |
|---|---|---|---|---|---|---|
| Full baseline (`1ee24159`-árbol, antes de anotar) | 17075 | 20060 | 19657 | 0 | 403 | 0 |
| Habitual final | 17040 (+10, derivado) | 20035 | 19632 | 0 | 403 | 0 |
| Legacy final | 35 | 35 | 35 | 0 | 0 | 0 |
| Full final (`cf111fab`) | 17085 (derivado: 17075+10) | 20070 | 19667 | 0 | 403 | 0 |

Los 10 casos extra son los de la prueba nueva. Diferencia declaraciones vs casos: Theory/InlineData/MemberData expanden; `--list-tests` colapsa nombres idénticos
(17075 filas, 17034 únicas en baseline). Habitual+Legacy = Full (20035+35 = 20070); H∩L = ∅ y H∪L = F también por nombre de caso descubierto (0 diferencias contra el baseline).
Omisiones preexistentes (Core): **403** `Skip=` explícitos, todos anteriores a H83 y sin cambio (declaradas: 403 antes, 403 después); UI: 48 `Skip=` declaradas antes y después.
Legacy no es Skip: ninguna prueba nueva tiene `Skip`. UI Legacy declaradas = 422 → su ejecución local Legacy quedó **no ejecutada** (no disponible aquí), y el CI la corre dentro de Full.
Sintaxis de filtro validada experimentalmente: `Category=Legacy` → 35 casos (>0); `Category!=Legacy` → los demás, incluidos los sin Trait y los de `Trait("Gate",…)`.

## 5. Validación
| Control | Comando / fuente | Resultado |
|---|---|---|
| Core Habitual | `dotnet test tests/RackCad.Tests/RackCad.Tests.csproj -c Debug --no-build --filter "Category!=Legacy"` | PASS 19632/0 fallos/403 omitidas |
| Core Legacy | `… --filter "Category=Legacy"` | PASS 35/35 |
| Core Full sobre `cf111fab` (árbol limpio) | `… -c Debug --no-build` | PASS 19667/0/403 |
| Guardia nueva, RED→GREEN | quitar la llamada del aviso en `RackCamaCommands.cs` | 2 fallos → restaurado → 10/10 PASS |
| CI push exacto `cf111fab` (run 46173367171) | `Tests (Domain + Application)`, `UI Tests (WPF controls, net8.0-windows)` (Full, sin filtro), `Build UI`, `Build Plugin without AutoCAD` | los 4 **success** |
| UI Full / Habitual / Legacy local | — | NO EJECUTADO (sin Windows) |
| Build Debug UI y Plugin local | — | NO EJECUTADO local; CI `Build UI` y `Build Plugin` success |
| Cobertura | política sin cambio (solo Candidato por dispatch y trunk); sin umbrales tocados | no solicitada en esta ronda |

## 6. Mediciones (Core; UI no medible)
| Suite | Before | After | Ahorro |
|---|---|---|---|
| Core habitual | 184 s (Full, 20060 casos, bajo carga de agentes) | 158 s (Habitual, 20035 casos, sin carga) | **no comparable** |
| UI habitual | no medido | no medido | no medido |
Comparable (misma sesión, sin carga): Core Full 164 s vs Core Habitual 158 s ≈ 6 s (35 de 20060 casos). **No se declara ahorro**: la Core Legacy es mínima; la hipótesis
de 2–3 min depende de la UI (422 declaraciones Legacy de 2904, ~15 %), que no pudo medirse aquí. CI sigue ejecutando Full: no hay mejora de CI. Pendiente de medir en Windows:
`dotnet test tests/RackCad.UI.Tests/RackCad.UI.Tests.csproj -c Debug --filter "Category!=Legacy"` frente a la misma suite sin filtro, con build previo y mismas condiciones.

## 7. Aviso Legacy
`RackLegacyEditorAdvisory.Write()` (Plugin): una línea de la línea de comandos, no modal, sin acentos, sin abrir nada ni redirigir; solo antes de `ShowModalWindow` de una
ventana/menú/puerta clásica (13 sitios: RACKMENU, RACKNUEVO, RACKBIBLIOTECA, RACKBIBLIOTECAABRIR, RACKSELECTIVO×2 (comando+RACKEDITAR), RACKPUSHBACK×2, RACKCANTILEVER×2, RACKEDITAR de dinámico, cama y cabecera).
Una invocación = un aviso (RACKMENU avisa al abrir el menú, no otra vez desde sus módulos). La apertura de la ventana RackCad no lo llama. RACKEDITAR conserva su destino (H89 intacto).

## 8. Owner Validation
Owner Smoke de 4 pasos (soportado sin aviso, RACKMENU, RACKEDITAR, sin redirección): **PASS**, declarado por el Owner en el chat el 2026-11-28 («Demos como OK el smoke»).
Límites del registro: el Owner no indicó el SHA ni la identidad del DLL cargado (el Candidato es `cf111fab`; la punta de la rama al probar era `82e8ee27`, solo documental),
ni la versión de AutoCAD ni la biblioteca de bloques. Si el cierre exige identidad exacta del DLL (guía manual §7.1), hay que completarla.
Pendiente aparte de la validación manual: UI Full local en Windows (y, con ello, la medición de tiempo de UI).

## 9. Segunda corrida: cierre e integración (2026-11-28, Windows)
Sesión de escritorio en la workstation del Owner (Claude Opus 5.5), con orden de integrar solo si todo quedaba en verde. Completa lo que §2, §5, §6 y §8 dejaron
sin ejecutar o sin identidad. Esas secciones no se reescriben.

### 9.1 Preflight
- `git fetch origin`: `origin/main` = `1ee24159315ab25e3993c96c18142d8f823f2bc6`, la misma base de la apertura. No hubo rebase ni ruta R.
- Worktree propio `D:\w70` (`git worktree add`), con `git checkout --detach cf111fab58da01c9b347027bda2ce9d01ff27544`. Antes y después de cada paso se
  comprobaron `HEAD` = Candidato, `git status --porcelain` vacío y AutoCAD cerrado (`acad.exe` = 0).
- SDK resuelto: `dotnet --version` = **8.0.423**, el host de usuario (`%LOCALAPPDATA%\Microsoft\dotnet`), que coincide con `global.json`.

### 9.2 Declaración del Candidato (guía manual §7.1)
```text
Candidate SHA:        cf111fab58da01c9b347027bda2ce9d01ff27544
Arbol limpio:         SI
SDK resuelto:         8.0.423
Core Full local:      PASS  (20070 casos: 19667 passed, 0 failed, 403 skipped)
UI Full local:        PASS  (2.a corrida: 3456 casos: 3408 passed, 0 failed, 48 skipped; la 1.a tuvo 6 fallos: 9.4)
Debug UI build:       PASS  (0 errores, 0 advertencias)
Debug Plugin build:   PASS  (0 errores, 0 advertencias)
CI exact SHA:         GREEN (run 46173367171, job ui-tests success)
Owner validation:     pass  (smoke ejecutado por la sesion por orden del Owner: 9.7)
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg  SHA-256 68FE02C3C1A59FF69AF10E2719AD81199613852B25143D6700336D247C09E029
```

### 9.3 Corridas locales sobre `cf111fab` (Windows, SDK 8.0.423, Debug, árbol limpio, en este orden)
| Corrida | Comando | Total | Passed | Failed | Skipped | Duración (pared; la de vstest entre paréntesis) |
|---|---|---|---|---|---|---|
| Build UI | `dotnet build src/RackCad.UI/RackCad.UI.csproj -c Debug` | — | — | 0 errores | 0 advertencias | 41,9 s |
| Build Plugin | `dotnet build src/RackCad.Plugin/RackCad.Plugin.csproj -c Debug` | — | — | 0 errores | 0 advertencias (ningún MSB3277 en esta salida) | 9,5 s |
| Core Full | `dotnet test tests/RackCad.Tests/RackCad.Tests.csproj -c Debug` | 20070 | 19667 | 0 | 403 | 398,9 s, con build (6 m 1 s) |
| UI Full, 1.ª | `dotnet test tests/RackCad.UI.Tests/RackCad.UI.Tests.csproj -c Debug` | 3456 | 3402 | **6** | 48 | 537,0 s, con build |
| Core Legacy | `… RackCad.Tests.csproj -c Debug --no-build --filter "Category=Legacy"` | 35 | 35 | 0 | 0 | 8,1 s (123 ms) |
| Core Habitual | `… RackCad.Tests.csproj -c Debug --no-build --filter "Category!=Legacy"` | 20035 | 19632 | 0 | 403 | 275,1 s (4 m 25 s) |
| UI Legacy | `… RackCad.UI.Tests.csproj -c Debug --no-build --filter "Category=Legacy"` | 451 | 437 | 0 | 14 | 54,6 s (51 s) |
| UI Habitual | `… RackCad.UI.Tests.csproj -c Debug --no-build --filter "Category!=Legacy"` | 3005 | 2971 | 0 | 34 | 384,1 s (6 m 20 s) |
| UI Full, 2.ª | `… RackCad.UI.Tests.csproj -c Debug --no-build` | 3456 | 3408 | 0 | 48 | 612,9 s (10 m 9 s) |

- **Las selecciones filtradas seleccionan más de cero:** Legacy, 35 casos en Core y 451 en UI; Habitual, 20035 y 3005.
- **Habitual + Legacy = Full:** Core 20035 + 35 = 20070; UI 3005 + 451 = 3456. Las omitidas suman igual: Core 403 + 0, UI 34 + 14 = 48.
- **Omisiones:** son las preexistentes y en el mismo número que §4: Core 403 y UI 48. Las 14 de UI Legacy son omisiones anteriores a H83 dentro de métodos o
  clases anotados como Legacy. `git diff 1ee24159..cf111fab -- tests` no añade ni quita ninguna línea con `Skip =`. **Ningún Skip nuevo.**
- Core en Windows da los mismos totales que la corrida Linux de §4 (20070 / 19667 / 403). No se compararon caso por caso.

### 9.4 No determinismo en la 1.ª UI Full
- **Qué falló.** 6 pruebas de la ventana RackCad, todas por `Assert.Empty()` sobre los errores de binding que capturan
  («BindingExpression path error: 'Error' property not found…»):
  - `SelectiveSafetyTabTests.The_safety_tab_is_built_with_no_binding_error_with_the_texts_and_the_columns_of_the_draft`;
  - `RackCadPushBackEditorTests.TheEditorViewHasItsFiveTabsUniqueNamesNoTypeNameAndNoBindingError`,
    `.TheSafetyTabOfATwoSidedPushBackShowsTheBotasOfSideB` y `.TheSafetyTabOfPushBackShowsItsColumnsWithUniqueNamesAndWritesFromItsCells`;
  - `RackCadSafetyPanelTests.Selectivo_the_tab_is_built_with_no_binding_error_its_controls_write_and_the_inspector_goes_below_when_narrow` y
    `.Dinamico_the_tab_is_built_with_no_binding_error_and_the_box_of_a_defense_writes`.
  I-70 no toca ninguno de esos tres archivos.
- **Cuándo.** Entre 18:51:07Z y 18:53:04Z. A las 18:51:07Z, a petición del Owner y durante la corrida, se concedió el control de pantalla de AutoCAD a la
  sesión. Eso rompió la condición «nada más corriendo».
- **Diagnóstico.** No se reprodujo:
  - las 6 solas, sin actividad en pantalla: 6/6;
  - 6 repeticiones con capturas de pantalla simultáneas: 6/6 en cada una;
  - la 2.ª UI Full sobre el mismo SHA, con el árbol limpio: 3408/0/48;
  - el job `UI Tests` del CI de `cf111fab`: success.
- **Hipótesis, no demostrada.** El oyente de `PresentationTraceSources.DataBindingSource` es de todo el proceso, así que un error de binding ajeno producido
  durante la prueba entra en su lista: otra colección en paralelo, o un cliente de accesibilidad activado al conceder el acceso.
- **Decisión del Owner** (2026-11-28, cuadro de preguntas): «Acepta la 2.ª y sigue». Se trata como señal de no determinismo (AGENTS.md, «Mismo SHA, misma
  clase, mismo entorno, resultados incompatibles»), no como equivalencia nueva. Seguimiento en [ideas-futuras](../../ideas-futuras.md), «I-70 — después del cierre».
  Los TRX de las corridas se custodian en local y no se versionan.

### 9.5 Medición de UI: Habitual frente a Full
Mismas condiciones: el mismo build previo, `--no-build`, AutoCAD cerrado y nada más corriendo. Las dos corridas fueron seguidas: Habitual de 19:05:07Z a
19:11:31Z y Full de 19:11:32Z a 19:21:45Z.

| Suite | Habitual | Full | Diferencia observada |
|---|---|---|---|
| UI, pared | 384,1 s | 612,9 s | 228,8 s (≈ 3,8 min, −37 %) |
| UI, vstest | 6 m 20 s | 10 m 9 s | 3 m 49 s |
| Core | 275,1 s, `--no-build` | 398,9 s, con build | **no comparable** (la de Full incluye la compilación) |

Es una muestra de cada suite, en orden fijo (Habitual primero), en esta máquina: no es un promedio. El CI sigue corriendo Full, así que no hay ahorro en el CI.

### 9.6 CI y cobertura del Candidato
- **CI de push**, verificada con `gh run view` y la API: run **46173367171**, `event=push`, `head_branch=claude/editor-clasico-legacy-tests-g9u4wj`,
  `head_sha=cf111fab58da01c9b347027bda2ce9d01ff27544`. Los cuatro jobs en success: `Tests (Domain + Application)`,
  `UI Tests (WPF controls, net8.0-windows)`, `Build UI (WPF, valida API de Application)` y `Build Plugin without AutoCAD`.
- **Cobertura (WORKFLOW §4.5 2.bis).** Se lanzó `gh workflow run ci.yml --ref claude/editor-clasico-legacy-tests-g9u4wj -f candidate_sha=cf111fab…`.
  - No respondió 422: `main` ya tiene `workflow_dispatch`.
  - Run **46177367250**, `event=workflow_dispatch`, con los cuatro jobs en success. Su `head_sha` es la punta de la rama (`a6d16e8b`), no el SHA medido.
  - El job de Core verificó el checkout: «SHA verificado: cf111fab…».
  - Artifact `rackcad-coverage-cobertura` (id 15276023020, sha256 `a9cb555d8e58ab035b7fc9c4cf9290d2bdc138cc1bdfc27546f5fb075b3a78a2`), con
    `measured_sha=cf111fab58da01c9b347027bda2ce9d01ff27544`: línea 89,72 %, rama 76,94 %.
  - Es una señal de salud: no sustituye la CI de push del Candidato.

### 9.7 Owner Validation sobre el DLL exacto
- **El DLL del PASS de §8.** La sesión buscó en la máquina un `RackCad.Plugin.dll` con un SHA de I-70: worktrees, checkout principal, bundles, Descargas y
  Escritorio. No había ninguno, así que la identidad del DLL de aquel PASS queda **UNKNOWN**.
- **Punto de parada 3.** El Owner ordenó «Realiza tú el smoke», y la sesión ejecutó el smoke de 4 pasos el 2026-11-28, hacia 20:26-20:31Z, por control de
  pantalla:
  - **DLL:** `D:\w70\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, 495616 bytes, SHA-256
    `FDCC5C312E76F20954C244AEBC612B24D7263B56BA7E8FC5662071F44C3B82AC`, `ProductVersion` `1.0.0+cf111fab58da01c9b347027bda2ce9d01ff27544`, compilado a las
    18:43:47Z. Se cargó con NETLOAD («Load Once»). `RackCad.Plugin`, `RackCad.Application` y `RackCad.UI` cargados en `acad.exe` desde esa carpeta, con la
    misma versión.
  - **AutoCAD:** AutoCAD 2025 English, `acad.exe` R25.0.171.0.0.
  - **Biblioteca:** la de 9.2, el override de `settings.json`. El menú clásico la mostró como «Biblioteca disponible».
  - **Dibujo:** una copia de trabajo de un dibujo de smoke anterior (SHA-256 `2FA0BC027C615D53F21A4726A6A30A8EEFB51E103F11A46006F897CA24779E27`), cerrada sin
    guardar (DBMOD 0). El original no cambió.

| Paso | Orden | Esperado | Observado en la línea de comandos y en pantalla | Resultado |
|---|---|---|---|---|
| 1 | `RACKCAD` | la ventana RackCad, sin aviso | «RackCad: ventana abierta (no bloquea AutoCAD).»; ninguna línea Legacy | PASS |
| 2 | `RACKMENU` | una línea de aviso, no modal; el menú clásico | una sola línea «RackCad: este editor es Legacy (sin funciones nuevas ni arreglos). La edicion soportada esta en la ventana RACKCAD.»; se abrió el menú clásico, que se cerró con «Cerrar» | PASS |
| 3 | `RACKEDITAR` sobre el Selectivo SEL-A | una línea de aviso; el editor clásico | una sola línea con el mismo aviso; se abrió «Rack selectivo: editor avanzado (vista frontal)» clásico, que se cerró con «Cancelar» | PASS |
| 4 | — | sin redirección | RACKMENU y RACKEDITAR abrieron sus superficies clásicas; la ventana RackCad, abierta desde el paso 1, no cambió ni recibió el rack | PASS |

**Lo que este smoke no cubrió:**
- RACKNUEVO, RACKBIBLIOTECA, RACKBIBLIOTECAABRIR, RACKSELECTIVO/RS, RACKPUSHBACK/RPB y RACKCANTILEVER/RCT;
- RACKEDITAR de Dinámico, Push Back, Cantilever, cama y cabecera.

Los 13 sitios los fija la guardia de fuente `LegacyEditorAdvisoryGuardTests` (§7).

### 9.8 READY y conformidad
- **READY-01..09 y la conformidad de Architect + Coordinator (INITIATIVE_LIFECYCLE §8-9):** no se emitieron. El Owner las **dispensó** el 2026-11-28 en el
  cuadro de preguntas de esta sesión («La dispenso»). Es una desviación aceptada por el Owner.
- I-70 no tiene Freeze ni A-n: es una EXTENSION corta, abierta por mandato directo del Owner.

### 9.9 Métricas
- **Duración activa del Owner:** UNKNOWN. No la declaró (guía manual §8).
- **Duración de las suites:** la de 9.3.
- **Corridas autónomas:** 2. La primera dejó el Candidato y la segunda, el cierre y la integración.

### 9.10 Integración
El cierre documental, el merge `--no-ff`, la CI posterior al merge con su cobertura, la cobertura diferida del Candidato y la limpieza se registran en el tag
anotado `integration/I-70` (WORKFLOW §11.6).
