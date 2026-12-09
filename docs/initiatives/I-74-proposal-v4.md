# I-74 — Proposal V4 (Lote 01: peralte general de poste formado vinculable en Selectivo)

Estado: **PROPUESTA, no congelada.** Arquetipo **FOUNDATION EVOLUTION**. Base de producto `fb862336`.
- Sustituye completa a la [V3](I-74-proposal-v3.md) (blob `f678c3c3`). Delta frente a V3 y disposición por hallazgo de R3: §16.
- Fuentes:
  - [Discovery](I-74-discovery.md) y su [delta](I-74-discovery-delta.md);
  - [decisiones](../automation/decisions/I-74.md) §§3-8: CD-I74-01..10, Owner y Architect R1 a R3;
  - revisiones [R1](../automation/evidence/I-74-architect-r1.md), [R2](../automation/evidence/I-74-architect-r2.md) y [R3](../automation/evidence/I-74-architect-r3.md).
- Dos puntos de decisión del Coordinador, E-1 (§7.4) y X-1 (§7.6), no forman parte de esta Proposal: el Coordinador los dispone, la
  disposición queda en las decisiones y esta versión no cambia al registrarla. Si alguno no se acepta, vuelve a la Proposal como cambio
  material.
- Lo congelable es lo de LIFECYCLE §6. Nombres de helpers y archivos son orientativos, salvo donde una guarda de texto vigente los fija.

## 1. Alcance y no-objetivos

**Alcance.** Una propiedad vinculable nueva, `selective.postPeralte`, para el peralte general de un Selectivo **formado**.
- Authored: `SelectivePalletDesignDocument.PostPeralte`; efectivo: `SelectivePalletDesign.PostPeralte`.
- `VariableType.Length`, pulgadas, ámbito rack.
- En la ventana RackCad, para un rack ya insertado y abierto desde el dibujo:
  - se edita como literal, referencia `=Variable` o fórmula;
  - se ven la fuente, la expresión y el efectivo;
  - se desvincula.
- Los cambios de variable se propagan por los flujos vigentes, con la guarda de medios frentes.

**No-objetivos.** Los del mandato (decisiones §1), y además:
- funciones nuevas en el clásico o cambios en archivos `RackSelectiveWindow*`;
- corregir `PalletTolerance` (EXP-08);
- refresco automático o rebase semántico de borradores (CD-I74-07);
- vincular un rack no insertado (CD-I74-08);
- holguras editables en la ventana (siguen de solo lectura cuando están vinculadas);
- cambiar la escritura parcial M-28 de Actualizar e Insertar vista individuales;
- normalizar el mapa vacío `{}`;
- otra propiedad, ID23, cantidades enteras, reconstrucción topológica o motor nuevo.

## 2. Autoridades

| Dato | Autoridad única |
|---|---|
| Identidad de la propiedad | Una entrada del catálogo cerrado `SelectiveLinkedProperties`. El descriptor sigue mecánico y sin reglas |
| Efectivo del general | `SelectiveEffectiveDesignResolver` (I-47/I-49) |
| Peralte por poste | Sin cambio: `PostPeraltes[i] > 0` propio, o el general efectivo |
| Aplicabilidad (solo formado) | Regla pura del Selectivo `SelectiveFormedOnlyBinding` (§5.1), invocada en todos los caminos de §5.1 |
| Medio frente que cabe | `SelectiveSegmentFit`, a través de una sola guarda pura de Application (`SelectiveSplitFitGuard`), compartida por borrador y propagación |
| Vigencia de lo abierto | Observación de apertura (§6.1), producida por una única función `Observe` sobre `SelectiveEditorOpen` |
| Estado escrito | `LinkedPropertyReconciler` (puro) dentro de las fronteras vigentes |
| Compatibilidad del clásico | Regla de propiedad no declarada del reconciliador (§7) |

## 3. Persistencia

- **Sin schema ni DTO nuevos.**
  - El vínculo es una entrada de `PropertyValues` con el token.
  - Un vínculo promueve la línea de forma pegajosa (`ResolveWriteVersion(…, true)`): 1.x con vínculo pasa a 2.0.
  - Quitar el último vínculo deja la línea en 2.x.
  - 3.x es pegajosa aunque el rack vuelva a formado (ADR-0054 D1).
- **Carrier aislado.** `WithDesign` devuelve un documento independiente del de entrada:
  - mapa nuevo, con el mismo comparador y orden;
  - entradas nuevas con su `ExtensionData` copiado; la `Expression` es inmutable y se comparte;
  - `ExtensionData` raíz copiado;
  - para **cada descriptor del catálogo** con entrada presente (por presencia, no por interpretabilidad), conserva el literal authored de entrada.
- **Reconciliación pura.**
  - Primero acredita el registro. Después, y antes de `WithDesign` y de aplicar ningún final, evalúa la regla §5.1 sobre el documento
    **entrante** (sitio 6). Un entrante incompatible (H-1) se rechaza con `IncompatibleHeaderConstruction`, sin documento, sea cual sea el
    final del peralte (literal, el mismo vínculo, otro o ninguno). La salida se vuelve a comprobar al resolver (sitio 1).
  - `Reconcile` no modifica nada alcanzable desde su entrada, ni con éxito ni con rechazo.
  - `PlanSelectiveApply.Saved` es el documento tal como se leyó.
  - Una entrada con la misma fuente final (`LinkedPropertySource.Equals`) se conserva tal cual, con su `ExtensionData`. Una fuente distinta la sustituye. Un final literal la quita. Una propiedad sin final queda intacta.
- **Desconocidos.**
  - Se preservan sin interpretar: campos desconocidos de la raíz y de una entrada `projectVariable` admitida, y un minor mayor de la misma línea.
  - Se rechazan al leer: los casos vigentes de `SelectivePalletDesignStore`.
  - Se admiten al leer y fallan cerrado al resolver: token desconocido (`UnknownPropertyId`, que es como falla un build anterior a I-74) y entrada nula.
- **Artefactos derivados, por canal** (la biblioteca es solo literal, I-47 G15; `SelectiveLibraryExport.FromEffective` quita el mapa):
  - Ventana, «Guardar en biblioteca»: el literal exportado es el efectivo completo `e` del borrador (`SnapshotForWrite().Design`).
  - Clásico, «Guardar en biblioteca»: reconstruye el diseño desde su casilla (`BuildDesign` → `FromEffective`) y el artefacto lleva `R(e)`, no el efectivo exacto que exige ADR-0043 D11 (P24.9). Corregirlo exige tocar archivos del clásico, que CD-I74-01 excluye. Es la excepción **X-1** (§7.6), acotada a ese canal y a esa propiedad, y pendiente de la disposición del Coordinador.
  - Ventana, «Duplicar» del borrador: nace sin vínculo y con el literal `e` (CD-I74-08).
  - RACKDUPLICAR, RACKLAYOUT e Insertar vista: conservan token, fuente y literal (no son artefactos derivados).
  - `SelectiveLibraryExport.Materialize` no tiene llamadores de producción y no cambia.
- **Consecuencias, demostradas en P-19/P-27a:** la holgura vertical no cambia. La horizontal da el mismo documento final, porque los dos editores la declaran y `Apply` escribe `CommittedLiteral`.

## 4. Comportamiento observable

**Ventana, rack existente abierto desde el dibujo.**
- «Lo esencial › Peralte del poste» es un editor vinculable. Lo componen `LinkedPropertyEditor`, sin cambios, y `LinkedPropertyEditSession`, que es la única autoridad de edición y vive en el ViewModel.
- Opciones y contexto salen de una sola acreditación, `LinkedPropertyOptions.ForProperty(selective.postPeralte, registro)`, que viaja en `SelectiveDesignRead`.
- **Confirmaciones:**
  - Enter, con literal, referencia o fórmula. Un número con Enter sobre una fuente es una edición literal explícita.
  - Pérdida de foco con un literal sobre un literal. Perder el foco nunca cambia la fuente.
  - Elegir una referencia en la lista.
  - Desvincular. Con un vínculo sano materializa el **efectivo completo**; con un vínculo roto se rechaza y remite a la reparación.
  - Escape cancela.
  - **Ninguna frontera de escritura confirma.**
- Sintaxis numérica del editor vinculable: punto decimal invariante, la misma de la sesión que ya usan las holguras del clásico. Está documentada y el adaptador traduce el mensaje («usa punto decimal»).
- **Admisión.** Se evalúa en `CommitState`, exactamente una vez por cada confirmación que llega ahí: Enter, pérdida de foco con literal, `TrySelect`, `TryUnlink` y `ApplyStaged`.
  - Llama a un método atómico del borrador, que comprueba `> 0` y finito, formado, y la guarda de medios frentes.
  - No la consultan Escape ni los dos no-ops vigentes: Enter sin borrador y `TrySelect` de la referencia ya comprometida.
  - Si rechaza, la confirmación devuelve false con el motivo y no cambia nada: fuente, literal, diseño, sistema y estado siguen juntos. El texto queda vivo y el control emite `Refused`.
- **Texto vivo.** Con admisión, todo texto sin confirmar (`Session.IsDirty`) es pendiente, sea válido o no y cambie o no la fuente.
  - `TryStage` devuelve `Blocked`, nunca `Ready`, con «Confirma el valor con Enter o cancélalo con Escape», o con el motivo vigente si el texto no se puede interpretar. Por tanto `ApplyStaged` nunca compromete nada en la ventana. Así las fronteras siguen siendo predicados puros y Actualizar todo sigue siendo todo o nada.
  - El pendiente:
    - bloquea Actualizar, Insertar vista, Actualizar todo y el cambio de tipo de cabecera, con «Peralte del poste: » + el error de `TryStage`;
    - cuenta para «Modificado» (§6.2) y habilita Descartar, que lo descarta;
    - hace que el cierre del editor pregunte, y veta el cierre del dibujo.
  - Escape restaura el texto comprometido y retira el pendiente sin consultar la admisión.
  - El ítem recalcula «Modificado» en cada pulsación, en Escape y en cada confirmación. La vista le reenvía el cambio de texto del control.
- **Sesión sin admisión (el clásico): sin cambios.** `TryStage` devuelve `Ready` para literal sobre literal, y la fase 2 lo compromete con `ApplyStaged`.
- Mientras gobierna una fuente, «Aplicar a todos» y `SetRackPostPeralte` no escriben y dicen por qué. `Recompose` falla cerrado si un vínculo y `PostPeralte` divergen.
- «Modificado» cuenta también los cambios de fuente o de literal comprometido sin cambio geométrico (§6.2).
- Nada escribe el DWG hasta Actualizar, Insertar vista o Actualizar todo.

**Ventana, rack nuevo, «Duplicar» del borrador o plantilla de biblioteca.**
- Solo literal, con el texto «Se vincula una vez insertado el rack».
- Tras la primera inserción, el mismo editor sigue solo literal y dice «Para vincularlo, ciérralo y vuelve a abrirlo». El tipo del campo es fijo durante la vida del ViewModel (regla de I-73).
- Una plantilla de biblioteca que traiga el peralte vinculado abre con el literal guardado y con un aviso propio. El aviso de holguras no cambia.
- Una semilla estructural con la entrada del peralte no abre como borrador: «No se pudo abrir el diseño como borrador: » + el motivo de §5.1 (sitio 7).

**Ventana, rack estructural.**
- El campo es de solo lectura: «Lo da el poste seleccionado».
- Cambiar a estructural con el peralte vinculado se rechaza por `SelectiveDraftEditor.ChangeHeaderType`, sin tocar la memoria de tipos, y pide desvincular primero.
- El ítem del peralte no cambia de tipo entre modos.

**Clásico (RACKEDITAR), sin tocar sus archivos (CD-I74-01).**
- Abre un rack con el peralte vinculado mostrando el efectivo con tres decimales.
- Guardar sin tocar la caja conserva el vínculo y el literal, y **dibuja el efectivo completo** (§7.3).
- Lo demás se edita igual que hoy.
- Cambiar la caja a un valor incompatible rechaza la escritura entera, con un motivo que remite a la ventana.
- El clásico no crea, cambia ni quita el vínculo del peralte.
- Excepción E-1 (§7.4).

**Propagación** (página Variables, RACKVARIABLESAPLICAR, Actualizar todo y la ventana clásica de variables).
- Un cambio que mueve el general efectivo de un rack y deja sin caber un medio frente que cabía rechaza **toda** la mutación.
- El diagnóstico nombra el rack y el frente. No se escriben ni variables ni vistas.
- En Actualizar todo, «Variables» queda `Failed` y el resto «No aplicado» (rollback).

**Escrituras individuales (M-28, sin cambio en lo que se escribe).**
- Actualizar individual redibuja vista por vista y puede escribir solo algunas hermanas y responder Written. Es lo vigente y lo declara esta Proposal.
- En Insertar vista, el redibujo de las hermanas es atómico y solo la colocación de las vistas nuevas es parcial (§6.3).
- Sin confirmación vinculada no se renuevan la base, el destino de Descartar ni la observación, y el borrador queda «Modificado» con aviso (§6.3). Las hermanas divergentes siguen bloqueando la lectura y la escritura siguientes.
- Actualizar todo es todo o nada (B-1).

## 5. Semántica de fallo

Todas las filas son fail-closed y visibles, y ninguna deja nada parcial salvo M-28 (§4).

| Caso | Dónde | Resultado |
|---|---|---|
| Efectivo `<= 0`, no finito, variable ausente, tipo incompatible, ciclo, dependencia fallida, expresión inválida, `Rack.*` | Inspección y resolvedor de I-49; admisión de la sesión | Sin resolución ni escritura, con los códigos vigentes |
| Estructural con vínculo del peralte | `SelectiveFormedOnlyBinding` (§5.1), siete sitios | `IncompatibleHeaderConstruction` (resolvedor y reconciliador) / `Deny` / `Blocked` / `Failure` / transición rechazada / borrador que no abre, según el camino |
| Medio frente que cabía y deja de caber | `SelectiveSplitFitGuard` (admisión del borrador, R3 de `PlanSelectiveApply` y commit) | Rechazo total; los defectos previos no cuentan |
| Edición incompatible de una propiedad vinculada no declarada | Reconciliador (§7) | Rechazo tipado, sin documento |
| Observación ausente, rebound o revalued | `PlanSelectiveApply` (§6.1) | Rechazo sin escritura |
| Plan de variables desactualizado (authored base, efectivos o ajuste distintos del candidato) | `RegistryCommit.Prepare` (§8) | `Aborted` sin escritura |
| Anterior irresoluble de un rack no reparable, o con `A₀` irresoluble | `RegistryCommit.Prepare` (§8) | `Aborted` con el rack y remisión a la reparación |
| Recuperación (D18) que deja sin caber un medio frente que cabía con `A₀` | `RegistryCommit.Prepare` (§8) | `Aborted` con `PropagationRefusal`; la reparación sigue disponible |
| Borrador que ya no coincide con lo que se dibujaría | R3 de `PlanSelectiveApply` (§6.1) | Rechazo sin escritura |
| Catálogo nulo o vacío con la guarda disparada o con racks en ámbito | R3 y `RegistryCommit.Prepare` | Rechazo / `Aborted`: falla cerrado, nunca acepta en falso |
| Pendiente sin confirmar | ViewModel | Bloqueo con el texto de la sesión |

`Rack.*` sigue sin admitirse (ADR-0049). Ningún caso usa cero, el último valor válido ni el literal congelado como éxito. Hay una excepción, anunciada: la semilla literal de una plantilla de biblioteca con aviso.

### 5.1 Regla «vinculable solo en formado» (Q-A1)

**Definición.**
- `SelectiveFormedOnlyBinding.Refusal(document)` es incompatible si `HeaderConstruction == StructuralBolted` (la ausencia cuenta como formado) **y** el documento tiene una entrada de `selective.postPeralte` (por presencia).
- No usa `CarriesStructuralCabeceras()` ni la línea de schema: un 3.x con `Formed` explícito es compatible.
- Su forma para el borrador es `Refusal(FrameConstruction, linked)`.
- Es una función pura, del Selectivo y sin registro. Ningún otro archivo repite el predicado.

**Precedencia.** La aplicabilidad se evalúa antes de inspeccionar, retirar, resolver o proyectar con `ToDomain()` ningún vínculo, siempre sobre el documento **entrante**. Donde hay registro, su acreditación va primero. Así los siete sitios deciden igual y con el mismo motivo.

**Invocación.**
1. `ResolveWith`, tras `ToDomain()` → `SelectiveEffectiveOutcome.IncompatibleHeaderConstruction`, con propiedad, motivo que nombra el rack y variable persistida. Lo heredan la apertura, `PlanSelectiveApply`, la comprobación de salida de la reconciliación, el preflight, el lote, las métricas, el BOM y la proyección.
2. `RackOutputVerdict.EvaluateStructural`, después de la comprobación de catálogo y de la lectura, y antes de producir → `Deny(motivo)`.
   - `HandlerBlockedReason` bloquea.
   - El catálogo ausente, el diseño ilegible y los errores ajenos conservan su tratamiento.
3. `SelectiveLinkedPropertyKernel.Assess` → `Blocked` con el motivo.
   - La reparación no se ofrece ni se ejecuta; `RepairBrokenRack` ya bloquea en ese estado.
   - La vista previa deja de ofrecer un lote imposible.
4. `SelectiveAuthoredRestamp` → `RestampResult.Failure("No se crea la copia: …")`.
   - RACKDUPLICAR aborta en el ensayo, antes del punto base.
   - RACKLAYOUT aborta su transacción.
5. `SelectiveDraftEditor.ChangeHeaderType` rechaza la transición.
6. `LinkedPropertyReconciler.Reconcile`, sobre el documento entrante, después de acreditar el registro y antes de `WithDesign` y de los
   finales → `LinkedPropertyReconcileOutcome.IncompatibleHeaderConstruction`. Es necesario porque un final literal retira la entrada antes
   de resolver, y el sitio 1 ya no la vería.
   - Controles compatibles:
     - un formado vinculado que se desvincula y pasa a estructural en la misma escritura;
     - un estructural sin entrada que pasa a formado y se vincula.
   - Un diseño editado estructural con final vinculado lo rechaza el sitio 1 sobre la salida (P-16).
7. `CreateSelectiveDraft` (UI), sobre la semilla y la edición, antes de cualquier `ToDomain()` y de crear el editor.
   - El borrador no abre; el texto es el de §4.
   - La UI pasa el documento a la regla y no nombra el mapa (`ProjectVariablesConformanceTests`).
   - Es defensa en profundidad: `RackProjectStore.Load` ya rechaza todo estructural, y Duplicar siembra documentos sin vínculos.
     Sigue siendo alcanzable con `OpenAsNewDraft(RackCadDraftSeed.FromProject(…))`.

**H-1, estado terminal declarado.**
- Un estructural con el vínculo sano no puede desvincularse ni repararse en la app.
- Bloquea los cambios de su variable, como los fatales vigentes.
- Solo se alcanza editando fuera de RackCad; todos los escritores de la app lo rechazan. Se sale borrando el rack o deshaciendo.
- Se registra en `ideas-futuras.md`.

## 6. Ventana: observación, «Modificado» y confirmación (CR-01..03)

### 6.1 Observación de apertura y concurrencia

**Qué es.** `SelectiveOpeningObservation` es inmutable en profundidad. Por cada propiedad del catálogo guarda:
- `State`: la fuente por identidad (`VariableId` o árbol `BoundExpression`) y el literal authored;
- `Effective`: `descriptor.ReadEffective(open.Design)`, con el double completo.

No contiene nombres, texto ni dependencias. Un renombre con el mismo `VariableId` no da conflicto.

**Producción.**
- Una única función pura, `Observe(SelectiveEditorOpenResult)`.
- Se aplica a la apertura (`AnswerForSelectiveOpen`), al dibujo releído (`PlanSelectiveApply`) y a la relectura que confirma una escritura (§6.3).
- Nunca se deriva del estado del borrador, porque `LoadState` normaliza el estructural.

**Transporte.** `SelectiveDesignRead.Opening` → borrador (privado) → `SelectiveDraftSnapshot.Opening` → `SelectiveDoorWrite.Opening`. Va como último miembro opcional. El puerto la conserva con `with`, sin tocarlo.

**Comprobación en `PlanSelectiveApply`.** Una propiedad es **pertinente** si su fuente no es literal en la apertura, en el dibujo actual o en el final.
- **R0.** Se rechaza una escritura de un rack existente sin observación o sin la entrada pertinente. Un rack nuevo no tiene observación y solo admite finales literales; `PlanNewRack` ya lo hace y su texto pasa a ser neutro.
- **R1, dibujo.**
  - Para cada pertinente, `obs.State ≠ now.State` es rebound. Sustituye a la comparación «dibujo ≠ final», que hoy rechaza toda desvinculación.
  - Con el estado igual, `obs.Effective ≠ now.Effective` es revalued.
  - R1 se aplica aunque el final sea literal o tenga otra fuente: desvincular con conflicto concurrente (P-29), cambio de la dependencia antigua al sustituir una expresión, y el literal de apertura que se congelará al crear un vínculo (P-22.3).
- **R2, registro vigente.** Se mantiene lo vigente:
  - `Reconcile(saved, design, finals, registry)` debe tener éxito, lo que vuelve a acreditar las fuentes finales y todo su cierre de dependencias;
  - el efectivo reconciliado de cada final no literal debe ser igual al del borrador.
  - Cubre el vínculo creado en el borrador, la sustitución de expresión y el cambio concurrente de una dependencia nueva (P-28).
- **R3, aptitud (I-05).** Se evalúa después de `revalued` y solo si «el peralte del poste» es pertinente.
  - Anterior: `open.Design`, el dibujo releído y resuelto con el registro releído. Candidato acreditado: `reconciled.Effective`. Dibujado: `write.System`, o el sistema re-derivado según §7.3 cuando aplica.
  - Disparo: `open.Design.PostPeralte ≠ reconciled.Effective.PostPeralte`, comparación exacta. Sin disparo no se consulta el catálogo.
  - Con disparo se usa la guarda de §8 con el catálogo de producto. Llega como último parámetro opcional, `PlanSelectiveApply(…, RackCatalog catalog = null)`, desde los cuatro llamadores vigentes: RACKSELECTIVOAPLICAR, RACKSELECTIVOINSERTAR (Insertar vista), y Actualizar todo antes y dentro de la transacción. Todos pasan el catálogo que el Plugin carga para dibujar. No hay comando, puerto, DTO ni transacción nuevos.
    - Con un catálogo nulo o vacío, se rechaza.
    - Si no se cumple `SameFit(Fit(write.System), Fit(Resolve(reconciled.Effective)))`, se rechaza: el borrador no coincide con lo que se dibujaría.
    - Si `Broken(Fit(anterior), Fit(write.System))` no está vacío, se rechaza con los frentes: `PeralteRefusal`, «No se escribió nada.» y el `ReopenText` vigente.
  - `revalued` acredita la vigencia del efectivo, no la aptitud. R3 cubre el borrador compuesto cuando cabía y escrito cuando el dibujo o la variable ya no lo permiten.
  - Con fuente literal en la apertura, el dibujo y el final, R3 no se evalúa: la edición literal ya está protegida por la admisión del borrador.
- **Orden:** R0; rebound de R1; reconciliación; un único mensaje con la unión de los revalued; R3. Los textos vigentes no cambian. La etiqueta del peralte es «el peralte del poste», nunca el token.
- **Exactitud.** Todas las comparaciones son exactas: la misma función pura con la misma entrada da los mismos bits. Las propiedades no pertinentes no se comparan; gana el último que escribe, como hoy. No hay concurrencia general del workspace.
- **Actualizar todo.**
  - Cada borrador lleva su observación. Se planifica antes y después de escribir Variables, con el registro releído.
  - La comprobación de Q-02 sigue igual.
  - Atomicidad intacta.

### 6.2 «Modificado» (CR-01)

**Qué cuenta.** «Modificado» se cumple si (JSON efectivo, nombre, firma canónica de los estados finales) difiere de la base confirmada, o si hay algo pendiente. La firma canónica es el mapa `PropertyId → LinkedPropertyEditState` (fuente por identidad y literal comprometido) de `FinalStatesFor`, comparado con `Equals`. Lo pendiente es:
- tramos;
- cabecera;
- Propiedades;
- el texto vivo de la sesión vinculable (`Session.IsDirty`, §4). Con admisión equivale a `TryStage() == Blocked`.

**Base.** Es la firma propia del borrador recompuesto, no la leída, para que la normalización no lo marque al abrir. Se toma al abrir, al Descartar y en cada escritura confirmada.

**Efecto.** El borrador modificado:
- habilita Actualizar y Descartar;
- entra en Actualizar todo;
- veta el cierre del dibujo;
- hace que «Descartar el borrador» y «Editar aquí» pregunten.

**`FinalStatesFor` por descriptor.** El literal de cada propiedad no vinculada se lee del diseño, de modo que una edición literal del peralte llega al documento (I-12).

**`RestoreLastValid`** restaura también los estados vinculados de la última recomposición válida.

**Duplicar.** La copia nace sin vínculos; la copia de un original con solo cambios paramétricos nace limpia. Es lo declarado por CD-I74-08.

### 6.3 Confirmación y renovación (CR-03)

**Regla.** Que las hermanas coincidan no confirma una escritura. La ventana renueva **juntas**, y solo con una **confirmación vinculada**, tres cosas:
- la base de «Modificado»;
- el destino de Descartar: diseño efectivo, nombre, estados y nombres de variables;
- la observación.

Sin confirmación vinculada no renueva ninguna.

**Portador.** `RackDesignWritten.Confirmed`, de tipo `SelectiveDesignRead`, como último miembro opcional.
- Es la salida de `AnswerForSelectiveOpen` sobre la relectura, con su `Opening = Observe(…)`.
- No hay DTO, comando, transacción ni puerto nuevos. La puerta y las envolturas de propiedades la conservan con `with` (`RackCadRackDoorPort*` no cambia).
- Una respuesta de Actualizar todo que no escribe se construye sin ella.

**Autoridad: una regla pura, `RackDoorRules.ConfirmSelectiveWrite(requestId, rackId, persistedJson, redrawConfirmed, after, registry)`.** Devuelve la lectura solo si se cumplen las cuatro condiciones; si no, devuelve null.
1. **`redrawConfirmed`**, medido por la mitad y no inferido:
   - Actualizar: B-1 (`UpdateAllVerification.AfterRackWrite`) con los recuentos de la mitad. Written sigue siendo M-28.
   - Insertar vista: el redibujo de hermanas fue `Committed`, o se aplicó la mutación de `DeferToFirstPlacement`.
   - Actualizar todo: B-1 dentro de la transacción.
2. **Relectura.** `after` son todas las vistas de la identidad, releídas después de la última escritura del comando, propiedades incluidas. `SelectiveAuthoredAuthority.Resolve` da una autoridad única, también con una sola vista. `RackSiblingDesigns.Compare` no basta, porque con una vista no lee.
3. **Vínculo con lo persistido.** `IsSameAuthority([autoridad releída, Deserialize(persistedJson)])`.
   - `persistedJson` es la cadena que serializó la mitad, entregada por un parámetro opcional final de informe.
   - Se compara con lo deserializado y no con el objeto previo, porque `Serialize` estampa `SchemaVersion`.
   - El adaptador no reconcilia ni serializa.
   - Una relectura coherente del documento anterior no se vincula.
4. **Apertura.** `AnswerForSelectiveOpen(json releído, registry).Opens`, con el registro con el que reconcilió la mitad. En Actualizar todo es el releído tras Variables, dentro de la transacción.

**Primera inserción: `ConfirmSelectiveInsertion(requestId, rackId, after, registry)`.**
- El vínculo es la identidad fresca: `PlanNewRack` exigió cero vistas antes.
- Exige al menos una vista colocada, autoridad única, apertura y todos los estados literales.
- El registro se lee después del despacho.

**Insertar vista.**
- El redibujo de las hermanas es atómico: una sola transacción, antes de colocar. Si falla, la mitad devuelve -1 y no se coloca nada.
- La colocación de las vistas nuevas es parcial: k de N, una transacción por vista, cancelable. Es M-28 y solo para la colocación.
- k no decide la renovación. Con redibujo confirmado y relectura vinculada se renueva con cualquier k de 0 a N.
- El adaptador deja de inferir «redibujadas» como `blocks.Count - erased` y usa el redibujo medido. Sin redibujo confirmado, la respuesta es No escrita con el texto vigente de `AnswerForInsert`. Lo que se escribe no cambia.

**Editor: `MarkWritten(message, json, name, confirmed)`**, solo para la respuesta correlacionada (número, sesión y rack vigentes).
- **Con `confirmed`** (abre y tiene el mismo RackId):
  - la confirmación vigente pasa a ser `confirmed`;
  - la base es la firma del borrador en ese instante (JSON, nombre y firma de estados). El bloqueo de escritura garantiza que es la enviada, y la condición 3, que lo persistido es su reconciliación. Base y confirmación salen de la misma petición;
  - se limpia el aviso de cambio del dibujo.
- **Written sin `confirmed`:** no renueva nada. El editor sigue «Modificado» frente a la confirmación anterior y dice «AutoCAD escribió el rack, pero no se pudo confirmar cómo quedó; ciérralo y vuelve a abrirlo antes de seguir». Es M-03, declarado: hoy una escritura parcial deja el editor «Limpio».
- **No escrita, tardía, de otro número o rack, o tras «Dejar de esperar»:** no renueva nada.

**Descartar** hace `LoadFrom` de la confirmación vigente (`EffectiveDesign()`, estados, nombre y nombres de variables) y toma la base: equivale a reabrir en ese instante. `TakeDesignAsEdit` usa sus estados. Desaparece `_openedStates`, y `SentJson`/`SentName` dejan de ser destino de Descartar. Al abrir, la confirmación vigente es la lectura de apertura.

**Primera inserción en el editor: `MarkInserted(name, confirmed)`**, solo para la respuesta correlacionada y Written. Sigue la misma regla que `MarkWritten`: base, Descartar y observación se renuevan juntas o ninguna.
- **Siempre**, con o sin `confirmed`, reconoce la colocación: el borrador deja de ser nuevo (`IsNewRack` falso), así que no se vuelve a insertar, y «Nuevo» vuelve a mostrar los sistemas.
- **Con `confirmed`**, de `ConfirmSelectiveInsertion`: el nombre del borrador, si no tenía, pasa a `Confirmed.Name` (el automático de I-60). La confirmación vigente pasa a ser `confirmed`, y la base es la firma del borrador con ese nombre. La escritura siguiente lleva `Confirmed.Opening`, con lo que R0 se cumple.
- **Sin `confirmed`:**
  - no cambian el nombre del borrador, ni su base (tampoco `_baselineName`), ni el destino de Descartar, que sigue siendo el borrador nuevo de antes de insertar;
  - el editor sigue «Modificado» y dice «AutoCAD colocó el rack, pero no se pudo confirmar cómo quedó; ciérralo y vuelve a abrirlo antes de seguir»;
  - la escritura siguiente no tiene observación, y R0 la rechaza con ese mismo texto de reabrir.

  Hoy `MarkInserted` asigna el nombre automático también a la base y recalcula «Modificado», así que el editor queda «Limpio». Es un cambio M-03 declarado y solo del Selectivo: los demás sistemas no cambian.

| Caso | `Confirmed` | Resultado |
|---|---|---|
| Actualizar completo | vinculada | renueva |
| Actualizar parcial (M-28) | nula (vistas divergentes) | conserva; «Modificado» con aviso |
| Relectura coherente del documento anterior | nula (distinta de lo persistido) | conserva |
| Relectura que no abre | nula | conserva, con aviso |
| Actualizar todo `Applied` | vinculada en la transacción | renueva |
| Actualizar todo con otro resultado, o pasada descartada | nula | conserva |
| Insertar vista con redibujo confirmado (k = 0..N) | vinculada | renueva |
| Insertar vista sin redibujo confirmado o con redibujo descartado | nula; No escrita | conserva |
| Primera inserción confirmada | literal, con el nombre del dibujo | reconoce la colocación y renueva; R0 satisfecho |
| Primera inserción Written sin `Confirmed` | nula | reconoce la colocación; conserva nombre, base y Descartar; «Modificado» con aviso; R0 exige reabrir |
| Tardía, de otro número o rechazada | ignorada | conserva |
| Descartar tras una segunda edición | — | vuelve a la última confirmación, no a la apertura |

## 7. Compatibilidad del clásico (CD-I74-01, AR-I74-06, Q-A4)

1. **Declaración.**
   - Un editor declara una propiedad si su clave figura en los estados finales que entrega.
   - El clásico declara exactamente las dos holguras; su mapa de editores es fijo.
   - La ventana declara todo el catálogo; es un invariante con prueba.
   - Δ-1 se corrige: `BindingIntent` está muerto. El clásico vincula sus holguras por sus estados finales y el reconciliador.
2. **Propiedad vinculada no declarada.** Se comprueba tras aplicar lo declarado y resolver. Con `e` el efectivo reconciliado y `v` el valor
   del diseño editado:
   - **Regla general**, para cualquier propiedad del catálogo, actual o futura: compatible solo si `v == e` exacto.
   - **Contrato con nombre, cerrado a una sola entrada:** para `selective.postPeralte`, y solo para él, también es compatible `v == R(e)`.
     `R` es el contrato de **la casilla del peralte del clásico**: formatea `"0.###"` invariante y lee con `LocalizedNumberParser`, igual en
     cualquier cultura (P-39). Es una tabla de una entrada indexada por propiedad, no una consecuencia de «no declarada». Una propiedad futura
     que un editor no declare usa solo la regla general, salvo que su propia Proposal añada otra entrada.
   - Igualdad exacta, sin tolerancia.
   - Compatible: fuente y literal intactos, efectivo `e`.
   - Cualquier otro `v` da un rechazo tipado de la escritura entera.
   - `R` no existe en el resolvedor, la inspección, el preflight, el ejecutor, la guarda, `PlanSelectiveApply` ni la ventana. Nunca se
     persiste ni se dibuja.
   - Censo: el único editor que no declara `selective.postPeralte` es el clásico. Una guarda de texto enumera los llamadores de
     producción de `Reconcile` y su conjunto declarado (P-45).
3. **Frontera de escritura compartida.**
   - El sistema que se dibuja sigue al efectivo reconciliado. Si este difiere del diseño editado en alguna propiedad del catálogo, el sistema se re-deriva desde `reconciled.Effective` con `SelectiveGeometryResolver`. Si no difiere, se dibuja el sistema del editor y los caminos actuales no cambian. Si no se puede re-derivar, se rechaza sin escribir.
   - El cambio vive en las dos mitades compartidas de `RackSelectivoCommands` (`InsertSelectiveViews`, `ApplySelectiveEdit`), que también usan la ventana y Actualizar todo. No toca la superficie de ningún comando ni del clásico.
   - El dibujo y el BOM salen del mismo efectivo (P-37). Se observa en las dos mitades: Actualizar (`ApplySelectiveEdit`) e Insertar
     (`InsertSelectiveViews`), cada una con el peralte vinculado a un `e ≠ R(e)` y una edición legítima de otro campo.
4. **E-1, punto de decisión del Coordinador, anterior al acuerdo de la versión que se congele.**
   - Si `0 < e` y `format(e, "0.###") = "0"` (menos de 0.0005 in, unos 0.013 mm), la caja del clásico muestra «0».
   - El clásico rechaza con su validación propia antes de reconciliar («Peralte de poste inválido.»): no escribe nada, y el vínculo y el
     literal se conservan.
   - Para ese rack, el clásico no puede guardar ni editar otras propiedades. Se edita en la ventana.
   - No lleva código. Es la única excepción a «guardar sin tocar» y a «edición legítima de otras propiedades» de CD-I74-01.
   - La disposición del Coordinador consta en las decisiones antes del acuerdo. Esta Proposal no cambia al registrarla. Si el Coordinador
     no la acepta, vuelve a la Proposal como cambio material.
5. **Límite S-02 declarado: personalizar una cabecera desde el clásico.** El configurador se siembra con `R(e)`, el valor de la casilla
   (`RackSelectiveWindow.xaml.cs:1219-1220`). El sistema del clásico se construye también desde su casilla (`RunRecompute` → `BuildSystem`),
   así que el planificador de lotes ve el valor sembrado igual al general (`SelectiveHeaderBatchPlanner.cs:167`, tolerancia 1e-6). Por
   tanto el poste sigue heredando y no se escribe `PostPeraltes[i]`. Al escribir, el sistema se re-deriva del efectivo `e` (§7.3), y P-47
   lo caracteriza. La exportación a biblioteca no es S-02: es X-1.
6. **X-1, punto de decisión del Coordinador (M-08 sobre ADR-0043 D11), anterior al acuerdo de la versión que se congele.**
   - D11 (P24.9): «La exportación a biblioteca materializa el efectivo evaluado exacto».
   - Excepción: en el canal «Guardar en biblioteca» del clásico, y solo para `selective.postPeralte`, el literal del artefacto es `R(e)`.
     La diferencia es como mucho 0.0005 in y existe solo si `e` tiene más de tres decimales.
   - Los demás canales y propiedades cumplen D11 sin cambio: la biblioteca de la ventana exporta `e` (P-44).
   - Motivo: el clásico construye el diseño desde su casilla y no tiene acceso al efectivo; corregirlo exige cambiar archivos del clásico,
     excluido por CD-I74-01 (Owner).
   - No lleva código. P-44 caracteriza el literal exacto del artefacto de cada canal.
   - Si el Coordinador no la acepta, vuelve a la Proposal como cambio material.

## 8. Propagación y guarda de medios frentes (CR-05, Q-A2)

**Caminos reales** (corrige DC-04 y el §4 de V1):
- La página Variables, RACKVARIABLESAPLICAR y Actualizar todo planifican con `ProjectVariablesBatch.Plan`.
- `ChangeDefinition` solo sirve a la ventana clásica de variables (RACKMENU).
- Vincular y desvincular desde el clásico y la reparación individual producen planes `None`.
- Todos ejecutan en `ProjectVariableMutationExecutor`: PREPARE (geometría desde `EffectiveOutput` con el catálogo de producto que carga allí; importación), y después una transacción con relectura → `RegistryCommit.Prepare` → `TryWrite` → vistas → Commit.

**Guarda.** `SelectiveSplitFitGuard` es pura, está en `VentanaRackCad`, trabaja sobre `SelectiveSegmentFit` y no muta sus entradas.
- `Fit(system, catalog)`: para cada frente con dos o más tramos, en cada fondo, la clave (fondo, frente) da los tramos tal como están (longitud, cargado) y el `SelectiveSegmentFitResult` de `OfSegments`.
- `NotFitting(fit)`: las claves que no caben. `Broken(antes, después)`: las de `NotFitting(después)` que no están en `NotFitting(antes)`. Los defectos previos no cuentan.
- `SameFit(a, b)`: mismas claves y, por clave, tramos y resultado exactamente iguales. El ajuste depende de `BeamLength` (overrides incluidos), del `troquelX` del poste y de su peralte, del `inicioX` del larguero que gobierna y de los tramos; la holgura vertical no entra.
- Textos: `PeralteRefusal` (borrador, sin cambio), `PropagationRefusal` (con el rack y los frentes) y «plan desactualizado».
- `KeepingTheSplits` delega en la guarda sin cambiar comportamiento ni texto.

**Ámbito y relectura.** Una `RackMutation` está en ámbito si su `AuthoredOutput`, o el authored de alguno de sus destinos, tiene la entrada `selective.postPeralte` (por presencia).
- `RegistryCommit.RequiresReread(plan)` es verdadero si `Kind ≠ None`, si hay `PlanReadSet` o si alguna mutación está en ámbito.
- El ejecutor usa ese predicado para releer y no decide nada más.
- En `Prepare`, ninguna rama devuelve antes de acreditar los racks en ámbito: tampoco la de «sin mutación ni lecturas» ni la de `Replace`.

**Registros.**
- El anterior es siempre el registro releído y acreditado.
- El candidato es el que el commit escribirá:
  - con `Replace`, el reemplazo acreditado;
  - con `Add`, `Rename`, `ChangeValue` o `Remove`, el resultado acreditado de aplicar la mutación al releído;
  - con `None` (el lote que solo repara, vincular y desvincular del clásico), el propio releído: no se escribe y `TryWrite` no se llama.

**Acreditación por rack en ámbito.** La hace `Prepare(plan, lastRead, currentRacks, catalog)`, en orden de `RackId`; el primer fallo bloquea.
1. Con un catálogo de producto nulo o vacío, se bloquea.
2. El authored releído debe ser el authored base de los destinos del plan (`SelectiveAuthoredAuthority.IsSameAuthority`). Si no, «plan desactualizado».
3. `C = ResolveAgainst(AuthoredOutput, registro candidato)` debe resolver y coincidir exactamente con `E = EffectiveOutput` en los efectivos del catálogo de propiedades. Si no, «plan desactualizado».
4. `A = ResolveAgainst(releído, registro releído)`, de la misma relectura y nunca después de `TryWrite`. Si no resuelve, el anterior es `A₀` (abajo) o se bloquea.
5. Disparo: `A.PostPeralte ≠ C.PostPeralte`, comparación exacta. Sin disparo, el rack pasa. Un cambio que solo toca `PalletTolerance` no dispara (EXP-08).
6. Con disparo, `SameFit(Fit(E), Fit(C))`; si no, «plan desactualizado». Después, `Broken(Fit(A), Fit(E))` debe estar vacío; si no, `PropagationRefusal`.

Todos los sistemas se resuelven con `SelectiveGeometryResolver` y con el catálogo del ejecutor.

**Un solo candidato.** La guarda evalúa `E`, el mismo objeto del que PREPARE resolvió lo que se dibuja, y lo acredita igual a `C` en efectivos (paso 3) y en todo lo que determina el ajuste (paso 6).
- No se compara el diseño entero, porque PREPARE muta antes de `Prepare` las cabeceras personalizadas compartidas de `E` y promueve la `SchemaVersion` de `AuthoredOutput`.
- Ninguna de las dos cosas entra en `Fit` para un formado, y un estructural con la entrada no llega aquí (§5.1).

**Anterior irresoluble: un solo anterior acreditable, el que gobernaría la reparación (ADR-0043 D18).**
- Si `A` no resuelve y `SelectiveLinkedPropertyKernel.Assess(releído, catálogo de propiedades, registro releído)` es `Repairable`, el anterior acreditado es `A₀ = ResolveAgainst(releído sin sus fuentes reparables fallidas, registro releído)`. Es el diseño que dejaría gobernar `RepairBrokenRack`: los literales congelados, sin tocarlos (D18, «Efecto»). Si `A₀` no resuelve, se bloquea.
- Con `A₀`, los pasos 5 y 6 se aplican igual (disparo `A₀.PostPeralte ≠ C.PostPeralte`, `SameFit` y `Broken(Fit(A₀), Fit(E))`). Esto cubre los dos remedios vigentes sin tratarlos de forma distinta:
  - **Reparación** (`RepairBrokenRack`, individual o fila del lote): retira las fuentes, así que `C` gobierna con los mismos literales que `A₀`. Su propio efecto no dispara la guarda, y queda el aviso vigente de «la geometría puede cambiar». Cualquier otro cambio del mismo lote sí se mide.
  - **Recuperación sin retirar el vínculo** (D18, «Corregir X permitiría recuperar esta fuente sin eliminarla»): un `ChangeDefinition` de X, o un lote, cuya corrección deja resolver el cierre de X. El rack conserva fuente y literal authored, y `C` es el efectivo recuperado. Se admite si `C` resuelve (paso 3) y si recuperar no deja sin caber un medio frente que cabía con `A₀`.
  - Que la guarda rechace una corrección concreta es parte de «la validación normal del estado resultante» (D18.6: «permitiría» no promete que cualquier corrección se admita). El rechazo informa el fallo tipado del estado intentado (D18.7) con `PropagationRefusal`, que nombra el rack y los frentes y recuerda que la reparación deja gobernar el literal congelado.
  - El diagnóstico de I-49 no cambia: sigue ofreciendo la recuperación, porque I-74 no la retira.
- Vincular desde el clásico sobre una entrada rota de una holgura en un rack cuyo peralte está en ámbito: `A₀` resuelve y el peralte no cambia, así que la guarda no se dispara y el rack pasa.
- Se bloquean, fallando cerrado con un texto que nombra el rack y remite a la reparación: un rack no reparable (`Blocked`: fatales, estructurales y el estructural con la entrada, §5.1), o un `A₀` que no resuelve. R1 de I-49 no se relaja.

**Rechazo.**
- `Prepare` devuelve `Blocked` sin documento. El ejecutor responde `Aborted(texto)` antes de `TryWrite` y de la primera vista: no se escriben ni variables ni vistas.
- En Actualizar todo, «Variables» queda `Failed` y el resto «No aplicado» (rollback).
- El ejecutor solo pasa el catálogo, consulta `RequiresReread` y aborta. Su prohibición de replanificar se mantiene, y sigue sin usar el resolvedor ni `SelectiveAuthoredAuthority`.

**Coherencia.** Ningún documento anterior a I-74 tiene la entrada, así que el comportamiento actual no cambia (sin concurrencia general). Las escrituras de la ventana (Actualizar, Insertar vista y Actualizar todo) las cubre R3 de §6.1, no `revalued`.

**Riesgo declarado.** PREPARE importa bloques de biblioteca antes del rechazo, como en cualquier aborto. No son variables ni vistas.

## 9. Contratos que cambian (M-05) y Consumes / Extends / Introduces

**M-05:**
- `SelectiveDesignRead`: `Opening` y `PostPeralteOptions`.
- `SelectiveDraftSnapshot` y `SelectiveDoorWrite`: `Opening`.
- `RackDesignWritten`: `Confirmed` (`SelectiveDesignRead`), con las reglas puras `RackDoorRules.ConfirmSelectiveWrite` y `ConfirmSelectiveInsertion`.
- `InsertSelectiveViews` y `ApplySelectiveEdit`: un parámetro opcional final de informe (JSON persistido y redibujo medido). Tipo de retorno y `return` sin cambios.
- `SelectiveEditorViewModel.MarkWritten(…, confirmed)` y `MarkInserted(name, confirmed)` (solo el Selectivo).
- `SelectiveEffectiveOutcome`: `IncompatibleHeaderConstruction`.
- `RegistryCommit`: `Prepare(plan, lastRead, currentRacks, catalog)`, `RequiresReread(plan)`, racks acreditados, «plan desactualizado» y el anterior `A₀` de un rack reparable.
- `PlanSelectiveApply(…, RackCatalog catalog = null)`: R3.
- Reconciliador: rechazo por edición incompatible y `LinkedPropertyReconcileOutcome.IncompatibleHeaderConstruction` (miembro final; los llamadores solo leen `IsSuccess` y `Error`).
- `RestampResult`: fallo por aplicabilidad.
- `RackOutputVerdict`: `Deny`.
- `LinkedPropertyEditSession`: admisión opcional evaluada en `CommitState`; con admisión, `TryStage` no ofrece `Ready`; `TryUnlink`. Ninguna firma vigente cambia.

Todos los miembros nuevos son opcionales o finales; los llamadores vigentes compilan sin cambios.

**Consumes:**
- I-47/ADR-0034;
- I-49/ADR-0043 (expresiones, inspección, preflight y ejecutor);
- I-64/ADR-0052 (ventana soportada, clásico legacy);
- I-72/ADR-0053/0054;
- ADR-0049;
- `LinkedPropertyEditor`, sin cambios.

**Extends:**
- Fundación vinculable de I-48: entrada de catálogo, `WithDesign` por descriptor y aislado, reconciliador puro con la regla de propiedad no declarada.
- **`LinkedPropertyEditSession`**: admisión opcional y `TryUnlink`; el clásico no cambia.
- Frontera de escritura de la ventana (I-64 A-14): observación, R0..R3 y confirmación vinculada a lo persistido.
- Commit de propagación de I-49: acreditación y guarda.
- La entrada factual de FOUNDATIONS se redacta antes de READY-04.

**Introduces:** nada transversal. `SelectiveFormedOnlyBinding` y `SelectiveSplitFitGuard` son reglas del dominio Selectivo; la guarda se extrae de una autoridad existente.

## 10. Materialidad y EXP

- **M-01 sí:** fuente nueva del general; el perfil manda en estructural.
- **M-02 sí:** token, `WithDesign` por descriptor y aislado, conservación de entradas.
- **M-03 sí:** ventana, clásico, propagación y «Modificado».
- **M-04 sí:** fallos nuevos de §5.
- **M-05 sí:** §9.
- **M-06 sí:** la admisión opcional de `LinkedPropertyEditSession` añade un punto de extensión reutilizable. El catálogo y el descriptor no cambian, y el resolvedor no gana reglas genéricas.
- **M-07 no.**
- **M-08 sí:** sustituye el pin G10-Legacy de I-49 (CD-I74-01) y supera la decisión 12 de I-64 para un campo (CD-I74-02). EXP-01(a) es clase B (Q-A3, Architect R1). La excepción X-1 a ADR-0043 D11 (§7.6), acotada al canal de biblioteca del clásico y a esta propiedad, queda pendiente de la disposición del Coordinador. La recuperación de D18 se conserva (§8): no hay excepción a D18.

**EXP:**
- EXP-01: A cerrada por autoridad; (a) clase B.
- EXP-02: CD-04 y §5.1.
- EXP-04: §9.
- EXP-05: §12.
- EXP-06: §§7-8.
- EXP-07: acotada, con CD-I74-10 (§14).
- EXP-08: seguimiento.
- EXP-09: §5.1.
- EXP-03: negativa.

Sin ADR nuevo, coincide con el Architect R1. Sin clase A abierta.

## 11. Invariantes

| Inv. | Enunciado |
|---|---|
| I-01 | Una sola entrada nueva en el catálogo cerrado; descriptor mecánico |
| I-02 | El literal authored no se reescribe al evaluar ni en editores que no declaran la propiedad; carrier aislado; reconciliación pura |
| I-03 | Los heredados siguen al efectivo; los propios, las placas con peralte propio y las cabeceras personalizadas no cambian; una variable nunca ejecuta «Aplicar a todos» |
| I-04 | Un efectivo inválido no resuelve ni escribe |
| I-05 | Medio frente que cabía y deja de caber ⇒ rechazo total en el borrador, la propagación, Actualizar, Insertar vista y Actualizar todo, con cero escrituras. La guarda evalúa el mismo candidato que se dibuja. Los defectos previos no cuentan; solo dispara un cambio exacto del peralte efectivo |
| I-06 | La regla §5.1 en sus siete sitios, sobre el documento entrante y con la aplicabilidad primero; H-1 terminal |
| I-07 | Confirmaciones de §4; admisión una vez por confirmación en `CommitState`; con admisión, todo texto vivo es pendiente y ninguna frontera confirma; sesión sin admisión intacta; nada escribe el DWG antes de una escritura explícita |
| I-08 | Observación R0..R3, exacta; base, Descartar y observación se renuevan juntas y solo con una confirmación vinculada a lo persistido por esa petición |
| I-09 | Geometría, vistas y BOM salen del mismo efectivo, también desde el clásico |
| I-10 | Guardar, reabrir, RACKDUPLICAR, RACKLAYOUT e Insertar vista conservan token, fuente y literal. Artefactos por canal (§3): la biblioteca de la ventana y Duplicar exportan `e` (D11); la biblioteca del clásico exporta `R(e)` (excepción X-1). Una plantilla vinculada abre literal con aviso. Las líneas de schema son pegajosas |
| I-11 | Clearance y Tolerance se comportan igual en ventana, clásico y persistencia |
| I-12 | Una edición literal del general en la ventana llega al documento |
| I-13 | Un rack no insertado, o insertado en el mismo editor, no se vincula; `PlanNewRack` rechaza lo no literal |
| I-14 | «Modificado» cuenta fuente canónica y literal comprometido |
| I-15 | Clásico: propiedad no declarada con `v == e` exacto; `R(e)` solo para la casilla del peralte (tabla de una entrada); si no, rechazo; el clásico no gana funciones |
| I-16 | Un cambio de variable propaga el general efectivo a todos los racks vinculados por los caminos de §8 |
| I-17 | Mientras gobierna una fuente, ningún escritor literal del general escribe; `Recompose` falla cerrado si divergen |

## 12. Obligaciones de prueba

Leyenda:
- **C**: conductual, con RED sobre la base.
- **C\***: conductual, con RED sobre la base más la entrada de catálogo, retirando la corrección.
- **K**: caracterización, verde y sin RED.

Clases Core en `namespace RackCad.Tests` y UI en `RackCad.UI.Tests`. Filtro `FullyQualifiedName~`.

| P | Invariantes | Qué | Clase (nueva *) | Tipo |
|---|---|---|---|---|
| P-01 | I-12 | Literal 3.5 + Enter → documento 3.5 | *`SelectiveLinkedPeralteDraftTests`; UI *`RackCadSelectiveWindowTests.I74` | C\* |
| P-02 | I-01 | Entrada única; actualizar los 7 pines que cuentan 2 (§13) | existentes + `MultiPropertyRealProofTests` | C |
| P-03 / P-04 / P-05 | I-02 | Referencia, fórmula; desvincular materializa el efectivo completo | *`PostPeralteRealProofTests`, `LinkedPropertyReconcilerTests` | C |
| P-06 | I-16 | Propagación por `Batch.Plan` y `ChangeDefinition` | `ProjectVariablesBatchTests`, `ProjectVariableMutationPreflightTests` | C |
| P-07 / P-08 | I-03 | Heredados frente a propios, placas y personalizadas | *`PostPeralteRealProofTests` | C |
| P-09 | I-09 | Firma de geometría, vistas y BOM | *`PostPeralteRealProofTests` | C |
| P-10 | I-10, I-06 | RACKDUPLICAR y RACKLAYOUT conservan un formado; plantilla de biblioteca con aviso (control); semilla estructural con la entrada → `OpenAsNewDraft` no abre, motivo exacto, sin borradores (sitio 7) | `SelectiveDuplicationFailClosedTests`; UI `RackCadNewDraftsTests` | C\* / C |
| P-11 | I-07 | Confirmaciones, homónimos, renombre, `Rack.*`, `DependencyFailed` con nombre, coma. Enter y pérdida de foco con literal válido (comprometido) y rechazado por la admisión (texto vivo, «Modificado», `CanUpdate`/`CanInsertView` false con «Peralte del poste:», cambio de cabecera rechazado); Escape restaura | UI *`SelectivePostPeralteLinkTests`, *`…LinkWindowTests` | C |
| P-12 | I-17 | Escritores literales bloqueados; `Recompose` falla cerrado | *`SelectiveLinkedPeralteDraftTests` | C |
| P-13 | I-04 | Afirma el código de I-49, no solo un fallo | `SelectiveEffectiveDesignResolverTests` | C |
| P-14 | I-05 | Admisión con la guarda en el borrador; con ratón en la lista sin excepción | `SelectivePeralteForAllPostsTests`; UI | C |
| P-15 | I-06 | Solo lectura en estructural; transición rechazada con ratón; mismo ítem | UI `HeaderTypeRoundTripUiTests`; Core `ChangeHeaderType` | C |
| P-16 | I-06 | Transición estructural con `Ref` rechazada en `PlanSelectiveApply` (variable = ancho del canal) | `SelectiveRackDoorTests` | C |
| P-17 | I-08 | Mensajes observables de concurrencia en la ventana | `SelectiveRackDoorTests` | C |
| P-18 | I-10 | Build anterior → `UnknownPropertyId` (K); promoción pegajosa (C) | `SelectiveEffectiveDesignResolverTests`, *`PostPeralteRealProofTests` | K / C |
| P-19 | I-11 | Holguras idénticas | `PalletToleranceRealProofTests`, UI `PalletToleranceEditorTests` | K |
| P-20 | I-02 | Literal intacto al evaluar, guardar, reabrir y duplicar | *`PostPeralteRealProofTests` | C\* |
| P-21 | — | Absorbida en P-26/P-27 | — | — |
| P-22 | I-08 | R0..R2: `Ref X→Ref Y` sin cambio escribe; rebound; literal congelado cambiado; observación inmutable y conservada por `with`; `Opening` nulo rechazado | `SelectiveRackDoorTests` | C |
| P-23 | I-05 | Acreditación y guarda en commit: (a) rompe; (b) defecto previo; (c) solo Tolerance; (d) authored base desactualizado; (e) candidato ≠ efectivo; (f) orden de `RackId`; (g) discrepancia con iguales escalares: `E'` con tramos, `BeamLengthOverride` o `PostPeraltes[i]` distintos de `C`, en los dos sentidos → «plan desactualizado», control `E' = C` → `Ready`; (h) lote que solo repara con un rack en ámbito: `RequiresReread` verdadero y cambio concurrente de X → `Blocked`; (i) anterior `A₀`: reparar y cambiar X en el mismo lote de forma que rompe → `PropagationRefusal`; la misma reparación sin cambio → pasa; (i2) recuperación D18: formado con el peralte `=X`, X fallida, y `ChangeDefinition` de X que recupera todos los consumidores → `Ready`, fuente y literal authored conservados y efectivo recuperado (el texto del diagnóstico sigue ofreciéndola); la misma recuperación con un valor que deja sin caber un medio frente que cabía con el literal congelado → `PropagationRefusal`; vincular desde el clásico sobre una holgura rota con el peralte en ámbito → pasa; un rack `Blocked` (fatal) → `Blocked`; catálogo vacío; cero escrituras: `IsBlocked`, `Changed == null`, `RegistryWrites == 0`, releído y plan intactos | `RegistryCommitAccreditationTests` (pin `:218` actualizado), `ProjectVariablesBatchTests`, `MultiPropertyRealProofTests` | C\* |
| P-23j | I-05 | Guardas de fuente del ejecutor (ADR-0003): relectura con `RequiresReread`; orden `Prepare(…, catalog)` < `IsBlocked` < `Aborted` < `TryWrite` < `destination.Write(` < `Commit()`; sigue sin replanificar ni resolver | `ProjectVariableMutationExecutorTests` | C |
| P-24 | I-06 | Matriz de 9 casos idéntica en los siete sitios; guarda de fuente con predicado único; precedencia sobre el entrante. Reconciliador: entrante estructural con la entrada y final literal, mismo vínculo, ausente o con propiedad desconocida → `IncompatibleHeaderConstruction`, sin documento y entrada intacta; registro inutilizable → `RegistryNotUsable`. Controles: formado → desvincular + estructural; estructural sin entrada → formado + vincular | *`SelectivePostPeralteApplicabilityTests`, `LinkedPropertyReconcilerTests`, `SelectiveEffectiveDesignResolverTests`, `SelectiveDuplicationFailClosedTests`, `ProjectVariableMutationPreflightTests`, `SelectiveRackDoorTests` | C\* |
| P-25 | I-15 | Clásico sin tocar: vínculo y literal conservados | UI *`SelectiveClassicLinkedPeralteTests`; *`LinkedPropertyUndeclaredEditTests` | C\* |
| P-26 | I-15 | Incompatible rechazado; `e` y `R(e)` aceptados | ídem | C\* |
| P-27 | I-02, I-11 | Holguras: mismo documento que en la base (K); peralte congelado si no se declara (C\*) | `SelectiveAuthoredCarrierAdoptionTests` | K / C\* |
| P-28 | I-08 | Dependencia nueva cambiada (resultado distinto, borrada, ciclo, ≤ 0) | `SelectiveRackDoorTests`, `LinkedPropertyReconcilerTests` | C |
| P-29 | I-08 | Desvincular con X 3→4: rechazo; control con X = 3 | `SelectiveRackDoorTests` | C |
| P-30 | I-08 | Actualizar → segunda edición con expresión sin falso conflicto; `Confirmed` = `AnswerForSelectiveOpen(persistido)` miembro a miembro, `Opening` incluido | `SelectiveRackDoorTests`, `SelectiveEditorOpenTests`; UI | C |
| P-31 | I-05 | Actualizar todo con un consumidor inválido entre varios: Commit 0, `Failed`, «No aplicado» (Core K sobre `UpdateAllRunTests`; Batch C) | `ProjectVariablesBatchTests`, `UpdateAllRunTests` | C / K |
| P-32 | I-13 | Rack nuevo, Duplicar, biblioteca y tras la inserción: solo literal; `PlanNewRack` con texto neutro | UI; `SelectiveDoorInsertionTests` | C |
| P-33 | I-14, I-07 | «Modificado» con igual geometría: literal 3 → `=A` (3), A → B, expresiones canónicas, desvincular, reversión; Actualizar, Actualizar todo, Descartar, cierre, lista, «Editar aquí». Frontera con texto vivo: literal válido sin confirmar ni cambio de foco → `Update()` hace 0 peticiones y conserva el texto; tras Enter escribe; Actualizar todo nombra el borrador y hace 0 peticiones en todos; cierre y Descartar con solo texto vivo preguntan | UI `RackCadSelectiveEditorTests`, `RackCadSelectiveWindowTests`, `RackCadUpdateAllTests` | C |
| P-34a | I-08 | Relectura coherente del documento anterior (persistido NEW, releído OLD), con 1 y 3 vistas → null | *`SelectiveWriteConfirmationTests` | C |
| P-34b | I-08 | `redrawConfirmed = false`, con releído igual a lo persistido y con releído OLD → null | ídem | C |
| P-34c | I-08 | Vinculada completa: igual a `AnswerForSelectiveOpen(persistido)` miembro a miembro; `Name` sale de lo persistido | ídem | C |
| P-34d | I-08 | Vistas divergentes, vista ilegible, relectura que no abre → null | ídem | K |
| P-34e | I-08 | Primera inserción literal con nombre automático → lectura; con un estado no literal o con 0 vistas → null | ídem | C |
| P-34f | I-08 | Actualizar todo: `Applied` conserva `Confirmed`; Failed, NotApplied, Cancelled, Unknown y la pasada de importación lo pierden | `UpdateAllRunTests` | K |
| P-34g | I-08 | Orden en el Plugin: mitad → propiedades → relectura → `Confirm…` → respuesta; sin `Serialize`/`Reconcile` en los adaptadores; sin `blocks.Count - erased` | `SelectiveRackDoorTests`, `SelectiveDoorInsertionTests`, `UpdateAllRunTests` | C |
| P-34h | I-08, I-14 | Actualizar completo con `Confirmed.Name` ≠ `SentName` → «Limpio»; editar y Descartar da nombre y estados de `Confirmed` | UI `RackCadSelectiveWindowTests` | C |
| P-34i | I-08, I-14 | Written sin `Confirmed` (parcial) → «Modificado» con aviso; Descartar vuelve a la última confirmación | ídem | C |
| P-34j | I-08 | Respuesta tardía, de otro número, tras «Dejar de esperar» o `false`, con `Confirmed` → no cambia nada | ídem | K |
| P-34k | I-08 | Insertar vista con redibujo confirmado y k = 0 o k = 1 de 2 → renueva; sin redibujo confirmado → No escrita, conserva | UI `RackCadSelectiveInsertTests` | C |
| P-34l | I-08, I-13 | Primera inserción. Con `Confirmed` como «Selectivo 1» → «Limpio»; Descartar da «Selectivo 1» literal; la Actualizar siguiente lleva `Opening` y R0 la admite. Written con nombre automático y `Confirmed = null` → `IsNewRack` falso; nombre, `_baselineName` y destino de Descartar sin cambio; «Modificado» con aviso; la Actualizar siguiente la rechaza R0 con el texto de reabrir y hace 0 escrituras. Control: los demás sistemas, igual que hoy | UI `RackCadSelectiveInsertTests`, `SelectiveRackDoorTests` | C\* |
| P-34m | I-08 | Descartar tras segunda edición: (1) C1 `=A`, luego literal 4, Descartar → `=A`, efectivo 3, «Limpio»; (2) C1, escribir `=A*1` (C2), editar, Descartar → `=A*1`; (3) C1, segunda escritura sin `Confirmed`, Descartar → C1 | UI *`RackCadSelectiveWindowTests.I74` | C\* |
| P-34n | I-08 | Actualizar todo: `Applied` con y sin `Confirmed`, y Failed, NotApplied, Cancelled, Unknown → con `Confirmed`, «Limpio»; sin él y en los fallos, conserva | UI `RackCadUpdateAllTests` | C |
| P-35 | I-02 | Carrier aislado; reconciliación pura con éxito y con rechazo; `Saved` intacto; `ExtensionData` de entrada conservado; línea y minor | *`SelectiveAuthoredCarrierIsolationTests` | C |
| P-36 | I-02 | Tabla de desconocidos preservados o rechazados; pin de que el preflight no muta | *`SelectiveAuthoredCarrierIsolationTests` | K |
| P-37 | I-09 | Clásico con peralte vinculado a `e ≠ R(e)` y una edición legítima de otro campo, por Actualizar (`ApplySelectiveEdit`) y por Insertar (`InsertSelectiveViews`): el sistema dibujado lleva `e` completo y dibujo = efectivo reconciliado = BOM | *`SelectiveReconciledSystemTests`; UI | C |
| P-38 | I-15 | E-1: el clásico rechaza antes de reconciliar | UI *`SelectiveClassicLinkedPeralteTests` | K |
| P-39 | I-15 | La caja del clásico se lee como `R(e)` en invariante, en-US, es-MX, es-ES, de-DE y fr-FR | `LocalizedNumberParserTests` | K |
| P-40 | I-15 | El clásico no gana funciones; sustituye el pin G10 y conserva `PalletToleranceEditorTests:169-185, 253-261` | `G10LegacyEditorCharacterizationTests` | K |
| P-41 | I-06 | Puerta de salida: `Deny` + `HandlerBlockedReason`; controles: estructural válido, formado 3.x vinculado, `Formed` explícito, catálogo ausente, mezcla | `StructuralRackEntryTests` | C |
| P-42 | I-07 | Admisión de la sesión: con admisión, literal sobre literal → `TryStage` `Blocked` y `ApplyStaged` sin efecto ni llamada; Enter, pérdida de foco, `TrySelect`, expresión y `TryUnlink` válidos → 1 llamada y comprometido, rechazados → false con motivo, `Committed` y `Text` iguales; pérdida de foco sobre referencia y `TrySelect` de la misma referencia → 0 llamadas; Escape tras rechazo restaura sin llamada. `TryUnlink`: sano exacto, roto rechazado. Sin delegado: idéntica (`LinkedPropertyEditSessionTests.cs:384-418`, `G10LegacyEditorCharacterizationTests.cs:67-93`, UI `LinkedPropertyEditorControlTests.cs:191-224`) | `LinkedPropertyEditSessionTests` | C |
| P-43 | I-07, I-14 | Atomicidad de `SetPostPeralteSource` y `RestoreLastValid` con estados vinculados | *`SelectiveLinkedPeralteDraftTests` | C |
| P-44 | I-10 | Literal del **artefacto exportado** por canal, con `e = 3.14159` (`R(e) = 3.142`). Ventana: `BuildSelectiveProject` → `SelectiveRack.PostPeralte == e`, y el JSON serializado lleva `e` sin `PropertyValues`. Clásico: el artefacto `SelectiveLibraryExport.FromEffective(BuildDesignForTest(…), id, name)`, que es lo que compone `SaveToLibrary_Click`, → `PostPeralte == R(e)` y JSON con `R(e)`; una guarda de texto fija que `SaveToLibrary_Click` sigue componiendo `BuildDesign` → `FromEffective` (X-1). Duplicar de la ventana → `e` sin vínculo | UI `RackCadUtilitiesTests`, *`SelectiveClassicLinkedPeralteTests`, `RackCadNewDraftsTests` | K |
| P-45 | I-15 | Censo de llamadores de producción de `Reconcile` y su conjunto declarado; la tabla `R` tiene una sola entrada; otra propiedad no declarada con `v == R(e) ≠ e` se rechaza | *`LinkedPropertyUndeclaredEditTests` | K / C\* |
| P-46 | I-05 | R3 con `revalued` satisfecho: dibujo literal 3 con F1 de tramos T que caben a 3 y no a 4; X = 4; borrador con `Opening`, diseño a 4 y final vinculado a X → `CanWrite` falso, `Saved` nulo, motivo con F1; igual por Insertar vista. Controles: T no cabía a 3 (defecto previo) → escribe; X = 3 → escribe; catálogo nulo con disparo → rechaza; edición literal sin catálogo → escribe; `write.System` distinto del diseño → rechaza. Los cuatro llamadores pasan `catalog` y `if (!plan.CanWrite)` precede a las mitades | `SelectiveRackDoorTests`, `SelectiveDoorInsertionTests` | C\* |
| P-47 | I-03 | Clásico con el peralte vinculado a `e = 3.14159`: personalizar la cabecera de un poste que hereda, editando otra cosa en el configurador → `PostPeraltes[i]` sigue en 0 (hereda); al escribir, el vínculo y el literal se conservan y ese poste dibuja `e` | UI *`SelectiveClassicLinkedPeralteTests` | K |

**Conteo:** 60 identificadores (P-21 absorbida; P-34 desdoblada en P-34a..n; P-23j y P-47 nuevas). Por tipo, contando una vez en cada columna las filas mixtas (P-18, P-27, P-31, P-45): 50 obligaciones conductuales (C y C\*) y 14 caracterizaciones (K). El mapa ejecutable método a método se versiona en la evidencia del gate antes del RED.

## 13. Allowlist definitiva propuesta

**Application**

| Carpeta | Archivos |
|---|---|
| `ProjectVariables/` | `ProjectPropertyIds.cs`, `SelectiveLinkedProperties.cs`, `LinkedPropertyReconciler.cs`, `LinkedPropertyEditSession.cs`, `RegistryCommit.cs`, `SelectiveLinkedPropertyKernel.cs` |
| `Persistence/` | `SelectivePalletDesignDocument.cs` (`WithDesign` y helpers), `RestampResult.cs` |
| `Systems/Selective/` | `SelectiveEffectiveDesignResolver.cs`, `SelectiveEffectiveResolution.cs`; nuevos `SelectiveFormedOnlyBinding.cs`, `SelectiveOpeningObservation.cs` |
| `ComputedParameters/` | `RackOutputVerdict.cs` |
| `VentanaRackCad/` | `SelectiveDraftEditor.cs`, `SelectiveDraftEditor.AllPosts.cs`, `RackCadRackDoor.cs` (`PlanSelectiveApply`, `RackDoorRules.ConfirmSelectiveWrite`/`ConfirmSelectiveInsertion`, `RackDesignWritten.Confirmed`), `SelectiveDoorInsertion.cs` (texto); nuevo `SelectiveSplitFitGuard.cs`; un helper de sistema reconciliado, junto a `SelectiveGeometryResolver` o en `VentanaRackCad` |

**UI (`VentanaRackCad/`)**
- `SelectiveEditorViewModel.cs`, `.AllPosts.cs`, `.Insert.cs`, `.Drafts.cs`.
- Nuevo `SelectiveLinkedFieldItem.cs`.
- `SelectiveEditorView.xaml` y `.xaml.cs`.
- `RackCadWindowViewModel.UpdateAll.cs` (:516-524, :735).
- `RackCadWindowViewModel.Drafts.cs` (aviso de plantilla y sitio 7 de §5.1).
- `RackCadWindowViewModel.Selective.cs` (:95, `MarkInserted(written.Name, written.Confirmed)`).
- **`RackCadWindowViewModel.cs` (:508-511, :576-579, :903): compartido con Largueros**, según CD-I74-10 (§14).

**Plugin**
- `ProjectVariableMutationExecutor.cs`: condición de relectura, catálogo y aborto.
- `VentanaRackCad/RackCadRackDoorCommands.cs` y `VentanaRackCad/RackCadUpdateAllCommands.cs`: solo los adaptadores Selectivo (APLICAR, INSERTAR, NUEVO; caso Selectivo de Actualizar todo): relectura, `Confirm…` y redibujo medido en lugar de `blocks.Count - erased`.
- `RackSelectivoCommands.cs`: **solo las dos mitades compartidas** `InsertSelectiveViews` y `ApplySelectiveEdit` (sistema re-derivado, §7.3; parámetro opcional final de informe, §6.3). No es un archivo exclusivo del clásico, y ni la superficie de los comandos ni el clásico cambian.

**Pruebas**
- Las clases de §12.
- Los siete pines que cuentan dos entradas:
  - `G10LegacyEditorCharacterizationTests.cs:95-102`;
  - `LinkedPropertyFoundationTests.cs:147-158`;
  - `LinkedPropertyKernelTests.cs:625-634`;
  - `MultiPropertyRealProofTests.cs:222-236, 788`;
  - `PalletToleranceRealProofTests.cs:156-166, 494-506`;
  - UI `SelectiveDraftEditorEquivalenceTests.cs:170, 235, 435`.
- `SelectiveWindowFixtures.cs`: helpers, parámetro `linkable` (`false` por defecto) y `Confirmed(write)`, construido con `AnswerForSelectiveOpen` sobre lo enviado.
- Pins de UI que cambian por §6.3 (hoy esperan «Limpio» tras un Written sin confirmación): `RackCadSelectiveWindowTests.cs:356-368`; `RackCadUpdateAllTests.cs:190-197, 543, 611`; los dobles `AnswerLastSelectiveWrite` de `RackCadSelectiveInsertTests.cs:96`, `RackCadSelectiveWindowGapTests.cs:72`, `RackViewInsertPanelTests.cs:112` y `RackCadVariablesPageTests.cs:111`, más el de `RackCadSelectiveWindowTests.cs` (11 llamadas con `written: true`), que pasan a adjuntar `Confirmed`.
- Pins de firma de las mitades que siguen verdes (parámetro opcional final, mismo retorno): `SelectiveRackDoorTests.cs:333-342`, `SelectiveDoorInsertionTests.cs:339-368`, `LegacyViewPayloadCompositionCharacterizationTests.cs:29-31`, `SelectiveBatchInsertedViewDesignTests.cs:198-199`, `LinkedPropertyViewPayloadTests.cs:257`.
- Las guardas de texto vigentes se respetan:
  - `SelectiveRackDoorTests.cs:325, 336`;
  - `SelectiveEditorOpenTests.cs:469-479`;
  - `SelectiveDoorInsertionTests.cs:347-349, 368`.
- El ayudante `WriteOf` adjunta `read.Opening`.

**Documentación**
- Los docs de I-74.
- `docs/guias/variables-y-formulas.md` (sintaxis y limitaciones) y la guía de la ventana.
- `docs/ideas-futuras.md`: H-1, R-6 (clásico desde biblioteca), EXP-08, el mapa vacío, «creación paramétrica de racks nuevos» y el hueco de reparación en lote.
- La entrada de FOUNDATIONS.

**Fuera**
- `RackSelectiveWindow*` y `Controls/LinkedPropertyEditor.cs`.
- `RackCadRackDoorPort*`, `RackPropertiesDoorData.cs` y `RackCadUpdateAll.cs`.
- `ProjectVariableMutationPreflight.cs`, `ProjectVariablesBatch.cs` y `MutationPlan.cs`.
- `SelectivePalletDesignStore.cs` y `SelectivePropertyValueDocument.cs`.
- `SelectiveKindHandler.cs`, `RackBomPage.cs`, `ProjectPopulation.cs` y `ProjectVariablesWorkspace.cs`.
- `RackDuplicarCommands.cs`, `RackLayoutCommands*`, `EditorModules.cs` y `RackCadWindowViewModel.Utilities.cs`.
- Catálogos, CSV, comandos públicos y builders.

## 14. Coordinación con Largueros (CD-I74-10)

- I-74 continúa en paralelo con T6-LG. En `RackCadWindowViewModel.cs` solo le pertenecen la apertura (:508-511), la escritura (:576-579) y la confirmación (:903) del Selectivo.
- Los hunks de T6-LG (:115, :369-374, :673, :710, :988 de su base) son de registro, espera y parada. No coinciden en texto ni en responsabilidad (Δ-5; Architect R1 lo confirmó sobre `e05c21cf`).
- Antes de escribir ese archivo, la sesión comunica la delimitación al Coordinador de Largueros y revalida las intersecciones contra su rama vigente.
- No existe dependencia de integración. La segunda iniciativa en integrar sigue la actualización de base, la evidencia de SHA exacto y las validaciones vigentes. No se modifican ramas ajenas.

## 15. Gates, Owner Validation y riesgos

**Gate G1: una sola corrida funcional.** Sus pasos, en orden:
1. Versionar el mapa ejecutable (método a método, con su clase C, C\* o K).
2. RED de las conductuales sobre la base, o sobre la base más la entrada de catálogo para las C\*. Cada filtro selecciona más de cero pruebas; se registra el conteo.
3. Implementación en el orden: Application → sesión → ViewModel → cableado → vista → Plugin.
4. GREEN focal de Core y UI, con selección mayor que cero y conteo registrado.
5. Builds Debug de UI y Plugin.
6. **Commit de cierre del gate, con árbol limpio. HEAD = SHA del gate.**
7. Core Full y UI Full (sin filtro, Legacy incluido; AGENTS) **sobre ese SHA y con ese árbol limpio**. Un cambio posterior invalida la corrida.
8. Push de ese SHA exacto y lectura de su CI: todos los jobs requeridos por AGENTS y WORKFLOW, con `head_sha` = SHA del gate.
9. Revisión del gate por el Coordinador sobre ese SHA, con la evidencia de los pasos 2-8.

Una corrida operativa sirve a otra obligación solo si coinciden SHA, clase y alcance.

**Después de G1:**
- READY-01..09 en orden. READY-04 es el rebase final; READY-05, focales, relevantes y CI exacto del SHA rebasado; READY-06, la conformidad completa del Architect y del Coordinador, antes de fijar el Candidato.
- Fijado `FINAL_CANDIDATE_SHA`, su evidencia propia: Core Full y UI Full locales, builds Debug de UI y Plugin, CI exacto y cobertura según AGENTS.
- Owner Validation sobre ese SHA, con el DLL identificado por `InformationalVersion` y SHA-256 (guía §7.2).

**Matriz de Owner Validation** (guía §7.2). Valores comunes a todas las filas:
- **Sistemas:** Selectivo. Los demás sistemas no cambian de comportamiento.
- **Unidad asignada:** I-74 Lote 01 (unidad única). READY-08 verifica la asignación.
- **Hito intermedio adicional:** no. Todas se ejecutan sobre `FINAL_CANDIDATE_SHA`, como aditivas al checklist de §§5-7 de la guía.
- **Responsable:** Owner, con el DLL Debug del Candidato.

| OV | Escenario | Disparador de aplicabilidad | Datos | Resultado esperado |
|---|---|---|---|---|
| OV-01 | Dos Selectivos formados insertados; variable Length 3 in; vincular ambos generales en la ventana; un poste propio de 4.5 in; variable a 3.5 in desde la página Variables | Editor vinculable (CD-I74-02) y propagación (I-16) | Nuevo | Heredados a 3.5 en ambos; 4.5 intacto; vistas y BOM coherentes |
| OV-02 | Vincular por fórmula, cambiarla, renombrar la variable, guardar y reabrir el DWG, desvincular | Persistencia del vínculo y desvincular (I-02, I-10) | Nuevo | Fuente y expresión sobreviven; desvincular deja el efectivo completo |
| OV-03 | Medio frente sensible: (a) variable que lo rompe, desde Variables y desde Actualizar todo; (b) la misma edición en la ventana; (c) un cambio válido aparte y Deshacer | Guarda de medios frentes (I-05) | Nuevo | (a) Rechazo con rack y frente, nada escrito, rollback; (b) rechazo en el campo; (c) Deshacer devuelve todo |
| OV-04 | Selectivo estructural; intentar pasar a estructural un formado vinculado; desvincular y repetir | Regla solo formado (I-06) | Nuevo | Peralte del perfil; transición rechazada hasta desvincular |
| OV-05 | Dos borradores abiertos; cambiar la variable por RACKVARIABLES; Actualizar todo; reabrir y Actualizar | Concurrencia de la ventana (I-08) | Nuevo | Rechazo y reabrir, todo o nada; después escribe |
| OV-06 | RACKEDITAR sobre un rack con peralte vinculado: guardar sin tocar; cambiar otra propiedad; cambiar el peralte; abrir y guardar el legacy | Compatibilidad del clásico (I-15, CD-I74-01) | Legacy (DWG anterior a I-74 con holguras vinculadas) y nuevo | Vínculo y literal conservados; otra edición escrita con el efectivo completo; cambio del peralte rechazado; legacy sin cambios |
| OV-07 | Actualizar y segunda edición de fuente; Descartar tras escribir; Insertar vista de un rack vinculado; RACKBOMTOTAL | Confirmación y renovación (I-08, I-09) | Nuevo | Sin falso conflicto; Descartar muestra lo confirmado; la vista nueva conserva el vínculo; el BOM coincide con el dibujo |

**Frontera de salida.** El cableado de la puerta en el Plugin no cambia. Su decisión nueva se cubre en Core (P-41), y H-1 no se puede producir dentro de la app.

**Riesgos**

| Riesgo | Mitigación |
|---|---|
| R-1: el ítem del peralte cambia de tipo entre modos y repite el aborto de I-73 | Tipo fijo y P-15 con ratón |
| R-2: popup y foco dentro del `PaletteSet` | OV-01/02 |
| R-3: el cableado del Plugin (proyección, commit, mitades) | Guardas de orden en Core y OV-03/06/07 |
| R-4: retecleando el valor mostrado («3.142») se pierde precisión | Desvincular usa el efectivo completo |
| R-5: la sintaxis del editor vinculable diverge de los demás campos | Documentado |
| R-6: el clásico abierto desde la biblioteca pierde vínculos en silencio | Fuera del lote, en `ideas-futuras.md` |
| R-7: intermitencia de binding en la UI | `DataContext` en elemento propio |
| R-8: los fixtures `linkable: false` no reflejan producción | Paridad del camino literal en las pruebas nuevas |

## 16. Delta frente a V3 y disposición por hallazgo de R3

R3 cerró CR-I74-05 y AR-I74-06..09, y mantuvo M-06 = sí, FOUNDATION EVOLUTION y CD-I74-10. Lo que sigue responde a los tres abiertos.

| Hallazgo (R3) | Disposición en V4 |
|---|---|
| CR-I74-03 | §6.3 «Primera inserción en el editor»: `MarkInserted(name, confirmed)` sigue la misma regla que `MarkWritten`. Sin `confirmed`, reconoce la colocación (`IsNewRack` falso) pero conserva el nombre, la base (también `_baselineName`) y el destino de Descartar; el editor queda «Modificado» con aviso y R0 exige reabrir. Con `confirmed`, nombre automático, base y confirmación juntas. Tabla de casos con dos filas de primera inserción. P-34l amplía el caso sin confirmación y el control con confirmación. §9 y §13 (`RackCadWindowViewModel.Selective.cs:95`) |
| AR-I74-10 | §3 y §7.6: la exportación del clásico deja de llamarse límite S-02. Es la excepción **X-1** a ADR-0043 D11 (M-08), acotada al canal «Guardar en biblioteca» del clásico y a `selective.postPeralte`, y pendiente de la disposición del Coordinador, como E-1. Motivo: corregirla exige tocar archivos del clásico, que CD-I74-01 excluye. I-10 y §10 la nombran. P-44 comprueba el literal del artefacto de cada canal (`e` en la ventana, `R(e)` en el clásico) y fija con una guarda de texto la composición del clásico |
| AR-I74-11 | §8: un solo anterior acreditable para un rack reparable, `A₀`, el diseño que dejaría gobernar `RepairBrokenRack` (literales congelados). Cubre la reparación y la **recuperación de D18 sin retirar el vínculo**: se admite si `C` resuelve y si no deja sin caber un medio frente que cabía con `A₀`. El rechazo es la validación normal del estado resultante (D18.6-D18.7). El diagnóstico de I-49 no cambia y no hay excepción a D18. Solo falla cerrado un rack no reparable o un `A₀` irresoluble. §5 y §9. P-23(i) e (i2) |
| §7.5 (precisión propia) | Se mide y se declara por qué personalizar una cabecera desde el clásico no escribe un `PostPeraltes[i]` con `R(e)`; caracterización nueva P-47 |
| E-1 y X-1 | Puntos de decisión del Coordinador. Se registran en las decisiones sin cambiar esta versión |

La disposición por hallazgo de R1 está en la [V2](I-74-proposal-v2.md) §16, y la de R2 en la [V3](I-74-proposal-v3.md) §16.
