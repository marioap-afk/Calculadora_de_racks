# I-71 — Freeze delta: cotas por vista de Dinámico en la ventana RackCad

Frozen: NO

Unit: `I-71`. Workflow: V2. Archetype: EXTENSION. Rama `fix/dinamico-cotas-por-vista-ventana`, base `c8a5273d`.
Contrato: [I-71-dinamico-cotas-por-vista-ventana.md](I-71-dinamico-cotas-por-vista-ventana.md). Decisiones: [decisions/I-71.md](../automation/decisions/I-71.md).
Discovery delta: [evidencia](../automation/evidence/I-71-evidence.md) §2. Fuente V1 consumida sin reescribirla: I-50
([ADR-0035](../adr/0035-visibilidad-de-cotas-por-tipo-de-vista.md)). Origen del contenido: la orden del Coordinador del 2026-11-28
(decisiones §1).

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
| E-01 | Nuevo: Cotas = Ninguna, política `null`, las tres casillas marcadas. |
| E-02 | Existente: detalle y política cargados se conservan; abrir no escribe nada. |
| E-03 | `null`/ausente: se muestran las tres marcadas **sin** escribir 7 al cargar ni al recomponer sin tocar las casillas. |
| E-04 | Entero presente: las casillas muestran sus bits 1, 2 y 4; el valor no se normaliza. Editar sustituye solo esos bits y conserva cualquier otro, signo incluido (`FromEditor`). |
| E-05 | Volver a la selección cargada sin cambio neto devuelve **exactamente** el valor cargado (`null` sigue `null`). «Cargado» es lo último que leyó el borrador (`LoadFrom`: abrir, Descartar, copia de Duplicar). |
| E-06 | Cambiar solo el detalle no toca la política ni el estilo. |
| E-07 | «Descartar» devuelve detalle y política a lo último leído o escrito. |
| E-08 | Durante la escritura nada cambia el borrador y los controles vuelven a mostrar el estado vigente. |
| E-09 | Una recomposición rechazada no deja ni detalle ni política modificados sobre el último diseño válido (`CaptureScalars`/`RestoreScalars` los incluyen). |
| E-10 | Cambiar una casilla o el detalle solo modifica el borrador: «Modificado» como cualquier otro campo; el DWG cambia con Actualizar, Insertar vista o la inserción nueva. |
| E-11 | Apagar cotas conserva la colocación de etiquetas existente (la de `None` para esa vista, ADR-0035 §7). |

## 4. No-objetivos

Selectivo y Push Back (uno o dos sentidos); Cantilever, Camas, Cabecera y Largueros; el editor clásico; UI o menú general, navegación, colas
o selección de vistas a insertar; cotas nuevas, geometría, BOM, motor de cotas, estilos nuevos, migraciones y autoridades nuevas; visibilidad
distinta entre instancias del mismo tipo.

## 5. Obligaciones invariante → prueba (RED conductual antes de implementar)

| ID | Invariante | Prueba (suite) | RED esperado sobre la base |
|---|---|---|---|
| T-01 | Los controles reales de `DynamicEditorView` existen en «Poste y anotaciones», enlazan y permiten elegir detalle y vistas | `RackCadDynamicEditorTests.Dimensions` (UI) | no compila / controles ausentes |
| T-02 | F, L y P independientes, y sus combinaciones; salida y entrada comparten Frontal | UI + `DynamicDraftDimensionViewsTests` (Core) | API ausente |
| T-03 | `null` intacto al abrir, recomponer sin cambios, cambiar solo el detalle y guardar; casillas marcadas | UI + Core | API ausente |
| T-04 | 0, 7, 13, -1, -8 e `int.MinValue`: ida y vuelta exacta; editar preserva bits desconocidos | Core | API ausente |
| T-05 | `Dimensions = None` gana sin cambiar política ni estilo | Core | API ausente |
| T-06 | Descartar, retorno a la selección inicial, bloqueo durante la escritura y rollback de recomposición | UI | API ausente |
| T-07 | Inserción nueva, Actualizar e Insertar vista envían la política en `Design` y `System` (Rig existente) | UI | API ausente |
| T-08 | Builders productivos y serializar/deserializar/reabrir conservan la selección y las cotas emitidas; la vista nueva recibe el diseño editado | Core + UI | API ausente |
| T-09 | La visibilidad no cambia geometría física, BOM ni estilo | Core | API ausente |

Regresión que se reutiliza: `DimensionViewPolicyTests`, `DimensionViewsLegacyJsonTests`, `DimensionViewsCopySitesTests`,
`DimensionViewsNoneWinsTests`, `DimensionViewsPhysicalAndBomInvarianceTests`, `DynamicDimensionViewsTests`, `DynamicDimensionViewsDocumentTests`,
`DynamicDimensionViewsEndToEndTests`, `RackCadDynamicEditorTests`, `DynamicDraftEditorEquivalenceTests`, `RackInsertedViewDesignTests`; y
`DynamicDimensionViewsWindowTests` (clásico, Legacy) se conserva.

## 6. Matriz de Owner Validation (OV-I71)

Sobre el `FINAL_CANDIDATE_SHA`, AutoCAD 2025, un único smoke breve. Aditiva a la guía §5.8.

| OV-id | Escenario | Disparador | Sistema | Datos | Resultado esperado | Unidad | Hito intermedio |
|---|---|---|---|---|---|---|---|
| OV-1 | Nuevo: RACKCAD → Nuevo → Dinámico; default; Estándar y solo Frontal; insertar salida, entrada, lateral y planta | controles nuevos | Dinámico | nuevo | Ninguna y tres casillas marcadas al abrir; solo las dos frontales con cotas | I-71 | no |
| OV-2 | Solo Lateral y Actualizar; insertar otro corte lateral y otra frontal; repetir una actualización | propagación | Dinámico | nuevo | frontales y planta sin cotas; laterales con cotas; las vistas nuevas siguen su tipo; la selección no se pierde | I-71 | no |
| OV-3 | Guardar, cerrar, reabrir; abrir el rack en la ventana; Ninguna y Actualizar | persistencia y precedencia | Dinámico | nuevo | selección, nivel y estilo conservados; con Ninguna cero cotas y casillas conservadas | I-71 | no |
| OV-4 | Abrir un Dinámico sin `DimensionViews` y actualizar sin tocar las casillas; comparar geometría y BOM antes/después de cambiar la visibilidad | legacy e invariancia | Dinámico | legacy | tres casillas marcadas; dibujo y dato legacy conservados; geometría y BOM iguales | I-71 | no |

## 7. Condiciones STOP

Necesidad de visibilidad distinta entre instancias del mismo tipo; migración, cambio de DTO, autoridad nueva o reinterpretación de
ADR-0035; tocar el clásico, otro sistema, el motor o archivos con ownership activo (I-69, Largueros); necesitar otro archivo productivo
fuera de `DynamicEditorView.xaml`, la clase `DynamicEditorViewModel` en `DynamicEditorViewModel.cs` y el soporte local de
`DynamicDraftEditor.cs`; una contradicción material que el alcance mínimo no resuelva.

## 8. Plan de gates

Un único gate funcional (LIFECYCLE §7): controles, estado y propagación, con T-01..T-09 en RED→GREEN, la nota de uso de la guía §5.8 y la
evidencia de `AGENTS.md`. El cierre del gate y el Candidato pueden ser el mismo SHA.
