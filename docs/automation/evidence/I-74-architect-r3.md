# I-74 — Revisión adversarial del Architect, ronda 3 (literal)

Transporte: `codex exec resume` del mismo hilo `01a2588f-0525-72a0-8014-876c5b715237` con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar), lanzado por la sesión del Implementador (decisiones §5). Inicio
2026-12-09T02:59:39Z, fin 2026-12-09T03:02:39Z, salida 0, worktree limpio antes y después. Prompt: identidad (`af9d1db8`, Proposal V3
blob `f678c3c3`), delta §16 y encargo de disposición por ID, con la pregunta sobre E-1. Lo que sigue es el último mensaje de Codex, sin cambios.

---

# I-74 — ARCHITECT REVIEW — Ronda 3

**Review mode: SEPARATE SESSION**  
**Revisor = autor: NO**  
**Revisor = Codex**, GPT‑6, variante exacta sin confirmar. CLI observada en R1 `codex-cli 0.167.0-alpha.3.2`.

Verifiqué el commit `af9d1db8ab6eee5fb2482d11db80197a4d6c7d4b`, la ruta `docs/initiatives/I-74-proposal-v3.md` y el blob `f678c3c32b3cb946c1d256fe73c0a2f1538e4b7c`. El árbol está limpio. La base de producto sigue siendo `fb862336d2df84517ab4570c533ee3061a7b523e`. Desde V2 solo cambian documentos de I-74. Revisé la V3 completa, su §16 y la R2 versionada.

## AGREED POINTS

| Hallazgo | Disposición |
|---|---|
| CR-I74-05 | **Cerrado en cuanto a la coherencia de la guarda.** R3 y §8 acreditan los datos de ajuste del candidato que se dibuja. P-23 y P-46 distinguen discrepancias con iguales escalares, defectos previos, rechazo en escritura y rollback. La política de recuperación introducida en §8 queda en AR-I74-11. |
| AR-I74-06 | **Cerrado técnicamente.** `R(e)` queda circunscrito a la casilla del peralte y P-37 comprueba el efectivo completo en ambas mitades compartidas. Queda pendiente la disposición de E-1 por el Coordinador. |
| AR-I74-07 | **Cerrado.** §5.1 verifica el documento entrante antes de retirar la fuente o convertir la semilla. P-10 y P-24 cubren ambos rechazos y las transiciones legítimas. |
| AR-I74-08 | **Cerrado.** Todo texto vivo cuenta como pendiente. Las fronteras bloquean sin confirmar, los gestos pasan por admisión y se conserva el staging de la sesión clásica. P-11, P-33 y P-42 comprueban esas diferencias. |
| AR-I74-09 | **Cerrado.** §15 fija commit y árbol limpio antes del Full, conteos focales, lectura del CI exacto y revisión del Coordinador. La matriz OV queda asignada al Lote 01 y READY-06 precede al Candidato. |

M-06 sigue activado por la admisión opcional de la sesión. Se mantiene **FOUNDATION EVOLUTION** y la delimitación de CD-I74-10.

## DISAGREEMENTS

- §6.3 exige renovar juntas la base, la observación y el destino de Descartar. La primera inserción conserva una llamada que cambia la base del nombre incluso sin confirmación.
- §8 convierte una recuperación admitida por I-49 en un rechazo y P-23(i) lo fija como resultado esperado.
- §3 e I-10 ya distinguen los dos canales de biblioteca. Calificar la exportación redondeada del nuevo vínculo como mero límite S-02 deja sin resolver su relación con ADR-0043 D11.

## MATERIAL RISKS

- Una primera inserción sin confirmación puede dejar el editor «Limpio» aunque la siguiente escritura falle por falta de observación.
- Corregir la definición de una variable puede dejar de recuperar un Selectivo formado que podría volver a resolver conservando su vínculo.
- Una plantilla exportada por el clásico puede fijar un peralte distinto del efectivo evaluado que gobierna el rack de origen.

## REQUIRED CHANGES

**CR-I74-03 — Abierto · Primera inserción sin confirmación.**  
**Cláusula y autoridad.** §6.3, I-08 y P-34l. CD-I74-03 e I-64 A-14.  
**Evidencia y cierre.** La V3 acredita correctamente la escritura de un rack existente al cotejar la relectura con el authored serializado por esa petición. Para la primera inserción, indica que `MarkInserted(written.Name)` sigue igual. En la base, `SelectiveEditorViewModel.Insert.cs:134–144` asigna el nombre automático también a `_baselineName` y recalcula «Modificado». La condición verificable es que una primera inserción `Written` con nombre automático y `Confirmed = null` reconozca la colocación, conserve la base y el destino de Descartar anteriores, mantenga el aviso y exija reabrir para escribir. Añadir ese caso a P-34l junto al control con confirmación válida.

**AR-I74-10 — Abierto · Autoridad de la exportación clásica.**  
**Cláusula y autoridad.** §3, §7.5, I-10 y P-44. ADR-0043 D11/P24.9 e I-64 S-02.  
**Evidencia y cierre.** P-44 ya distingue `3.14159` de `3.142`. `RackSelectiveWindow.SaveToLibrary_Click` exporta el diseño reconstruido desde la casilla. D11 exige materializar el efectivo evaluado exacto de la fuente vinculada. S-02 describe cómo el clásico relee sus cajas. Para cerrar, acreditar el efectivo exacto en la exportación o versionar una excepción M-08, aprobada por la autoridad competente y acotada a ese canal y esa propiedad. P-44 debe comprobar el literal del artefacto exportado.

**AR-I74-11 — Nuevo, abierto · Recuperación sin retirar el vínculo.**  
**Cláusula y autoridad.** §§5 y 8, P-23(i) y §10. ADR-0043 D2, D11 y D18, y Lifecycle §§4–6.  
**Evidencia y cierre.** `ChangeDefinition` acredita los consumidores con el registro candidato y emite mutaciones cuando vuelven a resolver. D18 contempla expresamente recuperar el rack corrigiendo la causa superior y conservando la fuente. La V3 exige `Blocked` cuando el anterior es irresoluble y la mutación conserva la entrada, incluso si la corrección de X recupera todo su cierre. Definir cómo se acredita ese remedio cuando falta un efectivo anterior, preservando R1 y la guarda donde exista un anterior acreditable. Probar un formado cuyo peralte depende de una X fallida, cuya corrección recupera todos los consumidores y conserva fuente y literal authored. Si se elige retirar ese remedio para este campo, tramitar la excepción M-08 y acreditar que el diagnóstico de I-49 deja de ofrecer la recuperación que el commit rechazaría.

## OPTIONAL IMPROVEMENTS

Ninguna.

## CONSENSUS STATUS

**CHANGES REQUIRED** para `docs/initiatives/I-74-proposal-v3.md`, blob `f678c3c32b3cb946c1d256fe73c0a2f1538e4b7c`, en `af9d1db8ab6eee5fb2482d11db80197a4d6c7d4b`.

**E-1 puede disponerse y registrarse en decisiones sin cambiar este blob. Aun con E-1 aceptada y registrada, el veredicto seguiría siendo CHANGES REQUIRED.** Quedan abiertos CR-I74-03, AR-I74-10 y AR-I74-11. Sus condiciones de cierre deben quedar reflejadas en la versión que se someta a acuerdo.
