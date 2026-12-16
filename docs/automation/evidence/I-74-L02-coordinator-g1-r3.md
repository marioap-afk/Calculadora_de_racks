# I-74-L02 — Revisión del Coordinator, G1 R3 sobre `4561e19d` (literal)

Revisor: el mismo subagente Claude de las revisiones de G1 sobre `dedf286e` y `b9209630`, reanudado por la sesión del Implementador el
2026-12-10 con acceso al worktree desacoplado `D:/l02-wd` en `4561e19d`. Podía leer y correr pruebas Core focales, pero no pruebas UI,
porque la suite UI completa del gate corría con foco real. No escribió en ningún repositorio. Duración 163 s; 8 llamadas a herramientas.
Corrió en paralelo con la revisión acotada del Architect, sin conocer su resultado.

Lo que sigue es su informe final, sin cambios. Las entidades HTML de la transcripción (`&amp;`) se restituyen como `&`.

---

VEREDICTO G1 R3: ACCEPTED WITH CONDITIONS

La forma nueva de `SelectiveLinkedFieldItem.cs` conserva todo lo que acepté en R2 y quita el coste por variable. Falta lo mismo de siempre: registrar las suites y la CI exacta de `4561e19d`.

## Hallazgos

No hay hallazgos nuevos; no abro CG1-02.

En R2 acepté D-21 dando su coste por despreciable con registros normales. No lo calibré con muchas variables históricas fuera de dominio: AR-L02-25 tenía razón (561 MB por rechazo con 2000 variables, evidencia §9).

## Comprobado sin hallazgo

**Identidad y estructura**
- HEAD es `4561e19d74d71519381873d18e849813cea97813`. El árbol estaba limpio al empezar y al terminar.
- Cada commit toca lo que dice:
  - `765fbec5`: solo prueba, +43/−0 en `SelectivePostPeralteLinkTests.cs`.
  - `603871b3` (RED): solo prueba, +169/−0 en `SelectiveHolguraLinkTests.cs`.
  - `159696f0` (GREEN): solo `src`, +52/−16 en `SelectiveLinkedFieldItem.cs`.
  - `4561e19d`: solo documentos.
- Las pruebas no cambian después del RED: `603871b3..4561e19d -- tests` no da diff.

**Punto 1: la forma nueva conserva lo aceptado en R2** (código leído)
- **Elección desde el ViewModel.** `Select` (`:170-175`) calcula `byTheDomain = !committed && IsOutOfTheDomain(variable)` a partir del gesto ya hecho.
  - Es exacto porque `TrySelect` (`LinkedPropertyEditSession.cs:422-452`) mira el dominio justo después de encontrar la variable, antes de `CommitState`.
  - Si la variable ya es la referencia comprometida, `TrySelect` responde `true` y no hay rechazo.
  - Si la variable está dentro del dominio y se rechaza, el motivo es de la admisión, y `byTheDomain` queda falso.
  - `IsOutOfTheDomain` (`:339-347`) recorre la lista una vez, sin asignar memoria. Usa la misma lista y el mismo dominio que la sesión: la sesión del ítem se abre con `_options.Options` y `_options.AuthoringContext`.
- **Rechazo que llega del control.** `RefusedInTheControl` (`:205`) primero filtra por el prefijo «La variable «». Ese prefijo solo lo produce `OutOfDomainMessage` (`:594`). Ningún otro motivo empieza así: ni los de Enter, ni pérdida de foco, ni la admisión, ni `NotLinkedMessage`, ni `BrokenLinkMessage` (lo comprobé con grep).
  - Después busca el motivo en un índice perezoso (`:357-372`). El índice usa una sola sesión de prueba, con un literal comprometido para que ninguna variable sea la referencia comprometida.
  - El motivo depende solo del nombre, el valor y el dominio, no del estado comprometido. Por eso el índice sigue valiendo mientras no cambien las opciones.
  - `_options` solo cambia en `Reset`, y ahí `_domainReasons` se anula (`:247-251`).
  - Todo rechazo por dominio que emite el control está en el índice: mismas opciones, mismo dominio y la misma cadena.
- **Textos.** `RefusalText` (`:326-332`) aplica la misma correspondencia que en R2:
  - fuera de dominio: el peralte dice `InvalidAllPostsPeralteText` y las holguras el motivo de la sesión;
  - una elección o un rechazo de la admisión, tal cual;
  - el resto, por `Words`.
  - `byTheAdmission` sigue siendo la misma comparación por referencia. Ni la sesión ni el control cambian.
- **Regla de I-73.** El índice es una caché privada. No se sustituyen ítems ni opciones, y no se toca el campo.
- **Coste que queda.** Construir el índice hace k × n comparaciones lineales de `VariableId` dentro de `TryFindOption`. Ocurre una vez por conjunto de opciones, sin asignar memoria por variable, y solo cuando llega un rechazo por dominio desde el control. Es aceptable.
- **Acoplamiento de texto.** `OutOfTheDomainStart` repite el principio del texto de la sesión. Si ese texto cambiara, lo detectarían la prueba de coste (afirma `ReasonOf` en cada clic) y las filas de ventana del peralte y de las holguras.

**Punto 2: la prueba de coste es un RED válido y no es frágil**
- **RED por aserción.** Contra `b9209630`, 10 de los 11 gestos superan su presupuesto (561160544 bytes frente a un máximo de 140104).
  - El undécimo es coherente con el código de R2: el primer clic es sobre `outOfTheDomain[0]`. `IsAChoiceOutOfTheDomain` salía en la primera coincidencia, así que abría una sola sesión, por debajo de «índice + media sesión».
- **No frágil.**
  - `GC.GetAllocatedBytesForCurrentThread` cuenta por hilo. La prueba es síncrona y sin ventana, y `Warm()` quita los efectos de la primera llamada.
  - Los presupuestos se calibran dentro de la prueba sobre las mismas opciones. En GREEN, los gestos sin sesión asignan entre 112 y 2688 bytes frente a un presupuesto de 140104 (más de 50× de margen).
  - El primer clic hace el mismo cálculo que `IndexOf` (una sesión, 2000 `TrySelect` y el conjunto), con 140 KB de holgura sobre unos 1,2 MB deterministas.
  - Si el gesto volviera a abrir una sola sesión por rechazo (280208 bytes, más de media sesión), la prueba caería. Esa es justo la propiedad que se quiere vigilar.
- **Sin falsos positivos esperables.** Solo fallaría por crecimiento de asignaciones en el propio camino del gesto, y eso sería una regresión real.
- **La K del peralte es la que recomendé.** `AChoiceOfThePeralteThatTheGuardRefusesSaysTheTextOfTheGuardEvenAfterARefusedEnter`:
  - Enter previo ∈ {"", "=A +", "3,5"}, por el ViewModel y por el control;
  - el texto esperado es el que devuelve `AdmitLinked` («No se aplicó el peralte de 4 in…»), y el estado y el diseño no cambian.
  - Los sabotajes cuadran con el código:
    - `S-admision` quita `byTheAdmission` en `RefusalText`: caen los casos del control con un Enter previo, porque el ViewModel sigue diciendo el motivo tal cual por `choice`.
    - `S-admision-y-eleccion` quita también `choice`: caen las 4 K que no son de control.
  - El mensaje que la evidencia cita como real, ««3,5» no es un número válido…», es el texto rancio de `InvalidDraft`, que es lo esperado.

**Punto 3: sin regresiones y dentro de la allowlist**
- `b9209630..4561e19d`:
  - `src`: un archivo, `SelectiveLinkedFieldItem.cs`, ya en la allowlist.
  - `tests`: dos archivos de §13, solo con adiciones (0 líneas borradas).
  - Ningún `Skip`.
  - Plugin, clásico, Application, la sesión y el control: sin cambios.
- No corrí pruebas. El cambio es solo de UI, las pruebas que lo cubren son UI (prohibidas en esta ronda) y Core no depende de este archivo.

**Evidencia**
- §8 para `b9209630` cumple mi condición 1 de R2: Core 21429 total, UI 3760 total, builds sin errores, y la CI `48503920694` sobre `head_sha b9209630` con los cuatro jobs en success.
- Las cifras de §9 y del mapa §8 cuadran:
  - 7 casos del RED (1 de coste + 6 K);
  - UI 3767 = 3760 + 7.
- `coordinator-g1-r2.md` reproduce literal mi informe R2.

## Decisiones §18

| Decisión | Mi veredicto | Razón |
|---|---|---|
| AR-L02-25 (MAJOR) | ACEPTADA | La corrección se queda en el ítem y no cambia sesión, control ni textos. |
| D-24 (sustituye a D-21) | ACEPTADA | El ViewModel juzga por el gesto ya hecho; el control, por el motivo, con un índice que se construye una vez por conjunto de opciones. Conserva los textos de R2. |
| D-25 (medida del coste) | ACEPTADA | Medir bytes asignados en el hilo es exacto y repetible. Un contador interno habría roto la compilación del RED contra `b9209630`. |
| Recomendación sobre D-20 | HECHA | Está en `765fbec5`, medida con dos sabotajes. |

## Condiciones para cerrar G1

1. Registrar en la evidencia §10 (§9 ya la cita) las mediciones sobre `4561e19d`, con el árbol limpio:
   - Core Full verde, que como contraste debería dar 21429 en total, porque esta ronda no añade pruebas Core;
   - UI Full verde, con 3767 en total;
   - builds Debug de UI y Plugin sin errores;
   - la CI exacta verde de ese mismo SHA.
2. Ningún cambio en `src` hasta ese registro. Si hay alguno, hace falta otra revisión acotada a su diff.
