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
