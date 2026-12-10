# I-74-L02 — Evidencia de la unidad (Lote 02, holguras y medidas del rack vinculables en la ventana)

Unit / Initiative / Workflow: `I-74-L02` (Lote 02) / I-74 / V2. Claim-Id `c10993bc-16ed-4059-8a48-5b30d6978830`.
Reclamo `56ae2d68`, base `origin/main` `50bac487665e1ab00b82ea2f6fcbe1f0984ef03f` (merge de I-74 Lote 01).

Cada afirmación se etiqueta `MEASURED`, `RECONSTRUCTED`, `INFERENCE` o `UNKNOWN` (LIFECYCLE §4).

## 1. Reclamo y clasificación

- MEASURED: `git fetch` el 2026-12-10 (UTC); `origin/main` = `50bac487`, el merge de I-74 Lote 01 empujado como avance rápido de `fb862336`.
- MEASURED: antes del reclamo no había rama remota con `l02` ni `lote`; la única rama `ampliacion-sistema-parametrico` era la del Lote 01.
- MEASURED: el push del reclamo fue aceptado sin force (`[new branch]`).
- MEASURED: `8a021fb6` (`WORKFLOW_V2_EFFECTIVE_SHA` de `integration/I-56`) es ancestro de la base.
- **Clasificación T4**: reclamo posterior a la activación, base que contiene el SHA efectivo, sin pausa. Unidad V2.

## 2. Ramas activas e intersecciones observadas en el reclamo (preliminar, no es DC-07)

MEASURED con el Git local (`git diff --name-only $(git merge-base origin/main origin/<rama>) origin/<rama>`). Filtro: `ProjectVariables/`,
`VentanaRackCad/`, resolutor, diseño, editor y guardas del Selectivo, `LinkedProperty*`, `RackDesignValidation`, `RackCadRackDoor*`,
`RegistryCommit`, `BindingInspection`.

| Rama | Unidad | Tip | Archivos en el filtro | Total |
|---|---|---|---|---|
| `architecture/workspace-persistente-rackcad-t6-lg` | Largueros (I-64 T6) | `e05c21cf` | `RackCadWindowViewModel*.cs`, `RackCadWindowView.xaml`, `RackCadRackDoorPort*.cs`, `RackDesignValidation.cs`, `RackCadLibraryViewModel.cs` y archivos `Larguero*` | 31 |
| `feature/selectivo-catalogo-componentes` | I-69 (fuera de la cuenta por orden del Owner) | `b8ee58fa` | ninguno | 1 |
| `architecture/portabilidad-coordinador-principal` | I-62 | `a08afecc` | ninguno | 3422 |
| `feature/rackmirror-espejo-semantico` | I-52 | `fb6b5648` | ninguno | 626 |
| `fix/placedclone-copia-anotaciones` | I-66 | `5d52e5d8` | ninguno | 37 |
| `fix/push-back-dos-de-fondo` | arreglo de Push Back | `a3fd6fe1` | ninguno (Dinámico y Push Back) | 17 |

La rama de Largueros sigue en `e05c21cf` y es la única con archivos de la ventana. Si el lote necesitara alguno, se presenta la intersección
antes de modificar, como en el Lote 01 (CD-I74-10).

## 3. Lectura previa del código (INFERENCE, a confirmar en el Discovery delta)

Lectura del código de producto de `f8ef8d45` (igual al de la base) hecha antes del reclamo, sin medir. El Discovery delta la verifica en la
base con DC-01..DC-09:

- **Holguras.** Catálogo, apertura, observación, reconciliador y propagación ya recorren los tres tokens (`SelectiveLinkedProperties.All`). Lo
  que está atado a `selective.postPeralte` es el campo de la ventana y su admisión y escritura (`SelectiveEditorViewModel` y
  `SelectiveDraftEditor.AllPosts`), el disparo R3 de la guarda en `RackCadRackDoor.PlanSelectiveApply` y los textos de
  `SelectiveSplitFitGuard`. La guarda de propagación solo se dispara si cambia el peralte efectivo (`RegistryCommit`, P-23 (c)).
- **Dominio.** Las holguras aceptan `>= 0` como literal, pero un valor vinculado debe ser `> 0` (`BindingInspection.AcceptsDomain`, global);
  el descriptor no declara dominio (EXP-01 del Lote 01).
- **Fondo de tarima.** `PalletDepth` es el fondo 0; los demás fondos se guardan en `ExtraFondoDepths` y los editores los rellenan al guardar.
  Vincular `PalletDepth` gobernaría solo el fondo 0 de un rack ya guardado.
- **Altura del larguero de piso.** El valor real vive por frente (`FloorBeamRiseOverride`); los editores rellenan los nulos y el general
  «ya no es autoridad de escritura». Vincular el general no cambiaría el dibujo de un rack ya guardado. Además admite 0, que una variable de
  longitud no puede dar.

## 4. G1: preflight, superficie S y mapa ejecutable (2026-12-10)

Autorización del Owner: implementación autónoma del Lote 02 hasta READY FOR OWNER VALIDATION (G1 AUTHORIZED). La Owner Validation y la
integración siguen sin autorizar.

**Preflight.** MEASURED con `git fetch` y `git rev-parse`:
- HEAD de la rama = `origin/architecture/ampliacion-sistema-parametrico-l02` = `78ab53b9`, árbol limpio.
- `origin/main` = `50bac487` y es ancestro de HEAD.
- El Freeze `7e138a66` existe y deja la V3 con el blob `277e0727`. Después del Freeze solo cambió el contrato (`78ab53b9`); la V3 no.

**Superficie S** (`ba4af9fc`). Son los esqueletos de V3 §§2, 4.1 y 9 con la conducta de la base (detalle en el mensaje del commit).
- MEASURED: compilan `RackCad.Tests` y `RackCad.UI.Tests` (Debug, 0 errores).
- MEASURED: Core Full sin filtro sobre `ba4af9fc`: 21275 pruebas, 20872 superadas, 403 omitidas y 0 fallos.

**Censo del dominio** (V3 §4.4). MEASURED por búsqueda en `src/RackCad.Application`: solo aplican `> 0` a un efectivo vinculado los sitios
de la V3. La justificación de los demás está en decisiones §14.

**Mapa.** [I-74-L02-g1-map.md](I-74-L02-g1-map.md), versionado antes de cualquier RED.
- Lo redactó un subagente Claude de solo lectura, que midió sobre `78ab53b9` y no escribió en el repositorio salvo el mapa. La sesión lo
  revisó y añadió su §6.
- 116 métodos: 74 C, 21 C\*, 21 K. Las 23 obligaciones de V3 §13 tienen método.
- Las discrepancias D-01..D-22 y los riesgos R-1..R-9 se disponen en decisiones §14.

## 5. G1: RED, GREEN, sabotaje y cierre del gate (2026-12-10)

Clasificación T4: `MEASURED`. SDK 8.0.423 de `%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe`. Cada WP trabajó en su worktree desacoplado
(`D:/l02-wa`, `D:/l02-wd`, `D:/l02-we`) con propiedad exclusiva de archivos. La sesión lo integró en la rama con
`git merge --no-ff <SHA medido>`, de modo que los SHA de RED y GREEN son los medidos. Las salidas completas quedan en el scratchpad de
la sesión y no se versionan.

| WP | RED (SHA, base: selección / fallan) | GREEN (SHA: resultado medido por el Worker) | Merge |
|---|---|---|---|
| A (dominio, autoría, sesión, etiquetas, guarda y propagación) | `363c4775` sobre S: 86 / 41, todos por aserción; las K y los controles pasan | `0eadcfdf` y `7b3f1839`: filtro 89/89; 11 clases dependientes 308/308; Core `Category!=Legacy` 21325, 0 fallos | `332a7845` |
| D (borrador y puerta) | `237defbb` sobre S: Core 149 / 39 por aserción; UI `SelectiveDraftEditorGapTests` 22 / 0 (K, sin ventanas) | `feae2510`: sin WP-A 174/21, los 21 a la espera de WP-A; integrado (`ac55ea4e`) 174/174 y filtro de WP-A 89/89, medidos por la sesión | `ac55ea4e` |
| E (ventana), RED | `ee7a4740` sobre S: suite UI 3731 / 84; los 84 son las filas RED del mapa, por aserción (precondición R-1 o razón vigilada); las K y los pines de §3.3 pasan | — | `92fb65c7` |
| E (ventana), GREEN | — | `51a71ead` sobre `92fb65c7`: las 12 clases de WP-E 0 fallos; suite UI completa 3735, 0 fallos (48 omitidas previas); Core `Category!=Legacy` 21375, 0 fallos; builds Debug de UI.Tests, Tests y Plugin, 0 errores | `5c044715` |

**RED por sabotaje (WP-X)** sobre `92fb65c7`, en `D:/l02-wa`, sin commits. El árbol estaba limpio antes y después de cada sabotaje; cada
uno fue un reemplazo exacto en un solo archivo, revertido con `git checkout`. Corrida 0, sin sabotaje: los 21 métodos C\* (26 casos) pasan.

| ID | Sabotaje | Archivo | Filtro (casos) | Fallan |
|---|---|---|---|---|
| S-R3 | R3 recorre solo el peralte en lugar de `Inputs` | `RackCadRackDoor.cs` | C\* de P-L02-13 (14) | 9: todas las no-control; los 5 casos de control pasan. `TheRefusalOfR3…` cae con `commits Expected 0 Actual 1`: su doble llama a `PlanSelectiveApply` real (R-7) |
| S-PROP | ámbito y disparo del paso 5 solo por el peralte | `RegistryCommit.cs` | C\* de P-L02-14 (12) | 9; los 2 controles pasan; `AVariablesStep…` cae con `commits Expected 0 Actual 1` (R-7). No cae `REPARAR_LA_TOLERANCIA_ROTA_…` (decisiones §15) |
| S-RET | las fuentes retiradas vuelven a ser siempre el peralte | `RegistryCommit.cs` | esa fila (1) | 1: `Assert.EndsWith` da «… valor congelado de su peralte.» |

**Commit de cierre del gate.** Es el commit de esta sección, sobre la integración `5c044715`; solo documentos.
- Diff `50bac487..5c044715` en `src`: 20 archivos (+734 / −191). Todos están en la allowlist de V3 §14: Application `ProjectVariables/`
  (10, dos nuevos) y `VentanaRackCad/` (4); UI `VentanaRackCad/` (6). Plugin: ninguno. `RackCadWindowViewModel*.cs` no cambia, así que no
  aplica el aviso de CD-I74-10.
- En `tests`: 29 archivos (+4020 / −36). Son las clases de V3 §13 y los pines enumerados, más los de D-17 añadidos antes del RED.
- La documentación de la allowlist está en `bd56bd32`.

Los builds, las suites completas y la CI exacta de este SHA se registran en la sección siguiente.

## 6. Suites sobre `dedf286e` y revisión de G1 (2026-12-10)

**Suites sobre `dedf286e`**, en el worktree de la rama, después del commit de cierre y antes de cualquier push. Medición intermedia: la
ronda de correcciones de abajo cambia producto, así que el cierre de G1 se vuelve a medir sobre el nuevo SHA.

```text
Gate SHA:            dedf286e8aa6d5ab0ff8f1bd756dbfc1b328d567
Arbol limpio:        SI (0 lineas antes de los builds y despues de UI Full)
SDK resuelto:        8.0.423
Debug UI build:      PASS  0 errores (06:15:16Z-06:16:37Z)
Debug Plugin build:  PASS  0 errores (06:16:37Z-06:16:51Z)
Core Full local:     PASS  21007 superadas, 0 fallos, 403 omitidas, 21410 total (06:16:51Z-06:27:55Z, 10 m 8 s de pruebas)
UI Full local:       PASS  3687 superadas, 0 fallos, 48 omitidas, 3735 total (06:27:55Z-06:47:38Z, 19 m 34 s de pruebas)
CI exact SHA:        no se empujó: la revisión pidió cambios antes
```

**Revisiones independientes de G1 sobre `dedf286e`**, en paralelo y sin conocer la una la otra:
- Coordinator: **ACCEPTED WITH CONDITIONS**, con un hallazgo MINOR (CG1-01) y tres condiciones. Texto literal en
  [I-74-L02-coordinator-g1.md](I-74-L02-coordinator-g1.md).
- Architect (Codex): **CHANGES REQUIRED**, con AR-L02-21..23 (MAJOR) y AR-L02-24 (MINOR). Texto literal en
  [I-74-L02-architect-g1.md](I-74-L02-architect-g1.md).
- La disposición de cada hallazgo está en las decisiones §16.

## 7. Ronda de correcciones de G1 (2026-12-10)

Base de los tres paquetes: `dedf286e`, cada uno en su worktree desacoplado y con propiedad exclusiva de archivos. Integrados con
`git merge --no-ff` sobre `094f9ed5`. Las cifras de esta tabla las midió cada Worker; la sesión las vuelve a medir sobre el nuevo cierre
(§8).

| WP | Commits | RED | GREEN / medición | Suites del Worker |
|---|---|---|---|---|
| WP-A2 | `555d6907` RED, `b9f71867` GREEN, `e2479aa7` CG1-01 | 101 casos, 4 fallos por aserción («Se esperaba exito y la autoria dio Domain»); 10 controles verdes | 101/101; CG1-01 (a) pasa en producto y cae con S-PROP («Se esperaba un bloqueo y el resultado fue Unchanged»), (b) pasa con y sin S-PROP | 13 clases 341/341; Core non-Legacy 21391, 0 fallos |
| WP-D2 | `8926abe8` (solo pruebas) | por sabotaje: S-REST (las 11 líneas de restauración) → 111 casos, 3 fallos = las 3 nuevas | producto 27+8+17+59, 0 fallos; S-LINE por línea: estado 3, efectivo 3, nombre 3, valor 3, `Design`/`System` 1, error 2, todas por aserción | 4 clases, 0 fallos |
| WP-E2 | `2b3296ce` RED, `2f379fd9` GREEN, `35b96c60` biblioteca | 19 casos, 16 fallos por aserción; 3 controles verdes | 19/19; 141/141 en las clases vecinas del ítem | UI Full 3760, 0 fallos, 48 omitidas; Core non-Legacy 21375, 0 fallos |

**AR-L02-23 b: sabotajes de las filas UI con el ítem presente** (WP-E2, sobre `2f379fd9`; los archivos saboteados son idénticos en
`dedf286e`). Corrida 0: 43/43 verdes. Cada sabotaje retira la protección solo para las holguras y se revierte con `git checkout`; todas
las caídas son por aserción con el ítem presente, y los casos del peralte siguen verdes salvo en S-pfe-todos.

| Sabotaje | Protección | Archivo | Filas que caen |
|---|---|---|---|
| S-bloqueo | pendiente generalizado en las fronteras | `SelectiveEditorViewModel.AllPosts.cs`, `.cs` | LiveText ×2, WithBoth, UpdateAll ×2 |
| S-actualizar | «Actualizar» | `.cs` | LiveText ×2, UpdateAll ×2 |
| S-insertar | «Insertar vista» | `.Insert.cs` | LiveText ×2 |
| S-cabecera | cabecera | `.cs` | LiveText ×2, WithBoth |
| S-modificado | «Modificado» | `.cs` | 12 filas (LiveText, Escape, Descartar, cierre, UpdateAll) |
| S-cierre | cierre | `.cs` | Closing ×2 |
| S-descartar | «Descartar» | `.cs` | Descartar ×2 |
| S-escape | aviso de Escape | `SelectiveEditorView.xaml.cs` | EscapeAfterRetyping ×2 |
| S-escape-total | aviso de Escape y restauración por `TextChanged` | ídem | las dos filas de Escape ×2 |
| S-pfe | `PendingFieldError` | `.Restore.cs` | 20 casos de holgura (Guardar, Reemplazar, Restaurar, Seguridad, biblioteca) |
| S-pfe-abrir-restaurar / S-pfe-confirmar-restaurar | `PendingFieldError` en Restaurar | `.Restore.cs` | Restore ×4 |
| S-pfe-abrir-guardar | `PendingFieldError` al abrir «Guardar en biblioteca» | `.Library.cs` | solo la prueba nueva ×4 |
| S-pfe-todos | `PendingFieldError` para todas las propiedades | `.Restore.cs` | 30 casos, también los del peralte |

`EscapeInTheField` solo cae cuando se retiran los dos avisos por los que el ítem se entera de un Escape; con uno solo, el otro lo cubre.
Ninguna fila tuvo que reforzarse.

Todos los diffs de sabotaje de G1 (WP-X, WP-D2 y WP-E2) están versionados en [I-74-L02-g1-sabotage/](I-74-L02-g1-sabotage/): cada uno
se aplica con `git apply` sobre el cierre del gate, salvo `wpd2-S-LINE.diff`, que concatena una variante por línea (cada una con su
cabecera `### variant`).

## 8. Suites y CI exacta sobre `b9209630` (2026-12-10)

Medición del cierre de la ronda de correcciones, en el worktree de la rama, con el árbol limpio. Las suites terminaron antes del push.

```text
Gate SHA:            b920963030ede5d3f519cad7393ebc29d8315809
Arbol limpio:        SI (0 lineas antes de los builds y despues de UI Full)
SDK resuelto:        8.0.423
Debug UI build:      PASS  0 errores, 0 advertencias (07:50:13Z-07:51:06Z)
Debug Plugin build:  PASS  0 errores (07:51:06Z-07:51:19Z)
Core Full local:     PASS  21026 superadas, 0 fallos, 403 omitidas, 21429 total (07:51:19Z-08:03:35Z, 11 m 28 s de pruebas)
UI Full local:       PASS  3712 superadas, 0 fallos, 48 omitidas, 3760 total (08:03:35Z-08:21:19Z, 17 m 26 s de pruebas)
Push:                origin/architecture/ampliacion-sistema-parametrico-l02 78ab53b9 -> b9209630 (fast-forward; origin/main = 50bac487)
CI exact SHA:        run 48503920694, event push, head_sha b920963030ede5d3f519cad7393ebc29d8315809, conclusion success
  Tests (Domain + Application)            success  08:22:04Z-08:25:39Z
  UI Tests (WPF controls, net8.0-windows) success  08:22:04Z-08:29:04Z
  Build UI (WPF, valida API de Application) success 08:22:04Z-08:23:20Z
  Build Plugin without AutoCAD            success  08:25:41Z-08:27:43Z
```

**Re-revisiones sobre `b9209630`**, en paralelo:
- Coordinator: **ACCEPTED WITH CONDITIONS**, sin hallazgos nuevos. Literal en
  [I-74-L02-coordinator-g1-r2.md](I-74-L02-coordinator-g1-r2.md). Sus condiciones son este registro (cumplido arriba) y que cualquier
  cambio posterior de `src` pase una revisión acotada a su diff.
- Architect (Codex): **CHANGES REQUIRED**, con AR-L02-25 (MAJOR, coste del reconocimiento del rechazo por dominio). Da por resueltos
  AR-L02-21..24 y CG1-01. Literal en [I-74-L02-architect-g1-r2.md](I-74-L02-architect-g1-r2.md).
- La disposición está en las decisiones §18. `b9209630` queda como medición intermedia: AR-L02-25 cambia `src`.

## 9. Corrección de AR-L02-25 (2026-12-10)

WP-E2 sobre `b9209630`, en `D:/l02-we`; integrado con `git merge --no-ff` en `d3491dab`.

| Commit | Contenido |
|---|---|
| `765fbec5` | K del peralte con su guarda tras un Enter rechazado (recomendación del Coordinator en R2) |
| `603871b3` | RED de AR-L02-25: `TellingARefusalOpensNoSessionForEachVariableOutOfTheDomain` |
| `159696f0` | GREEN de AR-L02-25 en `SelectiveLinkedFieldItem.cs` |

- **RED** (filtro de las dos pruebas nuevas): 7 casos, 1 fallo por aserción (la de coste) y 6 K verdes. Contra `b9209630`, 10 de los 11
  gestos medidos superan su presupuesto: «Un Enter rechazado: 561160544 bytes (máximo 140104; una sesión sobre estas opciones asigna
  280208).», unas 2000 sesiones por rechazo.
- **GREEN** (bytes asignados en el hilo con 2000 variables fuera de dominio; una sesión sobre esas opciones asigna 280208):

| Gesto | Bytes |
|---|---|
| Enter rechazado | 2688 |
| Enter rechazado en el control | 1888 |
| Rechazo de la admisión (ViewModel / control) | 152 / 112 |
| Elección directa fuera de dominio | 432 |
| Primer clic fuera de dominio por conjunto de opciones (el índice) | ~1,2 MB |
| Clics siguientes | ~390 |

- Filtros del Worker: AR-L02-21 + K + coste 26/26; vecinas del ítem 148/148; filas de AR-L02-23 b 43/43.
- **Sabotaje de la K del peralte:** S-admision (retira `byTheAdmission`) hace caer por aserción 3 de las 25 filas «AfterARefusedEnter»
  (las dos K por el control y la fila de la ventana de la tolerancia con la guarda): «Expected "No se aplicó el peralte de 4 in…", Actual
  "«3,5» no es un número válido: usa punto d…"». S-admision-y-eleccion (retira también `choice`) hace caer las 4 K que no son control.
  Diffs en [I-74-L02-g1-sabotage/](I-74-L02-g1-sabotage/).
- Suites del Worker sobre `159696f0`: UI Full 3767, 0 fallos, 48 omitidas; Core non-Legacy 21394, 0 fallos, 403 omitidas; builds sin
  errores.
- La sesión vuelve a medir sobre el nuevo cierre (§10).

## 10. Suites y CI exacta sobre `4561e19d` (2026-12-10)

Medición intermedia: la revisión acotada del Architect volvió a pedir cambios en `src` (§11).

```text
Gate SHA:            4561e19d74d71519381873d18e849813cea97813
Arbol limpio:        SI (0 lineas antes de los builds y despues de UI Full)
SDK resuelto:        8.0.423
Debug UI build:      PASS  0 errores, 0 advertencias (08:53:54Z-08:54:49Z)
Debug Plugin build:  PASS  0 errores (08:54:49Z-08:54:59Z)
Core Full local:     PASS  21026 superadas, 0 fallos, 403 omitidas, 21429 total (08:54:59Z-09:04:46Z, 9 m 5 s de pruebas)
UI Full local:       PASS  3719 superadas, 0 fallos, 48 omitidas, 3767 total (09:04:46Z-09:16:53Z, 11 m 49 s de pruebas)
Push:                origin/...-l02 b9209630 -> 4561e19d (fast-forward; origin/main = 50bac487)
CI exact SHA:        run 48512966322, event push, head_sha 4561e19d74d71519381873d18e849813cea97813, conclusion success
  Tests (Domain + Application)            success  09:17:15Z-09:20:25Z
  UI Tests (WPF controls, net8.0-windows) success  09:17:17Z-09:24:46Z
  Build UI (WPF, valida API de Application) success 09:17:15Z-09:18:24Z
  Build Plugin without AutoCAD            success  09:20:28Z-09:22:32Z
```

La prueba de coste por bytes (D-25) pasó también en la máquina de CI.

**Revisiones acotadas a `b9209630..4561e19d`**, en paralelo:
- Coordinator: **ACCEPTED WITH CONDITIONS**, sin hallazgos nuevos; acepta D-24 y D-25. Literal en
  [I-74-L02-coordinator-g1-r3.md](I-74-L02-coordinator-g1-r3.md).
- Architect (Codex): **CHANGES REQUIRED**. AR-L02-25 sigue NO RESUELTO: construir el índice del primer clic hace una búsqueda lineal por
  cada opción rechazada (unas 2.001.000 comparaciones con 2000 opciones). Rechaza D-24 y acepta D-25. Literal en
  [I-74-L02-architect-g1-r3.md](I-74-L02-architect-g1-r3.md).

## 11. Corrección de AR-L02-25, R3 (2026-12-10)

WP-E2 sobre `4561e19d`; integrado con `git merge --no-ff` en `7b71ef85`.

| Commit | Contenido |
|---|---|
| `52a83b1a` | RED: el primer clic de cada conjunto de opciones pasa a tener el mismo presupuesto que cualquier gesto (media sesión, 140104 bytes); guarda de fuente nueva `OnlyTheChoiceOutOfTheDomainOfTheSessionGivesAReasonThatStartsWithLaVariable` |
| `5a6b1c11` | GREEN: `RefusedInTheControl` reconoce el rechazo por dominio por el principio de su motivo y su identidad, sin índice |

- **RED** (filtro de las dos pruebas): 2 casos, 1 fallo por aserción. Contra `4561e19d` los dos primeros clics superan el presupuesto:
  «El primer clic fuera del dominio («Histórica 0»): 1218016 bytes (máximo 140104; …)» y 1202816 bytes con las opciones renombradas. La
  guarda pasa, como corresponde: Application no cambia.
- **GREEN:** coste, guarda y las 25 filas «AfterARefusedEnter»: 27/27; vecinas del ítem 149/149; filas de AR-L02-23 b 43/43.

| Gesto | `4561e19d` | `5a6b1c11` |
|---|---|---|
| Primer clic fuera de dominio | 1218016 bytes | 384 bytes |
| Clics siguientes | ~390 | 384-392 |
| Enter rechazado | 1888-2688 | 1888-2688 |
| Rechazo de la admisión | 112-152 | 112-152 |
| Elección directa fuera de dominio | 432 | 432 |

- **Guarda de fuente.** Localiza la raíz del repo como las guardas de G10 (sube desde `AppContext.BaseDirectory` hasta `RackCad.sln`) y
  lee los `.cs` de `src/RackCad.Application` sin `bin/` ni `obj/`. Afirma que el literal «La variable «» (también escrito como `\u00AB` o
  `\xAB`) aparece una sola vez, en `LinkedPropertyEditSession.OutOfDomainMessage`, y que `OutOfDomainMessage` solo se nombra dentro de
  `TrySelect`. Cae con los dos sabotajes del fuente de la sesión, `wpe2-S-guarda-literal.diff` (otro motivo de `TrySelect` con ese
  principio) y `wpe2-S-guarda-llamada.diff` (otra llamada a `OutOfDomainMessage`), ambos revertidos.
- Suites del Worker sobre `5a6b1c11`: UI Full 3768, 0 fallos, 48 omitidas; Core non-Legacy 21394, 0 fallos, 403 omitidas; builds sin
  errores.
- Límites declarados: el oráculo por bytes no ve una búsqueda que no asigne, pero la forma nueva no busca nada y la guarda fija el supuesto
  en el que se apoya; la guarda sigue el literal y sus escapes, no un prefijo armado por concatenación.

## 12. Suites y CI exacta sobre `6d8863dc` (2026-12-10)

```text
Gate SHA:            6d8863dc341100187172bf4e43374502e12e86d4
Arbol limpio:        SI (0 lineas antes de los builds y despues de UI Full)
SDK resuelto:        8.0.423
Debug UI build:      PASS  0 errores, 0 advertencias (09:45:31Z-09:46:13Z)
Debug Plugin build:  PASS  0 errores (09:46:13Z-09:46:22Z)
Core Full local:     PASS  21026 superadas, 0 fallos, 403 omitidas, 21429 total (09:46:22Z-09:56:57Z, 9 m 58 s de pruebas)
UI Full local:       PASS  3720 superadas, 0 fallos, 48 omitidas, 3768 total (09:56:57Z-10:10:54Z, 13 m 40 s de pruebas)
Push:                origin/...-l02 4561e19d -> 6d8863dc (fast-forward; origin/main = 50bac487)
CI exact SHA:        run 48522344214, event push, head_sha 6d8863dc341100187172bf4e43374502e12e86d4, conclusion success
  Tests (Domain + Application)            success  10:11:16Z-10:15:03Z
  UI Tests (WPF controls, net8.0-windows) success  10:11:16Z-10:18:08Z
  Build UI (WPF, valida API de Application) success 10:11:16Z-10:12:39Z
  Build Plugin without AutoCAD            success  10:15:06Z-10:16:59Z
```

**Revisiones acotadas a `4561e19d..6d8863dc`**, en paralelo:
- Coordinator: **ACCEPTED WITH CONDITIONS**, sin hallazgos. Da AR-L02-25 por resuelto y acepta D-26 y la prueba de coste endurecida.
  Literal en [I-74-L02-coordinator-g1-r4.md](I-74-L02-coordinator-g1-r4.md).
- Architect (Codex): **CHANGES REQUIRED**. Da AR-L02-25 por RESUELTO y abre AR-L02-26 (MINOR): la guarda de fuente no contaba las
  variantes escapadas del prefijo dentro de `LinkedPropertyEditSession.cs`. Literal en
  [I-74-L02-architect-g1-r4.md](I-74-L02-architect-g1-r4.md).

## 13. Corrección de AR-L02-26 (2026-12-10)

WP-E2 sobre `6d8863dc`; `43b9dd26` (solo pruebas, `SelectiveHolguraLinkTests.cs`), integrado con `git merge --no-ff` en `106675c0`.

- Una sola expresión, `StartWritten`, elige los archivos y cuenta y localiza el prefijo dentro de ellos: «La variable «» escrito con el
  carácter o con un escape (`\u00AB`, `\U000000AB` o `\xAB` con hasta dos ceros delante, en mayúsculas o minúsculas). En todo
  `src/RackCad.Application` debe aparecer una sola vez, en `LinkedPropertyEditSession.cs` y dentro de `OutOfDomainMessage`. La
  comprobación de que `OutOfDomainMessage` solo se nombra dentro de `TrySelect` no cambia.
- Sabotajes del fuente de la sesión, filtrados y revertidos:

| Sabotaje | Guarda de `6d8863dc` | Guarda nueva |
|---|---|---|
| ninguno | pasa | pasa |
| `wpe2-S-guarda-literal` | cae | cae («se escribe 2 veces») |
| `wpe2-S-guarda-llamada` | cae | cae («se nombra fuera de TrySelect») |
| `wpe2-S-guarda-escape` (`"La variable \u00AB"` en el rechazo por identidad ausente) | **pasa** (reproduce el hallazgo) | cae («se escribe 2 veces … «La variable \u00AB»») |

- Suites del Worker sobre `43b9dd26`: UI Full 3768, 0 fallos, 48 omitidas; Core non-Legacy 21394, 0 fallos, 403 omitidas; builds sin
  errores.
- Límites declarados: la guarda no ve un prefijo armado por concatenación; un `\xAB` seguido de más dígitos hexadecimales (otro carácter)
  también contaría, lo que solo puede hacerla caer, nunca dejar pasar algo.

## 14. Suites, CI exacta y revisiones R5 sobre `6f249a9c`: G1 cerrado (2026-12-10)

```text
Gate SHA:            6f249a9c2aa042ef8003e50a26844cd1344cea82
Arbol limpio:        SI (0 lineas antes de los builds y despues de UI Full)
SDK resuelto:        8.0.423
Debug UI build:      PASS  0 errores, 0 advertencias (10:35:15Z-10:36:40Z)
Debug Plugin build:  PASS  0 errores (10:36:40Z-10:37:02Z)
Core Full local:     PASS  21026 superadas, 0 fallos, 403 omitidas, 21429 total (10:37:02Z-10:46:41Z, 8 m 33 s de pruebas)
UI Full local:       PASS  3720 superadas, 0 fallos, 48 omitidas, 3768 total (10:46:41Z-10:58:25Z, 11 m 25 s de pruebas)
Push:                origin/...-l02 6d8863dc -> 6f249a9c (fast-forward; origin/main = 50bac487)
CI exact SHA:        run 48530595214, event push, head_sha 6f249a9c2aa042ef8003e50a26844cd1344cea82, conclusion success
  Tests (Domain + Application)            success  10:58:45Z-11:02:07Z
  UI Tests (WPF controls, net8.0-windows) success  10:58:45Z-11:06:50Z
  Build UI (WPF, valida API de Application) success 10:58:45Z-10:59:42Z
  Build Plugin without AutoCAD            success  11:02:09Z-11:04:24Z
```

**Revisiones acotadas a `6d8863dc..6f249a9c`**, en paralelo:
- **Architect (Codex):** **AGREED**.
  - AR-L02-26 RESUELTO y D-26 ACEPTADA.
  - Sin objeciones abiertas sobre G1.
  - Literal en [I-74-L02-architect-g1-r5.md](I-74-L02-architect-g1-r5.md).
- **Coordinator:** **ACCEPTED WITH CONDITIONS**, sin hallazgos.
  - Condiciones:
    1. registrar sobre `6f249a9c` la CI exacta en verde, la UI Full y los builds;
    2. no cambiar `src` antes de ese registro.
  - Literal en [I-74-L02-coordinator-g1-r5.md](I-74-L02-coordinator-g1-r5.md).

**G1: GATE PASS sobre `6f249a9c`.**
- La condición 1 queda cumplida en el bloque de arriba, que repite también Core Full sobre el SHA exacto.
- La condición 2 se cumplió hasta la CI exacta. El único cambio posterior de `src` es la corrección de L02-OVP-01 (§15), que tiene revisión y medición propias.

## 15. L02-OVP-01: hallazgo de la preparación OV, corrección y medición sobre `fb59d858` (2026-12-10)

**Origen.** La sesión encontró el defecto al redactar la guía OV (§17), al buscar en el código el texto del botón «Desvincular».
- **Qué pasaba.** En `6f249a9c`, ese botón tenía fijos, en el único `DataTemplate` de `SelectiveLinkedFieldItem` (`SelectiveEditorView.xaml:134-138`), el nombre de automatización «Desvincular el peralte del poste» y la ayuda «El peralte queda como un número: el valor en vigor, completo.». Las dos holguras lo heredaban.
- **Cómo se trató.** Disposición D-27 (decisiones §22). Lo corrigió WP-E2 sobre `6f249a9c` y se integró con `git merge --no-ff` en `fb59d858`:
  - `fb31d551` (solo pruebas, el RED);
  - `e9772a3b` (solo `src`, el GREEN).

**RED y GREEN**, medidos por la sesión en el worktree `D:/l02-we`, limpio antes y después, con el filtro `FullyQualifiedName~TheButtonDesvincular`:

```text
fb31d551 (12:21:22Z)  Con error: 2, Superado: 1, Total: 3
  TheButtonDesvincularOfALinkedHolguraNamesThatHolgura(key: "clearance", ...) [FAIL]
    Assert.Equal() Failure: Strings differ
    Expected: "Desvincular la holgura vertical"
    Actual:   "Desvincular el peralte del poste"
  TheButtonDesvincularOfALinkedHolguraNamesThatHolgura(key: "tolerance", ...) [FAIL]
    Assert.Equal() Failure: Strings differ
    Expected: "Desvincular la holgura horizontal"
    Actual:   "Desvincular el peralte del poste"
  (el control del peralte, TheButtonDesvincularOfTheLinkedPeralteKeepsItsTextsOfTheLote01, pasa)
e9772a3b (12:19:52Z)  Con error: 0, Superado: 3, Total: 3
fb59d858 (12:20:08Z)  Con error: 0, Superado: 3, Total: 3
```

**Suites y CI exacta sobre `fb59d858`:**

```text
Gate SHA:            fb59d8588d61fcc764f775e21a3234e2e5fcd5a6
Arbol limpio:        SI (0 lineas antes de los builds y despues de UI Full)
SDK resuelto:        8.0.423
Debug UI build:      PASS  0 errores, 0 advertencias (11:55:37Z-11:56:14Z)
Debug Plugin build:  PASS  0 errores (11:56:14Z-11:56:22Z)
Core Full local:     PASS  21026 superadas, 0 fallos, 403 omitidas, 21429 total (11:56:22Z-12:06:26Z, 9 m 27 s de pruebas)
UI Full local:       PASS  3723 superadas, 0 fallos, 48 omitidas, 3771 total (12:06:26Z-12:19:25Z, 12 m 42 s de pruebas)
Push:                origin/...-l02 6f249a9c -> fb59d858 (fast-forward; origin/main = 50bac487)
CI exact SHA:        run 48544412309, event push, head_sha fb59d8588d61fcc764f775e21a3234e2e5fcd5a6, conclusion success
  Tests (Domain + Application)            success  12:19:44Z-12:22:46Z
  UI Tests (WPF controls, net8.0-windows) success  12:19:44Z-12:25:07Z
  Build UI (WPF, valida API de Application) success 12:19:44Z-12:20:42Z
  Build Plugin without AutoCAD            success  12:22:48Z-12:24:50Z
```

**Revisiones acotadas a `6f249a9c..fb59d858`**, en paralelo:
- **Architect (Codex): AGREED.** Da L02-OVP-01 por RESUELTO, sin hallazgos ni objeciones abiertas sobre G1. Literal en
  [I-74-L02-architect-g1-r6.md](I-74-L02-architect-g1-r6.md).
- **Coordinator: ACCEPTED WITH CONDITIONS**, sin hallazgos. Literal en [I-74-L02-coordinator-g1-r6.md](I-74-L02-coordinator-g1-r6.md).
  Registra que en R1-R5 no leyó los literales de la plantilla. Sus condiciones quedan así:

| Condición | Estado |
|---|---|
| 1. El Candidato pasa a `fb59d858`; lo de `6f249a9c` queda como historia | cumplida: §14 (historia) y §16 |
| 2. Builds, UI Full, Core Full sin filtro y CI exacta sobre `fb59d858` | cumplida: bloque de arriba |
| 3. RED y GREEN con salida literal | cumplida: bloque de arriba, medido por la sesión |
| 4. L02-OVP-01 en decisiones y mapa | cumplida: decisiones §22 (D-27) y mapa §11 (C 2, K 1) |
| 5. Ningún cambio más en `src` sin otra revisión acotada | vigente: este commit y los siguientes solo tocan documentos |

**G1 sobre `fb59d858`: GATE PASS**, como extensión del cierre de §14 con este delta.

## 16. READY-01..05 sobre `fb59d858` (2026-12-10)

Clasificación T4: `MEASURED`. Candidato propuesto: `fb59d8588d61fcc764f775e21a3234e2e5fcd5a6`, la punta de producto, publicada sola.
`FINAL_CANDIDATE_SHA` se declara cuando estén acreditados READY-01..09.

| ID | Estado | Prueba |
|---|---|---|
| READY-01 | OK | Alcance de V3 completo: holguras paramétricas en la ventana, dominio, extensión de la guarda del medio frente, compatibilidad, diagnósticos y etiquetas, protección del valor pendiente y X-L02-1 (mapa §§1-11; decisiones §§16-22). Sin diferimientos nuevos: fondo de tarima y larguero de piso quedaron fuera del alcance (Lote 03) por decisión del Owner previa al Freeze. Sin A-n |
| READY-02 | OK | G1 cerrado sobre `6f249a9c` (§14) y extendido a `fb59d858` (§15). Decisiones, mapa, sabotajes, guía de variables, FOUNDATIONS e ideas futuras, versionados (AR-L02-24 en `094f9ed5`) |
| READY-03 | OK | AR-L02-21..26 y L02-OVP-01, resueltos. Sin discrepancia A ni decisión material u Owner pendiente |
| READY-04 | OK | Fetch a las 12:25:27Z: `origin/main` = `50bac487`, ancestro de `fb59d858`. `merge-tree` limpio y sin rebase. Largueros sigue en `e05c21cf` |
| READY-05 | OK | Focales de §§6-15 en verde. Core Full, UI Full, builds y CI del SHA exacto en §15 |

**Alcance del diff de producto** (`git diff --name-only 50bac487 fb59d858 -- src`), todo dentro de la allowlist de V3 §14:
- 21 archivos: 10 en `Application/ProjectVariables`, 4 en `Application/VentanaRackCad` y 7 en `UI/VentanaRackCad`.
- `LinkedPropertyDomains.cs` y `SelectiveLinkedPropertyLabels.cs` son nuevos.
- `SelectiveEditorView.xaml` solo cambia en la plantilla del ítem (D-27).
- Sin cambios en el Plugin (L-08), en `RackCad.UI/Systems/` ni en `RackCad.UI/Controls/`: el editor clásico no cambia.
- `Domain`, `RackCadWindowViewModel.UpdateAll.cs`, `.Library.cs`, `.Safety.cs` y `RackCadWindowViewModel.Utilities.cs` tampoco cambian.

**Asignación OV** (V3 §16, READY-08):
- OV-01..OV-08 siguen asignadas a I-74-L02. No se retira ni se reasigna ninguna.
- Responsable: el Owner, con el DLL de §17.1.

## 17. Guía OV-01..OV-08 (2026-12-10)

Clasificación T4: `MEASURED` sobre el código del Candidato, por lectura. La guía no se ejecutó: la sesión no opera AutoCAD.
- **Matriz:** [V3 §16](../../initiatives/I-74-L02-proposal-v3.md). Además se ejecuta el checklist de §§5-7 de la [guía manual](../../guias/validacion-manual-autocad.md).
- **Origen de los textos:** cada texto entre comillas sale del código del Candidato. Los marcados «base» salen de `50bac487`, leídos con `git show`.
- **Ejecución y veredicto:** son del Owner.
- **Fuentes:** las de cada texto están en §17.6.

### 17.1. Identidad de los DLL

```text
Candidato (Partes B y C), construido en el worktree desacoplado D:\i74-l02-ov en fb59d858, arbol limpio antes y despues
DLL para NETLOAD:      D:\i74-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
InformationalVersion:  1.0.0+fb59d8588d61fcc764f775e21a3234e2e5fcd5a6   (RackCad.Application, Domain y UI: la misma)
Tamaño:                501760 bytes (escrito 2026-12-10 06:22:34 -06:00)
SHA-256:               561DCF0287C5079240B4CE39CF6078748B2D871ABF4135EDF6821623DD80BF0C
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json)  525149 bytes
                       SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1

Base (solo Parte A, fabricacion del DWG legacy de OV-08), worktree D:\main-dll en 50bac487 (= origin/main), arbol limpio
DLL para NETLOAD:      D:\main-dll\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
InformationalVersion:  1.0.0+50bac487665e1ab00b82ea2f6fcbe1f0984ef03f
Tamaño:                501760 bytes (escrito 2026-12-09 22:18:35 -06:00)
SHA-256:               1C3AB653E79A9B19D8789FFCE5BCE11CA346FD384D02DC5AA6AAA529475565CD

AutoCAD abierto al medir: uno (pid 29512) con el DLL de la base cargado desde D:\main-dll; ninguno con el del Candidato
```

**Orden de las partes.** Un mismo AutoCAD no puede tener cargados los dos DLL. Entre la Parte A y la Parte B, AutoCAD se cierra del todo.
1. **Parte A**, con el DLL de la base: se fabrica el DWG legacy de OV-08 (§17.5, fila OV-08).
2. **Parte B**, con el DLL del Candidato: OV-01..OV-07, en ese orden, en un mismo dibujo nuevo (§§17.2-17.5).
3. **Parte C**, en el mismo AutoCAD de la Parte B: OV-08, sobre el DWG de la Parte A.

### 17.2. Preparación de la Parte B (una sola vez)

1. Cierra cualquier AutoCAD abierto. Abre AutoCAD 2025 con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. Ejecuta `NETLOAD` y elige el DLL del Candidato del bloque anterior.
3. `RACKCAD` abre la ventana. `RACKVARIABLES` (alias `RVA`) abre su sección «Variables».
4. En «Variables», pulsa «Nueva variable». Escribe `HOLG` en «Nombre» y `3` en «Valor o fórmula». Pulsa «Actualizar».

### 17.3. Dónde están las holguras y cómo se usa su campo

**Dónde.**
- Abre el rack con «Editar aquí»: elige el rack en la lista de la ventana y pulsa «Editar aquí» junto a «Este rack es Selectivo. Puedes editarlo aquí, con el editor nuevo, sin bloquear AutoCAD. RACKEDITAR sigue siendo el editor clásico.».
- El editor se abre en la pestaña «Matriz». Las holguras están en la pestaña **«Rack»**, grupo «Lo esencial», bloque «Larguero y holguras»: primero «Holgura horizontal», después «Holgura vertical».
- En la misma pestaña, el grupo «Calculado» muestra «Largo del larguero». Su nota dice «Ancho × tarimas + holgura × (tarimas + 1). En cada frente manda el nivel más ancho.».

**Qué muestra el campo de un rack del dibujo.** Bajo la caja salen, en este orden:
- la fuente: «Literal», «Variable de proyecto «HOLG»» o «Fórmula»;
- «En vigor: N in», con tres decimales como máximo;
- el botón «Desvincular», solo si la holgura está vinculada;
- la nota: «A los lados de cada tarima.» (horizontal) o «Sobre cada tarima.» (vertical);
- en rojo, el motivo de un rechazo.

**Vincular a una variable.**
1. Haz clic en la caja, selecciona su texto y escribe `=` y el principio del nombre, por ejemplo `=HO`.
2. En la lista que se abre, elige la variable con el ratón, o con la flecha abajo y Enter, siempre después de la última tecla.
3. Bajo la caja aparece «Variable de proyecto «HOLG»» y «En vigor: N in».
- Escribir el nombre completo de una sola palabra (`=HOLG`) y pulsar Enter también vincula.
- Escribir un nombre de varias palabras y pulsar Enter sin elegir en la lista no vincula: «Elige una variable de la lista: el texto solo filtra, no la resuelve.».

**Fórmula.** Escribe, por ejemplo, `=HOLG*2` y pulsa Enter directamente, sin la flecha (la flecha elegiría la variable sola). La caja queda en `=HOLG * 2` y debajo dice «Fórmula».

**Literal.** Escribe un número con punto decimal y pulsa Enter.

**Lo que no se confirma.**
- Un texto escrito y no confirmado deja el editor en «Modificado». «Actualizar» se desactiva, y bajo los botones de la cabecera sale «Holgura horizontal: Confirma el valor con Enter o cancélalo con Escape».
- Un cambio de fuente (de número a `=…` o al revés) **no** se confirma al salir de la caja. Sigue pendiente y bajo la caja sale «Confirma el cambio de fuente con Enter o cancelalo con Escape.».
- **Escape** solo actúa con el foco en la caja: si saliste, haz clic otra vez dentro y pulsa Escape. La caja vuelve a lo último confirmado.

**Desvincular.** El botón deja como literal el valor en vigor completo; la caja lo muestra redondeado a tres decimales. Su ayuda emergente nombra la holgura: «La holgura horizontal queda como un número: el valor en vigor, completo.» (o «La holgura vertical …»). **FAIL:** la ayuda del botón de una holgura habla del peralte (L02-OVP-01, §15).

**Precisión.** Ninguna pantalla muestra más de tres decimales. Lo guardado se comprueba con el estado «Limpio»/«Modificado» del editor, que compara el valor exacto.

### 17.4. Reglas de orden de la Parte B

1. **Antes de cambiar una variable, cierra los editores** de los racks que la usan con «Cerrar el editor». Después vuelve a abrirlos con «Editar aquí».
   - Con un editor modificado que usa la variable, «Actualizar» de «Variables» se bloquea: «Antes, escribe o descarta el borrador de …».
   - Un editor limpio que se queda abierto queda marcado «El dibujo cambió desde que se leyó (corrió una orden en AutoCAD).», y «Variables» añade «… muestra lo que había antes: pulsa en él «Volver a leer del dibujo».».
2. **«Variables» solo lee el dibujo al abrirse por primera vez y tras su propia escritura.** Después de escribir racks desde un editor, pulsa «Más…» › «Volver a leer del dibujo» antes de mirar o cambiar una variable.
3. **«Limpio»/«Modificado» compara con lo último leído del dibujo o enviado desde ese editor.** Para comparar con el dibujo, cierra el editor y vuelve a abrirlo.
4. **Insertar un Selectivo nuevo `X`** (OV-01, OV-04, OV-07 y Parte A):
   1. «Nuevo» › «Selectivo en esta ventana».
   2. Escribe `X` en «Nombre del rack» y pulsa Tab.
   3. «Insertar en el dibujo…» › «Insertar con N vistas». AutoCAD pide un punto por vista.
   4. «Cerrar el editor».
   Lleva los valores por defecto: tarimas de 42 in, 2 tarimas por nivel, holgura horizontal 4 in y vertical 6 in. Con ellos, «Largo del larguero» es 96 in.
5. **`RACKEDITAR`** es el editor clásico. A «Selecciona un rack para editar: » elige una vista del rack. La línea de órdenes avisa «RackCad: este editor es Legacy (sin funciones nuevas ni arreglos). La edicion soportada esta en la ventana RACKCAD.».
   - Las holguras están en «Tolerancias y medidas»: «Horizontal (in)» y «Holgura vertical (in)». Debajo hay dos líneas de estado.
   - «Cerrar» sale sin guardar; «Actualizar» guarda.
   - El clásico llama a la horizontal «Tolerancia horizontal». No ha cambiado y no es el FAIL de OV-06, que mira solo la página «Variables».

### 17.5. Las pruebas

Racks de la Parte B: `A` y `B` (OV-01), `C` (OV-04) y `D` (OV-07). Variables: `HOLG` (preparación) y `MEDIDA` (OV-06).
- **En OV-03, `HOLG` no baja de 3.** Desde OV-02, la holgura vertical de `B` es `=HOLG - 3`. Por debajo de 3 saldría negativa, y el rechazo sería del dominio, no del medio frente.
- En OV-03 y OV-08, `R` y `X` se leen en pantalla. Dependen del poste y del larguero del catálogo; no son datos que se midan.

| OV | Pasos | Resultado esperado |
|---|---|---|
| OV-01 | (1) Inserta dos Selectivos nuevos, `A` y `B` (§17.4, regla 4). (2) Abre `A` con «Editar aquí», pestaña «Rack». Vincula «Holgura horizontal» a `HOLG` (§17.3). En «Holgura vertical» escribe `=HOLG*2` y Enter. Pulsa «Actualizar», espera «Limpio» y pulsa «Cerrar el editor». (3) Abre `B`, vincula su «Holgura horizontal» a `HOLG`, pulsa «Actualizar» y cierra el editor. (4) «Variables» › «Más…» › «Volver a leer del dibujo». Elige `HOLG`, pon `3.5` en «Valor o fórmula» y pulsa «Actualizar». (5) Abre `A` y mira «Rack»; ciérralo. Abre `B` y haz lo mismo. (6) `RACKBOMTOTAL` | (2) Horizontal: «Variable de proyecto «HOLG»», «En vigor: 3 in». Vertical: caja `=HOLG * 2`, «Fórmula», «En vigor: 6 in». «Largo del larguero»: «93 in». (3) Horizontal de `B`: «En vigor: 3 in»; «Limpio». (4) «Variables escritas en el dibujo: 1 cambio; se redibujaron …» nombra a `A` y a `B` y termina en «Un «U» en AutoCAD lo deshace todo.». (5) `A`: horizontal «En vigor: 3.5 in», vertical «En vigor: 7 in», «Largo del larguero» «94.5 in». `B`: horizontal «En vigor: 3.5 in», «Largo del larguero» «94.5 in»; su vertical sigue «Literal», 6 in. Las vistas de los dos están redibujadas con el larguero nuevo. (6) El BOM lista los largueros de `A` y `B` con el mismo largo que el dibujo. **FAIL:** solo se redibuja uno, o la vertical de `A` sigue en 6 in |
| OV-02 | (1) Cierra los editores. «Variables» › «Más…» › «Volver a leer del dibujo». Pon `HOLG` = `3` y pulsa «Actualizar». (2) Abre `B`, pestaña «Rack». En «Holgura vertical» escribe `=HOLG-3` y Enter. Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) «Variables» › «Más…» › «Volver a leer del dibujo». (4) `RACKEDITAR`, elige una vista de `B`. Mira «Tolerancias y medidas» y las dos líneas de estado. Pulsa «Cerrar» sin guardar | (2) Caja `=HOLG - 3`, «Fórmula», «En vigor: 0 in», sin texto rojo. «Actualizar» escribe y el editor queda «Limpio». **FAIL:** «La fórmula no da una holgura vertical válida: debe ser un número mayor o igual que cero.» u «Holgura vertical: debe ser un número mayor o igual que cero.». (3) «Referencias rotas» no aparece, o no nombra a `B`. (4) La ventana clásica se abre; en la línea de órdenes solo sale el aviso Legacy. La línea de estado empieza por «Holgura vertical · formula:», da `= 0` y sigue con «· el literal de este rack queda congelado en …». **FAIL:** la ventana no se abre y la línea de órdenes da otro motivo |
| OV-03 | **Medio frente sensible en `A`.** (1) Cierra los editores. «Variables» › «Más…» › «Volver a leer del dibujo». Pon `HOLG` = `4` y pulsa «Actualizar». (2) Abre `A`; se abre en «Matriz». Pulsa la cabecera de columna «F1». En el inspector, bajo «Medio frente», pulsa «Partir el frente». Anota la `R` de «(resto) ≈ R in» (tramo 2, marcado «Se calcula») y la `X` de «El «(resto)» descuenta lo que ocupa cada poste intermedio: ≈ X in …». En «Longitud (in)» del tramo 1 escribe `R − 1` (si R = 92.5, escribe `91.5`). Pulsa «Aplicar tramos» y después «Actualizar». Espera «Limpio» y cierra el editor. **(a) Desde Variables.** (3) «Variables»: pon `HOLG` = `3` y pulsa «Actualizar». **(a) Desde «Actualizar todo».** (4) Sin descartar ese borrador y con todos los editores cerrados, pulsa «Actualizar todo (1)» en la cabecera de la ventana. Pulsa «Entendido». (5) En «Variables», pulsa «Descartar». Después «Más…» › «Volver a leer del dibujo». **(b) En el campo.** (6) Abre `A`, pestaña «Rack». En «Holgura horizontal», selecciona el texto, escribe `3` y pulsa Enter. Después pulsa Escape, con el foco en la caja, y cierra el editor. **(c) Un cambio válido y Deshacer.** (7) «Variables»: pon `HOLG` = `3.75` y pulsa «Actualizar». No abras ningún rack. (8) Haz clic una vez en el área de dibujo de AutoCAD, escribe `U` con el teclado y pulsa Enter. (9) «Variables» › «Más…» › «Volver a leer del dibujo». Abre `A` | (2) Tras escribir, el tramo 2 dice «(resto) ≈ 1 in» y «Aplicar tramos» está activo. Tras «Actualizar», «Limpio». (3) Mensaje en rojo: «No se escribió nada: El rack <identificador> (A) no admite el cambio de variables: con la holgura horizontal que le daría, el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: los tramos suman <R − 1> in y el poste intermedio ocupa ≈ <X> in; el frente mide ≈ 93 in y no queda resto para el último tramo. No se escribió nada: ajusta antes sus tramos.». El borrador de la página conserva `HOLG` = 3. **FAIL:** «Variables escritas en el dibujo: …». (4) «No se escribió nada: falló «Variables». El rack … ajusta antes sus tramos.». En la lista, la fila de «Variables» dice «No se pudo escribir» con el mismo motivo. (5) `HOLG` vuelve a 4: no se escribió nada. (6) Bajo la caja, en rojo: «No se aplicó la holgura horizontal de 3 in: el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: los tramos suman <R − 1> in y el poste intermedio ocupa ≈ <X> in; el frente mide ≈ 93 in y no queda resto para el último tramo. Ajusta antes sus tramos en «Matriz» (inspector del frente).». La fuente sigue «Variable de proyecto «HOLG»» y «Actualizar» está inactivo. Escape devuelve `=HOLG` y «Limpio». **FAIL:** «Literal» o «En vigor: 3 in». (7) «Variables escritas en el dibujo: 1 cambio; …». (9) `HOLG` vale 4. En `A`: horizontal «En vigor: 4 in» y «Largo del larguero» «96 in». En «Matriz», F1 mantiene «(resto) ≈ 1 in». Las vistas de `A` y `B` vuelven al larguero de 96 in. **FAIL:** `HOLG` = 3.75 o un larguero de 95.25 in |
| OV-04 | (1) Inserta un Selectivo nuevo `C` (§17.4, regla 4). Ábrelo con «Editar aquí»: el estado es «Limpio». Pestaña «Rack»: «Holgura horizontal» vale `4`, «Literal». (2) Haz clic en su caja, selecciona el texto y escribe `=HOLG`. No pulses Enter ni elijas en la lista. (3) Mira «Actualizar» y el texto bajo los botones de la cabecera. (4) Pulsa «Más» › «Guardar en biblioteca…». (5) Pulsa «Restaurar layout…». (6) Haz clic dentro de la caja, donde sigue `=HOLG`, y pulsa Escape. (7) Vuelve a escribir `=HOLG` sin confirmar y pulsa «Descartar». (8) Vuelve a escribir `=HOLG` sin confirmar y pulsa «Cerrar el editor»; responde «Descartar y cerrar». No cierres la paleta con su X: solo la oculta. (9) Abre `C` otra vez | (2) Estado «Modificado». (3) «Actualizar» está inactivo y bajo la cabecera sale «Holgura horizontal: Confirma el valor con Enter o cancélalo con Escape». **FAIL:** «Actualizar» activo. Al salir el foco de la caja, bajo ella sale «Confirma el cambio de fuente con Enter o cancelalo con Escape.». (4) «No se puede guardar en la biblioteca: «Holgura horizontal» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.», y no se abre la biblioteca. (5) «No se puede restaurar el layout: «Holgura horizontal» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.», y no se abre su panel. (6) La caja vuelve a `4`, «Literal», sin texto rojo. Estado «Limpio», y bajo la cabecera «Sin cambios que escribir.». (7) «Borrador descartado: se muestra lo último que se leyó del dibujo o se escribió en él desde este editor.»; la caja vale `4` y el estado es «Limpio». (8) Antes de cerrar pregunta «El borrador tiene cambios que no están en el dibujo. Si cierras el editor, se pierden. ¿Descartarlos y cerrar?», con «Descartar y cerrar» y «Cancelar». **FAIL:** se cierra sin preguntar. (9) «Holgura horizontal»: `4`, «Literal», «Limpio» |
| OV-05 | (1) Abre `B`, pestaña «Rack». En «Holgura vertical» escribe `=HOLG*1.23456` y Enter. Pulsa «Actualizar» y espera «Limpio». (2) Pulsa «Desvincular» bajo «Holgura vertical». Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) Guarda el dibujo, ciérralo y vuelve a abrirlo. `RACKCAD` y abre `B` con «Editar aquí». (4) En «Holgura vertical» escribe `4.938` y Enter, y mira el estado. Después escribe `4.93824` y Enter. (5) «Insertar vista…». En «Vistas de este rack» marca una vista, por ejemplo la planta. Pulsa «Insertar 1 vista» y da el punto. Cierra el editor y abre `B` otra vez. (6) Cierra el editor. `RACKEDITAR`, elige una vista de `B`, mira las dos líneas de estado y pulsa «Actualizar» sin tocar nada. (7) Abre `B` con «Editar aquí». Escribe `4.93824` en «Holgura vertical» y Enter; después `4.938` y Enter; pulsa «Descartar» | (1) Caja `=HOLG * 1.23456`, «Fórmula», «En vigor: 4.938 in». (2) Caja `4.938`, «Literal», «En vigor: 4.938 in». El dibujo no cambia de medida. (3) Horizontal `=HOLG`, «Variable de proyecto «HOLG»», «En vigor: 4 in»: el vínculo no desvinculado se conserva. Vertical `4.938`, «Literal». Estado «Limpio». (4) `4.938` pasa a «Modificado»: lo guardado no es 4.938. `4.93824` vuelve a «Limpio»: lo guardado es el efectivo completo. (5) La vista nueva aparece; al reabrir, `B` está como en (3). (6) «Tolerancia horizontal · variable: HOLG = 4 · el literal de este rack queda congelado en …» y «Holgura vertical · literal: el valor es de este rack.»; «Actualizar» sin error. (7) `4.93824` deja «Limpio» y `4.938` da «Modificado». **FAIL:** `4.93824` da «Modificado»: RACKEDITAR redondeó el literal |
| OV-06 | (1) Cierra los editores. «Variables» › «Nueva variable»: `MEDIDA`, valor `3`. Pulsa «Actualizar». (2) Abre `C`. Vincula a `MEDIDA`, eligiéndola en la lista, «Peralte del poste», «Holgura horizontal» y «Holgura vertical». Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) «Variables» › «Más…» › «Volver a leer del dibujo». Elige `MEDIDA` y mira «Racks que la usan». Después elige `HOLG`. (4) Con `MEDIDA` elegida, pulsa «Desvincular todos y eliminar…», lee la pregunta y pulsa «Cancelar» | (2) Los tres campos: «Variable de proyecto «MEDIDA»», «En vigor: 3 in». (3) `MEDIDA`: una línea «C · » seguida de «Peralte del poste», «Holgura horizontal» y «Holgura vertical», separadas por comas, en cualquier orden. `HOLG`: «A · Holgura horizontal» y «B · Holgura horizontal» (una fórmula no sale en esta lista). (4) La pregunta nombra «C (peralte del poste, holgura horizontal, holgura vertical)». **FAIL:** «Otra propiedad» o «Tolerancia horizontal» en cualquiera de las dos |
| OV-07 | (1) «Nuevo» › «Selectivo en esta ventana». Escribe `D` en «Nombre del rack». Pestaña «Rack», «Larguero y holguras». (2) En «Holgura horizontal» escribe `=HOLG` y Enter. (3) Escribe `4` y Enter. (4) «Insertar en el dibujo…» › «Insertar con N vistas», con sus puntos. Sin cerrar el editor, mira las holguras. (5) «Cerrar el editor». Abre `D` con «Editar aquí», pestaña «Rack». (6) En «Holgura horizontal» escribe `2,5` y Enter. Después pulsa Escape con el foco en la caja | (1) Las dos holguras son campos de número, sin lista y sin «Literal» ni «En vigor». Sus notas: «A los lados de cada tarima. Se vincula una vez insertado el rack.» y «Sobre cada tarima. Se vincula una vez insertado el rack.». (2) «Holgura horizontal: debe ser un número mayor o igual que cero.»; no se abre ninguna lista. (4) Las notas terminan ahora en «Para vincularlo, ciérralo y vuelve a abrirlo.». (5) Las holguras son vinculables: «Literal», «En vigor: 4 in» y «En vigor: 6 in», y `=` abre la lista. (6) ««2,5» no es un número válido: usa punto decimal.», sin confirmar nada. Escape devuelve `4` y «Limpio». **FAIL:** «En vigor: 2.5 in» o «En vigor: 25 in» |
| OV-08 | **Parte A, con el DLL de la base**, antes de la Parte B. (A1) Cierra AutoCAD. Abre AutoCAD 2025 con un dibujo nuevo en pulgadas y haz `NETLOAD` del DLL de la base. `RACKCAD`. `RACKVARIABLES`: «Nueva variable», `HT` = `4`; pulsa «Actualizar». (A2) Inserta un Selectivo nuevo `L` (§17.4, regla 4). (A3) Abre `L` con «Editar aquí». En «Matriz», pulsa «F1» › «Partir el frente». Escribe en el tramo 1 `R − 1`, como en OV-03 (2), hasta ver «(resto) ≈ 1 in». Pulsa «Aplicar tramos» y «Actualizar», y cierra el editor. (A4) `RACKEDITAR`, elige una vista de `L`. En «Horizontal (in)», selecciona el texto, escribe `=` y elige `HT` en la lista con el ratón. En «Holgura vertical (in)», selecciona el texto, escribe `=HT+1` y pulsa Enter. **Anota** las dos líneas de estado y pulsa «Actualizar». (A5) Guarda el dibujo como `OV08-legado.dwg` y cierra AutoCAD. **Parte C, con el Candidato**, en el AutoCAD de la Parte B: (0) abre `OV08-legado.dwg` y ejecuta `RACKCAD`. (a) Abre `L` con «Editar aquí», pestaña «Rack», y cierra el editor después de mirar. (b) `RACKVARIABLES` › «Más…» › «Volver a leer del dibujo». Pon `HT` = `3` y pulsa «Actualizar». Después pulsa «Descartar» y abre `L`. (c) Cierra el editor. `RACKEDITAR`, elige una vista de `L`, compara las dos líneas de estado con las anotadas en A4 y pulsa «Actualizar» sin tocar nada. Abre `L` con «Editar aquí» | (A4) «Tolerancia horizontal · variable: HT = 4 · el literal de este rack queda congelado en 4.» y una línea «Holgura vertical · formula: …» que da `= 5` y termina en «· el literal de este rack queda congelado en 6.». Tras «Actualizar», la línea de órdenes no muestra ningún error. (a) Horizontal: caja `=HT`, «Variable de proyecto «HT»», «En vigor: 4 in», con «Desvincular». Vertical: caja `=HT + 1`, «Fórmula», «En vigor: 5 in», con «Desvincular». Las dos se pueden editar: `=` abre la lista. Estado «Limpio». **FAIL:** «La gobierna la variable de proyecto «HT»: en esta ventana es de solo lectura.» o «La gobierna una fórmula del dibujo: en esta ventana es de solo lectura.». (b) «No se escribió nada: El rack <identificador> (L) no admite el cambio de variables: con la holgura horizontal que le daría, el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: … no queda resto para el último tramo. No se escribió nada: ajusta antes sus tramos.». Tras «Descartar», `L` sigue con «En vigor: 4 in» y «En vigor: 5 in». **FAIL:** «Variables escritas en el dibujo: …», que es lo que hacía la base. (c) Las líneas de estado son iguales a las de A4, y «Actualizar» no da ningún error. En la ventana, `L` está como en (a) y «Limpio» |

Si un paso no sale como se espera, anota el número de OV y el texto exacto que aparece. No hace falta medir nada más.

### 17.6. Fuentes

Rutas relativas a la raíz del repositorio, en el Candidato `fb59d858` salvo que se diga «base» (`git show 50bac487:<ruta>`).

**Ventana, editor Selectivo y navegación**
- «Editar aquí», «Este rack es Selectivo. Puedes editarlo aquí, …»: `src/RackCad.UI/VentanaRackCad/RackCadWindowView.xaml:555,559`.
- «Nuevo» › «Selectivo en esta ventana»: `RackCadWindowView.xaml:621,627`.
- «Actualizar todo (N)»: `RackCadWindowView.xaml:94`; `src/RackCad.Application/VentanaRackCad/RackCadUpdateAll.cs:633`. «Entendido»: `RackCadWindowView.xaml:399`.
- «Nombre del rack»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorView.xaml:162`.
- «Insertar en el dibujo…» / «Insertar vista…»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.Insert.cs:71`.
- «Insertar con N vistas» / «Insertar N vistas»: `src/RackCad.UI/VentanaRackCad/RackViewInsertPanelViewModel.cs:284-291`. Vistas premarcadas solo en un rack nuevo: `SelectiveEditorViewModel.Ins.cs:136-137`. «Vistas de este rack»: `RackViewInsertPanelView.xaml:76`.
- Botones de la cabecera:
  - «Actualizar», «Descartar», «Restaurar layout…», «Cerrar el editor», «Más», «Guardar en biblioteca…»: `SelectiveEditorView.xaml:184,207,211,214,220,232`;
  - la pregunta de cierre, «Descartar y cerrar»: `SelectiveEditorView.xaml:245,247`;
  - el texto bajo la cabecera: `SelectiveEditorView.xaml:256`.
- Pestañas «Rack» y «Matriz»; grupos «Lo esencial» y «Calculado»: `SelectiveEditorView.xaml:338,341,419,478`. Se abre en «Matriz»: `SelectiveEditorViewModel.cs:719`.
- «Larguero y holguras»: `SelectiveEditorViewModel.cs:646`. Notas «A los lados de cada tarima.», «Sobre cada tarima.»: `SelectiveEditorViewModel.cs:665-666`.
- «Largo del larguero» y su nota: `SelectiveEditorViewModel.cs:2902-2903`; formato «N in»: `:2957-2961`. Fórmula del largo: `src/RackCad.Application/Systems/Selective/SelectiveGeometryResolver.cs:428-433`.
- «Limpio»/«Modificado»: `SelectiveEditorViewModel.cs:891`. «Actualizar» se desactiva con un texto pendiente: `:898,909`. «Sin cambios que escribir.»: `:911`.
- «Borrador descartado: …»: `SelectiveEditorViewModel.cs:1693`; el texto vivo se descarta: `:1687`.
- Valores por defecto: holguras 4 y 6 en `src/RackCad.Domain/Systems/Selective/SelectivePalletDesign.cs:29,32`.

**Campo vinculable**
- Plantilla del ítem:
  - ayuda de la caja: `SelectiveEditorView.xaml:126`;
  - «En vigor: {0}»: `:132`;
  - «Desvincular», con su nombre y su ayuda por propiedad: `:134-138`, enlazados a `UnlinkName`/`UnlinkToolTip` de `SelectiveLinkedFieldItem.cs:130-140`;
  - nota y error: `:139-142`.
- «Literal», «Fórmula», «Variable de proyecto «…»»: `src/RackCad.UI/VentanaRackCad/SelectiveLinkedFieldItem.cs:97-100`. «N in» con tres decimales: `:108`.
- «<Título>: » + motivo pendiente: `SelectiveLinkedFieldItem.cs:155`. Primer pendiente bajo la cabecera: `SelectiveEditorViewModel.AllPosts.cs:157`; `SelectiveEditorViewModel.cs:909`.
- «Confirma el valor con Enter o cancélalo con Escape»: `src/RackCad.Application/ProjectVariables/LinkedPropertyEditSession.cs:580`. «Confirma el cambio de fuente con Enter o cancelalo con Escape.»: `:578`.
- «Elige una variable de la lista: el texto solo filtra, no la resuelve.»: `LinkedPropertyEditSession.cs:362`.
- ««2,5» no es un número válido: usa punto decimal.»: `SelectiveLinkedFieldItem.cs:411`.
- Escape restaura lo confirmado: `src/RackCad.UI/Controls/LinkedPropertyEditor.cs:294-297`.
- Formato `=HOLG * 2` / `=HOLG - 3`: `src/RackCad.Application/Expressions/ExpressionFormatter.cs:166`.
- Rack nuevo, solo literal:
  - nota «… Se vincula una vez insertado el rack.» / «… Para vincularlo, ciérralo y vuelve a abrirlo.»: `SelectiveEditorViewModel.AllPosts.cs:136`;
  - campo de número y su error «Holgura horizontal: debe ser un número mayor o igual que cero.»: `SelectiveEditorViewModel.cs:2993-3016`.
- «La gobierna … : en esta ventana es de solo lectura.»: `src/RackCad.Application/VentanaRackCad/SelectiveDraftEditor.cs:298-301`.
- Dominio ≥ 0 de las holguras, > 0 del peralte: `src/RackCad.Application/ProjectVariables/LinkedPropertyDomains.cs`. Texto «<Título>: debe ser un número mayor o igual que cero.»: `SelectiveDraftEditor.AllPosts.cs:235-237`.
- «La fórmula no da una holgura vertical válida: …»: `SelectiveLinkedFieldItem.cs:366-373`.

**Fronteras de escritura (OV-04)**
- «No se puede restaurar el layout» + «: «<Etiqueta>» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.Restore.cs:330,348`.
- «No se puede guardar en la biblioteca»: `SelectiveEditorViewModel.Library.cs:82`.
- Pulsar un botón no confirma el campo vinculable: `SelectiveEditorView.xaml.cs:285-289`.

**Medio frente (OV-03, OV-08)**
- «Medio frente», «Longitud (in)», «Con largueros», «Se calcula», «Partir el frente», «Aplicar tramos»: `SelectiveEditorView.xaml:790,886-889,938,942`. Cabecera «F1»: `SelectiveEditorViewModel.cs:486`.
- Semilla de dos tramos (tramo 1 escrito con largueros, tramo 2 calculado): `SelectiveEditorViewModel.cs:1403-1412`.
- «(resto) ≈ N in»: `SelectiveEditorViewModel.Ins.cs:401`. «El «(resto)» descuenta lo que ocupa cada poste intermedio: ≈ X in …»: `:303`.
- Regla de cabida (resto = largo − tramos escritos − (N−1)·2·(troquel + inicio) > 0): `src/RackCad.Application/Systems/Selective/SelectiveMedioFrente.cs:107-121`.
- La receta coincide con las pruebas:
  - `tests/RackCad.Tests/Workspace/SelectiveLinkedHolguraDraftTests.cs:255-290`: cabe con 2.0, no con 1.5, cabe con 1.9; dos tarimas, 1.5 in menos de larguero;
  - `tests/RackCad.UI.Tests/Workspace/SelectiveHalfFrontInsTests.cs:27-61`: «(resto)» y nota del poste.
- Rechazo en el campo, «No se aplicó la holgura horizontal de … in: …»: `src/RackCad.Application/VentanaRackCad/SelectiveSplitFitGuard.cs:212-226`. Causa: `:110`; «el medio frente de F1 dejaría de caber»: `:312`. El ítem lo muestra tal cual: `SelectiveLinkedFieldItem.cs:342`.
- «No cabe: los tramos suman … no queda resto para el último tramo.»: `src/RackCad.Application/VentanaRackCad/SelectiveSegmentFit.cs:144-147`.
- Rechazo de propagación, «El rack … no admite el cambio de variables: … No se escribió nada: ajusta antes sus tramos.»: `SelectiveSplitFitGuard.cs:250-256`. Lo llama `src/RackCad.Application/ProjectVariables/RegistryCommit.cs:470`, desde `src/RackCad.Plugin/ProjectVariableMutationExecutor.cs:285-291`.
- Prefijo «No se escribió nada: » de «Variables»: `src/RackCad.Plugin/VentanaRackCad/RackCadVariablesDoorCommands.cs:101-102`. La página conserva el borrador: `VariablesPageViewModel.cs:696-697,727`.
- «Actualizar todo»:
  - «No se escribió nada: falló «…». …»: `RackCadUpdateAll.cs:471-472`;
  - fila «No se pudo escribir»: `src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.UpdateAll.cs:361`;
  - nombre «Variables»: `RackCadWindowViewModel.Variables.cs:19`;
  - un rack con borrador que «Variables» redibuja se rechaza antes: `RackCadUpdateAll.cs:421-435`.
- Dominio en la propagación (por qué `HOLG` no baja de 3): `src/RackCad.Application/ProjectVariables/ProjectVariableMutationPreflight.cs:236-247`.

**Página «Variables»**
- «Actualizar», «Descartar», «Más…», «Volver a leer del dibujo»: `src/RackCad.UI/VentanaRackCad/VariablesPageView.xaml:80,82,84,90`.
- «Nueva variable», «Nombre», «Valor o fórmula»: `VariablesPageView.xaml:153,325,331`.
- «Referencias rotas», «Racks que la usan», «Desvincular todos y eliminar…», «Cancelar»: `VariablesPageView.xaml:231,346,368,383`.
- «Variables escritas en el dibujo: … Un «U» en AutoCAD lo deshace todo.»: `src/RackCad.UI/VentanaRackCad/VariablesPageViewModel.cs:718-720`.
- «Antes, escribe o descarta el borrador de …»: `VariablesPageViewModel.cs:361`. Conflicto solo con un editor modificado que usa la variable: `RackCadWindowViewModel.Variables.cs:229-239`.
- «El dibujo cambió desde que se leyó (corrió una orden en AutoCAD).»: `src/RackCad.UI/VentanaRackCad/RackEditorDrawingChange.cs:18`. «… muestra lo que había antes: pulsa en él «Volver a leer del dibujo».»: `RackCadWindowViewModel.Variables.cs:216-217`.
- «nombre · etiquetas»: `VariablesPageViewModel.cs:1101`. Etiquetas, u «Otra propiedad»: `:1159-1164`. Pregunta de «Desvincular todos y eliminar…» en minúsculas: `:520-535`.
- Títulos «Holgura vertical», «Holgura horizontal», «Peralte del poste»: `src/RackCad.Application/ProjectVariables/SelectiveLinkedPropertyLabels.cs:19-23`.
- Solo se listan las referencias directas, no las fórmulas: `src/RackCad.Application/ProjectVariables/ProjectVariableMutationPreflight.cs:833-860`.
- Un valor de variable > 0: `src/RackCad.Application/ProjectVariables/ProjectVariablesBatch.cs:524`.

**RACKEDITAR (sin cambios entre la base y el Candidato: `git diff 50bac487 fb59d858` vacío en `src/RackCad.UI/Systems/Selective/`, `src/RackCad.UI/Controls/` y `src/RackCad.Plugin/RackSelectivoCommands.cs`)**
- «Selecciona un rack para editar: »: `src/RackCad.Plugin/RackMenuCommands.cs:273`. Aviso Legacy: `src/RackCad.Plugin/RackLegacyEditorAdvisory.cs:16`.
- «Tolerancias y medidas», «Horizontal (in)», «Holgura vertical (in)», «Actualizar», «Cerrar»: `src/RackCad.UI/Systems/Selective/RackSelectiveWindow.xaml:168,176,183,428,455`.
- Etiquetas «Holgura vertical» / «Tolerancia horizontal»: `RackSelectiveWindow.xaml.cs:470-471`.
- Líneas de estado «· literal: el valor es de este rack.», «· formula: …» / «· variable: …», «= <efectivo> · el literal de este rack queda congelado en <literal>.»: `RackSelectiveWindow.xaml.cs:3130-3141`.
- **Base: vincular la horizontal a una variable y la vertical a `=HT+1`.**
  - Las dos cajas son el mismo control vinculable, `LinkedPropertyEditor`, con ayuda «… o "=" para gobernarla con una variable de proyecto.»: base `RackSelectiveWindow.xaml:179-189`. La nota dice «Escribe un numero, una variable (=Nombre) o una formula (=A + 2). Enter confirma; Escape cancela.»: base `:200-202`.
  - Mapa de las dos propiedades: base `RackSelectiveWindow.xaml.cs:464-468`.
  - Las dos sesiones reciben el mismo contexto de autoría, con fórmulas: base `:2998-3005` y `:3067-3069`.
  - La orden entrega la proyección con contexto: base `src/RackCad.Plugin/RackSelectivoCommands.cs:84-99`.
  - El guardado reconcilia los estados finales al pulsar «Actualizar»: base `RackSelectivoCommands.cs:168-169`.
  - El reconciliador admite referencia y fórmula en cualquiera de las dos: base `src/RackCad.Application/ProjectVariables/LinkedPropertyReconciler.cs:323,343-350`.
  - `BindingIntent` no se asigna en la base, así que el vínculo viaja en el guardado y no por otro camino: base `git grep BindingIntent 50bac487 -- src/RackCad.UI`, solo la declaración en `RackSelectiveWindow.xaml.cs:2974`.
  - La base tiene «Nueva variable», «Selectivo en esta ventana», «Partir el frente» y «Aplicar tramos» (Parte A): base `VariablesPageView.xaml`, `RackCadWindowView.xaml:625-627`, `SelectiveEditorView.xaml:938-942`.

## 18. Guía OV-01..OV-08 corregida (conformidad 1) (2026-12-10)

Clasificación T4: `MEASURED` sobre el código del Candidato `fb59d858`, por lectura.
- **Esta guía SUSTITUYE entera a la de §17**, que se conserva porque la evidencia es append-only. Para la Owner Validation vale solo esta.
- **Candidato:** sigue siendo `fb59d858`. Solo cambian documentos.
- **Correcciones aplicadas** (conformidad 1, literales en [Architect](I-74-L02-architect-conf1.md) y [Coordinator](I-74-L02-coordinator-conf1.md)):
  - AR-L02-27 y CC-02: en «Variables» cada dato se confirma con Enter antes de «Actualizar»; «Más…» alterna su panel, y «Volver a leer» se espera hasta que termine (§18.4, reglas 2 y 3).
  - AR-L02-28: OV-02 comprueba el dibujo con «Separación N2 → N3»; OV-03 (c) comprueba el cambio válido antes de `U`.
  - AR-L02-29: OV-08 (a) cancela con Escape lo tecleado para ver la lista antes de cerrar.
  - AR-L02-30 y CC-01: OV-06 (4) admite cualquier orden de las tres etiquetas.
  - AR-L02-31: la precisión de tres decimales se acota al literal y al efectivo; la cita del «Actualizar» clásico de la base se corrige.
  - CC-03: OV-03 (4) lee el resultado antes de «Entendido». CC-04: OV-03 (3) vuelve a leer antes de cambiar `HOLG`.
  - CC-05: dos citas de fuentes. CC-06: pestaña de OV-06 (2) y nombre del dibujo en OV-05 (3).
- **Matriz:** [V3 §16](../../initiatives/I-74-L02-proposal-v3.md). Además se ejecuta el checklist de §§5-7 de la [guía manual](../../guias/validacion-manual-autocad.md).
- **Ejecución y veredicto:** del Owner. Las fuentes de cada texto, en §18.6.

### 18.1. Identidad de los DLL

```text
Candidato (Partes B y C), construido en el worktree desacoplado D:\i74-l02-ov en fb59d858, arbol limpio antes y despues
DLL para NETLOAD:      D:\i74-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
InformationalVersion:  1.0.0+fb59d8588d61fcc764f775e21a3234e2e5fcd5a6   (RackCad.Application, Domain y UI: la misma)
Tamaño:                501760 bytes (escrito 2026-12-10 06:22:34 -06:00)
SHA-256:               561DCF0287C5079240B4CE39CF6078748B2D871ABF4135EDF6821623DD80BF0C
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json)  525149 bytes
                       SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1

Base (solo Parte A, fabricacion del DWG legacy de OV-08), worktree D:\main-dll en 50bac487 (= origin/main), arbol limpio
DLL para NETLOAD:      D:\main-dll\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
InformationalVersion:  1.0.0+50bac487665e1ab00b82ea2f6fcbe1f0984ef03f
Tamaño:                501760 bytes (escrito 2026-12-09 22:18:35 -06:00)
SHA-256:               1C3AB653E79A9B19D8789FFCE5BCE11CA346FD384D02DC5AA6AAA529475565CD

AutoCAD abierto al medir: uno (pid 29512) con el DLL de la base cargado desde D:\main-dll; ninguno con el del Candidato
```

**Orden de las partes.** Un mismo AutoCAD no puede tener cargados los dos DLL. Entre la Parte A y la Parte B, AutoCAD se cierra del todo.
1. **Parte A**, con el DLL de la base: se fabrica el DWG legacy de OV-08 (§18.5, fila OV-08).
2. **Parte B**, con el DLL del Candidato: OV-01..OV-07, en ese orden, en un mismo dibujo nuevo (§§18.2-18.5).
3. **Parte C**, en el mismo AutoCAD de la Parte B: OV-08, sobre el DWG de la Parte A.

### 18.2. Preparación de la Parte B (una sola vez)

1. Cierra cualquier AutoCAD abierto. Abre AutoCAD 2025 con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. Ejecuta `NETLOAD` y elige el DLL del Candidato del bloque anterior.
3. `RACKCAD` abre la ventana. `RACKVARIABLES` (alias `RVA`) abre su sección «Variables».
4. En «Variables», pulsa «Nueva variable». Escribe `HOLG` en «Nombre», haz clic en «Valor o fórmula», escribe `3` y pulsa Enter. Pulsa «Actualizar».

### 18.3. Dónde están las holguras y cómo se usa su campo

**Dónde.**
- Abre el rack con «Editar aquí»: elige el rack en la lista de la ventana y pulsa «Editar aquí» junto a «Este rack es Selectivo. Puedes editarlo aquí, con el editor nuevo, sin bloquear AutoCAD. RACKEDITAR sigue siendo el editor clásico.».
- El editor se abre en la pestaña «Matriz». Las holguras están en la pestaña **«Rack»**, grupo «Lo esencial», bloque «Larguero y holguras»: primero «Holgura horizontal», después «Holgura vertical».
- En la misma pestaña, el grupo «Calculado» muestra «Largo del larguero». Su nota dice «Ancho × tarimas + holgura × (tarimas + 1). En cada frente manda el nivel más ancho.».

**Qué muestra el campo de un rack del dibujo.** Bajo la caja salen, en este orden:
- la fuente: «Literal», «Variable de proyecto «HOLG»» o «Fórmula»;
- «En vigor: N in», con tres decimales como máximo;
- el botón «Desvincular», solo si la holgura está vinculada;
- la nota: «A los lados de cada tarima.» (horizontal) o «Sobre cada tarima.» (vertical);
- en rojo, el motivo de un rechazo.

**Vincular a una variable.**
1. Haz clic en la caja, selecciona su texto y escribe `=` y el principio del nombre, por ejemplo `=HO`.
2. En la lista que se abre, elige la variable con el ratón, o con la flecha abajo y Enter, siempre después de la última tecla.
3. Bajo la caja aparece «Variable de proyecto «HOLG»» y «En vigor: N in».
- Escribir el nombre completo de una sola palabra (`=HOLG`) y pulsar Enter también vincula.
- Escribir un nombre de varias palabras y pulsar Enter sin elegir en la lista no vincula: «Elige una variable de la lista: el texto solo filtra, no la resuelve.».

**Fórmula.** Escribe, por ejemplo, `=HOLG*2` y pulsa Enter directamente, sin la flecha (la flecha elegiría la variable sola). La caja queda en `=HOLG * 2` y debajo dice «Fórmula».

**Literal.** Escribe un número con punto decimal y pulsa Enter.

**Lo que no se confirma.**
- Un texto escrito y no confirmado deja el editor en «Modificado». «Actualizar» se desactiva, y bajo los botones de la cabecera sale «Holgura horizontal: Confirma el valor con Enter o cancélalo con Escape».
- Un cambio de fuente (de número a `=…` o al revés) **no** se confirma al salir de la caja. Sigue pendiente y bajo la caja sale «Confirma el cambio de fuente con Enter o cancelalo con Escape.».
- **Escape** solo actúa con el foco en la caja: si saliste, haz clic otra vez dentro y pulsa Escape. La caja vuelve a lo último confirmado.

**Desvincular.** El botón deja como literal el valor en vigor completo; la caja lo muestra redondeado a tres decimales. Su ayuda emergente nombra la holgura: «La holgura horizontal queda como un número: el valor en vigor, completo.» (o «La holgura vertical …»). **FAIL:** la ayuda del botón de una holgura habla del peralte (L02-OVP-01, §15).

**Precisión.** El literal de la caja y «En vigor» se muestran con tres decimales como máximo; una fórmula conserva sus números como se escribieron (por ejemplo `=HOLG * 1.23456`). Lo guardado se comprueba con el estado «Limpio»/«Modificado» del editor, que compara el valor exacto.

### 18.4. Reglas de orden de la Parte B

1. **Antes de cambiar una variable, cierra los editores** de los racks que la usan con «Cerrar el editor». Después vuelve a abrirlos con «Editar aquí».
   - Con un editor modificado que usa la variable, «Actualizar» de «Variables» se bloquea: «Antes, escribe o descarta el borrador de …».
   - Un editor limpio que se queda abierto queda marcado «El dibujo cambió desde que se leyó (corrió una orden en AutoCAD).», y «Variables» añade «… muestra lo que había antes: pulsa en él «Volver a leer del dibujo».».
2. **«Variables» solo lee el dibujo al abrirse por primera vez y tras su propia escritura.** Después de escribir racks desde un editor, **vuelve a leer** antes de mirar o cambiar una variable:
   - «Volver a leer del dibujo» está en el panel que muestra el botón «Más…». Ese botón **alterna** el panel: si «Volver a leer del dibujo» ya se ve, no pulses «Más…», porque lo ocultaría.
   - Pulsa «Volver a leer del dibujo» y espera a que el botón vuelva a estar activo: entonces la lectura terminó. Solo entonces elige o edita una variable.
   - Con un borrador modificado en la página, el botón está inactivo: primero «Actualizar» o «Descartar».
   - En los pasos, «vuelve a leer» quiere decir esto.
3. **Confirmar en «Variables».** Lo escrito en «Nombre» o en «Valor o fórmula» va al borrador con Enter o al salir de la caja. La página lo dice: «Un número en pulgadas, o «=» y una fórmula. Lo escrito va al borrador al salir del campo o con Enter.». Hasta entonces «Actualizar» sigue inactivo y pulsarlo no hace nada. Por eso cada paso dice «pulsa Enter y después «Actualizar»».
4. **«Limpio»/«Modificado» compara con lo último leído del dibujo o enviado desde ese editor.** Para comparar con el dibujo, cierra el editor y vuelve a abrirlo.
5. **Insertar un Selectivo nuevo `X`** (OV-01, OV-04 y Parte A):
   1. «Nuevo» › «Selectivo en esta ventana».
   2. Escribe `X` en «Nombre del rack» y pulsa Tab.
   3. «Insertar en el dibujo…» › «Insertar con N vistas». AutoCAD pide un punto por vista.
   4. «Cerrar el editor».
   Lleva los valores por defecto: 2 frentes de 4 niveles, tarimas de 42 in de frente y 60 in de alto, 2 tarimas por nivel, holgura horizontal 4 in y vertical 6 in. Con ellos, «Largo del larguero» es 96 in.
6. **`RACKEDITAR`** es el editor clásico. A «Selecciona un rack para editar: » elige una vista del rack. La línea de órdenes avisa «RackCad: este editor es Legacy (sin funciones nuevas ni arreglos). La edicion soportada esta en la ventana RACKCAD.».
   - Las holguras están en «Tolerancias y medidas»: «Horizontal (in)» y «Holgura vertical (in)». Debajo hay dos líneas de estado.
   - «Cerrar» sale sin guardar; «Actualizar» guarda.
   - El clásico llama a la horizontal «Tolerancia horizontal». No ha cambiado y no es el FAIL de OV-06, que mira solo la página «Variables».
7. **Abrir un rack con «Editar aquí» solo lee: no deja nada que deshacer.** Un `U` en AutoCAD después de abrirlo deshace la escritura anterior (OV-03 (c)).

### 18.5. Las pruebas

Racks de la Parte B: `A` y `B` (OV-01), `C` (OV-04) y `D` (OV-07). Variables: `HOLG` (preparación) y `MEDIDA` (OV-06).
- **En OV-03, `HOLG` no baja de 3.** Desde OV-02, la holgura vertical de `B` es `=HOLG - 3`. Por debajo de 3 saldría negativa, y el rechazo sería del dominio, no del medio frente.
- En OV-03 y OV-08, `R` y `X` se leen en pantalla. Dependen del poste y del larguero del catálogo; no son datos que se midan.

| OV | Pasos | Resultado esperado |
|---|---|---|
| OV-01 | (1) Inserta dos Selectivos nuevos, `A` y `B` (§18.4, regla 5). (2) Abre `A` con «Editar aquí», pestaña «Rack». Vincula «Holgura horizontal» a `HOLG` (§18.3). En «Holgura vertical» escribe `=HOLG*2` y Enter. Pulsa «Actualizar», espera «Limpio» y pulsa «Cerrar el editor». (3) Abre `B`, vincula su «Holgura horizontal» a `HOLG`, pulsa «Actualizar» y cierra el editor. (4) «Variables»: vuelve a leer (§18.4, regla 2). Elige `HOLG`, escribe `3.5` en «Valor o fórmula», pulsa Enter y después «Actualizar». (5) Abre `A` y mira «Rack»; ciérralo. Abre `B` y haz lo mismo. (6) `RACKBOMTOTAL` | (2) Horizontal: «Variable de proyecto «HOLG»», «En vigor: 3 in». Vertical: caja `=HOLG * 2`, «Fórmula», «En vigor: 6 in». «Largo del larguero»: «93 in». (3) Horizontal de `B`: «En vigor: 3 in»; «Limpio». (4) «Variables escritas en el dibujo: 1 cambio; se redibujaron …» nombra a `A` y a `B` y termina en «Un «U» en AutoCAD lo deshace todo.». (5) `A`: horizontal «En vigor: 3.5 in», vertical «En vigor: 7 in», «Largo del larguero» «94.5 in». `B`: horizontal «En vigor: 3.5 in», «Largo del larguero» «94.5 in»; su vertical sigue «Literal», 6 in. Las vistas de los dos están redibujadas con el larguero nuevo. (6) El BOM lista los largueros de `A` y `B` con el mismo largo que el dibujo. **FAIL:** solo se redibuja uno, o la vertical de `A` sigue en 6 in |
| OV-02 | (1) Cierra los editores. «Variables»: vuelve a leer. Elige `HOLG`, escribe `3`, pulsa Enter y después «Actualizar». (2) Abre `B`, pestaña «Rack». En el grupo «Calculado», **anota** «Separación N2 → N3» (S). En «Holgura vertical» escribe `=HOLG-3` y Enter, y mira otra vez «Separación N2 → N3». Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) Abre `B` otra vez con «Editar aquí», pestaña «Rack»: es una lectura nueva del dibujo. Mira «Holgura vertical» y «Separación N2 → N3». Mira también una vista frontal de `B` en el dibujo. Cierra el editor. (4) «Variables»: vuelve a leer. (5) `RACKEDITAR`, elige una vista de `B`. Mira «Tolerancias y medidas» y las dos líneas de estado. Pulsa «Cerrar» sin guardar | (2) S es la separación con la vertical de 6 in (con los valores por defecto, «70 in»). Tras Enter: caja `=HOLG - 3`, «Fórmula», «En vigor: 0 in», sin texto rojo, y «Separación N2 → N3» es S − 6 (con los valores por defecto, «64 in»). «Actualizar» escribe y el editor queda «Limpio». **FAIL:** «La fórmula no da una holgura vertical válida: debe ser un número mayor o igual que cero.» u «Holgura vertical: debe ser un número mayor o igual que cero.». (3) Lo leído del dibujo: `=HOLG - 3`, «En vigor: 0 in» y «Separación N2 → N3» = S − 6. En la frontal de `B`, los largueros de N3 y N4 están más abajo que antes: el dibujo usa la holgura 0. **FAIL:** la separación sigue en S. (4) «Referencias rotas» no aparece, o no nombra a `B`. (5) La ventana clásica se abre; en la línea de órdenes solo sale el aviso Legacy. La línea de estado empieza por «Holgura vertical · formula:», da `= 0` y sigue con «· el literal de este rack queda congelado en …». **FAIL:** la ventana no se abre y la línea de órdenes da otro motivo |
| OV-03 | **Medio frente sensible en `A`.** (1) Cierra los editores. «Variables»: vuelve a leer. Elige `HOLG`, escribe `4`, pulsa Enter y después «Actualizar». (2) Abre `A`; se abre en «Matriz». Pulsa la cabecera de columna «F1». En el inspector, bajo «Medio frente», pulsa «Partir el frente». Anota la `R` de «(resto) ≈ R in» (tramo 2, marcado «Se calcula») y la `X` de «El «(resto)» descuenta lo que ocupa cada poste intermedio: ≈ X in …». En «Longitud (in)» del tramo 1 escribe `R − 1` (si R = 92.5, escribe `91.5`). Pulsa «Aplicar tramos» y después «Actualizar». Espera «Limpio» y cierra el editor. **(a) Desde Variables.** (3) «Variables»: vuelve a leer. Elige `HOLG`, escribe `3`, pulsa Enter y después «Actualizar». **(a) Desde «Actualizar todo».** (4) Sin descartar ese borrador y con todos los editores cerrados, pulsa «Actualizar todo (1)» en la cabecera de la ventana. Lee el mensaje y la lista de resultados; después pulsa «Entendido». (5) En «Variables», pulsa «Descartar». Después vuelve a leer. **(b) En el campo.** (6) Abre `A`, pestaña «Rack». En «Holgura horizontal», selecciona el texto, escribe `3` y pulsa Enter. Después pulsa Escape, con el foco en la caja, y cierra el editor. **(c) Un cambio válido y Deshacer.** (7) «Variables»: elige `HOLG`, escribe `3.75`, pulsa Enter y después «Actualizar». (8) **Antes de deshacer, comprueba el dibujo**, solo leyendo (§18.4, regla 7): abre `A` con «Editar aquí», mira en «Rack» «Holgura horizontal» y «Largo del larguero», y en «Matriz» el tramo 2 de F1. Cierra el editor sin tocar nada. No hagas ninguna otra cosa en AutoCAD. (9) Haz clic una vez en el área de dibujo de AutoCAD, escribe `U` con el teclado y pulsa Enter. (10) «Variables»: vuelve a leer y mira `HOLG`. Abre `A` | (2) Tras escribir, el tramo 2 dice «(resto) ≈ 1 in» y «Aplicar tramos» está activo. Tras «Actualizar», «Limpio». (3) Mensaje en rojo: «No se escribió nada: El rack <identificador> (A) no admite el cambio de variables: con la holgura horizontal que le daría, el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: los tramos suman <R − 1> in y el poste intermedio ocupa ≈ <X> in; el frente mide ≈ 93 in y no queda resto para el último tramo. No se escribió nada: ajusta antes sus tramos.». El borrador de la página conserva `HOLG` = 3. **FAIL:** «Variables escritas en el dibujo: …». (4) «No se escribió nada: falló «Variables». El rack … ajusta antes sus tramos.». En la lista, la fila de «Variables» dice «No se pudo escribir» con el mismo motivo. (5) `HOLG` vuelve a 4: no se escribió nada. (6) Bajo la caja, en rojo: «No se aplicó la holgura horizontal de 3 in: el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: los tramos suman <R − 1> in y el poste intermedio ocupa ≈ <X> in; el frente mide ≈ 93 in y no queda resto para el último tramo. Ajusta antes sus tramos en «Matriz» (inspector del frente).». La fuente sigue «Variable de proyecto «HOLG»» y «Actualizar» está inactivo. Escape devuelve `=HOLG` y «Limpio». **FAIL:** «Literal» o «En vigor: 3 in». (7) «Variables escritas en el dibujo: 1 cambio; …», y la página muestra `HOLG` = 3.75. (8) `A`: «En vigor: 3.75 in», «Largo del larguero» «95.25 in» y «(resto) ≈ 0.25 in»: el cambio válido está en el dibujo. **FAIL:** «96 in». (10) `HOLG` vale 4. En `A`: horizontal «En vigor: 4 in» y «Largo del larguero» «96 in». En «Matriz», F1 mantiene «(resto) ≈ 1 in». Las vistas de `A` y `B` vuelven al larguero de 96 in. **FAIL:** `HOLG` = 3.75 o un larguero de 95.25 in |
| OV-04 | (1) Inserta un Selectivo nuevo `C` (§18.4, regla 5). Ábrelo con «Editar aquí»: el estado es «Limpio». Pestaña «Rack»: «Holgura horizontal» vale `4`, «Literal». (2) Haz clic en su caja, selecciona el texto y escribe `=HOLG`. No pulses Enter ni elijas en la lista. (3) Mira «Actualizar» y el texto bajo los botones de la cabecera. (4) Pulsa «Más» › «Guardar en biblioteca…». (5) Pulsa «Restaurar layout…». (6) Haz clic dentro de la caja, donde sigue `=HOLG`, y pulsa Escape. (7) Vuelve a escribir `=HOLG` sin confirmar y pulsa «Descartar». (8) Vuelve a escribir `=HOLG` sin confirmar y pulsa «Cerrar el editor»; responde «Descartar y cerrar». No cierres la paleta con su X: solo la oculta. (9) Abre `C` otra vez | (2) Estado «Modificado». (3) «Actualizar» está inactivo y bajo la cabecera sale «Holgura horizontal: Confirma el valor con Enter o cancélalo con Escape». **FAIL:** «Actualizar» activo. Al salir el foco de la caja, bajo ella sale «Confirma el cambio de fuente con Enter o cancelalo con Escape.». (4) «No se puede guardar en la biblioteca: «Holgura horizontal» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.», y no se abre la biblioteca. (5) «No se puede restaurar el layout: «Holgura horizontal» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.», y no se abre su panel. (6) La caja vuelve a `4`, «Literal», sin texto rojo. Estado «Limpio», y bajo la cabecera «Sin cambios que escribir.». (7) «Borrador descartado: se muestra lo último que se leyó del dibujo o se escribió en él desde este editor.»; la caja vale `4` y el estado es «Limpio». (8) Antes de cerrar pregunta «El borrador tiene cambios que no están en el dibujo. Si cierras el editor, se pierden. ¿Descartarlos y cerrar?», con «Descartar y cerrar» y «Cancelar». **FAIL:** se cierra sin preguntar. (9) «Holgura horizontal»: `4`, «Literal», «Limpio» |
| OV-05 | (1) Abre `B`, pestaña «Rack». En «Holgura vertical» escribe `=HOLG*1.23456` y Enter. Pulsa «Actualizar» y espera «Limpio». (2) Pulsa «Desvincular» bajo «Holgura vertical». Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) Guarda el dibujo (la primera vez pide un nombre, por ejemplo `OV-B.dwg`), ciérralo y vuelve a abrirlo. `RACKCAD` y abre `B` con «Editar aquí». (4) En «Holgura vertical» escribe `4.938` y Enter, y mira el estado. Después escribe `4.93824` y Enter. (5) «Insertar vista…». En «Vistas de este rack» marca una vista, por ejemplo la planta. Pulsa «Insertar 1 vista» y da el punto. Cierra el editor y abre `B` otra vez. (6) Cierra el editor. `RACKEDITAR`, elige una vista de `B`, mira las dos líneas de estado y pulsa «Actualizar» sin tocar nada. (7) Abre `B` con «Editar aquí». Escribe `4.93824` en «Holgura vertical» y Enter; después `4.938` y Enter; pulsa «Descartar» | (1) Caja `=HOLG * 1.23456`, «Fórmula», «En vigor: 4.938 in». (2) Caja `4.938`, «Literal», «En vigor: 4.938 in». El dibujo no cambia de medida. (3) Horizontal `=HOLG`, «Variable de proyecto «HOLG»», «En vigor: 4 in»: el vínculo no desvinculado se conserva. Vertical `4.938`, «Literal». Estado «Limpio». (4) `4.938` pasa a «Modificado»: lo guardado no es 4.938. `4.93824` vuelve a «Limpio»: lo guardado es el efectivo completo. (5) La vista nueva aparece; al reabrir, `B` está como en (3). (6) «Tolerancia horizontal · variable: HOLG = 4 · el literal de este rack queda congelado en …» y «Holgura vertical · literal: el valor es de este rack.»; «Actualizar» sin error. (7) `4.93824` deja «Limpio» y `4.938` da «Modificado». **FAIL:** `4.93824` da «Modificado»: RACKEDITAR redondeó el literal |
| OV-06 | (1) Cierra los editores. «Variables»: vuelve a leer. Pulsa «Nueva variable»: escribe `MEDIDA` en «Nombre», haz clic en «Valor o fórmula», escribe `3` y pulsa Enter. Pulsa «Actualizar». (2) Abre `C`, pestaña «Rack». Vincula a `MEDIDA`, eligiéndola en la lista, «Peralte del poste» (grupo «Peralte de poste»), «Holgura horizontal» y «Holgura vertical». Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) «Variables»: vuelve a leer. Elige `MEDIDA` y mira «Racks que la usan». Después elige `HOLG`. (4) Con `MEDIDA` elegida, pulsa «Desvincular todos y eliminar…», lee la pregunta y pulsa «Cancelar» | (2) Los tres campos: «Variable de proyecto «MEDIDA»», «En vigor: 3 in». (3) `MEDIDA`: una línea «C · » seguida de «Peralte del poste», «Holgura horizontal» y «Holgura vertical», separadas por comas, en cualquier orden. `HOLG`: «A · Holgura horizontal» y «B · Holgura horizontal» (una fórmula no sale en esta lista). (4) La pregunta nombra a `C` y, entre paréntesis, en minúsculas y separadas por comas, «peralte del poste», «holgura horizontal» y «holgura vertical», en cualquier orden. Anota el orden de (3) y de (4). **FAIL:** «Otra propiedad» o «Tolerancia horizontal» en cualquiera de las dos |
| OV-07 | (1) «Nuevo» › «Selectivo en esta ventana». Escribe `D` en «Nombre del rack». Pestaña «Rack», «Larguero y holguras». (2) En «Holgura horizontal» escribe `=HOLG` y Enter. (3) Escribe `4` y Enter. (4) «Insertar en el dibujo…» › «Insertar con N vistas», con sus puntos. Sin cerrar el editor, mira las holguras. (5) «Cerrar el editor». Abre `D` con «Editar aquí», pestaña «Rack». (6) En «Holgura horizontal» escribe `2,5` y Enter. Después pulsa Escape con el foco en la caja | (1) Las dos holguras son campos de número, sin lista y sin «Literal» ni «En vigor». Sus notas: «A los lados de cada tarima. Se vincula una vez insertado el rack.» y «Sobre cada tarima. Se vincula una vez insertado el rack.». (2) «Holgura horizontal: debe ser un número mayor o igual que cero.»; no se abre ninguna lista. (4) Las notas terminan ahora en «Para vincularlo, ciérralo y vuelve a abrirlo.». (5) Las holguras son vinculables: «Literal», «En vigor: 4 in» y «En vigor: 6 in», y `=` abre la lista. (6) ««2,5» no es un número válido: usa punto decimal.», sin confirmar nada. Escape devuelve `4` y «Limpio». **FAIL:** «En vigor: 2.5 in» o «En vigor: 25 in» |
| OV-08 | **Parte A, con el DLL de la base**, antes de la Parte B. (A1) Cierra AutoCAD. Abre AutoCAD 2025 con un dibujo nuevo en pulgadas y haz `NETLOAD` del DLL de la base. `RACKCAD`. `RACKVARIABLES`: «Nueva variable», escribe `HT` en «Nombre», haz clic en «Valor o fórmula», escribe `4` y pulsa Enter; pulsa «Actualizar». (A2) Inserta un Selectivo nuevo `L` (§18.4, regla 5). (A3) Abre `L` con «Editar aquí». En «Matriz», pulsa «F1» › «Partir el frente». Escribe en el tramo 1 `R − 1`, como en OV-03 (2), hasta ver «(resto) ≈ 1 in». Pulsa «Aplicar tramos» y «Actualizar», y cierra el editor. (A4) `RACKEDITAR`, elige una vista de `L`. En «Horizontal (in)», selecciona el texto, escribe `=` y elige `HT` en la lista con el ratón. En «Holgura vertical (in)», selecciona el texto, escribe `=HT+1` y pulsa Enter. **Anota** las dos líneas de estado y pulsa «Actualizar». (A5) Guarda el dibujo como `OV08-legado.dwg` y cierra AutoCAD. **Parte C, con el Candidato**, en el AutoCAD de la Parte B: (0) abre `OV08-legado.dwg` y ejecuta `RACKCAD`. (a) Abre `L` con «Editar aquí», pestaña «Rack», y mira las dos holguras. En cada una, haz clic en la caja, selecciona su texto y escribe `=`: se abre la lista de variables. Pulsa Escape en esa misma caja, sin hacer clic fuera. Con el estado otra vez en «Limpio», cierra el editor. (b) `RACKVARIABLES`: vuelve a leer. Elige `HT`, escribe `3`, pulsa Enter y después «Actualizar». Después pulsa «Descartar» y abre `L`. (c) Cierra el editor. `RACKEDITAR`, elige una vista de `L`, compara las dos líneas de estado con las anotadas en A4 y pulsa «Actualizar» sin tocar nada. Abre `L` con «Editar aquí» | (A4) «Tolerancia horizontal · variable: HT = 4 · el literal de este rack queda congelado en 4.» y una línea «Holgura vertical · formula: …» que da `= 5` y termina en «· el literal de este rack queda congelado en 6.». Tras «Actualizar», la línea de órdenes no muestra ningún error. (a) Horizontal: caja `=HT`, «Variable de proyecto «HT»», «En vigor: 4 in», con «Desvincular». Vertical: caja `=HT + 1`, «Fórmula», «En vigor: 5 in», con «Desvincular». Las dos se pueden editar: `=` abre la lista. Tras Escape, cada caja vuelve a su texto y el estado es «Limpio». **FAIL:** «La gobierna la variable de proyecto «HT»: en esta ventana es de solo lectura.» o «La gobierna una fórmula del dibujo: en esta ventana es de solo lectura.». (b) «No se escribió nada: El rack <identificador> (L) no admite el cambio de variables: con la holgura horizontal que le daría, el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: … no queda resto para el último tramo. No se escribió nada: ajusta antes sus tramos.». Tras «Descartar», `L` sigue con «En vigor: 4 in» y «En vigor: 5 in». **FAIL:** «Variables escritas en el dibujo: …», que es lo que hacía la base. (c) Las líneas de estado son iguales a las de A4, y «Actualizar» no da ningún error. En la ventana, `L` está como en (a) y «Limpio» |

Si un paso no sale como se espera, anota el número de OV y el texto exacto que aparece. No hace falta medir nada más.

### 18.6. Fuentes

Rutas relativas a la raíz del repositorio, en el Candidato `fb59d858` salvo que se diga «base» (`git show 50bac487:<ruta>`).

**Ventana, editor Selectivo y navegación**
- «Editar aquí», «Este rack es Selectivo. Puedes editarlo aquí, …»: `src/RackCad.UI/VentanaRackCad/RackCadWindowView.xaml:555,559`.
- «Nuevo» › «Selectivo en esta ventana»: `RackCadWindowView.xaml:621,627`.
- «Actualizar todo (N)»: `RackCadWindowView.xaml:94`; `src/RackCad.Application/VentanaRackCad/RackCadUpdateAll.cs:633`. «Entendido»: `RackCadWindowView.xaml:399`; retira la lista de resultados: `RackCadWindowViewModel.UpdateAll.cs:208`.
- «Nombre del rack»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorView.xaml:162`.
- «Insertar en el dibujo…» / «Insertar vista…»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.Insert.cs:71`.
- «Insertar con N vistas» / «Insertar N vistas»: `src/RackCad.UI/VentanaRackCad/RackViewInsertPanelViewModel.cs:284-291`. Vistas premarcadas solo en un rack nuevo: `SelectiveEditorViewModel.Ins.cs:137-138` (comentario) y `OpenInsertPanel`, a continuación. «Vistas de este rack»: `RackViewInsertPanelView.xaml:76`.
- Botones de la cabecera:
  - «Actualizar», «Descartar», «Restaurar layout…», «Cerrar el editor», «Más», «Guardar en biblioteca…»: `SelectiveEditorView.xaml:184,207,211,214,220,232`;
  - la pregunta de cierre, «Descartar y cerrar»: `SelectiveEditorView.xaml:245,247`;
  - el texto bajo la cabecera: `SelectiveEditorView.xaml:256`.
- Pestañas «Rack» y «Matriz»; grupos «Lo esencial» y «Calculado»: `SelectiveEditorView.xaml:338,341,419,478`. Se abre en «Matriz»: `SelectiveEditorViewModel.cs:719`.
- «Larguero y holguras»: `SelectiveEditorViewModel.cs:646`. Notas «A los lados de cada tarima.», «Sobre cada tarima.»: `SelectiveEditorViewModel.cs:665-666`.
- «Largo del larguero» y su nota: `SelectiveEditorViewModel.cs:2902-2903`; formato «N in»: `:2957-2961`. Fórmula del largo: `src/RackCad.Application/Systems/Selective/SelectiveGeometryResolver.cs:428-433`.
- «Limpio»/«Modificado»: `SelectiveEditorViewModel.cs:891`. «Actualizar» se desactiva con un texto pendiente: `:898,909`. «Sin cambios que escribir.»: `:911`.
- «Borrador descartado: …»: `SelectiveEditorViewModel.cs:1693`; el texto vivo se descarta: `:1687`.
- Valores por defecto: holguras 4 y 6 en `src/RackCad.Domain/Systems/Selective/SelectivePalletDesign.cs:29,32`; tarima de 42 × 60 in, 2 por nivel, peralte del larguero 4 in en `src/RackCad.Application/Systems/Selective/SelectiveEditorCell.cs:14-18`; 2 frentes de 4 niveles en `src/RackCad.Application/VentanaRackCad/SelectiveDraftEditor.cs:191`.
- «Separación N2 → N3» y su nota «Alto + holgura, al par, más el peralte; al troquel de 2 in.»: `SelectiveEditorViewModel.cs:2905-2921`. Fórmula: `SelectiveGeometryResolver.cs:446-453`; troquel de 2 in: `src/RackCad.Domain/Systems/Selective/SelectiveRackDefaults.cs:22`. Con 60 in de alto y 4 de peralte: 66 + 4 = 70 in con la vertical 6, y 60 + 4 = 64 in con 0.
- Abrir un Selectivo con «Editar aquí» corre `RACKSELECTIVOABRIR` con `CommandFlags.NoUndoMarker`: `src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorCommands.cs:260`.

**Campo vinculable**
- Plantilla del ítem:
  - ayuda de la caja: `SelectiveEditorView.xaml:126`;
  - «En vigor: {0}»: `:132`;
  - «Desvincular», con su nombre y su ayuda por propiedad: `:134-138`, enlazados a `UnlinkName`/`UnlinkToolTip` de `SelectiveLinkedFieldItem.cs:130-140`;
  - nota y error: `SelectiveEditorView.xaml:139-142`.
- «Literal», «Fórmula», «Variable de proyecto «…»»: `src/RackCad.UI/VentanaRackCad/SelectiveLinkedFieldItem.cs:97-100`. «N in» con tres decimales: `:108`.
- «<Título>: » + motivo pendiente: `SelectiveLinkedFieldItem.cs:155`. Primer pendiente bajo la cabecera: `SelectiveEditorViewModel.AllPosts.cs:157`; `SelectiveEditorViewModel.cs:909`.
- «Confirma el valor con Enter o cancélalo con Escape»: `src/RackCad.Application/ProjectVariables/LinkedPropertyEditSession.cs:580`. «Confirma el cambio de fuente con Enter o cancelalo con Escape.»: `:578`.
- «Elige una variable de la lista: el texto solo filtra, no la resuelve.»: `LinkedPropertyEditSession.cs:362`.
- ««2,5» no es un número válido: usa punto decimal.»: `SelectiveLinkedFieldItem.cs:411`.
- Escape restaura lo confirmado: `src/RackCad.UI/Controls/LinkedPropertyEditor.cs:294-297`.
- Formato `=HOLG * 2` / `=HOLG - 3`: `src/RackCad.Application/Expressions/ExpressionFormatter.cs:166`.
- Rack nuevo, solo literal:
  - nota «… Se vincula una vez insertado el rack.» / «… Para vincularlo, ciérralo y vuelve a abrirlo.»: `SelectiveEditorViewModel.AllPosts.cs:136`;
  - campo de número y su error «Holgura horizontal: debe ser un número mayor o igual que cero.»: `SelectiveEditorViewModel.cs:2993-3016`.
- «La gobierna … : en esta ventana es de solo lectura.»: `src/RackCad.Application/VentanaRackCad/SelectiveDraftEditor.cs:298-301`.
- Dominio ≥ 0 de las holguras, > 0 del peralte: `src/RackCad.Application/ProjectVariables/LinkedPropertyDomains.cs`. Texto «<Título>: debe ser un número mayor o igual que cero.»: `SelectiveDraftEditor.AllPosts.cs:235-237`.
- «La fórmula no da una holgura vertical válida: …»: `SelectiveLinkedFieldItem.cs:366-373`.

**Fronteras de escritura (OV-04)**
- «No se puede restaurar el layout» + «: «<Etiqueta>» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.Restore.cs:330,348`.
- «No se puede guardar en la biblioteca»: `SelectiveEditorViewModel.Library.cs:82`.
- Pulsar un botón no confirma el campo vinculable: `SelectiveEditorView.xaml.cs:285-289`.

**Medio frente (OV-03, OV-08)**
- «Medio frente», «Longitud (in)», «Con largueros», «Se calcula», «Partir el frente», «Aplicar tramos»: `SelectiveEditorView.xaml:790,886-889,938,942`. Cabecera «F1»: `SelectiveEditorViewModel.cs:486`.
- Semilla de dos tramos (tramo 1 escrito con largueros, tramo 2 calculado): `SelectiveEditorViewModel.cs:1403-1412`.
- «(resto) ≈ N in»: `SelectiveEditorViewModel.Ins.cs:401`. «El «(resto)» descuenta lo que ocupa cada poste intermedio: ≈ X in …»: `:303`.
- Regla de cabida (resto = largo − tramos escritos − (N−1)·2·(troquel + inicio) > 0): `src/RackCad.Application/Systems/Selective/SelectiveMedioFrente.cs:107-121`.
- La receta coincide con las pruebas:
  - `tests/RackCad.Tests/Workspace/SelectiveLinkedHolguraDraftTests.cs:255-290`: cabe con 2.0, no con 1.5, cabe con 1.9; dos tarimas, 1.5 in menos de larguero;
  - `tests/RackCad.UI.Tests/Workspace/SelectiveHalfFrontInsTests.cs:27-61`: «(resto)» y nota del poste.
- Rechazo en el campo, «No se aplicó la holgura horizontal de … in: …»: `src/RackCad.Application/VentanaRackCad/SelectiveSplitFitGuard.cs:212-226`. Causa: `:110`; «el medio frente de F1 dejaría de caber»: `:312`. El ítem lo muestra tal cual: `SelectiveLinkedFieldItem.cs:342`.
- «No cabe: los tramos suman … no queda resto para el último tramo.»: `src/RackCad.Application/VentanaRackCad/SelectiveSegmentFit.cs:144-147`.
- Rechazo de propagación, «El rack … no admite el cambio de variables: … No se escribió nada: ajusta antes sus tramos.»: `SelectiveSplitFitGuard.cs:250-256`. Lo llama `src/RackCad.Application/ProjectVariables/RegistryCommit.cs:470`, desde `src/RackCad.Plugin/ProjectVariableMutationExecutor.cs:285-291`.
- Prefijo «No se escribió nada: » de «Variables»: `src/RackCad.Plugin/VentanaRackCad/RackCadVariablesDoorCommands.cs:101-102`. La página conserva el borrador: `VariablesPageViewModel.cs:696-697,727`.
- «Actualizar todo»:
  - «No se escribió nada: falló «…». …»: `RackCadUpdateAll.cs:471-472`;
  - fila «No se pudo escribir»: `src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.UpdateAll.cs:361`;
  - nombre «Variables»: `RackCadWindowViewModel.Variables.cs:19`;
  - un rack con borrador que «Variables» redibuja se rechaza antes: `RackCadUpdateAll.cs:421-435`.
- Dominio en la propagación (por qué `HOLG` no baja de 3): `src/RackCad.Application/ProjectVariables/ProjectVariableMutationPreflight.cs:236-247`.

**Página «Variables»**
- «Actualizar», «Descartar», «Más…», «Volver a leer del dibujo»: `src/RackCad.UI/VentanaRackCad/VariablesPageView.xaml:80,82,84,90`.
- «Más…» alterna el panel: `VariablesPageView.xaml.cs:55-56`. «Volver a leer del dibujo» está inactivo mientras lee o con un borrador modificado: `VariablesPageViewModel.cs:349`.
- Lo escrito va al borrador con Enter o al salir de la caja: `VariablesPageView.xaml.cs:93-105`; la ayuda «Un número en pulgadas, o «=» y una fórmula. Lo escrito va al borrador al salir del campo o con Enter.»: `VariablesPageView.xaml:342`. «Actualizar» exige un borrador modificado: `VariablesPageViewModel.cs:345`.
- «Nueva variable», «Nombre», «Valor o fórmula»: `VariablesPageView.xaml:153,325,331`.
- «Referencias rotas», «Racks que la usan», «Desvincular todos y eliminar…», «Cancelar»: `VariablesPageView.xaml:231,346,368,383`.
- «Variables escritas en el dibujo: … Un «U» en AutoCAD lo deshace todo.»: `src/RackCad.UI/VentanaRackCad/VariablesPageViewModel.cs:718-720`.
- «Antes, escribe o descarta el borrador de …»: `VariablesPageViewModel.cs:361`. Conflicto solo con un editor modificado que usa la variable: `RackCadWindowViewModel.Variables.cs:229-239`.
- «El dibujo cambió desde que se leyó (corrió una orden en AutoCAD).»: `src/RackCad.UI/VentanaRackCad/RackEditorDrawingChange.cs:18`. «… muestra lo que había antes: pulsa en él «Volver a leer del dibujo».»: `RackCadWindowViewModel.Variables.cs:216-217`.
- «nombre · etiquetas»: `VariablesPageViewModel.cs:1101`. Etiquetas, u «Otra propiedad»: `:1159-1164`. Pregunta de «Desvincular todos y eliminar…» en minúsculas: `:520-535`.
- Títulos «Holgura vertical», «Holgura horizontal», «Peralte del poste»: `src/RackCad.Application/ProjectVariables/SelectiveLinkedPropertyLabels.cs:19-23`.
- Solo se listan las referencias directas, no las fórmulas: `src/RackCad.Application/ProjectVariables/ProjectVariableMutationPreflight.cs:833-860`.
- Un valor de variable > 0: `src/RackCad.Application/ProjectVariables/ProjectVariablesBatch.cs:524`.

**RACKEDITAR (sin cambios entre la base y el Candidato: `git diff 50bac487 fb59d858` vacío en `src/RackCad.UI/Systems/Selective/`, `src/RackCad.UI/Controls/` y `src/RackCad.Plugin/RackSelectivoCommands.cs`)**
- «Selecciona un rack para editar: »: `src/RackCad.Plugin/RackMenuCommands.cs:273`. Aviso Legacy: `src/RackCad.Plugin/RackLegacyEditorAdvisory.cs:16`.
- «Tolerancias y medidas», «Horizontal (in)», «Holgura vertical (in)», «Actualizar», «Cerrar»: `src/RackCad.UI/Systems/Selective/RackSelectiveWindow.xaml:168,176,183,428,455`.
- Etiquetas «Holgura vertical» / «Tolerancia horizontal»: `RackSelectiveWindow.xaml.cs:470-471`.
- Líneas de estado «· literal: el valor es de este rack.», «· formula: …» / «· variable: …», «= <efectivo> · el literal de este rack queda congelado en <literal>.»: `RackSelectiveWindow.xaml.cs:3130-3141`.
- **Base: vincular la horizontal a una variable y la vertical a `=HT+1`.**
  - Las dos cajas son el mismo control vinculable, `LinkedPropertyEditor`, con ayuda «… o "=" para gobernarla con una variable de proyecto.»: base `RackSelectiveWindow.xaml:179-189`. La nota dice «Escribe un numero, una variable (=Nombre) o una formula (=A + 2). Enter confirma; Escape cancela.»: base `:200-202`.
  - Mapa de las dos propiedades: base `RackSelectiveWindow.xaml.cs:464-468`.
  - Las dos sesiones reciben el mismo contexto de autoría, con fórmulas: base `:2998-3005` y `:3067-3069`.
  - La orden entrega la proyección con contexto: base `src/RackCad.Plugin/RackSelectivoCommands.cs:84-99`.
  - El guardado reconcilia los estados finales al pulsar «Actualizar»: base `RackSelectivoCommands.cs:311-312` (y al pulsar «Insertar»: `:168-169`).
  - El reconciliador admite referencia y fórmula en cualquiera de las dos: base `src/RackCad.Application/ProjectVariables/LinkedPropertyReconciler.cs:323,343-350`.
  - `BindingIntent` no se asigna en la base, así que el vínculo viaja en el guardado y no por otro camino: base `git grep BindingIntent 50bac487 -- src/RackCad.UI`, solo la declaración en `RackSelectiveWindow.xaml.cs:2974`.
  - La base tiene «Nueva variable», «Selectivo en esta ventana», «Partir el frente» y «Aplicar tramos» (Parte A): base `VariablesPageView.xaml`, `RackCadWindowView.xaml:625-627`, `SelectiveEditorView.xaml:938-942`.

## 19. Guía OV-01..OV-08 corregida (conformidad 2) (2026-12-10)

Clasificación T4: `MEASURED` sobre el código del Candidato `fb59d858`, por lectura.
- **Esta guía SUSTITUYE enteras a las de §17 y §18**, que se conservan porque la evidencia es append-only. Para la Owner Validation vale solo esta.
- **Candidato:** sigue siendo `fb59d858`. Solo cambian documentos.
- **Correcciones sobre §18** (conformidad 2, literales en [Architect](I-74-L02-architect-conf2.md) y [Coordinator](I-74-L02-coordinator-conf2.md)):
  - AR-L02-28 (Architect, ronda 2): el editor lee el diseño guardado, no las vistas. OV-02 y OV-03 (c) comprueban ahora la geometría en las cotas de la frontal, que `A` y `B` llevan con «Cotas» = «Estándar» (§19.4, regla 5). Las cotas se leen en pantalla, sin correr ninguna orden.
  - AR-L02-32: una fórmula conserva el valor de sus números, pero su escritura se normaliza.
  - CC-07: OV-03 (8) y (10) dicen que se pulse «F1» para ver los tramos.
- **Matriz:** [V3 §16](../../initiatives/I-74-L02-proposal-v3.md). Además se ejecuta el checklist de §§5-7 de la [guía manual](../../guias/validacion-manual-autocad.md).
- **Ejecución y veredicto:** del Owner. Las fuentes de cada texto, en §19.6.

### 19.1. Identidad de los DLL

```text
Candidato (Partes B y C), construido en el worktree desacoplado D:\i74-l02-ov en fb59d858, arbol limpio antes y despues
DLL para NETLOAD:      D:\i74-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
InformationalVersion:  1.0.0+fb59d8588d61fcc764f775e21a3234e2e5fcd5a6   (RackCad.Application, Domain y UI: la misma)
Tamaño:                501760 bytes (escrito 2026-12-10 06:22:34 -06:00)
SHA-256:               561DCF0287C5079240B4CE39CF6078748B2D871ABF4135EDF6821623DD80BF0C
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json)  525149 bytes
                       SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1

Base (solo Parte A, fabricacion del DWG legacy de OV-08), worktree D:\main-dll en 50bac487 (= origin/main), arbol limpio
DLL para NETLOAD:      D:\main-dll\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
InformationalVersion:  1.0.0+50bac487665e1ab00b82ea2f6fcbe1f0984ef03f
Tamaño:                501760 bytes (escrito 2026-12-09 22:18:35 -06:00)
SHA-256:               1C3AB653E79A9B19D8789FFCE5BCE11CA346FD384D02DC5AA6AAA529475565CD

AutoCAD abierto al medir: uno (pid 29512) con el DLL de la base cargado desde D:\main-dll; ninguno con el del Candidato
```

**Orden de las partes.** Un mismo AutoCAD no puede tener cargados los dos DLL. Entre la Parte A y la Parte B, AutoCAD se cierra del todo.
1. **Parte A**, con el DLL de la base: se fabrica el DWG legacy de OV-08 (§19.5, fila OV-08).
2. **Parte B**, con el DLL del Candidato: OV-01..OV-07, en ese orden, en un mismo dibujo nuevo (§§19.2-19.5).
3. **Parte C**, en el mismo AutoCAD de la Parte B: OV-08, sobre el DWG de la Parte A.

### 19.2. Preparación de la Parte B (una sola vez)

1. Cierra cualquier AutoCAD abierto. Abre AutoCAD 2025 con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. Ejecuta `NETLOAD` y elige el DLL del Candidato del bloque anterior.
3. `RACKCAD` abre la ventana. `RACKVARIABLES` (alias `RVA`) abre su sección «Variables».
4. En «Variables», pulsa «Nueva variable». Escribe `HOLG` en «Nombre», haz clic en «Valor o fórmula», escribe `3` y pulsa Enter. Pulsa «Actualizar».

### 19.3. Dónde están las holguras y cómo se usa su campo

**Dónde.**
- Abre el rack con «Editar aquí»: elige el rack en la lista de la ventana y pulsa «Editar aquí» junto a «Este rack es Selectivo. Puedes editarlo aquí, con el editor nuevo, sin bloquear AutoCAD. RACKEDITAR sigue siendo el editor clásico.».
- El editor se abre en la pestaña «Matriz». Las holguras están en la pestaña **«Rack»**, grupo «Lo esencial», bloque «Larguero y holguras»: primero «Holgura horizontal», después «Holgura vertical».
- En la misma pestaña, el grupo «Calculado» muestra «Largo del larguero». Su nota dice «Ancho × tarimas + holgura × (tarimas + 1). En cada frente manda el nivel más ancho.».

**Qué muestra el campo de un rack del dibujo.** Bajo la caja salen, en este orden:
- la fuente: «Literal», «Variable de proyecto «HOLG»» o «Fórmula»;
- «En vigor: N in», con tres decimales como máximo;
- el botón «Desvincular», solo si la holgura está vinculada;
- la nota: «A los lados de cada tarima.» (horizontal) o «Sobre cada tarima.» (vertical);
- en rojo, el motivo de un rechazo.

**Vincular a una variable.**
1. Haz clic en la caja, selecciona su texto y escribe `=` y el principio del nombre, por ejemplo `=HO`.
2. En la lista que se abre, elige la variable con el ratón, o con la flecha abajo y Enter, siempre después de la última tecla.
3. Bajo la caja aparece «Variable de proyecto «HOLG»» y «En vigor: N in».
- Escribir el nombre completo de una sola palabra (`=HOLG`) y pulsar Enter también vincula.
- Escribir un nombre de varias palabras y pulsar Enter sin elegir en la lista no vincula: «Elige una variable de la lista: el texto solo filtra, no la resuelve.».

**Fórmula.** Escribe, por ejemplo, `=HOLG*2` y pulsa Enter directamente, sin la flecha (la flecha elegiría la variable sola). La caja queda en `=HOLG * 2` y debajo dice «Fórmula».

**Literal.** Escribe un número con punto decimal y pulsa Enter.

**Lo que no se confirma.**
- Un texto escrito y no confirmado deja el editor en «Modificado». «Actualizar» se desactiva, y bajo los botones de la cabecera sale «Holgura horizontal: Confirma el valor con Enter o cancélalo con Escape».
- Un cambio de fuente (de número a `=…` o al revés) **no** se confirma al salir de la caja. Sigue pendiente y bajo la caja sale «Confirma el cambio de fuente con Enter o cancelalo con Escape.».
- **Escape** solo actúa con el foco en la caja: si saliste, haz clic otra vez dentro y pulsa Escape. La caja vuelve a lo último confirmado.

**Desvincular.** El botón deja como literal el valor en vigor completo; la caja lo muestra redondeado a tres decimales. Su ayuda emergente nombra la holgura: «La holgura horizontal queda como un número: el valor en vigor, completo.» (o «La holgura vertical …»). **FAIL:** la ayuda del botón de una holgura habla del peralte (L02-OVP-01, §15).

**Precisión.** El literal de la caja y «En vigor» se muestran con tres decimales como máximo; una fórmula conserva el valor de sus números, pero su escritura se normaliza (por ejemplo, `=HOLG*1.2300` se muestra `=HOLG * 1.23`). Lo guardado se comprueba con el estado «Limpio»/«Modificado» del editor, que compara el valor exacto.

### 19.4. Reglas de orden de la Parte B

1. **Antes de cambiar una variable, cierra los editores** de los racks que la usan con «Cerrar el editor». Después vuelve a abrirlos con «Editar aquí».
   - Con un editor modificado que usa la variable, «Actualizar» de «Variables» se bloquea: «Antes, escribe o descarta el borrador de …».
   - Un editor limpio que se queda abierto queda marcado «El dibujo cambió desde que se leyó (corrió una orden en AutoCAD).», y «Variables» añade «… muestra lo que había antes: pulsa en él «Volver a leer del dibujo».».
2. **«Variables» solo lee el dibujo al abrirse por primera vez y tras su propia escritura.** Después de escribir racks desde un editor, **vuelve a leer** antes de mirar o cambiar una variable:
   - «Volver a leer del dibujo» está en el panel que muestra el botón «Más…». Ese botón **alterna** el panel: si «Volver a leer del dibujo» ya se ve, no pulses «Más…», porque lo ocultaría.
   - Pulsa «Volver a leer del dibujo» y espera a que el botón vuelva a estar activo: entonces la lectura terminó. Solo entonces elige o edita una variable.
   - Con un borrador modificado en la página, el botón está inactivo: primero «Actualizar» o «Descartar».
   - En los pasos, «vuelve a leer» quiere decir esto.
3. **Confirmar en «Variables».** Lo escrito en «Nombre» o en «Valor o fórmula» va al borrador con Enter o al salir de la caja. La página lo dice: «Un número en pulgadas, o «=» y una fórmula. Lo escrito va al borrador al salir del campo o con Enter.». Hasta entonces «Actualizar» sigue inactivo y pulsarlo no hace nada. Por eso cada paso dice «pulsa Enter y después «Actualizar»».
4. **«Limpio»/«Modificado» compara con lo último leído del dibujo o enviado desde ese editor.** Para comparar con el dibujo, cierra el editor y vuelve a abrirlo.
5. **Insertar un Selectivo nuevo `X`** (OV-01, OV-04 y Parte A):
   1. «Nuevo» › «Selectivo en esta ventana».
   2. Escribe `X` en «Nombre del rack» y pulsa Tab.
   3. «Insertar en el dibujo…» › «Insertar con N vistas». AutoCAD pide un punto por vista.
   4. «Cerrar el editor».
   **Solo para `A` y `B` (OV-01)**, antes del paso 3: en la pestaña «Rack», despliega «Poste y anotaciones» y elige «Estándar» en «Cotas». La frontal llevará, en la fila de cotas de abajo, el largo de corte del larguero de cada frente, y a la izquierda, una cadena vertical con la separación entre niveles. Los números de una cota se leen en pantalla; según el estilo de cota del dibujo pueden salir con ceros de más (por ejemplo, `95.2500`).
   Lleva los valores por defecto: 2 frentes de 4 niveles, tarimas de 42 in de frente y 60 in de alto, 2 tarimas por nivel, holgura horizontal 4 in y vertical 6 in. Con ellos, «Largo del larguero» es 96 in.
6. **`RACKEDITAR`** es el editor clásico. A «Selecciona un rack para editar: » elige una vista del rack. La línea de órdenes avisa «RackCad: este editor es Legacy (sin funciones nuevas ni arreglos). La edicion soportada esta en la ventana RACKCAD.».
   - Las holguras están en «Tolerancias y medidas»: «Horizontal (in)» y «Holgura vertical (in)». Debajo hay dos líneas de estado.
   - «Cerrar» sale sin guardar; «Actualizar» guarda.
   - El clásico llama a la horizontal «Tolerancia horizontal». No ha cambiado y no es el FAIL de OV-06, que mira solo la página «Variables».
7. **Abrir un rack con «Editar aquí» solo lee: no deja nada que deshacer.** Un `U` en AutoCAD después de abrirlo deshace la escritura anterior (OV-03 (c)).

### 19.5. Las pruebas

Racks de la Parte B: `A` y `B` (OV-01), `C` (OV-04) y `D` (OV-07). Variables: `HOLG` (preparación) y `MEDIDA` (OV-06).
- **En OV-03, `HOLG` no baja de 3.** Desde OV-02, la holgura vertical de `B` es `=HOLG - 3`. Por debajo de 3 saldría negativa, y el rechazo sería del dominio, no del medio frente.
- En OV-03 y OV-08, `R` y `X` se leen en pantalla. Dependen del poste y del larguero del catálogo; no son datos que se midan.

| OV | Pasos | Resultado esperado |
|---|---|---|
| OV-01 | (1) Inserta dos Selectivos nuevos, `A` y `B` (§19.4, regla 5). (2) Abre `A` con «Editar aquí», pestaña «Rack». Vincula «Holgura horizontal» a `HOLG` (§19.3). En «Holgura vertical» escribe `=HOLG*2` y Enter. Pulsa «Actualizar», espera «Limpio» y pulsa «Cerrar el editor». (3) Abre `B`, vincula su «Holgura horizontal» a `HOLG`, pulsa «Actualizar» y cierra el editor. (4) «Variables»: vuelve a leer (§19.4, regla 2). Elige `HOLG`, escribe `3.5` en «Valor o fórmula», pulsa Enter y después «Actualizar». (5) Abre `A` y mira «Rack»; ciérralo. Abre `B` y haz lo mismo. (6) `RACKBOMTOTAL` | (2) Horizontal: «Variable de proyecto «HOLG»», «En vigor: 3 in». Vertical: caja `=HOLG * 2`, «Fórmula», «En vigor: 6 in». «Largo del larguero»: «93 in». (3) Horizontal de `B`: «En vigor: 3 in»; «Limpio». (4) «Variables escritas en el dibujo: 1 cambio; se redibujaron …» nombra a `A` y a `B` y termina en «Un «U» en AutoCAD lo deshace todo.». (5) `A`: horizontal «En vigor: 3.5 in», vertical «En vigor: 7 in», «Largo del larguero» «94.5 in». `B`: horizontal «En vigor: 3.5 in», «Largo del larguero» «94.5 in»; su vertical sigue «Literal», 6 in. Las vistas de los dos están redibujadas con el larguero nuevo: en la frontal de cada uno, las cotas de larguero de abajo dicen 94.5. (6) El BOM lista los largueros de `A` y `B` con el mismo largo que el dibujo. **FAIL:** solo se redibuja uno, o la vertical de `A` sigue en 6 in |
| OV-02 | (1) Cierra los editores. «Variables»: vuelve a leer. Elige `HOLG`, escribe `3`, pulsa Enter y después «Actualizar». (2) Antes de tocar nada, en la frontal de `B` en el dibujo, **anota** la cota de N2 → N3 de la cadena vertical de la izquierda (entre el primer y el segundo larguero contando desde el piso). Abre `B`, pestaña «Rack». En el grupo «Calculado», **anota** «Separación N2 → N3» (S): debe coincidir con esa cota. En «Holgura vertical» escribe `=HOLG-3` y Enter, y mira otra vez «Separación N2 → N3». Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) En la frontal de `B` en el dibujo, lee la cadena de cotas vertical de la izquierda: la cota entre el primer y el segundo larguero contando desde el piso (N2 → N3). Después abre `B` otra vez con «Editar aquí», pestaña «Rack»: es una lectura nueva del dibujo. Mira «Holgura vertical» y «Separación N2 → N3». Cierra el editor. (4) «Variables»: vuelve a leer. (5) `RACKEDITAR`, elige una vista de `B`. Mira «Tolerancias y medidas» y las dos líneas de estado. Pulsa «Cerrar» sin guardar | (2) S es la separación con la vertical de 6 in (con los valores por defecto, «70 in»). Tras Enter: caja `=HOLG - 3`, «Fórmula», «En vigor: 0 in», sin texto rojo, y «Separación N2 → N3» es S − 6 (con los valores por defecto, «64 in»). «Actualizar» escribe y el editor queda «Limpio». **FAIL:** «La fórmula no da una holgura vertical válida: debe ser un número mayor o igual que cero.» u «Holgura vertical: debe ser un número mayor o igual que cero.». (3) En la frontal de `B`, la cota de N2 → N3 vale ahora S − 6 (por defecto, 64): la geometría dibujada usa la holgura 0. Lo leído del dibujo en el editor: `=HOLG - 3`, «En vigor: 0 in» y «Separación N2 → N3» = S − 6. **FAIL:** la cota de la frontal sigue en S. (4) «Referencias rotas» no aparece, o no nombra a `B`. (5) La ventana clásica se abre; en la línea de órdenes solo sale el aviso Legacy. La línea de estado empieza por «Holgura vertical · formula:», da `= 0` y sigue con «· el literal de este rack queda congelado en …». **FAIL:** la ventana no se abre y la línea de órdenes da otro motivo |
| OV-03 | **Medio frente sensible en `A`.** (1) Cierra los editores. «Variables»: vuelve a leer. Elige `HOLG`, escribe `4`, pulsa Enter y después «Actualizar». (2) Abre `A`; se abre en «Matriz». Pulsa la cabecera de columna «F1». En el inspector, bajo «Medio frente», pulsa «Partir el frente». Anota la `R` de «(resto) ≈ R in» (tramo 2, marcado «Se calcula») y la `X` de «El «(resto)» descuenta lo que ocupa cada poste intermedio: ≈ X in …». En «Longitud (in)» del tramo 1 escribe `R − 1` (si R = 92.5, escribe `91.5`). Pulsa «Aplicar tramos» y después «Actualizar». Espera «Limpio» y cierra el editor. **(a) Desde Variables.** (3) «Variables»: vuelve a leer. Elige `HOLG`, escribe `3`, pulsa Enter y después «Actualizar». **(a) Desde «Actualizar todo».** (4) Sin descartar ese borrador y con todos los editores cerrados, pulsa «Actualizar todo (1)» en la cabecera de la ventana. Lee el mensaje y la lista de resultados; después pulsa «Entendido». (5) En «Variables», pulsa «Descartar». Después vuelve a leer. **(b) En el campo.** (6) Abre `A`, pestaña «Rack». En «Holgura horizontal», selecciona el texto, escribe `3` y pulsa Enter. Después pulsa Escape, con el foco en la caja, y cierra el editor. **(c) Un cambio válido y Deshacer.** (7) «Variables»: elige `HOLG`, escribe `3.75`, pulsa Enter y después «Actualizar». (8) **Antes de deshacer, comprueba el dibujo**, solo leyendo y sin correr órdenes: en la frontal de `A` y en la de `B`, lee la cota de larguero de F2 en la fila de abajo. Después abre `A` con «Editar aquí» (§19.4, regla 7), mira en «Rack» «Holgura horizontal» y «Largo del larguero», y en «Matriz» pulsa la cabecera de columna «F1» y mira su tramo 2. Cierra el editor sin tocar nada. No hagas ninguna otra cosa en AutoCAD. (9) Haz clic una vez en el área de dibujo de AutoCAD, escribe `U` con el teclado y pulsa Enter. (10) Lee otra vez la cota de larguero de F2 en las frontales de `A` y `B`. «Variables»: vuelve a leer y mira `HOLG`. Abre `A`; en «Matriz», pulsa «F1» | (2) Tras escribir, el tramo 2 dice «(resto) ≈ 1 in» y «Aplicar tramos» está activo. Tras «Actualizar», «Limpio». (3) Mensaje en rojo: «No se escribió nada: El rack <identificador> (A) no admite el cambio de variables: con la holgura horizontal que le daría, el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: los tramos suman <R − 1> in y el poste intermedio ocupa ≈ <X> in; el frente mide ≈ 93 in y no queda resto para el último tramo. No se escribió nada: ajusta antes sus tramos.». El borrador de la página conserva `HOLG` = 3. **FAIL:** «Variables escritas en el dibujo: …». (4) «No se escribió nada: falló «Variables». El rack … ajusta antes sus tramos.». En la lista, la fila de «Variables» dice «No se pudo escribir» con el mismo motivo. (5) `HOLG` vuelve a 4: no se escribió nada. (6) Bajo la caja, en rojo: «No se aplicó la holgura horizontal de 3 in: el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: los tramos suman <R − 1> in y el poste intermedio ocupa ≈ <X> in; el frente mide ≈ 93 in y no queda resto para el último tramo. Ajusta antes sus tramos en «Matriz» (inspector del frente).». La fuente sigue «Variable de proyecto «HOLG»» y «Actualizar» está inactivo. Escape devuelve `=HOLG` y «Limpio». **FAIL:** «Literal» o «En vigor: 3 in». (7) «Variables escritas en el dibujo: 1 cambio; …», y la página muestra `HOLG` = 3.75. (8) En las dos frontales, la cota de larguero de F2 dice 95.25: la geometría tiene el cambio válido. En el editor de `A`: «En vigor: 3.75 in», «Largo del larguero» «95.25 in» y «(resto) ≈ 0.25 in». **FAIL:** una cota sigue en 96. (10) `HOLG` vale 4. En `A`: horizontal «En vigor: 4 in» y «Largo del larguero» «96 in». En «Matriz», F1 mantiene «(resto) ≈ 1 in». Las cotas de larguero de F2 de las frontales de `A` y `B` vuelven a 96. **FAIL:** `HOLG` = 3.75, o una cota o el editor en 95.25 |
| OV-04 | (1) Inserta un Selectivo nuevo `C` (§19.4, regla 5). Ábrelo con «Editar aquí»: el estado es «Limpio». Pestaña «Rack»: «Holgura horizontal» vale `4`, «Literal». (2) Haz clic en su caja, selecciona el texto y escribe `=HOLG`. No pulses Enter ni elijas en la lista. (3) Mira «Actualizar» y el texto bajo los botones de la cabecera. (4) Pulsa «Más» › «Guardar en biblioteca…». (5) Pulsa «Restaurar layout…». (6) Haz clic dentro de la caja, donde sigue `=HOLG`, y pulsa Escape. (7) Vuelve a escribir `=HOLG` sin confirmar y pulsa «Descartar». (8) Vuelve a escribir `=HOLG` sin confirmar y pulsa «Cerrar el editor»; responde «Descartar y cerrar». No cierres la paleta con su X: solo la oculta. (9) Abre `C` otra vez | (2) Estado «Modificado». (3) «Actualizar» está inactivo y bajo la cabecera sale «Holgura horizontal: Confirma el valor con Enter o cancélalo con Escape». **FAIL:** «Actualizar» activo. Al salir el foco de la caja, bajo ella sale «Confirma el cambio de fuente con Enter o cancelalo con Escape.». (4) «No se puede guardar en la biblioteca: «Holgura horizontal» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.», y no se abre la biblioteca. (5) «No se puede restaurar el layout: «Holgura horizontal» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.», y no se abre su panel. (6) La caja vuelve a `4`, «Literal», sin texto rojo. Estado «Limpio», y bajo la cabecera «Sin cambios que escribir.». (7) «Borrador descartado: se muestra lo último que se leyó del dibujo o se escribió en él desde este editor.»; la caja vale `4` y el estado es «Limpio». (8) Antes de cerrar pregunta «El borrador tiene cambios que no están en el dibujo. Si cierras el editor, se pierden. ¿Descartarlos y cerrar?», con «Descartar y cerrar» y «Cancelar». **FAIL:** se cierra sin preguntar. (9) «Holgura horizontal»: `4`, «Literal», «Limpio» |
| OV-05 | (1) Abre `B`, pestaña «Rack». En «Holgura vertical» escribe `=HOLG*1.23456` y Enter. Pulsa «Actualizar» y espera «Limpio». (2) Pulsa «Desvincular» bajo «Holgura vertical». Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) Guarda el dibujo (la primera vez pide un nombre, por ejemplo `OV-B.dwg`), ciérralo y vuelve a abrirlo. `RACKCAD` y abre `B` con «Editar aquí». (4) En «Holgura vertical» escribe `4.938` y Enter, y mira el estado. Después escribe `4.93824` y Enter. (5) «Insertar vista…». En «Vistas de este rack» marca una vista, por ejemplo la planta. Pulsa «Insertar 1 vista» y da el punto. Cierra el editor y abre `B` otra vez. (6) Cierra el editor. `RACKEDITAR`, elige una vista de `B`, mira las dos líneas de estado y pulsa «Actualizar» sin tocar nada. (7) Abre `B` con «Editar aquí». Escribe `4.93824` en «Holgura vertical» y Enter; después `4.938` y Enter; pulsa «Descartar» | (1) Caja `=HOLG * 1.23456`, «Fórmula», «En vigor: 4.938 in». (2) Caja `4.938`, «Literal», «En vigor: 4.938 in». El dibujo no cambia de medida. (3) Horizontal `=HOLG`, «Variable de proyecto «HOLG»», «En vigor: 4 in»: el vínculo no desvinculado se conserva. Vertical `4.938`, «Literal». Estado «Limpio». (4) `4.938` pasa a «Modificado»: lo guardado no es 4.938. `4.93824` vuelve a «Limpio»: lo guardado es el efectivo completo. (5) La vista nueva aparece; al reabrir, `B` está como en (3). (6) «Tolerancia horizontal · variable: HOLG = 4 · el literal de este rack queda congelado en …» y «Holgura vertical · literal: el valor es de este rack.»; «Actualizar» sin error. (7) `4.93824` deja «Limpio» y `4.938` da «Modificado». **FAIL:** `4.93824` da «Modificado»: RACKEDITAR redondeó el literal |
| OV-06 | (1) Cierra los editores. «Variables»: vuelve a leer. Pulsa «Nueva variable»: escribe `MEDIDA` en «Nombre», haz clic en «Valor o fórmula», escribe `3` y pulsa Enter. Pulsa «Actualizar». (2) Abre `C`, pestaña «Rack». Vincula a `MEDIDA`, eligiéndola en la lista, «Peralte del poste» (grupo «Peralte de poste»), «Holgura horizontal» y «Holgura vertical». Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) «Variables»: vuelve a leer. Elige `MEDIDA` y mira «Racks que la usan». Después elige `HOLG`. (4) Con `MEDIDA` elegida, pulsa «Desvincular todos y eliminar…», lee la pregunta y pulsa «Cancelar» | (2) Los tres campos: «Variable de proyecto «MEDIDA»», «En vigor: 3 in». (3) `MEDIDA`: una línea «C · » seguida de «Peralte del poste», «Holgura horizontal» y «Holgura vertical», separadas por comas, en cualquier orden. `HOLG`: «A · Holgura horizontal» y «B · Holgura horizontal» (una fórmula no sale en esta lista). (4) La pregunta nombra a `C` y, entre paréntesis, en minúsculas y separadas por comas, «peralte del poste», «holgura horizontal» y «holgura vertical», en cualquier orden. Anota el orden de (3) y de (4). **FAIL:** «Otra propiedad» o «Tolerancia horizontal» en cualquiera de las dos |
| OV-07 | (1) «Nuevo» › «Selectivo en esta ventana». Escribe `D` en «Nombre del rack». Pestaña «Rack», «Larguero y holguras». (2) En «Holgura horizontal» escribe `=HOLG` y Enter. (3) Escribe `4` y Enter. (4) «Insertar en el dibujo…» › «Insertar con N vistas», con sus puntos. Sin cerrar el editor, mira las holguras. (5) «Cerrar el editor». Abre `D` con «Editar aquí», pestaña «Rack». (6) En «Holgura horizontal» escribe `2,5` y Enter. Después pulsa Escape con el foco en la caja | (1) Las dos holguras son campos de número, sin lista y sin «Literal» ni «En vigor». Sus notas: «A los lados de cada tarima. Se vincula una vez insertado el rack.» y «Sobre cada tarima. Se vincula una vez insertado el rack.». (2) «Holgura horizontal: debe ser un número mayor o igual que cero.»; no se abre ninguna lista. (4) Las notas terminan ahora en «Para vincularlo, ciérralo y vuelve a abrirlo.». (5) Las holguras son vinculables: «Literal», «En vigor: 4 in» y «En vigor: 6 in», y `=` abre la lista. (6) ««2,5» no es un número válido: usa punto decimal.», sin confirmar nada. Escape devuelve `4` y «Limpio». **FAIL:** «En vigor: 2.5 in» o «En vigor: 25 in» |
| OV-08 | **Parte A, con el DLL de la base**, antes de la Parte B. (A1) Cierra AutoCAD. Abre AutoCAD 2025 con un dibujo nuevo en pulgadas y haz `NETLOAD` del DLL de la base. `RACKCAD`. `RACKVARIABLES`: «Nueva variable», escribe `HT` en «Nombre», haz clic en «Valor o fórmula», escribe `4` y pulsa Enter; pulsa «Actualizar». (A2) Inserta un Selectivo nuevo `L` (§19.4, regla 5). (A3) Abre `L` con «Editar aquí». En «Matriz», pulsa «F1» › «Partir el frente». Escribe en el tramo 1 `R − 1`, como en OV-03 (2), hasta ver «(resto) ≈ 1 in». Pulsa «Aplicar tramos» y «Actualizar», y cierra el editor. (A4) `RACKEDITAR`, elige una vista de `L`. En «Horizontal (in)», selecciona el texto, escribe `=` y elige `HT` en la lista con el ratón. En «Holgura vertical (in)», selecciona el texto, escribe `=HT+1` y pulsa Enter. **Anota** las dos líneas de estado y pulsa «Actualizar». (A5) Guarda el dibujo como `OV08-legado.dwg` y cierra AutoCAD. **Parte C, con el Candidato**, en el AutoCAD de la Parte B: (0) abre `OV08-legado.dwg` y ejecuta `RACKCAD`. (a) Abre `L` con «Editar aquí», pestaña «Rack», y mira las dos holguras. En cada una, haz clic en la caja, selecciona su texto y escribe `=`: se abre la lista de variables. Pulsa Escape en esa misma caja, sin hacer clic fuera. Con el estado otra vez en «Limpio», cierra el editor. (b) `RACKVARIABLES`: vuelve a leer. Elige `HT`, escribe `3`, pulsa Enter y después «Actualizar». Después pulsa «Descartar» y abre `L`. (c) Cierra el editor. `RACKEDITAR`, elige una vista de `L`, compara las dos líneas de estado con las anotadas en A4 y pulsa «Actualizar» sin tocar nada. Abre `L` con «Editar aquí» | (A4) «Tolerancia horizontal · variable: HT = 4 · el literal de este rack queda congelado en 4.» y una línea «Holgura vertical · formula: …» que da `= 5` y termina en «· el literal de este rack queda congelado en 6.». Tras «Actualizar», la línea de órdenes no muestra ningún error. (a) Horizontal: caja `=HT`, «Variable de proyecto «HT»», «En vigor: 4 in», con «Desvincular». Vertical: caja `=HT + 1`, «Fórmula», «En vigor: 5 in», con «Desvincular». Las dos se pueden editar: `=` abre la lista. Tras Escape, cada caja vuelve a su texto y el estado es «Limpio». **FAIL:** «La gobierna la variable de proyecto «HT»: en esta ventana es de solo lectura.» o «La gobierna una fórmula del dibujo: en esta ventana es de solo lectura.». (b) «No se escribió nada: El rack <identificador> (L) no admite el cambio de variables: con la holgura horizontal que le daría, el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: … no queda resto para el último tramo. No se escribió nada: ajusta antes sus tramos.». Tras «Descartar», `L` sigue con «En vigor: 4 in» y «En vigor: 5 in». **FAIL:** «Variables escritas en el dibujo: …», que es lo que hacía la base. (c) Las líneas de estado son iguales a las de A4, y «Actualizar» no da ningún error. En la ventana, `L` está como en (a) y «Limpio» |

Si un paso no sale como se espera, anota el número de OV y el texto exacto que aparece. No hace falta medir nada más.

### 19.6. Fuentes

Rutas relativas a la raíz del repositorio, en el Candidato `fb59d858` salvo que se diga «base» (`git show 50bac487:<ruta>`).

**Ventana, editor Selectivo y navegación**
- «Editar aquí», «Este rack es Selectivo. Puedes editarlo aquí, …»: `src/RackCad.UI/VentanaRackCad/RackCadWindowView.xaml:555,559`.
- «Nuevo» › «Selectivo en esta ventana»: `RackCadWindowView.xaml:621,627`.
- «Actualizar todo (N)»: `RackCadWindowView.xaml:94`; `src/RackCad.Application/VentanaRackCad/RackCadUpdateAll.cs:633`. «Entendido»: `RackCadWindowView.xaml:399`; retira la lista de resultados: `RackCadWindowViewModel.UpdateAll.cs:208`.
- «Nombre del rack»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorView.xaml:162`.
- «Insertar en el dibujo…» / «Insertar vista…»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.Insert.cs:71`.
- «Insertar con N vistas» / «Insertar N vistas»: `src/RackCad.UI/VentanaRackCad/RackViewInsertPanelViewModel.cs:284-291`. Vistas premarcadas solo en un rack nuevo: `SelectiveEditorViewModel.Ins.cs:137-138` (comentario) y `OpenInsertPanel`, a continuación. «Vistas de este rack»: `RackViewInsertPanelView.xaml:76`.
- Botones de la cabecera:
  - «Actualizar», «Descartar», «Restaurar layout…», «Cerrar el editor», «Más», «Guardar en biblioteca…»: `SelectiveEditorView.xaml:184,207,211,214,220,232`;
  - la pregunta de cierre, «Descartar y cerrar»: `SelectiveEditorView.xaml:245,247`;
  - el texto bajo la cabecera: `SelectiveEditorView.xaml:256`.
- Pestañas «Rack» y «Matriz»; grupos «Lo esencial» y «Calculado»: `SelectiveEditorView.xaml:338,341,419,478`. Se abre en «Matriz»: `SelectiveEditorViewModel.cs:719`.
- «Larguero y holguras»: `SelectiveEditorViewModel.cs:646`. Notas «A los lados de cada tarima.», «Sobre cada tarima.»: `SelectiveEditorViewModel.cs:665-666`.
- «Largo del larguero» y su nota: `SelectiveEditorViewModel.cs:2902-2903`; formato «N in»: `:2957-2961`. Fórmula del largo: `src/RackCad.Application/Systems/Selective/SelectiveGeometryResolver.cs:428-433`.
- «Limpio»/«Modificado»: `SelectiveEditorViewModel.cs:891`. «Actualizar» se desactiva con un texto pendiente: `:898,909`. «Sin cambios que escribir.»: `:911`.
- «Borrador descartado: …»: `SelectiveEditorViewModel.cs:1693`; el texto vivo se descarta: `:1687`.
- Valores por defecto: holguras 4 y 6 en `src/RackCad.Domain/Systems/Selective/SelectivePalletDesign.cs:29,32`; tarima de 42 × 60 in, 2 por nivel, peralte del larguero 4 in en `src/RackCad.Application/Systems/Selective/SelectiveEditorCell.cs:14-18`; 2 frentes de 4 niveles en `src/RackCad.Application/VentanaRackCad/SelectiveDraftEditor.cs:191`.
- «Poste y anotaciones» (expansor plegado) y su lista: `SelectiveEditorView.xaml:445-453`. «Cotas» y sus opciones «Ninguna», «Mínimo», «Estándar», «Detallado»: `SelectiveEditorViewModel.cs:685-688,2621`; por defecto, sin cotas: `src/RackCad.Domain/Systems/Selective/SelectivePalletDesign.cs:133`.
- Cotas «Estándar» de la frontal: el largo de corte del larguero de cada frente en la fila de abajo y la cadena de separaciones de nivel a la izquierda: `src/RackCad.Application/Systems/Selective/SelectiveDimensions.cs:52-59,93-114`. El redibujo por una variable las rehace: `src/RackCad.Plugin/ProjectVariableMutationExecutor.cs:252-257` → `src/RackCad.Plugin/Systems/Selective/SelectiveFrontalDrawService.cs:42-51` → `src/RackCad.Application/Systems/Selective/SelectiveFrontalBuilder.cs:221`.
- «Separación N2 → N3» y su nota «Alto + holgura, al par, más el peralte; al troquel de 2 in.»: `SelectiveEditorViewModel.cs:2905-2921`. Fórmula: `SelectiveGeometryResolver.cs:446-453`; troquel de 2 in: `src/RackCad.Domain/Systems/Selective/SelectiveRackDefaults.cs:22`. Con 60 in de alto y 4 de peralte: 66 + 4 = 70 in con la vertical 6, y 60 + 4 = 64 in con 0.
- Abrir un Selectivo con «Editar aquí» corre `RACKSELECTIVOABRIR` con `CommandFlags.NoUndoMarker`: `src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorCommands.cs:260`.

**Campo vinculable**
- Plantilla del ítem:
  - ayuda de la caja: `SelectiveEditorView.xaml:126`;
  - «En vigor: {0}»: `:132`;
  - «Desvincular», con su nombre y su ayuda por propiedad: `:134-138`, enlazados a `UnlinkName`/`UnlinkToolTip` de `SelectiveLinkedFieldItem.cs:130-140`;
  - nota y error: `SelectiveEditorView.xaml:139-142`.
- «Literal», «Fórmula», «Variable de proyecto «…»»: `src/RackCad.UI/VentanaRackCad/SelectiveLinkedFieldItem.cs:97-100`. «N in» con tres decimales: `:108`.
- «<Título>: » + motivo pendiente: `SelectiveLinkedFieldItem.cs:155`. Primer pendiente bajo la cabecera: `SelectiveEditorViewModel.AllPosts.cs:157`; `SelectiveEditorViewModel.cs:909`.
- «Confirma el valor con Enter o cancélalo con Escape»: `src/RackCad.Application/ProjectVariables/LinkedPropertyEditSession.cs:580`. «Confirma el cambio de fuente con Enter o cancelalo con Escape.»: `:578`.
- «Elige una variable de la lista: el texto solo filtra, no la resuelve.»: `LinkedPropertyEditSession.cs:362`.
- ««2,5» no es un número válido: usa punto decimal.»: `SelectiveLinkedFieldItem.cs:411`.
- Escape restaura lo confirmado: `src/RackCad.UI/Controls/LinkedPropertyEditor.cs:294-297`.
- Formato `=HOLG * 2` / `=HOLG - 3`: `src/RackCad.Application/Expressions/ExpressionFormatter.cs:166`.
- Rack nuevo, solo literal:
  - nota «… Se vincula una vez insertado el rack.» / «… Para vincularlo, ciérralo y vuelve a abrirlo.»: `SelectiveEditorViewModel.AllPosts.cs:136`;
  - campo de número y su error «Holgura horizontal: debe ser un número mayor o igual que cero.»: `SelectiveEditorViewModel.cs:2993-3016`.
- «La gobierna … : en esta ventana es de solo lectura.»: `src/RackCad.Application/VentanaRackCad/SelectiveDraftEditor.cs:298-301`.
- Dominio ≥ 0 de las holguras, > 0 del peralte: `src/RackCad.Application/ProjectVariables/LinkedPropertyDomains.cs`. Texto «<Título>: debe ser un número mayor o igual que cero.»: `SelectiveDraftEditor.AllPosts.cs:235-237`.
- «La fórmula no da una holgura vertical válida: …»: `SelectiveLinkedFieldItem.cs:366-373`.

**Fronteras de escritura (OV-04)**
- «No se puede restaurar el layout» + «: «<Etiqueta>» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.Restore.cs:330,348`.
- «No se puede guardar en la biblioteca»: `SelectiveEditorViewModel.Library.cs:82`.
- Pulsar un botón no confirma el campo vinculable: `SelectiveEditorView.xaml.cs:285-289`.

**Medio frente (OV-03, OV-08)**
- «Medio frente», «Longitud (in)», «Con largueros», «Se calcula», «Partir el frente», «Aplicar tramos»: `SelectiveEditorView.xaml:790,886-889,938,942`. Cabecera «F1»: `SelectiveEditorViewModel.cs:486`.
- Semilla de dos tramos (tramo 1 escrito con largueros, tramo 2 calculado): `SelectiveEditorViewModel.cs:1403-1412`.
- «(resto) ≈ N in»: `SelectiveEditorViewModel.Ins.cs:401`. «El «(resto)» descuenta lo que ocupa cada poste intermedio: ≈ X in …»: `:303`.
- Regla de cabida (resto = largo − tramos escritos − (N−1)·2·(troquel + inicio) > 0): `src/RackCad.Application/Systems/Selective/SelectiveMedioFrente.cs:107-121`.
- La receta coincide con las pruebas:
  - `tests/RackCad.Tests/Workspace/SelectiveLinkedHolguraDraftTests.cs:255-290`: cabe con 2.0, no con 1.5, cabe con 1.9; dos tarimas, 1.5 in menos de larguero;
  - `tests/RackCad.UI.Tests/Workspace/SelectiveHalfFrontInsTests.cs:27-61`: «(resto)» y nota del poste.
- Rechazo en el campo, «No se aplicó la holgura horizontal de … in: …»: `src/RackCad.Application/VentanaRackCad/SelectiveSplitFitGuard.cs:212-226`. Causa: `:110`; «el medio frente de F1 dejaría de caber»: `:312`. El ítem lo muestra tal cual: `SelectiveLinkedFieldItem.cs:342`.
- «No cabe: los tramos suman … no queda resto para el último tramo.»: `src/RackCad.Application/VentanaRackCad/SelectiveSegmentFit.cs:144-147`.
- Rechazo de propagación, «El rack … no admite el cambio de variables: … No se escribió nada: ajusta antes sus tramos.»: `SelectiveSplitFitGuard.cs:250-256`. Lo llama `src/RackCad.Application/ProjectVariables/RegistryCommit.cs:470`, desde `src/RackCad.Plugin/ProjectVariableMutationExecutor.cs:285-291`.
- Prefijo «No se escribió nada: » de «Variables»: `src/RackCad.Plugin/VentanaRackCad/RackCadVariablesDoorCommands.cs:101-102`. La página conserva el borrador: `VariablesPageViewModel.cs:696-697,727`.
- «Actualizar todo»:
  - «No se escribió nada: falló «…». …»: `RackCadUpdateAll.cs:471-472`;
  - fila «No se pudo escribir»: `src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.UpdateAll.cs:361`;
  - nombre «Variables»: `RackCadWindowViewModel.Variables.cs:19`;
  - un rack con borrador que «Variables» redibuja se rechaza antes: `RackCadUpdateAll.cs:421-435`.
- Dominio en la propagación (por qué `HOLG` no baja de 3): `src/RackCad.Application/ProjectVariables/ProjectVariableMutationPreflight.cs:236-247`.

**Página «Variables»**
- «Actualizar», «Descartar», «Más…», «Volver a leer del dibujo»: `src/RackCad.UI/VentanaRackCad/VariablesPageView.xaml:80,82,84,90`.
- «Más…» alterna el panel: `VariablesPageView.xaml.cs:55-56`. «Volver a leer del dibujo» está inactivo mientras lee o con un borrador modificado: `VariablesPageViewModel.cs:349`.
- Lo escrito va al borrador con Enter o al salir de la caja: `VariablesPageView.xaml.cs:93-105`; la ayuda «Un número en pulgadas, o «=» y una fórmula. Lo escrito va al borrador al salir del campo o con Enter.»: `VariablesPageView.xaml:342`. «Actualizar» exige un borrador modificado: `VariablesPageViewModel.cs:345`.
- «Nueva variable», «Nombre», «Valor o fórmula»: `VariablesPageView.xaml:153,325,331`.
- «Referencias rotas», «Racks que la usan», «Desvincular todos y eliminar…», «Cancelar»: `VariablesPageView.xaml:231,346,368,383`.
- «Variables escritas en el dibujo: … Un «U» en AutoCAD lo deshace todo.»: `src/RackCad.UI/VentanaRackCad/VariablesPageViewModel.cs:718-720`.
- «Antes, escribe o descarta el borrador de …»: `VariablesPageViewModel.cs:361`. Conflicto solo con un editor modificado que usa la variable: `RackCadWindowViewModel.Variables.cs:229-239`.
- «El dibujo cambió desde que se leyó (corrió una orden en AutoCAD).»: `src/RackCad.UI/VentanaRackCad/RackEditorDrawingChange.cs:18`. «… muestra lo que había antes: pulsa en él «Volver a leer del dibujo».»: `RackCadWindowViewModel.Variables.cs:216-217`.
- «nombre · etiquetas»: `VariablesPageViewModel.cs:1101`. Etiquetas, u «Otra propiedad»: `:1159-1164`. Pregunta de «Desvincular todos y eliminar…» en minúsculas: `:520-535`.
- Títulos «Holgura vertical», «Holgura horizontal», «Peralte del poste»: `src/RackCad.Application/ProjectVariables/SelectiveLinkedPropertyLabels.cs:19-23`.
- Solo se listan las referencias directas, no las fórmulas: `src/RackCad.Application/ProjectVariables/ProjectVariableMutationPreflight.cs:833-860`.
- Un valor de variable > 0: `src/RackCad.Application/ProjectVariables/ProjectVariablesBatch.cs:524`.

**RACKEDITAR (sin cambios entre la base y el Candidato: `git diff 50bac487 fb59d858` vacío en `src/RackCad.UI/Systems/Selective/`, `src/RackCad.UI/Controls/` y `src/RackCad.Plugin/RackSelectivoCommands.cs`)**
- «Selecciona un rack para editar: »: `src/RackCad.Plugin/RackMenuCommands.cs:273`. Aviso Legacy: `src/RackCad.Plugin/RackLegacyEditorAdvisory.cs:16`.
- «Tolerancias y medidas», «Horizontal (in)», «Holgura vertical (in)», «Actualizar», «Cerrar»: `src/RackCad.UI/Systems/Selective/RackSelectiveWindow.xaml:168,176,183,428,455`.
- Etiquetas «Holgura vertical» / «Tolerancia horizontal»: `RackSelectiveWindow.xaml.cs:470-471`.
- Líneas de estado «· literal: el valor es de este rack.», «· formula: …» / «· variable: …», «= <efectivo> · el literal de este rack queda congelado en <literal>.»: `RackSelectiveWindow.xaml.cs:3130-3141`.
- **Base: vincular la horizontal a una variable y la vertical a `=HT+1`.**
  - Las dos cajas son el mismo control vinculable, `LinkedPropertyEditor`, con ayuda «… o "=" para gobernarla con una variable de proyecto.»: base `RackSelectiveWindow.xaml:179-189`. La nota dice «Escribe un numero, una variable (=Nombre) o una formula (=A + 2). Enter confirma; Escape cancela.»: base `:200-202`.
  - Mapa de las dos propiedades: base `RackSelectiveWindow.xaml.cs:464-468`.
  - Las dos sesiones reciben el mismo contexto de autoría, con fórmulas: base `:2998-3005` y `:3067-3069`.
  - La orden entrega la proyección con contexto: base `src/RackCad.Plugin/RackSelectivoCommands.cs:84-99`.
  - El guardado reconcilia los estados finales al pulsar «Actualizar»: base `RackSelectivoCommands.cs:311-312` (y al pulsar «Insertar»: `:168-169`).
  - El reconciliador admite referencia y fórmula en cualquiera de las dos: base `src/RackCad.Application/ProjectVariables/LinkedPropertyReconciler.cs:323,343-350`.
  - `BindingIntent` no se asigna en la base, así que el vínculo viaja en el guardado y no por otro camino: base `git grep BindingIntent 50bac487 -- src/RackCad.UI`, solo la declaración en `RackSelectiveWindow.xaml.cs:2974`.
  - La base tiene «Nueva variable», «Selectivo en esta ventana», «Partir el frente» y «Aplicar tramos» (Parte A): base `VariablesPageView.xaml`, `RackCadWindowView.xaml:625-627`, `SelectiveEditorView.xaml:938-942`.

## 20. Guía OV-01..OV-08 corregida (conformidad 3) (2026-12-10)

Clasificación T4: `MEASURED` sobre el código del Candidato `fb59d858`, por lectura.
- **Esta guía SUSTITUYE enteras a las de §§17, 18 y 19**, que se conservan porque la evidencia es append-only. Para la Owner Validation vale solo esta.
- **Candidato:** sigue siendo `fb59d858`. Solo cambian documentos.
- **Correcciones sobre §19** (conformidad 3, literales en [Architect](I-74-L02-architect-conf3.md) y [Coordinator](I-74-L02-coordinator-conf3.md); las dos dieron CONFORMING y las tres son EDITORIAL):
  - CC-08: en AutoCAD, el zoom y el encuadre, también con la rueda, entran en la pila de deshacer (comportamiento de AutoCAD, no medido en esta sesión). En OV-03 (c), entre la escritura y el `U` no se hace zoom ni encuadre, y (10) tiene un `REGEN` de respaldo.
  - CC-09: debajo de la frontal hay dos filas de cotas; la del larguero es la más cercana al rack. El estilo automático usa dos decimales: `95.2500` no puede salir.
  - AR-L02-33: F2 es la segunda cota de esa fila, contando desde la izquierda.
- **Matriz:** [V3 §16](../../initiatives/I-74-L02-proposal-v3.md). Además se ejecuta el checklist de §§5-7 de la [guía manual](../../guias/validacion-manual-autocad.md).
- **Ejecución y veredicto:** del Owner. Las fuentes de cada texto, en §20.6.

### 20.1. Identidad de los DLL

```text
Candidato (Partes B y C), construido en el worktree desacoplado D:\i74-l02-ov en fb59d858, arbol limpio antes y despues
DLL para NETLOAD:      D:\i74-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
InformationalVersion:  1.0.0+fb59d8588d61fcc764f775e21a3234e2e5fcd5a6   (RackCad.Application, Domain y UI: la misma)
Tamaño:                501760 bytes (escrito 2026-12-10 06:22:34 -06:00)
SHA-256:               561DCF0287C5079240B4CE39CF6078748B2D871ABF4135EDF6821623DD80BF0C
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json)  525149 bytes
                       SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1

Base (solo Parte A, fabricacion del DWG legacy de OV-08), worktree D:\main-dll en 50bac487 (= origin/main), arbol limpio
DLL para NETLOAD:      D:\main-dll\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
InformationalVersion:  1.0.0+50bac487665e1ab00b82ea2f6fcbe1f0984ef03f
Tamaño:                501760 bytes (escrito 2026-12-09 22:18:35 -06:00)
SHA-256:               1C3AB653E79A9B19D8789FFCE5BCE11CA346FD384D02DC5AA6AAA529475565CD

AutoCAD abierto al medir: uno (pid 29512) con el DLL de la base cargado desde D:\main-dll; ninguno con el del Candidato
```

**Orden de las partes.** Un mismo AutoCAD no puede tener cargados los dos DLL. Entre la Parte A y la Parte B, AutoCAD se cierra del todo.
1. **Parte A**, con el DLL de la base: se fabrica el DWG legacy de OV-08 (§20.5, fila OV-08).
2. **Parte B**, con el DLL del Candidato: OV-01..OV-07, en ese orden, en un mismo dibujo nuevo (§§20.2-20.5).
3. **Parte C**, en el mismo AutoCAD de la Parte B: OV-08, sobre el DWG de la Parte A.

### 20.2. Preparación de la Parte B (una sola vez)

1. Cierra cualquier AutoCAD abierto. Abre AutoCAD 2025 con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. Ejecuta `NETLOAD` y elige el DLL del Candidato del bloque anterior.
3. `RACKCAD` abre la ventana. `RACKVARIABLES` (alias `RVA`) abre su sección «Variables».
4. En «Variables», pulsa «Nueva variable». Escribe `HOLG` en «Nombre», haz clic en «Valor o fórmula», escribe `3` y pulsa Enter. Pulsa «Actualizar».

### 20.3. Dónde están las holguras y cómo se usa su campo

**Dónde.**
- Abre el rack con «Editar aquí»: elige el rack en la lista de la ventana y pulsa «Editar aquí» junto a «Este rack es Selectivo. Puedes editarlo aquí, con el editor nuevo, sin bloquear AutoCAD. RACKEDITAR sigue siendo el editor clásico.».
- El editor se abre en la pestaña «Matriz». Las holguras están en la pestaña **«Rack»**, grupo «Lo esencial», bloque «Larguero y holguras»: primero «Holgura horizontal», después «Holgura vertical».
- En la misma pestaña, el grupo «Calculado» muestra «Largo del larguero». Su nota dice «Ancho × tarimas + holgura × (tarimas + 1). En cada frente manda el nivel más ancho.».

**Qué muestra el campo de un rack del dibujo.** Bajo la caja salen, en este orden:
- la fuente: «Literal», «Variable de proyecto «HOLG»» o «Fórmula»;
- «En vigor: N in», con tres decimales como máximo;
- el botón «Desvincular», solo si la holgura está vinculada;
- la nota: «A los lados de cada tarima.» (horizontal) o «Sobre cada tarima.» (vertical);
- en rojo, el motivo de un rechazo.

**Vincular a una variable.**
1. Haz clic en la caja, selecciona su texto y escribe `=` y el principio del nombre, por ejemplo `=HO`.
2. En la lista que se abre, elige la variable con el ratón, o con la flecha abajo y Enter, siempre después de la última tecla.
3. Bajo la caja aparece «Variable de proyecto «HOLG»» y «En vigor: N in».
- Escribir el nombre completo de una sola palabra (`=HOLG`) y pulsar Enter también vincula.
- Escribir un nombre de varias palabras y pulsar Enter sin elegir en la lista no vincula: «Elige una variable de la lista: el texto solo filtra, no la resuelve.».

**Fórmula.** Escribe, por ejemplo, `=HOLG*2` y pulsa Enter directamente, sin la flecha (la flecha elegiría la variable sola). La caja queda en `=HOLG * 2` y debajo dice «Fórmula».

**Literal.** Escribe un número con punto decimal y pulsa Enter.

**Lo que no se confirma.**
- Un texto escrito y no confirmado deja el editor en «Modificado». «Actualizar» se desactiva, y bajo los botones de la cabecera sale «Holgura horizontal: Confirma el valor con Enter o cancélalo con Escape».
- Un cambio de fuente (de número a `=…` o al revés) **no** se confirma al salir de la caja. Sigue pendiente y bajo la caja sale «Confirma el cambio de fuente con Enter o cancelalo con Escape.».
- **Escape** solo actúa con el foco en la caja: si saliste, haz clic otra vez dentro y pulsa Escape. La caja vuelve a lo último confirmado.

**Desvincular.** El botón deja como literal el valor en vigor completo; la caja lo muestra redondeado a tres decimales. Su ayuda emergente nombra la holgura: «La holgura horizontal queda como un número: el valor en vigor, completo.» (o «La holgura vertical …»). **FAIL:** la ayuda del botón de una holgura habla del peralte (L02-OVP-01, §15).

**Precisión.** El literal de la caja y «En vigor» se muestran con tres decimales como máximo; una fórmula conserva el valor de sus números, pero su escritura se normaliza (por ejemplo, `=HOLG*1.2300` se muestra `=HOLG * 1.23`). Lo guardado se comprueba con el estado «Limpio»/«Modificado» del editor, que compara el valor exacto.

### 20.4. Reglas de orden de la Parte B

1. **Antes de cambiar una variable, cierra los editores** de los racks que la usan con «Cerrar el editor». Después vuelve a abrirlos con «Editar aquí».
   - Con un editor modificado que usa la variable, «Actualizar» de «Variables» se bloquea: «Antes, escribe o descarta el borrador de …».
   - Un editor limpio que se queda abierto queda marcado «El dibujo cambió desde que se leyó (corrió una orden en AutoCAD).», y «Variables» añade «… muestra lo que había antes: pulsa en él «Volver a leer del dibujo».».
2. **«Variables» solo lee el dibujo al abrirse por primera vez y tras su propia escritura.** Después de escribir racks desde un editor, **vuelve a leer** antes de mirar o cambiar una variable:
   - «Volver a leer del dibujo» está en el panel que muestra el botón «Más…». Ese botón **alterna** el panel: si «Volver a leer del dibujo» ya se ve, no pulses «Más…», porque lo ocultaría.
   - Pulsa «Volver a leer del dibujo» y espera a que el botón vuelva a estar activo: entonces la lectura terminó. Solo entonces elige o edita una variable.
   - Con un borrador modificado en la página, el botón está inactivo: primero «Actualizar» o «Descartar».
   - En los pasos, «vuelve a leer» quiere decir esto.
3. **Confirmar en «Variables».** Lo escrito en «Nombre» o en «Valor o fórmula» va al borrador con Enter o al salir de la caja. La página lo dice: «Un número en pulgadas, o «=» y una fórmula. Lo escrito va al borrador al salir del campo o con Enter.». Hasta entonces «Actualizar» sigue inactivo y pulsarlo no hace nada. Por eso cada paso dice «pulsa Enter y después «Actualizar»».
4. **«Limpio»/«Modificado» compara con lo último leído del dibujo o enviado desde ese editor.** Para comparar con el dibujo, cierra el editor y vuelve a abrirlo.
5. **Insertar un Selectivo nuevo `X`** (OV-01, OV-04 y Parte A):
   1. «Nuevo» › «Selectivo en esta ventana».
   2. Escribe `X` en «Nombre del rack» y pulsa Tab.
   3. «Insertar en el dibujo…» › «Insertar con N vistas». AutoCAD pide un punto por vista.
   4. «Cerrar el editor».
   **Solo para `A` y `B` (OV-01)**, antes del paso 3: en la pestaña «Rack», despliega «Poste y anotaciones» y elige «Estándar» en «Cotas». La frontal llevará, debajo del rack, dos filas de cotas: la más cercana al rack tiene una cota por frente, el largo de corte de su larguero, y la de más afuera, el ancho total. En la fila cercana, F1 es la primera cota contando desde la izquierda y F2 la segunda. A la izquierda, junto al rack, va la cadena de separaciones entre niveles, y más afuera el alto total. Los números de una cota se leen en pantalla. Sin un estilo de cota elegido, RackCad usa el estilo actual del dibujo con dos decimales; según ese estilo, los números pueden salir con ceros finales (por ejemplo, `94.50`, `96.00` o `70.00`). Si ese estilo usa pies y pulgadas, compara el valor equivalente (por ejemplo, 95.25 in = 7'-11 1/4").
   Lleva los valores por defecto: 2 frentes de 4 niveles, tarimas de 42 in de frente y 60 in de alto, 2 tarimas por nivel, holgura horizontal 4 in y vertical 6 in. Con ellos, «Largo del larguero» es 96 in.
6. **`RACKEDITAR`** es el editor clásico. A «Selecciona un rack para editar: » elige una vista del rack. La línea de órdenes avisa «RackCad: este editor es Legacy (sin funciones nuevas ni arreglos). La edicion soportada esta en la ventana RACKCAD.».
   - Las holguras están en «Tolerancias y medidas»: «Horizontal (in)» y «Holgura vertical (in)». Debajo hay dos líneas de estado.
   - «Cerrar» sale sin guardar; «Actualizar» guarda.
   - El clásico llama a la horizontal «Tolerancia horizontal». No ha cambiado y no es el FAIL de OV-06, que mira solo la página «Variables».
7. **Abrir un rack con «Editar aquí» solo lee: no deja nada que deshacer.** Un `U` en AutoCAD después de abrirlo deshace la escritura anterior (OV-03 (c)).

### 20.5. Las pruebas

Racks de la Parte B: `A` y `B` (OV-01), `C` (OV-04) y `D` (OV-07). Variables: `HOLG` (preparación) y `MEDIDA` (OV-06).
- **En OV-03, `HOLG` no baja de 3.** Desde OV-02, la holgura vertical de `B` es `=HOLG - 3`. Por debajo de 3 saldría negativa, y el rechazo sería del dominio, no del medio frente.
- En OV-03 y OV-08, `R` y `X` se leen en pantalla. Dependen del poste y del larguero del catálogo; no son datos que se midan.

| OV | Pasos | Resultado esperado |
|---|---|---|
| OV-01 | (1) Inserta dos Selectivos nuevos, `A` y `B` (§20.4, regla 5). (2) Abre `A` con «Editar aquí», pestaña «Rack». Vincula «Holgura horizontal» a `HOLG` (§20.3). En «Holgura vertical» escribe `=HOLG*2` y Enter. Pulsa «Actualizar», espera «Limpio» y pulsa «Cerrar el editor». (3) Abre `B`, vincula su «Holgura horizontal» a `HOLG`, pulsa «Actualizar» y cierra el editor. (4) «Variables»: vuelve a leer (§20.4, regla 2). Elige `HOLG`, escribe `3.5` en «Valor o fórmula», pulsa Enter y después «Actualizar». (5) Abre `A` y mira «Rack»; ciérralo. Abre `B` y haz lo mismo. (6) `RACKBOMTOTAL` | (2) Horizontal: «Variable de proyecto «HOLG»», «En vigor: 3 in». Vertical: caja `=HOLG * 2`, «Fórmula», «En vigor: 6 in». «Largo del larguero»: «93 in». (3) Horizontal de `B`: «En vigor: 3 in»; «Limpio». (4) «Variables escritas en el dibujo: 1 cambio; se redibujaron …» nombra a `A` y a `B` y termina en «Un «U» en AutoCAD lo deshace todo.». (5) `A`: horizontal «En vigor: 3.5 in», vertical «En vigor: 7 in», «Largo del larguero» «94.5 in». `B`: horizontal «En vigor: 3.5 in», «Largo del larguero» «94.5 in»; su vertical sigue «Literal», 6 in. Las vistas de los dos están redibujadas con el larguero nuevo: en la frontal de cada uno, las dos cotas de la fila cercana dicen 94.5. (6) El BOM lista los largueros de `A` y `B` con el mismo largo que el dibujo. **FAIL:** solo se redibuja uno, o la vertical de `A` sigue en 6 in |
| OV-02 | (1) Cierra los editores. «Variables»: vuelve a leer. Elige `HOLG`, escribe `3`, pulsa Enter y después «Actualizar». (2) Antes de tocar nada, en la frontal de `B` en el dibujo, **anota** la cota de N2 → N3 de la cadena vertical de la izquierda (entre el primer y el segundo larguero contando desde el piso). Abre `B`, pestaña «Rack». En el grupo «Calculado», **anota** «Separación N2 → N3» (S): debe coincidir con esa cota. En «Holgura vertical» escribe `=HOLG-3` y Enter, y mira otra vez «Separación N2 → N3». Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) En la frontal de `B` en el dibujo, lee la cadena de cotas vertical de la izquierda: la cota entre el primer y el segundo larguero contando desde el piso (N2 → N3). Después abre `B` otra vez con «Editar aquí», pestaña «Rack»: es una lectura nueva del dibujo. Mira «Holgura vertical» y «Separación N2 → N3». Cierra el editor. (4) «Variables»: vuelve a leer. (5) `RACKEDITAR`, elige una vista de `B`. Mira «Tolerancias y medidas» y las dos líneas de estado. Pulsa «Cerrar» sin guardar | (2) S es la separación con la vertical de 6 in (con los valores por defecto, «70 in»). Tras Enter: caja `=HOLG - 3`, «Fórmula», «En vigor: 0 in», sin texto rojo, y «Separación N2 → N3» es S − 6 (con los valores por defecto, «64 in»). «Actualizar» escribe y el editor queda «Limpio». **FAIL:** «La fórmula no da una holgura vertical válida: debe ser un número mayor o igual que cero.» u «Holgura vertical: debe ser un número mayor o igual que cero.». (3) En la frontal de `B`, la cota de N2 → N3 vale ahora S − 6 (por defecto, 64): la geometría dibujada usa la holgura 0. Lo leído del dibujo en el editor: `=HOLG - 3`, «En vigor: 0 in» y «Separación N2 → N3» = S − 6. **FAIL:** la cota de la frontal sigue en S. (4) «Referencias rotas» no aparece, o no nombra a `B`. (5) La ventana clásica se abre; en la línea de órdenes solo sale el aviso Legacy. La línea de estado empieza por «Holgura vertical · formula:», da `= 0` y sigue con «· el literal de este rack queda congelado en …». **FAIL:** la ventana no se abre y la línea de órdenes da otro motivo |
| OV-03 | **Medio frente sensible en `A`.** (1) Cierra los editores. «Variables»: vuelve a leer. Elige `HOLG`, escribe `4`, pulsa Enter y después «Actualizar». (2) Abre `A`; se abre en «Matriz». Pulsa la cabecera de columna «F1». En el inspector, bajo «Medio frente», pulsa «Partir el frente». Anota la `R` de «(resto) ≈ R in» (tramo 2, marcado «Se calcula») y la `X` de «El «(resto)» descuenta lo que ocupa cada poste intermedio: ≈ X in …». En «Longitud (in)» del tramo 1 escribe `R − 1` (si R = 92.5, escribe `91.5`). Pulsa «Aplicar tramos» y después «Actualizar». Espera «Limpio» y cierra el editor. **(a) Desde Variables.** (3) «Variables»: vuelve a leer. Elige `HOLG`, escribe `3`, pulsa Enter y después «Actualizar». **(a) Desde «Actualizar todo».** (4) Sin descartar ese borrador y con todos los editores cerrados, pulsa «Actualizar todo (1)» en la cabecera de la ventana. Lee el mensaje y la lista de resultados; después pulsa «Entendido». (5) En «Variables», pulsa «Descartar». Después vuelve a leer. **(b) En el campo.** (6) Abre `A`, pestaña «Rack». En «Holgura horizontal», selecciona el texto, escribe `3` y pulsa Enter. Después pulsa Escape, con el foco en la caja, y cierra el editor. **(c) Un cambio válido y Deshacer.** (7) Antes de escribir, deja en pantalla las frontales de `A` y `B` de modo que la cota de larguero de F2 se lea sin acercarte. **Desde aquí hasta (10), no hagas zoom ni encuadre, tampoco con la rueda: también se deshacen con `U`.** «Variables»: elige `HOLG`, escribe `3.75`, pulsa Enter y después «Actualizar». (8) **Antes de deshacer, comprueba el dibujo**, solo leyendo, sin correr órdenes y sin zoom ni encuadre: en la frontal de `A` y en la de `B`, lee la cota de larguero de F2 en la fila de cotas más cercana al rack. Después abre `A` con «Editar aquí» (§20.4, regla 7), mira en «Rack» «Holgura horizontal» y «Largo del larguero», y en «Matriz» pulsa la cabecera de columna «F1» y mira su tramo 2. Cierra el editor sin tocar nada. No hagas ninguna otra cosa en AutoCAD. (9) Haz clic una vez en el área de dibujo de AutoCAD, escribe `U` con el teclado y pulsa Enter. (10) Sin zoom ni encuadre, lee otra vez la cota de larguero de F2 en las frontales de `A` y `B`. Si alguna sigue en 95.25, escribe `REGEN`, vuelve a leerla y anota que hizo falta. «Variables»: vuelve a leer y mira `HOLG`. Abre `A`; en «Matriz», pulsa «F1» | (2) Tras escribir, el tramo 2 dice «(resto) ≈ 1 in» y «Aplicar tramos» está activo. Tras «Actualizar», «Limpio». (3) Mensaje en rojo: «No se escribió nada: El rack <identificador> (A) no admite el cambio de variables: con la holgura horizontal que le daría, el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: los tramos suman <R − 1> in y el poste intermedio ocupa ≈ <X> in; el frente mide ≈ 93 in y no queda resto para el último tramo. No se escribió nada: ajusta antes sus tramos.». El borrador de la página conserva `HOLG` = 3. **FAIL:** «Variables escritas en el dibujo: …». (4) «No se escribió nada: falló «Variables». El rack … ajusta antes sus tramos.». En la lista, la fila de «Variables» dice «No se pudo escribir» con el mismo motivo. (5) `HOLG` vuelve a 4: no se escribió nada. (6) Bajo la caja, en rojo: «No se aplicó la holgura horizontal de 3 in: el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: los tramos suman <R − 1> in y el poste intermedio ocupa ≈ <X> in; el frente mide ≈ 93 in y no queda resto para el último tramo. Ajusta antes sus tramos en «Matriz» (inspector del frente).». La fuente sigue «Variable de proyecto «HOLG»» y «Actualizar» está inactivo. Escape devuelve `=HOLG` y «Limpio». **FAIL:** «Literal» o «En vigor: 3 in». (7) «Variables escritas en el dibujo: 1 cambio; …», y la página muestra `HOLG` = 3.75. (8) En las dos frontales, la cota de larguero de F2 dice 95.25: la geometría tiene el cambio válido. En el editor de `A`: «En vigor: 3.75 in», «Largo del larguero» «95.25 in» y «(resto) ≈ 0.25 in». **FAIL:** una cota sigue en 96. (10) `HOLG` vale 4. En `A`: horizontal «En vigor: 4 in» y «Largo del larguero» «96 in». En «Matriz», F1 mantiene «(resto) ≈ 1 in». Las cotas de larguero de F2 de las frontales de `A` y `B` vuelven a 96. Si hizo falta `REGEN` para verlo, anótalo como observación: el repintado tras `U` no es de este lote. **FAIL:** `HOLG` = 3.75, o una cota (también tras `REGEN`) o el editor en 95.25 |
| OV-04 | (1) Inserta un Selectivo nuevo `C` (§20.4, regla 5). Ábrelo con «Editar aquí»: el estado es «Limpio». Pestaña «Rack»: «Holgura horizontal» vale `4`, «Literal». (2) Haz clic en su caja, selecciona el texto y escribe `=HOLG`. No pulses Enter ni elijas en la lista. (3) Mira «Actualizar» y el texto bajo los botones de la cabecera. (4) Pulsa «Más» › «Guardar en biblioteca…». (5) Pulsa «Restaurar layout…». (6) Haz clic dentro de la caja, donde sigue `=HOLG`, y pulsa Escape. (7) Vuelve a escribir `=HOLG` sin confirmar y pulsa «Descartar». (8) Vuelve a escribir `=HOLG` sin confirmar y pulsa «Cerrar el editor»; responde «Descartar y cerrar». No cierres la paleta con su X: solo la oculta. (9) Abre `C` otra vez | (2) Estado «Modificado». (3) «Actualizar» está inactivo y bajo la cabecera sale «Holgura horizontal: Confirma el valor con Enter o cancélalo con Escape». **FAIL:** «Actualizar» activo. Al salir el foco de la caja, bajo ella sale «Confirma el cambio de fuente con Enter o cancelalo con Escape.». (4) «No se puede guardar en la biblioteca: «Holgura horizontal» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.», y no se abre la biblioteca. (5) «No se puede restaurar el layout: «Holgura horizontal» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.», y no se abre su panel. (6) La caja vuelve a `4`, «Literal», sin texto rojo. Estado «Limpio», y bajo la cabecera «Sin cambios que escribir.». (7) «Borrador descartado: se muestra lo último que se leyó del dibujo o se escribió en él desde este editor.»; la caja vale `4` y el estado es «Limpio». (8) Antes de cerrar pregunta «El borrador tiene cambios que no están en el dibujo. Si cierras el editor, se pierden. ¿Descartarlos y cerrar?», con «Descartar y cerrar» y «Cancelar». **FAIL:** se cierra sin preguntar. (9) «Holgura horizontal»: `4`, «Literal», «Limpio» |
| OV-05 | (1) Abre `B`, pestaña «Rack». En «Holgura vertical» escribe `=HOLG*1.23456` y Enter. Pulsa «Actualizar» y espera «Limpio». (2) Pulsa «Desvincular» bajo «Holgura vertical». Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) Guarda el dibujo (la primera vez pide un nombre, por ejemplo `OV-B.dwg`), ciérralo y vuelve a abrirlo. `RACKCAD` y abre `B` con «Editar aquí». (4) En «Holgura vertical» escribe `4.938` y Enter, y mira el estado. Después escribe `4.93824` y Enter. (5) «Insertar vista…». En «Vistas de este rack» marca una vista, por ejemplo la planta. Pulsa «Insertar 1 vista» y da el punto. Cierra el editor y abre `B` otra vez. (6) Cierra el editor. `RACKEDITAR`, elige una vista de `B`, mira las dos líneas de estado y pulsa «Actualizar» sin tocar nada. (7) Abre `B` con «Editar aquí». Escribe `4.93824` en «Holgura vertical» y Enter; después `4.938` y Enter; pulsa «Descartar» | (1) Caja `=HOLG * 1.23456`, «Fórmula», «En vigor: 4.938 in». (2) Caja `4.938`, «Literal», «En vigor: 4.938 in». El dibujo no cambia de medida. (3) Horizontal `=HOLG`, «Variable de proyecto «HOLG»», «En vigor: 4 in»: el vínculo no desvinculado se conserva. Vertical `4.938`, «Literal». Estado «Limpio». (4) `4.938` pasa a «Modificado»: lo guardado no es 4.938. `4.93824` vuelve a «Limpio»: lo guardado es el efectivo completo. (5) La vista nueva aparece; al reabrir, `B` está como en (3). (6) «Tolerancia horizontal · variable: HOLG = 4 · el literal de este rack queda congelado en …» y «Holgura vertical · literal: el valor es de este rack.»; «Actualizar» sin error. (7) `4.93824` deja «Limpio» y `4.938` da «Modificado». **FAIL:** `4.93824` da «Modificado»: RACKEDITAR redondeó el literal |
| OV-06 | (1) Cierra los editores. «Variables»: vuelve a leer. Pulsa «Nueva variable»: escribe `MEDIDA` en «Nombre», haz clic en «Valor o fórmula», escribe `3` y pulsa Enter. Pulsa «Actualizar». (2) Abre `C`, pestaña «Rack». Vincula a `MEDIDA`, eligiéndola en la lista, «Peralte del poste» (grupo «Peralte de poste»), «Holgura horizontal» y «Holgura vertical». Pulsa «Actualizar», espera «Limpio» y cierra el editor. (3) «Variables»: vuelve a leer. Elige `MEDIDA` y mira «Racks que la usan». Después elige `HOLG`. (4) Con `MEDIDA` elegida, pulsa «Desvincular todos y eliminar…», lee la pregunta y pulsa «Cancelar» | (2) Los tres campos: «Variable de proyecto «MEDIDA»», «En vigor: 3 in». (3) `MEDIDA`: una línea «C · » seguida de «Peralte del poste», «Holgura horizontal» y «Holgura vertical», separadas por comas, en cualquier orden. `HOLG`: «A · Holgura horizontal» y «B · Holgura horizontal» (una fórmula no sale en esta lista). (4) La pregunta nombra a `C` y, entre paréntesis, en minúsculas y separadas por comas, «peralte del poste», «holgura horizontal» y «holgura vertical», en cualquier orden. Anota el orden de (3) y de (4). **FAIL:** «Otra propiedad» o «Tolerancia horizontal» en cualquiera de las dos |
| OV-07 | (1) «Nuevo» › «Selectivo en esta ventana». Escribe `D` en «Nombre del rack». Pestaña «Rack», «Larguero y holguras». (2) En «Holgura horizontal» escribe `=HOLG` y Enter. (3) Escribe `4` y Enter. (4) «Insertar en el dibujo…» › «Insertar con N vistas», con sus puntos. Sin cerrar el editor, mira las holguras. (5) «Cerrar el editor». Abre `D` con «Editar aquí», pestaña «Rack». (6) En «Holgura horizontal» escribe `2,5` y Enter. Después pulsa Escape con el foco en la caja | (1) Las dos holguras son campos de número, sin lista y sin «Literal» ni «En vigor». Sus notas: «A los lados de cada tarima. Se vincula una vez insertado el rack.» y «Sobre cada tarima. Se vincula una vez insertado el rack.». (2) «Holgura horizontal: debe ser un número mayor o igual que cero.»; no se abre ninguna lista. (4) Las notas terminan ahora en «Para vincularlo, ciérralo y vuelve a abrirlo.». (5) Las holguras son vinculables: «Literal», «En vigor: 4 in» y «En vigor: 6 in», y `=` abre la lista. (6) ««2,5» no es un número válido: usa punto decimal.», sin confirmar nada. Escape devuelve `4` y «Limpio». **FAIL:** «En vigor: 2.5 in» o «En vigor: 25 in» |
| OV-08 | **Parte A, con el DLL de la base**, antes de la Parte B. (A1) Cierra AutoCAD. Abre AutoCAD 2025 con un dibujo nuevo en pulgadas y haz `NETLOAD` del DLL de la base. `RACKCAD`. `RACKVARIABLES`: «Nueva variable», escribe `HT` en «Nombre», haz clic en «Valor o fórmula», escribe `4` y pulsa Enter; pulsa «Actualizar». (A2) Inserta un Selectivo nuevo `L` (§20.4, regla 5). (A3) Abre `L` con «Editar aquí». En «Matriz», pulsa «F1» › «Partir el frente». Escribe en el tramo 1 `R − 1`, como en OV-03 (2), hasta ver «(resto) ≈ 1 in». Pulsa «Aplicar tramos» y «Actualizar», y cierra el editor. (A4) `RACKEDITAR`, elige una vista de `L`. En «Horizontal (in)», selecciona el texto, escribe `=` y elige `HT` en la lista con el ratón. En «Holgura vertical (in)», selecciona el texto, escribe `=HT+1` y pulsa Enter. **Anota** las dos líneas de estado y pulsa «Actualizar». (A5) Guarda el dibujo como `OV08-legado.dwg` y cierra AutoCAD. **Parte C, con el Candidato**, en el AutoCAD de la Parte B: (0) abre `OV08-legado.dwg` y ejecuta `RACKCAD`. (a) Abre `L` con «Editar aquí», pestaña «Rack», y mira las dos holguras. En cada una, haz clic en la caja, selecciona su texto y escribe `=`: se abre la lista de variables. Pulsa Escape en esa misma caja, sin hacer clic fuera. Con el estado otra vez en «Limpio», cierra el editor. (b) `RACKVARIABLES`: vuelve a leer. Elige `HT`, escribe `3`, pulsa Enter y después «Actualizar». Después pulsa «Descartar» y abre `L`. (c) Cierra el editor. `RACKEDITAR`, elige una vista de `L`, compara las dos líneas de estado con las anotadas en A4 y pulsa «Actualizar» sin tocar nada. Abre `L` con «Editar aquí» | (A4) «Tolerancia horizontal · variable: HT = 4 · el literal de este rack queda congelado en 4.» y una línea «Holgura vertical · formula: …» que da `= 5` y termina en «· el literal de este rack queda congelado en 6.». Tras «Actualizar», la línea de órdenes no muestra ningún error. (a) Horizontal: caja `=HT`, «Variable de proyecto «HT»», «En vigor: 4 in», con «Desvincular». Vertical: caja `=HT + 1`, «Fórmula», «En vigor: 5 in», con «Desvincular». Las dos se pueden editar: `=` abre la lista. Tras Escape, cada caja vuelve a su texto y el estado es «Limpio». **FAIL:** «La gobierna la variable de proyecto «HT»: en esta ventana es de solo lectura.» o «La gobierna una fórmula del dibujo: en esta ventana es de solo lectura.». (b) «No se escribió nada: El rack <identificador> (L) no admite el cambio de variables: con la holgura horizontal que le daría, el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: … no queda resto para el último tramo. No se escribió nada: ajusta antes sus tramos.». Tras «Descartar», `L` sigue con «En vigor: 4 in» y «En vigor: 5 in». **FAIL:** «Variables escritas en el dibujo: …», que es lo que hacía la base. (c) Las líneas de estado son iguales a las de A4, y «Actualizar» no da ningún error. En la ventana, `L` está como en (a) y «Limpio» |

Si un paso no sale como se espera, anota el número de OV y el texto exacto que aparece. No hace falta medir nada más.

### 20.6. Fuentes

Rutas relativas a la raíz del repositorio, en el Candidato `fb59d858` salvo que se diga «base» (`git show 50bac487:<ruta>`).

**Ventana, editor Selectivo y navegación**
- «Editar aquí», «Este rack es Selectivo. Puedes editarlo aquí, …»: `src/RackCad.UI/VentanaRackCad/RackCadWindowView.xaml:555,559`.
- «Nuevo» › «Selectivo en esta ventana»: `RackCadWindowView.xaml:621,627`.
- «Actualizar todo (N)»: `RackCadWindowView.xaml:94`; `src/RackCad.Application/VentanaRackCad/RackCadUpdateAll.cs:633`. «Entendido»: `RackCadWindowView.xaml:399`; retira la lista de resultados: `RackCadWindowViewModel.UpdateAll.cs:208`.
- «Nombre del rack»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorView.xaml:162`.
- «Insertar en el dibujo…» / «Insertar vista…»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.Insert.cs:71`.
- «Insertar con N vistas» / «Insertar N vistas»: `src/RackCad.UI/VentanaRackCad/RackViewInsertPanelViewModel.cs:284-291`. Vistas premarcadas solo en un rack nuevo: `SelectiveEditorViewModel.Ins.cs:137-138` (comentario) y `OpenInsertPanel`, a continuación. «Vistas de este rack»: `RackViewInsertPanelView.xaml:76`.
- Botones de la cabecera:
  - «Actualizar», «Descartar», «Restaurar layout…», «Cerrar el editor», «Más», «Guardar en biblioteca…»: `SelectiveEditorView.xaml:184,207,211,214,220,232`;
  - la pregunta de cierre, «Descartar y cerrar»: `SelectiveEditorView.xaml:245,247`;
  - el texto bajo la cabecera: `SelectiveEditorView.xaml:256`.
- Pestañas «Rack» y «Matriz»; grupos «Lo esencial» y «Calculado»: `SelectiveEditorView.xaml:338,341,419,478`. Se abre en «Matriz»: `SelectiveEditorViewModel.cs:719`.
- «Larguero y holguras»: `SelectiveEditorViewModel.cs:646`. Notas «A los lados de cada tarima.», «Sobre cada tarima.»: `SelectiveEditorViewModel.cs:665-666`.
- «Largo del larguero» y su nota: `SelectiveEditorViewModel.cs:2902-2903`; formato «N in»: `:2957-2961`. Fórmula del largo: `src/RackCad.Application/Systems/Selective/SelectiveGeometryResolver.cs:428-433`.
- «Limpio»/«Modificado»: `SelectiveEditorViewModel.cs:891`. «Actualizar» se desactiva con un texto pendiente: `:898,909`. «Sin cambios que escribir.»: `:911`.
- «Borrador descartado: …»: `SelectiveEditorViewModel.cs:1693`; el texto vivo se descarta: `:1687`.
- Valores por defecto: holguras 4 y 6 en `src/RackCad.Domain/Systems/Selective/SelectivePalletDesign.cs:29,32`; tarima de 42 × 60 in, 2 por nivel, peralte del larguero 4 in en `src/RackCad.Application/Systems/Selective/SelectiveEditorCell.cs:14-18`; 2 frentes de 4 niveles en `src/RackCad.Application/VentanaRackCad/SelectiveDraftEditor.cs:191`.
- «Poste y anotaciones» (expansor plegado) y su lista: `SelectiveEditorView.xaml:445-453`. «Cotas» y sus opciones «Ninguna», «Mínimo», «Estándar», «Detallado»: `SelectiveEditorViewModel.cs:685-688,2621`; por defecto, sin cotas: `src/RackCad.Domain/Systems/Selective/SelectivePalletDesign.cs:133`.
- Cotas «Estándar» de la frontal: el largo de corte del larguero de cada frente en la fila de abajo y la cadena de separaciones de nivel a la izquierda: `src/RackCad.Application/Systems/Selective/SelectiveDimensions.cs:52-59,93-114`: fila cercana `:105`, ancho total más afuera `:108`, cadena `:110-116` con las Y de los largueros sin el piso (`FrontalLevelYs`, `:267-282`), alto total `:118`. Estilo actual del dibujo con dos decimales si no se elige uno: `src/RackCad.Plugin/Drawing/LateralHeaderDrawer.cs:360-382`. El redibujo por una variable las rehace: `src/RackCad.Plugin/ProjectVariableMutationExecutor.cs:252-257` → `src/RackCad.Plugin/Systems/Selective/SelectiveFrontalDrawService.cs:42-51` → `src/RackCad.Application/Systems/Selective/SelectiveFrontalBuilder.cs:221`.
- «Separación N2 → N3» y su nota «Alto + holgura, al par, más el peralte; al troquel de 2 in.»: `SelectiveEditorViewModel.cs:2905-2921`. Fórmula: `SelectiveGeometryResolver.cs:446-453`; troquel de 2 in: `src/RackCad.Domain/Systems/Selective/SelectiveRackDefaults.cs:22`. Con 60 in de alto y 4 de peralte: 66 + 4 = 70 in con la vertical 6, y 60 + 4 = 64 in con 0.
- Abrir un Selectivo con «Editar aquí» corre `RACKSELECTIVOABRIR` con `CommandFlags.NoUndoMarker`: `src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorCommands.cs:260`.

**Campo vinculable**
- Plantilla del ítem:
  - ayuda de la caja: `SelectiveEditorView.xaml:126`;
  - «En vigor: {0}»: `:132`;
  - «Desvincular», con su nombre y su ayuda por propiedad: `:134-138`, enlazados a `UnlinkName`/`UnlinkToolTip` de `SelectiveLinkedFieldItem.cs:130-140`;
  - nota y error: `SelectiveEditorView.xaml:139-142`.
- «Literal», «Fórmula», «Variable de proyecto «…»»: `src/RackCad.UI/VentanaRackCad/SelectiveLinkedFieldItem.cs:97-100`. «N in» con tres decimales: `:108`.
- «<Título>: » + motivo pendiente: `SelectiveLinkedFieldItem.cs:155`. Primer pendiente bajo la cabecera: `SelectiveEditorViewModel.AllPosts.cs:157`; `SelectiveEditorViewModel.cs:909`.
- «Confirma el valor con Enter o cancélalo con Escape»: `src/RackCad.Application/ProjectVariables/LinkedPropertyEditSession.cs:580`. «Confirma el cambio de fuente con Enter o cancelalo con Escape.»: `:578`.
- «Elige una variable de la lista: el texto solo filtra, no la resuelve.»: `LinkedPropertyEditSession.cs:362`.
- ««2,5» no es un número válido: usa punto decimal.»: `SelectiveLinkedFieldItem.cs:411`.
- Escape restaura lo confirmado: `src/RackCad.UI/Controls/LinkedPropertyEditor.cs:294-297`.
- Formato `=HOLG * 2` / `=HOLG - 3`: `src/RackCad.Application/Expressions/ExpressionFormatter.cs:166`.
- Rack nuevo, solo literal:
  - nota «… Se vincula una vez insertado el rack.» / «… Para vincularlo, ciérralo y vuelve a abrirlo.»: `SelectiveEditorViewModel.AllPosts.cs:136`;
  - campo de número y su error «Holgura horizontal: debe ser un número mayor o igual que cero.»: `SelectiveEditorViewModel.cs:2993-3016`.
- «La gobierna … : en esta ventana es de solo lectura.»: `src/RackCad.Application/VentanaRackCad/SelectiveDraftEditor.cs:298-301`.
- Dominio ≥ 0 de las holguras, > 0 del peralte: `src/RackCad.Application/ProjectVariables/LinkedPropertyDomains.cs`. Texto «<Título>: debe ser un número mayor o igual que cero.»: `SelectiveDraftEditor.AllPosts.cs:235-237`.
- «La fórmula no da una holgura vertical válida: …»: `SelectiveLinkedFieldItem.cs:366-373`.

**Fronteras de escritura (OV-04)**
- «No se puede restaurar el layout» + «: «<Etiqueta>» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.»: `src/RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.Restore.cs:330,348`.
- «No se puede guardar en la biblioteca»: `SelectiveEditorViewModel.Library.cs:82`.
- Pulsar un botón no confirma el campo vinculable: `SelectiveEditorView.xaml.cs:285-289`.

**Medio frente (OV-03, OV-08)**
- «Medio frente», «Longitud (in)», «Con largueros», «Se calcula», «Partir el frente», «Aplicar tramos»: `SelectiveEditorView.xaml:790,886-889,938,942`. Cabecera «F1»: `SelectiveEditorViewModel.cs:486`.
- Semilla de dos tramos (tramo 1 escrito con largueros, tramo 2 calculado): `SelectiveEditorViewModel.cs:1403-1412`.
- «(resto) ≈ N in»: `SelectiveEditorViewModel.Ins.cs:401`. «El «(resto)» descuenta lo que ocupa cada poste intermedio: ≈ X in …»: `:303`.
- Regla de cabida (resto = largo − tramos escritos − (N−1)·2·(troquel + inicio) > 0): `src/RackCad.Application/Systems/Selective/SelectiveMedioFrente.cs:107-121`.
- La receta coincide con las pruebas:
  - `tests/RackCad.Tests/Workspace/SelectiveLinkedHolguraDraftTests.cs:255-290`: cabe con 2.0, no con 1.5, cabe con 1.9; dos tarimas, 1.5 in menos de larguero;
  - `tests/RackCad.UI.Tests/Workspace/SelectiveHalfFrontInsTests.cs:27-61`: «(resto)» y nota del poste.
- Rechazo en el campo, «No se aplicó la holgura horizontal de … in: …»: `src/RackCad.Application/VentanaRackCad/SelectiveSplitFitGuard.cs:212-226`. Causa: `:110`; «el medio frente de F1 dejaría de caber»: `:312`. El ítem lo muestra tal cual: `SelectiveLinkedFieldItem.cs:342`.
- «No cabe: los tramos suman … no queda resto para el último tramo.»: `src/RackCad.Application/VentanaRackCad/SelectiveSegmentFit.cs:144-147`.
- Rechazo de propagación, «El rack … no admite el cambio de variables: … No se escribió nada: ajusta antes sus tramos.»: `SelectiveSplitFitGuard.cs:250-256`. Lo llama `src/RackCad.Application/ProjectVariables/RegistryCommit.cs:470`, desde `src/RackCad.Plugin/ProjectVariableMutationExecutor.cs:285-291`.
- Prefijo «No se escribió nada: » de «Variables»: `src/RackCad.Plugin/VentanaRackCad/RackCadVariablesDoorCommands.cs:101-102`. La página conserva el borrador: `VariablesPageViewModel.cs:696-697,727`.
- «Actualizar todo»:
  - «No se escribió nada: falló «…». …»: `RackCadUpdateAll.cs:471-472`;
  - fila «No se pudo escribir»: `src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.UpdateAll.cs:361`;
  - nombre «Variables»: `RackCadWindowViewModel.Variables.cs:19`;
  - un rack con borrador que «Variables» redibuja se rechaza antes: `RackCadUpdateAll.cs:421-435`.
- Dominio en la propagación (por qué `HOLG` no baja de 3): `src/RackCad.Application/ProjectVariables/ProjectVariableMutationPreflight.cs:236-247`.

**Página «Variables»**
- «Actualizar», «Descartar», «Más…», «Volver a leer del dibujo»: `src/RackCad.UI/VentanaRackCad/VariablesPageView.xaml:80,82,84,90`.
- «Más…» alterna el panel: `VariablesPageView.xaml.cs:55-56`. «Volver a leer del dibujo» está inactivo mientras lee o con un borrador modificado: `VariablesPageViewModel.cs:349`.
- Lo escrito va al borrador con Enter o al salir de la caja: `VariablesPageView.xaml.cs:93-105`; la ayuda «Un número en pulgadas, o «=» y una fórmula. Lo escrito va al borrador al salir del campo o con Enter.»: `VariablesPageView.xaml:342`. «Actualizar» exige un borrador modificado: `VariablesPageViewModel.cs:345`.
- «Nueva variable», «Nombre», «Valor o fórmula»: `VariablesPageView.xaml:153,325,331`.
- «Referencias rotas», «Racks que la usan», «Desvincular todos y eliminar…», «Cancelar»: `VariablesPageView.xaml:231,346,368,383`.
- «Variables escritas en el dibujo: … Un «U» en AutoCAD lo deshace todo.»: `src/RackCad.UI/VentanaRackCad/VariablesPageViewModel.cs:718-720`.
- «Antes, escribe o descarta el borrador de …»: `VariablesPageViewModel.cs:361`. Conflicto solo con un editor modificado que usa la variable: `RackCadWindowViewModel.Variables.cs:229-239`.
- «El dibujo cambió desde que se leyó (corrió una orden en AutoCAD).»: `src/RackCad.UI/VentanaRackCad/RackEditorDrawingChange.cs:18`. «… muestra lo que había antes: pulsa en él «Volver a leer del dibujo».»: `RackCadWindowViewModel.Variables.cs:216-217`.
- «nombre · etiquetas»: `VariablesPageViewModel.cs:1101`. Etiquetas, u «Otra propiedad»: `:1159-1164`. Pregunta de «Desvincular todos y eliminar…» en minúsculas: `:520-535`.
- Títulos «Holgura vertical», «Holgura horizontal», «Peralte del poste»: `src/RackCad.Application/ProjectVariables/SelectiveLinkedPropertyLabels.cs:19-23`.
- Solo se listan las referencias directas, no las fórmulas: `src/RackCad.Application/ProjectVariables/ProjectVariableMutationPreflight.cs:833-860`.
- Un valor de variable > 0: `src/RackCad.Application/ProjectVariables/ProjectVariablesBatch.cs:524`.

**RACKEDITAR (sin cambios entre la base y el Candidato: `git diff 50bac487 fb59d858` vacío en `src/RackCad.UI/Systems/Selective/`, `src/RackCad.UI/Controls/` y `src/RackCad.Plugin/RackSelectivoCommands.cs`)**
- «Selecciona un rack para editar: »: `src/RackCad.Plugin/RackMenuCommands.cs:273`. Aviso Legacy: `src/RackCad.Plugin/RackLegacyEditorAdvisory.cs:16`.
- «Tolerancias y medidas», «Horizontal (in)», «Holgura vertical (in)», «Actualizar», «Cerrar»: `src/RackCad.UI/Systems/Selective/RackSelectiveWindow.xaml:168,176,183,428,455`.
- Etiquetas «Holgura vertical» / «Tolerancia horizontal»: `RackSelectiveWindow.xaml.cs:470-471`.
- Líneas de estado «· literal: el valor es de este rack.», «· formula: …» / «· variable: …», «= <efectivo> · el literal de este rack queda congelado en <literal>.»: `RackSelectiveWindow.xaml.cs:3130-3141`.
- **Base: vincular la horizontal a una variable y la vertical a `=HT+1`.**
  - Las dos cajas son el mismo control vinculable, `LinkedPropertyEditor`, con ayuda «… o "=" para gobernarla con una variable de proyecto.»: base `RackSelectiveWindow.xaml:179-189`. La nota dice «Escribe un numero, una variable (=Nombre) o una formula (=A + 2). Enter confirma; Escape cancela.»: base `:200-202`.
  - Mapa de las dos propiedades: base `RackSelectiveWindow.xaml.cs:464-468`.
  - Las dos sesiones reciben el mismo contexto de autoría, con fórmulas: base `:2998-3005` y `:3067-3069`.
  - La orden entrega la proyección con contexto: base `src/RackCad.Plugin/RackSelectivoCommands.cs:84-99`.
  - El guardado reconcilia los estados finales al pulsar «Actualizar»: base `RackSelectivoCommands.cs:311-312` (y al pulsar «Insertar»: `:168-169`).
  - El reconciliador admite referencia y fórmula en cualquiera de las dos: base `src/RackCad.Application/ProjectVariables/LinkedPropertyReconciler.cs:323,343-350`.
  - `BindingIntent` no se asigna en la base, así que el vínculo viaja en el guardado y no por otro camino: base `git grep BindingIntent 50bac487 -- src/RackCad.UI`, solo la declaración en `RackSelectiveWindow.xaml.cs:2974`.
  - La base tiene «Nueva variable», «Selectivo en esta ventana», «Partir el frente» y «Aplicar tramos» (Parte A): base `VariablesPageView.xaml`, `RackCadWindowView.xaml:625-627`, `SelectiveEditorView.xaml:938-942`.

## 21. Conformidad 4, READY-06..09 y `FINAL_CANDIDATE_SHA` (2026-12-10)

Clasificación T4: `MEASURED`. Fetch de `origin` a las 2026-12-10T13:43:00Z. `origin/main` = `50bac487`, ancestro de `fb59d858`, y `merge-tree` sale limpio. Largueros sigue en `e05c21cf`.

**Conformidad (READY-06).** Hubo cuatro rondas sobre el mismo Candidato `fb59d858`; solo cambiaron documentos:

| Ronda | Documentos | Architect (Codex, SEPARATE SESSION) | Coordinator (subagente Claude) | Disposición |
|---|---|---|---|---|
| 1 | `bfcfcce1` | NON-CONFORMING: AR-L02-27..31, guía ([literal](I-74-L02-architect-conf1.md)) | CONFORMING, CC-01..06 ([literal](I-74-L02-coordinator-conf1.md)) | decisiones §23, guía §18 |
| 2 | `503cbaf8` | NON-CONFORMING: AR-L02-28 sin resolver; AR-L02-32 ([literal](I-74-L02-architect-conf2.md)) | CONFORMING, CC-07 ([literal](I-74-L02-coordinator-conf2.md)) | decisiones §24, guía §19 |
| 3 | `e6b4b090` | CONFORMING, AR-L02-33 ([literal](I-74-L02-architect-conf3.md)) | CONFORMING, CC-08 y CC-09 ([literal](I-74-L02-coordinator-conf3.md)) | decisiones §25, guía §20 |
| 4 (acotada a `e6b4b090..8585cca1`) | `8585cca1` | **CONFORMING**, sin desviaciones ([literal](I-74-L02-architect-conf4.md)) | **CONFORMING**, sin desviaciones ([literal](I-74-L02-coordinator-conf4.md)) | decisiones §26 |

Todas las desviaciones fueron de la guía OV, y ninguna del producto.

| ID | Estado |
|---|---|
| READY-01..05 | Cumplidos: §16, revalidados a las 13:43:00Z. READY-03 queda sin REQUIRED abierto: AR-L02-27..33 y CC-01..09 se cerraron en las conformidades 1 a 4 |
| READY-06 | Cumplido: Architect y Coordinator dan `CONFORMING` sobre `fb59d858`, con la guía de §20 |
| READY-07 | Cumplido: producto en `fb59d858`, árbol limpio (0 líneas a las 13:43:00Z) y ningún cambio ni commit de producto pendiente. `git diff fb59d858 HEAD -- src tests` sale vacío. HEAD es el commit de documentos sobre el Candidato |
| READY-08 | Cumplido: OV-01..OV-08 de V3 §16 siguen asignadas a I-74-L02, todas para este SHA, y no se retiró ninguna. La guía es la de §20, que sustituye a §§17-19, y la identidad de los DLL está en §20.1, comprobada otra vez abajo |
| READY-09 | Cumplido. Blob acordado `4c7052b3`; el Freeze `7e138a66` solo cambia la línea 3 (blob `277e0727`), igual en `fb59d858` y en el HEAD documental. Ningún commit tocó V3 desde el Freeze. Sin A-n. Unidad V2 sin fuente V1. Decisiones y evidencia solo con secciones añadidas al final: 0 líneas borradas en `docs/automation` desde `7e138a66` |

```text
Candidate SHA:         fb59d8588d61fcc764f775e21a3234e2e5fcd5a6
Arbol limpio:          SI (0 lineas antes de los builds y despues de UI Full, §15; 0 lineas a las 13:43:00Z)
SDK resuelto:          8.0.423 (%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe)
Core Full local:       PASS  21026 superadas, 0 fallos, 403 omitidas, 21429 total (11:56:22Z-12:06:26Z)
UI Full local:         PASS  3723 superadas, 0 fallos, 48 omitidas, 3771 total (12:06:26Z-12:19:25Z)
Debug UI build:        PASS  0 errores, 0 advertencias
Debug Plugin build:    PASS  0 errores
CI exact SHA:          GREEN  run 48544412309, event=push, ref=refs/heads/architecture/ampliacion-sistema-parametrico-l02,
                       head_sha=fb59d858, 4 jobs success (Tests, UI Tests, Build UI, Build Plugin)
CI documentos:         GREEN  bfcfcce1 (48545683448), 503cbaf8 (48551575373), e6b4b090 (48556058759), 8585cca1 (48558253865)
Diff de producto:      21 archivos de src (50bac487..fb59d858), todos en la allowlist de V3 §14 (§16)
Cobertura:             segun la cadencia de WORKFLOW §11.5 (comprobacion de Cobertura del Candidato en el flujo de integracion)
Owner validation:      required; pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json), 525149 bytes, 2026-12-08 14:10:28 -06:00,
                       SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1
DLL de la OV:          D:\i74-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
                       InformationalVersion 1.0.0+fb59d8588d61fcc764f775e21a3234e2e5fcd5a6
                       SHA-256 561DCF0287C5079240B4CE39CF6078748B2D871ABF4135EDF6821623DD80BF0C (501760 bytes, 2026-12-10 06:22:34 -06:00)
                       worktree D:/i74-l02-ov en fb59d858, limpio (comprobado a las 13:43Z, con los SHA-256 de abajo sin cambios)
                       RackCad.UI.dll          SHA-256 A87F978634CD1627D50E05157E64E79110AC6D29E927439414CA4B1C7B2DA51C
                       RackCad.Application.dll SHA-256 589276AC531482B597A3816610620B1D6C58DAEC5AAF562C788C8CB1327C83E3
                       RackCad.Domain.dll      SHA-256 704CE3CFCF340D92278A87337267A5992DD331F3F317C08D3EE76C1DA0B130AE
DLL base (Parte A):    D:\main-dll\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
                       InformationalVersion 1.0.0+50bac487665e1ab00b82ea2f6fcbe1f0984ef03f
                       SHA-256 1C3AB653E79A9B19D8789FFCE5BCE11CA346FD384D02DC5AA6AAA529475565CD
```

```text
FINAL_CANDIDATE_SHA:   fb59d8588d61fcc764f775e21a3234e2e5fcd5a6
Owner validation:      pending
```

**Alcance del Candidato:**
- `FINAL_CANDIDATE_SHA` es el SHA de **producto**. Los commits posteriores de la rama solo tocan documentos y no son el Candidato. Es el criterio del Lote 01 y de I-71 e I-73.
- Esta evidencia vale para la Owner Validation solo mientras no cambien el SDK, el árbol limpio, la versión de AutoCAD y la biblioteca de bloques.
- La sesión no hizo smoke técnico en AutoCAD, porque la autorización del Lote 02 no permite operar AutoCAD del Owner.
- La Owner Validation OV-01..OV-08 es del Owner y sigue la guía de §20, con el checklist de §§5-7 de la [guía manual](../../guias/validacion-manual-autocad.md).
- No se hereda ninguna dispensa del Lote 01. En particular, la del DLL combinado no se hereda: la OV se hace con el DLL de este Candidato.

**Seguimientos (no bloquean):**
- Si en OV-03 (10) hace falta `REGEN`, el caso pasa al Coordinator como seguimiento de I-64 F4-S2-03 (`9abc1320`), no de este lote (Coordinator, conformidad 4).
- Siguen pendientes los comentarios de `SelectiveEditorView.xaml:114-116` y `.xaml.cs:82` (§23).
- El Owner anota en OV-06 el orden de las etiquetas.
- El residual de X-L02-1 sigue aceptado.
- Ninguna prueba ejerce las cotas ni el repintado tras `U`, porque necesitan AutoCAD. OV-01..OV-03 son su primera medición real: el Owner anota el texto exacto de cada cota.

**Estado: READY FOR OWNER VALIDATION.** La Owner Validation y la integración en `main` no están autorizadas por la orden de implementación del Lote 02.

## 22. Smoke técnico de la sesión: OV-01..OV-08 en AutoCAD sobre `fb59d858` (2026-12-10)

Clasificación T4: `MEASURED`. **No es la Owner Validation.**

**Orden.** El 2026-12-10 la sesión ofreció en el chat hacer ella misma un smoke técnico de OV-01..OV-08, y el Owner respondió: «Sí, hazlo». §21 dice que la sesión no hizo smoke técnico. Era cierto al declarar el Candidato; esta sección lo añade después, por esa orden. El smoke no cambia `FINAL_CANDIDATE_SHA` ni READY-01..09. La Owner Validation sigue pendiente, y el Owner decide si acepta este smoke y con qué alcance.

```text
Fecha y zona:          2026-12-10, 14:32-15:27 -06:00
Validador:             sesion Claude (smoke tecnico; no es la Owner Validation)
Iniciativa / rama:     I-74-L02 / architecture/ampliacion-sistema-parametrico-l02
Commit (Candidato):    fb59d8588d61fcc764f775e21a3234e2e5fcd5a6
Worktree del DLL:      D:\i74-l02-ov en fb59d858, limpio antes y despues
Ruta del DLL Debug:    D:\i74-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
SHA-256 del DLL:       561DCF0287C5079240B4CE39CF6078748B2D871ABF4135EDF6821623DD80BF0C (= §20.1; comprobado otra vez al terminar)
DLL base (Parte A):    D:\main-dll\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
                       SHA-256 1C3AB653E79A9B19D8789FFCE5BCE11CA346FD384D02DC5AA6AAA529475565CD (= §20.1)
Version de AutoCAD:    AutoCAD 2025, acad.exe R25.0.171.0.0
AutoCAD usado:         instancia abierta por la sesion, un solo proceso cada vez (Parte A pid 12724; Partes B y C pid 35364).
                       Ningun AutoCAD abierto al empezar. NETLOAD del Candidato: aviso de seguridad respondido «Load Once»
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg, 525149 bytes
                       SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1 (sin cambio al terminar)
settings.json:         respaldado antes de empezar; SHA-256 9E04B9647F4D33E19EF5661B04DC598AA5421AF9B691504DC3064CABDC28AA4A
                       antes y despues (identico)
DWG / escenario:       Parte A: dibujo nuevo (INSUNITS = 1) -> OV08-legado.dwg (330366 bytes,
                       SHA-256 41532CEEF9FABB9A7900D6D68000A3B07B24C1ABB026E81DCA5F017D9D0BF0DB, sin cambio al terminar).
                       Parte B: dibujo nuevo (INSUNITS = 1), guardado en OV-05 (3) como OV-B.dwg. Parte C: OV08-legado.dwg.
                       Todo en D:\l02-smoke, fuera del repositorio
Metodo:                clics y teclado por control de pantalla; puntos de insercion tecleados en la linea de ordenes;
                       dibujos nuevos, guardar, abrir y salir por COM. Paleta RackCad en otro monitor durante la prueba
                       y devuelta a su posicion al terminar. Capturas locales, no versionadas (repositorio publico)
```

| OV | Resultado | Lo medido, en breve |
|---|---|---|
| OV-01 | PASS | `HOLG` 3 → 3.5 redibuja `B` y `A`: larguero 94.5 in en los dos, cotas 94.50 / 94.50; `RACKBOMTOTAL` 94.5 in ×24 «A, B» |
| OV-02 | PASS | `=HOLG-3` en la vertical de `B`: «En vigor: 0 in», separación N2→N3 64 in (S − 6), cadena 60.61 / 64.00 / 64.00, total 216.00; el clásico solo muestra el aviso Legacy |
| OV-03 | PASS | Rechazos de `HOLG` = 3 con medio frente (página, «Actualizar todo» y campo) con el texto de la guía; `HOLG` 3.75 → F2 95.25 en las dos frontales; `U` lo deshace a 96.00 **sin `REGEN`** |
| OV-04 | PASS | `=HOLG` sin confirmar bloquea «Actualizar», biblioteca y layout con el texto de la guía; Escape, «Descartar» y cerrar vuelven a `4` «Literal» «Limpio» |
| OV-05 | PASS | `=HOLG*1.23456` → «En vigor: 4.938 in»; «Desvincular» → `4.938`; tras guardar, cerrar y reabrir, `4.93824` es «Limpio» y `4.938` es «Modificado», también tras el «Actualizar» del clásico |
| OV-06 | PASS | `MEDIDA` en peralte y dos holguras de `C`: «Racks que la usan» y la pregunta de «Desvincular todos y eliminar…» nombran las tres; ni «Otra propiedad» ni «Tolerancia horizontal» |
| OV-07 | PASS | Rack nuevo `D`: holguras de número hasta insertar; `=HOLG` rechazado; `2,5` rechazado con «usa punto decimal», sin «En vigor: 2.5 in» ni «25 in» |
| OV-08 | PASS | DWG de la base: `=HT` y `=HT + 1` editables («=» abre la lista), sin «solo lectura»; `HT` = 3 rechazado («No se escribió nada …»), no «Variables escritas …»; el clásico da las mismas líneas que A4 |

### 22.1. Parte A, con el DLL de la base

- Dibujo nuevo por COM (`INSUNITS` = 1). `NETLOAD` del DLL de la base: cargó sin aviso de seguridad.
- A1: «Variables» › «Nueva variable» `HT` / `4` / Enter / «Actualizar» → «Variables escritas en el dibujo: 1 cambio; no se redibujó ningún rack.».
- A2: «Nuevo» › «Selectivo en esta ventana», `L`, «Insertar con 3 vistas» (frontal 0,0; lateral 350,0; planta 0,-250) → «RackCad ID18: COMPLETED (3/3)». En la base, el editor se cerró solo tras insertar.
- A3: `L` › «Matriz» › F1 › «Partir el frente»: «(resto) ≈ 92.5 in», poste intermedio «≈ 3.5 in». Tramo 1 = 91.5 → «(resto) ≈ 1 in». «Aplicar tramos», «Actualizar» → «Limpio».
- A4: `RACKEDITAR`, frontal de `L`. «Horizontal (in)»: `=` y `HT = 4 [f34f6523]` con el ratón. «Holgura vertical (in)»: `=HT+1` Enter. Líneas de estado: «Holgura vertical · formula: =HT + 1 = 5 · el literal de este rack queda congelado en 6.» y «Tolerancia horizontal · variable: HT = 4 · el literal de este rack queda congelado en 4.». «Actualizar» → aviso Legacy y «RackCad: sistema actualizado; sus vistas se redibujaron (frontal x1, lateral x1, planta x1).», sin error.
- A5: COM `SaveAs` `D:\l02-smoke\OV08-legado.dwg`; `Quit()`.

### 22.2. Parte B, con el Candidato

Preparación (§20.2): `HOLG` = 3 → «Variables escritas en el dibujo: 1 cambio; no se redibujó ningún rack.».

**OV-01.**
- (1) `A` (0,0 / 350,0 / 0,-250) y `B` (700,0 / 1050,0 / 700,-250), con Cotas «Estándar» → COMPLETED (3/3) cada uno. Antes de insertar, notas «A los lados de cada tarima. Se vincula una vez insertado el rack.» y «Sobre cada tarima. Se vincula una vez insertado el rack.». Frontales: 96.00 / 96.00, total 199.00; cadena 66.61 / 70.00 / 70.00 / 70.00, total 240.00.
- (2) `A`: horizontal «Variable de proyecto «HOLG»», «En vigor: 3 in», «Desvincular» con la ayuda «La holgura horizontal queda como un número: el valor en vigor, completo.». Vertical `=HOLG * 2`, «Fórmula», «En vigor: 6 in». «Largo del larguero» 93 in. «Actualizar» → «Limpio».
- (3) `B`: horizontal «En vigor: 3 in». «Actualizar» → «Limpio».
- (4) Releer: «A · Holgura horizontal», «B · Holgura horizontal». `HOLG` = 3.5 → «Variables escritas en el dibujo: 1 cambio; se redibujaron B y A. Un «U» en AutoCAD lo deshace todo.».
- (5) `A`: 3.5 / 7 / «94.5 in». `B`: 3.5 / «94.5 in»; vertical «Literal», «En vigor: 6 in». Frontales: 94.50 / 94.50 en las dos, total 196.00; separación de `A` 72.00 y de `B` 70.00.
- (6) `RACKBOMTOTAL` → «Larguero escalón calibre 14 con ménsula 3 remaches · P4», 94.5 in, 24, «A, B». Coincide con el dibujo.

**OV-02.**
- (1) `HOLG` = 3 → «… se redibujaron B y A …». Frontales 93.00 / 93.00.
- (2) Frontal de `B` antes: N2→N3 = 70.00, y el editor da «Separación N2 → N3» 70 in (= S). `=HOLG-3` Enter → caja `=HOLG - 3`, «Fórmula», «En vigor: 0 in», sin rojo; «Separación N2 → N3» 64 in. «Actualizar» → «Limpio».
- (3) Frontal de `B`: cadena 60.61 / 64.00 / 64.00, total 216.00, así que N2→N3 = 64 = S − 6. Reabierto: `=HOLG - 3`, «En vigor: 0 in».
- (4) Releer: sin «Referencias rotas».
- (5) `RACKEDITAR` sobre `B`: la línea de órdenes solo muestra el aviso Legacy. Estado: «Holgura vertical · formula: =HOLG - 3 = 0 · el literal de este rack queda congelado en 6.» y «Tolerancia horizontal · variable: HOLG = 3 · el literal de este rack queda congelado en 4.». «Cerrar» sin guardar.

**OV-03.**
- (1) `HOLG` = 4 → «… se redibujaron B y A …».
- (2) `A` › «Matriz» › F1 › «Partir el frente»: «(resto) ≈ 92.5 in», poste «≈ 3.5 in». Tramo 1 = 91.5 → «(resto) ≈ 1 in». «Aplicar tramos», «Actualizar» → «Limpio».
- (3) `HOLG` = 3 → «No se escribió nada: El rack 47a97fdd-b44c-4784-ac85-e63fec3d79ef (A) no admite el cambio de variables: con la holgura horizontal que le daría, el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: los tramos suman 91.5 in y el poste intermedio ocupa ≈ 3.5 in; el frente mide ≈ 93 in y no queda resto para el último tramo. No se escribió nada: ajusta antes sus tramos.». El borrador conserva «3 in (antes 4)».
- (4) «Actualizar todo (1)» → «No se escribió nada: falló «Variables». El rack 47a97fdd-… (A) no admite …», con la fila «Variables (Variables) · No se pudo escribir».
- (5) «Descartar»; releer → `HOLG` = 4.
- (6) `A`, horizontal `3` Enter → «No se aplicó la holgura horizontal de 3 in: el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: los tramos suman 91.5 in y el poste intermedio ocupa ≈ 3.5 in; el frente mide ≈ 93 in y no queda resto para el último tramo. Ajusta antes sus tramos en «Matriz» (inspector del frente).». «Actualizar» inactivo. Escape → `=HOLG`, «Limpio».
- (7) Antes: F2 = 96.00 en las dos frontales. `HOLG` = 3.75 → «Variables escritas en el dibujo: 1 cambio; se redibujaron B y A. Un «U» en AutoCAD lo deshace todo.».
- (8) Sin órdenes ni zoom: F2 = 95.25 en las dos frontales, totales 197.50. `A`: «En vigor: 3.75 in», «Largo del larguero» 95.25 in, F1 «(resto) ≈ 0.25 in».
- (9) `U` en la línea de órdenes → «RACKVARIABLESAPLICAR».
- (10) Sin zoom ni encuadre: F2 = 96.00 en las dos frontales, totales 199.00. **No hizo falta `REGEN`.** Releer: `HOLG` = 4. `A`: «En vigor: 4 in», 96 in, F1 «(resto) ≈ 1 in».

**OV-04.**
- (1) `C` (1400,0 / 1750,0 / 1400,-250) → «RackCad ID18: COMPLETED (3/3). BATCH_COMPLETED». Tras cerrar y abrir con «Editar aquí»: horizontal `4`, «Literal», «En vigor: 4 in», «Limpio».
- (2) `=HOLG` sin confirmar (la lista muestra «HOLG = 4 [8cd3959b]») → «Modificado».
- (3) «Actualizar» inactivo. Bajo la cabecera: «Holgura horizontal: Confirma el valor con Enter o cancélalo con Escape». Al salir el foco, bajo la caja: «Confirma el cambio de fuente con Enter o cancelalo con Escape.».
- (4) «Más» › «Guardar en biblioteca…» → «No se puede guardar en la biblioteca: «Holgura horizontal» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.».
- (5) «Restaurar layout…» → «No se puede restaurar el layout: «Holgura horizontal» tiene un valor sin confirmar: confírmalo con Enter o cancélalo con Escape.».
- (6) Escape en la caja → `4`, «Literal», «Limpio», «Sin cambios que escribir.».
- (7) `=HOLG` sin confirmar y «Descartar» → «Borrador descartado: se muestra lo último que se leyó del dibujo o se escribió en él desde este editor.».
- (8) `=HOLG` sin confirmar y «Cerrar el editor» → «El borrador tiene cambios que no están en el dibujo. Si cierras el editor, se pierden. ¿Descartarlos y cerrar?», con «Descartar y cerrar» y «Cancelar».
- (9) Reabierto: `4`, «Literal», «En vigor: 4 in», «Limpio».

**OV-05.**
- (1) `B`, vertical `=HOLG*1.23456` Enter → `=HOLG * 1.23456`, «Fórmula», «En vigor: 4.938 in». «Actualizar» → «Limpio».
- (2) «Desvincular» → `4.938`, «Literal», «En vigor: 4.938 in». «Actualizar» → «Limpio». Cotas frontales sin cambio (66.61 / 70.00 / 70.00).
- (3) COM `SaveAs` `D:\l02-smoke\OV-B.dwg`, `Close(false)`, `Documents.Open`, `RACKCAD`. `B`: horizontal `=HOLG` «En vigor: 4 in»; vertical `4.938` «Literal» «En vigor: 4.938 in»; «Limpio».
- (4) `4.938` Enter → «Modificado»; `4.93824` Enter → «Limpio».
- (5) «Insertar vista…» › «Planta» › «Insertar 1 vista», punto 700,-600 → «RackCad ID18: COMPLETED (1/1).». Reabierto como en (3).
- (6) `RACKEDITAR` sobre `B`: «Holgura vertical · literal: el valor es de este rack.» y «Tolerancia horizontal · variable: HOLG = 4 · el literal de este rack queda congelado en 4.». «Actualizar» sin cambios → «RackCad: sistema actualizado; sus vistas se redibujaron (frontal x1, lateral x1, planta x2).», sin error.
- (7) Reabierto: `4.93824` Enter → «Limpio»; `4.938` Enter → «Modificado». «Descartar».

**OV-06.**
- (1) «Nueva variable»: `MEDIDA`, `3`, Enter, «Actualizar» → «Variables escritas en el dibujo: 1 cambio; no se redibujó ningún rack. …».
- (2) `C`: «Peralte del poste», «Holgura horizontal» y «Holgura vertical», cada una con `=` y `MEDIDA` elegida en la lista («MEDIDA = 3 [2b17f1dc]»). Las tres: «Variable de proyecto «MEDIDA»», «En vigor: 3 in». «Actualizar» → «Limpio».
- (3) Releer. `MEDIDA`: «C · Holgura vertical, Holgura horizontal, Peralte del poste». `HOLG`: «A · Holgura horizontal» y «B · Holgura horizontal».
- (4) «Desvincular todos y eliminar…» → «¿Desvincular todos y eliminar «MEDIDA»? El rack que la usa deja de seguirla y conserva su valor de ahora, 3 in: C (holgura vertical, holgura horizontal, peralte del poste). Después se elimina la variable. Va al borrador: el dibujo no cambia hasta «Actualizar».». «Cancelar».
- Orden anotado: en (3) y en (4), vertical, horizontal, peralte.

**OV-07.**
- (1) `D`: holguras `4` y `6`, campos de número sin lista, sin «Literal» ni «En vigor». Notas: «A los lados de cada tarima. Se vincula una vez insertado el rack.» y «Sobre cada tarima. Se vincula una vez insertado el rack.».
- (2) `=HOLG` Enter → «Holgura horizontal: debe ser un número mayor o igual que cero.»; no se abre ninguna lista.
- (3) `4` Enter, sin aviso.
- (4) «Insertar con 3 vistas» (2100,0 / 2450,0 / 2100,-250) → «RackCad ID18: COMPLETED (3/3). BATCH_COMPLETED». Notas del editor de la inserción: «A los lados de cada tarima. Para vincularlo, ciérralo y vuelve a abrirlo.» y «Sobre cada tarima. Para vincularlo, ciérralo y vuelve a abrirlo.».
- (5) «Cerrar el editor», «Editar aquí»: `4` «Literal» «En vigor: 4 in»; `6` «Literal» «En vigor: 6 in»; `=` abre la lista; Escape → `4`, «Limpio».
- (6) `2,5` Enter → ««2,5» no es un número válido: usa punto decimal.», «En vigor: 4 in». Escape → `4`, «Limpio».

### 22.3. Parte C, con el Candidato, en el AutoCAD de la Parte B

**OV-08.**
- (0) COM `Documents.Open` `D:\l02-smoke\OV08-legado.dwg`; `RACKCAD`: lista «L».
- (a) `L`: horizontal `=HT`, «Variable de proyecto «HT»», «En vigor: 4 in», «Desvincular»; vertical `=HT + 1`, «Fórmula», «En vigor: 5 in», «Desvincular»; «Limpio». En cada caja, `=` abre la lista («HT = 4 [f34f6523]») y Escape la devuelve a su texto con «Limpio». Ningún «… en esta ventana es de solo lectura.».
- (b) `RACKVARIABLES`, releer, `HT` = `3` Enter, «Actualizar» → «No se escribió nada: El rack d24f3696-23c4-4891-9471-277045cf87ac (L) no admite el cambio de variables: con la holgura horizontal que le daría, el medio frente de F1 dejaría de caber, porque el largo del larguero depende de la holgura horizontal. No cabe: los tramos suman 91.5 in y el poste intermedio ocupa ≈ 3.5 in; el frente mide ≈ 93 in y no queda resto para el último tramo. No se escribió nada: ajusta antes sus tramos.». «Descartar» → `HT` = 4; `L` con «En vigor: 4 in» y «En vigor: 5 in».
- (c) `RACKEDITAR` sobre `L`: «Holgura vertical · formula: =HT + 1 = 5 · el literal de este rack queda congelado en 6.» y «Tolerancia horizontal · variable: HT = 4 · el literal de este rack queda congelado en 4.», iguales a A4. «Actualizar» sin tocar → «RackCad: sistema actualizado; sus vistas se redibujaron (frontal x1, lateral x1, planta x1).», sin error. «Editar aquí»: `L` como en (a), «Limpio».

### 22.4. Checklist §§5-7 de la [guía manual](../../guias/validacion-manual-autocad.md)

Alcance: Selectivo y variables de proyecto, lo que toca L02.

- **Cubierto por OV-01..OV-08:**
  - NETLOAD y menú;
  - colocación con puntos tecleados;
  - actualización en sitio sin mover copias;
  - round-trip tras reabrir (OV-05 (3));
  - vistas ligadas: los cambios de variable redibujan todas las vistas, y la planta añadida a `B` queda enlazada («planta x2»);
  - `RACKBOMTOTAL` (OV-01);
  - legacy (OV-08).
- **§5.5, segundo round-trip del legacy: PASS.**
  - Tras OV-08 (c), COM `SaveAs` como `D:\l02-smoke\OV08-legado-2.dwg`, cierre y reapertura.
  - `L`: `=HT` «Variable de proyecto «HT»» «En vigor: 4 in»; `=HT + 1` «Fórmula» «En vigor: 5 in»; «Limpio».
- **§5.7, `RACKDUPLICAR` de un rack con vínculos: PASS.**
  - En `OV-B.dwg`, duplicada la frontal de `A` en 0,-1200 → «RackCad: copia 'A - copia' colocada.» y «RackCad: 1 copia(s) independiente(s) de 'A'.».
  - `HOLG` · «Racks que la usan»: «A · Holgura horizontal», «B · Holgura horizontal», «A - copia · Holgura horizontal».
  - `HOLG` = 3.75 → «Variables escritas en el dibujo: 1 cambio; se redibujaron A - copia, B y A. …». La frontal de la copia: 95.25 / 95.25, total 197.50.
  - La copia conserva «F1 ½», `=HOLG` («Variable de proyecto «HOLG»», «En vigor: 3.75 in») y `=HOLG * 2` («Fórmula», «En vigor: 7.5 in»).
- **No ejecutado** (fuera de L02):
  - otros sistemas;
  - cola de vistas con Esc;
  - exportación CSV/XLSX;
  - las demás variantes de `RACKDUPLICAR` (UCS girado, selección mixta, Paper Space, MAJOR futuro, `UNDO` tras varios destinos);
  - `RACKPROYECTAR`;
  - cotas por tipo de vista (§5.8).

### 22.5. Observaciones, incidencias y desviaciones

**Observaciones** (no son FAIL ni criterio de ninguna OV):
1. **Editor de la inserción** (OV-01, OV-04, OV-07).
   - Tras insertar, la ventana avisa «AutoCAD insertó el rack nuevo «X» con 3 vistas…».
   - El rack queda en la lista con «Cerrar»; al elegirlo se ve el editor de la inserción, con las notas «… Para vincularlo, ciérralo y vuelve a abrirlo.».
   - Es lo que pide OV-07 (4). En la base (Parte A), el editor se cerraba solo.
2. **OV-03 (10): no hizo falta `REGEN`.** El seguimiento de §21 sobre I-64 F4-S2-03 no se activa.
3. **OV-04 (6): aviso rojo que se queda.** El aviso rojo de (5) sigue bajo la cabecera hasta la siguiente acción, aunque el estado ya es «Limpio».
4. **OV-06 (1): texto de ayuda desactualizado.** Con la variable nueva aún sin escribir, el inspector dice «Una variable nueva no la usa ningún rack. Hoy un rack se vincula en el editor clásico de Selectivo (RACKEDITAR), con «=».», aunque el editor nuevo ya vincula (OV-06 (2)).
5. **OV-07 (6): dos textos distintos.** Bajo la cabecera aparece «Holgura horizontal: '2,5' no es un numero valido.», sin tildes y con comillas simples. Bajo la caja aparece el texto de la guía.
6. **Cotas de OV-01..OV-03** (el seguimiento de §21 pedía anotarlas): el texto de cada cota está arriba.

**Incidencias del operador** (no del producto):
- **OV-02 (1): clic fuera de sitio.** Un clic cayó en el área de dibujo y abrió una ventana de selección de AutoCAD. La ventana RackCad avisó «Hay un comando en curso en AutoCAD: terminálo o cancélalo (Esc) y vuelve a intentarlo.». Se canceló con Escape en la línea de órdenes y se repitió el paso; el dibujo no cambió.
- **OV-03 (9): `U` por la línea de órdenes.** Se dio con dos clics en la línea de órdenes, `U` y Enter, en vez de un clic en el área de dibujo.
- **OV-07 (4): cómo se miró el editor «sin cerrarlo».** Fue con «Entendido», «Volver a leer la lista» y `D`, que estaba abierto en la ventana.

**Formato de evidencia (guía §7).**

```text
Checklist ejecutado:
- [x] NETLOAD y menu
- [x] dibujo / colocacion
- [x] actualizacion en sitio
- [x] round-trip tras reabrir DWG
- [x] vistas ligadas / multivista
- [x] BOM y consolidado (RACKBOMTOTAL; sin exportacion CSV/XLSX)
- [x] persistencia / legacy
- [x] escenarios especificos de la iniciativa (OV-01..OV-08)
Resultado por punto:   OV-01..OV-08 PASS; §5.5 segundo round-trip legacy PASS; §5.7 RACKDUPLICAR con vinculos PASS
Fallos y severidad:    ninguno del producto; observaciones 1-6 de §22.5
Evidencia adjunta:     esta seccion; capturas y registro locales en D:\l02-smoke (no versionados)
Resultado global:      smoke tecnico PASS (no es la Owner Validation)
Confirmacion explicita del validador: no aplica; la Owner Validation la declara el Owner
```

```text
FINAL_CANDIDATE_SHA:   fb59d8588d61fcc764f775e21a3234e2e5fcd5a6 (sin cambio)
Owner validation:      pending
```

**Estado: READY FOR OWNER VALIDATION.** El Owner puede aceptar este smoke y con qué alcance; la Owner Validation y la integración en `main` siguen reservadas al Owner.
