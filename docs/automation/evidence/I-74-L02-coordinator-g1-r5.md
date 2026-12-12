# I-74-L02 — Revisión del Coordinator, G1 R5 sobre `6f249a9c` (literal)

Revisor: el mismo subagente Claude de las revisiones anteriores de G1, reanudado por la sesión del Implementador el 2026-12-10 con acceso
al worktree desacoplado `D:/l02-wd` en `6f249a9c`. Podía leer, correr pruebas Core focales y correr filtrada la guarda de fuente (que solo
lee fuentes y no abre ventanas); no podía correr otras pruebas UI, porque la suite UI completa del gate corría con foco real. No escribió en
ningún repositorio; dejó el árbol limpio tras cada sabotaje medido. Duración 262 s; 9 llamadas a herramientas. Corrió en paralelo con la
revisión acotada del Architect, sin conocer su resultado.

Lo que sigue es su informe final, sin cambios.

---

VEREDICTO G1 R5: ACCEPTED WITH CONDITIONS

La guarda nueva es correcta y basta para lo que pidió AR-L02-26. La medí yo: pasa en el producto y cae con los tres sabotajes. Esta ronda no toca `src`.

## Hallazgos

No hay hallazgos nuevos.

En R4 me equivoqué. Mi grep contaba los escapes en el árbol, pero no comprobé que la guarda también los contara dentro de `LinkedPropertyEditSession.cs`. AR-L02-26 tenía razón.

## Comprobado sin hallazgo

**Identidad y alcance**
- HEAD es `6f249a9c2aa042ef8003e50a26844cd1344cea82`. El árbol estaba limpio al empezar y quedó limpio tras cada medición.
- Commits:
  - `43b9dd26`: solo `SelectiveHolguraLinkTests.cs` (+16/−11).
  - `106675c0`: merge `--no-ff` de `43b9dd26`.
  - `6f249a9c`: solo documentos.
- `git diff --name-only 6d8863dc 6f249a9c -- src` está vacío, así que mi condición 2 no se activa.
- `coordinator-g1-r4.md` reproduce literal mi informe R4.

**La guarda es correcta**
- Una sola expresión, `StartWritten`, elige los archivos y cuenta y localiza el prefijo con la misma regla.
- Exige una sola aparición en todo `src/RackCad.Application`, en `LinkedPropertyEditSession.cs` y dentro de `OutOfDomainMessage`. La comprobación de que `OutOfDomainMessage` solo se nombra en `TrySelect` no cambia.
- Es más estricta que la de R4. La nueva comprobación implica las dos antiguas (el conjunto de archivos y la cuenta de 1 en la sesión) y cubre además los escapes. Las 11 líneas borradas son la forma antigua de esas mismas comprobaciones.

**Medición propia en `D:/l02-wd`**
- Compilé `RackCad.UI.Tests` y corrí solo esta guarda, como autorizaste.
- Con los sabotajes usé `--no-build`. Es válido porque la guarda lee los fuentes en tiempo de ejecución, no el producto compilado.

| Caso | Resultado |
|---|---|
| Producto | pasa (1/1) |
| `wpe2-S-guarda-literal` | cae: «se escribe 2 veces … @19619 «La variable «»; @26797 …» |
| `wpe2-S-guarda-llamada` | cae: «OutOfDomainMessage se nombra fuera de TrySelect» |
| `wpe2-S-guarda-escape` | cae: «se escribe 2 veces … @19619 «La variable \u00AB»; @26802 …» |

- Cada sabotaje se revirtió con `git checkout -- src`, y `git status` volvió a 0 líneas.
- Que la guarda vieja dejaba pasar `wpe2-S-guarda-escape` lo confirmo por lectura: solo contaba el carácter literal dentro de la sesión.

**Es suficiente**
- Probé la expresión aparte, construyendo la barra invertida en tiempo de ejecución con `[char]92`, sin tocar el repositorio.
- Reconoce todas las formas de escribir « dentro de un literal de C#:

| Forma | Reconocida |
|---|---|
| El carácter, también en literales literales (`@"…"`) e interpolados | sí |
| `\u00AB` y `\u00ab` | sí |
| `\U000000AB` | sí |
| `\xAB`, `\x0AB` y `\x00ab` | sí |
| `\x000AB` (no es «) | no |
| El texto de hoy, con apóstrofo | no |

- Lo que no ve, sin que haga falta cambiarlo:
  - un prefijo armado por concatenación, como `"La variable " + (char)0xAB` (ya declarado en la evidencia §13);
  - el escape de otro carácter del prefijo, como el espacio en `\u0020`. Este no está declarado, pero es tan improbable como la concatenación. Si queréis, se puede añadir a los límites de §13; no es condición.
- Un `\xAB` seguido de más dígitos solo puede hacer caer la guarda, nunca dejar pasar algo.

**Sin regresiones y dentro de la allowlist**
- Esta ronda solo cambia un archivo de pruebas de §13 y documentos.
- Ningún `Skip`, y ninguna aserción debilitada.

**Evidencia**
- §12 cumple mi condición 1 de R4: Core 21429, UI 3768, builds sin errores, y la CI `48522344214` sobre `6d8863dc` en success.
- §13 y el mapa §10 describen lo que medí.

## Decisiones §20

| Decisión | Mi veredicto | Razón |
|---|---|---|
| AR-L02-26 (MINOR) | RESUELTO | Solo pruebas, con la regla única que pidió el Architect. |
| D-26 | ACEPTADA, ahora sin reserva | Su único rechazo era por la guarda, y ya está resuelto. |

## Condiciones para cerrar G1

1. Registrar en la evidencia las mediciones sobre `6f249a9c`:
   - CI exacta verde de ese SHA;
   - UI Full verde, con 3768 en total como contraste, porque cambia una prueba UI pero no el número de pruebas;
   - builds sin errores.
   - Core Full: vale la de `6d8863dc` (21429) si `git diff 6d8863dc 6f249a9c -- src tests/RackCad.Tests` sigue vacío. Si el proceso exige evidencia del SHA exacto también para Core, repetidla.
2. Ningún cambio en `src` hasta ese registro. Si hay alguno, hace falta otra revisión acotada a su diff.
