# I-74-L02 — Revisión del Architect, G1 R3 sobre `4561e19d` (literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar). Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l02-arch`
en `4561e19d`. La sesión no lo leyó ni lo escribió durante la revisión.
- Inicio 2026-12-10T08:54:19Z, fin 2026-12-10T08:56:40Z, salida 0.
- Worktree limpio antes y después.
- Órdenes de lectura: 5 con salida 0 y 1 con salida -1 (un arranque de proceso rechazado por el sandbox, que Codex reintentó por otra vía).
- Prompt: revisión acotada a `b9209630..4561e19d` (AR-L02-25, D-24, D-25, regresiones, allowlist y Freeze delta).

Lo que sigue es el último mensaje de Codex, sin cambios.

# I-74-L02 — ARCHITECT REVIEW — G1 R3 (4561e19d)

Veredicto: **CHANGES REQUIRED**

AR-L02-25: **NO RESUELTO.** La selección directa ya usa el resultado del gesto y conserva los textos. El primer clic fuera de dominio todavía hace una búsqueda lineal por cada opción rechazada: `DomainReasons` llama a `TrySelect` para cada una y `TryFindOption` vuelve a recorrer la lista desde el principio. Con las 2.000 opciones de la prueba, eso supone al menos 2.001.000 comparaciones en el hilo de la ventana. Para cerrar el hallazgo, el control debe poder identificar el rechazo del gesto original o construir su índice en una sola pasada, conservando las pruebas de selección directa y por clic tras un Enter fallido. `SelectiveLinkedFieldItem.cs:357–368`, `LinkedPropertyEditSession.cs:423–447,599–608`.

| ID | Severidad | Hallazgo | Evidencia (archivo:línea) | Cambio pedido |
|---|---|---|---|---|

Decisiones §18:

- **D-24 — RECHAZADA.** La selección directa, el filtro por prefijo y la invalidación al renovar las opciones son correctos. El índice perezoso conserva coste cuadrático al construirse y repite ese coste después de cada renovación.
- **D-25 — ACEPTADA.** Es un RED válido para las asignaciones: calienta los gestos, calibra el presupuesto en el mismo hilo y registra un margen amplio entre RED y GREEN. El presupuesto del primer clic se calibra con las mismas búsquedas repetidas, por lo que la complejidad de la construcción queda fuera del oráculo.

Comprobado sin hallazgo:

- HEAD `4561e19d74d71519381873d18e849813cea97813`, blob congelado `277e0727236c30b41cf5886c05a0669c784b360e`, allowlist y Freeze delta.
- Se conservan las pruebas de los mensajes del peralte y de ambas holguras. La fila K comprueba el rechazo de la guarda del peralte tras un Enter fallido por ambas rutas. Los dos parches de sabotaje pasan `git apply --check`.
- La evidencia Full y CI de §8 corresponde a `b9209630`. Las suites completas y la CI exacta de `4561e19d` quedan pendientes de registro.