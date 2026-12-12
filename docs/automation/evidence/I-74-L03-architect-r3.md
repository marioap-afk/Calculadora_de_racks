# I-74-L03 — Revisión R3 del Architect sobre la Proposal V3 (literal)

Transporte: `codex exec resume` del hilo del Lote 01 `01a2588f-0525-72a0-8014-876c5b715237`, con `-c sandbox_mode=read-only`
(codex-cli 0.167.0-alpha.3.2; `config.toml` sin tocar).
- Lo lanzó la sesión del Implementador desde el worktree desacoplado `D:/i74-l03-arch`, en `e3174b54`. La sesión no lo leyó ni lo escribió
  durante la revisión.
- Versión revisada: `docs/initiatives/I-74-L03-proposal-v3.md`, blob `d61c94e4`, con el ADR-0055 propuesto.
- Inicio 2026-12-12T03:07:28Z, fin 2026-12-12T03:12:48Z, salida 0. Registro de errores vacío. Worktree limpio antes y después.
- Órdenes de lectura: 46, de ellas 5 con salida distinta de 0.

Lo que sigue es el último mensaje de Codex, sin cambios.

---

Veredicto: CHANGES REQUIRED

| ID | Estado | Disposición |
|---|---|---|
| AR-L03-09 | CERRADO | V3 §§6.3–6.4 y P-L03-37/47 dejan intacto el borrador ante un rechazo. Insertar exige los efectivos y productos ya acreditados. «Duplicar» y «Volver a abrir» comparan el encaje antes de adoptar otros, usando la autoridad de `SelectiveSplitFitGuard.cs:134–151`. |
| AR-L03-10 | CERRADO | V3 §§2.2 y 6.1 y P-L03-38 distinguen dos selecciones con el mismo `ElementId`: bloquean el vínculo por ambigüedad. Para literales sigue gobernando la primera (`SelectiveSafetyFamilies.cs:37–60`). P-L03-39 conserva la retirada indivisible que el orden actual de `LinkedPropertyReconciler.cs:184–206` no permite. |
| AR-L03-11 | CERRADO | Se retira la ampliación de D18. V3 §5 diagnostica los destinos inutilizables y los clasifica como bloqueo del rack, conforme a la frontera de `SelectiveLinkedPropertyKernel.cs:89–112`. |
| AR-L03-13 | CERRADO | V3 §13.1 usa profundidad de tarima, una longitud real. Exige WPF, una sola sustitución, medición de todo `src/` y pruebas por frontera. La comprobación de BOM ya está asignada donde se conecta su consumidor (`SelectiveKindHandler.cs:70–78`). |
| AR-L03-17 | CERRADO | V3 §§13.1 y 16.1 alinean BOM, Variables y acreditación de reparaciones en G1. `RegistryCommit.cs:204–229` identifica la rama `Replace` que debe cubrir el mapa. El presupuesto y los cortes son aceptables como plan. La estimación revisada del mapa sigue siendo condición para programar. |
| AR-L03-18 | PARCIAL | V3 §8.2 y P-L03-45 cierran la pérdida del `PlanReadSet`, la replanificación que podía cambiar lo confirmado y el retorno temprano con `Replace` (`ProjectVariablesBatch.cs:389–403,505`; `RegistryCommit.cs:204–267`). Quedan la autoridad y la integridad del conjunto releído, AR-L03-22/23. |
| AR-L03-19 | CERRADO | V3 §§4.2 y 6.4 y P-L03-44 capturan «Propiedades» al pulsar «Duplicar», incluso si el original se edita o cierra durante la espera. Sustituye la copia tardía de `RackCadWindowViewModel.NewRackProperties.cs:36–42`. |
| AR-L03-20 | CERRADO | V3 §4.2 y P-L03-46 permiten reemplazar el editor en su puesto, incluso con ocho borradores. Conservan identidad, nombre, propiedades y base. Evitan el límite que hoy aplica a «Duplicar» (`RackCadWindowViewModel.Drafts.cs:123–129,361–369`). |
| AR-L03-21 | CERRADO | V3 §6.3 y P-L03-47 rechazan un cambio de productos antes de colocar y pasan una sola instancia a la preparación de vistas. Sustituyen la carga independiente de `RackViewBatchProducts.cs:28–47`. |

| ID | Severidad | Clase (REQUIRED/OPTIONAL/MAPA) | Hallazgo | Evidencia (archivo:línea) | Cambio exigido |
|---|---|---|---|---|---|
| AR-L03-22 | MAJOR | REQUIRED | Acreditar la fuente releída amplía D19/D20. Esas cláusulas excluyen observar el authored del dibujo y disponen reinspeccionar la entrada transportada por el plan. El delta de U1 solo declara D18 intacta. | V3 §§8.2 y 11; ADR-0043:1803–1807,1894–1899. | Registrar el delta acotado en §11 y ADR-0055 para aceptación del Owner. Precisar la fuente que se compara y las fronteras página → orden → commit, conservando las exclusiones de concurrencia ajenas a la reparación. |
| AR-L03-23 | BLOCKER | REQUIRED | Comparar solo las fuentes confirmadas permite sobrescribir un vínculo añadido después de planificar. Si ese vínculo es fatal y el rack queda fuera de `Inputs`, la fuente observada aún puede coincidir y el ejecutor escribir el documento anterior. D18 exige bloquear el rack entero. | V3 §8.2; ADR-0043:1353–1359; `RegistryCommit.cs:252–265,365–375`; `ProjectVariableMutationExecutor.cs:167–174`. | En commit, acreditar el conjunto de reparación del rack releído. Rechazar si aparece una causa fatal, cambia el conjunto o el documento preparado perdería una entrada ajena a la reparación. Añadir RED fuera de `Inputs`, con reparación sola y combinada. |
| AR-L03-24 | MAJOR | REQUIRED | Quitar todo aviso de escritura elimina también avisos nuevos. Un borrador abre con una cabecera baja. El usuario reduce la holgura vertical literal y mejora el defecto, por lo que la barra calla. Mientras tanto, otro editor corrige la cabecera en el dibujo. «Actualizar» puede volver a escribir la cabecera baja: R1/R2 no acreditan esa cabecera ni el literal no vinculado. | V3 §§6.5 y 8.3; `RackCadRackDoor.cs:386–425,463–480`. | Suprimir avisos ya presentados para el mismo hallazgo. En escrituras de racks existentes, comparar contra el anterior acreditado y mostrar el aviso nuevo o agravado que el borrador no mostró. Probar este caso y el control que evita repetir el aviso. |
| AR-L03-25 | MINOR | MAPA | El encaje lee productos además del sistema resuelto. Comparar ambos sistemas con el catálogo nuevo puede convertir una rotura nueva en defecto previo. | V3 §§6.4 y 8.1; `SelectiveSplitFitGuard.cs:134–151`; `SelectiveSegmentFit.cs:88–98`. | En G2, usar los productos originales para medir el anterior y los vigentes para el candidato. Hacer que P-L03-47 falle si se usa el catálogo nuevo en ambos lados. |

**2. Decisiones §14.** (a) Acepto retirar la reparación «sin destino» y conservar diagnóstico y fallo cerrado. (b) Acepto conservar y acreditar las observaciones de toda reparación, con AR-L03-22/23. (c) Acepto «Volver a abrir» como reemplazo explícito y acreditado en el mismo puesto. (d) Acepto retirar la vista previa y los avisos repetidos, incluida la primera inserción ya acreditada. En racks existentes queda la garantía de AR-L03-24.

**3. Productos.** Sí. La identidad de instancia es suficiente como comprobación conservadora del snapshot compartido y tratado como inmutable. UI y Plugin usan el mismo proveedor y directorio (`UiSupport.cs:84–94`, `RackCatalogLoader.cs:17–30`, `CatalogDirectory.cs:19–51`). El proveedor reutiliza la instancia mientras coincide su firma de archivos (`JsonRackCatalogProvider.cs:43–92`).

**4. Hallazgos nuevos.** AR-L03-22 a AR-L03-24 requieren corregir el contrato. AR-L03-25 se cierra en el mapa de G2.

**5. Freeze.** Primero deben cerrarse los REQUIRED. Si el Owner elige las opciones recomendadas, incorporar sus literales admite una comprobación acotada del delta y del blob final. Una opción distinta exige revisar las cláusulas y pruebas afectadas. Lifecycle §6 exige acordar ese blob antes del Freeze. El commit de Freeze solo puede cambiar la línea de estado y las líneas de cabecera enumeradas literalmente en el acuerdo.

SEPARATE SESSION. Revisor = autor: NO.
