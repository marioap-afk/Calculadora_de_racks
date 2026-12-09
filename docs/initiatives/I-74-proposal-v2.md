# I-74 — Proposal V2 (Lote 01: peralte general de poste formado vinculable en Selectivo)

Estado: **PROPUESTA, no congelada.** Arquetipo **FOUNDATION EVOLUTION**. Base de producto `fb862336`.
- Sustituye a la [V1](I-74-proposal-v1.md) (blob `a8d6a46b`) completa. Delta y disposición por hallazgo: §16.
- Fuentes:
  - [Discovery](I-74-discovery.md) y su [delta](I-74-discovery-delta.md);
  - [decisiones](../automation/decisions/I-74.md) §§3-6: CD-I74-01..10, Owner y Architect R1;
  - [revisión R1](../automation/evidence/I-74-architect-r1.md).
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
  - `Reconcile` no modifica nada alcanzable desde su entrada, ni con éxito ni con rechazo.
  - `PlanSelectiveApply.Saved` es el documento tal como se leyó.
  - Una entrada con la misma fuente final (`LinkedPropertySource.Equals`) se conserva tal cual, con su `ExtensionData`. Una fuente distinta la sustituye. Un final literal la quita. Una propiedad sin final queda intacta.
- **Desconocidos.**
  - Se preservan sin interpretar: campos desconocidos de la raíz y de una entrada `projectVariable` admitida, y un minor mayor de la misma línea.
  - Se rechazan al leer: los casos vigentes de `SelectivePalletDesignStore`.
  - Se admiten al leer y fallan cerrado al resolver: token desconocido (`UnknownPropertyId`, que es como falla un build anterior a I-74) y entrada nula.
- **Consecuencias, demostradas en P-19/P-27a:** la holgura vertical no cambia. La horizontal da el mismo documento final, porque los dos editores la declaran y `Apply` escribe `CommittedLiteral`.

## 4. Comportamiento observable

**Ventana, rack existente abierto desde el dibujo.**
- «Lo esencial › Peralte del poste» es un editor vinculable. Lo componen `LinkedPropertyEditor`, sin cambios, y `LinkedPropertyEditSession`, que es la única autoridad de edición y vive en el ViewModel.
- Opciones y contexto salen de una sola acreditación, `LinkedPropertyOptions.ForProperty(selective.postPeralte, registro)`, que viaja en `SelectiveDesignRead`.
- Gestos:
  - Enter confirma; Escape cancela; perder el foco nunca cambia la fuente.
  - Un número con Enter sobre una fuente es una edición literal explícita.
  - Desvincular un vínculo sano materializa el **efectivo completo**. Desvincular un vínculo roto se rechaza y remite a la reparación.
  - Sintaxis numérica del editor vinculable: punto decimal invariante, la misma de la sesión que ya usan las holguras del clásico. Está documentada y el adaptador traduce el mensaje («usa punto decimal»).
- **Admisión previa.** Antes de aceptar un gesto, la sesión consulta una admisión que llama a un método atómico del borrador. Comprueba:
  - `> 0` y finito;
  - formado;
  - la guarda de medios frentes.
  Si rechaza, no cambia nada: fuente, literal, diseño, sistema y estado siguen juntos. La sesión queda con el texto pendiente y el control emite `Refused`.
- **Pendiente sin confirmar.** Bloquea Actualizar, Insertar vista, Actualizar todo y el cambio de tipo de cabecera, y hace que el cierre pregunte, con el texto de la sesión (regla de pendientes de I-49).
- Mientras gobierna una fuente, «Aplicar a todos» y `SetRackPostPeralte` no escriben y dicen por qué. `Recompose` falla cerrado si un vínculo y `PostPeralte` divergen.
- «Modificado» cuenta también los cambios de fuente o de literal comprometido sin cambio geométrico (§6.2).
- Nada escribe el DWG hasta Actualizar, Insertar vista o Actualizar todo.

**Ventana, rack nuevo, «Duplicar» del borrador o plantilla de biblioteca.**
- Solo literal, con el texto «Se vincula una vez insertado el rack».
- Tras la primera inserción, el mismo editor sigue solo literal y dice «Para vincularlo, ciérralo y vuelve a abrirlo». El tipo del campo es fijo durante la vida del ViewModel (regla de I-73).
- Una plantilla de biblioteca que traiga el peralte vinculado abre con el literal guardado y con un aviso propio. El aviso de holguras no cambia.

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

**Escrituras individuales (M-28, sin cambio).**
- Actualizar e Insertar vista individuales pueden escribir solo algunas hermanas y responder Written. Es lo vigente y lo declara esta Proposal.
- En ese caso la observación no se renueva y el editor avisa (§6.3). Las hermanas divergentes siguen bloqueando la lectura y la escritura siguientes.
- Actualizar todo es todo o nada (B-1).

## 5. Semántica de fallo

Todas las filas son fail-closed y visibles, y ninguna deja nada parcial salvo M-28 (§4).

| Caso | Dónde | Resultado |
|---|---|---|
| Efectivo `<= 0`, no finito, variable ausente, tipo incompatible, ciclo, dependencia fallida, expresión inválida, `Rack.*` | Inspección y resolvedor de I-49; admisión de la sesión | Sin resolución ni escritura, con los códigos vigentes |
| Estructural con vínculo del peralte | `SelectiveFormedOnlyBinding` (§5.1) | `IncompatibleHeaderConstruction` / `Deny` / `Blocked` / `Failure`, según el camino |
| Medio frente que cabía y deja de caber | `SelectiveSplitFitGuard` (borrador y commit) | Rechazo total; los defectos previos no cuentan |
| Edición incompatible de una propiedad vinculada no declarada | Reconciliador (§7) | Rechazo tipado, sin documento |
| Observación ausente, rebound o revalued | `PlanSelectiveApply` (§6.1) | Rechazo sin escritura |
| Plan de variables desactualizado | `RegistryCommit.Prepare` (§8) | `Aborted` sin escritura |
| Catálogo vacío con racks en ámbito de la guarda | `RegistryCommit.Prepare` | `Aborted`: falla cerrado, nunca acepta en falso |
| Pendiente sin confirmar | ViewModel | Bloqueo con el texto de la sesión |

`Rack.*` sigue sin admitirse (ADR-0049). Ningún caso usa cero, el último valor válido ni el literal congelado como éxito. Hay una excepción, anunciada: la semilla literal de una plantilla de biblioteca con aviso.

### 5.1 Regla «vinculable solo en formado» (Q-A1)

**Definición.**
- `SelectiveFormedOnlyBinding.Refusal(document)` es incompatible si `HeaderConstruction == StructuralBolted` (la ausencia cuenta como formado) **y** el documento tiene una entrada de `selective.postPeralte` (por presencia).
- No usa `CarriesStructuralCabeceras()` ni la línea de schema: un 3.x con `Formed` explícito es compatible.
- Su forma para el borrador es `Refusal(FrameConstruction, linked)`.
- Es una función pura, del Selectivo y sin registro. Ningún otro archivo repite el predicado.

**Precedencia.** La aplicabilidad se evalúa antes de inspeccionar, retirar o resolver ningún vínculo. Donde hay registro, su acreditación va primero. Así los cinco sitios deciden igual y con el mismo motivo.

**Invocación.**
1. `ResolveWith`, tras `ToDomain()` → `SelectiveEffectiveOutcome.IncompatibleHeaderConstruction`, con propiedad, motivo que nombra el rack y variable persistida. Lo heredan la apertura, `PlanSelectiveApply`, la reconciliación, el preflight, el lote, las métricas, el BOM y la proyección.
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
- Se aplica a la apertura (`AnswerForSelectiveOpen`), al dibujo releído (`PlanSelectiveApply`) y a la proyección confirmada (§6.3).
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
- **Orden:** R0; rebound de R1; reconciliación; un único mensaje con la unión de los revalued. Los textos vigentes no cambian. La etiqueta del peralte es «el peralte del poste», nunca el token.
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
- un texto vinculable que `TryStage` deja en Blocked.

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

**Proyección confirmada.** `RackDesignWritten` gana, como último miembro opcional, `ConfirmedObservation`.
- La calcula el comando que escribió, solo si la respuesta es Written, de este modo:
  1. relee las hermanas;
  2. comprueba que coinciden;
  3. lee el registro;
  4. aplica `Observe(AnswerForSelectiveOpen(…))`, la misma función que la apertura.
- Productores: los adaptadores Selectivo de `RackCadRackDoorCommands` (Aplicar, Insertar y Nuevo) y `RackCadUpdateAllCommands`. En Actualizar todo se calcula dentro de la transacción y solo sobrevive si hay Commit.
- No se añaden comando ni transacción nuevos.

**Renovación.** `MarkWritten(message, json, name, confirmed)`:
- con proyección: el borrador adopta una copia como observación y toma la base de «Modificado»;
- sin proyección: escritura parcial, hermanas distintas o rack que no abre. Se conserva la observación anterior y se avisa: «AutoCAD escribió el rack, pero no se pudo confirmar cómo quedaron sus vínculos; ciérralo y vuelve a abrirlo antes de cambiar vínculos».

**Correlación vigente.** La respuesta tardía, la de otro número o la rechazada no renuevan nada.

**Uso de la observación vigente.** Descartar y `TakeDesignAsEdit` la usan; `_openedStates` desaparece.

**Resultado por caso:**

| Caso | Renovación |
|---|---|
| Actualizar completo | Renueva |
| Actualizar parcial | No renueva y avisa |
| Actualizar todo, Applied | Renueva |
| Actualizar todo, otros resultados | Conserva |
| Insertar vista con redibujo (con o sin colocación) | Renueva |
| Insertar vista sin redibujo | Conserva |
| Primera inserción | Proyección toda literal; R0 queda satisfecho para seguir editando |
| Descartar tras escribir | Equivale a reabrir |
| Segunda edición con expresión | Sin falso conflicto |

## 7. Compatibilidad del clásico (CD-I74-01, AR-I74-06, Q-A4)

1. **Declaración.**
   - Un editor declara una propiedad si su clave figura en los estados finales que entrega.
   - El clásico declara exactamente las dos holguras; su mapa de editores es fijo.
   - La ventana declara todo el catálogo; es un invariante con prueba.
   - Δ-1 se corrige: `BindingIntent` está muerto. El clásico vincula sus holguras por sus estados finales y el reconciliador.
2. **Propiedad vinculada no declarada.** Se comprueba tras aplicar lo declarado y resolver.
   - Con `e` el efectivo reconciliado y `v` el valor del diseño editado, es compatible solo si `v == e` o `v == R(e)`.
   - `R` es una única función con nombre: el contrato de la casilla del clásico. Formatea `"0.###"` invariante y lee con `LocalizedNumberParser`, igual en cualquier cultura (P-39).
   - Igualdad exacta, sin tolerancia.
   - Compatible: fuente y literal intactos, efectivo `e`.
   - Cualquier otro `v` da un rechazo tipado de la escritura entera.
   - `R` no existe en el resolvedor, la inspección, el preflight, el ejecutor, la guarda, `PlanSelectiveApply` ni la ventana. Nunca se persiste ni se dibuja.
   - Se acota por forma (solo propiedades no declaradas), por valor (exacto) y por uso.
3. **Frontera de escritura compartida.**
   - El sistema que se dibuja sigue al efectivo reconciliado. Si este difiere del diseño editado en alguna propiedad del catálogo, el sistema se re-deriva desde `reconciled.Effective` con `SelectiveGeometryResolver`. Si no difiere, se dibuja el sistema del editor y los caminos actuales no cambian. Si no se puede re-derivar, se rechaza sin escribir.
   - El cambio vive en las dos mitades compartidas de `RackSelectivoCommands` (`InsertSelectiveViews`, `ApplySelectiveEdit`), que también usan la ventana y Actualizar todo. No toca la superficie de ningún comando ni del clásico.
   - El dibujo y el BOM salen del mismo efectivo (P-37).
4. **E-1, punto de decisión del paquete del Freeze.**
   - Si `0 < e` y `format(e, "0.###") = "0"` (menos de 0.0005 in, unos 0.013 mm), la caja del clásico muestra «0».
   - El clásico rechaza antes de reconciliar («Peralte de poste inválido.»): no escribe nada, y el vínculo y el literal se conservan.
   - Para ese rack el clásico no puede guardar ni editar otras propiedades. Se edita en la ventana.
   - No lleva código. Se presenta al Coordinador con el Freeze como única excepción a «guardar sin tocar» (AR-I74-06).
5. **Límites S-02 declarados.** Desde el clásico, «Guardar en biblioteca» exporta `R(e)`, y personalizar una cabecera siembra `R(e)`.

## 8. Propagación y guarda de medios frentes (CR-05, Q-A2)

**Caminos reales** (corrige DC-04 y el §4 de V1):
- La página Variables, RACKVARIABLESAPLICAR y Actualizar todo planifican con `ProjectVariablesBatch.Plan`.
- `ChangeDefinition` solo sirve a la ventana clásica de variables (RACKMENU).
- Todos ejecutan en `ProjectVariableMutationExecutor`, en una única transacción: relectura → `RegistryCommit.Prepare` → `TryWrite` → vistas → Commit.

**Guarda.** `SelectiveSplitFitGuard` es pura y está en `VentanaRackCad`.
- `NotFitting(system, catalog, splits)` devuelve los frentes partidos que no caben, por fondo y frente, sobre `SelectiveSegmentFit`.
- `Broken(before, after)` devuelve las claves nuevas.
- Textos: el del borrador sin cambio (`PeralteRefusal`) y el de propagación con el rack (`PropagationRefusal`).
- `KeepingTheSplits` delega en ella sin cambiar comportamiento ni texto. Se resuelven copias, porque los lectores mutan las cabeceras compartidas.

**Acreditación (forma 1 de Codex).** Dentro de la transacción del ejecutor, `RegistryCommit.Prepare(plan, lastRead, currentRacks)` acredita, para cada `RackMutation` cuyo authored base o de salida tenga la entrada `selective.postPeralte`:
1. que el authored releído es el authored base del plan, que ya viaja en sus destinos. Si no, «plan desactualizado»;
2. el **anterior**, como `ResolveAgainst(releído, registro releído)`, tomado de `lastRead` y nunca después de `TryWrite`;
3. el **candidato**, como `ResolveAgainst(AuthoredOutput, registro a escribir)`. Debe coincidir con `EffectiveOutput` en los efectivos del catálogo.

**Disparo.** La guarda se evalúa solo si el `PostPeralte` efectivo cambia (exacto), con el catálogo con el que se dibuja.
- Un cambio que solo toca `PalletTolerance` no se evalúa (EXP-08).
- Sin anterior resoluble (reparación de un vínculo roto) no se evalúa, y queda el aviso vigente de «la geometría puede cambiar».
- Un catálogo vacío con racks en ámbito falla cerrado.

**Rechazo.**
- `MutationExecutionResult.Aborted(texto)` después de `Prepare` y antes de `TryWrite` y de la primera vista: cero escrituras.
- La relectura (:268) también se exige cuando hay racks en ámbito.
- El ejecutor no decide: pasa el catálogo y aborta. Su prohibición de replanificar se mantiene.

**Coherencia.**
- Ningún documento anterior a I-74 tiene la entrada, así que el comportamiento actual no cambia (sin concurrencia general).
- Actualizar desde la ventana ya está cubierto por el revalued de `PlanSelectiveApply`.

**Riesgo declarado.** PREPARE importa bloques de biblioteca antes del rechazo, como ya ocurre en cualquier aborto. No son variables ni vistas.

## 9. Contratos que cambian (M-05) y Consumes / Extends / Introduces

**M-05:**
- `SelectiveDesignRead`: `Opening` y `PostPeralteOptions`.
- `SelectiveDraftSnapshot` y `SelectiveDoorWrite`: `Opening`.
- `RackDesignWritten`: `ConfirmedObservation`.
- `SelectiveEffectiveOutcome`: `IncompatibleHeaderConstruction`.
- `RegistryCommit.Prepare` y su preparación: racks acreditados y «plan desactualizado».
- Reconciliador: rechazo por edición incompatible.
- `RestampResult`: fallo por aplicabilidad.
- `RackOutputVerdict`: `Deny`.
- `LinkedPropertyEditSession`: admisión opcional y `TryUnlink`.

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
- Frontera de escritura de la ventana (I-64 A-14): observación, R0..R2 y proyección confirmada.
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
- **M-08 sí:** sustituye el pin G10-Legacy de I-49 (CD-I74-01) y supera la decisión 12 de I-64 para un campo (CD-I74-02). EXP-01(a) es clase B (Q-A3, Architect R1).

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
| I-05 | Medio frente que cabía y deja de caber ⇒ rechazo total en borrador, propagación, Actualizar y Actualizar todo, con cero escrituras; los defectos previos no cuentan; solo dispara un cambio del peralte efectivo |
| I-06 | La regla §5.1 en sus cinco sitios, con la aplicabilidad primero; H-1 terminal |
| I-07 | Gestos de §4; admisión antes de aceptar; un pendiente bloquea las fronteras; nada escribe el DWG antes de una escritura explícita |
| I-08 | Observación R0..R2, exacta; renovación solo con proyección confirmada |
| I-09 | Geometría, vistas y BOM salen del mismo efectivo, también desde el clásico |
| I-10 | Guardar, reabrir, RACKDUPLICAR e Insertar vista conservan token, fuente y literal; la biblioteca exporta el efectivo; una plantilla vinculada abre literal con aviso; las líneas de schema son pegajosas |
| I-11 | Clearance y Tolerance se comportan igual en ventana, clásico y persistencia |
| I-12 | Una edición literal del general en la ventana llega al documento |
| I-13 | Un rack no insertado, o insertado en el mismo editor, no se vincula; `PlanNewRack` rechaza lo no literal |
| I-14 | «Modificado» cuenta fuente canónica y literal comprometido |
| I-15 | Clásico: propiedad no declarada con `e`/`R(e)` exactos o rechazo; el clásico no gana funciones |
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
| P-10 | I-10 | RACKDUPLICAR y RACKLAYOUT conservan un formado; plantilla de biblioteca con aviso | `SelectiveDuplicationFailClosedTests`; UI `RackCadNewDraftsTests` | C\* / C |
| P-11 | I-07 | Gestos, homónimos, renombre, `Rack.*`, `DependencyFailed` con nombre, coma, Escape, pendiente que bloquea | UI *`SelectivePostPeralteLinkTests`, *`…LinkWindowTests` | C |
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
| P-23 | I-05 | Acreditación y guarda en commit: (a) rompe; (b) defecto previo; (c) solo Tolerance; (d) plan desactualizado; (e) candidato ≠ efectivo; (f) orden de fuente; reparación de un formado; catálogo vacío | `RegistryCommitAccreditationTests`, `MultiPropertyRealProofTests`, `ProjectVariableMutationExecutorTests` | C |
| P-24 | I-06 | Matriz de 9 casos idéntica en los cinco sitios; guarda de fuente con predicado único; precedencia; controles | *`SelectivePostPeralteApplicabilityTests`, `SelectiveEffectiveDesignResolverTests`, `SelectiveDuplicationFailClosedTests`, `ProjectVariableMutationPreflightTests` | C |
| P-25 | I-15 | Clásico sin tocar: vínculo y literal conservados | UI *`SelectiveClassicLinkedPeralteTests`; *`LinkedPropertyUndeclaredEditTests` | C\* |
| P-26 | I-15 | Incompatible rechazado; `e` y `R(e)` aceptados | ídem | C\* |
| P-27 | I-02, I-11 | Holguras: mismo documento que en la base (K); peralte congelado si no se declara (C\*) | `SelectiveAuthoredCarrierAdoptionTests` | K / C\* |
| P-28 | I-08 | Dependencia nueva cambiada (resultado distinto, borrada, ciclo, ≤ 0) | `SelectiveRackDoorTests`, `LinkedPropertyReconcilerTests` | C |
| P-29 | I-08 | Desvincular con X 3→4: rechazo; control con X = 3 | `SelectiveRackDoorTests` | C |
| P-30 | I-08 | Actualizar → segunda edición con expresión sin falso conflicto; `ConfirmedObservation` = `Observe(Open(reconciliado))` | `SelectiveRackDoorTests`, `SelectiveEditorOpenTests`; UI | C |
| P-31 | I-05 | Actualizar todo con un consumidor inválido entre varios: Commit 0, `Failed`, «No aplicado» | `ProjectVariablesBatchTests`, `UpdateAllRunTests` | C |
| P-32 | I-13 | Rack nuevo, Duplicar, biblioteca y tras la inserción: solo literal; `PlanNewRack` con texto neutro | UI; `SelectiveDoorInsertionTests` | C |
| P-33 | I-14 | «Modificado» con igual geometría: literal 3 → `=A` (3), A → B, expresiones canónicas, desvincular, reversión; Actualizar, Actualizar todo, Descartar, cierre, lista, «Editar aquí» | UI `RackCadSelectiveEditorTests`, `RackCadSelectiveWindowTests`, `RackCadUpdateAllTests` | C |
| P-34 | I-08 | Renovación: completa, parcial (avisa), tardía, otro número, rechazada, Insertar vista con y sin redibujo, primera inserción, Descartar tras escribir; Actualizar todo según su resultado | UI `RackCadSelectiveWindowTests`, `RackCadUpdateAllTests`; `UpdateAllRunTests`; guardas de orden de Plugin en `SelectiveRackDoorTests` | C |
| P-35 | I-02 | Carrier aislado; reconciliación pura con éxito y con rechazo; `Saved` intacto; `ExtensionData` de entrada conservado; línea y minor | *`SelectiveAuthoredCarrierIsolationTests` | C |
| P-36 | I-02 | Tabla de desconocidos preservados o rechazados; pin de que el preflight no muta | *`SelectiveAuthoredCarrierIsolationTests` | K |
| P-37 | I-09 | Clásico con peralte vinculado de más de tres decimales y otra edición: dibujo = efectivo reconciliado = BOM | *`SelectiveReconciledSystemTests`; UI | C |
| P-38 | I-15 | E-1: el clásico rechaza antes de reconciliar | UI *`SelectiveClassicLinkedPeralteTests` | K |
| P-39 | I-15 | La caja del clásico se lee como `R(e)` en invariante, en-US, es-MX, es-ES, de-DE y fr-FR | `LocalizedNumberParserTests` | K |
| P-40 | I-15 | El clásico no gana funciones; sustituye el pin G10 y conserva `PalletToleranceEditorTests:169-185, 253-261` | `G10LegacyEditorCharacterizationTests` | K |
| P-41 | I-06 | Puerta de salida: `Deny` + `HandlerBlockedReason`; controles: estructural válido, formado 3.x vinculado, `Formed` explícito, catálogo ausente, mezcla | `StructuralRackEntryTests` | C |
| P-42 | I-07 | Admisión de la sesión (rechazo sin cambio, efectivo exacto por gesto, sin delegado idéntico) y `TryUnlink` (sano exacto, roto rechazado) | `LinkedPropertyEditSessionTests` | C |
| P-43 | I-07, I-14 | Atomicidad de `SetPostPeralteSource` y `RestoreLastValid` con estados vinculados | *`SelectiveLinkedPeralteDraftTests` | C |

**Conteo:** 37 obligaciones conductuales (C y C\*) y 7 caracterizaciones (K); P-21 absorbida. El mapa ejecutable método a método se versiona en la evidencia del gate antes del RED.

## 13. Allowlist definitiva propuesta

**Application**

| Carpeta | Archivos |
|---|---|
| `ProjectVariables/` | `ProjectPropertyIds.cs`, `SelectiveLinkedProperties.cs`, `LinkedPropertyReconciler.cs`, `LinkedPropertyEditSession.cs`, `RegistryCommit.cs`, `SelectiveLinkedPropertyKernel.cs` |
| `Persistence/` | `SelectivePalletDesignDocument.cs` (`WithDesign` y helpers), `RestampResult.cs` |
| `Systems/Selective/` | `SelectiveEffectiveDesignResolver.cs`, `SelectiveEffectiveResolution.cs`; nuevos `SelectiveFormedOnlyBinding.cs`, `SelectiveOpeningObservation.cs` |
| `ComputedParameters/` | `RackOutputVerdict.cs` |
| `VentanaRackCad/` | `SelectiveDraftEditor.cs`, `SelectiveDraftEditor.AllPosts.cs`, `RackCadRackDoor.cs`, `SelectiveDoorInsertion.cs` (texto); nuevo `SelectiveSplitFitGuard.cs`; un helper de sistema reconciliado, junto a `SelectiveGeometryResolver` o en `VentanaRackCad` |

**UI (`VentanaRackCad/`)**
- `SelectiveEditorViewModel.cs`, `.AllPosts.cs`, `.Insert.cs`, `.Drafts.cs`.
- Nuevo `SelectiveLinkedFieldItem.cs`.
- `SelectiveEditorView.xaml` y `.xaml.cs`.
- `RackCadWindowViewModel.UpdateAll.cs` (:516-524, :735).
- `RackCadWindowViewModel.Drafts.cs` (aviso de plantilla).
- **`RackCadWindowViewModel.cs` (:508-511, :576-579, :903): compartido con Largueros**, según CD-I74-10 (§14).

**Plugin**
- `ProjectVariableMutationExecutor.cs`: condición de relectura, catálogo y aborto.
- `VentanaRackCad/RackCadRackDoorCommands.cs` y `VentanaRackCad/RackCadUpdateAllCommands.cs`: solo los adaptadores Selectivo de la proyección confirmada.
- `RackSelectivoCommands.cs`: **solo las dos mitades compartidas** `InsertSelectiveViews` y `ApplySelectiveEdit`. No es un archivo exclusivo del clásico, y ni la superficie de los comandos ni el clásico cambian.

**Pruebas**
- Las clases de §12.
- Los siete pines que cuentan dos entradas:
  - `G10LegacyEditorCharacterizationTests.cs:95-102`;
  - `LinkedPropertyFoundationTests.cs:147-158`;
  - `LinkedPropertyKernelTests.cs:625-634`;
  - `MultiPropertyRealProofTests.cs:222-236, 788`;
  - `PalletToleranceRealProofTests.cs:156-166, 494-506`;
  - UI `SelectiveDraftEditorEquivalenceTests.cs:170, 235, 435`.
- `SelectiveWindowFixtures.cs`: helpers y parámetro `linkable`, con `false` por defecto.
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
1. Versionar el mapa ejecutable.
2. RED de las 37 conductuales sobre la base, o sobre la base más la entrada de catálogo para las C\*.
3. Implementación en el orden: Application → sesión → ViewModel → cableado → vista → Plugin.
4. Focales Core y UI.
5. Builds Debug de UI y Plugin.
6. Core Full y UI Full.

**Cierre de G1:** commit limpio + CI del push exacto + revisión del Coordinador. Una corrida operativa sirve a cualquier otra obligación cuyo SHA, clase y alcance coincidan.

**Después de G1:** READY-01..09 en orden (READY-06 = conformidad del Architect y del Coordinador antes del Candidato), evidencia propia del Candidato y Owner Validation.

**Matriz de Owner Validation**
- Disparo: Candidato con READY-01..09.
- Responsable: Owner.
- Herramientas: DLL Debug del worktree y guía §7.2.
- Hito: aprobación del Candidato.

| OV | Datos | Escenario | Esperado |
|---|---|---|---|
| OV-01 | Nuevo | Dos Selectivos formados insertados; variable Length 3 in; vincular ambos generales en la ventana; un poste propio de 4.5 in; variable a 3.5 in desde la página Variables | Heredados a 3.5 en ambos; 4.5 intacto; vistas y BOM coherentes |
| OV-02 | Nuevo | Vincular por fórmula, cambiarla, renombrar la variable, guardar y reabrir el DWG, desvincular | Fuente y expresión sobreviven; desvincular deja el efectivo completo |
| OV-03 | Nuevo | Medio frente sensible: (a) variable que lo rompe desde Variables y desde Actualizar todo; (b) misma edición en la ventana; (c) cambio válido aparte y Deshacer | (a) Rechazo con rack y frente, nada escrito, rollback; (b) rechazo en el campo; (c) Deshacer devuelve todo |
| OV-04 | Nuevo | Selectivo estructural; intentar pasar a estructural un formado vinculado; desvincular y repetir | Peralte del perfil; transición rechazada hasta desvincular |
| OV-05 | Nuevo | Dos borradores abiertos; cambiar la variable por RACKVARIABLES; Actualizar todo; reabrir y Actualizar | Rechazo y reabrir, todo o nada; después escribe |
| OV-06 | Legacy (DWG anterior a I-74 con holguras vinculadas) y nuevo | RACKEDITAR sobre un rack con peralte vinculado: guardar sin tocar; cambiar otra propiedad; cambiar el peralte; abrir y guardar el legacy | Vínculo y literal conservados; otra edición escrita con el efectivo completo; cambio del peralte rechazado; legacy sin cambios |
| OV-07 | Nuevo | Confirmación: Actualizar y segunda edición de fuente; Descartar tras escribir; Insertar vista de un rack vinculado; RACKBOMTOTAL | Sin falso conflicto; Descartar muestra la fuente escrita; la vista nueva conserva el vínculo; el BOM coincide con el dibujo |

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

## 16. Delta frente a V1 y disposición por hallazgo

| Hallazgo | Disposición en V2 |
|---|---|
| CR-I74-01 | §6.2, I-14, P-33 |
| CR-I74-02 | §6.1 (efectivo en la observación; R1 también con final literal; literal que se congela), P-22, P-28, P-29 |
| CR-I74-03 | §6.3 (proyección confirmada en la respuesta, alternativa acreditada); §4 y §5 declaran M-28; P-30, P-34 |
| CR-I74-04 | §5.1, punto 2 (`Deny` en la puerta); P-41; R-4 de V1 retirado |
| CR-I74-05 | §8 (acreditación en `RegistryCommit.Prepare` con anterior y candidato de la misma relectura); corrige DC-04; P-23, P-31 |
| AR-I74-06 | §7.3 (re-derivación en las mitades compartidas) y §7.4 (E-1, decisión del Freeze); P-37..P-39 |
| AR-I74-07 | §3 (carrier aislado, entradas conservadas, desconocidos); §5.1 en reparación, duplicación y biblioteca; P-10, P-24, P-35, P-36 |
| AR-I74-08 | §4 (gestos, admisión previa, `TryUnlink`, opciones y contexto de una acreditación, sintaxis, pendiente que bloquea); P-11, P-42, P-43 |
| AR-I74-09 | §12 (clasificación y conteos), §15 (cierre de G1, READY-06, matriz OV con disparo, datos, responsable y hito; OV-03 con operación aparte para Deshacer) |
| Q-A1..Q-A5 | Adoptadas tal como las resolvió el Architect R1 |
| Nuevos de la sesión | H-1 (§5.1); `FinalStatesFor`/`RestoreLastValid` (§6.2); `BindingIntent` muerto (§7.1); M-06 pasa a **sí** (§10); siete pines (§13) |

**Para la re-revisión:**
- Confirmar M-06 = sí por la admisión de la sesión.
- Aceptar E-1 como punto de decisión del paquete del Freeze.
