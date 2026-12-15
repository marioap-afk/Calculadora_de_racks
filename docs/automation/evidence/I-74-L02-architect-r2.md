# I-74-L02 — Revisión adversarial del Architect, ronda 2 (literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar). Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l02-arch`
en `ad19149d`. La sesión no lo leyó ni lo escribió durante la revisión.
- Inicio 2026-12-10T02:38:07Z, fin 2026-12-10T02:42:25Z, salida 0.
- Worktree limpio antes y después.
- 9 órdenes de lectura, todas con salida 0.
- Prompt: encargo del Coordinador para la Proposal V2 (blob `206840b2`).

Lo que sigue es el último mensaje de Codex, sin cambios.

---

# I-74-L02 — ARCHITECT REVIEW — Proposal V2

Veredicto: **CHANGES REQUIRED**

| ID | Estado |
|---|---|
| AR-L02-01 | **CLOSED.** §§4.3–4.4 llevan el dominio a inspección, autoría, lectura y selección en la sesión. Acotan el cero histórico y `=0`, conservan los operandos evaluables y mantienen `Length > 0` al escribir variables. El kernel, la recuperación y el resolvedor confluyen en `InspectBinding`. Queda el caso nuevo AR-L02-09. |
| AR-L02-02 | **CLOSED.** §4.1 declara el cambio de sintaxis del ítem, §4.2 conserva `UiSupport.TryNum` en el respaldo y P-L02-07 distingue el RED de la caracterización. |
| AR-L02-03 | **OPEN.** §6 excluye de R3 toda edición literal, aunque una tolerancia que estaba vinculada sigue siendo pertinente. §8 identifica correctamente las fuentes retiradas en A₀, pero L-06 y P-L02-15 exigen conservar un texto incompatible con esa regla. Véase AR-L02-11 para el resultado de catálogo ausente. |
| AR-L02-04 | **CLOSED.** Las cuatro fronteras ya consultan `PendingFieldError`, directamente o por `SaveRefusal`. «Reemplazar» vuelve a consultar el mismo predicado antes de escribir. «Duplicar» toma `SnapshotForWrite().Design`, conserva el efectivo comprometido y crea una copia literal. La apertura de plantilla conserva el literal y su aviso. |
| AR-L02-05 | **CLOSED.** Se mantiene el cierre ante un registro inutilizable, se renuevan las tres opciones por confirmación y el clásico puede compartir el contexto `NonNegative` de las dos holguras. P-L02-21 queda como K y P-L02-12 exige RED para la nueva atomicidad. |
| AR-L02-06 | **CLOSED.** §7 separa las mitades activas de `RACKEDITAR` de los planes que llegan a `RegistryCommit`, incluidos los `None`. |
| AR-L02-07 | **OPEN.** §13 incorpora los recorridos y pines de R1, pero deja un pin de A₀ incompatible sin enumerar y casos cuyos oráculos no quedan determinados. Véase AR-L02-12. |
| AR-L02-08 | **OPEN.** La identidad del Freeze `d598b519` y su blob se verificaron. §11 recoge las sustituciones principales, pero su cláusula «todo lo demás sigue vigente» no encaja con los cambios del peralte que la propia V2 introduce. Véase AR-L02-13. |

| ID | Severidad | Hallazgo | Evidencia (archivo:línea) | Cambio pedido |
|---|---|---|---|---|
| AR-L02-09 | MAJOR | El respaldo de la sesión sin opciones ni contexto sí tiene un llamador de producción. `RACKSELECTIVO` abre el clásico nuevo y su constructor crea las dos sesiones sin acreditación. `Positive` conserva el rechazo histórico de `=0` por autoría en esa ruta, mientras la V2 enuncia que `=0` se admite para una holgura. | `I-74-L02-proposal-v2.md:47,124–152`, `RackSelectivoCommands.cs:35–46`, `RackSelectiveWindow.xaml.cs:479–487,3054–3069`, `LinkedPropertyEditSession.cs:117–139,310–314,475–506` | Acotar el cambio de dominio a las sesiones acreditadas o disponer expresamente el resultado del clásico nuevo. Caracterizar por separado literal `0`, autoría `=0` y `TryStage`/`ApplyStaged` sin admisión. |
| AR-L02-10 | MAJOR | §6 confunde terminar en literal con haber sido literal durante todo el recorrido. Si se desvincula una tolerancia y luego se edita como literal, la apertura o el dibujo todavía conserva la fuente vinculada, por lo que R3 debe medir el cambio. La lista de llamadores también incluye «Nuevo», que usa `PlanNewRack`, y omite que «Actualizar todo» llama al plan en preflight y de nuevo al aplicar. | `I-74-L02-proposal-v2.md:186–198`, `RackCadRackDoor.cs:427–459`, `RackCadRackDoorCommands.cs:367,470,556`, `RackCadUpdateAllCommands.cs:211,311` | Limitar la exclusión a tolerancia literal en apertura, relectura y final. Añadir el caso de desvincular y editar después. Corregir el censo de los cuatro llamadores. |
| AR-L02-11 | MINOR | El orden de catálogo ausente está bien conservado, incluso para un rack con solo tolerancia y sin cambio efectivo. El resultado de `Prepare` es `Blocked`. `Aborted` corresponde al ejecutor. | `I-74-L02-proposal-v2.md:181,329`, `RegistryCommit.cs:16–23,304–309,367–378`, `ProjectVariableMutationExecutor.cs:285–291` | Fijar `Blocked` y cero escrituras en el oráculo Core. Reservar `Aborted` para el resultado del ejecutor. |
| AR-L02-12 | MAJOR | P-L02-15 exige conservar pines que §8 cambia. Hay dos pruebas que mueven solo el peralte, retiran una holgura vertical rota y esperan «de su peralte». Además, el caso `None → guardado` de P-L02-14 puede pasar aunque se retire la guarda. P-L02-10 debe conservar el texto vivo hasta el gesto, porque perder el foco confirma un literal válido sobre otro literal. | `I-74-L02-proposal-v2.md:224–226,325,329–330`, `RegistryCommitAccreditationTests.cs:347–348,368–374,522–529`, `ProjectVariablesBatchTests.cs:325–344`, `LinkedPropertyEditSession.cs:376–392` | Declarar y actualizar ambos pines a «de su holgura vertical» si se mantiene §8, y conservar el texto anterior cuando solo se retira el peralte. Para `None`, exigir un vínculo que rompa el encaje y `Blocked`, con un control sano que pase. Para P-L02-10, usar un cambio de fuente o un texto que siga pendiente al perder el foco, y comprobar el rechazo en la frontera efectiva. |
| AR-L02-13 | MAJOR | El delta de §11 omite excepciones materiales a L-06. Con solo un pendiente de peralte, ahora se bloquean biblioteca, restauración y seguridad. Con solo un cambio efectivo de peralte, puede cambiar el recordatorio de A₀. El delta tampoco identifica la sustitución de las cláusulas de V5 §8 que limitan el ámbito, el disparo y el caso de vincular sobre una holgura rota. | `I-74-L02-proposal-v2.md:84–89,217–226,277–304`, `I-74-proposal-v5.md:402–405,414–435,516` | Hacer explícitas en §11 las sustituciones de V5 §§4 y 8 y las excepciones a L-06. Alinear I-07 con todo el cambio de dominio declarado en autoría y sesión, dejando intactos los gestos y el staging clásico fuera de esa excepción. |

**X-L02-1:** Aceptada por el Architect en su forma acotada a «Actualizar» e «Insertar» de `RACKEDITAR`. Todo plan en ámbito de `RegistryCommit`, incluido `None`, conserva la guarda.