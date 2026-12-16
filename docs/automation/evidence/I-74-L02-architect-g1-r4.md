# I-74-L02 — Revisión del Architect, G1 R4 sobre `6d8863dc` (literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar). Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l02-arch`
en `6d8863dc`. La sesión no lo leyó ni lo escribió durante la revisión.
- Inicio 2026-12-10T09:45:40Z, fin 2026-12-10T09:47:40Z, salida 0.
- Worktree limpio antes y después.
- Órdenes de lectura: 4, todas con salida 0.
- Prompt: revisión acotada a `4561e19d..6d8863dc` (AR-L02-25, guarda de fuente, prueba de coste endurecida, D-26, regresiones, allowlist y
  Freeze delta).

Lo que sigue es el último mensaje de Codex, sin cambios.

# I-74-L02 — ARCHITECT REVIEW — G1 R4 (6d8863dc)

Veredicto: **CHANGES REQUIRED**

AR-L02-25: **RESUELTO.** El control clasifica el rechazo del gesto original mediante un prefijo fijo y distingue el rechazo de la admisión por identidad. La clasificación es O(1) respecto al número de opciones, desde el primer clic. Se conservan los textos y las pruebas de selección directa y por clic tras un Enter fallido.

| ID | Severidad | Hallazgo | Evidencia (archivo:línea) | Cambio pedido |
|---|---|---|---|---|
| AR-L02-26 | MINOR | La guarda detecta los escapes al seleccionar archivos, pero dentro de `LinkedPropertyEditSession.cs` solo cuenta el literal sin escapar. Verifiqué en memoria que escribir `La variable \u00AB` en el rechazo por identidad ausente deja intactas las comprobaciones de la guarda y produce el mismo prefijo que el rechazo por dominio. | `SelectiveHolguraLinkTests.cs:477–485`, `LinkedPropertyEditSession.cs:431` | Contar y localizar el literal y sus variantes escapadas con la misma regla. Acreditar que el sabotaje del segundo prefijo también falla con `\u00AB`. |

Decisiones §19:

- **D-26 — RECHAZADA por la guarda.** La implementación y el RED de coste son correctos. Con el presupuesto calibrado de 140.104 bytes, ambos primeros clics superan 1,2 MB en `4561e19d` y el primero baja a 384 bytes tras la corrección. Queda AR-L02-26.

Comprobado sin hallazgo:

- HEAD `6d8863dc341100187172bf4e43374502e12e86d4` y blob congelado `277e0727236c30b41cf5886c05a0669c784b360e`. El diff respeta la allowlist de §14 y el Freeze delta de §11.
- Los dos sabotajes versionados pasan `git apply --check`. Full y CI exacta del nuevo cierre quedan pendientes de registro.