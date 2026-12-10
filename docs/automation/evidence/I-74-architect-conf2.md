# I-74 — Conformidad del Architect, ronda 2 sobre `f8ef8d45` (literal)

Transporte: `codex exec resume` del mismo hilo `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar). Lo lanzó la sesión del Implementador (decisiones §§5 y 14) desde el worktree
desacoplado `D:/i74-arch` en `310ef2eb`. La sesión no lo leyó ni lo escribió durante la revisión.
- Inicio 2026-12-09T10:12:28Z, fin 2026-12-09T10:17:26Z, salida 0.
- Worktree limpio antes y después.
- Prompt: CONFORMANCE de `f8ef8d45` según PROMPT_TEMPLATES §D (READY-06).

Lo que sigue es el último mensaje de Codex, sin cambios.

---

# I-74 — CONFORMANCE f8ef8d45

**Revisores:** Architect (Codex). Review mode: SEPARATE SESSION. Revisor = autor: NO. Revisión completa.

**Fuentes:** Proposal V5 congelada, decisiones §§11 y 13–17, mapa G1, evidencia §§5–8 y conformidad 1. Revisé `fb862336..f8ef8d45` y el expediente documental de `310ef2eb`. Los resultados de ejecución proceden de la evidencia versionada.

**Integridad:** `310ef2eb63cdae8af5fb3c21553ec76c4b3f08ff` es el hijo documental directo del candidato propuesto. Ambos contienen `docs/initiatives/I-74-proposal-v5.md` con el blob `0a571bb92ef4d1d404c2bdca239a7b4e7676d15d`. El Freeze `d598b519` cambió exclusivamente la línea 3 acordada del blob `69994eb2a17d51f0f9dbe968c74116b650001820`. Sin Freeze delta ni A-n. La referencia local `origin/main` coincide con la base `fb862336`, ancestro del candidato.

## Traza

| Invariante | Código y prueba o guarda |
|---|---|
| I-01 | `ProjectPropertyIds` y `SelectiveLinkedProperties`. P-02 fija el catálogo de tres propiedades. |
| I-02 | `WithDesign` aísla el documento entregado a `Reconcile`. P-20 y P-35/36 distinguen conservación del literal, copia y tratamiento de desconocidos. |
| I-03 | El descriptor resuelve el general y el sistema preserva los overrides. P-12 y P-47/47b distinguen herencia, semilla redondeada y salida efectiva. |
| I-04 | `SelectiveEffectiveDesignResolver` y admisión del borrador. P-13 y P-28 cubren efectivos inválidos y dependencias nuevas que fallan. |
| I-05 | `SelectiveSplitFitGuard` usa `SelectiveSegmentFit` desde admisión, R3 y `RegistryCommit.Prepare`. P-14, P-23, P-31 y P-46 cubren ajuste anterior, candidato y rechazo del conjunto. |
| I-06 | `SelectiveFormedOnlyBinding.Refusal` gobierna los siete sitios. P-15/16, P-24 y P-41 cubren transición, entradas incompatibles y puerta de salida. |
| I-07 | `Admission`, `TryUnlink` y cableado WPF. P-11, P-42 y P-43 conservan su traza. AR-I74-13 añade el Escape con el mismo texto. |
| I-08 | `SelectiveOpeningObservation`, R0–R3, confirmación y renovación. P-22, P-28–30 y P-34a–n conservan su traza. AR-I74-14 añade la respuesta de otro rack con el número vigente. |
| I-09 | Las dos mitades usan `SelectiveReconciledSystem.For`. P-09, P-37 y P-47b observan el efectivo que llega a dibujo y BOM. |
| I-10 | Carrier, reestampado, inserción de vista y materialización por canal. P-10, P-18/20, P-34k y P-44. |
| I-11 | El carrier y los descriptores preservan la autoridad de las dos holguras. P-19 y P-27. |
| I-12 | `FinalStatesFor` transporta el literal al reconciliador. P-01 comprueba el documento escrito. |
| I-13 | `PlanNewRack` exige literal y `MarkInserted` conserva esa condición. P-32, P-34l y la regresión de primera inserción de AR-I74-14. |
| I-14 | `UpdateDirty` compara diseño, nombre y estados de fuente. `RefreshDirty` incorpora el pendiente. P-33 y el Escape real de AR-I74-13. |
| I-15 | `CheckUndeclared` admite `e` y aplica `R(e)` solo al peralte. P-25/26 y P-38–40/45. |
| I-16 | `ChangeDefinition`, `ProjectVariablesBatch.Plan` y `RegistryCommit.Prepare` acreditan consumidores y estados efectivos antes de escribir. P-06 y P-23(i2). |
| I-17 | `SetRackPostPeralte`, `SetPeralteForAllPosts` y `Recompose` protegen el efectivo gobernado. P-12 y P-43. |

Los RED por WP conservan su traza, incluidos los sabotajes de WP-X y el `3.142` observado en P-47b al retirar la rederivación. El delta mantiene los 34 archivos de `src` dentro de la allowlist y cambia cuatro archivos de pruebas de V5 §12. En `RackCadWindowViewModel.cs` siguen siendo tres responsabilidades del Selectivo, con dos hunks para confirmación. El clásico, los comandos públicos, el esquema, los builders, el motor de expresiones y los demás no-objetivos quedan fuera del diff. E-1 y X-1 conservan su alcance. `FOUNDATIONS` sigue pendiente de integración, consume I-48 y documenta `Admission` como extensión opcional.

### Cierres de la conformidad 1

- **AR-I74-13 — CERRADO.** El manejador de Escape se registra en el mismo `TextBox`, después del control y con `handledEventsToo`. Notifica al ítem de la sesión vigente sin pasar por admisión ni escritura. El RED de `90398fab` dejó `IsDirty` activo al reteclear `3` y pulsar Escape. El GREEN cubre pendiente, «Limpio» y peralte conservado.
- **AR-I74-14 — CERRADO.** `OnDesignWritten` compara el rack para peticiones del Selectivo antes de consumir `_inFlight`. Las pruebas del candidato comprueban espera, primera inserción, nombre, diseño, Propiedades, base de «Descartar» y `Opening` de la siguiente escritura. La respuesta legítima posterior completa la operación. Sin la guarda fallan ambas pruebas. Al retirar también las aserciones inmediatas de espera y escritura, ambas fallan por `Zona=Otro`.
- **AR-I74-15 — CERRADO.** Evidencia §7.4 registra el commit limpio, builds Debug, Core Full con 20 872 aprobadas y UI Full con 3 581 aprobadas, ambas con cero fallos. El push solo de `f8ef8d45` fue a las 10:03:55Z, después de ambas suites. El run `48277239231`, `event=push`, rama exacta y SHA exacto, quedó 4/4 y se leyó a las 10:11:42Z antes del GATE PASS de decisiones §17.

## Desviaciones exactas

| ID | Clase y disposición | Fuente y evidencia | Autoridad |
|---|---|---|---|
| G1-D-01 | NON-MATERIAL, aceptada | V5 §12. Superficies de compilación con RED por aserción. | Coordinator |
| G1-D-02 | NON-MATERIAL, aceptada | Evidencia §6. Caracterizaciones enumeradas con los RED conductuales correspondientes conservados. | Coordinator |
| G1-D-03 | BEHAVIORAL-WITHIN-FREEZE, aceptada | V5 §§4–8. Motivos delegados. Los defectos de Escape y correlación se corrigieron por separado. | Architect + Coordinator |
| G1-D-04 | NON-MATERIAL, aceptada | V5 §§7.2 y 9. `IncompatibleUndeclaredEdit` representa el rechazo tipado. | Coordinator |
| G1-D-05 | BEHAVIORAL-WITHIN-FREEZE, aceptada | V5 §5.1. El resolver acredita la forma antes de decidir aplicabilidad e inspeccionar fuentes. | Architect + Coordinator |
| G1-D-06 | BEHAVIORAL-WITHIN-FREEZE, aceptada | V5 §6.3. `AppliedWithWarnings` puede portar confirmación válida, `NoMutation` queda sin confirmación y Nuevo conserva el orden. | Architect + Coordinator |
| G1-D-07 | MATERIAL de procedimiento, cerrada en el nuevo SHA | V5 §15 y evidencia §§6 y 7.4. El push anticipado de `ab566e8d` sigue registrado como incumplimiento histórico. | Architect + Coordinator |
| G1-D-08 | EDITORIAL, aceptada | Guía de variables. Aviso de confirmación documentado. | Coordinator |
| G1-D-09 | NON-MATERIAL, aceptada | V5 §8 y P-23. `Unchanged` con `None` conserva el camino sin escritura de registro. | Coordinator |
| G1-D-10 | NON-MATERIAL, aceptada | Evidencia §7.2 y `5eaabde7`. La sonda produjo 1, 2 y 5 rechazos con 0, 1 y 4 activaciones. La colección aísla las dos clases admitidas por §12 sin excluir pruebas ni debilitar aserciones. El run fallido `48261717463` queda registrado como fallido y sin relanzamiento. | Architect + Coordinator |
| G1-D-11 | NON-MATERIAL, aceptada | CD-I74-10 y decisiones §17. Las cuatro líneas tras `:888` pertenecen a confirmación del Selectivo. Contrasté ese tramo con `e05c21cf`. El aviso literal y el complemento bastan como comunicación por el canal vigente. §17 acredita el texto del complemento, cuya entrega a T6-LG corresponde a ese canal. | Architect + Coordinator |
| AR-I74-16 | NON-MATERIAL de documentación, REQUIRED para READY-08 | Evidencia §8. La guía requiere corregir la selección de referencia y hacer observable la precisión y la secuencia de escritura. | Coordinator |
| AR-I74-17 | MATERIAL de validación, REQUIRED | V5 §15 y evidencia §8. La ruta escrita de OV-05 bloquea el cambio de variable que debe provocar el conflicto posterior. | Architect + Coordinator |

**READY-01..09.** READY-01, 02, 04, 05, 07 y 09 están acreditados para el alcance revisado. READY-03 queda abierto por los hallazgos nuevos y READY-06 queda sin conformidad del Architect. En READY-08, los siete escenarios siguen asignados al Lote 01. La identidad medida del DLL en `D:\i74-ov` es suficiente para la preparación del binario, con ProductVersion `1.0.0+f8ef8d458f9aa3de418b04876a3da5efe6e4622f` y SHA-256 `89C0D2383CA360B2FD38A8FEB98DD73DABAF798D35E690B0F08AFF141F329C6A`. Tomé esas mediciones del expediente. READY-08 sigue abierto por la guía y la ejecución corresponde al Owner.

## REQUIRED CHANGES

**AR-I74-16 — Guía ejecutable de Owner Validation.** En OV-01, `LinkedPropertyEditor.RefreshCandidates` deja la lista sin selección y `LinkedPropertyEditSession.TryCommitByEnter` rechaza una referencia directa de varias palabras sin selección explícita. El caso 8 de `LinkedPropertyEditSessionTests` lo caracteriza. En OV-02, los datos indicados no distinguen el efectivo completo de su presentación a tres decimales. En OV-07, `SelectiveEditorViewModel.CanUpdate` exige un borrador modificado para que la primera escritura ocurra.

**Cierre verificable.** Versionar en evidencia §8 la selección explícita de `Peralte General` seguida de la comprobación de «Variable de proyecto». Dar a OV-02 un efectivo distinto de su redondeo y un punto de observación con precisión suficiente. Indicar en OV-07 la primera edición y su escritura antes de la segunda edición de fuente.

**AR-I74-17 — OV-05 no provoca la concurrencia prevista.** `RackVariablesCommands.RackVariables` abre la página Variables de la misma ventana. Con los dos consumidores modificados, `VariablesConflictsOf` los devuelve como conflictos y `VariablesPageViewModel.CanUpdate` deshabilita «Actualizar». El registro sigue en el valor anterior, por lo que el paso siguiente no puede demostrar que «Actualizar todo» rechaza una observación obsoleta.

**Cierre verificable.** Disponer y versionar una secuencia que conserve el bloqueo de la página como control y cambie el registro por una vía externa existente, por ejemplo `RACKMENU` → «Variables de proyecto (ventana clásica)». La secuencia debe mantener abiertos y modificados ambos borradores, comprobar el cambio de registro, observar cero escrituras de borrador en «Actualizar todo» y comprobar que «Actualizar» funciona después de reabrir. Si se modifica el canal exigido por V5 §15, registrar la disposición mediante A-n, conservando OV-05 y su asignación al Lote 01.

## OPTIONAL IMPROVEMENTS

Ninguno.

Resultado: NON-CONFORMING, ligado a f8ef8d458f9aa3de418b04876a3da5efe6e4622f
