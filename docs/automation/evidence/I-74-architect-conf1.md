# I-74 — Conformidad del Architect, ronda 1 sobre `ab566e8d` (literal)

Transporte: `codex exec resume` del mismo hilo `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`. Lo lanzó la sesión
del Implementador (decisiones §§5 y 14) desde el worktree desacoplado `D:/i74-arch` en `5edb58c5`. La sesión no lo leyó ni lo escribió
durante la revisión.
- Inicio 2026-12-09T08:06:15Z, fin 2026-12-09T08:11:11Z, salida 0.
- Worktree limpio antes y después.
- Prompt: CONFORMANCE de `ab566e8d` según PROMPT_TEMPLATES §D (READY-06).

Lo que sigue es el último mensaje de Codex, sin cambios.

---

# I-74 — CONFORMANCE `ab566e8d`

**Revisor:** Architect, Codex, **SEPARATE SESSION**. **Revisor = autor: NO.** Revisión completa. La revisión de G1 del Coordinator consta por separado en decisiones §16.

**Fuentes.** Proposal V5 congelada, decisiones §§11 y 13–16, mapa ejecutable de G1, evidencia §§5–6 y diff `fb862336..ab566e8d`. Sin Freeze delta ni A-n.

**Integridad.** El trabajo se revisó con el árbol limpio en HEAD desacoplado `5edb58c5922680e2420108e36327e80b3b3c3695`. Su padre es `ab566e8df1645424f3368afef194f63212da2e2d` y el hijo solo añade los tres cambios documentales declarados. La referencia local `origin/main` apunta al ancestro `fb862336`. El blob congelado `0a571bb92ef4d1d404c2bdca239a7b4e7676d15d` coincide en el Freeze, el SHA revisado y HEAD. `d598b519` cambió exclusivamente la línea 3 acordada en R6 respecto de `69994eb2a17d51f0f9dbe968c74116b650001820`. El historial de la V5 acredita un solo Freeze y ninguna modificación posterior del artefacto. Quedan verificadas esas comprobaciones de integridad de READY-09.

## Traza

| Invariante | Código del diff | Prueba o guarda y observación |
|---|---|---|
| I-01 | `ProjectPropertyIds` y `SelectiveLinkedProperties` | P-02 fija los tres tokens con un oráculo independiente. WP-0 registró RED sin la tercera entrada. |
| I-02 | `WithDesign` copia carrier, mapa, entradas y `ExtensionData`. `Reconcile` opera sobre la copia y conserva la entrada si la fuente coincide. | P-03–05, P-20, P-27 y P-35/36. Al retirar el congelado, P-20 GUARDAR observó `4.5` en el lugar del literal `3`. |
| I-03 | El descriptor resuelve el general. El sistema conserva los overrides y el editor bloquea «Aplicar a todos» cuando gobierna un vínculo. | P-07/08, P-12 y P-47/47b. WP-K observó `3.142` al retirar la rederivación, aunque el poste seguía heredando. |
| I-04 | `SelectiveEffectiveDesignResolver`, inspección de I-49 y admisión del borrador. | P-13 comprueba los diagnósticos de los efectivos inválidos. P-28 comprueba el rechazo en escritura cuando falla una dependencia nueva. |
| I-05 | `SelectiveSplitFitGuard` usa `SelectiveSegmentFit`. Lo consumen la admisión, R3 y `RegistryCommit.Prepare` antes de escribir. | P-14, P-23/23j, P-31 y P-46. Distinguen ajuste anterior y candidato, defecto previo, discrepancia con iguales escalares y rollback. |
| I-06 | `SelectiveFormedOnlyBinding.Refusal` se usa en resolver, salida, reparación, reestampado, transición, reconciliación de entrada y semilla de biblioteca. | P-10, P-15/16, P-24 y P-41. WP-X hizo fallar la regla por presencia y los sitios Core al retirar sus llamadas. WP-E cubrió el séptimo sitio en UI. |
| I-07 | `CommitState`, `Admission`, `TryUnlink`, `TryStage` y el cableado WPF. | P-11, P-33, P-42 y P-43 distinguen compromiso, rechazo y rollback. El Escape real tiene un caso sin cubrir y disconforme, **AR-I74-13**. |
| I-08 | `SelectiveOpeningObservation`, `PlanSelectiveApply`, `ConfirmSelectiveWrite`/`ConfirmSelectiveInsertion` y `Renew`/`Discard`. | P-22, P-28–30 y P-34a–n observan fuente y efectivo concurrentes, relectura antigua, escritura parcial y segunda edición. La correlación de respuesta tiene una brecha, **AR-I74-14**. |
| I-09 | Ambas mitades usan `SelectiveReconciledSystem.For` antes de dibujar. | P-09, P-37 y P-47b contrastan el sistema entregado al dibujo con geometría y BOM. WP-K registró `3.142` en vez de `3.14159` sin rederivación y WP-F verificó el cableado de las dos mitades. |
| I-10 | `WithDesign`, reconciliación, reestampado y payload compartido de «Insertar vista». Biblioteca y Duplicar materializan según el canal. | P-10, P-18/20, P-32, P-34k y P-44 cubren fuente, literal, promoción pegajosa y artefactos con `e ≠ R(e)`. P-44 caracteriza X-1. |
| I-11 | El carrier congela por descriptor. Los estados declarados conservan la autoridad de ambas holguras. | P-19 y P-27 conservan sus controles de efectivo y documento final en Core y UI. |
| I-12 | `FinalStatesFor` lee el literal efectivo mediante el descriptor y lo transporta a `Reconcile`. | P-01 comprueba `3.5` en el documento después de Enter, desde Core y la ventana. |
| I-13 | `ForNewRack`/`MarkInserted` mantienen el campo literal en el mismo editor. `PlanNewRack` rechaza fuentes no literales. | P-32 y P-34l cubren borrador nuevo, copia, biblioteca y primera inserción. |
| I-14 | `UpdateDirty` compara JSON, nombre y estados finales. `RefreshDirty` añade el texto pendiente. | P-33 distingue fuentes con igual efectivo, reversión, descarte y cierre. El estado visual tras Escape está afectado por **AR-I74-13**. |
| I-15 | `CheckUndeclared` compara `v == e` y aplica `R(e)` mediante la tabla cerrada con solo `selective.postPeralte`. | P-25/26 y P-45 rechazan el valor incompatible y el uso de `R` para otra propiedad. P-38/39/40 caracterizan E-1, cultura y el alcance clásico. |
| I-16 | Catálogo y resolvedor alimentan `ChangeDefinition` y `ProjectVariablesBatch.Plan`. El ejecutor acredita registro y vistas de destino antes de mutar. | P-06 comprueba los racks consumidores. P-23(i2) distingue recuperación con vínculo conservado y recuperación que rompe un medio frente. |
| I-17 | `SetRackPostPeralte`, `SetPeralteForAllPosts` y `Recompose` protegen el efectivo gobernado. | P-12 fuerza el intento literal y la divergencia, con rechazo. P-43 comprueba la restauración de estados. |

Contrasté las aserciones con los RED registrados por WP, incluidos los sabotajes de WP-X y el RED específico de P-47b. Las guardas de texto acreditan cableado y orden. La evidencia de ejecución procede de los registros versionados y de los cuerpos de commit.

## Allowlist, fronteras y no-objetivos

- **34 de 34 archivos de `src` admitidos por V5 §13.** En `RackCadWindowViewModel.cs` el diff tiene exactamente los tres hunks de CD-I74-10, correspondientes a apertura, escritura y confirmación del Selectivo. El diff preserva `RackSelectiveWindow*`, `LinkedPropertyEditor.cs` y `RackCadRackDoorPort*`. No amplía el catálogo a otra propiedad, el motor de expresiones, ID23, los builders, los comandos públicos ni el esquema persistido.
- **R0–R3.** R0 exige la observación y sus entradas pertinentes. R1 compara estado y efectivo de apertura incluso si el final desvincula. R2 reconcilia contra el registro vigente. R3 compara el ajuste sobre el candidato que se dibujaría. Los cuatro llamadores pasan el catálogo de producto: Aplicar, Insertar y las dos comprobaciones de Actualizar todo.
- **Confirmación.** En Aplicar y Actualizar todo comprobé mitad, Propiedades, relectura y `Confirm`. Nuevo confirma las vistas releídas tras Propiedades y usa el registro leído después del despacho. Insertar conserva su frontera sin escritura de la pestaña Propiedades y liga la relectura al redibujo medido y al authored serializado. `Renew`, `MarkInserted` y `Discard` conservan la distinción entre lo enviado y la confirmación vigente. La excepción de correlación queda en AR-I74-14.
- **Propagación.** `Prepare` acredita el authored releído, el registro candidato y los efectivos antes del primer `TryWrite` o redibujo. `A₀` se obtiene sobre una copia que retira las fuentes reparables fallidas. Con cambio exacto del peralte, se comprueba el ajuste del candidato ejecutado y se bloquea el plan entero si pierde un medio frente que cabía. `PalletTolerance` por sí sola queda fuera de la guarda.
- **D-11, E-1 y X-1.** `InsertSelectiveViews` conserva cinco `return -1;` y una serialización authored mediante su helper. `ApplySelectiveEdit` serializa su authored una vez. Ambas mitades seleccionan el sistema reconciliado antes de usarlo. E-1 conserva el rechazo de la casilla que redondea a cero. X-1 queda en el artefacto de biblioteca del clásico para este peralte.

## Desviaciones exactas

| ID | Clase y disposición | Fuente, implementación o evidencia | Autoridad |
|---|---|---|---|
| G1-D-01 | **NON-MATERIAL**, aceptada | V5 §12 y §16 de decisiones. Superficies previas para compilar el RED, con fallo observado por aserción. | Coordinator |
| G1-D-02 | **NON-MATERIAL**, aceptada para las caracterizaciones enumeradas | WP-A/B/R y evidencia §6. La maquinaria genérica ya satisface esas filas en E. P-20 conserva RED medido al retirar el carrier, P-10 en la semilla UI y P-23 en la guarda. | Coordinator |
| G1-D-03 | **BEHAVIORAL-WITHIN-FREEZE**, aceptada con esa clase explícita | V5 §§4–8 y D-12. Los mensajes completan motivos delegados. Los textos cerrados se conservan, con las brechas de comportamiento indicadas abajo. | Coordinator |
| G1-D-04 | **NON-MATERIAL**, aceptada | V5 §§7.2 y 9. `IncompatibleUndeclaredEdit` nombra el rechazo tipado exigido. | Coordinator |
| G1-D-05 | **BEHAVIORAL-WITHIN-FREEZE**, aceptada | V5 §5.1, sitio 1. `ToDomain()` acredita primero la forma del documento. La aplicabilidad decide antes de inspeccionar sus fuentes. | Architect + Coordinator |
| G1-D-06 | **BEHAVIORAL-WITHIN-FREEZE**, aceptada con esa clase explícita | V5 §6.3 y P-34f/g/k/l/n. `AppliedWithWarnings` puede portar confirmación válida, `NoMutation` responde sin escritura confirmada y el `switch` de Nuevo preserva el orden. | Architect + Coordinator |
| G1-D-07 | **MATERIAL de procedimiento**, reclasificada | V5 §15, pasos 6–9, y Lifecycle §7.6. Evidencia §6 registra el push antes de terminar Full. El SHA coincide y la secuencia congelada se incumplió. **AR-I74-15.** | Architect + Coordinator, conforme a Workflow |
| G1-D-08 | **EDITORIAL**, aceptada | La guía `variables-y-formulas.md` contiene la conducta visible y el aviso de confirmación. | Coordinator |
| G1-D-09 | **NON-MATERIAL**, aceptada | V5 §8 y P-23. `Unchanged` con `None` representa paso sin escritura de registro. El overload sin catálogo bloquea si hay racks en ámbito y el ejecutor usa el de cuatro argumentos. | Coordinator |

Las desviaciones adicionales de implementación son **AR-I74-13 y AR-I74-14**, ambas **MATERIAL** por afectar comportamiento congelado. Deben corregirse dentro del Freeze y revisarse por Architect y Coordinator sobre la punta resultante.

## OV y FOUNDATIONS

**READY-08.** OV-01 a OV-07 conservan disparador, datos, resultado y asignación al **Lote 01**, sin retiros. Se pueden preparar para el SHA revisado según V5 §15. El expediente acredita el build Debug del gate. La identidad del DLL que se entregará y la preparación final para Owner Validation quedan por acreditar al fijar el Candidato.

**FOUNDATIONS.** La entrada I-74 figura como **pendiente de integración**. La tercera entrada mecánica, el carrier aislado, la guarda compartida y los siete sitios tienen traza en el diff. Se consume la fundación integrada de I-48. El punto M-06 es `LinkedPropertyEditSession.Admission`, usado por la ventana y opcional para los consumidores existentes.

## REQUIRED CHANGES

**AR-I74-13 — Escape con texto idéntico al comprometido.**  
**Elemento y evidencia.** V5 §§4 y 6.2, I-07/I-14. `SelectiveEditorView.xaml.cs:109–120` propaga cambios de texto, confirmaciones y rechazos. `LinkedPropertyEditor.ResetToCommitted` cancela la sesión y reasigna el texto, sin emitir confirmación. Si el usuario vuelve a teclear exactamente el texto comprometido, Escape limpia la sesión pero la reasignación del mismo texto no notifica al ViewModel. Puede quedar «Modificado» en caché. La prueba real de Escape cambia `3.5` a `3`, por lo que sí obtiene `TextChanged`.  
**Cierre.** Notificar el gesto de cancelación desde el cableado permitido y demostrar RED→GREEN en WPF al volver a teclear el mismo texto. Verificar que Escape limpia el pendiente y «Modificado» sin admitir ni escribir.

**AR-I74-14 — Respuesta de escritura de otro rack con el mismo número.**  
**Elemento y evidencia.** V5 §6.3, I-08. `RackCadWindowViewModel.OnDesignWritten` consume `_inFlight` por número antes de verificar la identidad del rack de la respuesta. `Confirms` comprueba después solo `Confirmed.RackId`. Un `Written` de otro rack con el número vigente puede desbloquear el borrador, aplicarle la respuesta de Propiedades o incluso marcar un borrador nuevo como insertado. P-34j prueba otro número, abandono y rechazo, pero omite otro rack con el mismo número.  
**Cierre.** Verificar la identidad de la respuesta antes de consumir la petición o tocar el borrador. Probar que la respuesta equivocada deja pendiente la petición correcta y no altera inserción, base, propiedades ni observación. La respuesta correlacionada posterior debe completar la operación normalmente.

**AR-I74-15 — G1-D-07 no acredita la secuencia congelada de cierre.**  
**Elemento y evidencia.** V5 §15 y Lifecycle §7.6. La evidencia §6 confirma que el push de `ab566e8d` precedió al final de las suites locales. Eso conserva la identidad de las corridas, pero deja incumplida la secuencia exigida para G1.  
**Cierre.** En la punta corregida, acreditar commit limpio → Core Full y UI Full → push y CI exacto leído → revisión del Coordinator. Registrar la disposición material de la ronda anterior y reiniciar READY desde READY-02 conforme a Lifecycle §9.

## OPTIONAL IMPROVEMENTS

Ninguno.

**Resultado: NON-CONFORMING para `ab566e8df1645424f3368afef194f63212da2e2d`.** AR-I74-13, AR-I74-14 y AR-I74-15 impiden cerrar READY-06 sobre este SHA.
