# I-74-L02 — Revisión adversarial del Architect, ronda 3 (literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar). Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l02-arch`
en `42d7b00f`. La sesión no lo leyó ni lo escribió durante la revisión.
- Inicio 2026-12-10T02:45:25Z, fin 2026-12-10T02:49:56Z, salida 0.
- Worktree limpio antes y después.
- 8 órdenes de lectura: 7 con salida 0 y 1 fallida.
- Prompt: encargo del Coordinador para la Proposal V3 (blob `deb11f66`).

Lo que sigue es el último mensaje de Codex, sin cambios.

---

# I-74-L02 — ARCHITECT REVIEW — Proposal V3

Veredicto: **AGREED WITH CHANGES**

| ID | Estado |
|---|---|
| AR-L02-01 | **CLOSED.** El dominio por descriptor llega a inspección, autoría, lectura del efectivo y selección en la sesión. Las referencias históricas a cero y `=0` son válidas para holguras en el ámbito declarado. Se conserva `Length > 0` al escribir una definición. |
| AR-L02-02 | **CLOSED.** El punto decimal invariante se declara como cambio del ítem. El campo de respaldo conserva la entrada localizada y P-L02-07 distingue el RED del control histórico. |
| AR-L02-03 | **CLOSED.** R3 compara el dibujo releído con el candidato y conserva la pertinencia tras desvincular. A₀ usa las fuentes reparables fallidas y el recordatorio identifica las que se retirarían. Se conserva la exclusión de defectos previos. |
| AR-L02-04 | **CLOSED.** `PendingFieldError` cubre biblioteca, «Reemplazar», restauración y seguridad, incluido el peralte. P-L02-10 exige que el gesto real alcance la frontera con texto todavía pendiente. «Duplicar» copia el efectivo comprometido y lo materializa como literal. |
| AR-L02-05 | **CLOSED.** Un registro inutilizable sigue impidiendo abrir el rack. La confirmación renueva las opciones por ítem. El clásico acreditado comparte `NonNegative` entre ambas holguras. La guarda de divergencia existente queda como K y la nueva atomicidad exige RED. |
| AR-L02-06 | **CLOSED.** §7 distingue las mitades activas de `RACKEDITAR` de todo plan que llegue a `RegistryCommit`, incluido `None`. |
| AR-L02-07 | **CLOSED.** §13 conserva los recorridos por ambas holguras y exige el rechazo R3 en ambas fases de «Actualizar todo». Enumera las dos inversiones de tolerancia y los dos pines del recordatorio que cambian. Conserva el pin cuando solo se retira el peralte. |
| AR-L02-08 | **CLOSED.** Verifiqué el Freeze `d598b519`, blob `0a571bb92ef4d1d404c2bdca239a7b4e7676d15d`. §11 identifica las cláusulas afectadas y las excepciones a la conducta del Lote 01. |
| AR-L02-09 | **CLOSED.** La conducta queda definida para toda sesión sin acreditación. Se conserva el literal `0`, el rechazo de `=0` y el staging clásico. El censo de entradas necesita la precisión documental AR-L02-14. |
| AR-L02-10 | **CLOSED.** §6 y P-L02-13 distinguen literal en los tres estados de literal tras desvincular. Los cuatro llamadores están correctamente identificados. «Nuevo» usa `PlanNewRack`. |
| AR-L02-11 | **CLOSED.** Con catálogo ausente y un rack solo de tolerancia en ámbito, `Prepare` devuelve `Blocked` y cero escrituras, aunque el efectivo no cambie. El ejecutor devuelve `Aborted`. |
| AR-L02-12 | **CLOSED.** P-L02-15b cambia ambos pines de A₀. P-L02-14 exige un `None` que rompe el encaje y un control que cabe. P-L02-10 evita que la pérdida de foco confirme el valor antes del gesto. |
| AR-L02-13 | **CLOSED.** §11 explicita las fronteras del pendiente, R3, ámbito, disparo, recordatorio y el caso de vincular sobre una holgura rota. La excepción de I-07 queda limitada al dominio de sesiones acreditadas y preserva los gestos y el staging. |

| ID | Severidad | Hallazgo | Evidencia (archivo:línea) | Cambio pedido |
|---|---|---|---|---|
| AR-L02-14 | MINOR | `RACKSELECTIVO` no es la única entrada de producción sin acreditación. El menú clásico y la apertura clásica desde biblioteca construyen el mismo editor sin proyección de variables. | `I-74-L02-proposal-v3.md:49,133–134`, `EditorModules.cs:35–50`, `RackMainMenuWindow.xaml.cs:155,220` | Corregir el censo y dejar explícito que la caracterización P-L02-16(c) protege el comportamiento compartido por esas entradas. |
| AR-L02-15 | MINOR | §8 pide etiquetas con artículo, pero P-L02-15b fija el posesivo «de su holgura vertical». La fuente que debe nombrarse está clara. La redacción esperada debe coincidir en ambos sitios. | `I-74-L02-proposal-v3.md:232–236,347` | Usar en §8 el posesivo fijado por P-L02-15b y precisar la forma plural cuando se retiren varias fuentes. |
| AR-L02-16 | MINOR | El arnés actual de «Actualizar todo» puede inyectar un rechazo genérico sin ejecutar R3. Ese resultado ya acredita el rollback, pero no detecta la retirada de la guarda nueva. | `I-74-L02-proposal-v3.md:344`, `UpdateAllRunTests.cs:108–133,699–713`, `RackCadUpdateAllCommands.cs:211,311–312` | En el mapa de P-L02-13, exigir que el rechazo de cada fase provenga de `PlanSelectiveApply` y que retirar R3 haga fallar el oráculo. Mantener las guardas de fuente para el cableado del Plugin. |

**X-L02-1:** Aceptada en su forma acotada a «Actualizar» e «Insertar» de `RACKEDITAR`. Todo plan en ámbito de `RegistryCommit`, incluido `None`, conserva la guarda.