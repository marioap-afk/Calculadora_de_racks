# I-74-L03 — Revisión R4 del Architect sobre la Proposal V3-R1 (literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar).
- Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l03-arch`, en `74869f76`. La sesión no lo leyó ni lo escribió
  durante la revisión.
- Versión revisada: `docs/initiatives/I-74-L03-proposal-v3.md`, blob `11c3b193`, con el ADR-0055 aceptado.
- Inicio 2026-12-12T03:16:42Z, fin 2026-12-12T03:21:23Z, salida 0. Registro de errores vacío. Worktree limpio antes y después.
- Órdenes de lectura: 41, de ellas 2 con salida distinta de 0.

Lo que sigue es el último mensaje de Codex, sin cambios.

---

Veredicto: AGREED

| ID | Estado | Disposición |
|---|---|---|
| AR-L03-18 | CERRADO | §8.2 y P-L03-45 conservan las observaciones del lote y comprueban la causa también con `Replace`. Cubren los dos huecos de la base, la pérdida del `PlanReadSet` y el retorno previo a su comprobación. `ProjectVariablesBatch.cs:389–403,505`; `RegistryCommit.cs:204–229,252–267`. |
| AR-L03-22 | CERRADO | La comparación del conjunto y de la fuente canónica queda entre la confirmación de la página y la planificación de la orden. En commit se mantiene la acreditación de la causa de D20. Con esa frontera, D19/D20 conservan su alcance y el ADR-0055 aceptado no necesita otro delta. ADR-0043:1803–1811,1843–1863,1894–1899. |
| AR-L03-23 | CERRADO | No encontré una ruta del producto que permita cambiar el authored de un rack reparado entre esa lectura y su escritura. `RACKVARIABLESAPLICAR` lee, planifica y ejecuta en la misma llamada. En «Actualizar todo», Variables se escribe primero, dentro de la transacción. Si hay que importar bloques, se descarta la pasada y la siguiente relee. P-L03-45 protege el intervalo real, entre la confirmación y la orden, incluyendo el bloqueo por causa fatal y la conservación de un vínculo sano nuevo. `RackCadVariablesDoorCommands.cs:85–98`; `RackCadUpdateAll.cs:387–434,481–510`. |
| AR-L03-24 | CERRADO | La corrección de la cabecera por `RACKEDITAR` marca también el borrador modificado. «Actualizar» pide permiso para sobrescribir, «Insertar vista…» se bloquea y «Actualizar todo» pide confirmación. No encontré un camino silencioso para ese cambio en las rutas revisadas. P-L03-21 conserva la frontera sin repetir el aviso de altura. `RackCadWindowViewModel.DrawingChange.cs:48–85`; `RackEditorDrawingChange.cs:23–29,85–92`; `SelectiveEditorViewModel.cs:1707`; `.Insert.cs:105`; `RackCadWindowViewModel.UpdateAll.cs:48–61,159–177`. |
| AR-L03-25 | CERRADO | §16.1 fija para el mapa de G2 medir el anterior con sus productos y el candidato con los vigentes. P-L03-47 debe fallar si ambos se miden con el catálogo nuevo. `SelectiveSplitFitGuard.cs:134–151`. |

| ID | Severidad | Clase (REQUIRED/OPTIONAL/MAPA) | Hallazgo | Evidencia | Cambio exigido |
|---|---|---|---|---|---|
| AR-L03-26 | MINOR | MAPA | El resultado de Variables también dice `Written` si solo se escribieron propiedades del proyecto. Usar ese indicador como disparador mostraría «Volver a abrir» sin que cambiaran las variables. | `RackCadVariablesDoor.cs:122–137`; `RackCadWindowViewModel.Variables.cs:184–206`. | En G2, distinguir escritura confirmada del registro de escritura exclusiva de propiedades. Cubrir «Actualizar» y «Actualizar todo», incluida la creación de una variable que todavía no tiene consumidores. |

**2. CD-L03-71 y 72.** Conformes. Comprobar los pendientes al pulsar y al recibir la lectura protege el trabajo que la copia no transporta. Ofrecer el botón tras escribir variables o tras una lectura fallida hace accesible la salida sin teclear un nombre. AR-L03-26 se resuelve en el mapa.

**3. Freeze.** Cero REQUIRED abiertos. Verifiqué que `src` y `tests` coinciden con `fb59d858` y que el delta del ADR registra la aceptación y las respuestas sin cambiar sus decisiones. Queda la revisión del Coordinador sobre este mismo blob.

**4. Cabecera.** Acuerdo sobre `74869f76eb974710a8f19a3bbab323a9a00d3947`, `docs/initiatives/I-74-L03-proposal-v3.md`, blob `11c3b193b3caa0164353183163523d059c66b35b`. Confirmo literalmente el bloque **CONGELADA** propuesto, con autorización de G1 registrada en decisiones §17. El reemplazo abarca las líneas 3–4 y solo la línea 3 cambia de contenido.

SEPARATE SESSION. Revisor = autor: NO.
