# I-74-L02 — Conformidad del Architect, READY-06, ronda 1, sobre `fb59d858` (documentos en `bfcfcce1`) (literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar).
- Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l02-arch`, en `bfcfcce1`. La sesión no lo leyó ni lo escribió durante la revisión.
- Inicio 2026-12-10T12:27:32Z, fin 2026-12-10T12:41:01Z, salida 0.
- Worktree limpio antes y después.
- Órdenes de lectura: 53. Ocho terminaron con salida distinta de 0: tres lecturas de PowerShell con -1, cuatro búsquedas sin coincidencias (1) y un `git grep` con 128.
- Prompt: conformidad completa de Lifecycle §9 sobre el Candidato propuesto `fb59d858`:
  - todos los arquetipos;
  - Freeze, delta de §11 y decisiones §§16-22;
  - allowlist, clásico y Lote 01;
  - mediciones de §15 y READY-01..05 de §16;
  - la guía OV de §17, con el rigor de AR-I74-16/17.

Lo que sigue es el último mensaje de Codex, sin cambios.

---

# I-74-L02 — ARCHITECT CONFORMITY — READY-06 (fb59d858, docs bfcfcce1)

Resultado: **NON-CONFORMING.** Las correcciones pendientes están en la guía OV. La revisión de producto sobre `fb59d8588d61fcc764f775e21a3234e2e5fcd5a6` no encontró desviaciones del Freeze.

| ID | Clasificación | Desviación | Evidencia (archivo:línea) | Corrección pedida |
|---|---|---|---|---|
| AR-L02-27 | NON-MATERIAL · **bloquea** | La guía manda escribir el valor y pulsar «Actualizar». El texto del inspector aún no forma parte del borrador y el botón puede seguir desactivado. Además, «Más…» alterna la visibilidad y la vista se reutiliza. Al volver a Variables, pulsarlo puede ocultar «Volver a leer del dibujo». | `I-74-L02-evidence.md:491,532,553–555,558,560`; `VariablesPageViewModel.cs:345,420–429,834–849`; `VariablesPageView.xaml.cs:55–60,93–105`; `RackCadWindowView.Variables.cs:19–40` | Indicar Enter o Tab para confirmar cada dato del inspector antes de «Actualizar». Abrir «Más…» solo si «Volver a leer del dibujo» está oculto y esperar a que termine la lectura antes de editar. Aplicarlo también a la preparación legacy. |
| AR-L02-28 | NON-MATERIAL · **bloquea** | OV-02 verifica el efectivo `0`, la escritura y la reapertura clásica, pero omite comprobar la geometría dibujada que exige la matriz. OV-03(c) comprueba el estado después de `U`, pero antes de deshacer solo observa el mensaje de éxito. Ese recorrido puede pasar aunque las vistas no se hayan redibujado con el cambio válido. | `I-74-L02-proposal-v3.md:442–443`; `I-74-L02-evidence.md:554–555`; `SelectiveGeometryResolver.cs:428–453` | En OV-02, comparar la separación N2–N3 de una frontal de `B` antes y después de aplicar la holgura `0`. En OV-03(c), comprobar `HOLG = 3.75` y los largueros de `95.25 in` en las vistas antes de `U`, con una comprobación de solo lectura. Después, verificar el retorno a `4` y `96 in`. |
| AR-L02-29 | NON-MATERIAL · **bloquea** | OV-08(a) espera «Limpio» y el cierre del editor tras comprobar que `=` abre la lista. Teclear `=` deja texto pendiente y activa «Modificado», por lo que el cierre entra en la confirmación de descarte. | `I-74-L02-evidence.md:560`; `LinkedPropertyEditor.cs:276–297`; `SelectiveEditorViewModel.AllPosts.cs:152–157`; `SelectiveEditorViewModel.cs:1925–1933`; `SelectiveEditorView.xaml:240–250` | Comprobar la lista de cada holgura, pulsar Escape en esa misma caja y verificar que vuelve «Limpio» antes de cerrar. |
| AR-L02-30 | EDITORIAL | OV-06(4) fija un orden distinto del que produce este recorrido. El borrador incorpora primero la holgura vertical, luego la horizontal y después el peralte. La pregunta conserva el orden de las entradas persistidas. | `I-74-L02-evidence.md:558`; `SelectiveDraftEditor.cs:160,900–906,1246–1263`; `LinkedPropertyReconciler.cs:190–206,320–329`; `ProjectVariableMutationPreflight.cs:843–856`; `VariablesPageViewModel.cs:528–534` | Comprobar que la pregunta nombra a `C` con las tres etiquetas en minúsculas, en cualquier orden, como ya admite el paso anterior para la lista. |
| AR-L02-31 | EDITORIAL | La afirmación de que ninguna pantalla muestra más de tres decimales también abarca las expresiones, cuyo formato preserva la precisión. La cita de «Actualizar» clásico apunta a la reconciliación de «Insertar». | `I-74-L02-evidence.md:525,652`; `LinkedPropertyEditSession.cs:552–559`; `ExpressionFormatter.cs:229–236`; `50bac487:RackSelectivoCommands.cs:168–169,311–312` | Acotar los tres decimales a la presentación del literal y del efectivo. Citar `:311–312` para «Actualizar» y `:168–169` para «Insertar». |

Guía OV: **Corregir** la preparación común y los recorridos de Variables de OV-01, OV-02, OV-03, OV-06 y OV-08. Completar los oráculos de dibujo de OV-02 y OV-03 y el cierre de OV-08(a). Las ocho asignaciones siguen presentes y las correcciones caben en el Freeze vigente.

Seguimientos (no bloquean): X-L02-1 conserva el residual ya aceptado para «Actualizar» e «Insertar» de RACKEDITAR. Los ajustes editoriales de AR-L02-30 y AR-L02-31 no bloquean por sí solos.

Comprobado sin desviación:

- El Freeze `7e138a66`, blob `277e0727236c30b41cf5886c05a0669c784b360e`, coincide en el candidato y en `bfcfcce1`. El hijo es documental. Los 21 archivos de producto respetan la allowlist y el delta de §11. No hay A-n.
- La traza de L-01..L-08 y de los invariantes heredados cubre P-L02-01..22 y P-L02-15b. El mapa y los RED y sabotajes respaldan dominio, atomicidad, R3, propagación A/A₀, confirmación y fronteras del pendiente. El clásico conserva sus archivos y aplica solo los cambios compartidos de §4.3 y la excepción X-L02-1. Se conserva L-06.
- READY-01..05 quedan acreditados para el candidato. `50bac487` es su ancestro. §15 registra Core Full 21.429 y UI Full 3.771, ambos con cero fallos, y los dos builds. Los cuatro jobs del run `48544412309` están en verde. El log confirma `push`, la rama exacta y el SHA. [Corrida de CI](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/48544412309)
- La regla de `SelectiveMedioFrente` confirma la receta de OV-03 y OV-08. Con dos tarimas, bajar la holgura de `4` a `3` quita `3 in` a un resto inicial de aproximadamente `1 in`. Bajar a `3.75` quita `0.75 in` y todavía cabe. En `50bac487`, RACKEDITAR recibe el contexto de autoría para ambas holguras y «Actualizar» reconcilia ambos estados finales, por lo que el DWG legacy se puede fabricar por la ruta indicada.
