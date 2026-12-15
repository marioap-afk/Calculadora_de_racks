# I-74-L03 — Architect R6: enmienda A-1

Codex CLI, mismo hilo que R1 a R5, solo lectura sobre `f4ea04b1` (árbol limpio antes y después, rc 0; 2026-12-12T04:35:35Z a 04:39:30Z).
Texto literal.

---

Veredicto: CHANGES REQUIRED — blob `30af29a9e87667a6e70fe44b1ea96bfc73bb2647`

El defecto existe. `SelectiveAuthoredAuthority.cs:86–90,159–160` serializa el tipo base del árbol, que expone clase, tamaño y profundidad (`BoundExpression.cs:50–67`). El conversor persistente es la corrección correcta y suficiente para documentos persistibles. Escribe operador, identidad, valor y unidad (`PersistedBoundExpressionJson.cs:216–258`, `BoundExpression.cs:417–425`). El mismo árbol en memoria y releído conserva su representación. Unidades explícitas distintas siguen siendo authored distinto aunque den el mismo efectivo. Los datos desconocidos del documento y de la entrada siguen en la comparación estructural, que ignora el orden de miembros. El lector vigente ya rechaza campos desconocidos dentro del árbol.

**M-04 únicamente.** Se restablece el rechazo de divergencias exigido por ADR-0034 §10 y ADR-0043 P24.10. Se conservan la autoridad, la persistencia y la confirmación exigida por ADR-0055. No es OWNER-RESERVED.

| ID | Clase | Evidencia y cambio literal |
|---|---|---|
| AR-L03-27 | A bloquea | P-L03-49 atribuye RED a una confirmación que ya devuelve nulo con cualquier vínculo. Además, `:544` corresponde a la confirmación de escritura, no a la primera inserción (`RackCadRackDoor.cs:526–563`). Sustituir esa obligación por: «En el commit separable, `ConfirmSelectiveWrite` confirma dos hermanas idénticas y rechaza si solo la segunda trae otra fórmula de igual forma y efectivo. Al habilitar la inserción vinculada, repetir el par con la primera hermana igual al sello. Retirar el conversor debe hacer fallar ambos controles de divergencia». |
| AR-L03-28 | B corrige | La tabla agrupa rutas con efectos distintos. Añadir: «Proyección e Insertar vista (I-55) rechazan por autoridad divergente (`RackProjectionKindSessions.cs:276`; `RackSelectivoInsertIntegration.cs:65`). La recuperación clásica es guardar mediante Actualizar. Variables ya rechaza si solo algunas hermanas usan la variable; A-1 corrige el caso en que todas pasan la sonda pero divergen (`ProjectVariableConsumerDiscovery.cs:135–155`)». |
| AR-L03-29 | C nota | Precisar el control de releída: «Usar una fórmula con unidad explícita, esquema ya sellado y datos de extensión en raíz y entrada. Reordenar los miembros del JSON conserva autoridad». `SelectivePalletDesignStore.cs:23–35`; `SelectiveAuthoredAuthority.cs:177–198`. |

SEPARATE SESSION. Revisor = autor: NO.

---

# R7: confirmación sobre el blob corregido

Mismo hilo, solo lectura sobre `b0467490` (árbol limpio antes y después, rc 0; 2026-12-12T04:43:30Z a 04:44:24Z). Texto literal.

---

Veredicto: AGREED — blob `f6c1b808efd743b665ce00d2d7cb4c70bac6026b`

AR-L03-27, 28 y 29 quedan cerrados. P-L03-49 separa el RED de `ConfirmSelectiveWrite` del control de inserción vinculada y exige que ambos detecten la divergencia al retirar el conversor. También incorpora los controles de unidad, datos de extensión y orden de miembros. La tabla identifica los consumidores afectados y precisa cuándo Variables ya rechazaba el rack.

Acepto M-03 y M-04 con las mismas autoridades. El Coordinador dejó su acuerdo automático ligado al blob `6d3b895c`. Queda su confirmación del delta sobre `f6c1b808`.

SEPARATE SESSION. Revisor = autor: NO.

---

# R8 — enmienda A-2 (blob `a53c6013`, commit `b8fc7da7`)

Mismo hilo, solo lectura. 2026-12-12T07:42:24Z a 07:45:05Z, código de salida 0, árbol limpio antes y después. Texto literal.

Veredicto: AGREED — blob `a53c6013e4fdfa62ffe7b8e1c41d0b7331e1c2c8`

M-03 es correcta. Cambia texto visible sin alterar la apertura de plantillas ni adelantar U3. La autoridad corresponde a Architect y Coordinador. No es OWNER-RESERVED.

A-2 cita exactamente §4.2 y el pin de §13.2 del Freeze (`I-74-L03-proposal-v3.md:233,837`). Los textos coinciden con CD-L03-90. El delta de pruebas se limita a las dos constantes de `RackCadNewDraftsTests.cs:1096–1100`.

La razón nueva es cierta en las rutas de usuario actuales. La biblioteca llama a `FromLibrary` (`RackCadWindowViewModel.Utilities.cs:142–147`). El borrador carga el diseño como dominio, sin resolver vínculos, y emite cada aviso según las entradas vinculadas del documento original (`RackCadWindowViewModel.Drafts.cs:220–240`). Los borradores por defecto y las copias actuales no disparan esos avisos.

Sin hallazgos.

SEPARATE SESSION. Revisor = autor: NO.

---

# R9 — confirmación de A-2 corregida (blob `183b3741`, commit `2a8bcaf8`)

Mismo hilo, solo lectura. 2026-12-12T07:45:24Z a 07:46:16Z, código de salida 0, árbol limpio antes y después. Texto literal.

Veredicto: AGREED — blob `183b3741c2bbc9e91f9fb292f3d4778c78dff937`

El delta incorpora únicamente la tercera expectativa de texto al alcance de A-2 y a su commit RED. Verifiqué que `RackCadNewDraftsTests.cs:602` usa `Assert.EndsWith` con el aviso anterior escrito a mano. Se conserva la aserción y se actualiza el final esperado.

SEPARATE SESSION. Revisor = autor: NO.

---

# R10 — conformidad final (READY-06) sobre `de8631b3`

Codex, hilo `01a2588f`, el mismo de R4 a R9; solo lectura sobre `D:/i74-l03-arch`, 2026-12-12 14:31Z a 14:51Z, árbol limpio antes y después. Texto literal.

Veredicto: NON-CONFORMING — `de8631b30c0afac7fa4aa483ecafb5e69e7ee55b`

| ID | BLOQUEA o NOTA | Hecho con archivo:línea | Qué falla, con un caso concreto | Corrección mínima |
|---|---|---|---|---|
| AR-L03-30 | BLOQUEA | `RackCadRackDoorCommands.cs:368,380,392,472,490,514` y `RackCadUpdateAllCommands.cs:315-323` acreditan y confirman con un catálogo, pero las mitades de escritura vuelven a cargarlo en `RackSelectivoCommands.cs:169,313`. `JsonRackCatalogProvider.cs:75-90` devuelve otra instancia si cambia la firma. | Viola U-18. Si un CSV cambia después de R3, «Actualizar», «Insertar vista» o la fase de racks de «Actualizar todo» pueden reconciliar y dibujar con productos distintos de los acreditados. La confirmación sigue usando los primeros. | Pasar la misma instancia de productos desde la planificación a las mitades de escritura, al redibujo y a la confirmación. Extender P-L03-10 a las tres rutas. La guarda actual comprueba el cableado de Variables y la carga única del rack nuevo, pero deja estas mitades fuera. |
| AR-L03-31 | BLOQUEA | `ProjectVariablesWorkspace.cs:574-579` entrega el crudo y `VariablesPageViewModel.cs:559-563,1069-1070` lo presenta como el número en que quedará la medida. `SelectiveLinkedValues.cs:173-175` aplica el respaldo cuando el crudo está fuera de dominio. | Un desviador con `10.5` congelado y una referencia rota se confirma como «queda en 10.5 in». La reparación conserva ese crudo, pero el rack pasa a dibujar con `18 in`. La confirmación y la vista previa anuncian un resultado distinto del que el usuario autoriza. | Mostrar el valor que gobernará al quitar el vínculo y conservar intacto el literal almacenado. Añadir el caso `10.5 → 18` a la prueba de reparación, que hoy cubre vacío y `24` en `ProjectVariablesWorkspaceTests.cs:333-352`. |
| AR-L03-32 | NOTA | `FOUNDATIONS.md:168` dice que los valores del motor son longitudes. `ExpressionEvaluator.cs:241-242` evalúa un número sin unidad directamente. `VariableType.cs:19-22` limita a `Length` el tipo de variable. | En `=X*2`, el motor acepta `2` sin unidad. La entrada atribuye al motor una limitación del registro. | Registrar que solo `Length` es un tipo de variable y que el motor admite números sin unidad. |

**Conducta.** Contrasté retirada y reposición de familias, R0–R3, escritura e inserción sellada, duplicación, reapertura, reparación, avisos y conservación de vínculos en el clásico. Las dos divergencias de escritura son las de la tabla.

**Invariantes, pruebas y allowlist.** Verifiqué las identidades del Freeze y A-1 a A-3, la batería por fila, las pruebas WPF, los pines y los archivos modificados contra §14 y las decisiones versionadas. La brecha de P-L03-10 queda identificada arriba. La revisión se basa en Git y en la evidencia disponible de §§4–5 y el mapa de G3.

**FOUNDATIONS.** AR-L03-04 queda cumplida: se corrigió dónde vive el literal, se registró I-49 y el Lote 01 figura integrado. Contrasté las extensiones de los tres lotes y `Selectivo Change Review`. La precisión sobre las unidades del motor queda como nota.

SEPARATE SESSION. Revisor = autor: NO.

---

# R11 — confirmación sobre `8f052192`

Mismo hilo, solo lectura, 2026-12-12 15:13:48Z a 15:18:43Z, código de salida 0, árbol limpio antes y después. Texto literal.

Veredicto: NON-CONFORMING — `8f052192b5c15326747e62943c48e8897e07264c`

| ID | Estado |
|---|---|
| AR-L03-30 | **ABIERTO.** El plan, las dos mitades y la confirmación ya comparten catálogo. `RackSelectivoInsertIntegration.cs:61-85,147-158` todavía recalcula con otro catálogo qué vistas existen y cuáles admite la inserción. Esa clasificación puede ordenar el borrado de una vista (`:203-205`). Además, si el catálogo pierde un tope entre la acreditación y el redibujo, `ViewBlockDraw.cs:84-88,136-137` puede dibujar sin él mientras el documento conserva el vínculo y la confirmación usa el catálogo anterior. Corrección: «Pasar el catálogo acreditado a la clasificación, preparación y redibujo de las vistas del Selectivo, y ampliar G-10 hasta esos consumidores». |
| AR-L03-31 | **PARCIAL.** La prueba `10.5 → 18` fija la cifra correcta y el crudo se conserva. Los mensajes todavía llaman a `18` «el valor que guardaba» o «literal almacenado» (`VariablesPageViewModel.cs:562,659`, `ProjectVariableMutationPreflight.cs:715-722`). Usar «valor tras reparar» y «Tras reparar gobernarán los valores indicados». |
| AR-L03-32 | **RESUELTO.** `FOUNDATIONS.md:168` distingue el tipo de variable de los números sin unidad que admite el motor. |

**Límite: rechazado.** La primera frase de U-18 alcanza las decisiones de disponibilidad y preparación de vistas. La corrección puede acotarse a los llamadores del Selectivo.

SEPARATE SESSION. Revisor = autor: NO.

---

# R12 — conformidad final (READY-06) sobre `cd50e3af`

Mismo hilo, solo lectura, 2026-12-12 15:30:38Z a 15:35:22Z, código de salida 0, árbol limpio antes y después. Texto literal.

Veredicto: CONFORMING — `cd50e3af16f66ebd9f77c5a3c30b12f0e54ee08b`

- **AR-L03-30 cerrado.** El catálogo acreditado llega a la clasificación, la preparación y los nueve puntos de redibujo del Selectivo. G-10 protege ese recorrido. La carga propia del primer dibujo clásico queda dentro de U-18.
- **AR-L03-31 cerrado.** La orden y ambas ventanas anuncian el valor que gobernará tras reparar. El caso `10.5 → 18` conserva el crudo y la guía describe el respaldo.
- **AR-L03-32 sigue cerrado.** `FOUNDATIONS.md` distingue el tipo de variable de los números sin unidad que admite el motor.

Verifiqué en Git el Freeze `9b907794`, A-1 a A-3 y ADR-0055. Las suites y el CI quedan fuera de esta confirmación.

SEPARATE SESSION. Revisor = autor: NO.
