# I-74-L02 — Revisión del Architect, conformidad de G1 sobre `dedf286e` (literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar). Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l02-arch`
en `dedf286e`. La sesión no lo leyó ni lo escribió durante la revisión.
- Fin 2026-12-10T06:22:40Z (hora de la salida), salida 0. El prompt se escribió a las 06:16:53Z.
- Worktree limpio antes y después.
- 15 órdenes de lectura: 13 con salida 0 y 2 con salida -1.
- Prompt: conformidad del gate G1 con la V3 congelada (§§2-8, L-01..L-08, allowlist, Freeze delta), decisiones §§14-15, pruebas y
  documentación.

Lo que sigue es el último mensaje de Codex, sin cambios.

# I-74-L02 — ARCHITECT REVIEW — G1 (dedf286e)

Veredicto: **CHANGES REQUIRED**

| ID | Severidad | Hallazgo | Evidencia (archivo:línea) | Cambio pedido |
|---|---|---|---|---|
| AR-L02-21 | MAJOR | Elegir para el peralte una variable histórica que vale cero cambia el texto fuera de las tres excepciones de L-06. Antes, la admisión mostraba «El peralte de poste debe ser un número mayor que cero.». Ahora `TrySelect` rechaza antes de la admisión y el ítem muestra el mensaje genérico. Además, si un Enter fallido dejó diagnósticos, `Words` puede mostrar ese diagnóstico anterior en lugar del motivo de la selección. | `LinkedPropertyEditSession.cs:340–351,434–447,593`, `SelectiveDraftEditor.AllPosts.cs:207–208`, `SelectiveLinkedFieldItem.cs:275–282,309–335`, `LinkedPropertyEditSessionTests.cs:764–778` | Mantener el rechazo por dominio y restaurar el texto histórico del peralte en la ventana. Mostrar el diagnóstico de la selección actual en las holguras. Fijar ambos casos con pruebas del gesto, incluido seleccionar después de un Enter rechazado. Conservar el cambio visible del peralte exigiría A-n. |
| AR-L02-22 | MAJOR | La autoría construida solo con opciones pierde el dominio cuando la acreditación es utilizable y su lista queda vacía. Para una holgura sin variables disponibles, `ForProperty` conoce `NonNegative`, pero `AccreditedDomainOf` devuelve `null` y esa ruta rechaza `=0`. La ruta por contexto sí lo admite. P-L02-03 prueba `=0` solo por contexto y prueba por opciones con una variable presente. | `LinkedPropertyOptions.cs:98–113,159–176`, `LinkedPropertyExpressionAuthoring.cs:68–71`, `LinkedPropertyExpressionAuthoringTests.cs:28–36,82–95` | Conservar el dominio en la proyección acreditada aunque no contenga opciones. Añadir RED por contexto y por opciones con registro vacío para ambas holguras, con controles de peralte y de sesión sin acreditación. |
| AR-L02-23 | MAJOR | Quedan obligaciones con un RED que no alcanza la conducta vigilada. En P-L02-12 todos los candidatos rechazados fallan en `AdmitLinked`, antes de que `SetLinkedSource` cambie el borrador. Quitar la restauración posterior a `Recompose` dejaría esos casos verdes. En WP-E, el RED por ausencia del ítem acredita que la holgura aún no es vinculable, pero no acredita por sí solo Escape al reteclear, el bloqueo de «Actualizar todo» ni los rechazos de biblioteca, restauración y seguridad con el ítem ya presente. | `SelectiveLinkedHolguraDraftTests.cs:369–405`, `SelectiveDraftEditor.AllPosts.cs:248–293`, `I-74-L02-g1-map.md` §5 R-1, `I-74-L02-evidence.md:85,88–95` | Acreditar un fallo posterior a la admisión que obligue a restaurar fuente, literal, efectivo, nombre, diseño y sistema. Para los casos UI cuyo RED terminó en la precondición, medir fallos focales con el ítem presente y la protección retirada. En biblioteca, cubrir también el intento inicial de abrir «Guardar en biblioteca» con texto vivo. |
| AR-L02-24 | MINOR | La guía atribuye a cualquier negativo el mensaje de admisión del literal. Las fórmulas y la selección de una referencia tienen mensajes distintos. `FOUNDATIONS` conserva además una afirmación general de que la sesión sin admisión queda intacta, cuando el Lote 02 aplica dominio a las sesiones acreditadas del clásico. | `variables-y-formulas.md:121–124`, `SelectiveDraftEditor.AllPosts.cs:234–237`, `SelectiveLinkedFieldItem.cs:299–305`, `LinkedPropertyEditSession.cs:593–597`, `FOUNDATIONS.md:231,242` | Distinguir los tres gestos en la guía y acotar la preservación al caso sin acreditación. En `ideas-futuras.md`, identificar el disparo exclusivo por peralte como antecedente de EXP-08. |

**Decisiones §§14-15:**

- **D-14 — ACEPTADA.** El rechazo de `Rack.…` identifica la holgura correspondiente y conserva literalmente el texto del peralte.
- **D-15 — ACEPTADA.** `SelectiveHolguraLinkWindowTests` prueba ambas holguras por el `RackCadWindowViewModel` real, con otro borrador elegible y cero peticiones antes de confirmar.
- **Dominio en las opciones acreditadas — RECHAZADA como implementación completa.** El dato viaja correctamente cuando hay opciones, pero se pierde en la proyección vacía. AR-L02-22.
- **Texto de `TrySelect` fuera de dominio — RECHAZADA.** El mensaje genérico puede servir para las holguras. Su uso en el peralte altera L-06 y el diagnóstico anterior puede ocultar el motivo de la selección. AR-L02-21.
- **Textos compuestos — ACEPTADA.** El rechazo del borrador enumera valores y causas, `StaleDraftText` concuerda en plural y `PropagationRefusal` distingue entradas que cambiaron de fuentes que retiraría la reparación. Los textos de esas tres rutas con solo peralte se conservan fuera de la excepción de A₀.
- **Fila `REPARAR_LA_TOLERANCIA_ROTA_…` y S-RET — ACEPTADA.** El peralte mantiene el rack en ámbito con S-PROP. S-RET sí hace fallar el sufijo exacto que la prueba protege.

**Comprobado sin hallazgo:**

- Identidad de `dedf286e8aa6d5ab0ff8f1bd756dbfc1b328d567` y del Freeze `7e138a66`, que cambió solo la línea acordada. Los 20 archivos de producto y 29 de pruebas encajan en la allowlist y su mapa de pines. Plugin y clásico quedan fuera del diff.
- Catálogo de tres propiedades, tabla única de etiquetas, límites de persistencia, sesión sin acreditación y `Length > 0` al escribir definiciones. La excepción de admisión del peralte estructural se conserva y la tolerancia estructural pasa por la guarda.
- R3 usa entradas pertinentes y el candidato que se dibujaría. La propagación acredita A o A₀, compara efectivos exactos e incluye planes `None`. S-R3 y S-PROP hacen caer los oráculos que llaman a las reglas reales y conservan los controles. X-L02-1 sigue acotada.
- Fallback literal, primera inserción, plantillas, duplicación de lo comprometido y renovación por confirmación conservan sus fronteras. La revisión se basó en código y evidencia versionada. Las suites completas y la CI exacta del cierre siguen pendientes de registro.