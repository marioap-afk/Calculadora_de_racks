# I-74-L02 — Revisión del Architect, G1 R2 sobre `b9209630` (literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar). Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l02-arch`
en `b9209630`. La sesión no lo leyó ni lo escribió durante la revisión.
- Inicio 2026-12-10T07:50:40Z, fin 2026-12-10T07:58:13Z, salida 0.
- Worktree limpio antes y después.
- Órdenes de lectura: 19 con salida 0 y 2 con salida -1. Hubo 2 arranques de proceso rechazados por el sandbox (acceso denegado), que Codex reintentó por otra vía.
- Prompt: re-revisión de la ronda de correcciones (`dedf286e..b9209630`): AR-L02-21..24 y CG1-01, decisiones §17 (D-20..D-23),
  regresiones, allowlist y Freeze delta, RED y sabotajes.

Lo que sigue es el último mensaje de Codex, sin cambios.

# I-74-L02 — ARCHITECT REVIEW — G1 R2 (b9209630)

Veredicto: **CHANGES REQUIRED**

Hallazgos previos:

- **AR-L02-21 — RESUELTO.** La selección de una variable fuera de dominio recupera el texto histórico del peralte y muestra el motivo de la selección actual en ambas holguras, incluso tras un Enter fallido. Las pruebas ejercen el ítem y el clic en la ventana.
- **AR-L02-22 — RESUELTO.** La lista acreditada conserva su dominio aunque esté vacía. El RED distingue la apertura solo por opciones de la apertura por contexto y conserva los controles del peralte y de la sesión sin acreditación.
- **AR-L02-23 — RESUELTO.** (a) Las pruebas pasan la admisión y provocan un fallo al recomponer o un rechazo posterior de la guarda. S-REST y S-LINE hacen fallar las comprobaciones de restauración. (b) Los sabotajes alcanzan las aserciones con el ítem presente para Escape, Actualizar todo, biblioteca, Reemplazar, Restaurar layout y Editar seguridad. El intento inicial de Guardar en biblioteca tiene prueba propia.
- **AR-L02-24 — RESUELTO.** La guía distingue los tres gestos, FOUNDATIONS acota la preservación a las sesiones sin acreditación y EXP-08 identifica el disparo exclusivo por peralte como antecedente.
- **CG1-01 — RESUELTO.** Con el peralte fijo y en ámbito, cambiar solo el efectivo horizontal respecto de A₀ bloquea sin escrituras. Esa fila cae con S-PROP y el control con el efectivo igual al literal congelado pasa.

| ID | Severidad | Hallazgo | Evidencia (archivo:línea) | Cambio pedido |
|---|---|---|---|---|
| AR-L02-25 | MAJOR | D-21 recorre las opciones en cada rechazo, incluso si procede de Enter o de la admisión. Por cada opción fuera de dominio crea una sesión que reconstruye las tablas de toda la acreditación y vuelve a buscar la opción. Con muchas variables históricas fuera de dominio, un solo rechazo en el hilo de la ventana pasa a tener coste cuadrático. | `SelectiveLinkedFieldItem.cs:313–332`, `LinkedPropertyEditSession.cs:145–153,599–608`, `LinkedPropertyExpressionAuthoring.cs:94–113` | Identificar el rechazo por dominio a partir del gesto ya ejecutado, sin reconstruir una sesión por opción. Conservar los textos y las pruebas de selección directa y por clic después de un Enter fallido. |

Decisiones §17:

- **D-20 — ACEPTADA.** Cuando la admisión rechaza, mostrar su motivo literal cumple V5 §4, también si la confirmación es «Desvincular» en el peralte. Corregir la sustitución por un diagnóstico anterior no requiere A-n. El rechazo de un vínculo roto ocurre antes de la admisión y es una ruta distinta.
- **D-21 — RECHAZADA.** La acreditación está garantizada en esta ruta, pero el sondeo reconstruye el contexto para cada opción fuera de dominio. Aplica AR-L02-25.
- **D-22 — ACEPTADA.** La API pública del borrador permite reproducir un rechazo posterior a la admisión sin añadir costuras de prueba.
- **D-23 — ACEPTADA.** Los consumidores actuales conservan la lista original o pasan el contexto acreditado. El límite ante una copia de la lista vacía queda documentado.

Comprobado sin hallazgo:

- HEAD `b920963030ede5d3f519cad7393ebc29d8315809` y blob congelado `277e0727236c30b41cf5886c05a0669c784b360e`. El Freeze cambió solo la línea 3. El delta respeta la allowlist de producto, pruebas y documentación, incluido el clásico y el Plugin.
- El RED y los sabotajes registrados cubren los oráculos solicitados. Verifiqué la aplicabilidad de los parches, incluidas las seis variantes de S-LINE, sin aplicarlos. Core Full, UI Full y CI exacta quedan pendientes de registro para este SHA.