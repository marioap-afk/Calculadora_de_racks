# I-74 — Revisión adversarial del Architect, ronda 4 (literal)

Transporte: `codex exec resume` del mismo hilo `01a2588f-0525-72a0-8014-876c5b715237` con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar), lanzado por la sesión del Implementador (decisiones §5). Inicio
2026-12-09T03:08:07Z, fin 2026-12-09T03:09:55Z, salida 0, worktree limpio antes y después. Prompt: identidad (`84025735`, Proposal V4
blob `1e2872f5`), delta §16 y encargo de disposición por ID, con la pregunta sobre E-1 y X-1. Lo que sigue es el último mensaje de Codex, sin cambios.

---

# I-74 — ARCHITECT REVIEW — Ronda 4

**Review mode: SEPARATE SESSION**  
**Revisor = autor: NO**  
**Revisor = Codex**, GPT‑6. CLI observada en R1 `codex-cli 0.167.0-alpha.3.2`.

Verifiqué el commit `840257358701d6156dc65ce8b06241838c2d7f44`, la ruta `docs/initiatives/I-74-proposal-v4.md` y el blob `1e2872f55f992371534dddf2f3b50746b3361cd0`. El árbol está limpio. La base de producto sigue siendo `fb862336d2df84517ab4570c533ee3061a7b523e`. Desde V3 solo cambian documentos de I-74. Revisé la V4 completa, su §16 y la R3 versionada.

## AGREED POINTS

- **CR-I74-03 cerrado.** §6.3 y P-34l distinguen colocación de confirmación. `Written` sin `Confirmed` reconoce la inserción, conserva el nombre, la base y el destino de Descartar, mantiene «Modificado» con aviso y exige reabrir. La confirmación válida renueva esos datos y la observación.
- **AR-I74-10 resuelto técnicamente, pendiente de X-1.** §7.6 identifica la excepción M-08 a ADR-0043 D11 y la limita a `selective.postPeralte` en «Guardar en biblioteca» del clásico. P-44 comprueba el literal serializado por canal. El hallazgo se cierra cuando X-1 quede aceptada y registrada.
- **AR-I74-11 cerrado.** §8 conserva la recuperación sin retirar el vínculo. `A₀` usa los literales que gobernarían tras la reparación como referencia para la guarda. P-23(i2) distingue una recuperación válida, que conserva fuente y literal authored, de otra que deja sin caber un medio frente.
- **E-1 y X-1 corresponden al Coordinador con acuerdo del Architect.** Acepto ambas en los términos de §§7.4 y 7.6. E-1 preserva el rechazo previo a la escritura cuando la casilla muestra cero. X-1 es una excepción arquitectónica acotada al artefacto derivado. Ambas preservan la decisión expresa del Owner sobre los archivos del clásico y la conservación del vínculo en el DWG. Ninguna requiere una nueva decisión del Owner. El Coordinador puede registrarlas en decisiones, vinculadas a este blob.

## DISAGREEMENTS

P-47 clasifica todo el escenario como caracterización. El escenario reúne un resultado vigente del configurador, `PostPeraltes[i] == 0`, y un resultado nuevo de la escritura, dibujar el efectivo completo `e` después de personalizar.

## MATERIAL RISKS

Una prueba que observe solo `PostPeraltes[i] == 0` puede pasar aunque el poste se dibuje con `R(e)`. El slot heredado y el peralte que recibe el escritor son observaciones distintas.

## REQUIRED CHANGES

**AR-I74-12 — Nuevo, abierto · P-47 debe demostrar RED del dibujo exacto.**  
**Cláusula y autoridad.** §§7.3, 7.5 y 12, P-37/P-47. AGENTS, guarda de fuente y prueba de comportamiento, y Lifecycle §7.

**Evidencia y motivo.** `SelectiveHeaderBatchPlanner.cs:162–175` conserva la herencia cuando lo devuelto por el configurador coincide con el general de su sistema. En el clásico ambos parten de `R(e)`. El escritor de la base recibe ese sistema y el frontal consume su peralte por poste. Quitar la rederivación de §7.3 deja el slot en cero y vuelve a dibujar `R(e)`.

**Condición de cierre.** Mantener como K la caracterización de la semilla y la herencia. Clasificar como C* la comprobación de que, tras personalizar otro atributo, el escritor dibuja `e` y conserva el vínculo y el literal authored. Puede incorporarse a P-37. Con `e = 3.14159`, el RED debe observar `3.142` al retirar la rederivación y el GREEN debe observar `3.14159` en la salida dibujable.

## OPTIONAL IMPROVEMENTS

Ninguna.

## CONSENSUS STATUS

**CHANGES REQUIRED** sobre `docs/initiatives/I-74-proposal-v4.md`, blob `1e2872f55f992371534dddf2f3b50746b3361cd0`, en `840257358701d6156dc65ce8b06241838c2d7f44`.

**Con E-1 y X-1 aceptadas y registradas, el veredicto sobre este mismo blob seguiría siendo CHANGES REQUIRED.** Quedaría únicamente AR-I74-12. El acuerdo requiere que la versión revisada distinga la caracterización de herencia de la prueba conductual del dibujo exacto.
