# I-74-L02 — Revisión del Architect, ronda 5 (confirmación 2, literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar). Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l02-arch`
en `40984b50`. La sesión no lo leyó ni lo escribió durante la revisión.
- Inicio 2026-12-10T03:11:14Z, fin 2026-12-10T03:14:46Z, salida 0.
- Worktree limpio antes y después.
- 6 órdenes de lectura: 5 con salida 0 y 1 fallida.
- Prompt: confirmar la incorporación de CD-L02-22..26 en la V3 (blob `34e4900e`) e identificar la versión acordada y la línea de Freeze.

Lo que sigue es el último mensaje de Codex, sin cambios.

---

# I-74-L02 — ARCHITECT REVIEW — Proposal V3 (confirmación 2)

Veredicto: **CHANGES REQUIRED**

| ID | Estado |
|---|---|
| CD-L02-22 | **CLOSED.** §11 sustituye «Coherencia» de V5 §8. La presencia de la tolerancia activa la relectura, la exigencia de catálogo y la guarda. Una entrada solo vertical sigue fuera de ese ámbito. |
| CD-L02-23 | **OPEN.** La matriz incorpora los campos de la guía y asigna OV-01..08 al Lote 02. OV-08 requiere una muestra legacy reproducible y OV-04 necesita separar los gestos de descarte y cierre. |
| CD-L02-24 | **CLOSED.** `PropertyLabel` alimenta tanto consumidores como vínculos rotos. §4.5, P-L02-19 y OV-06 cubren «Holgura horizontal» y «Peralte del poste». L-06 declara la excepción del peralte y L-07 recoge la confirmación y la pista del campo de respaldo. |
| CD-L02-25 | **OPEN en (b).** `LinkableFields` ya toma el título de la tabla única. Conservar `CheckHolgura`, sus textos y el pin K es válido. La afirmación de que su rechazo es inalcanzable desde la ventana es demasiado amplia. |
| CD-L02-26 | **CLOSED.** §1 recoge los tres no-objetivos del contrato. La línea 3 cambia únicamente el texto de estado y el diff conserva el alcance de producto. |

| ID | Severidad | Hallazgo | Evidencia (archivo:línea) | Cambio pedido |
|---|---|---|---|---|
| AR-L02-17 | MAJOR | OV-08 pide un DWG legacy con una fórmula de holgura que ya da cero. El DLL de base rechaza confirmar esa fórmula. También rechaza propagar un cambio que deje fuera de dominio un vínculo antes sano. Si la muestra contiene el vínculo roto, `RACKEDITAR` de la base rechaza abrir el rack entero. | `I-74-L02-proposal-v3.md:444`, `LinkedPropertyExpressionAuthoring.cs:147–157`, `ProjectVariableMutationPreflight.cs:424–426`, `BindingInspection.cs:441–449`, `SelectiveEditorOpen.cs:194–199`, `RackSelectivoCommands.cs:76–82` | Identificar una muestra legacy reproducible que ya contenga el vínculo roto y documentar su procedencia. Fijar como control el rechazo de apertura en la base y, en el candidato, la apertura con efectivo cero, la escritura que lo dibuja y el rechazo de la propagación que rompe el medio frente. |
| AR-L02-18 | MINOR | La admisión protege las ediciones del ítem, pero la carga no pasa por él. Una plantilla legible con tolerancia literal negativa llega a `LoadFrom` y `Recompose` devuelve «Tolerancia horizontal inválida.». El mismo rechazo sigue siendo alcanzable al cargar un rack con ese literal. | `I-74-L02-proposal-v3.md:115–121,377`, `RackDesignValidation.cs:24–25`, `SelectivePalletDesignDocument.cs:456–457`, `RackCadWindowViewModel.Drafts.cs:220–231`, `RackCadWindowViewModel.cs:506–511`, `SelectiveDraftEditor.cs:894–917,961–965,1225–1238` | Describir `CheckHolgura` como defensa de carga y recomposición. Acotar la inalcanzabilidad de la divergencia a las ediciones admitidas sobre un borrador válido. Conservar los textos y el pin K. |
| AR-L02-19 | MINOR | OV-04 encadena Escape, Descartar y cierre con un solo cambio pendiente. Tras Escape, un borrador inicialmente limpio vuelve a «Limpio», Descartar se deshabilita y el cierre no pregunta. | `I-74-L02-proposal-v3.md:440`, `SelectiveEditorViewModel.cs:845,1671–1685,1883–1887`, `SelectiveEditorView.xaml.cs:119–127` | Volver a dejar texto pendiente antes de probar Descartar y repetirlo antes de probar el cierre. |

**Versión acordada:** pendiente. Versión revisada: commit `40984b50de1d2b45eafb14dd5efe73d70b17abde`, ruta `docs/initiatives/I-74-L02-proposal-v3.md`, blob `34e4900ed58e1a7157e8d7a5105d44598b10820c`.

**Línea de Freeze:** pendiente de acuerdo.