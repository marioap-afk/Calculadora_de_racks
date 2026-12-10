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
