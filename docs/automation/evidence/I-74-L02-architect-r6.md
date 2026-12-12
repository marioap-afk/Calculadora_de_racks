# I-74-L02 — Revisión del Architect, ronda 6 (confirmación 3, literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar). Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l02-arch`
en `0a8045b2`. La sesión no lo leyó ni lo escribió durante la revisión.
- Inicio 2026-12-10T03:17:13Z, fin 2026-12-10T03:20:23Z, salida 0.
- Worktree limpio antes y después.
- 6 órdenes de lectura, todas con salida 0.
- Prompt: confirmar AR-L02-17..19 en la V3 (blob `ae6dd075`) e identificar la versión acordada y la línea de Freeze.

Lo que sigue es el último mensaje de Codex, sin cambios.

---

# I-74-L02 — ARCHITECT REVIEW — Proposal V3 (confirmación 3)

Veredicto: **CHANGES REQUIRED**

| ID | Estado |
|---|---|
| AR-L02-17 | **CLOSED.** OV-08 usa vínculos positivos que la base puede guardar y conserva la prueba de propagación sobre datos legacy. P-L02-02 y P-L02-16(a) cubren el cero histórico con la base como control. OV-02 valida en AutoCAD el efectivo cero con datos nuevos. No hace falta una muestra DWG con el vínculo roto a cero. |
| AR-L02-18 | **CLOSED.** §4.1 y P-L02-21 conservan los textos y el pin K. La divergencia queda acotada a lo que no producen las ediciones admitidas y se reconoce que un literal inválido cargado sí alcanza `CheckHolgura`. |
| AR-L02-19 | **OPEN solo en el último gesto.** OV-04 ya repone el pendiente antes de «Descartar» y antes del cierre. La instrucción «cerrar la ventana» indica un gesto distinto de «Cerrar el editor». Véase AR-L02-20. |
| CD-L02-23 | **OPEN solo por OV-04.** La matriz cumple la forma de la guía y OV-08 queda resuelto. |
| CD-L02-25 | **CLOSED.** El título sigue viniendo de la tabla única y el texto vigente de §4.1 distingue la defensa de carga de la rama de divergencia. |

| ID | Severidad | Hallazgo | Evidencia (archivo:línea) | Cambio pedido |
|---|---|---|---|---|
| AR-L02-20 | MINOR | Cerrar la paleta solo la oculta. La pregunta de descarte aparece al pulsar «Cerrar el editor», que llama a `RequestClose` con el borrador modificado. El resultado esperado de OV-04 no se obtiene con el gesto escrito. | `I-74-L02-proposal-v3.md:444`, `WorkspacePaletteHost.cs:170–182`, `SelectiveEditorView.xaml:214–216`, `SelectiveEditorView.xaml.cs:263–266`, `SelectiveEditorViewModel.cs:1671–1685` | Sustituir «cerrar la ventana» por «pulsar “Cerrar el editor”». Es el único ajuste pendiente. El resto del diff es documental y conserva el alcance de producto. |

**Versión acordada:** pendiente. Versión revisada: commit `0a8045b276b896410db0c28f71216f52a06e3bfd`, ruta `docs/initiatives/I-74-L02-proposal-v3.md`, blob `ae6dd075cedc2910ec2ab0993783d7f837e91a70`.

**Línea de Freeze:** pendiente de acuerdo sobre el blob corregido.