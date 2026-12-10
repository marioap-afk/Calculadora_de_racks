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
