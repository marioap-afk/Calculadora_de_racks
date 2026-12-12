# I-74-L02 — Conformidad del Coordinator, READY-06, ronda 2, sobre `fb59d858` (documentos en `503cbaf8`) (literal)

Revisor: el mismo subagente Claude de las revisiones anteriores, reanudado por la sesión del Implementador el 2026-12-10.
- Trabajó en el worktree desacoplado `D:/l02-wd`, en `503cbaf8`.
- Podía leer y correr pruebas filtradas; corrió 4 pruebas UI filtradas.
- No escribió en ningún repositorio y dejó el árbol limpio.
- Duración 1240 s, con 41 llamadas a herramientas.
- Corrió en paralelo con la ronda 2 del Architect, sin conocer su resultado.

Lo que sigue es su informe final, sin cambios. Los `&&` llegaron escapados como `&amp;&amp;` en la notificación y se restituyen.

---

# I-74-L02 — COORDINATOR CONFORMITY — READY-06 R2 (fb59d858, docs 503cbaf8)

**Resultado: CONFORMING.**

Con la guía de §18 en lugar de la de §17, la implementación y la evidencia se ajustan a la V3 congelada (blob `277e0727`), al delta de §11 y a las decisiones §§16-23. No hay A-n.

Las seis CC y las cinco AR de la ronda 1 quedan resueltas en §18. Las cinco novedades son ciertas en el código de `fb59d858`.

Solo encuentro una desviación nueva, CC-07: EDITORIAL, menor y opcional. No bloquea.

## Estado de cada CC y AR

| ID | Estado | Dónde queda resuelta en §18 |
|---|---|---|
| CC-01 / AR-L02-30 | RESUELTA | OV-06 (4) admite «en cualquier orden» y pide anotar el orden de (3) y de (4). Las dos líneas salen de la misma `consumer.PropertyIds` (`VariablesPageViewModel.cs:520-535, 1101`). |
| CC-02 / AR-L02-27 | RESUELTA | §18.4 regla 3, más «escribe…, pulsa Enter y después «Actualizar»» en §18.2 (4), OV-01 (4), OV-02 (1), OV-03 (1), (3) y (7), OV-06 (1) y OV-08 (A1) y (b). La regla 2 cubre el panel que alterna (`VariablesPageView.xaml.cs:55-56`) y la espera hasta que la lectura termina. No queda ningún «pon `X` = `N` y pulsa «Actualizar»» en §18. |
| CC-03 | RESUELTA | OV-03 (4): «Lee el mensaje y la lista de resultados; después pulsa «Entendido».» |
| CC-04 | RESUELTA | OV-03 (3) vuelve a leer antes de cambiar `HOLG`. El resultado esperado no cambia, porque la guarda solo corre en el ejecutor: `ProjectVariableMutationExecutor.cs:285` llama a `RegistryCommit.Prepare`, que llama a `AccreditRacksInScope`. Ninguna otra ruta la llama. |
| CC-05 | RESUELTA | §18.6: «nota y error: `SelectiveEditorView.xaml:139-142`» y «`SelectiveEditorViewModel.Ins.cs:137-138` (comentario) y `OpenInsertPanel`». |
| CC-06 | RESUELTA | OV-06 (2) añade «pestaña «Rack»» y «(grupo «Peralte de poste»)» (`SelectiveEditorViewModel.cs:646`). OV-05 (3) añade «(la primera vez pide un nombre, por ejemplo `OV-B.dwg`)». |
| AR-L02-28 | RESUELTA | OV-02 lee «Separación N2 → N3» antes, después del Enter y al reabrir, y mira la frontal. OV-03 (8) comprueba 3.75, 95.25 y «(resto) ≈ 0.25 in» antes de `U`. Ver novedades 1 y 2. |
| AR-L02-29 | RESUELTA | OV-08 (a): Escape en la misma caja y «Limpio» antes de cerrar. Ver novedad 3. |
| AR-L02-31 | RESUELTA | §18.3 «Precisión» limita los tres decimales al literal y a «En vigor». Las fórmulas se escriben con `FormatNumber` "R" (`ExpressionFormatter.cs:229-241`). En la base, el «Actualizar» clásico es `RackSelectivoCommands.cs:311-312` y el «Insertar», `:168-169`; lo comprobé con `git show 50bac487`. |

## Verificación de las novedades (código de `fb59d858`)

**1. OV-02, «Separación N2 → N3»: CIERTO.**
- `SelectiveEditorViewModel.cs:2905-2921` calcula `levels[2-offset].Y − levels[1-offset].Y`. Sin «Larguero a piso», `offset = 1`.
- `SelectiveGeometryResolver.cs:446-453` da la separación: redondear al par (`TroquelPaso` = 2, en `SelectiveRackDefaults.cs:22`) el alto más la holgura, sumar el peralte y redondear otra vez a 2.
- Valores por defecto:
  - `Alto` 60 y `BeamPeralte` 4: `SelectiveEditorCell.cs:14-18`, con `DefaultBeamPeralte` = 4.0 en `SelectiveRackDefaults.cs:43`.
  - 2 frentes de 4 niveles: `SelectiveDraftEditor.cs:191`.
  - Vertical 6: `SelectivePalletDesign.cs:32`.
- Con la vertical 6 la separación es 70; con 0 es 64.
- S − 6 vale para cualquier peralte del larguero, porque 66 y 60 son pares. El peralte solo cambia con `SetBeam` (`SelectiveDraftEditor.cs:665`), y nadie cambia el larguero en este recorrido.
- El valor se refresca al pulsar Enter: `WriteLinked` (`SelectiveEditorViewModel.AllPosts.cs:161-167`) llama a `Rebuild`, que relanza `Calculated` con la pestaña «Rack» abierta (`SelectiveEditorViewModel.cs:2115`).
- El formato es «70 in» (`Range`, `:2957-2961`).
- «Calculado» está visible en «Rack» (`SelectiveEditorView.xaml:419-420`).
- «N3 y N4 más abajo» es cierto.

**2. OV-03 (c) y regla 7, abrir no consume el `U`: CIERTO.**
- «Editar aquí» de un Selectivo sigue este camino:
  - el botón `EditSelectiveHereButton` (`RackCadWindowView.xaml:555-557`);
  - `EditSelectiveHere` (`RackCadWindowViewModel.cs:430-460`);
  - `RequestSelectiveDesign`;
  - `Send("RACKSELECTIVOABRIR ", …)` (`RackCadRackDoorPort.cs:80`);
  - `SendStringToExecute` (`:279`).
- `RACKSELECTIVOABRIR` lleva `CommandFlags.NoUndoMarker | CommandFlags.NoHistory` (`RackCadRackDoorCommands.cs:260`).
- La única otra ruta es la de las órdenes tecleadas (`RackCadWindowShortcuts.cs:49`), que corre dentro de una orden con `WindowFlags` y también lleva `NoUndoMarker` (`:24`).
- La relectura automática tras la escritura y la de (10) son `RACKVARIABLESLEER`, también con `NoUndoMarker` (`RackCadVariablesDoorCommands.cs:27`). `RACKVARIABLESAPLICAR` no lleva banderas (`:60`), así que es la escritura que deshace el `U`.
- Elegir el rack en la lista no corre ninguna orden: la navegación de `WorkspaceNavigationHost` solo se dispara con acciones explícitas.

**3. OV-08 (a), Escape con la lista abierta: CIERTO.**
- `Box_PreviewKeyDown`, en la caja, atrapa Escape y llama a `ResetToCommitted`: `session.Cancel()`, cierra la lista y vuelve a escribir el texto confirmado (`LinkedPropertyEditor.cs:255-264, 294-297`).
- El foco de teclado sigue en la caja con la lista abierta: el mismo manejador gestiona las flechas.
- La vista avisa a `CancelledInTheControl` (`SelectiveEditorView.xaml.cs:126`), que llama a `_changed()` (`SelectiveLinkedFieldItem.cs:224-229`), y el estado vuelve a «Limpio».
- Corrí 4 pruebas UI filtradas y pasaron 4 de 4: `SelectiveHolguraLinkWindowTests.EscapeInTheFieldOfAHolguraRestoresTheCommittedText` y `…EscapeAfterRetypingTheCommittedTextOfAHolguraClearsThePendingAndModified`, por las dos holguras. El árbol quedó limpio.
- Ninguna prueba teclea «=» con la lista abierta y luego Escape. Ese caso concreto lo verifiqué por lectura.

**4. Regla 2: CIERTO.**
- `RereadButton` enlaza `IsEnabled="{Binding CanRead}"` (`VariablesPageView.xaml:90-91`).
- `CanRead` es `!_isWriting && !_isReading && !IsDirty` (`VariablesPageViewModel.cs:349`).
- `_isReading` se pone a true en `:601` y vuelve a false en `:607` y `:615`.
- `OnMoreClick` alterna la visibilidad (`VariablesPageView.xaml.cs:55-56`).

**5. Regla 7: CIERTO.** Lo cubre lo dicho en el punto 2.

## Desviaciones nuevas

| ID | Clasificación | ¿Impide CONFORMING? | Desviación |
|---|---|---|---|
| CC-07 | EDITORIAL (guía, menor) | No, y es opcional | OV-03 (8) y (10) piden mirar «en «Matriz» el tramo 2 de F1», pero no dicen que se pulse «F1». Los tramos solo se ven con un único frente elegido (`SegmentFront`, `SelectiveEditorViewModel.cs:1347`). Si no hay ninguno, el inspector dice «Elige un solo frente para partirlo en tramos.» (`:1375`), así que el Owner no se bloquea. En (2) la guía sí lo dice («Pulsa la cabecera de columna «F1»»). |

## Guía OV: CONFORME

Cada paso de §18.5 se puede ejecutar en orden, y el estado final de cada OV es la precondición de la siguiente.
- `HOLG` pasa por 3, 3.5, 3, 4, 3.75 y vuelve a 4 con `U`.
- La vertical de `B` nunca baja de 0.
- Hay relectura en cada punto donde la regla 2 la exige.
- Los editores están abiertos o cerrados donde cada paso lo necesita.

Revisé con más cuidado OV-02, OV-03, OV-06 y OV-08.

Si se acepta CC-07, el texto propuesto es este. Puede ir en la misma sección o como nota, y no cambia el resultado:
- OV-03 (8): «…y en «Matriz» pulsa la cabecera de columna «F1» y mira su tramo 2.»
- OV-03 (10): «… Abre `A`; en «Matriz», pulsa «F1».»

## Seguimientos

- Los comentarios de `SelectiveEditorView.xaml:114-116` y `.xaml.cs:82` siguen pendientes (ya recogidos en §23).
- El Owner anota en OV-06 el orden de las tres etiquetas.
- OV-08 (a): Escape con la lista abierta tras «=» está comprobado por lectura, no por prueba. Si en la OV no vuelve a «Limpio», es un fallo real del control, no de la guía.
- El residual de X-L02-1 sigue aceptado (Architect).

## Comprobado sin desviación

**Identidad.**
- `D:/l02-wd` está en `503cbaf8`, con el árbol limpio al empezar y al terminar.
- `git diff fb59d858 503cbaf8 -- src tests` sale vacío. El Candidato sigue siendo `fb59d858`.
- `bfcfcce1..503cbaf8` es un solo commit y solo de documentos: decisiones +25 −0, evidencia +222 −0, y `architect-conf1` (+41) y `coordinator-conf1` (+182), que son nuevos.
- El contrato no cambia en ese commit.

**READY-07..09.**
- El árbol está limpio.
- El blob de la V3 sigue siendo `277e0727236c30b41cf5886c05a0669c784b360e` en `503cbaf8`.
- Decisiones y evidencia desde `7e138a66`: +3096 y −0.

**READY-04 y CI.**
- `git ls-remote`: `main` = `50bac487` y la rama = `503cbaf8`.
- Run 48551575373 sobre `503cbaf8`: success. Los anteriores sobre `fb59d858` y `bfcfcce1` siguen en verde.

**Los literales de la ronda 1.**
- `I-74-L02-coordinator-conf1.md` conserva mi informe, desde la primera línea y con CC-01..CC-06.
- `I-74-L02-architect-conf1.md` recoge AR-L02-27..31 tal como la disposición de §23 los cita.

**Diff de §17 frente a §18.**
- Las únicas diferencias son las correcciones declaradas y las novedades.
- Los textos nuevos de Variables también son literales: el texto de ayuda de `:342`, «Volver a leer del dibujo», «Más…», «Nueva variable», «Nombre» y «Valor o fórmula».

**Fuentes de §18.6.**
- Volqué 141 citas, del Candidato y de la base con `git show 50bac487`, y todas apuntan al texto o al código que la guía afirma.
- Entre ellas: `RackCadWindowView.xaml:94, 399, 555, 559, 621, 627`, `UpdateAll.cs:208, 361`, `Insert.cs:71`, `SelectiveEditorViewModel.cs:486, 665-666, 1687, 1693`, `SelectiveDraftEditor.cs:298-301`, `.AllPosts.cs:235-237`, `SelectiveLinkedFieldItem.cs:342, 366-373, 411`, `SelectiveEditorView.xaml.cs:285-289` y `VariablesPageViewModel.cs:345, 349, 361, 696-697, 718-720, 727, 1101, 1159-1164`.
- También: `VariablesPageView.xaml:80-90, 153, 231, 325, 331, 342, 346, 368, 383`, `RackCadWindowViewModel.Variables.cs:19, 216-217, 229-239`, `RackEditorDrawingChange.cs:18`, `SelectiveLinkedPropertyLabels.cs:19-23`, `ProjectVariablesBatch.cs:524`, `RackCadUpdateAll.cs:421-435, 471-472, 633`, `SelectiveSplitFitGuard.cs:110, 212-226, 250-256, 312`, `SelectiveSegmentFit.cs:144-147`, `RegistryCommit.cs:470` y `ProjectVariableMutationExecutor.cs:285-291`.
- De la base: `RackSelectiveWindow.xaml:179-189, 200-202`, `.xaml.cs:464-468, 2974, 2998-3005, 3067-3069`, `RackSelectivoCommands.cs:84-99, 168-169, 311-312`, `LinkedPropertyReconciler.cs:323, 343-350`, `RackCadWindowView.xaml:625-627` y `SelectiveEditorView.xaml:938-942`.
- Entre la base y el Candidato, el diff de `src/RackCad.UI/Systems/Selective/`, `src/RackCad.UI/Controls/` y `src/RackCad.Plugin/RackSelectivoCommands.cs` sale vacío.

**Receta de OV-03 (c).**
- Con 3.75, el largo es 42 × 2 + 3.75 × 3 = 95.25, y el resto es 95.25 − X − (R − 1) = 0.25.
- `Range` y `Num` lo muestran como «95.25 in» y «≈ 0.25 in».
- La guarda no rechaza 3.75 porque el medio frente sigue cabiendo. «La página muestra `HOLG` = 3.75» sale de la relectura que la página hace tras su propia escritura (`VariablesPageViewModel.cs:696-697`).

**Producto, alcance, mapa, citas literales y receta base de la ronda 1.** No cambia nada: `src` y `tests` son idénticos.
