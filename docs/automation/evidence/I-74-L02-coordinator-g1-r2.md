# I-74-L02 — Revisión del Coordinator, G1 R2 sobre `b9209630` (literal)

Revisor: el mismo subagente Claude de la revisión de G1 sobre `dedf286e`, reanudado por la sesión del Implementador el 2026-12-10 con
acceso al worktree desacoplado `D:/l02-wd` en `b9209630`. Podía leer y correr pruebas Core focales, pero no pruebas UI, porque la suite
UI completa del gate corría con foco real. No escribió en ningún repositorio; dejó el árbol limpio tras cada sabotaje medido.
Duración 675 s; 43 llamadas a herramientas. Corrió en paralelo con la re-revisión del Architect, sin conocer su resultado.

Lo que sigue es su informe final, sin cambios.

---

VEREDICTO G1 R2: ACCEPTED WITH CONDITIONS

Las correcciones de `b9209630` cumplen la V3 congelada. Lo único pendiente es la medición sobre el nuevo SHA (suites completas y CI exacta), que no puedo hacer yo.

## Hallazgos

No hay hallazgos nuevos: no abro CG1-02.

En R1 acepté el texto genérico de `TrySelect` también para el peralte, y me equivoqué. En la base (`50bac487`), elegir para el peralte una variable que vale 0 o menos pasaba por la admisión y mostraba `InvalidAllPostsPeralteText`. No lo comparé. AR-L02-21 tenía razón: con el texto genérico el peralte cambiaba un texto fuera de las tres excepciones de L-06.

## Comprobado sin hallazgo

**Identidad y estructura**
- HEAD es `b920963030ede5d3f519cad7393ebc29d8315809`. El árbol estaba limpio antes de empezar y quedó limpio después de cada medición (0 líneas en `git status`).
- Cada commit de RED y de pruebas toca solo pruebas: `555d6907`, `e2479aa7`, `8926abe8`, `2b3296ce` y `35b96c60`.
- Cada GREEN toca solo `src`: `b9f71867` y `2f379fd9`.
- Las pruebas de cada RED no cambian después de su commit:
  - `555d6907..b9209630`, en sus dos archivos: sin diff.
  - `2b3296ce..b9209630`, en UI: solo se añade `RackCadUtilitiesTests`.

**CG1-01: resuelto como lo pedí**
- Las filas están en `RegistryCommitAccreditationTests.cs:773-827`: (a) `VINCULAR_LA_TOLERANCIA_ROTA_…` y (b) `EL_MISMO_VINCULO_…`. Afirman lo que pedí: bloqueo, «con la holgura horizontal que le daría», F1 sin caber, recordatorio «… de su holgura horizontal.», `Changed` nulo, 0 escrituras y snapshot intacto. La precondición comprueba que con el literal congelado F1 cabe.
- Lo medí yo en `D:/l02-wd`:
  - Con `wpx-S-PROP.diff` aplicado, (a) falla por aserción («Se esperaba un bloqueo y el resultado fue Unchanged», `:807`) y (b) pasa.
  - Revertido con `git checkout -- src`, las dos pasan (2/2).

**AR-L02-21: resuelto (leí el código del producto)**
- Elegir desde el ViewModel pasa `choice: true` (`SelectiveLinkedFieldItem.cs:164-168`).
- `Conclude` (`:286-301`) y `RefusalText` (`:314-321`) deciden el texto así:
  - si la elección cae fuera del dominio, el peralte dice `InvalidAllPostsPeralteText` y las holguras el motivo de la sesión;
  - una elección o un rechazo de la admisión se dicen tal cual;
  - el resto pasa por `Words`, como en la base.
- Comparar el rechazo con `ReferenceEquals` es correcto por dos razones:
  - `CommitState` (`LinkedPropertyEditSession.cs:619-633`) devuelve la cadena de la admisión sin tocarla;
  - el control emite `Refused` con el error de la sesión sin tocarlo (`LinkedPropertyEditor.cs:193, 354, 361`).
- El texto «La variable «…» vale …» solo lo produce `TrySelect` (`:447`, `:593`).
- Una referencia tecleada sigue el camino de la autoría («La fórmula no es válida: Domain.»). El texto del peralte para `=Z` con Z = 0 no cambia.

**D-21: el ítem reconoce el rechazo por dominio con una sesión de prueba**
- La sesión de prueba (`:326-336`) se abre sobre el mismo estado comprometido y la misma acreditación. No toca el campo, así que la regla de I-73 se respeta.
- Resiste un cambio de texto de la sesión, porque compara contra la salida de la propia sesión.
- `AuthoringContext` nunca es nulo ahí:
  - el ViewModel solo crea ítems con opciones utilizables (`SelectiveEditorViewModel.cs:815-816`);
  - `Reset` solo acepta opciones utilizables (`:236`);
  - `Usable` siempre lleva su contexto (`LinkedPropertyOptions.cs:204`).

**AR-L02-22: resuelto**
- `DirectSelectionOptions` devuelve `AccreditedLinkedPropertyOptions` (`LinkedPropertyAuthoringContext.cs:125`).
- `AccreditedDomainOf` lo reconoce por tipo (`LinkedPropertyOptions.cs:107-110`). No cambia ninguna firma pública. El constructor público sigue sin dominio.

**D-23: el censo es correcto**
- Nadie copia la lista: el clásico la toma tal cual (`RackSelectiveWindow.xaml.cs:3003`), igual que el ítem (`:251`, `:331`) y `OptionsOf` (`:674-675`).
- Además, la ventana y el clásico abren la sesión con el contexto (`:251`; `RackSelectiveWindow.xaml.cs:3067-3069`). Ninguna superficie de producción usa la ruta solo con opciones, así que el límite declarado no se puede alcanzar desde ellas.

**AR-L02-23 a y D-22: atomicidad de `SetLinkedSource`**
- Las restauraciones de `SetLinkedSource` (`SelectiveDraftEditor.AllPosts.cs:248-293`) son las que la prueba nueva exige.
- Medí S-REST (`wpd2-S-REST.diff`). Usé el mismo protocolo que con S-PROP, aunque el mensaje autorizaba explícitamente solo S-PROP; lo declaro.
  - Caen por aserción («Collections differ») los 3 casos nuevos.
  - Los 3 `SetLinkedSourceOf…` anteriores siguen verdes con el sabotaje, lo que confirma el diagnóstico del Architect.
  - Revertido, el árbol queda limpio.
- Que el caso no se alcanza desde la ventana es cierto: `Apply` (`SelectiveEditorViewModel.cs:1982-1990`) recompone o restaura tras cada edición.

**AR-L02-23 b: filas UI con el ítem presente**
- Leí las pruebas nuevas y cuatro diffs de sabotaje: `S-pfe-abrir-guardar`, `S-pfe`, `S-actualizar` y `S-escape`. Cada uno retira la protección solo para las holguras, y las filas aserten con el ítem presente. Es creíble.
- No las ejecuté: son pruebas UI.

**AR-L02-24: resuelto**
- La guía distingue los tres gestos y conserva «con sus textos de siempre» para el peralte.
- FOUNDATIONS limita la sesión intacta a la que no tiene acreditación.
- `ideas-futuras` presenta el disparo solo por el peralte como antecedente de EXP-08.

**Allowlist y regresiones**
- `src` frente a la base: 20 archivos (+815/−197), ninguno nuevo. La ronda toca 5, todos ya en la allowlist.
- `tests`: 29 archivos (+4537/−36). En `dedf286e..b9209630` solo se borran 2 líneas, la firma de `F1FitsAt`, que gana un parámetro opcional.
- No hay ningún `Skip`.
- Plugin, `Systems/` y clásico: 0 archivos.

**Corrida propia y cifras de la evidencia**
- Core focal sobre `b9209630`: las clases de §13 más las vecinas del Lote 01, **532/532, 0 fallos**. No corrí pruebas UI, por la instrucción recibida.
- Recontado y cuadra:
  - mapa §7: 16 métodos (8 C, 4 C\*, 4 K);
  - RED de WP-E2: 19 casos = 16 que caen + 3 controles;
  - UI 3760 = 3735 + 19 + 6;
  - Core no-Legacy 21391 = 21375 + 16.
- Las 4 caídas del RED de WP-A2 son plausibles por lectura: con la lista vacía la autoría caía a `Positive`. No las medí.

## Decisiones §16

| Hallazgo | Disposición | Mi veredicto |
|---|---|---|
| AR-L02-21 | Prevalece L-06 | ACEPTADA |
| AR-L02-22 | La lista acreditada conserva su dominio aunque esté vacía | ACEPTADA |
| AR-L02-23 a | Prueba con escenario real | ACEPTADA |
| AR-L02-23 b | Filas UI medidas con el ítem presente | ACEPTADA |
| AR-L02-24 | Documentación | ACEPTADA |
| CG1-01 | Filas (a) y (b) | RESUELTO |

AR-L02-21 sustituye mi decisión de R1 sobre el texto de `TrySelect`. Para las holguras el texto genérico se mantiene, como aceptamos el Architect y yo.

## Decisiones §17

**D-20: es corrección de un defecto, no una cuarta excepción de L-06.**
- El ítem mostraba como motivo un diagnóstico de un gesto anterior. Eso contradice el contrato del Lote 01 por tres lados:
  - V5 `:95` y P-42: «devuelve false con el motivo»;
  - la propiedad `Error` de la base: «Why the last gesture was not committed»;
  - el comentario de `Words` en la base: «go as they are».
- El cambio solo se ve cuando un gesto que no reescribe el texto sigue a un Enter fallido. `TrySelect` y `TryUnlink` no limpian `_diagnostics`. Enter, pérdida de foco y Escape dicen lo mismo que en el Lote 01.
- Para el peralte, el caso de dominio con un Enter previo ya está fijado (`SelectivePostPeralteLinkTests`, teoría con tres textos previos; y la prueba con ventana). El caso de rechazo por la admisión lo fija el mismo código, sin rama por propiedad, en la tolerancia.
- Recomendación, no condición: añadir una fila del peralte con su guarda («No se aplicó el peralte de 4 in: …») tras un Enter rechazado.
- Queda igual que en el Lote 01, y fuera de AR-L02-21, el rechazo de «Desvincular» por la propia sesión (vínculo roto o literal) tras un Enter fallido. En la práctica no se alcanza.

**D-21: ACEPTADA**, por lo explicado arriba. Un código de motivo en la sesión sería más limpio, pero habría cambiado la superficie de Application.

**D-22: ACEPTADA.** Medida con S-REST.

**D-23: ACEPTADA.** El censo es correcto, y producción usa la ruta por contexto.

## Condiciones para cerrar G1

1. Registrar en la evidencia §8, que §7 ya cita pero no existe, lo siguiente, medido con el árbol limpio:
   - Core Full verde sobre `b9209630`, como contraste unos 21429 casos en total (21410 + 19 nuevos), con 403 omitidas;
   - UI Full verde, 3760 casos;
   - builds Debug de UI y Plugin sin errores;
   - la CI exacta verde de ese mismo SHA.
2. Ningún cambio en `src` hasta ese registro. Si hay alguno, hace falta una nueva revisión acotada a su diff.
