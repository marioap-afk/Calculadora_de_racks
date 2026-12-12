# I-74-L03 — Revisión R2 del Architect sobre la Proposal V2 (literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar).
- Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l03-arch`, en `09b501e2`. La sesión no lo leyó ni lo escribió
  durante la revisión.
- Versión revisada: `docs/initiatives/I-74-L03-proposal-v2.md`, blob `f7cc5421`, con el ADR-0055 propuesto.
- Inicio 2026-12-12T02:46:27Z, fin 2026-12-12T02:52:41Z, salida 0. Registro de errores vacío. Worktree limpio antes y después.
- Órdenes de lectura: 58, de ellas 9 con salida distinta de 0.

Lo que sigue es el último mensaje de Codex, sin cambios.

---

Veredicto: CHANGES REQUIRED

| ID | Estado | Disposición |
|---|---|---|
| AR-L03-08 | CERRADO | V2 §6.3 y P-L03-24/36 acreditan ambas lecturas, comparan documento, destinos, estados y efectivos exactos, y distinguen los tres resultados de colocación. P-L03-36 cubre el caso que `LinkedPropertyEditState.Equals` no distingue (`:67–68`). |
| AR-L03-09 | PARCIAL | V2 §§6.2–6.4 y P-L03-37 cierran el cambio de efectivo por el registro: insertar rechaza y «Duplicar» pasa la guarda del último diseño válido (`SelectiveDraftEditor.Splits.cs:46–90`). Queda la coherencia geométrica si cambian los productos, AR-L03-21. |
| AR-L03-10 | PARCIAL | V2 §§2.2 y 6.1 y P-L03-38/39 cubren alta local, sustitución A → B y retirada indivisible antes de congelar (`LinkedPropertyReconciler.cs:184–206`). Dos selecciones con el mismo `ElementId` pueden tener configuraciones distintas y cambiar de precedencia (`SelectiveSafetyFamilies.cs:37–60`). La V2 las declara indistinguibles sin justificar U-05. Para una fila pertinente, acreditar que sigue gobernando la misma selección o rechazar la ambigüedad. |
| AR-L03-11 | PARCIAL | V2 §5, §11, ADR-0055 D8 y P-L03-40 fijan precedencia, confirmación y motivo. La ruta de Variables pierde la observación antes del commit. Véase AR-L03-18. La aceptación de la extensión de D18 sigue pendiente del Owner. |
| AR-L03-12 | CERRADO | V2 §4.3 y P-L03-42 gobiernan el reemplazo completo que hoy hace el diálogo, incluido texto vivo y Descartar (`SelectiveEditorViewModel.Safety.cs:429–451`). Retirar el modo «solo registro» elimina la necesidad de modificar `RackCadRackDoorPort.Variables.cs:20,35–40`. |
| AR-L03-13 | PARCIAL | V2 §13.1 ya exige WPF real, retirar la fila, sabotear rutas y medir todo `src/`. La prueba aún debe usar una longitud dentro del contrato. Su fila de rack es `AnnotationScale`, que el editor muestra sin unidad (`SelectiveEditorViewModel.cs:2616–2618`), fuera del dominio de producto que U1 admite. Alinear también su ejecución con los adaptadores disponibles en cada gate. |
| AR-L03-14 | CERRADO | V2 §§3 y 6.4 y P-L03-41 conservan el documento completo, el crudo y los datos desconocidos hasta reabrir. Sustituyen la reconstrucción desde el diseño de `RackCadWindowViewModel.Drafts.cs:468–471` y distinguen el literal nuevo del heredado. La pestaña «Propiedades» tiene otro portador, AR-L03-19. |
| AR-L03-15 | CERRADO | V2 §§8.1 y 11 fija el claro mínimo por rack, su agravamiento y el dueño de los textos. P-L03-43 cubre el cambio de poste sin agravamiento. Coincide con el agregado que ya consume el panel (`SelectiveSafetyView.cs:363`, `RackCadSafetyPanel.cs:650–657`). |
| AR-L03-16 | CERRADO | OV-01/02 separan HOLG de PER, OV-04 ejercita las tres medidas y OV-13 distingue conflicto y colocación parcial. Los resultados de BOM ya separan la longitud del desviador del saque y del primer nivel (`SelectiveBomBuilder.cs:215–250,298–349`). |
| AR-L03-17 | PARCIAL | V2 §16.1 asigna el aviso visible de Variables a G1, los diez pines a G3 y un corte por código y pruebas. La ruta de página existe (`RackCadWindowViewModel.Variables.cs:184–224`). El mapa sigue pendiente y G1 promete probar BOM con fila sintética de familia mientras deja el contexto de ese adaptador para G2 (`SelectiveKindHandler.cs:70`). |

| ID | Severidad | Clase (REQUIRED/OPTIONAL) | Hallazgo | Evidencia (archivo:línea) | Cambio exigido |
|---|---|---|---|---|---|
| AR-L03-18 | BLOCKER | REQUIRED | El lote de Variables toma la mutación de reparación y descarta su `PlanReadSet`. Si solo repara una fila de familia, puede llegar al ejecutor con `None`, sin observaciones y fuera de `Inputs`. Incluso si relee, comparar solo «sin destino para esta familia» admite que se haya sustituido la fuente confirmada por otra. | `ProjectVariablesBatch.cs:389–403,487–506`; `ProjectVariableMutationPreflight.cs:687–700`; `RegistryCommit.cs:157–166,252–265`; `PlanReadSet.cs:286–298`. | Conservar las observaciones en el plan final y acreditar fuente y motivo releídos. Exigir RED desde la página para una reparación sola y otra combinada con cambios de variables. Destino reaparecido, fuente sustituida o catálogo indisponible deben dejar cero escrituras. Mantener el ámbito de encaje de V3 §8. |
| AR-L03-19 | MAJOR | REQUIRED | La foto asíncrona de «Duplicar» omite las filas de «Propiedades». Hoy se copian después de abrir la copia, desde el editor original. Reusar esa llamada al recibir la respuesta puede copiar filas editadas durante la espera o perderlas si el original se cerró. | V2 §§4.2, 6.4; `RackCadWindowViewModel.Drafts.cs:361–369`; `RackCadWindowViewModel.NewRackProperties.cs:33–42`. | Capturar las filas al pulsar y aplicarlas solo a la copia que se crea. Ampliar P-L03-44 con una edición posterior del original y comprobar qué filas llegan al insertar la copia. |
| AR-L03-20 | MAJOR | REQUIRED | Las salidas del borrador anticuado no son equivalentes. Con ocho borradores, «Duplicar» se rechaza y desvincular sacrifica la fuente. Con menos de ocho, aceptar el efectivo vigente exige crear otro borrador y retirar el anterior. | V2 §§4.2, 6.3; `RackCadWindowViewModel.Drafts.cs:123–129`; `RackCadDrafts.cs:105–108`. | Mantener el rechazo sin escribir. Definir una salida explícita que conserve el vínculo y funcione con los ocho puestos ocupados, por ejemplo reemplazar ese borrador mediante el mismo plan acreditado de «Duplicar» tras un gesto del usuario. Si la guarda rechaza, conservar intacto el original. |
| AR-L03-21 | MAJOR | REQUIRED | Los efectivos vinculados pueden coincidir mientras cambia la geometría resuelta. V2 §6.3 reutiliza el sistema del borrador. El resolver usa productos para posicionar niveles y `SelectiveNew` carga su propio catálogo. Confirmar números y documento no acredita por sí solo la geometría de ese sistema. | V2 §§2.2, 6.3; `SelectiveGeometryResolver.cs:118–130`; `RackViewBatchProducts.cs:28–47`. | En la inserción vinculada, usar los mismos productos para acreditar y preparar las vistas. Si cambian, acreditar también el encaje de la geometría que se dibujará contra el último diseño válido, o rechazar antes de colocar. Probar catálogo distinto con el mismo efectivo. |

**2. C-R3-1.** CERRADA formalmente. Una acreditación previa y un documento sellado por orden, con transacciones por vista según I-55. La confirmación acredita su propia lectura y compara documento, destinos de las propiedades, estados y efectivos exactos. AR-L03-21 protege la geometría que se entrega a la colocación.

**3. Decisiones nuevas.** (a) Acepto rechazar sin refresco automático, con la salida de AR-L03-20. (b) Es correcto bloquear la apertura cuando el destino es indeterminado. Variables repara la ausencia acreditada, bajo D18 y con aceptación del Owner. (c) Acepto reutilizar la lectura completa. Su coste se mide en G2. (d) Acepto identidad y reparación en G3 si ningún token de familia es productivo antes y G1 conserva las pruebas del lector y escritor.

**4. Complejidad.** Se pueden compartir los casos de dominio, fuente y persistencia en la batería común. Reservaría la ventana real y los sabotajes para las fronteras que esa batería no alcanza. Si la vista previa resulta lenta, calcularla al pedirla conserva el aviso obligatorio de la escritura sin recalcularlo en cada pulsación.

**5. Gates.** G1 aún no está acreditado. La estimación y el corte mejoran, pero falta el mapa ejecutable y alinear la prueba de BOM con su adaptador. Antes del Freeze siguen pendientes las respuestas del Owner y su aceptación de ADR-0055.

SEPARATE SESSION. Revisor = autor: NO.
