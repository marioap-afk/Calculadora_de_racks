# I-74 — Revisión adversarial del Architect, ronda 1 (literal)

Transporte: `codex exec -s read-only` (codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar: modelo `gpt-6.2-sol`, effort high),
lanzado por la sesión del Implementador por orden del Owner (decisiones §5). Hilo `01a2588f-0525-72a0-8014-876c5b715237`;
inicio 2026-12-09T02:08:16Z, fin 2026-12-09T02:12:11Z, salida 0, worktree limpio antes y después. Prompt = encabezado de transporte +
encargo del Coordinador literal. Lo que sigue es el último mensaje de Codex, sin cambios.

---

# I-74 — ARCHITECT REVIEW — Proposal V1

**Review mode: SEPARATE SESSION**  
**Revisor = autor: NO**  
**Revisor = Codex** · modelo GPT‑6, variante exacta sin confirmar · `codex-cli 0.167.0-alpha.3.2` observado.

| Entrada | Identidad verificada en Git |
|---|---|
| Paquete revisado | `8bfbf1d9691c94b41fd22ac9530893d1b3f1b804` |
| Proposal | `docs/initiatives/I-74-proposal-v1.md` · blob `a8d6a46b2c4d9e213cd507ceb506a13340f884dc` |
| Discovery delta | `docs/initiatives/I-74-discovery-delta.md` · blob `08e373efe590bf698a04d493f978c15b4e46a4cb` |
| Discovery original | `c03c6fc4cfb2c8013c2f2146eb04486ca2ec473c` |
| Base de producto | `fb862336d2df84517ab4570c533ee3061a7b523e` |

ID22, Lote 01, Workflow V2. Rama `architecture/ampliacion-sistema-parametrico`, Claim-Id `f08184d4-20d4-4dba-b62e-c5232a31b4fe`. Revisión estática sobre árbol limpio.

## AGREED POINTS

- **FOUNDATION EVOLUTION.** Una sola propiedad Length en pulgadas, `selective.postPeralte`, para el general del Selectivo formado. El resolvedor efectivo mantiene su autoridad. Los postes heredados siguen el general, los overrides conservan su autoridad y los builders consumen el sistema resuelto. Se mantienen CD-I74-01 y CD-I74-02, con su autorización versionada, y el clásico conserva sus dos editores vinculables.
- **Persistencia vigente.** `PropertyValues` admite el token con promoción pegajosa a 2.x y conservación de 3.x. La construcción efectiva determina la aplicabilidad. Un formado que volvió de estructural puede conservar 3.x y admitir el vínculo. `RACKDUPLICAR` adquiere un RackId propio y conserva el vínculo válido y su VariableId. «Duplicar» borrador siembra un rack literal. La biblioteca exporta una copia materializada.
- **Materialidad.** M-01 por autoridad, M-02 por persistencia, M-03 por comportamiento, M-04 por fallos, M-05 por fronteras compartidas y M-08 por las dos superaciones autorizadas. M-06 y M-07 quedan desactivados con las disposiciones Q-A1 y Q-A5. EXP-09 se cierra con esa delimitación. El acuerdo exacto y el Freeze pueden registrar las superaciones autorizadas. No se requiere un ADR nuevo para el diseño acotado aquí.
- **EXP-07 y CD-I74-10.** Confirmé en la referencia local de T6-LG `e05c21cf` que sus hunks de `RackCadWindowViewModel.cs` afectan registro de petición, espera y parada. Se admite el paralelo para apertura, escritura y confirmación del Selectivo. La Proposal debe reflejar CD-I74-10, con comunicación y revalidación de la superficie ampliada antes de escribir. La segunda integración sigue la actualización de base y la evidencia exacta vigentes.

## DISAGREEMENTS

- §4 omite «Insertar vista» al enumerar las escrituras desde la ventana, mientras I-10 sí la incluye. §5 promete aborto ante fallo de redibujo y el `Actualizar` individual vigente puede confirmar tras redibujar una sola hermana.
- §13 R-4 difiere una ruta capaz de producir BOM a partir del authored de un documento que I-06 declara incompatible.
- §11 pide RED indiscriminado y deja implícito el cierre formal del gate. §12 excluye superficies que los contratos de confirmación, salida y propagación necesitan.

## MATERIAL RISKS

- Un cambio de fuente con igual valor puede desaparecer al cerrar el borrador. Una desvinculación concurrente puede fijar un valor obsoleto. Una confirmación parcial puede dejar hermanas divergentes y presentar el borrador como limpio.
- Aceptar el valor redondeado del clásico en la reconciliación deja un segundo problema si el escritor dibuja con el sistema que el clásico ya calculó desde esa caja.
- Una guarda de medios frentes que tome ambos valores del registro candidato puede pasar en verde aunque permita que un frente se dibuje entero.

## REQUIRED CHANGES

**CR-I74-01 — Cambios paramétricos con igual geometría · REQUIRED.**  
**Cláusula y autoridad.** §§4, 6 y 9, I-07/I-08. CD-I74-02/03 e I-48, estado final comprometido.  
**Evidencia y motivo.** `SelectiveEditorViewModel.UpdateDirty` compara JSON y nombre. `SnapshotForWrite` lleva los estados aparte, y `RackCadUpdateAll` excluye candidatos limpios. Se puede perder autoría sin variar una cota.  
**Cierre.** Congelar que «Modificado» incluye fuente canónica y literal comprometido frente a la base confirmada. Probar literal 3 → referencia a 3, A → B con igual efectivo, dos expresiones canónicamente distintas con igual resultado, desvinculación con igual efectivo y reversión exacta. Acreditar Actualizar, inclusión en Actualizar todo, Descartar y confirmación al cerrar. Los textos pendientes siguen la regla de confirmación de I-49.

**CR-I74-02 — Concurrencia al desvincular · REQUIRED.**  
**Cláusula y autoridad.** §§5–6, I-08, P-22/P-28/P-29. CD-I74-03/07 y ADR-0043.  
**Evidencia y motivo.** `LinkedPropertyEditState.Equals` solo compara `CommittedLiteral` y `Source`. `PlanSelectiveApply` omite los literales finales en `revalued`. Si el efectivo abierto era 3, el borrador desvincula y el dibujo pasa a 4, comparar solo estados permite materializar 3.  
**Cierre.** Capturar copias inmutables del authored, fuente y efectivos originales pertinentes a la apertura. Comparar con la relectura del dibujo incluso si el final es literal. Al crear un vínculo, proteger también el literal de apertura que se va a congelar. Reacreditar las fuentes finales y sus dependencias con el registro vigente, incluida la relectura de Actualizar todo tras Variables. P-29 debe aislar la comparación del efectivo original. P-28 debe cambiar una dependencia nueva que altere el resultado o lo invalide. Un renombre con el mismo VariableId y efectivo conserva su identidad.

**CR-I74-03 — Confirmación y renovación · REQUIRED.**  
**Cláusula y autoridad.** §§4, 6, 9 y 12, I-08/I-10, P-30. CD-I74-03, I-64 A-14 y ADR-0034.  
**Evidencia y motivo.** `RackDesignWritten` carece de observación confirmada. Las respuestas de `RackCadWindowViewModel.cs:903` y `.UpdateAll.cs:735` pasan `SentJson` y `SentName`. `MarkWritten` renueva esos campos y Descartar reutiliza `_openedStates`. Además, `AnswerForApply` admite éxito con un redibujo y `ApplySelectiveEdit` puede dejar una hermana con el documento anterior.  
**Cierre.** Definir para Actualizar, Actualizar todo, Insertar vista y primera inserción cómo la respuesta correlacionada acredita el authored efectivamente confirmado y su proyección equivalente a `SelectiveEditorOpen`. Reutilizar la respuesta y las transacciones vigentes donde acrediten el resultado. Cubrir rollback, respuesta tardía, cancelación de colocación con y sin redibujo confirmado, nombre automático, Descartar tras escribir y segunda edición con expresión canónica. Un fallo conserva la observación anterior. Una escritura paramétrica entre hermanas requiere probar el aborto completo prometido en §5. M-05 y M-04 alcanzan la respuesta y los adaptadores Selectivo de `RackCadRackDoorCommands.cs`, `RackCadUpdateAllCommands.cs` y, según la costura elegida, `RackSelectivoCommands.cs`. Incluir la confirmación en el ownership de los puntos Selectivo del ViewModel.

**CR-I74-04 — Salida estructural · REQUIRED.**  
**Cláusula y autoridad.** §§5, 9 y 13 R-4, I-06/P-24. CD-I74-04, ADR-0054 D4 y ADR-0049 D-27.  
**Evidencia y motivo.** `RackOutputVerdict.EvaluateStructural` llama `Deserialize().ToDomain()` y construye el BOM. Un 3.0 estructural válido salvo por el vínculo puede dar `Allow`. `HandlerBlockedReason` solo bloquea `Deny`, por lo que devolver `Undetermined` por esa incompatibilidad dejaría pasar la puerta del handler.  
**Cierre.** Incorporar `RackOutputVerdict.cs` a la allowlist. La misma regla de aplicabilidad debe producir un bloqueo tipado y visible en la puerta de salida. P-24 debe observar el veredicto y el bloqueo del handler para un fixture que, al quitar la corrección, produzca `Allow`, con controles estructural válido y formado 3.x vinculado. Preservar los tratamientos vigentes de catálogo ausente y errores ajenos.

**CR-I74-05 — Estados anterior y candidato · REQUIRED.**  
**Cláusula y autoridad.** §§2, 4–5, 9 y 12, I-05/P-14/P-23/P-31. CD-I74-05, ADR-0043 y AGENTS.  
**Evidencia y motivo.** `RackMutation` lleva `AuthoredOutput`, `EffectiveOutput` y destinos. El ejecutor prepara geometría desde el candidato y después `RegistryCommit.Prepare` acredita la relectura y el registro a escribir. La coincidencia de destinos acredita pertenencia física, pero deja abierta la coherencia del authored anterior y del candidato dibujado.  
**Cierre.** Fijar dónde se acreditan, antes de escribir, el authored y registro anteriores y el candidato que realmente se confirmará. Admito comprobar ambos contra la misma relectura transaccional o transportar y reacreditar snapshots suficientes. La guarda pura comparte `SelectiveSegmentFit` con el borrador y se aplica en las fronteras que escriben cambios del peralte, con el mismo catálogo para ambos estados. Probar un frente que cabía y deja de caber, un defecto previo, un cambio exclusivo de `PalletTolerance`, un plan desactualizado y un consumidor inválido entre varios. Acreditar cero escrituras definitivas de variables y vistas al rechazar, incluido Actualizar todo. Si se cambia el plan o su acreditación, declarar M-05 y las rutas concretas junto al ejecutor.

**AR-I74-06 — Compatibilidad de precisión del clásico · REQUIRED.**  
**Cláusula y autoridad.** §§4–5 y 9, I-09/P-25/P-26, Δ-3. CD-I74-01, I-64 S-02 y ADR-0034.  
**Evidencia y motivo.** `RackSelectiveWindow.xaml.cs:3192` formatea con `0.###` invariante y `:2854` exige que la relectura sea positiva. Un efectivo como `0.0004` se muestra como cero y el clásico rechaza antes de reconciliar. Para `3.0004`, los escritores compartidos de `RackSelectivoCommands.cs` usan el `SystemToInsert` calculado con la caja redondeada, aunque se persista la fuente que resuelve `3.0004`.  
**Cierre.** Definir cómo la frontera de escritura sigue el efectivo reconciliado al actualizar o insertar, y explicitar el resultado para positivos que redondean a cero. Si la promesa de guardar sin tocar requiere una excepción al acuerdo del Owner, elevar ese caso al Coordinador antes del Freeze. Probar otro cambio legítimo junto a un peralte vinculado de más de tres decimales, rechazo incompatible, coherencia entre dibujo y BOM y lectura con punto y coma decimales.

**AR-I74-07 — Carrier authored y rutas que omiten la resolución · REQUIRED.**  
**Cláusula y autoridad.** §§3, 5–6, 9 y 12, I-02/I-06/I-10. I-48, I-49 D20 y ADR-0034/0054.  
**Evidencia y motivo.** `WithDesign` comparte `PropertyValues` y `Reconcile.Apply` modifica ese mapa. El preflight puede alterar su propia entrada. `RepairBrokenRack` puede quitar una fuente declarada reparable antes de llamar al resolvedor. `SelectiveAuthoredRestamp` deserializa y reestampa sin resolver. `CreateSelectiveDraft` carga authored desde biblioteca y solo avisa por las dos holguras.  
**Cierre.** Aislar el candidato y conservar los valores y metadatos de las entradas intactas, incluso una referencia admitida con `ExtensionData`. Probar que una reconciliación rechazada deja la entrada intacta y que serializar/releer conserva las líneas y minores vigentes. Distinguir campos desconocidos preservables de tokens o fuentes que exigen rechazo. Acreditar el bloqueo de estructural con vínculo en reparación y duplicación, con la misma regla de Q-A1, y fijar el manejo de una plantilla externa ligada sin pérdida silenciosa al crear el borrador. Ejercitar el rechazo de `PlanNewRack` ante una petición vinculada y la conservación de un vínculo válido al duplicar en el DWG. Actualizar la allowlist según las fronteras elegidas.

**AR-I74-08 — Gesto, identidad y estado del editor · REQUIRED.**  
**Cláusula y autoridad.** §§4, 6 y 9, I-07/P-11/P-13. I-48 regla 20.13, I-49 G10/C4 y ADR-0049 D-14.  
**Evidencia y motivo.** `LinkedPropertyEditSession` distingue selección por VariableId, literal por Enter, fórmula canónica y borrador pendiente. Su parser literal usa cultura invariante y acepta finitos sin comprobar el rango del campo. La guarda de medios frentes puede rechazar después de que la sesión haya aceptado el gesto.  
**Cierre.** Fijar la semántica de desvincular sano materializando el efectivo completo, la edición literal explícita y el rechazo de un vínculo roto por la vía ordinaria. Usar las opciones **y** el contexto del peralte del mismo registro acreditado. Probar homónimos, renombre, referencia frente a expresión, diagnósticos de dependencia, `Rack.*` rechazado, sintaxis numérica del editor documentada, Escape y que una guarda rechazada conserve juntos fuente, literal y geometría. Actualizar e Insertar vista deben respetar la confirmación explícita de cambios de fuente.

**AR-I74-09 — Gates y Owner Validation verificables · REQUIRED.**  
**Cláusula y autoridad.** §§9–12. Lifecycle §§6–9, Workflow §11.5, AGENTS y guía manual §7.2.  
**Evidencia y motivo.** La lista pide RED para P-01..P-32, incluida P-21 absorbida y pruebas de conservación. La matriz carece de disparador, datos nuevo/legacy, asignación e hito. OV-03 necesita una operación exitosa separada para observar undo, ya que el rechazo esperado no escribe.  
**Cierre.** Versionar el mapa ejecutable de pruebas y distinguir RED→GREEN conductual de caracterizaciones, con conteos. Identificar cierre del gate sobre commit limpio, Core Full, CI de push exacto y revisión del Coordinador. Una corrida operativa puede servir a ese gate y a cualquier otra obligación cuyo SHA, clase y alcance coincidan. READY-06 precede al Candidato. Mantener las evidencias propias del Candidato y completar la matriz OV asignada al Lote 01, con escenarios de confirmación, frontera de salida y rollback de propagación que ejerciten el cableado real de AutoCAD.

## OPTIONAL IMPROVEMENTS

Ninguna.

## Q-A1..Q-A5

- **Q-A1.** Regla pura de aplicabilidad en Selectivo, invocada desde `ResolveWith` y reutilizada por los caminos de CR-I74-04 y AR-I74-07. Decide por construcción y presencia del token. Resultado sugerido `IncompatibleHeaderConstruction`, con propiedad y motivo específico. El descriptor conserva sus accesores mecánicos.
- **Q-A2.** Llamar la guarda desde el ejecutor, condicionada a la acreditación de CR-I74-05 antes de cualquier escritura. El `EffectiveOutput` actual solo acredita el lado candidato del plan. `SelectiveSegmentFit` sigue decidiendo si cabe.
- **Q-A3.** EXP-01(a) **clase B para este consumidor**. La evaluación entrega finitos, `BindingInspection.AcceptsDomain` exige `> 0` y el setter literal del peralte excluye cero, negativos, NaN e infinito. La coincidencia cubre el dominio del valor. El redondeo clásico pertenece a la compatibilidad de su entrada y se resuelve en AR-I74-06.
- **Q-A4.** Aceptar `e` y `R(e)` como valores exactos compatibles de esa casilla clásica, con su formato invariante y su contrato de lectura. Aplicar la política en la reconciliación de esta compatibilidad concreta. Conservar el efectivo completo para geometría y persistir el literal authored congelado.
- **Q-A5.** `WithDesign` congela por presencia usando los descriptores vigentes sobre un carrier independiente. El reconciliador verifica la edición incompatible y aplica los estados declarados. Acreditar el comportamiento de ambas holguras y la independencia del documento de entrada.

## CONSENSUS STATUS

**CHANGES REQUIRED** para `docs/initiatives/I-74-proposal-v1.md`, blob `a8d6a46b2c4d9e213cd507ceb506a13340f884dc`, en el commit `8bfbf1d9691c94b41fd22ac9530893d1b3f1b804`. Los cinco REQUIRED del Coordinador siguen abiertos. La siguiente versión requiere revisión exacta antes del Consensus Freeze.