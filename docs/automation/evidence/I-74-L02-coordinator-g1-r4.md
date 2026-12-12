# I-74-L02 — Revisión del Coordinator, G1 R4 sobre `6d8863dc` (literal)

Revisor: el mismo subagente Claude de las revisiones anteriores de G1, reanudado por la sesión del Implementador el 2026-12-10 con acceso
al worktree desacoplado `D:/l02-wd` en `6d8863dc`. Podía leer y correr pruebas Core focales, pero no pruebas UI, porque la suite UI completa
del gate corría con foco real. No escribió en ningún repositorio. Duración 148 s; 8 llamadas a herramientas. Corrió en paralelo con la
revisión acotada del Architect, sin conocer su resultado.

Lo que sigue es su informe final, sin cambios.

---

VEREDICTO G1 R4: ACCEPTED WITH CONDITIONS

La forma final de `SelectiveLinkedFieldItem.cs` conserva todo lo aceptado en R2 y R3, y reconoce el rechazo por dominio en O(1), sin índice. Queda pendiente lo de siempre: registrar las suites y la CI exacta de `6d8863dc`.

## Hallazgos

No hay hallazgos nuevos.

En R3 vi las comparaciones k × n al construir el índice y las di por aceptables. El Architect pedía más, y con razón: AR-L02-25 hablaba de coste en el hilo de la ventana, no solo de asignaciones. La forma nueva no tiene índice ni búsqueda, así que la discrepancia queda resuelta.

## Comprobado sin hallazgo

**Identidad y estructura**
- HEAD es `6d8863dc341100187172bf4e43374502e12e86d4`. El árbol estaba limpio al empezar y al terminar.
- Cada commit toca lo que dice:
  - `52a83b1a` (RED): solo pruebas, +122/−32 en `SelectiveHolguraLinkTests.cs`.
  - `5a6b1c11` (GREEN): solo `src`, +10/−34 en `SelectiveLinkedFieldItem.cs`.
  - `7b71ef85`: merge `--no-ff` de esos dos.
  - `6d8863dc`: solo documentos, y `coordinator-g1-r3.md` reproduce literal mi informe R3.

**Punto 1: la forma nueva conserva lo aceptado**
- **Código.** `RefusedInTheControl` (`:205`) calcula `byTheDomain` así:
  - el motivo empieza por «La variable «»;
  - y no es, por identidad, el rechazo de la admisión (`:347-348`).
  - Los argumentos se evalúan antes de que `Conclude` borre `_refusedByAdmission`, así que la comparación ve el valor de este gesto.
  - Un `_refusedByAdmission` rancio no hace daño: solo coincidiría si llegara la misma referencia.
- **Elección desde el ViewModel.** No cambia (D-24): `IsOutOfTheDomain` recorre la lista una vez, sin asignar memoria, y juzga por el gesto ya hecho.
- **Textos.** `RefusalText` (`:326-332`) aplica la misma correspondencia que en R2 y R3:
  - fuera de dominio: el peralte dice `InvalidAllPostsPeralteText` y las holguras el motivo de la sesión;
  - una elección o un rechazo de la admisión, tal cual;
  - el resto, por `Words`.
- **Ni la sesión ni el control cambian.**
- **Regla de I-73.** Se retiran la caché y el `HashSet`. `Reset` vuelve a la forma de R2. No se sustituyen ítems ni opciones.
- **Equivale a R3.** R3 exigía prefijo más pertenencia al índice. Como solo la rama de dominio de `TrySelect` da ese prefijo, todo rechazo con prefijo que no sea de la admisión es un rechazo por dominio de una opción actual. Ese es exactamente el conjunto del índice.

**Punto 2a: la guarda de fuente basta**
- Repetí su comprobación con grep sobre `src`:
  - el literal «La variable «», o sus escapes `\u00AB` y `\xAB`, aparece una sola vez en Application: `LinkedPropertyEditSession.cs:594`, dentro de `OutOfDomainMessage`;
  - `OutOfDomainMessage` solo se llama en `:447`, dentro de `TrySelect`.
- Repasé todas las asignaciones de `error` en la sesión (`:326-475`, `:621-627`). Ninguna otra empieza así:
  - «La variable '…' no esta…» usa apóstrofo, no «;
  - el resto empieza por «La fórmula…», «Elige…», un apóstrofo, `SourceChangeMessage`, `NotLinkedMessage` o `BrokenLinkMessage`.
- Leer solo Application basta por dos razones:
  - el control solo reenvía errores de la sesión (`LinkedPropertyEditor.cs:193, 354, 361`);
  - la admisión, que podría decir cualquier cosa, se excluye por identidad.
- Los dos sabotajes la ejercen bien:
  - `wpe2-S-guarda-literal` crea otro motivo con el mismo principio;
  - `wpe2-S-guarda-llamada` añade otra llamada a `OutOfDomainMessage`.
- Límite declarado en la evidencia §11: no detecta un prefijo armado por concatenación. Es aceptable.

**Punto 2b: endurecer la prueba de coste después de su RED es aceptable**
- El cambio la hace más estricta: el primer clic pasa de «índice + media sesión» a media sesión. No se borra ninguna aserción: las 32 líneas eliminadas son del comentario, de los presupuestos y del helper `IndexOf`.
- Tiene su propio RED por aserción contra `4561e19d`: 1218016 y 1202816 bytes frente a un máximo de 140104.
- El RED original contra `b9209630` sigue valiendo, porque la versión nueva es más estricta.
- El mapa §9 la registra como «C (modifica)».
- En GREEN el primer clic asigna 384 bytes, unas 365 veces por debajo del presupuesto. No es frágil.
- Límite declarado: el oráculo por bytes no vería una búsqueda que no asigne memoria. Lo cubren la lectura del código (no hay búsqueda) y la guarda de fuente, que fija el supuesto.

**Punto 3: sin regresiones y dentro de la allowlist**
- `4561e19d..6d8863dc`:
  - `src`: un archivo, ya en la allowlist;
  - `tests`: un archivo de §13;
  - ningún `Skip`.
  - Application, Plugin, clásico, sesión y control: sin cambios.
- Desde la base: 20 archivos de `src`; 49 entre `src` y `tests` (+5667/−234).
- No corrí pruebas. El cambio es solo de UI, las pruebas que lo cubren son UI (prohibidas en esta ronda) y Core no depende de este archivo.

**Evidencia**
- §10 cumple mi condición 1 de R3 para `4561e19d`: Core 21429, UI 3767, builds sin errores, y la CI `48512966322` en success.
- Las cifras de §11 y del mapa §9 cuadran: 2 casos en el RED, 1 fallo, y UI 3768 = 3767 + la guarda.

## Decisiones §19

| Decisión | Mi veredicto | Razón |
|---|---|---|
| AR-L02-25 | RESUELTO | No queda índice ni búsqueda: el ViewModel juzga por el gesto, y el control por el prefijo y la identidad. |
| D-26 (sustituye a D-24 en el camino del control) | ACEPTADA | El supuesto en que se apoya lo verifiqué con grep y lo fija una guarda medida con dos sabotajes. |
| Endurecer la prueba de coste | ACEPTADO | La vuelve más estricta y tiene su propio RED medido. |

## Condiciones para cerrar G1

1. Registrar en la evidencia las mediciones sobre `6d8863dc`, con el árbol limpio:
   - Core Full verde, con 21429 en total como contraste, porque esta ronda no añade pruebas Core;
   - UI Full verde, con 3768 en total;
   - builds Debug de UI y Plugin sin errores;
   - la CI exacta verde de ese mismo SHA.
2. Ningún cambio en `src` hasta ese registro. Si hay alguno, hace falta otra revisión acotada a su diff.
