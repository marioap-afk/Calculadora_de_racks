# I-71 — Freeze delta: cotas por vista de Dinámico en la ventana RackCad

Frozen: YES

Unit: `I-71`. Workflow: V2. Archetype: EXTENSION. Rama `fix/dinamico-cotas-por-vista-ventana`, base `c8a5273d`.
Contrato: [I-71-dinamico-cotas-por-vista-ventana.md](I-71-dinamico-cotas-por-vista-ventana.md). Decisiones: [decisions/I-71.md](../automation/decisions/I-71.md).
Discovery delta: [evidencia](../automation/evidence/I-71-evidence.md) §2. Fuente V1 consumida sin reescribirla: I-50
([ADR-0035](../adr/0035-visibilidad-de-cotas-por-tipo-de-vista.md)). Origen del contenido: la orden del Coordinador del 2026-11-28
(decisiones §1). Versión 2: atiende la revisión R1 del Architect (decisiones §2).

Una vez congelado es inmutable; todo cambio posterior es una enmienda `A-n` en el registro de decisiones.

## 1. Autoridad (sin cambio)

- La visibilidad es autoridad del **rack × tipo de vista** y vive en el diseño (ADR-0035 §1-§3). `DimensionDetail` y `DimensionStyle` siguen
  globales. `Section` y la instancia física no crean políticas.
- La ventana **consume** `DimensionViewPolicy.EffectiveDetail` (lo que muestra cada casilla) y `DimensionViewPolicy.FromEditor` (lo que guarda);
  no copia su lógica.
- El estado editable es el del borrador (`DynamicDraftEditor.Annotations`); el DWG solo se escribe por las fronteras existentes
  (`Annotations → BuildDesign → Design/System → SnapshotForWrite → puerta → DTO/JSON`). Serializers, DTO, emisores, comandos y puertas no cambian.

## 2. Comportamiento observable

Dinámico → pestaña **Rack** → expander existente **«Poste y anotaciones»** (sigue plegado al abrir; el resto de su diseño no cambia):

1. **«Cotas»**: lista con las etiquetas de Selectivo — Ninguna → `None`, Mínimo → `Minimal`, Estándar → `Standard`, Detallado → `Detailed`.
2. **«Mostrar cotas en:»** y tres casillas independientes en un `WrapPanel`: **Frontal**, **Lateral**, **Planta**, con nombres accesibles
   «Mostrar cotas en la frontal», «Mostrar cotas en la lateral», «Mostrar cotas en la planta».
3. Binding bidireccional; habilitados solo cuando el editor puede editarse (`CanEdit`).
4. Frontal gobierna la frontal de salida y la de entrada; Lateral el lateral y todos sus cortes por poste; Planta la planta.
5. Las casillas reflejan la política también con «Ninguna»; ese nivel sigue produciendo cero cotas.
6. Sin selector de estilo; `DimensionStyle` se conserva exactamente por los caminos existentes.

## 3. Estado, compatibilidad y fallos

| ID | Regla |
|---|---|
| E-01 | Nuevo con los valores por defecto (sin diseño de origen): Cotas = Ninguna, política `null`, las tres casillas marcadas. |
| E-02 | Abierto del dibujo, de un proyecto o de la biblioteca: detalle (con el acotado de rango vigente de `LoadFrom`) y política se conservan; abrir no escribe nada. |
| E-03 | `null`/ausente: se muestran las tres marcadas **sin** escribir 7 al cargar ni al recomponer sin tocar las casillas. |
| E-04 | Entero presente: las casillas muestran sus bits 1, 2 y 4; el valor no se normaliza. Editar sustituye solo esos bits y conserva cualquier otro, signo incluido (`FromEditor`). |
| E-05 | La referencia de las casillas es **lo último que leyó el borrador** (abrir del dibujo, de un proyecto o de la biblioteca; Descartar; la copia de Duplicar), nunca lo que escribió: volver a la selección de esa referencia sin cambio neto devuelve **exactamente** su valor (`null` sigue `null`). Una escritura (Actualizar, Actualizar todo, Insertar vista, la inserción nueva) no cambia la referencia; un Descartar posterior lee lo escrito. Es la semántica de «tocado» por cambio neto de la ventana Selectivo. |
| E-06 | Cambiar solo el detalle no toca la política ni el estilo. |
| E-07 | «Descartar» devuelve detalle y política a lo último leído o escrito; el de una copia de Duplicar, a la base de su original. |
| E-08 | Durante la escritura nada cambia el borrador y los controles vuelven a mostrar el estado vigente. |
| E-09 | Una recomposición rechazada no deja ni detalle ni política modificados sobre el último diseño válido (mecánica prevista, no congelada: la captura y restauración de escalares de `Apply`). |
| E-10 | Cambiar una casilla o el detalle solo modifica el borrador: «Modificado» como cualquier otro campo; el DWG cambia solo con Actualizar, Actualizar todo, Insertar vista o la inserción nueva. |
| E-11 | Apagar cotas conserva la colocación de etiquetas existente (la de `None` para esa vista, ADR-0035 §7). |

## 4. No-objetivos

Selectivo y Push Back (uno o dos sentidos); Cantilever, Camas, Cabecera y Largueros; el editor clásico; UI o menú general, navegación, colas
o selección de vistas a insertar; cotas nuevas, geometría, BOM, motor de cotas, estilos nuevos, migraciones y autoridades nuevas; visibilidad
distinta entre instancias del mismo tipo; unificar la semántica de «tocado» de Push Back o del clásico.

## 5. Obligaciones invariante → prueba

Clases de RED (AR-01): **conductual** = la prueba compila sobre la base y falla por comportamiento; **esqueleto** = falla sobre un esqueleto
temporal no versionado que compila y no hace nada (`SetDimensionViews` sin efecto, `ShowsDimensions` = `false`); **guarda + sabotaje** = es
conservación que la base ya cumple, así que lleva una precondición de no vacuidad y un sabotaje temporal declarado que hace fallar su
oráculo. Las mediciones viven en la evidencia §4.

| ID | Invariante | E cubiertos | Prueba (suite) | RED |
|---|---|---|---|---|
| T-01 | Los controles reales existen en «Poste y anotaciones» (plegado), enlazan, y un Dinámico nuevo muestra Cotas = Ninguna y las tres casillas | E-01 | UI `ANewDinamicoOffersCotas…` | conductual: «Cotas»: 0 listas en «Poste y anotaciones» |
| T-02 | F, L y P independientes y todas sus combinaciones; salida y entrada comparten Frontal; cortes por poste siguen Lateral | — | Core `EachBoxGovernsOnlyItsKind…` (8 casos); UI `EachBoxWritesOnlyItsKind…` | esqueleto: `Assert.Equal(frontal, ShowsDimensions(Frontal))` / valor guardado; UI conductual |
| T-03 | `null` intacto al abrir, recomponer, cambiar solo el detalle y guardar; casillas marcadas | E-03, E-06 | Core `ALegacyNullStaysNull…`, `ANewDinamicoHasNoDimensions…`; UI `ALegacyRackKeepsNull…` | guarda + sabotaje S1 (null→7 al cargar): `Assert.Null` falla; precondición: las tres casillas marcadas (falla en el esqueleto) |
| T-04 | 0, 7, 13, -1, -8 e `int.MinValue`: ida y vuelta exacta; editar preserva bits desconocidos | E-02, E-04 | Core `APresentValueComesBackExact…` (6 casos); UI `APresentValueShowsItsKnownBits…` | esqueleto (la edición); guarda + sabotaje S5 (normalizar al cargar) para la ida y vuelta |
| T-05 | `Dimensions = None` gana sin cambiar política ni estilo | E-06 | Core `NoneWinsWithoutChanging…`; UI `WhatWasWrittenOpensAgain…` (Ninguna conserva las casillas) | esqueleto (política 5 esperada); guarda + sabotaje S2 (Ninguna borra la política) y S4 (la casilla borra el estilo) |
| T-06 | Descartar; retorno a la referencia; la referencia tras una escritura, tras un Descartar posterior y en la copia de Duplicar; bloqueo durante la escritura; rollback de recomposición (el fallo se induce con una entrada inválida puesta directamente sobre `Draft` antes del gesto) | E-05, E-07, E-08, E-09 | UI `DiscardTheWriteInProgress…`, `WhileAutoCADWrites…`, `TheBoxesCompareWithWhatTheDraftRead…`, `ACopyOfDuplicarCompares…` | conductual; oráculo del rollback con sabotaje (sin restaurar la política) |
| T-07 | La inserción nueva, Actualizar e Insertar vista envían la política en `Design` y `System`; el gesto deja el editor Modificado y `Door.Writes` vacío hasta la escritura | E-10 | UI `ANewDinamicoOffersCotas…`, `EachBoxWritesOnlyItsKind…` (Rig existente) | conductual |
| T-08 | Builders productivos y serializar/deserializar/reabrir conservan la selección y las cotas emitidas; la vista nueva de Insertar vista recibe el diseño editado y dibuja con él | E-02, E-05 | Core `EachBoxGovernsOnlyItsKind…`, `TheNewViewOfAnEdit…` (2 casos); UI `WhatWasWrittenOpensAgain…` | esqueleto; UI conductual |
| T-09 | La visibilidad no cambia geometría física, BOM ni estilo | E-06 | Core `TheBoxesChangeNeither…` (8 casos) | guarda + sabotaje S3 (la casilla mueve la geometría) y S4; precondición: la política elegida está en el diseño (falla en 7 de 8 casos del esqueleto; con las tres casillas el diseño es el legacy por definición) |
| T-10 | Las vistas apagadas colocan sus etiquetas como `None` | E-11 | regresión `DynamicDimensionViewsTests.T09_AnOffView_PlacesItsLabelsExactlyAsNone_AndAnOnViewKeepsItsLegacyLabels` | existente (I-50) |

**Selectores y conteos mínimos** (AR-12): Core `FullyQualifiedName~RackCad.Tests.DynamicDraftDimensionViewsTests` = 27 pruebas; UI, los 9 métodos
de `RackCadDynamicEditorTests.Dimensions.cs` por `FullyQualifiedName~RackCadDynamicEditorTests.<método>` = 9 pruebas.

Regresión que se reutiliza: `DimensionViewPolicyTests`, `DimensionViewsLegacyJsonTests`, `DimensionViewsCopySitesTests`,
`DimensionViewsNoneWinsTests`, `DimensionViewsPhysicalAndBomInvarianceTests`, `DynamicDimensionViewsTests`, `DynamicDimensionViewsDocumentTests`,
`DynamicDimensionViewsEndToEndTests`, `RackCadDynamicEditorTests`, `DynamicDraftEditorEquivalenceTests`, `RackInsertedViewDesignTests`; y
`DynamicDimensionViewsWindowTests` (clásico, Legacy) se conserva.

## 6. Matriz de Owner Validation (OV-I71)

Sobre el `FINAL_CANDIDATE_SHA`, AutoCAD 2025, un único smoke breve. Aditiva a la guía §5.8. Actualizar exige un borrador Modificado, así que
cada repetición nombra su cambio.

| OV-id | Escenario | Disparador | Sistema | Datos | Resultado esperado (lo que el Owner ve) | Unidad | Hito intermedio |
|---|---|---|---|---|---|---|---|
| OV-1 | RACKCAD → Nuevo → Dinámico; abrir «Poste y anotaciones»; elegir Estándar y dejar solo Frontal; «Insertar en el dibujo…» con salida, entrada, un lateral y planta | controles nuevos | Dinámico | nuevo | al abrir: «Ninguna» y las tres casillas marcadas; en el dibujo solo las dos frontales tienen cotas | I-71 | no |
| OV-2 | Dejar solo Lateral y Actualizar; Insertar vista con otro corte lateral y otra frontal; cambiar «Numerar frentes» y Actualizar otra vez | propagación | Dinámico | nuevo | frontales y planta sin cotas, laterales con cotas; las vistas nuevas siguen su tipo; tras la segunda actualización la selección sigue igual | I-71 | no |
| OV-3 | Guardar, cerrar y reabrir el DWG; abrir el rack desde la ventana; elegir Ninguna y Actualizar | persistencia y precedencia | Dinámico | nuevo | al reabrir: misma selección y mismo nivel; el estilo de las cotas se ve igual que antes; con Ninguna cero cotas y las casillas conservadas | I-71 | no |
| OV-4 | Abrir un Dinámico sin `DimensionViews` (dibujado antes de I-50 o sin tocar sus casillas); cambiar solo «Cotas» (Ninguna → Estándar, o Estándar → Detallado) y Actualizar; después desmarcar Planta, Actualizar y comparar | legacy e invariancia | Dinámico | legacy | tres casillas marcadas al abrir; tras la primera Actualizar, los tres tipos de vista con cotas al nivel elegido; al desmarcar Planta solo la planta pierde sus cotas; `RACKBOMTOTAL` y la geometría iguales antes y después | I-71 | no |

El «dato `null` conservado» no es observable por el Owner (null y 7 dibujan igual y ninguna orden muestra el JSON): lo cubren T-03 y su sabotaje S1.

## 7. Condiciones STOP

Necesidad de visibilidad distinta entre instancias del mismo tipo; migración, cambio de DTO, autoridad nueva o reinterpretación de
ADR-0035; tocar el clásico, otro sistema, el motor o archivos con ownership activo (I-69, Largueros); necesitar otro archivo productivo
fuera de `DynamicEditorView.xaml`, la clase `DynamicEditorViewModel` en `DynamicEditorViewModel.cs` y el soporte local de
`DynamicDraftEditor.cs`; una contradicción material que el alcance mínimo no resuelva.

## 8. Plan de gates

Un único gate funcional (LIFECYCLE §7): controles, estado y propagación, con T-01..T-09 según la clase de RED de §5 (conductual, esqueleto o
guarda + sabotaje, todos medidos), T-10 como regresión, la nota de uso de la guía §5.8 y la evidencia de `AGENTS.md`. El cierre del gate y
el Candidato pueden ser el mismo SHA.
