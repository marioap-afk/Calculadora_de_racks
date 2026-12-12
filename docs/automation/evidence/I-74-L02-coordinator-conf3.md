# I-74-L02 — Conformidad del Coordinator, READY-06, ronda 3, sobre `fb59d858` (documentos en `e6b4b090`) (literal)

Revisor: el mismo subagente Claude de las revisiones anteriores, reanudado por la sesión del Implementador el 2026-12-10.
- Trabajó en el worktree desacoplado `D:/l02-wd`, en `e6b4b090`.
- Podía leer y correr pruebas filtradas, sin escribir en ningún repositorio. Dejó el árbol limpio.
- Duración: 460 s, con 38 llamadas a herramientas.
- Corrió en paralelo con la ronda 3 del Architect, sin conocer su resultado.

Lo que sigue es su informe final, sin cambios, salvo los escapes de la notificación: `&gt;` vuelve a ser `>` y `&amp;&amp;` vuelve a ser `&&`.

---

# I-74-L02 — COORDINATOR CONFORMITY — READY-06 R3 (fb59d858, docs e6b4b090)

**Resultado: CONFORMING.**

Con la guía de §19, que sustituye a las de §§17-18, la implementación y la evidencia se ajustan a la V3 congelada (blob `277e0727`), al delta de §11 y a las decisiones §§16-24. No hay A-n.

Las cotas «Estándar» de la frontal se dibujan y se rehacen como dice la guía, y los valores esperados son correctos.

Abro dos desviaciones nuevas, las dos EDITORIAL y ninguna bloquea CONFORMING:
- **CC-08 hay que corregirla antes de entregar la guía al Owner.** Un zoom o un encuadre con la rueda entre (7) y (9) de OV-03 puede hacer que el `U` deshaga la vista en lugar de la escritura, y eso daría un falso FAIL en (10).
- **CC-09 es menor.** El ejemplo de «ceros de más» no puede salir, y la «fila de abajo» es ambigua.

## Estado de cada CC y AR

| ID | Estado | Comentario |
|---|---|---|
| AR-L02-28 | RESUELTA en §19, pero ver CC-08 | En la ronda 2 la di por resuelta, y el Architect tenía razón. `RACKSELECTIVOABRIR` lee el diseño guardado del bloque (`embed.Design`, `RackCadRackDoorCommands.cs:289-305`), no la geometría de las vistas. Ahora OV-01 (5), OV-02 (2)-(3) y OV-03 (8)/(10) leen las cotas de la frontal, que salen del sistema redibujado. |
| AR-L02-32 | RESUELTA | La nueva frase de «Precisión» es cierta: `1.2300` se interpreta como el double 1.23 y `FormatNumber` con "R" lo escribe `1.23`, con espacios alrededor del operador (`ExpressionFormatter.cs:166, 229-241`). |
| CC-07 | RESUELTA | OV-03 (8): «pulsa la cabecera de columna «F1» y mira su tramo 2». OV-03 (10): «en «Matriz», pulsa «F1»». |
| CC-01..06, AR-L02-27, 29, 30 y 31 | Siguen RESUELTAS | El diff de §18 frente a §19 no toca esos textos. |

## Verificación en el código de `fb59d858`

**1. Cotas «Estándar» de la frontal: CIERTO.**
- `SelectiveDimensions.AddFrontal` hace tres cosas:
  - dibuja cerca, abajo, una cota por frente desde el inicio del corte del perfil hasta `start + Bays[i].BeamLength` (`:96-106`);
  - dibuja más afuera el ancho total (`:108`);
  - dibuja a la izquierda la cadena piso → nivel → nivel (`:110-116`) y, más afuera, el alto total (`:118`).
- La cadena usa `FrontalLevelYs` (`:267-282`): la unión de las Y de los largueros de todos los frentes, sin la Y = 0 del piso.
- Sin «Larguero a piso» (por defecto `FloorBeam` = false), la primera Y es N2, así que la segunda cota de la cadena es N2 → N3. Es la cota «entre el primer y el segundo larguero contando desde el piso», y coincide con «Separación N2 → N3» de «Calculado» (`SelectiveEditorViewModel.cs:2905-2921`).
- La cota de F2 es la segunda de la fila cercana, `Bays[1].BeamLength`. Un frente partido no crea bahías: los tramos viven en `SelectiveBay.Segments`.
- **Redibujo por una variable.**
  - La cadena es: `ProjectVariableMutationExecutor.cs:252-257` → `FondoSystemView` (`SelectiveDepthLayout.cs:84-87`, que copia `Dimensions`, `DimensionViews` y `DimensionStyle`) → `SelectiveFrontalDrawService.PrepareRedraw` (`:42-51`) → `builder.BuildPlan` → `SelectiveFrontalBuilder.cs:221` → `AddFrontal`.
  - El redibujo redefine el bloque con `SystemBlockWriter.RedefineInTransaction`, que llama a `RedefineSystemBlock` (`SystemBlockWriter.cs:126-135`).
  - Ahí va `reference.Position = reference.Position` (`LateralHeaderDrawer.cs:171`, commit `9abc1320`), así que `U` repinta las referencias.
- **Política por vista.**
  - `EffectiveDetail` devuelve `detail` cuando la política es `null` (`DimensionViewPolicy.cs:34-49`).
  - Un rack nuevo carga `DimensionViews` = null (`SelectivePalletDesign.cs:137`; `SelectiveDraftEditor.cs:1168-1169`), y las casillas «Frontal/Lateral/Planta» salen marcadas (`Shows(null, …)`, `:265-266`).
  - Solo cambia si el Owner desmarca una casilla, y la guía no lo pide.
  - `Dimensions` vale `None` por defecto (`SelectivePalletDesign.cs:133`), así que sin elegir «Estándar» no hay cotas. Eso es justo lo que pide la regla 5.

**2. «Cotas» en un Selectivo nuevo y la frontal premarcada: CIERTO.**
- «Poste y anotaciones» es un expansor plegado de la pestaña «Rack» (`SelectiveEditorView.xaml:445`).
- «Cotas» es un `SelectiveChoiceItem` con «Ninguna/Mínimo/Estándar/Detallado» (`SelectiveEditorViewModel.cs:683-689, 2621-2628`). Se construye igual para un rack nuevo.
- La lista de anotaciones conserva sus ítems: `Merge` los refresca en el sitio (`:2436-2456`), así que no vuelve el patrón de la lista que se reemplaza a sí misma.
- Para un rack nuevo, `SeedFirstOfEachGroup` marca la primera vista de cada grupo (`RackViewInsertPanelViewModel.cs:233`; `RackViewInsertChoice.cs:177-184`). La frontal es el grupo `Frontal` (`:203-209`).

**3. Valores esperados: CORRECTOS.** El riesgo de presentación lo trata CC-09.
- **OV-01 (5).** 42 × 2 + 3.5 × 3 = 94.5 en cada frente.
- **OV-02.** La separación es el redondeo a 2 de (redondeo al par de (60 + v) + 4). El paso de un poste formado es `TroquelPaso` = 2 (`SelectiveGeometryResolver.cs:118, 290`). Con v = 6 da 70; con v = 0 da 64. N2 está en la retícula y la separación es múltiplo de 2, así que N3 − N2 es exactamente esa cantidad.
- **OV-03 (c).** Con 3.75, F2 = 95.25. Tras `U`, 96.
- **Precisión.** Sin un estilo elegido (`DimensionStyle` = null), RackCad usa el estilo actual del dibujo y fuerza `Dimdec = 2` (`LateralHeaderDrawer.cs:363, 372-382`). Con `DIMLFAC` = 1 el redondeo no altera ninguno de los valores. Lo que sí cambia es la forma: se verá «94.50», «96.00», «70.00» y «64.00», o sin ceros finales, según el `DIMZIN` del estilo. Nunca «95.2500» (CC-09).

**4. Secuencia de punta a punta y §18 frente a §19.**
- El diff por palabras entre §18 y §19 solo muestra los cambios declarados: cabecera, «Precisión» (AR-L02-32), regla 5, OV-01 (5), OV-02 (2)-(3), OV-03 (8)/(10) y las fuentes nuevas de §19.6, además de corregir «§§18.2-18.5» a «§§19.2-19.5». No hay cambios sin declarar.
- La secuencia se puede ejecutar de punta a punta, con la salvedad de CC-08 entre (7) y (9).
- Las cotas se fijan antes de la inserción. OV-01 (4) y OV-02 (1) redibujan con cotas porque `Dimensions` viaja en el diseño. OV-02 (2) escribe desde el editor con el mismo constructor.
- Las fuentes nuevas de §19.6 son exactas: `SelectiveEditorView.xaml:445-453`, `SelectiveEditorViewModel.cs:685-688, 2621`, `SelectivePalletDesign.cs:133`, `SelectiveDimensions.cs:52-59` (documentación de `AddFrontal`) y `:93-114`, `ProjectVariableMutationExecutor.cs:252-257`, `SelectiveFrontalDrawService.cs:42-51` y `SelectiveFrontalBuilder.cs:221`.

## Desviaciones nuevas

| ID | Clasificación | ¿Impide CONFORMING? | Desviación |
|---|---|---|---|
| CC-08 | EDITORIAL (guía) | No. Corregir antes de OV: es un falso FAIL posible | OV-03 (8) pide leer en pantalla las cotas de F2 de dos frontales entre la escritura (7) y el `U` (9). Para leerlas, el Owner probablemente acercará la vista. En AutoCAD, el zoom y el encuadre, también con la rueda, entran en la pila de deshacer; la opción «Combinar zoom y encuadre» solo los agrupa. Esto lo sé de AutoCAD; no lo medí en esta sesión. Si hay un zoom entre (7) y (9), el `U` deshace la vista y no `RACKVARIABLESAPLICAR`, y (10) da FAIL («una cota… en 95.25», `HOLG` = 3.75) sin defecto del producto. «Sin correr órdenes» no excluye la rueda. Abrir el editor no añade marcas: `RACKSELECTIVOABRIR` y `RACKVARIABLESLEER` llevan `NoUndoMarker`. |
| CC-09 | EDITORIAL (guía, menor) | No | En la regla 5, el ejemplo «`95.2500`» no puede salir: el estilo automático fuerza dos decimales (`LateralHeaderDrawer.cs:382`). Además, «la fila de cotas de abajo» es ambigua: debajo hay dos filas, la cercana con una cota por frente (`SelectiveDimensions.cs:105`) y la de más afuera con el ancho total (`:108`). |

## Guía OV: corregir dos filas

Las dos correcciones van en una sección añadida al final, como se hizo con §§18-19.

**CC-08: OV-03, pasos (7), (8) y (10).**
> (7) Antes de escribir, deja en pantalla las frontales de `A` y `B` de modo que la cota de larguero de F2 se lea sin acercarte. Desde aquí hasta (10), no hagas zoom ni encuadre, tampoco con la rueda: también se deshacen con `U`. «Variables»: elige `HOLG`, escribe `3.75`, pulsa Enter y después «Actualizar».
>
> (8) **Antes de deshacer, comprueba el dibujo**, solo leyendo, sin correr órdenes y sin zoom ni encuadre: en la frontal de `A` y en la de `B`, lee la cota de larguero de F2 en la fila de cotas más cercana al rack. Después abre `A` con «Editar aquí» (§19.4, regla 7), mira en «Rack» «Holgura horizontal» y «Largo del larguero», y en «Matriz» pulsa la cabecera de columna «F1» y mira su tramo 2. Cierra el editor sin tocar nada. No hagas ninguna otra cosa en AutoCAD.
>
> (10) Sin zoom ni encuadre, lee otra vez la cota de larguero de F2 en las frontales de `A` y `B`. Si alguna sigue en 95.25, escribe `REGEN`, vuelve a leerla y anota que hizo falta. «Variables»: vuelve a leer y mira `HOLG`. Abre `A`; en «Matriz», pulsa «F1».

Los resultados esperados no cambian. El `REGEN` de respaldo en (10) separa un posible problema de repintado, que es anterior a este lote, de un fallo de geometría.

**CC-09: §19.4, regla 5, última frase.**
> La frontal llevará, debajo del rack, dos filas de cotas: la más cercana tiene una cota por frente, el largo de corte de su larguero, y la de más afuera, el ancho total. A la izquierda, junto al rack, va la cadena de separaciones entre niveles, y más afuera el alto total. Sin un estilo de cota elegido, RackCad usa el estilo actual del dibujo con dos decimales; según ese estilo, los números pueden salir con ceros finales (por ejemplo, `94.50`, `96.00` o `70.00`).

Para OV-03 (8), basta con «en la fila de cotas más cercana al rack», ya incluido arriba.

Fuentes para §19.6: `src/RackCad.Plugin/Drawing/LateralHeaderDrawer.cs:363, 372-382`, y `SelectiveDimensions.cs:105, 108, 114, 118`.

## Seguimientos

- Ninguna prueba de la suite ejerce el dibujo de cotas ni el repintado tras `U`, porque el Plugin necesita AutoCAD. Las cotas de OV-01, OV-02 y OV-03 son la primera medición real; que el Owner anote el texto exacto de cada cota.
- Los comentarios de `SelectiveEditorView.xaml:114-116` y `.xaml.cs:82` siguen pendientes (§23).
- El Owner anota en OV-06 el orden de las tres etiquetas.
- El residual de X-L02-1 sigue aceptado.

## Comprobado sin desviación

**Identidad.**
- `git -C D:/l02-wd rev-parse HEAD` = `e6b4b090c5c00523458bba6661cc523859ed190d`, con el árbol limpio al empezar y al terminar.
- `git diff fb59d858 e6b4b090 -- src tests` sale vacío. El Candidato sigue siendo `fb59d858`.
- `503cbaf8..e6b4b090` es un solo commit y solo de documentos: decisiones +13 −0, evidencia +221 −0, y `architect-conf2` (+38) y `coordinator-conf2` (+145), que son nuevos.

**READY-07..09.**
- El árbol está limpio.
- El blob de la V3 sigue siendo `277e0727236c30b41cf5886c05a0669c784b360e` en `e6b4b090`.
- Decisiones y evidencia desde `7e138a66`: +3513 y −0.

**READY-04 y CI.**
- `git ls-remote`: `main` = `50bac487` y la rama = `e6b4b090`.
- Run 48556058759 sobre `e6b4b090`: success.

**Literales de la ronda 2.**
- `I-74-L02-coordinator-conf2.md` conserva mi informe desde la primera línea, con `&&` restituido (por ejemplo, `:75`).
- La disposición de §24 coincide con los dos resultados.

**Regla 7 y U, sin cambios desde la ronda 2.**
- «Editar aquí» de un Selectivo lanza `SendStringToExecute("RACKSELECTIVOABRIR ")`, con `NoUndoMarker | NoHistory`.
- `RACKVARIABLESLEER` lleva `NoUndoMarker` y `RACKVARIABLESAPLICAR` es la escritura que deshace el `U`.

**Recetas sin cambios.**
- Las de OV-01, OV-03 (a)/(b) y OV-04..OV-08 siguen como las verifiqué en las rondas 1 y 2.
- Las 12 + 4 pruebas UI filtradas de esas rondas siguen aplicando: `src` y `tests` son idénticos.
