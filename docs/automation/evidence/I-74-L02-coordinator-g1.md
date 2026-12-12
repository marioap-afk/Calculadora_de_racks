# I-74-L02 — Revisión del Coordinator, G1 sobre `dedf286e` (literal)

Revisor: subagente Claude de propósito general, nuevo (sin el contexto de las rondas de diseño), de solo lectura sobre el repositorio.
Lo lanzó la sesión del Implementador el 2026-12-10 con acceso de lectura al worktree desacoplado `D:/l02-wd` en `dedf286e`, donde podía
compilar y correr pruebas focales; no escribió en ningún repositorio. Duración 1174 s; 100 llamadas a herramientas. Corrió en paralelo con
las suites completas del gate (en `D:/i74-l02`) y con la revisión del Architect, sin conocer sus resultados.

Lo que sigue es su informe final, sin cambios. Las entidades HTML de la transcripción (`&gt;`, `&lt;`) se restituyen como `>` y `<`.

---

VEREDICTO G1: ACCEPTED WITH CONDITIONS

## Hallazgos

**CG1-01 — MINOR — Ninguna prueba hace que la holgura horizontal sea el disparo frente a `A₀`**

- **Dónde.**
  - `tests/RackCad.Tests/RegistryCommitAccreditationTests.cs:524-538` (`REPARAR_LA_TOLERANCIA_ROTA_Y_CAMBIAR_X_…`).
  - `tests/RackCad.Tests/RegistryCommitAccreditationTests.cs:756-771` (`VINCULAR_DESDE_EL_CLASICO_SOBRE_UNA_HOLGURA_ROTA_CON_EL_PERALTE_EN_AMBITO_PASA`).
  - Contrato: `docs/initiatives/I-74-L02-proposal-v3.md:328` (fila de §11) y `:373` (P-L02-14).
- **Lo que vi.**
  - En Core solo dos racks llevan rota la entrada de la tolerancia: `:528` y `:701`. En los dos el disparo es X, es decir, el peralte. Lo comprobé con grep de `ToleranceToken, Missing` en `tests/RackCad.Tests`.
  - La fila de §11 dice: «Para la horizontal, que ahora es un `Input`: si su efectivo nuevo difiere del literal congelado de `A₀`, la guarda mide (`Broken(Fit(A₀), Fit(E))`); si no difiere, pasa». Ninguna prueba ejerce esa rama.
  - `:757` cubre solo la holgura vertical. Es K en el mapa (`g1-map.md`, fila de P-L02-14 en `:576`).
  - Las decisiones §15 admiten que la fila REPARAR no cae con S-PROP, porque el rack sigue en ámbito por el peralte. S-RET solo vigila el recordatorio.
- **Por qué contradice el contrato.**
  - Es la única regla de V5 que §11 cambia para la horizontal, y se queda sin RED.
  - Ninguna prueba detecta un mutante que construya `A₀` con la tolerancia del candidato, ni uno que ignore la tolerancia cuando el estado previo es `A₀`. REPARAR sigue cayendo por el peralte.
  - Al leerlo, el producto es correcto:
    - `RegistryCommit.cs:434-448` congela el literal al quitar las entradas `Missing`.
    - `RegistryCommit.cs:452` y `:482-494` comparan cada `Input`, valor exacto, contra `A₀`.
  - Es un hueco de prueba, no de producto. No lo medí: hacerlo exige escribir una prueba en el repositorio.
- **Cambio requerido.** Solo pruebas, en una clase de §13 que está en la allowlist.
  - **(a) C\*.** Un rack partido con `(ToleranceToken, Missing)` y `(PeralteToken, X)`. Un plan `None` de `ProjectVariableMutationPreflight.Link` vincula la tolerancia a una variable que difiere del literal congelado y deja F1 sin caber. Debe dar:
    - `RequiresReread`;
    - `Blocked`, con un error que contiene «con la holgura horizontal que le daría» y «el medio frente de F1 dejaría de caber», y que termina en « Reparar el rack deja gobernar el valor congelado de su holgura horizontal.» (V3 §8, cuarta viñeta);
    - `Changed` nulo y `RegistryWrites` 0.
  - **(b) Control.** El mismo plan con una variable igual al literal congelado pasa.
  - Hay que medir que (a) cae por aserción con S-PROP y pasa en el producto, y que (b) pasa con sabotaje y sin él. Se registra en el mapa y en la evidencia §5.
  - Si (a) falla contra el producto, el hallazgo sube a BLOCKER y el veredicto pasa a CHANGES REQUIRED.

## Comprobado sin hallazgo

**Identidad**
- `git -C D:/l02-wd rev-parse HEAD` da `dedf286e8aa6d5ab0ff8f1bd756dbfc1b328d567`. El árbol estaba limpio antes y sigue limpio después de mi build.
- `50bac487` es ancestro de HEAD.
- Freeze: la V3 pasa de `4c7052b3` (en `53c15d9f`) a `277e0727` (en `7e138a66`) con un solo hunk, `@@ -1,6 +1,6 @@`, 1/1 líneas. La V3 no cambia hasta `dedf286e`.
- Los merges son `--no-ff` sobre los SHA medidos:
  - `332a7845` = `bd56bd32` + `7b3f1839`
  - `ac55ea4e` = `332a7845` + `feae2510`
  - `92fb65c7` = `ac55ea4e` + `ee7a4740`
  - `5c044715` = `92fb65c7` + `51a71ead`
- `dedf286e` solo toca dos documentos.

**Producto** (leído en el diff y en el código de `dedf286e`)
- **Dominio como dato.**
  - `LinkedPropertyDomains.Accepts` = finito y (`>0` o `>=0`).
  - Descriptores: holguras `NonNegative`, peralte `Positive`. El constructor de 6 argumentos se conserva con `Positive`.
  - Inspección: `BindingInspection.cs:324` y `:441`.
  - Autoría, por contexto y por opciones acreditadas: `LinkedPropertyExpressionAuthoring`.
  - Sesión acreditada:
    - `LinkedPropertyEditSession.cs:134` y `:151` ponen `_domain`; `:590` aplica `AcceptsDomain`.
    - `TrySelect` (`:422`) mira la misma referencia (no-op) antes que el dominio.
    - Efectivo fuera de dominio: `TryGetEffectiveValue` da `false`.
  - Admisión: `SelectiveDraftEditor.AllPosts.cs:200-235`.
- **Sesión sin acreditación y clásico sin proyección.**
  - Las opciones del constructor público llevan dominio nulo: sin dominio al leer y elegir, `Positive` al autorar.
  - `RackSelectiveWindow.xaml.cs:3067-3069` solo usa contexto si lo hay. Los editores vinculables del clásico son solo `ToleranceEditor` y `ClearanceEditor` (`.xaml:179, 187`).
  - El contexto compartido del clásico es `ForProperty(VerticalClearance)`, así que da `NonNegative` a las dos holguras. Coincide con el dominio y no toca el peralte.
- **Opciones y etiquetas.**
  - La lista de opciones no se filtra por dominio.
  - Las etiquetas salen de una sola tabla, `SelectiveLinkedPropertyLabels`. La usan el reconciliador, R1/R2, la guarda, el ítem, `LinkableFields` y `VariablesPageViewModel.PropertyLabel` (que conserva «Otra propiedad» para propiedades desconocidas).
- **Borrador.**
  - `ValueOf`/`PutValue` en `:163` y `:172`.
  - `SetLinkedSource` (`:248-285`) es atómica por propiedad y restaura `previousValue`. La excepción estructural es solo del peralte, y la guarda solo mira `Inputs`.
- **R3.** `RackCadRackDoor.cs:435-440` recorre los `Inputs` pertinentes con el efectivo exacto. `StaleDraftText` está en `:459`.
- **Propagación.**
  - Ámbito por presencia en el autor o en los destinos, para todo plan: `RegistryCommit.cs:336-341` y `:166`, incluido `None`.
  - Disparo exacto: `:452` y `:482`.
  - Fuentes retiradas desde `A₀`: `:448`.
  - `PropagationRefusal`: `:471`.
  - El orden de `Prepare` no cambia.
- **Fronteras del texto vivo.**
  - `SelectiveEditorViewModel.cs:898` y `:909`, `.Insert.cs:103`, `.cs:1929` y la cabecera en `.cs:2558`.
  - `PendingFieldError` (`.Restore.cs:330-348`) la usan Restaurar (`:161`, `:195`, `:224`), `.Library.cs:82` y `.Safety.cs:437`.
  - Duplicar copia lo confirmado: `RackCadWindowViewModel.Drafts.cs:463-471`, a través del snapshot del borrador.
- **Campo de reserva y sintaxis.** El campo literal lleva `LinkLaterText` y el ítem usa sintaxis invariante.
- **L-06.** Los textos del peralte son idénticos a los del Lote 01. Ejemplo: «Rack.…» en `SelectiveLinkedFieldItem.cs:317`, frente a la base `:301`, con «el peralte del poste».
- **`CheckHolgura`.** Conserva sus rótulos de hoy (`SelectiveDraftEditor.cs:961-962`), como pide V3 §4.1.
- **Regla de I-73.**
  - Los ítems vinculables son fijos desde la construcción. Sus opciones solo se reinician en `OnConfirmed`, tras la escritura.
  - El `Rebuild` del callback de cabecera es el patrón de la base (`50bac487`, `:2510-2526`). Solo cambia la fuente del texto pendiente.
- **Sin cambios.** No cambian el Plugin, `RackSelectiveWindow*`, `RackSelectivoCommands.cs` ni `RackCadWindowViewModel*`.

**Allowlist**
- `src`: 20 archivos (+734/−191). Todos están en V3 §14: Application `ProjectVariables/` (10, dos nuevos) y `VentanaRackCad/` (4), y UI `VentanaRackCad/` (6).
- `tests`: 29 archivos (+4020/−36), todos de §13 o de los pines declarados (incluidos los de D-17 y D-19).

**Pruebas**
- **Cobertura.** Leí métodos de cada obligación P-L02-01..22 y 15b, y vigilan lo que declaran. Excepción: la rama de CG1-01.
- **Integridad del RED.** Las pruebas de cada RED no cambian después de su commit:
  - `git diff --stat 363c4775..dedf286e`, `237defbb..dedf286e` y `ee7a4740..dedf286e`: lo único posterior es la adición pura +27/−0 de `7b3f1839`.
  - Los GREEN tocan solo `src` (lista de archivos de cada commit).
- **Base del RED.** Los RED parten de `b0eecd35`, que solo cambia 3 documentos sobre S. S (`git show ba4af9fc`) deja `Accepts` en `> 0` y la etiqueta «Tolerancia horizontal». El RED de `ACCEPTS_…` y de las etiquetas es genuino.
- **Nada debilitado.**
  - Las 36 líneas eliminadas son pines declarados.
  - No hay `Skip =` en los 29 archivos.
  - G10 usa `Trait("Gate","G10-Legacy")`, no `Category=Legacy`, así que corre en el bucle habitual.
- **Las K son caracterizaciones reales.**
  - Clásico: `SelectiveClassicLinkedHolguraTests.cs:245-300` y `:420-482`.
  - Guardas de fuente de G10.
  - `SelectiveDraftEditorGapTests`, con los textos de hoy.
- **Sabotaje WP-X.** Las cifras de la evidencia cuadran entre sí:
  - S-R3: 14 casos = 9 caen + 5 de control.
  - S-PROP: 12 casos = 9 caen + 2 de control + REPARAR.
  - En el mapa, 21 métodos C\* = 10 de P-L02-13 + 11 de P-L02-14 (26 casos).
  - Los dobles de R-7 llaman a `PlanSelectiveApply` y a `RegistryCommit.Prepare` reales.
- **Corrida propia en `D:/l02-wd`.** `dotnet test RackCad.Tests` con un filtro por las 16 clases Core de §13 y tres nombres vecinos: **534 superadas, 0 fallos, 0 omitidas**. El build Debug sin errores.
- **No corrí pruebas UI.** La suite UI completa del gate corre ahora con foco real en `D:/i74-l02`, y abrir ventanas en paralelo la invalidaría.

**Evidencia §§4-5**
- Verificado:
  - los SHA y la cadena de merges;
  - el Freeze y su blob;
  - los conteos de `src` y `tests`;
  - «Plugin ninguno» y «`RackCadWindowViewModel*` no cambia»;
  - 74 C y 21 C\* (recontados en el mapa);
  - UI: RED 3731 y GREEN 3735. La diferencia son los 4 casos de `SelectiveDraftEditorGapTests` (WP-D), que entran después del RED de WP-E.
- No verificable por mí, porque los resultados de las corridas no están versionados:
  - los números de RED (86/41, 149/39, 3731/84);
  - las suites de los GREEN;
  - las corridas de sabotaje.
- 21 K se refiere a métodos nuevos. El mapa tiene 35 filas K porque incluye pines existentes; no las recontamos una a una.

## Decisiones tomadas por la sesión

- **D-14: ACEPTADA.** Con dos ítems de holgura, el texto antiguo nombraría el peralte en el campo de una holgura, contra L-03. Para el peralte el texto es idéntico al de la base. Lo cubre `SelectiveHolguraLinkTests.cs:223`, con el peralte como control.
- **D-15: ACEPTADA.** `RackCadUpdateAllTests` no está en la allowlist. La obligación se cumple en `SelectiveHolguraLinkWindowTests.cs:390`, dentro de `RealFocusWindowCollection`.
- **D-18: ACEPTADA.** Un solo dueño. Solo `ee7a4740` toca G10.
- **Dominio en las opciones acreditadas (`7b3f1839`): ACEPTADA.**
  - Lo exigen V3 §4.4 («por su contexto y por sus opciones») y §9 («ninguna firma vigente cambia»).
  - El constructor y la propiedad son internos. El constructor público da dominio nulo y conserva la conducta de la base. Solo `DirectSelectionOptions` pone el dominio.
  - Que «cayó 3/3 sobre `0eadcfdf`» es plausible por lectura: allí `_domain` era nulo y `TrySelect` aceptaba la variable fuera de dominio. No lo medí.
- **Texto de `TrySelect` fuera de dominio: ACEPTADA.**
  - La sesión no conoce su propiedad, y V3 pide el rechazo con su motivo, no un texto fijo.
  - El texto se muestra bajo el campo que se edita. Los textos de bloqueo sí llevan el título del campo.
  - Si OV lo muestra, conviene añadirlo a la hoja de textos de OV.
- **Fila REPARAR mal tipada y sabotaje S-RET: ACEPTADA como diagnóstico, insuficiente como cobertura.**
  - El diagnóstico es correcto: la fila vigila el recordatorio de V3 §8.
  - S-RET es mínimo y creíble: 1/1 cae con «… su peralte.».
  - No cubre la rama de §11, que queda en CG1-01.
- **Las otras dos de §15 también se aceptan.**
  - `DraftRefusal` y `PropagationRefusal` con `changed` vacío: sus llamadores pasan siempre al menos una propiedad, y la propagación asume el peralte del Lote 01.
  - `ValueOf`/`PutValue` sustituyen las ramas reales del constructor, de `LoadFrom` y de `FinalStatesFor`.

## Condiciones para cerrar G1

1. **CG1-01 resuelto.**
   - Filas (a) y (b) en `RegistryCommitAccreditationTests`.
   - (a) medida: cae por aserción con S-PROP y pasa en el producto. (b) pasa.
   - Mapa y evidencia §5 actualizados.
   - Un commit solo de pruebas y documentos, sin `src`.
   - El Coordinator revisa el diff `dedf286e..<nuevo>`.
2. **CI exacta verde del nuevo SHA de cierre**, registrada con su SHA.
3. **Suites completas registradas con SHA.**
   - Core Full verde, sobre ese SHA.
   - UI Full verde: vale la de `dedf286e` solo si `git diff --name-only dedf286e <nuevo>` muestra únicamente `tests/RackCad.Tests/RegistryCommitAccreditationTests.cs` y documentos. Si no, hay que repetirla.
