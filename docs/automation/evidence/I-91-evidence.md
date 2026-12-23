# I-91 · Evidencia del Candidato

## Identidad y alcance

- Unidad I-91, Workflow V2, rama `feature/i91-cotas-mezzanine` desde `main` `136e9edda` (con I-89 `212a1f861` e I-90 `136e9edda`).
  Claim-Id `8e4d0e52-1e24-4773-b6dc-00bd2010da5f`.
- FINAL_CANDIDATE_SHA `3189ed3f8819c0de057e561ea1ea6d697eba66a1`. [Contrato](../../initiatives/I-91-cotas-mezzanine.md), con la Discovery y el Freeze en §3 y §4.
- El Owner pidió primero un Candidato listo para validar en AutoCAD, sin integrar. Lo validó y ordenó integrarlo el 2026-12-22: «Sí, intégrala».
- **Referencia anterior a I-91.** Se escribió en `efd274e44`, con el código de `136e9edda` sin cambios y antes de tocar producción:
  `tests/RackCad.Tests/Mezzanine/Golden/mezzanine-cotas-antes-de-I-91.txt`, con 113 vistas de tres mezzanines y sus 1 628 cotas.
- **Commits de producto:**
  - `787107b98`: niveles, familias, guardado y bloque «Cotas»;
  - `3189ed3f8`: pruebas más estrictas tras la revisión. Con las tres casillas marcadas, el mezzanine se guarda como antes.
- Este commit de cierre solo toca `docs/`.

## Validación

El 22 de diciembre de 2026 el Owner validó el DLL del Candidato en AutoCAD con la guía de abajo y respondió: «Funciona bien». Es una
aprobación conjunta del recorrido; no se atribuyen resultados de pasos concretos que no se informaron. No autoriza la integración:
`main` no cambia sin una orden expresa.

## Integración

- **Orden del Owner:** «Sí, intégrala» (chat, 2026-12-22), después de la validación.
- **Cierre documental:** este commit. Frente al Candidato solo toca `docs/` y se acredita con su propia CI (ADR-0083).
- **Merge, CI de `main` y cobertura del Candidato:** en el tag anotado `integration/I-91`, que se crea después de las dos compuertas.
- **Desviaciones aceptadas** (proceso corto, como I-78-L05):
  - el contrato hace de Discovery y de Freeze; no hubo revisión del Architect ni conformidad READY aparte;
  - lo que señaló la revisión independiente se corrigió en `3189ed3f8` sin una segunda revisión;
  - la Owner Validation no detalla cada paso de la guía;
  - C09 queda en V en la matriz, porque no se informó por separado.
- **Lo que queda:** [ideas-futuras](../../ideas-futuras.md), «I-91 — después del cierre».

## Comprobaciones del Candidato

| Comprobación | Resultado |
|---|---|
| Core sin Legacy, local, árbol limpio en el SHA | 23 795 aprobadas, 0 fallidas, 403 omitidas |
| UI sin Legacy, local, con el turno de `C:/noche-rackcad/rackcad-heavy.lock` y sin otra suite de ventanas activa | 4 214 aprobadas, 0 fallidas, 34 omitidas |
| CI de rama, `push` del SHA exacto | [51216079183](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51216079183), seis trabajos aprobados |
| AutoCAD sin pantalla (`accoreconsole /isolate`, nunca el AutoCAD del Owner) | 72 de 72 comprobaciones con el DLL del Candidato. Detalle abajo |
| Revisión independiente | Sin errores de código. Tres huecos de prueba corregidos en `3189ed3f8`, y una nota del contrato: las tres casillas marcadas vuelven a guardarse como antes |
| Sensibilidad | Cuatro mutaciones, cada una detectada. Detalle abajo |
| DLL Debug | Carpeta aparte `D:\i91-ov`, en el SHA. Los cuatro ensamblados dicen `1.0.0+3189ed3f8…`. Detalle abajo |

**Prueba en AutoCAD sin pantalla.**

- **Fase A.** El DLL de antes de I-91 (`c02652bc3`) dibuja el mezzanine de ejemplo con 27 vistas y 399 cotas y lo guarda.
- **Fase B.** El DLL del Candidato abre ese dibujo y comprueba lo siguiente:
  - **Dibujo de antes:** se lee en Estándar con todas las familias. «Actualizar» sin cambios deja las mismas 399 cotas y no escribe el campo.
  - **Cambio de nivel:** Detallado deja 435 cotas, Ninguna 0, y al volver a Estándar quedan las mismas 399, punto por punto. Mínimo deja 54, dos por vista.
  - **Limpieza:** después de cada cambio hay un bloque anónimo `*D` por cota, sin sobrantes. Las vistas no se mueven y conservan escala y nombre.
  - **BOM:** es el mismo en cada paso.
  - **U y REDO:** `U` vuelve a Ninguna sin cotas y `REDO` vuelve a Estándar.
  - **Familias y vistas nuevas:** sin cortes y laterales, esas vistas quedan sin cotas y las demás como en Estándar. Un corte insertado después sale con el mismo ajuste.
  - **Guardado:** guardar y releer el DWG conserva el diseño en todas las vistas, y las cotas.
  - **AUDIT:** 0 errores.

**Sensibilidad.** Cada mutación se aplicó sobre el código y se restauró después.

| Mutación | Pruebas que fallan |
|---|---|
| La total de una planta en Mínimo queda en la línea de antes, y las elevaciones de Detallado comparten columna | `MinimalDrawsOnlyTheWholeMeasuresNextToTheDrawing`, `InDetailedEachElevationHasItsOwnColumn`, `InDetailedTheNamesOfTheFloorsAndTheBoxGoAsFarOutAsTheElevations` |
| Los cortes cuentan como frontales, y Estándar se escribe en el documento | `TheFamiliesAreTheRealViewsOfTheMezzanine`, `AMezzanineInStandardIsSavedAsBefore` |
| Una cota de la cadena de una frontal pasa a Detallado | `TheDimensionsOfBeforeAreTheReference` y otras tres |
| Las tres casillas marcadas no vuelven a `null` | `TheDimensionsAreChosenInTheMezzanineTabAndUndoBringsThemBack` |

**DLL para `NETLOAD`.** `D:\i91-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256:

| Ensamblado | SHA-256 |
|---|---|
| `RackCad.Plugin.dll` | `96AB84A36EACC23F1FC186BED68217E79384FA209F2CFD82C0182A738908BD44` |
| `RackCad.Application.dll` | `22846DA68A64F2E2D523C007605D709E6132F315E7319777C8B11C308D1BC171` |
| `RackCad.Domain.dll` | `A09F0C98B950F493A3B632397DBF08BA68A04EC073EB20CBF91A26B10B34CADF` |
| `RackCad.UI.dll` | `B66E532773C4C35D1BC3879603E5ABDECA6AF5D95E5B4642E972F5669732465E` |

## Cotas por nivel

El ejemplo de la página tiene 3 pisos, 12 celdas y 6 líneas. Cuántas cotas dibuja una vista de cada tipo:

| Vista | Familia | Ninguna | Mínimo | Estándar | Detallado |
|---|---|---|---|---|---|
| Planta general y de cada piso | Plantas | 0 | 2 | 24 | 24 |
| Planta de la línea | Plantas | 0 | 2 | 14 | 14 |
| Corte por la celda | Cortes y laterales | 0 | 2 | 15 | 17 |
| Lateral de la línea | Cortes y laterales | 0 | 2 | 5 | 7 |
| Frontal de cada cara | Frontales | 0 | 2 | 17 | 19 |

- **Mínimo:**
  - en las plantas, el largo y el ancho totales; en la planta de una línea, el largo y el fondo;
  - en cortes y frontales, el ancho o el largo total y la altura total; en el lateral, el fondo y la altura total.

  Van en la línea más cercana al dibujo.
- **Estándar:** las mismas cotas que antes de I-91, en el mismo lugar.
- **Detallado:** Estándar más la altura de cada piso desde el suelo, a partir del Piso 2, cada una en su columna.
  - Los textos «Piso N» y el borde de la vista se corren lo mismo.
  - En las plantas es igual a Estándar.
- Una casilla apagada deja su familia sin cotas y no cambia las otras.

## Paridad

La matriz se regeneró desde los `.psv` con `verificar-paridad.ps1 -Escribir`, y pasa la comprobación sin `-Escribir`.

| Clave | Mezzanine antes | Mezzanine ahora |
|---|---|---|
| C01 | P | S |
| C02 a C08, C10 | F | S |
| C09 | V | V: textos y solapes solo se juzgan en el dibujo |
| C11 y C12 | N | S |
| M10 | P | S: prueba de invariancia del BOM, de sus piezas y de lo dibujado |

Hallazgo B-3 de [A.md](../../paridad/A.md), «Cotas fijas»: lo resuelve el Candidato. A.md es un informe histórico y no se cambia.

## Límites y dudas

- **Dudas de diseño.** Las de §4.4 del contrato quedan para el Owner y Detallado no las agrega:
  - niveles de carga;
  - accesos y escaleras;
  - separadores;
  - barandal;
  - qué más acotar en las plantas.
- **Matriz y I-92.** `docs/FEATURE-PARITY.md` es generado. Si I-92 se integra antes, el conflicto se resuelve regenerándolo desde los `.psv`.
  `git merge-tree` contra `codex/i92-cortes-equivalentes` (`e4a9bdc7f`) no da conflictos.
- **Validación del Owner.** APROBADA el 2026-12-22 («Funciona bien»). La guía incluía C09, pero no se informó por separado: la matriz lo deja en V.

## Guía de validación en AutoCAD

Con AutoCAD 2025 abierto, `NETLOAD` de `D:\i91-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Usa un dibujo de prueba,
no uno de un cliente.

1. **Un mezzanine de antes (C01, C12).** Abre un dibujo con un mezzanine hecho antes de I-91 y elige «Editar aquí».
   - En la pestaña «Mezzanine», el bloque «Cotas» dice Estándar y las tres casillas de «Mostrar cotas en» están marcadas.
   - Sus cotas no cambian.
   - Un mezzanine nuevo, de «Nuevo › Mezzanine», empieza igual.
2. **Ninguna, Detallado y Estándar (C02 a C04).** Después de cada cambio pulsa «Actualizar».
   - **Ninguna:** desaparecen todas las cotas; quedan los textos y los títulos.
   - **Detallado:** en frontales, cortes y laterales aparece, a la izquierda, la altura del Piso 2 y del Piso 3 desde el suelo, cada una en su
     columna. Las plantas quedan igual.
   - **Estándar:** vuelven las de siempre, sin cotas de más ni repetidas.
3. **Mínimo.** Solo quedan las medidas totales, pegadas al dibujo.
4. **Las casillas (C05 a C08).** Desmarca una casilla y pulsa «Actualizar»; repite con las otras dos.
   - Solo esa familia queda sin cotas: frontales, cortes y laterales, o plantas.
   - Vuelve a marcarla.
5. **Textos y solapes (C09).** En Detallado, con dos o más pisos, revisa que los textos «Piso N» y las cotas no se encimen.
6. **Vistas existentes y nuevas (C10).**
   - Las vistas que ya estaban no se mueven al «Actualizar».
   - Un corte nuevo, de «Insertar vista…», sale con el ajuste que tenga el mezzanine.
7. **U, REDO, guardar y duplicar (C11).**
   - `U` tras un «Actualizar» deja las cotas como estaban, y `REDO` las vuelve a poner.
   - Guardar, cerrar y abrir conserva el ajuste.
   - `RACKDUPLICAR` también lo conserva.
8. **BOM (M10).** El BOM del mezzanine es el mismo con cualquier nivel.

Si algo falla, basta decir el paso y qué se vio.
