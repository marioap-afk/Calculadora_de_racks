# I-74-L02 — Conformidad del Coordinator, READY-06, ronda 1, sobre `fb59d858` (documentos en `bfcfcce1`) (literal)

Revisor: el mismo subagente Claude de las revisiones de G1, reanudado por la sesión del Implementador el 2026-12-10.
- Trabajó en el worktree desacoplado `D:/l02-wd`, en `bfcfcce1`.
- Podía leer, compilar y correr pruebas filtradas, UI incluidas, porque no corría ninguna suite del gate. Corrió 12 pruebas UI filtradas.
- No escribió en ningún repositorio y dejó el árbol limpio.
- Duración 1658 s, con 139 llamadas a herramientas.
- Corrió en paralelo con la conformidad del Architect, sin conocer su resultado.

Lo que sigue es su informe final, sin cambios. Los `>` de las citas en bloque llegaron escapados como `&gt;` en la notificación y se restituyen.

---

# I-74-L02 — COORDINATOR CONFORMITY — READY-06 (fb59d858, docs bfcfcce1)

**Resultado: CONFORMING.**

La implementación y su evidencia se ajustan a la V3 congelada (blob `277e0727`), al delta de §11 y a las decisiones §§16-22. No hay A-n. Todas las desviaciones están en la guía OV de §17 y todas son EDITORIAL. Ninguna impide CONFORMING.

Aun así, CC-01 y CC-02 deben corregirse antes de entregar la guía al Owner:
- CC-01 produciría un falso FAIL.
- CC-02 dejaría pasos sin poder ejecutarse tal como están escritos.

La evidencia es append-only (READY-09), así que la corrección debe ir en una sección nueva añadida al final (por ejemplo «§18. Correcciones a la guía §17»), que sustituya esas filas. Editar las líneas de §17 rompería READY-09.

Ninguna corrección toca `src`, así que el Candidato `fb59d858` no cambia y READY-02 no se reinicia.

## Desviaciones

| ID | Clasificación | ¿Impide CONFORMING? | Desviación |
|---|---|---|---|
| CC-01 | EDITORIAL (guía) | No. Corregir antes de OV: es un falso FAIL posible | OV-06 (4) exige un orden fijo, «C (peralte del poste, holgura horizontal, holgura vertical)», pero (3) dice «en cualquier orden». Los dos textos salen de la misma lista `consumer.PropertyIds`: `UnlinkText` en `VariablesPageViewModel.cs:520-535` y la línea «C · …» en `:1101`. No se ordenan; siguen el orden del diccionario de `PropertyValues` (`ProjectVariableMutationPreflight.cs:833-858`, `SelectivePalletDesignDocument.cs:152`). Ese orden depende de cómo se insertaron las entradas (`SelectiveDraftEditor.cs:1246-1260`, `LinkedPropertyReconciler.cs:186-206` y `:326`). Ningún código garantiza el orden de la guía. Por lectura espero «holgura vertical, holgura horizontal, peralte del poste»; no está medido. |
| CC-02 | EDITORIAL (guía) | No. Corregir antes de OV: varios pasos no se pueden ejecutar tal como están escritos | En «Variables», «pon `X` = `N` y pulsa «Actualizar»» no dice cómo confirmar el valor (ver detalle abajo). Afecta a 9 pasos: §17.2 (4), OV-01 (4), OV-02 (1), OV-03 (1), (3) y (7), OV-06 (1), y OV-08 (A1) y (b). |
| CC-03 | EDITORIAL (guía) | No | OV-03 (4) manda pulsar «Entendido» justo después de «Actualizar todo (1)». Pero el resultado esperado (4) describe el mensaje y la fila «No se pudo escribir», y «Entendido» retira la lista de resultados (`DismissUpdateAllResults`, `RackCadWindowViewModel.UpdateAll.cs`). |
| CC-04 | EDITORIAL (guía) | No | OV-03 (3) cambia `HOLG` sin «Volver a leer del dibujo» después de que (2) escribe `A` desde el editor. Eso contradice la regla 2 de §17.4. Funciona igual, y la corrección es solo por coherencia (ver detalle abajo). |
| CC-05 | EDITORIAL (citas, §17.6) | No | Dos citas fallan. «nota y error: `:139-142`» sigue a `SelectiveLinkedFieldItem.cs:130-140`, así que se lee contra ese archivo, cuando se refiere a `SelectiveEditorView.xaml:139-142`. «Vistas premarcadas solo en un rack nuevo: `SelectiveEditorViewModel.Ins.cs:136-137`» apunta a una línea de más: el comentario está en `:137-138` y el código, en `OpenInsertPanel`, justo debajo. |
| CC-06 | EDITORIAL (guía, menor) | No | OV-06 (2) dice «Abre `C`» sin pestaña, y el editor se abre en «Matriz» (`SelectiveEditorViewModel.cs:719`). El peralte está en «Rack», grupo «Peralte de poste» (`:646`). OV-05 (3) dice «Guarda el dibujo» sobre el dibujo nuevo de la Parte B, que todavía no tiene nombre. |

**Detalle de CC-02.**
- La página manda el texto al borrador solo con Enter o al perder el foco (`VariablesPageView.xaml.cs:100-105`, `CommitInspectorDefinition` en `VariablesPageViewModel.cs:843-846`).
- Mientras tanto, `IsDirty` solo cuenta filas ya confirmadas (`:308-309`), y `CanUpdate` lo exige (`:345`). El botón enlaza `IsEnabled="{Binding CanUpdate}"` (`VariablesPageView.xaml:80-81`).
- Con una variable existente y la página limpia, «Actualizar» está inactivo. Un botón inactivo de WPF no toma el foco, así que la caja no lo pierde y el clic no hace nada.
- Con «Nueva variable» pasa lo mismo mientras el valor esté vacío.
- No hay preview ni `TextChanged` que confirme antes del clic.
- Lo comprobé por lectura, no en la UI: ninguna prueba existente pulsa ese botón con texto sin confirmar, y escribir una exigiría escribir en el repositorio.
- La guía de Lote 01 usaba la misma frase. Eso no cambia la lectura del código.

**Detalle de CC-04.**
- El plugin vuelve a leer el registro y los racks antes de planear (`RackCadVariablesDoorCommands.cs`, `WriteVariables`: `ReadProjectVariables` y después `PlanWrite`). La huella que se compara es solo la del registro (`RackCadVariablesDoor.cs:84-85, 101-102`), y escribir tramos no la cambia.
- La guarda corre solo en el ejecutor (`ProjectVariableMutationExecutor.cs:285`, que llama a `RegistryCommit.Prepare`, que llama a `AccreditRacksInScope`). La página no la evalúa.
- Por eso, con relectura o sin ella, la página activa «Actualizar» y el rechazo es el mismo `PropagationRefusal`, no `StalePlanText`. El resultado esperado (3) no cambia.

## Guía OV: hay filas a corregir

El texto propuesto para la sección añadida es este. Las filas que no se mencionan quedan como están.

**§17.4: regla nueva (5 bis), para CC-02.**
> **Confirmar en «Variables».** Lo escrito en «Nombre» o en «Valor o fórmula» va al borrador con Enter o al salir de la caja. La página lo dice: «Un número en pulgadas, o «=» y una fórmula. Lo escrito va al borrador al salir del campo o con Enter.». Hasta entonces «Actualizar» sigue inactivo y pulsarlo no hace nada. Por eso cada paso dice «pulsa Enter y después «Actualizar»».

**§17.2, paso 4 (CC-02).**
> 4. En «Variables», pulsa «Nueva variable». Escribe `HOLG` en «Nombre», haz clic en «Valor o fórmula», escribe `3` y pulsa Enter. Pulsa «Actualizar».

**OV-01, paso (4) (CC-02).**
> (4) «Variables» › «Más…» › «Volver a leer del dibujo». Elige `HOLG`, pon `3.5` en «Valor o fórmula», pulsa Enter y después «Actualizar».

**OV-02, paso (1) (CC-02).**
> (1) Cierra los editores. «Variables» › «Más…» › «Volver a leer del dibujo». Pon `HOLG` = `3`, pulsa Enter y después «Actualizar».

**OV-03, pasos (1), (3), (4) y (7) (CC-02, CC-04 y CC-03).**
> (1) Cierra los editores. «Variables» › «Más…» › «Volver a leer del dibujo». Pon `HOLG` = `4`, pulsa Enter y después «Actualizar».
>
> (3) «Variables» › «Más…» › «Volver a leer del dibujo». Pon `HOLG` = `3`, pulsa Enter y después «Actualizar».
>
> (4) Sin descartar ese borrador y con todos los editores cerrados, pulsa «Actualizar todo (1)» en la cabecera de la ventana. Lee el mensaje y la lista de resultados; después pulsa «Entendido».
>
> (7) «Variables»: pon `HOLG` = `3.75`, pulsa Enter y después «Actualizar». No abras ningún rack.

Los resultados esperados de OV-03 no cambian.

**OV-05, paso (3) (CC-06).**
> (3) Guarda el dibujo (la primera vez pide un nombre, por ejemplo `OV-B.dwg`), ciérralo y vuelve a abrirlo. `RACKCAD` y abre `B` con «Editar aquí».

**OV-06, pasos (1) y (2), y resultado (4) (CC-02, CC-06 y CC-01).**
> (1) Cierra los editores. «Variables» › «Nueva variable»: escribe `MEDIDA` en «Nombre», haz clic en «Valor o fórmula», escribe `3` y pulsa Enter. Pulsa «Actualizar».
>
> (2) Abre `C`, pestaña «Rack». Vincula a `MEDIDA`, eligiéndola en la lista, «Peralte del poste» (grupo «Peralte de poste»), «Holgura horizontal» y «Holgura vertical». Pulsa «Actualizar», espera «Limpio» y cierra el editor.
>
> Resultado (4): La pregunta nombra a `C` y, entre paréntesis, en minúsculas y separadas por comas, «peralte del poste», «holgura horizontal» y «holgura vertical», en el mismo orden que la línea «C · …» de (3). **FAIL:** «Otra propiedad» o «Tolerancia horizontal» en cualquiera de las dos

**OV-08, pasos (A1) y (b) (CC-02).**
> (A1) Cierra AutoCAD. Abre AutoCAD 2025 con un dibujo nuevo en pulgadas y haz `NETLOAD` del DLL de la base. `RACKCAD`. `RACKVARIABLES`: «Nueva variable», escribe `HT` en «Nombre», haz clic en «Valor o fórmula», escribe `4` y pulsa Enter; pulsa «Actualizar».
>
> (b) `RACKVARIABLES` › «Más…» › «Volver a leer del dibujo». Pon `HT` = `3`, pulsa Enter y después «Actualizar». Después pulsa «Descartar» y abre `L`.

**§17.6, citas (CC-05).**
> - nota y error: `SelectiveEditorView.xaml:139-142`.
>
> … Vistas premarcadas solo en un rack nuevo: `SelectiveEditorViewModel.Ins.cs:137-138` (comentario) y `OpenInsertPanel`, a continuación.

## Seguimientos

- Dos comentarios siguen hablando solo de «Peralte del poste», aunque la plantilla ya sirve a los tres campos vinculables (D-27): `SelectiveEditorView.xaml:114-116` y `SelectiveEditorView.xaml.cs:82`. Afecta solo a comentarios; conviene corregirlo en el próximo lote que toque esos archivos.
- En OV-06, que el Owner anote el orden real de la línea «C · …». Así el orden queda medido en lugar de deducido.
- CC-02 no está medido en la UI. Si el Owner pulsa «Actualizar» sin Enter y la escritura ocurre, la regla 5 bis sigue siendo inocua: Enter no dispara nada más, porque el botón no es `IsDefault`.

## Comprobado sin desviación

**Identidad y READY-07.**
- `D:/l02-wd` está en `bfcfcce1`, con el árbol limpio (0 líneas) al empezar, después de las pruebas y al terminar.
- `fb59d858..bfcfcce1` es un solo commit, y solo de documentos.

**READY-08, la V3 sigue intacta.**
- El blob `277e0727236c30b41cf5886c05a0669c784b360e` es el mismo en `7e138a66`, en `fb59d858` y en `bfcfcce1`.
- No hay diff del archivo entre `7e138a66` y `fb59d858`.

**READY-09, todo es añadido.**
- Decisiones y evidencia desde `7e138a66`: +2626 líneas y −0.
- En `docs/automation` y `docs/initiatives`, el único archivo con líneas borradas es el contrato mutable (7/7 en `78ab53b9`: estado FROZEN, `freeze_ref` y `ov_assignment_ref`). WORKFLOW §11.4 (1) lo admite.
- Que `status: claimed` se mantenga hasta la integración sigue el precedente de Lote 01.

**READY-04.**
- `git ls-remote` da `origin/main` = `50bac487`, ancestro de `fb59d858`.
- La rama remota está en `bfcfcce1`.

**READY-05 y CI.**

| Run | SHA | Resultado |
|---|---|---|
| 48544412309 | `fb59d858` | success, 4 de 4 jobs |
| 48545683448 | `bfcfcce1` | success |
| 48530595214 | `6f249a9c` | success |

**READY-01..03.**
- Lo que §16 afirma coincide con el mapa, las decisiones §§16-22 (D-27 = L02-OVP-01) y §15.
- Hay cero A-n.
- Lote 03 (fondo de tarima y larguero de piso) quedó fuera por una decisión del Owner anterior al Freeze.

**Allowlist §14 y delta §11.**
- `50bac487..fb59d858 -- src` toca 21 archivos: 10 en `Application/ProjectVariables`, 4 en `Application/VentanaRackCad` y 7 en `UI/VentanaRackCad`.
- No cambian el Plugin, `UI/Systems`, `UI/Controls` ni `Domain`. El editor clásico no cambia (X-L02-1); el cambio de P-L02-16 viene del dominio en Application.
- `SelectiveEditorView.xaml` solo cambia 2 atributos de la plantilla. `LinkedPropertyReconciler` y `VariablesPageViewModel` solo cambian las etiquetas, que ahora salen de la tabla.
- La fila de ROADMAP viene del bootstrap `1fdb29f2`, anterior al Freeze. FOUNDATIONS, ideas futuras y la guía de variables están en `bd56bd32` y `094f9ed5`, como declara READY-02.

**Mapa.**
- Los 22 IDs P-L02 tienen fila, y L-01..L-08 están cubiertos.
- Los métodos de prueba citados existen, incluidos los dos renombrados.
- Los 29 archivos de prueba que cambian aparecen en el mapa. `BindingInspectionDomainTests` es nuevo; la V3 admite «vigente o nueva». `SelectiveRestorePanelTests` y `SelectiveSafetyTabTests` están en las filas de P-L02-10.

**Pruebas UI filtradas, 12 de 12 en verde** (build de `fb59d858`; los src y tests de `bfcfcce1` son idénticos):
- `ANewSelectivoOffersTheHolgurasAsALiteralThatSaysItIsLinkedOnceInserted` (2)
- `AfterTheFirstInsertionTheHolgurasOfTheSameEditorStayLiteralAndSayToReopen` (2)
- `ALiteralRefusedByTheAdmissionStaysLiveModifiedAndBlocksUpdateInsertViewAndTheHeaderChange` (2; es el mismo camino `LinkedPending` de OV-03 (6))
- `LiveTextInAHolguraIsModifiedAndBlocksUpdate…` (2)
- `AReferenceOfTheToleranceChosenWithTheMouseThatLeavesAMedioFrenteWithNoRoom…` (1)
- `TheButtonDesvincular` (3)

**Textos de la guía.**
- Las 76 citas literales existen en `src`.
- Las 49 compuestas coinciden por composición: fuentes, «En vigor», «<Título>: Confirma el valor…», ayudas de Desvincular, inserción, escritura de Variables, dominio, coma decimal, `LinkLaterText`, rechazos `Draft`/`Propagation`/`RefusalOf`, «No se escribió nada: falló «Variables». …», pendientes de biblioteca y de restaurar, la línea «C · …», las líneas del clásico de la base y del Candidato, y «La gobierna…».
- Las citas `archivo:línea` son correctas salvo las dos de CC-05.

**Receta de OV-03 y OV-08.**
- Largo del larguero = 42 × 2 + holgura × 3, y resto = largo − X − (R − 1).
- Con 4: largo 96 y resto 1. Con 3: largo 93 y resto −2, se rompe. Con 3.75: largo 95.25 y resto 0.25, cabe.
- Fuentes: `SelectiveMedioFrente.cs:107-121`, `SelectiveGeometryResolver.cs:428-433`, `SelectiveEditorCell.cs:14-16`, `SelectiveEditorViewModel.Ins.cs:399-401` y `:302-304`.
- Otros valores: 3.5 da 94.5 y 7; `=HOLG-3` con 3 da 0, dentro del dominio ≥ 0; 4 × 1.23456 = 4.93824 se muestra como 4.938.

**Encadenado de OV-01 a OV-08.**
- `HOLG` pasa por 3, 3.5, 3, 4, 3.75 y vuelve a 4 con «U». Nunca baja de 3, así que la vertical de `B` nunca sale del dominio.
- Vertical de `B`: literal 6, luego `=HOLG-3`, luego la fórmula de OV-05, y al final el literal 4.93824.
- Holgura horizontal de `C`: literal 4 en OV-04, vinculada a `MEDIDA` en OV-06.
- Al reabrir el DWG en OV-05, la página Variables es nueva y lee de nuevo.
- Los editores están abiertos o cerrados donde cada paso lo necesita, y el estado final de cada OV es la precondición de la siguiente, con las salvedades de CC-02 y CC-04.

**Por paso.**
- OV-03 (4): no hay pregunta de confirmación, porque el ítem Variables no tiene marca de obsoleto. El fallo sale en Apply (`RackCadUpdateAll.cs:471-472`) junto con «No se pudo escribir».
- OV-03 (6): se verificó con la prueba equivalente del peralte.
- OV-04: los pendientes cuentan en `RefreshDirty`, se rechazan biblioteca y restaurar, Escape limpia, Descartar funciona y el cierre pregunta.
- OV-05: volver a escribir un valor cuenta como cambio. 4.938 da «Modificado» y 4.93824 da «Limpio».
- OV-07: la nota de rack nuevo, «Holgura horizontal: debe ser un número mayor o igual que cero.» y el texto de la coma decimal.
- OV-08, Parte A: es ejecutable con `50bac487`, verificado con `git show`: página Variables, «Partir el frente» y «Aplicar tramos», y la línea de estado del clásico «Tolerancia horizontal · variable: HT = 4 · el literal de este rack queda congelado en 4.».
- OV-08, Parte C: el rechazo viene de la guarda; `L` entra en alcance porque tiene la entrada del vínculo de la tolerancia (`RegistryCommit.cs:342`).
