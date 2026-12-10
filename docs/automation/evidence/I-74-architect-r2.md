# I-74 — Revisión adversarial del Architect, ronda 2 (literal)

Transporte: `codex exec resume` del mismo hilo `01a2588f-0525-72a0-8014-876c5b715237` con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar), lanzado por la sesión del Implementador (decisiones §5). Inicio
2026-12-09T02:36:52Z, fin 2026-12-09T02:39:33Z, salida 0, worktree limpio antes y después. Prompt: identidad (`4ac459a1`, Proposal V2
blob `2b3125e7`), delta §16 y encargo de disposición por ID. Lo que sigue es el último mensaje de Codex, sin cambios.

---

# I-74 — ARCHITECT REVIEW — Ronda 2

**Review mode: SEPARATE SESSION**  
**Revisor = autor: NO**  
**Revisor = Codex**, GPT‑6, variante exacta sin confirmar. CLI observada en R1 `codex-cli 0.167.0-alpha.3.2`.

Verifiqué `4ac459a1fe07bbed672dfc075f61a15147887f72`, `docs/initiatives/I-74-proposal-v2.md`, blob `2b3125e7a56a15ecd062e9930236c481f4233492`. El árbol está limpio y conserva la base de producto `fb862336d2df84517ab4570c533ee3061a7b523e`. Desde V1 solo cambiaron documentos de I-74. Revisé la V2 completa, su delta §16 y la R1 versionada en `docs/automation/evidence/I-74-architect-r1.md`.

## AGREED POINTS

- **CR-I74-01 cerrado.** §6.2 y P-33 hacen que la fuente canónica y el literal comprometido cuenten en «Modificado». Cubren cambios con igual efectivo, reversión, ambas escrituras, descarte y cierre. La semántica del texto pendiente queda en AR-I74-08.
- **CR-I74-02 cerrado.** R0–R2 cubren el efectivo original aun si el final es literal, el authored que se congela al vincular y la reevaluación con nuevas dependencias. P-22, P-28 y P-29 distinguen esos casos.
- **CR-I74-04 cerrado.** §5.1 y P-41 llevan la incompatibilidad estructural a `Deny` y comprueban el bloqueo por `HandlerBlockedReason`, con controles para formado 3.x, estructural válido y catálogo ausente.
- **M-06 = sí.** La admisión opcional de `LinkedPropertyEditSession` agrega un punto de extensión reutilizable. FOUNDATION EVOLUTION sigue siendo el arquetipo. El descriptor permanece mecánico y M-07 sigue desactivado. El Freeze puede registrar esta extensión y las superaciones autorizadas sin un ADR nuevo.
- **E-1 es aceptable como punto explícito de decisión del paquete previo al Freeze.** El clásico muestra `0` para un efectivo como `0.0004 in` y rechaza antes de reconciliar. La excepción preserva el DWG y deja disponible la ventana RackCad. El Coordinador debe disponerla expresamente antes del acuerdo sobre la versión que se congelará. P-38 es una caracterización.

## DISAGREEMENTS

- §6.3 equipara coincidir entre hermanas con confirmar lo escrito por la petición. También extiende M-28 a «Insertar vista» sin distinguir el redibujo de las hermanas de la colocación de las vistas nuevas.
- §8 da por cubierta la guarda de escritura mediante `revalued`. Esa comparación acredita vigencia del efectivo. La aptitud del medio frente exige otra comprobación.
- §7 acota la compatibilidad redondeada por ausencia de declaración. Esa condición aplicaría la política del clásico a futuras propiedades que el editor tampoco declare.

## MATERIAL RISKS

- Una respuesta puede dejar el borrador limpio con una base que mezcla el diseño enviado con los vínculos de otra lectura.
- La guarda puede acreditar un candidato y dibujarse otro si ambos coinciden en los escalares vinculables pero difieren en los datos del medio frente.
- Un literal pendiente puede quedar fuera de «Modificado» o saltarse la admisión por la ruta de staging.

## REQUIRED CHANGES

**CR-I74-03 — Abierto · Confirmación y renovación.**  
**Cláusula y autoridad.** §§4, 6.3 y 12, P-30/P-34. CD-I74-03, I-64 A-14 y ADR-0034.  
**Evidencia y cierre.** `RackSiblingDesigns.Compare` acredita igualdad entre vistas. `RackCadRackDoorCommands` deriva el recuento de «Insertar vista» de bloques antes y después, y `RackSiblingRedrawRun` distingue redibujo confirmado de redibujo innecesario. Exigir que la proyección se vincule al authored persistido por esa petición y que Descartar use diseño efectivo, nombre y estados de esa misma confirmación. `AnswerForSelectiveOpen` ya proyecta diseño y nombre. Distinguir la colocación parcial del redibujo transaccional de hermanas. P-34 debe demostrar que una relectura coherente del documento anterior, una respuesta sin proyección fiable, un rollback o una respuesta tardía conservan la base anterior. Incluir primera inserción con nombre automático y Descartar tras una segunda edición.

**CR-I74-05 — Abierto · Guarda en las fronteras de escritura.**  
**Cláusula y autoridad.** §§8–9, I-05 y P-23/P-31. CD-I74-05, ADR-0043 y AGENTS.  
**Evidencia y cierre.** El ejecutor prepara vistas desde `RackMutation.EffectiveOutput`. Igualar las propiedades del catálogo permite que ese diseño y el candidato acreditado difieran en tramos u overrides. Además, `PlanSelectiveApply.revalued` acepta un final que coincida con el registro aunque la geometría candidata ya no quepa. Congelar que guarda y redibujo consumen el mismo candidato acreditado, o que se verifica la igualdad de todos los datos que determinan el ajuste. Aplicar la guarda también antes de escribir el borrador cuando se active I-05, incluida «Insertar vista». En commit, especificar el registro candidato cuando `RegistryMutation=None` y acotar la excepción de anterior irresoluble a los remedios vigentes expresamente admitidos. Probar discrepancia con iguales escalares, cambio de aptitud con `revalued` satisfecho y cero escrituras de variables y vistas al rechazar.

**AR-I74-06 — Abierto · Compatibilidad de precisión.**  
**Cláusula y autoridad.** §§7.2–7.4, I-09/I-15. CD-I74-01, I-64 S-02 y Q-A4 de R1.  
**Evidencia y cierre.** §7.3 corrige el uso de `SystemToInsert` redondeado en las dos mitades compartidas. Falta limitar `R(e)` al contrato de esta casilla del peralte y registrar la disposición previa al Freeze de E-1. P-37 debe observar el efectivo completo en Actualizar e Insertar junto con una edición legítima de otro campo.

**AR-I74-07 — Abierto · Aplicabilidad antes de retirar la fuente.**  
**Cláusula y autoridad.** §§3, 4 y 5.1, I-02/I-06. CD-I74-04, I-48 y ADR-0054.  
**Evidencia y cierre.** El aislamiento del carrier y la conservación de `ExtensionData` quedan aceptados. `LinkedPropertyReconciler` aplica los finales antes de llamar al resolvedor. Un final literal puede quitar la entrada de un authored estructural y el resolvedor ya no la vería. `CreateSelectiveDraft` también convierte el authored de biblioteca directamente con `ToDomain()`. Aplicar la regla común al documento entrante antes de esas proyecciones. Probar rechazo de reconciliación con final literal y rechazo de plantilla estructural incompatible. Mantener como controles el formado de biblioteca con aviso y el formado que se desvincula y luego cambia de construcción.

**AR-I74-08 — Abierto · Pendientes y admisión.**  
**Cláusula y autoridad.** §§4, 6.2, 9 y 12, P-11/P-42/P-43. I-48 regla 20.13 e I-49 C4.  
**Evidencia y cierre.** `TryStage()` devuelve `Ready` para literal sobre literal, y `ApplyStaged()` llama directamente a `CommitState`. La definición de pendiente de §6.2, limitada a `Blocked`, omite justamente ese caso. Fijar si ese texto requiere confirmación explícita o se compromete con el protocolo de dos fases. En ambos casos, toda confirmación aplicable debe pasar por la admisión y todo texto vivo debe protegerse al cerrar o descartar. Probar literal pendiente válido y literal rechazado, desde Enter, pérdida de foco y una frontera de escritura, más la restauración al pulsar Escape. Conservar el comportamiento de sesiones sin delegado.

**AR-I74-09 — Abierto · Orden de evidencia y matriz OV.**  
**Cláusula y autoridad.** §15. Lifecycle §§7–9, AGENTS, Workflow §11.5 y guía manual §7.2.  
**Evidencia y cierre.** El orden publicado sitúa Full en los pasos de G1 y el commit limpio en el cierre posterior. Fijar explícitamente el commit y árbol limpio antes del Full exigido para ese SHA, con selección focal mayor que cero, CI exacto leído y revisión del Coordinador. Completar la matriz con aplicabilidad, sistemas, asignación al Lote 01 e hito intermedio sí/no, mediante valores comunes cuando proceda. La distinción C/C*/K, READY-06 previo al Candidato y el undo separado de OV-03 quedan aceptados.

**AR-I74-10 — Nuevo · Precisión del artefacto de biblioteca.**  
**Cláusula y autoridad.** §7.5 frente a I-09/I-10. I-47 G15, CD-I74-01 e I-64 S-02.  
**Evidencia y cierre.** `RackSelectiveWindow.SaveToLibrary_Click` reconstruye el diseño desde la caja y llama a `SelectiveLibraryExport.FromEffective`. La ruta clásica puede exportar `R(e)`, como reconoce §7.5, mientras I-10 promete el efectivo. Precisar en el invariante el resultado de cada canal y acreditar con `e ≠ R(e)` qué literal exporta cada uno. La excepción clásica se puede caracterizar dentro del alcance vigente.

## OPTIONAL IMPROVEMENTS

Ninguna.

## Q-A1..Q-A5

- **Q-A1.** Regla pura del Selectivo, invocada antes de que una ruta pueda quitar u ocultar la entrada.
- **Q-A2.** Admisible en `RegistryCommit.Prepare`, con coherencia entre lo acreditado, lo comprobado por la guarda y lo dibujado.
- **Q-A3.** EXP-01(a) sigue siendo clase B. E-1 afecta a la representación clásica.
- **Q-A4.** `e` y `R(e)` son compatibles para la casilla del peralte del clásico.
- **Q-A5.** `WithDesign` por descriptor y carrier independiente, con comprobación de incompatibilidad en el reconciliador.

## CONSENSUS STATUS

**CHANGES REQUIRED** para el commit `4ac459a1fe07bbed672dfc075f61a15147887f72`, ruta `docs/initiatives/I-74-proposal-v2.md`, blob `2b3125e7a56a15ecd062e9930236c481f4233492`. Quedan seis hallazgos previos abiertos y uno nuevo. La decisión E-1 debe constar en el paquete anterior al Freeze.
