# I-74-L02 — Revisión del Coordinador del Discovery delta, ronda 1 (literal)

Transporte: subagente de Claude (`general-purpose`) con contexto propio, lanzado por la sesión del Implementador por orden del Owner
(«Hazla tú», decisiones §3). No escribió el Discovery. Encargo: actuar como Coordinator de Workflow V2 para la revisión de LIFECYCLE §4
(DC-01..09, EXP-01..09 incluidos los negativos, materialidad, arquetipo y D-L02-01..06), en solo lectura sobre `D:/i74-l02` en `af76b63e`,
verificando contra el código cada afirmación que sostiene algo. Fin 2026-12-10, sin escrituras. Lo que sigue es su respuesta final, sin
cambios salvo `&lt;`/`&gt;` del transporte, restituidos como `<`/`>`.

---

**Veredicto:** `CHANGES REQUIRED`. Hay que revisar el Discovery delta en Δ-2, Δ-3, DC-09 y EXP. Δ-0, Δ-1 y Δ-4 se aceptan. Antes de la Proposal V1 se presenta al Owner, en una sola ronda, la cuestión de CD-L02-13 y CD-L02-14.

| ID | Disposición |
|---|---|
| CD-L02-01 | **DC-01..09.** Δ-0, Δ-1 y Δ-4 están completos. Δ-2 y Δ-3 tienen huecos. **DC-02** no cita ADR-0032 (aceptado por el Owner, inmutable). Su D8 hace la elevación directa por (fondo, frente) y dice que el global «deja de ser una autoridad de escritura». Su D9 hace que el fondo imponga la profundidad de la cabecera personalizada. Su D10 da la autoridad de «Fondo de tarima» a `FondoMatrices[k].Depth`. **DC-03**: la elevación es por (fondo, frente), `ExtraFondoBays` incluidos, no solo «por frente». **DC-05** es INFERENCE sin inventario y omite escritores y lectores: el clásico (`FondoBox`, `FrontRiseBox`); la tabla «Fondos» de la ventana; las altas de fondos y frentes; los avisos de plantilla; las etiquetas por propiedad; `SelectiveCabeceraAuthority.cs:152`; `SelectiveHeaderBatchPlanner.cs:144`. **DC-06** omite que `CheckUndeclared` solo compara `ReadEffective`. DC-07: Largueros también toca `SelectiveEditorOpenTests.cs` (pin de comandos 70→71); no afecta si el lote no añade comandos |
| CD-L02-02 | **EXP-01** confirmada, clase A. Se cierra por autoridad con CD-L02-12: ADR-0043 D2 fija lo que debe existir, y alinear el código no exige ADR ni Owner |
| CD-L02-03 | **EXP-02** se revoca como expansión. La autoridad no es ambigua: ADR-0032 D8/D10 la fija. Lo ambiguo es qué quiso el Owner con «fondo de tarima» y «altura del larguero de piso». Eso es una decisión de alcance (LIFECYCLE §4) |
| CD-L02-04 | **EXP-03**: negativa confirmada. Los fallbacks legacy están localizados |
| CD-L02-05 | **EXP-04**: negativa confirmada solo si el efectivo sale del resolvedor único (ADR-0034 §6). Hoy la propagación clona el authored sin tocarlo; si el diseño lo reescribiera, la expansión se reabre |
| CD-L02-06 | **EXP-05**: negativa confirmada |
| CD-L02-07 | **EXP-06** confirmada para la holgura horizontal, y **debió activarse también** para la opción (b) de D-L02-02/03. El clásico cambiaría `ExtraFondoDepths` o `FloorBeamRiseOverride` de un rack vinculado sin que `CheckUndeclared` lo detecte. Además, la reparación restituye solo el literal del descriptor, lo que dejaría fondos o frentes divergentes en silencio (INFERENCE) |
| CD-L02-08 | **EXP-07**: negativa razonada confirmada. Si se toca un archivo de Largueros, rige CD-I74-10 |
| CD-L02-09 | **EXP-08**: confirmada |
| CD-L02-10 | **EXP-09**: se revoca el razonamiento. Un M condicionado cuenta como UNKNOWN (LIFECYCLE §3). Queda cerrada por CD-L02-11, salvo M-02 y M-08 de los puntos 2 y 3, que dependen del Owner |
| CD-L02-11 | Agrupación dentro de I-74: confirmada. Materialidad corregida: **M-01 sí**, porque D-L02-01(a) traslada la regla de dominio al descriptor. **M-02 sí** si entran los puntos 2 o 3. **M-03 sí**; añade que una fórmula de holgura que dé 0 pasa de rota a sana en documentos existentes y en el clásico. **M-04 sí**. **M-05 sí**, por el precedente de V5 §9. **M-06 sí**. **M-07 no**. **M-08 sí**: modifica I-05 e I-11 del Freeze del Lote 01 y CD-I74-05; amplía la superación de la decisión 12 de I-64 más allá de «solo ese campo» (CD-I74-02), lo que cubre el alcance aceptado para las holguras y debe registrarse; y con (b) contradice ADR-0032. Arquetipo **FOUNDATION EVOLUTION** confirmado |
| CD-L02-12 | **D-L02-01**: se acepta (a). El dominio queda como dato del descriptor y el valor exige siempre ser finito |
| CD-L02-13 | **D-L02-02: OWNER-RESERVED.** (b) crea una segunda autoridad sobre `FondoMatrices[k].Depth` frente a D10, quita la edición por fondo mientras haya vínculo y aplana los fondos distintos al vincular. (a) es coherente con D10. (c) saca alcance. Falta una alternativa: que el vínculo gobierne solo los fondos que heredan (`<= 0`), como los postes heredados del Lote 01 (I-03); también toca D10. Si se elige (b), exige un ADR que supere D10 en parte |
| CD-L02-14 | **D-L02-03: OWNER-RESERVED.** (b) devuelve al global la autoridad de escritura que D8 le quitó. (a) no tiene efecto en racks guardados, lo que equivale a sacarlo. (c) saca alcance. Con (b), la reparación (ADR-0034 §11) dejaría gobernar un literal que no gobierna nada |
| CD-L02-15 | **D-L02-04**: aceptada, con las condiciones de abajo |
| CD-L02-16 | **D-L02-05**: aceptada. El seguimiento va a `ideas-futuras.md` |
| CD-L02-17 | **D-L02-06**: aceptada: `I-74-L02`, su rama y el tag `integration/I-74-L02` (WORKFLOW §11.6) |

**Condiciones para la Proposal V1:**
1. Antes de la V1: Discovery delta revisado según CD-L02-01, 03, 07, 10 y 11, y respuesta literal del Owner a CD-L02-13 y 14 registrada en las decisiones.
2. Un solo dominio por descriptor, leído en `BindingInspection` (:324, :441), en `LinkedPropertyExpressionAuthoring` (:155, :175) y en la admisión de la ventana. Una prueba lo iguala al dominio literal de cada campo. Se caracteriza el clásico con una fórmula de holgura igual a 0.
3. Generalizar a todo el catálogo, sin listas nuevas por propiedad: ítem, pendiente, admisión, escritura atómica (P-43), R3, los textos de `SelectiveSplitFitGuard` y `StaleDraftText`, y las etiquetas. Hacer el censo de los literales fijos en `SelectiveDraftEditor.cs:199-200, 901-910, 1259-1261`.
4. Guarda:
   - Ámbito: racks con entrada del peralte o de la tolerancia. Disparo: cambio exacto de cualquiera de las dos.
   - Invertir `UN_CAMBIO_QUE_SOLO_MUEVE_LA_TOLERANCIA_NO_DISPARA_LA_GUARDA`, con RED sobre la base, y conservar el control de defecto previo.
   - Cubrir `A₀`, Actualizar todo e Insertar vista.
   - UNKNOWN: si la vinculación de la tolerancia desde el clásico (plan `None`, V5 §8) entra en el ámbito. Lo deciden Coordinator y Architect, sin funciones nuevas en el clásico.
5. Si el Owner mantiene los puntos 2 o 3:
   - una sola autoridad del efectivo;
   - un reconciliador que rechace a cualquier escritor no declarado que cambie un valor gobernado;
   - observación y acreditación que cubran todo lo gobernado;
   - una regla para las altas de fondos y frentes, y desvincular o reparar sin divergencias;
   - con un build anterior, la propiedad falla cerrada con `UnknownPropertyId`;
   - aviso de plantilla, y análisis de `R(e)`/X-1 para el clásico.
6. Pruebas de caracterización (K) del legacy: `PalletDepth <= 0` → 48, herencia `<= 0` y elevación nula materializada. Sin cambio de dibujo en racks sin vínculo.
7. Freeze delta con el M-08 explícito, y un ADR nuevo si se supera ADR-0032.

**Hallazgos verificados:**
- `SelectiveEditorViewModel.cs:2949-2958`, llamado en `:2508-2509`: confirmado. El literal admite `>= 0` (`:2954`).
- `RackSelectiveWindow.xaml.cs:461-465`: confirmado. El Discovery citaba 464-468.
- `SelectiveGeometryResolver.cs:428-433`: confirmado. Solo aplica sin `BeamLengthOverride` (`:417`).
- `RegistryCommit.cs:333-339` y `:445-449`: confirmado.
- `RackCadRackDoor.cs:427-432`, `:138` y `:335`: confirmado.
- `SelectiveDraftEditor.AllPosts.cs:168-240`: confirmado.
- `RegistryCommitAccreditationTests.cs:432`: confirmado. El rack del caso también tiene la entrada del peralte; sin ella ni siquiera estaría en ámbito.
- `SelectiveEditorViewModel.cs:1939-1945`: confirmado.
- `SelectiveGeometryResolver.cs:75-79`, `SelectiveDraftEditor.cs:1120-1126` y `SelectiveEditorState.cs:1343, 1365`: confirmado.
- `SelectiveEditorViewModel.cs:2463, 2489`: confirmado. Corregido: falta el escritor por fondo en `:2547-2550`.
- `SelectivePalletDesign.cs:706-722`: corregido. La autoridad es por (fondo, frente) (ADR-0032 D8).
- `SelectiveGeometryResolver.cs:329` y `SelectiveEditorState.cs:958-982`: confirmado. Faltan las altas de frentes en `SelectiveEditorState.cs:340, 348` y `SelectiveDraftEditor.cs:597`.
- `SelectiveEditorViewModel.cs:2742-2748`: confirmado.
- `BindingInspection.cs:324, 441, 493`: confirmado. `LinkedPropertyExpressionAuthoring.cs:153-158`: confirmado; corregido: también aplica el dominio en `:175`. `ProjectVariableMutationPreflight.cs:87`: confirmado, solo para variables nuevas.
- `LinkedPropertyReconciler.cs:253-254`: `CheckUndeclared` solo compara `ReadEffective` (hallazgo nuevo).
- Etiquetas y avisos que faltan en el Discovery: `RackCadWindowViewModel.Drafts.cs:240, 305`, `VariablesPageViewModel.cs:1158`, `RackCadRackDoor.cs:566-574` y `LinkedPropertyReconciler.cs:278`.
- Δ-0 (`git diff f8ef8d45 50bac487` solo cambia `docs/`): confirmado.

---

## Ronda 2 (literal)

Mismo subagente, retomado con su contexto (mismas reglas: solo lectura). Encargo: revisar la revisión 1 del Discovery delta (`9e5c54a4`),
el registro de la disposición y la respuesta del Owner (`41040e96`), el contrato y la entrada «I-74 Lote 03» de `ideas-futuras.md`.
Fin 2026-12-10, sin escrituras. Respuesta final, sin cambios salvo `&gt;` restituido como `>`.

**Veredicto:** `ACCEPTED WITH CONDITIONS`. El diseño puede empezar.

| ID | Disposición |
|---|---|
| CD-L02-18 | La revisión 1 incorpora fielmente CD-L02-01, 03, 07, 10 y 11. Verifiqué en el código las citas nuevas que sostienen algo y son correctas: `SelectiveReconciledSystem.cs:69-77`, `RegistryCommit.cs:472-483`, `RackCadWindowViewModel.Drafts.cs:291-305`, Draft:574, State:219-227, clásico:497, 532-537 y 2270-2272, los pines de texto citados (por ejemplo `RegistryCommitAccreditationTests.cs:410-411` y `SelectiveRackDoorTests.cs:715`) y la corrida 48444468085 (anotación del tag `integration/I-74`). Hay tres imprecisiones menores. `SelectiveSplitFitGuard.cs:87-92` y los pines 456, 465, 490 y 518 son textos genéricos (`StalePlanText`, `MissingCatalogText`), no atados al peralte; sobran en la lista, pero no son falsos. `RackCadWindowViewModel.Drafts.cs` no está en la rama de Largueros (lo medí). Las tablas del cuerpo (DC-09 M-01/M-02/M-08, EXP-06 y la fila D-L02-01) siguen nombrando los puntos 2 y 3; manda la adenda |
| CD-L02-19 | Decisiones §§3-5: registro fiel de mi disposición y de la respuesta literal del Owner. El Owner autorizó el cambio de alcance y CD-L02-13 y 14 quedan cerradas. Hay una atribución excesiva. «Queda fijada la semántica todos» (§5) y «la edición por fondo y por frente queda bloqueada» (`ideas-futuras.md`) presentan como decisión del Owner algo que no se le mostró: la pregunta no explicaba el bloqueo ni el aplanado al vincular, y no ofrecía la opción (d). Debe quedar como preferencia del Owner, que el Discovery del Lote 03 vuelva a presentar con sus consecuencias antes de su Freeze |
| CD-L02-20 | Contrato aceptado: alcance, no-objetivos, FOUNDATION EVOLUTION y M-01, M-03, M-04, M-05, M-06 y M-08. M-02 queda en «no»: el caso de una fórmula de holgura que da 0 se trata como M-03. Aceptadas también las salidas de EXP-06 (b) y EXP-09 |
| CD-L02-21 | `ideas-futuras.md`: la entrada «Lote 03» se acepta con la corrección de CD-L02-19; la de la holgura vertical se acepta tal cual |

**Cambios en las siete condiciones:**
- **1**: cumplida.
- **2**: se limita a las tres entradas del catálogo (peralte `> 0`; holguras `>= 0`; siempre finito). Se mantiene la caracterización del clásico con una fórmula que da 0.
- **3** y **4**: sin cambio.
- **5**: decae; pasa al Lote 03.
- **6**: decae para la profundidad y la elevación. La sustituye esta: caracterizar los documentos con holguras vinculadas desde el clásico (I-48). Al abrir, escribir y propagar deben quedar igual, salvo los dos cambios M-03 declarados: el rechazo de la guarda y la fórmula que da 0.
- **7**: pierde «ADR nuevo si se supera ADR-0032». Conserva el M-08 sobre I-05, I-11 y CD-I74-05, y la ampliación de la decisión 12 de I-64 a las holguras.
- **Nueva (8)**: la Proposal V1 toma el alcance del contrato §2 y de las decisiones §5, no de las tablas del cuerpo del Discovery. Los textos de CD-L02-19 se corrigen antes del Freeze.

## Ronda 3 (literal)

Subagente nuevo de Claude (`general-purpose`) con contexto propio, lanzado por la sesión del Implementador con las mismas reglas (solo
lectura, sin leer el worktree del Architect). Encargo: disponer X-L02-1, comprobar las condiciones 2, 3, 4, 6, 7 y 8 de las decisiones §6 y
la congelabilidad (LIFECYCLE §6) de la Proposal V3 en `5f036b03` (blob `7c238174`). Fin 2026-12-10, sin escrituras. Respuesta final, sin
cambios.

---

# I-74-L02 — COORDINATOR REVIEW — ronda 3 (Proposal V3, 5f036b03)

Veredicto: **ACCEPTED WITH CONDITIONS**. La V3 (blob `7c238174`) se puede congelar sin otra ronda de diseño si se cumplen dos condiciones:
1. Antes del commit de Freeze, la V3 incorpora CD-L02-22..26. Son cambios de redacción, de completitud del delta y de la matriz OV, y ninguno cambia conducta. Deben entrar antes porque LIFECYCLE §6 no deja cambiar cláusulas en ese commit.
2. El Architect confirma en R4 el blob exacto que se congela, y el acuerdo lo identifica por commit, ruta y blob.

Si R4 ya acordó `7c238174` y se congela ese blob, los cambios entran como A-1. CD-L02-23 basta con el Coordinador (LIFECYCLE §6); los demás necesitan Architect + Coordinador.

X-L02-1: **ACCEPTED**. Las rutas «Actualizar» e «Insertar» de RACKEDITAR ya escriben hoy la misma holgura horizontal sin guarda, también como literal; guardarlas exigiría tocar el clásico o sus mitades compartidas, que excluyen CD-I74-01, ADR-0052 y el contrato §3. La excepción queda acotada: todo plan de `RegistryCommit`, incluido `None`, sigue guardado (§§7-8, L-04). Queda además caracterizada (P-L02-16 (a)/(b)), declarada como R-L02-5 y como residual, y no recorta el alcance del Owner, que nunca incluyó el clásico.

| Condición | Estado | Dónde / hueco |
|---|---|---|
| 2 | CUMPLIDA | Dominio: §2 (filas «Dominio» y «Dominio en la edición»), §4.4 (inspección `:324/:441/:493`, autoría `:153-158/:175`, sesión y admisión) y L-02. Pruebas: P-L02-01 (censo); P-L02-06 (el dominio del descriptor es el del literal del campo); P-L02-16 (a) (clásico con una fórmula que da 0, como C porque cambia). La sesión sin acreditación queda acotada en §4.3 y P-L02-16 (c) |
| 3 | CUMPLIDA | §2: `LinkableFields`, una sola tabla de etiquetas, `ValueOf`/`PutValue` con el censo de Draft:155-157, 199-200, 901-910 y 1259-1261, e `Inputs` como única lista. §4.1: pendiente, `AdmitLinked` y `SetLinkedSource` atómico. §6: R3 y `StaleDraftText`. §8: textos de la guarda. P-L02-18 hace el censo. Las etiquetas tienen dos precisiones abiertas (CD-L02-24 y CD-L02-25) |
| 4 | CUMPLIDA | §8: ámbito por presencia de `Inputs` en todo plan, incluido `None`; disparo por efectivo exacto; `A₀` y recordatorio. Las dos pruebas de la tolerancia se invierten con RED y se conservan los controles de defecto previo. P-L02-13 cubre Insertar vista y las dos fases de Actualizar todo, con el rechazo desde `PlanSelectiveApply`. P-L02-14 cubre la propagación y el caso `None` que rompe. El punto del clásico está decidido en §7 (X-L02-1) |
| 6 | CUMPLIDA | §7 (primer punto), §4.3 y P-L02-16: (a) en K y C, (b) y (c). La V3 declara dos cambios del clásico más que los de la condición: la referencia histórica negativa se rechaza al elegirla, y los textos compartidos dicen «la holgura horizontal». Están en §4.3 y §11, tienen su C y se aceptan |
| 7 | CUMPLIDA | §11 cubre I-05 → L-04, I-11 → L-05, CD-I74-05 y CD-I74-02 (decisión 12 ampliada a las holguras). Además cubre I-07, V5 §§1, 4, 5, 6.1 y 8, y la conducta del clásico. Hueco de completitud: V5 §8 «Coherencia» (CD-L02-22) |
| 8 | CUMPLIDA | Los puntos 1-3 de §1 son el contrato §2 más las decisiones §5, y el Lote 03 queda fuera. Los puntos 4 y 5 no amplían el alcance del Owner: los impone la condición 3, porque la tabla única de etiquetas y `PendingFieldError` por ítem no admiten listas por propiedad. Corrigen defectos del Lote 01 en esas mismas superficies y se declaran como excepciones (§11, L-06). Recorte: faltan no-objetivos del contrato §3 (CD-L02-26) |

| Elemento LIFECYCLE §6 | Presente en |
|---|---|
| Autoridad | §2 (censo en P-L02-18) |
| Persistencia | §3 |
| Comportamiento observable | §§4.1-4.6, 6 y 8 |
| Semántica de fallo | §5, sobre V5 §5 |
| Compatibilidad/legacy | §3 (lectura de documentos existentes), §4.3, §7 y §11 (clásico, I-07, I-11) |
| No-objetivos | §1, incompleto frente al contrato §3 (CD-L02-26) |
| Puntos de extensión | §9 (M-06: `Domain` del descriptor aplicado por la sesión; Extends; Introduces: nada) y §10 |
| Obligaciones invariante→prueba con RED esperado | §12 (L-01..L-08) y §13 (P-L02-01..22 con C, C\* o K; pines enumerados; mapa versionado antes del RED) |
| Matriz OV | §16 (OV-01..07, unidad I-74-L02, sobre `FINAL_CANDIDATE_SHA`); le faltan campos de la forma mínima (CD-L02-23) |
| Resultados verificables del plan de gates | §16: G1 en el orden de V5 §15, READY-01..09, Candidato y OV sobre el DLL identificado |
| OWNER-RESERVED abiertas | Ninguna. El Lote 03 está fuera (decisiones §5); la decisión 12 se amplía dentro del alcance aceptado (CD-L02-11); X-L02-1 es materia del Coordinador con el Architect |
| EXP clase A abiertas | Ninguna. EXP-01 A está cerrada por D-L02-01 (a) (§10) |

| ID | Severidad | Hallazgo | Evidencia | Cambio pedido |
|---|---|---|---|---|
| CD-L02-22 | MINOR | §11 dice que «lo que esta tabla no nombra sigue vigente», pero no sustituye la cláusula «Coherencia» de V5 §8: «Ningún documento anterior a I-74 tiene la entrada, así que el comportamiento actual no cambia». Con `Inputs`, los racks con la entrada de la tolerancia, presentes desde I-48, entran en ámbito: relectura, catálogo exigido (`Blocked` sin catálogo) y guarda. Tal como queda, el Freeze conserva dos cláusulas que se contradicen | `d598b519` V5 §8, línea 443; V3 líneas 191, 251 y 297-298 | Añadir a §11 la fila de V5 §8 «Coherencia»: los racks con la entrada de la tolerancia entran en ámbito (§§5 y 8); los que solo tienen la holgura vertical, o ninguna entrada, no cambian |
| CD-L02-23 | MINOR | A la matriz OV le faltan dos campos de la forma mínima de la guía: «Datos nuevo/legacy» e «Hito intermedio adicional: sí/no». Además, ningún escenario usa datos legacy, aunque §§3 y 4.4 cambian la lectura de documentos existentes. Una holgura rota a 0 pasa a sana y dibuja 0 en la siguiente escritura, y una tolerancia vinculada desde RACKEDITAR pasa a editable y a guardada. V5 OV-06 sí tenía una fila legacy | `docs/guias/validacion-manual-autocad.md:549-552`; V3 líneas 68-69 y 416-426 | Añadir los dos campos. Añadir una fila legacy: DWG guardado con el DLL de la base, con holguras vinculadas desde RACKEDITAR. Se abre editable en la ventana; una propagación que rompe un medio frente se rechaza; RACKEDITAR sigue igual. Puede entrar como A-1 del Coordinador antes del RED de G1 |
| CD-L02-24 | MINOR | Hay cambios observables que no se declaran o que contradicen los invariantes. (a) La página Variables pasa de «Tolerancia horizontal» a «Holgura horizontal», porque la tabla de §2 sustituye a `PropertyLabel`. §4.5 solo declara los rechazos, y ni P-L02-19 ni OV-06 lo cubren. (b) L-06 admite «las dos excepciones», pero §4.5 y P-L02-19, mapeada a L-06, añaden una tercera solo con el peralte: «Otra propiedad» pasa a «Peralte del poste». (c) La lista cerrada de L-07 omite la pista nueva del campo de respaldo (§4.2) y la semántica de confirmación del ítem (L-03) en racks sin vínculo | `VariablesPageViewModel.cs:1157-1160`; V3 líneas 118-122, 164-173, 327-328, 359 y 425 | Declarar (a) en §4.5 y llevarlo a P-L02-19 y OV-06. Poner en L-06 y en §11 la tercera excepción. Hacer que L-07 remita a §4.2 y a L-03 |
| CD-L02-25 | MINOR | La autoridad de la etiqueta tiene huecos. (a) `LinkableFields` también lleva un «título» por `PropertyId`, así que hay dos fuentes del mismo título y P-L02-18 solo comprueba la cobertura. (b) La tabla dice sustituir «las tres que hay», pero el borrador tiene una cuarta lista en línea («Tolerancia horizontal» y «Holgura vertical»). Con ella se forman «… inválida.» y «…: La gobierna una variable de proyecto: en esta ventana es de solo lectura.», que deja de ser cierto. §4.1 conserva `Recompose` como K sin decir qué pasa con esos textos | `SelectiveDraftEditor.cs:961-962, 1225-1238`; `SelectiveDraftEditorGapTests.cs:537`; V3 líneas 57-58 y 107-109 | Que `LinkableFields` tome el título de `SelectiveLinkedPropertyLabels`, o que P-L02-18 exija que coincidan. Decir en §4.1 y en P-L02-21 si esa pareja y sus textos se conservan como defensa inalcanzable (K) o pasan a la tabla |
| CD-L02-26 | MINOR | Los no-objetivos de §1 omiten tres del contrato §3: el peralte del larguero (vínculos por celda), los otros sistemas (Dinámico, Push Back) y un motor de expresiones o registro de variables nuevos. Los no-objetivos son congelables, y la condición 8 toma el alcance del contrato | Contrato líneas 79-81; V3 líneas 37-44; `docs/ROADMAP.md:494` («Fuera: …») | Copiar esos tres no-objetivos en §1 |

## Ronda 4 (literal)

Mismo subagente de la ronda 3, retomado con su contexto y con las mismas reglas. Encargo: confirmar la incorporación de CD-L02-22..26 en la
V3 en `40984b50` (blob `34e4900e`) y la línea de Freeze propuesta. Fin 2026-12-10, sin escrituras. Respuesta final, sin cambios salvo
`&lt;`/`&gt;` del transporte, restituidos como `<`/`>`.

---

# I-74-L02 — COORDINATOR REVIEW — ronda 4 (Proposal V3, 40984b50)

Veredicto: **CHANGES REQUIRED**. No se puede congelar el blob `34e4900e`.
- **CD-L02-27 (MAJOR):** el escenario OV-08, nuevo, no se puede ejecutar como está escrito. Hay que corregirlo antes del Freeze, porque después sustituir un escenario OV exige una decisión del Owner (guía §7.2 y LIFECYCLE §8).
- **Condición 1 de la ronda 3:** CD-L02-22..26 entraron antes del Freeze, pero CD-L02-23 trae ese defecto.
- **Condición 2 de la ronda 3:** pendiente. R4 acordó `7c238174` y R5 confirma `34e4900e`; ninguno de los dos será el blob final después del arreglo, así que el Architect tiene que confirmar el blob corregido.
- **Resto del diff:** sin otros cambios materiales. Cambian la línea 3, las fuentes y §20. OV-04 pasa a un cambio de fuente pendiente, que es coherente con P-L02-10 y no retira el escenario.

| ID | Estado |
|---|---|
| CD-L02-22 | **CERRADO.** §11 tiene la fila de V5 §8 «Coherencia», con su ámbito: entrada de la tolerancia, relectura, catálogo exigido y guarda; sin cambio para los racks que solo tienen la holgura vertical o ninguna entrada; R3 sigue cubriendo las escrituras de la ventana |
| CD-L02-23 | **ABIERTO.** La forma mínima de la guía §7.2 queda cumplida en OV-01..08. OV-08 no es ejecutable (CD-L02-27) |
| CD-L02-24 | **CERRADO.** (a) §4.5 declara el cambio de la página Variables, y P-L02-19 (con RED de los dos rótulos) y OV-06 lo cubren. (b) L-06 lista las tres excepciones, y §11 tiene la fila de la página Variables. (c) L-07 remite a §§4.1, 4.2 y 4.5 |
| CD-L02-25 | **CERRADO.** (a) §2 dice que `LinkableFields` toma el título de la tabla única, y P-L02-18 lo comprueba. (b) **Se acepta la decisión.** Conservar `CheckHolgura` con sus textos como defensa (K) no cambia conducta, deja su pin intacto y no añade ninguna lista por propiedad. Pasarla a la tabla cambiaría textos en un camino que el ítem y el respaldo ya no alcanzan para la divergencia. Su rama «… inválida.» solo la alcanzaría un diseño cargado inválido, con el mismo texto de hoy |
| CD-L02-26 | **CERRADO.** §1 tiene los tres no-objetivos del contrato §3 |

| ID | Severidad | Hallazgo | Evidencia | Cambio pedido |
|---|---|---|---|---|
| CD-L02-27 | MAJOR | OV-08 pide un DWG «guardado con el DLL de la base» con la holgura vertical «por una fórmula que da 0», y espera que RACKEDITAR «abre igual que en la base». Con el DLL de la base no se puede producir ese DWG. La autoría rechaza cualquier fórmula que dé `<= 0`. Los cambios de variable que dejan un consumidor sin resolver se rechazan, tanto en el lote como en la ventana clásica. Una variable `<= 0` no se puede definir. Además, en la base RACKEDITAR no abre un rack con un vínculo roto, así que el resultado (c) también es falso. Un 0 así solo existe en registros históricos, como ya dice §4.4 | `LinkedPropertyExpressionAuthoring.cs:155-158, 175`; `ProjectVariablesBatch.cs:375, 488-494, 533`; `ProjectVariableMutationPreflight.cs:87, 236-252`; `RackSelectivoCommands.cs:77-82`; V3 línea 444 | Rehacer OV-08 con datos que se puedan producir en la base. La holgura horizontal vinculada desde RACKEDITAR a una variable y la vertical por una fórmula que da `> 0`. Resultados: (a) las dos holguras editables y vinculadas en la ventana; (b) un cambio que rompe un medio frente se rechaza; (c) RACKEDITAR abre y guarda sin tocar igual que en la base. El 0 histórico queda cubierto por P-L02-02 y P-L02-16 (a), y por OV-02 con datos nuevos. Si se quiere en OV, el escenario debe declarar un DWG preparado por la sesión con un registro histórico identificado, y que en la base RACKEDITAR no lo abre |

Línea de Freeze: la forma es correcta y sigue el precedente del Lote 01. Nombra el blob acordado y solo sustituye la línea 3, que el acuerdo debe enumerar literalmente (LIFECYCLE §6). Hay que actualizarla con el blob corregido y las rondas reales: la siguiente confirmación del Architect y la ronda 5 del Coordinador. Además, las decisiones §11 que cita deben existir en el commit de Freeze.

## Ronda 5 (literal)

Mismo subagente, retomado con su contexto y las mismas reglas. Encargo: confirmar CD-L02-23, 25 y 27 y el efecto de AR-L02-18 y 19 en
la V3 en `0a8045b2` (blob `ae6dd075`), y la línea de Freeze propuesta. Fin 2026-12-10, sin escrituras. Respuesta final, sin cambios.

---

# I-74-L02 — COORDINATOR REVIEW — ronda 5 (Proposal V3, 0a8045b2)

Veredicto: **ACCEPTED**. Se puede congelar el blob `ae6dd075` si el Architect lo acuerda en R6.
- **CD-L02-23, 25 y 27:** cerrados.
- **Cambios de R5 (AR-L02-18, AR-L02-19):** no reabren ninguna de mis condiciones.
- **Resto del diff:** no cambia nada más que sea material.
- **Condición 1:** cumplida.
- **Condición 2:** solo depende de que R6 acuerde este blob exacto. Como R6 decide también sobre AR-L02-17, el MAJOR del Architect que la disposición no atiende como él pidió, cualquier cambio de texto en R6 obliga a confirmar otra vez el blob nuevo.

| ID | Estado |
|---|---|
| CD-L02-23 | **CERRADO.** La forma mínima de la guía §7.2 está en OV-01..08. OV-08 ya se puede producir con el DLL de la base. OV-04 ahora repite el pendiente |
| CD-L02-25 | **CERRADO.** (a) Sin cambios desde la ronda 4. (b) Sigue aceptado. «Defensa de carga y de recomposición» es más exacto que «inalcanzable»: la divergencia es inalcanzable por ediciones admitidas, y «… inválida.» se alcanza al cargar, con el texto de hoy. Los textos y el pin quedan como K (P-L02-21). La fila CD-L02-25 de §20 conserva la redacción de la ronda 3, pero la fila AR-L02-18 que tiene debajo la actualiza; manda §4.1 |
| CD-L02-27 | **CERRADO.** OV-08 parte de una tolerancia vinculada desde RACKEDITAR y de una vertical `=HT+1`, que la base puede producir. Ejercita la fila «Coherencia» de §11 con datos legacy: (b) rechaza lo que la base aplicaba, y (c) guardar sin tocar no cambia. Sacar el 0 histórico de la matriz no retira ningún escenario acordado, porque nunca se acordó ni se congeló. Queda cubierto por P-L02-02 y P-L02-16 (a), con la base como control, y por OV-02 con datos nuevos |
| AR-L02-18 | Sin efecto en mis condiciones. Precisa §4.1 y P-L02-21, sin cambio de conducta |
| AR-L02-19 | Sin efecto en mis condiciones. OV-04 separa Escape, Descartar y cierre, y cada gesto tiene su propio pendiente; es coherente con P-L02-09 y P-L02-10 |
| Diff `34e4900e`→`ae6dd075` | Sin otro cambio material. Solo cambian la línea 3 (estado), las fuentes, §4.1, P-L02-21, OV-04, OV-08, la nota sobre el 0 histórico y §20 |
| Condición 1 (ronda 3) | **CUMPLIDA.** CD-L02-22..27 están en la V3 antes del Freeze |
| Condición 2 (ronda 3) | **PENDIENTE de R6.** El acuerdo debe nombrar commit `0a8045b2`, la ruta y el blob `ae6dd075` |

| ID | Severidad | Hallazgo | Evidencia | Cambio pedido |
|---|---|---|---|---|
| CD-L02-28 | OPTIONAL | La nota sobre el 0 histórico cita `ProjectVariableMutationPreflight.cs:424-426` como prueba de que la base rechaza propagar un cambio que deja fuera de dominio un vínculo sano. Esas líneas son de `UnlinkAllAndDelete`, no de la propagación. La afirmación es cierta, pero la cita no la sostiene | `ProjectVariableMutationPreflight.cs:334, 424-426` frente a `:238-246` (`ChangeDefinition`, `FirstFailedBinding`); `ProjectVariablesBatch.cs:488-494`; V3, nota tras la matriz OV | Si R6 obliga a otro blob, citar `:238-246` y `ProjectVariablesBatch.cs:488-494`. No impide congelar |
| CD-L02-29 | OPTIONAL | El resultado de OV-04, «el borrador vuelve a «Limpio»», solo se cumple si el rack estaba limpio al empezar, y el escenario no lo dice | V3, fila OV-04 | Si R6 obliga a otro blob, empezar OV-04 con «sobre un rack recién abierto («Limpio»)». No impide congelar |

Línea de Freeze: es correcta. Nombra el blob acordado `ae6dd075`, como el precedente del Lote 01, y solo sustituye la línea 3, que el acuerdo debe enumerar literalmente (LIFECYCLE §6). Exige que R6 acuerde ese blob exacto y que las decisiones §12 existan antes del commit de Freeze.

## Ronda 6 (literal)

Mismo subagente, retomado con su contexto y las mismas reglas. Encargo: confirmar que el diff `0a8045b2`→`1209468a` solo incorpora
AR-L02-20, CD-L02-28 y CD-L02-29, y que sus condiciones siguen cumplidas para el blob `4c7052b3`. Fin 2026-12-10, sin escrituras.
Respuesta final, sin cambios salvo `&gt;` del transporte, restituido como `>`.

---

# I-74-L02 — COORDINATOR REVIEW — ronda 6 (Proposal V3, 1209468a)

Veredicto: **ACCEPTED**. Se puede congelar el blob `4c7052b3` si el Architect lo acuerda en R7.

| ID | Estado |
|---|---|
| AR-L02-20 | **INCORPORADO.** El último gesto de OV-04 es pulsar «Cerrar el editor» (`SelectiveEditorView.xaml:214-216`). El botón sigue habilitado con texto pendiente, porque `CanClose => !_writing` (`SelectiveEditorViewModel.cs:848`). Así el resultado esperado, «el cierre pregunta», se puede observar |
| CD-L02-28 | **CERRADO.** La nota del 0 histórico cita ahora `ProjectVariableMutationPreflight.cs:238-246` y `ProjectVariablesBatch.cs:488-494`, que sostienen la afirmación |
| CD-L02-29 | **CERRADO.** OV-04 empieza «sobre un rack recién abierto («Limpio»)» |
| Diff `ae6dd075`→`4c7052b3` | Solo esos tres puntos, más el encabezado y dos filas nuevas de §20. La línea 3 no cambia. No hay nada más que sea material |
| Condición 1 (ronda 3) | **CUMPLIDA.** CD-L02-22..29 están incorporados antes del Freeze y todos cerrados |
| Condición 2 (ronda 3) | **PENDIENTE de R7.** El acuerdo debe nombrar el commit `1209468a`, la ruta `docs/initiatives/I-74-L02-proposal-v3.md` y el blob `4c7052b312185416a1d2a41e19906cab2ec1934a` |
| Condiciones 2, 3, 4, 6, 7 y 8 (decisiones §6) y X-L02-1 | **Siguen cumplidas.** El diff desde `7c238174` solo tocó la redacción, el Freeze delta, la matriz OV y la nota del 0 histórico, sin cambio de alcance ni de conducta |

| ID | Severidad | Hallazgo | Evidencia | Cambio pedido |
|---|---|---|---|---|

Línea de Freeze: es correcta. Nombra el blob acordado `4c7052b3` y solo sustituye la línea 3, que el acuerdo debe enumerar literalmente (LIFECYCLE §6). Exige que R7 acuerde ese blob exacto y que las decisiones §13 existan antes del commit de Freeze.
