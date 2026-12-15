# I-74-L02 — Proposal V1 (Lote 02: holguras vinculables en la ventana RackCad, Selectivo)

Estado: **SUSTITUIDA** por la [V2](I-74-L02-proposal-v2.md) tras la [revisión R1 del Architect](../automation/evidence/I-74-L02-architect-r1.md) (CHANGES REQUIRED). Arquetipo **FOUNDATION EVOLUTION** (CD-L02-11, CD-L02-20). Base de producto
`50bac487` (= `f8ef8d45`, el Candidato del Lote 01; solo cambia `docs/`).
- Fuentes:
  - [contrato](I-74-L02-holguras-y-medidas-vinculables.md) §2 y [decisiones](../automation/decisions/I-74-L02.md) §§4-6 (alcance y
    condiciones del Coordinador; condición 8: el alcance sale de aquí, no de las tablas del cuerpo del Discovery);
  - [Discovery delta](I-74-L02-discovery-delta.md), revisión 1, Δ-0, Δ-1 y Δ-4;
  - Freeze del Lote 01: [Proposal V5](I-74-proposal-v5.md) (blob `69994eb2`), que esta Proposal extiende y cuyo vocabulario usa (R0..R3, `A₀`,
    `Opening`, admisión, texto vivo, «Modificado»).
- Lo congelable es lo de LIFECYCLE §6. Nombres de helpers y archivos son orientativos, salvo donde una guarda de texto vigente los fija.
- Un punto de decisión, **X-L02-1** (§7), es materia del Coordinador con el Architect (condición 4); no forma parte de la Proposal.

## 1. Alcance y no-objetivos

**Alcance.**
1. Las dos holguras ya registradas, `selective.palletTolerance` («Holgura horizontal») y `selective.verticalClearance` («Holgura
   vertical»), editables en la ventana RackCad como el peralte del Lote 01: literal, referencia `=Variable` o fórmula; se ven la fuente, la
   expresión y el efectivo; se desvinculan. Solo para un rack ya insertado y abierto desde el dibujo (CD-I74-08).
2. La guarda de medios frentes cubre también la holgura horizontal: en el borrador, en R3 (Actualizar, Insertar vista, Actualizar todo) y en
   la propagación (página Variables, RACKVARIABLESAPLICAR, Actualizar todo, ventana clásica de variables). Corrige EXP-08 del Lote 01.
3. El dominio de cada propiedad vinculable es un dato de su descriptor (ADR-0043 D2; D-L02-01 (a)): `> 0` para el peralte, `>= 0` para las
   dos holguras; siempre finito.
4. Una sola tabla de etiquetas por propiedad, que sustituye las tres que hay (corrige que la página Variables llame «Otra propiedad» a un
   vínculo del peralte, §4.5).

**No-objetivos.**
- El fondo de tarima y la altura del larguero de piso (Lote 03, decisiones §5).
- Funciones nuevas en el clásico o cambios en archivos `RackSelectiveWindow*` (ADR-0052, CD-I74-01).
- Una guarda de alturas para la holgura vertical (D-L02-05, `ideas-futuras.md`).
- Vincular un rack no insertado; refresco automático de borradores; normalizar el mapa vacío `{}`; H-1; R-6.
- Cambios en el Plugin, en el schema, en los DTO persistidos o en `ProjectVariableMutationPreflight` (la regla `Length > 0` de una variable
  no cambia).

## 2. Autoridades

| Dato | Autoridad única |
|---|---|
| Identidad y tipo de cada propiedad | El catálogo cerrado `SelectiveLinkedProperties` (sin entradas nuevas) |
| Dominio de cada propiedad | El campo `Domain` de su descriptor, un dato (`Positive` o `NonNegative`). El juicio es una función pura, `LinkedPropertyDomains.Accepts(domain, value)` = finito y (`> 0` o `>= 0`); el descriptor sigue sin reglas |
| Efectivo | `SelectiveEffectiveDesignResolver` (I-47/I-49), sin cambio |
| Qué propiedades entran en el encaje de los medios frentes | `SelectiveSplitFitGuard.Inputs`, la única lista: `selective.postPeralte` y `selective.palletTolerance`, en ese orden, cada una con la causa que se nombra al rechazar. La conoce la guarda porque es la autoridad del encaje (`SameFit` ya depende de `BeamLength`, del troquel y del peralte) |
| Medio frente que cabe | `SelectiveSegmentFit`, a través de `SelectiveSplitFitGuard` (sin cambio) |
| Aplicabilidad «solo formado» | `SelectiveFormedOnlyBinding`, solo para el peralte (sin cambio) |
| Etiquetas de una propiedad | Una tabla `SelectiveLinkedPropertyLabels` (título y forma con artículo), que sustituye a `LinkedPropertyReconciler.Label`, `RackCadRackDoor.LinkedLabel`/`Ordered` y `VariablesPageViewModel.PropertyLabel` |
| Campos de la ventana que editan una propiedad del catálogo | Una tabla del ViewModel, `LinkableFields`: clave del campo, título, unidad y pista, por `PropertyId` |
| Valor de una propiedad en el borrador | Un solo par `ValueOf(PropertyId)` / `PutValue(PropertyId, double)` del borrador, que sustituye a las ramas por propiedad de Draft:155-157, 199-200, 901-910, 1259-1261 |

Un censo prueba que las tres tablas nuevas (`LinkableFields`, etiquetas y el par del borrador) cubren exactamente el catálogo, y que
`Inputs` es un subconjunto suyo (§12, P-L02-18).

## 3. Persistencia

- **Sin schema, DTO, tokens ni campos nuevos.** Las holguras ya persisten su literal y su entrada de `PropertyValues` (Δ-1, DC-03).
- Vincular desde la ventana promueve la línea como hoy (`ResolveWriteVersion(…, true)`); el carrier aislado, `WithDesign` por descriptor y la
  reconciliación pura del Lote 01 ya recorren todo el catálogo y no cambian.
- Una fórmula de holgura guardada que evalúa a 0 era un vínculo roto (`RepairableDomain`); pasa a ser sano con efectivo 0 (M-03, §4.4). El
  documento no cambia: cambia cómo se lee.

## 4. Comportamiento observable

### 4.1 Ventana, rack existente abierto desde el dibujo

- «Lo esencial › Larguero y holguras»: «Holgura horizontal» y «Holgura vertical» son editores vinculables, el mismo
  `SelectiveLinkedFieldItem` del peralte, en el sitio y con las claves de hoy (`tolerance`, `clearance`).
- Opciones y contexto salen de una sola acreditación por propiedad, `LinkedPropertyOptions.ForProperty(p, registro)`, en la misma lectura que
  hoy hace la del peralte. `SelectiveDesignRead.PostPeralteOptions` pasa a `LinkedOptions`, un mapa por `PropertyId` de todo el catálogo
  (M-05; llamadores actualizados).
- El ítem de una propiedad existe si sus opciones son utilizables. Si no:
  - una holgura literal sigue siendo un número `>= 0` como hoy;
  - una holgura vinculada sigue de solo lectura con `LinkedReadOnlyReason` (sin cambio).
- Confirmaciones, Escape, texto vivo, «Modificado», Descartar, cierre y fronteras de escritura: **las de V5 §4, por propiedad**.
  - Con texto vivo en cualquier ítem, Actualizar, Insertar vista, Actualizar todo y el cambio de tipo de cabecera se bloquean con el título
    del primer ítem pendiente, en el orden de la ventana, + «: » + el error de `TryStage` (para el peralte, el texto de hoy).
  - «Modificado» cuenta fuente y literal comprometido de cada propiedad, como ya hace con las tres (V5 §6.2).
- **Admisión** (una vez por confirmación, en `CommitState`), por un método atómico del borrador, `AdmitLinked(p, candidato, efectivo)`:
  1. dominio del descriptor; rechazo con «<Título>: debe ser un número mayor que cero» o «… mayor o igual que cero» (para el peralte, el
     texto vigente `InvalidAllPostsPeralteText`);
  2. si `p` es el peralte, `SelectiveFormedOnlyBinding` (sin cambio);
  3. si `p` está en `Inputs` y hay diseño y sistema, la guarda sobre una copia con `PutValue`. Para el peralte se mantiene la excepción del
     estructural (su peralte lo da el poste); la holgura horizontal se guarda también en estructural.
- **Escritura**: `SetLinkedSource(p, estado, efectivo)`, atómica como `SetPostPeralteSource` (V5 P-43): fuente, literal, diseño y sistema
  cambian juntos o nada. `SetPostPeralteSource` y `AdmitPostPeralte` quedan como llamadas a la forma general, con su comportamiento y textos.
- **Desvincular** materializa el efectivo completo, como el peralte (`TryUnlink`).
- **Escritores literales mientras gobierna una fuente.** Para las holguras, el único escritor literal de la ventana es su propio campo, que
  pasa a ser el ítem. `Recompose` falla cerrado si cualquier propiedad vinculada diverge de su valor en el borrador (hoy solo el peralte).
- Sintaxis numérica y textos de la fórmula: los de V5 §4, con el título de la propiedad. «La fórmula no da un peralte válido: debe ser un
  número mayor que cero.» pasa a «La fórmula no da <un/una> <título> válid<o/a>: …» con el dominio del descriptor; para el peralte, idéntico.
- Nada escribe el DWG hasta Actualizar, Insertar vista o Actualizar todo.

### 4.2 Ventana, rack nuevo, «Duplicar» o plantilla de biblioteca

- Las holguras siguen siendo literal (`>= 0`) y su pista acaba en el `LinkLaterText` del peralte: «Se vincula una vez insertado el rack.» o,
  tras la primera inserción, «Para vincularlo, ciérralo y vuelve a abrirlo.» El tipo del campo es fijo durante la vida del ViewModel (I-73).
- Una plantilla con holguras vinculadas abre con su literal y el aviso de holguras de hoy, sin cambio.

### 4.3 Clásico (RACKEDITAR), sin tocar sus archivos

- Declara y edita los vínculos de las holguras como hoy (I-48). El único cambio que ve es el del dominio (§4.4): una fórmula que da 0 deja de
  estar rota.
- Vincular la holgura horizontal desde el clásico no pasa por la guarda en el acto de vincular (X-L02-1, §7). Los cambios de variable
  posteriores sí, por la propagación (§8).

### 4.4 Dominio

- Peralte: `> 0` (sin cambio). Holguras: `>= 0`, igual que su literal en la ventana (`SelectiveEditorViewModel.cs:2954`) y en el clásico.
- Lo aplican, leyéndolo del descriptor: la inspección (`BindingInspection`, hoy `:324`, `:441` con `:493`), la autoría de expresiones
  (`LinkedPropertyExpressionAuthoring`, hoy `:155`, `:175`, por su contexto o por sus opciones) y la admisión de la ventana (§4.1).
- Consecuencia (M-03): una holgura `=X-3` con X = 3 es sana con efectivo 0 en la ventana, en el clásico, en la propagación y en el
  diagnóstico; antes era `RepairableDomain`. Una referencia directa sigue sin poder dar 0, porque una variable `Length` es `> 0`.

### 4.5 Etiquetas

- La tabla única da «Holgura vertical» / «la holgura vertical», «Holgura horizontal» / «la holgura horizontal», «Peralte del poste» / «el
  peralte del poste», y el orden de enumeración vigente (vertical, horizontal, peralte; después cualquier otra).
- Cambia un texto visible: los rechazos de la reconciliación y de R1/R2 decían «la tolerancia horizontal» y pasan a «la holgura
  horizontal», el nombre del campo en la ventana. El clásico rotula su campo «Tolerancia horizontal»
  (`RackSelectiveWindow.xaml.cs:471, 2855, 3111`) y no cambia (sus archivos quedan fuera); un rechazo de la reconciliación que vea al guardar en
  el clásico dirá «la holgura horizontal» (punto 4 de §16).
- Corrige un hueco del Lote 01: la página Variables lista un vínculo del peralte como «Otra propiedad» (`VariablesPageViewModel.cs:1158`,
  usado en `:649`).

### 4.6 Propagación

- Un cambio de variable que mueve el peralte **o la holgura horizontal** efectivos de un rack y deja sin caber un medio frente que cabía
  rechaza **toda** la mutación; el diagnóstico nombra el rack, los frentes y lo que cambió. No se escriben ni variables ni vistas. En
  Actualizar todo, «Variables» queda `Failed` y el resto «No aplicado».
- La holgura vertical no entra en el encaje: no dispara nada (D-L02-05).

## 5. Semántica de fallo

Las filas de V5 §5 siguen vigentes. Cambian o se añaden:

| Caso | Dónde | Resultado |
|---|---|---|
| Efectivo fuera del dominio del descriptor (`<= 0` para el peralte; `< 0` para una holgura), no finito | Inspección, autoría, admisión | Los códigos vigentes (`RepairableDomain`, `Domain`); para las holguras el umbral es 0 incluido |
| Holgura horizontal que deja sin caber un medio frente que cabía | Admisión del borrador, R3 y `RegistryCommit.Prepare` | Rechazo total, sin escritura; los defectos previos no cuentan |
| Pendiente sin confirmar en una holgura | ViewModel | Bloqueo con «<Título>: » + el texto de la sesión |
| Propiedad vinculada que diverge de su valor en el borrador | `Recompose` | Falla cerrado (hoy solo el peralte) |

## 6. Ventana: observación y confirmación

- R0..R2 y la confirmación vinculada a lo persistido ya recorren todo el catálogo (Δ-1, «Lo genérico ya existe»): sin cambio.
- `LinkedOptions` se renueva con la confirmación igual que hoy `PostPeralteOptions` (V5 §6.3): cada ítem hace `Reset(estado, opciones)`.
- **R3** (`PlanSelectiveApply`): se dispara si alguna propiedad de `Inputs` es pertinente y su efectivo de la apertura y el reconciliado
  difieren (hoy solo el peralte). `FitRefusal` nombra lo que cambió; con solo el peralte, el texto de hoy.
- `StaleDraftText`: «El borrador no coincide con lo que se dibujaría con <etiquetas de lo que cambió> vigente(s). No se escribió nada.»; con
  solo el peralte, el texto de hoy.

## 7. Clásico y el punto de decisión X-L02-1

- El clásico no gana funciones. Sus archivos no cambian. Se caracterizan (condición 6) los documentos con holguras vinculadas desde el
  clásico: abrir, guardar sin tocar, editar otra propiedad, insertar vista y propagar dan lo mismo que en la base, salvo los dos cambios M-03
  declarados (el rechazo de la guarda en la propagación y la fórmula que da 0).
- **X-L02-1 (Coordinador con el Architect).** El acto de vincular la holgura horizontal en el clásico, o de cambiarla literal, no pasa por la
  guarda: el clásico solo avisa al abrir de los medios frentes que no caben (`RackSelectiveWindow.xaml.cs:2800-2809`) y no rechaza ninguna
  edición (MEASURED). Cubrirlo exigiría tocar el clásico o sus mitades compartidas (`ApplySelectiveEdit`, `InsertSelectiveViews`). La
  Proposal propone **no cubrirlo**: es el comportamiento vigente del clásico para la misma holgura literal, no una regresión, y el clásico es
  legacy (ADR-0052). Queda caracterizado (P-L02-16) y como residual en `ideas-futuras.md`. Si el Coordinador no lo acepta, vuelve como cambio
  material.

## 8. Propagación y guarda

Sobre V5 §8, cambian tres cosas:
- **Ámbito.** Una `RackMutation` está en ámbito si su `AuthoredOutput`, o el authored de alguno de sus destinos, tiene la entrada de alguna
  propiedad de `Inputs` (por presencia). `RequiresReread` usa el mismo predicado.
- **Disparo** (paso 5). Para cada propiedad de `Inputs`, en su orden, se compara el efectivo exacto del anterior acreditado (`A` o `A₀`) con
  el de `C`. Sin ningún cambio, el rack pasa. El paso 6 (`SameFit(E, C)` y `Broken(Fit(A), Fit(E))`) no cambia.
- **Texto.** `PropagationRefusal` nombra lo que cambió: «… con el peralte del poste que le daría» (texto de hoy), «… con la holgura
  horizontal que le daría» o «… con el peralte del poste y la holgura horizontal que le daría», seguido de las causas de `Inputs`
  («porque cada poste intermedio ocupa más con más peralte», «porque el largo del larguero depende de la holgura horizontal»). El
  recordatorio de reparar dice «su peralte», «su holgura horizontal» o «su peralte y su holgura horizontal».

Consecuencias:
- La prueba `UN_CAMBIO_QUE_SOLO_MUEVE_LA_TOLERANCIA_NO_DISPARA_LA_GUARDA` se invierte: el mismo caso da `Blocked` con `PropagationRefusal`
  (RED sobre la base). Se conserva el control de defecto previo.
- Un rack con la entrada de la tolerancia y sin la del peralte entra en ámbito (hoy no).
- Un rack con solo la entrada de la holgura vertical sigue fuera de ámbito.
- El ejecutor, los adaptadores del Plugin y las mitades compartidas no cambian.

## 9. Contratos que cambian (M-05) y Consumes / Extends / Introduces

**M-05:**
- `SelectiveLinkedPropertyDescriptor`: miembro `Domain` (parámetro nuevo del constructor; las tres entradas lo declaran).
- `SelectiveDesignRead`: `PostPeralteOptions` → `LinkedOptions` (mapa por `PropertyId`).
- `SelectiveDraftEditor`: `AdmitLinked`, `SetLinkedSource`, `ValueOf`/`PutValue`; `AdmitPostPeralte` y `SetPostPeralteSource` delegan.
- `SelectiveSplitFitGuard`: `Inputs` y la forma general del rechazo del borrador; `PeralteRefusal` y `PropagationRefusal` dan el texto de
  hoy cuando solo cambia el peralte.
- `LinkedPropertyExpressionAuthoring`: el dominio llega por su contexto o por sus opciones.
- `RegistryCommit`: ámbito y disparo por `Inputs`.

**Consumes:** I-74 Lote 01 (V5), I-47/ADR-0034, I-48 (sesión de edición, holguras del clásico), I-49/ADR-0043 (D2), I-64/ADR-0052,
ADR-0049.

**Extends:**
- Fundación vinculable de I-48: el descriptor gana el dominio como dato (ADR-0043 D2), sin ganar reglas.
- Campo vinculable de la ventana del Lote 01: de una propiedad a todo el catálogo.
- Guarda de medios frentes del Lote 01: de una entrada a la lista `Inputs`.
- La entrada factual de FOUNDATIONS se actualiza antes de READY-04.

**Introduces:** nada transversal. `LinkedPropertyDomains` y `SelectiveLinkedPropertyLabels` son tablas puras de la fundación vinculable.

## 10. Materialidad y EXP

- **M-01 sí:** el dominio sale del descriptor; las holguras ganan fuente editable en la ventana.
- **M-02 no:** sin persistencia nueva (CD-L02-20).
- **M-03 sí:** holguras editables en la ventana; guarda de la tolerancia en la propagación y en la ventana; fórmula de holgura que da 0 pasa
  a sana; textos «tolerancia horizontal» → «holgura horizontal»; la página Variables nombra el peralte.
- **M-04 sí:** el rechazo nuevo de la guarda (§5).
- **M-05 sí:** §9.
- **M-06 sí:** dominio como dato del descriptor.
- **M-07 no.**
- **M-08 sí** (condición 7):
  - modifica los invariantes I-05 («solo dispara un cambio exacto del peralte efectivo») e I-11 («Clearance y Tolerance se comportan igual
    en ventana, clásico y persistencia») del Freeze del Lote 01, y CD-I74-05 (la guarda solo para el peralte);
  - amplía a las dos holguras la superación de la decisión 12 de I-64 que CD-I74-02 hizo para «solo ese campo» (el peralte). Lo cubre el
    alcance que el Owner aceptó (contrato §2, decisiones §5) y se registra en el Freeze delta;
  - alinea el código con ADR-0043 D2, sin ADR nuevo.

**EXP:** EXP-01 A, cerrada por autoridad con D-L02-01 (a) (§4.4); EXP-02 revocada; EXP-03, 04 (condicionada: el efectivo sale del
resolvedor único y la propagación no reescribe el authored), 05 y 07 negativas; EXP-06 y EXP-08 activadas y resueltas por §8; EXP-09
cerrada. Sin clase A abierta.

## 11. Invariantes

| Inv. | Enunciado |
|---|---|
| L-01 | El catálogo no gana entradas; el descriptor gana solo el dato `Domain`; las tres tablas nuevas cubren exactamente el catálogo |
| L-02 | Un efectivo se admite si y solo si `LinkedPropertyDomains.Accepts(descriptor.Domain, valor)`, en inspección, autoría y admisión; el dominio de cada descriptor es el de su literal en la ventana |
| L-03 | Cada holgura en la ventana se comporta como el peralte de V5 §4 (confirmaciones, admisión una vez por confirmación, texto vivo, «Modificado», Descartar, desvincular con el efectivo completo, atomicidad) |
| L-04 | (sustituye I-05 de V5) Medio frente que cabía y deja de caber por un cambio exacto del efectivo de alguna propiedad de `Inputs` ⇒ rechazo total en el borrador, R3 y la propagación, con cero escrituras; los defectos previos no cuentan |
| L-05 | (sustituye I-11 de V5) Las holguras persisten y se reconcilian igual en ventana y clásico; la ventana las edita y el clásico no cambia |
| L-06 | Con solo el peralte en juego, todos los textos y comportamientos del Lote 01 son idénticos |
| L-07 | Sin vínculo, ningún rack cambia de dibujo ni de comportamiento (salvo los textos de §4.5) |
| L-08 | Nada escribe el DWG antes de una escritura explícita; el Plugin no cambia |

Los invariantes I-01..I-04, I-06..I-10 e I-12..I-17 de V5 siguen vigentes; I-05 e I-11 los sustituyen L-04 y L-05.

## 12. Obligaciones de prueba

Leyenda de V5 §12: **C** conductual con RED sobre la base; **C\*** conductual con RED retirando la corrección; **K** caracterización.

| P | Inv. | Qué | Clase (nueva *) | Tipo |
|---|---|---|---|---|
| P-L02-01 | L-01, L-02 | Censo del dominio: peralte `Positive`, holguras `NonNegative`; `Accepts` con 0, -0, negativo, NaN, ±∞ | *`LinkedPropertyDomainTests` | C |
| P-L02-02 | L-02 | Inspección: holgura `=X-3` con X = 3 → sana, efectivo 0; peralte igual → `RepairableDomain`; holgura `=X-4` → `RepairableDomain` | `BindingInspectionTests` o equivalente | C |
| P-L02-03 | L-02 | Autoría: la misma tabla por contexto y por opciones | `LinkedPropertyExpressionAuthoringTests` | C |
| P-L02-04 | L-02 | El dominio del descriptor es el del literal de su campo en la ventana: 0 admitido en las holguras, rechazado en el peralte, por el literal y por el ítem | UI *`SelectiveHolguraLinkTests` | C |
| P-L02-05 | L-03 | Holgura literal 2.5 + Enter → documento 2.5; referencia; fórmula; desvincular materializa el efectivo completo; guardar y reabrir conservan | UI *`SelectiveHolguraLinkTests`; Core *`SelectiveLinkedHolguraDraftTests` | C |
| P-L02-06 | L-03 | Texto vivo en cada holgura: bloquea Actualizar, Insertar vista, Actualizar todo y el cambio de cabecera con «Holgura horizontal: …»; «Modificado»; Escape; Descartar; el cierre pregunta | UI *`SelectiveHolguraLinkWindowTests` | C |
| P-L02-07 | L-03, L-04 | Admisión: tolerancia que rompe un medio frente → rechazo en el campo, nada cambia; la misma en estructural → rechazo; holgura vertical cualquiera → sin guarda; peralte sin cambio | *`SelectiveLinkedHolguraDraftTests` | C |
| P-L02-08 | L-03 | Atomicidad de `SetLinkedSource` por propiedad, con estados vinculados (P-43 de V5 generalizada) | ídem | C |
| P-L02-09 | L-04 | R3: dibujo literal con F1 que cabe con la tolerancia 2 y no con 1.5; X = 1.5; borrador vinculado a X → `CanWrite` falso, motivo con F1; igual por Insertar vista. Controles: defecto previo, X = 2, catálogo nulo con disparo → rechaza, solo la holgura vertical se mueve → escribe | `SelectiveRackDoorTests`, `SelectiveDoorInsertionTests` | C\* |
| P-L02-10 | L-04 | Propagación: la prueba de la tolerancia invertida (`Blocked`, `PropagationRefusal` con rack, frente y «holgura horizontal»); rack solo con la entrada de la tolerancia → en ámbito y `Blocked`; solo la vertical → fuera de ámbito; `A₀` con la tolerancia; Actualizar todo `Failed`/«No aplicado»; cero escrituras; los dos cambian a la vez → texto con los dos | `RegistryCommitAccreditationTests`, `ProjectVariablesBatchTests`, `UpdateAllRunTests` | C\* |
| P-L02-11 | L-06 | Con solo el peralte, todos los textos de la guarda, R3 y `StaleDraftText` son los de hoy (los pines vigentes siguen verdes sin tocarlos) | los pines de Δ-1 | K |
| P-L02-12 | L-01, L-07 | Etiquetas: tabla única; reconciliación y R1/R2 dicen «la holgura horizontal»; la página Variables nombra «Peralte del poste» | `LinkedPropertyReconcilerTests`, `SelectiveRackDoorTests`; UI `RackCadVariablesPageTests` | C |
| P-L02-13 | L-03 | Rack nuevo, Duplicar, plantilla y tras la primera inserción: holguras solo literal con `LinkLaterText` | UI `RackCadNewDraftsTests`, `RackCadSelectiveInsertTests` | C |
| P-L02-14 | L-03 | Holguras vinculadas con opciones no utilizables: solo lectura con el motivo de hoy | UI | K |
| P-L02-15 | L-03 | `Recompose` falla cerrado si una holgura vinculada diverge de su valor | *`SelectiveLinkedHolguraDraftTests` | C |
| P-L02-16 | L-05 | Clásico (condición 6): documento con holguras vinculadas: abrir, guardar sin tocar, editar otra propiedad, insertar vista, propagar → igual que la base; fórmula de holgura que da 0 → antes rota, ahora sana y dibujada con 0 (C); vincular la tolerancia en el clásico rompiendo un medio frente → se escribe, como su literal (K, X-L02-1) | UI `SelectiveClassicLinkedHolguraTests`*; `G10LegacyEditorCharacterizationTests` | K / C |
| P-L02-17 | L-03 | Ratón en la lista de opciones de cada holgura, con la ventana mostrada y la lista abierta: sin excepción (regla de I-73) | UI | C |
| P-L02-18 | L-01 | Censos: `LinkableFields`, etiquetas y `ValueOf`/`PutValue` cubren el catálogo; `Inputs` ⊂ catálogo y es {peralte, tolerancia} | *`LinkedPropertyTablesCensusTests` | K |
| P-L02-19 | L-08 | El Plugin no cambia: guardas de texto de V5 P-23j y P-34g siguen verdes | existentes | K |

**Pines que cambian:** los de un solo ítem vinculado (`SelectiveWindowFixtures.cs:156, 161`), la prueba de la tolerancia
(`RegistryCommitAccreditationTests.cs:432-448`), los textos «tolerancia horizontal» que el gate enumere y los que dependen de
`PostPeralteOptions`. Los fixtures con `linkable: false` no ven el cambio de las holguras: sus pines de solo lectura siguen verdes. El mapa
ejecutable método a método se versiona en la evidencia del gate antes del RED.

## 13. Allowlist propuesta

**Application**

| Carpeta | Archivos |
|---|---|
| `ProjectVariables/` | `SelectiveLinkedProperties.cs`, `BindingInspection.cs`, `LinkedPropertyExpressionAuthoring.cs`, `LinkedPropertyAuthoringContext.cs`, `LinkedPropertyOptions.cs`, `LinkedPropertyReconciler.cs` (solo etiquetas), `RegistryCommit.cs` (ámbito, disparo y texto); nuevos `LinkedPropertyDomains.cs` y `SelectiveLinkedPropertyLabels.cs` |
| `VentanaRackCad/` | `SelectiveDraftEditor.cs`, `SelectiveDraftEditor.AllPosts.cs`, `RackCadRackDoor.cs` (`LinkedOptions`, R3, etiquetas, `StaleDraftText`), `SelectiveSplitFitGuard.cs` |

**UI (`VentanaRackCad/`):** `SelectiveEditorViewModel.cs`, `.AllPosts.cs`, `.Insert.cs`, `.Drafts.cs`; `SelectiveLinkedFieldItem.cs`;
`VariablesPageViewModel.cs` (etiqueta); `SelectiveEditorView.xaml(.cs)` solo si la plantilla del ítem lo necesita. Si el gate mide que
`RackCadWindowViewModel.UpdateAll.cs` lee el pendiente por un miembro del peralte, se toca solo esa lectura, con el aviso previo de CD-I74-10.

**Plugin:** ninguno.

**Pruebas:** las clases de §12 y los pines enumerados.

**Documentación:** los docs de I-74-L02; `docs/guias/variables-y-formulas.md` (holguras en la ventana, dominio `>= 0`, guarda de la
tolerancia); `docs/ideas-futuras.md` (EXP-08 corregido; residual X-L02-1); la entrada de FOUNDATIONS.

**Fuera:** `RackSelectiveWindow*`, `Controls/LinkedPropertyEditor.cs`, `RackCadRackDoorPort*`, `RackCadWindowViewModel.cs`,
`ProjectVariableMutationPreflight.cs`, `ProjectVariablesBatch.cs`, `ProjectVariableMutationExecutor.cs`, `RackSelectivoCommands.cs`,
`SelectivePalletDesignStore.cs`, catálogos, CSV y comandos.

## 14. Coordinación con Largueros

Sin intersección de archivos medida (DC-07; CD-L02-18 midió que `RackCadWindowViewModel.Drafts.cs` no está en su rama). Si el gate
necesitara `RackCadWindowViewModel.UpdateAll.cs` (§13), rige CD-I74-10: aviso previo al Coordinador de Largueros y revalidación de
intersecciones contra su rama vigente.

## 15. Gates, Owner Validation y riesgos

**Gate G1**, una sola corrida funcional, en el orden de V5 §15: mapa ejecutable; RED; implementación Application → borrador → ViewModel →
vista; GREEN focal; builds Debug de UI y Plugin; commit de cierre con árbol limpio; Core Full y UI Full sobre ese SHA; push y CI exacto;
revisión del Coordinador. Después, READY-01..09, Candidato y su evidencia, y Owner Validation sobre el DLL del Candidato (InformationalVersion
y SHA-256).

**Matriz de Owner Validation** (Selectivo; unidad I-74-L02; todas sobre `FINAL_CANDIDATE_SHA`; responsable el Owner):

| OV | Escenario | Disparador | Resultado esperado |
|---|---|---|---|
| OV-01 | Dos Selectivos insertados; variable HOLG = 3 in; vincular la holgura horizontal de ambos a `=HOLG` en la ventana y la vertical de uno por fórmula; HOLG = 3.5 desde Variables | L-03, propagación | Los dos redibujados con 3.5; vistas y BOM coherentes |
| OV-02 | Holgura vertical `=HOLG-3` con HOLG = 3 | L-02 | Se admite y dibuja con 0; RACKEDITAR la abre sana |
| OV-03 | Medio frente sensible: (a) bajar HOLG hasta romperlo desde Variables y desde Actualizar todo; (b) la misma edición en el campo de la ventana; (c) un cambio válido aparte y Deshacer | L-04 | (a) rechazo con rack, frente y «holgura horizontal», nada escrito; (b) rechazo en el campo; (c) Deshacer devuelve todo |
| OV-04 | Escribir en una holgura sin confirmar e intentar Actualizar; Escape; Descartar; cerrar | L-03 | Bloqueo con «Holgura horizontal: …»; Escape restaura; el cierre pregunta |
| OV-05 | Desvincular; guardar y reabrir el DWG; Insertar vista; RACKEDITAR sin tocar | L-03, L-05 | Literal con el efectivo completo; vínculo conservado donde no se desvinculó |
| OV-06 | Página Variables con un rack que vincula el peralte y las dos holguras | §4.5 | Cada vínculo con su nombre; ninguno «Otra propiedad» |
| OV-07 | Rack nuevo: holguras solo literal con «Se vincula una vez insertado el rack.»; insertar, cerrar y reabrir → vinculables | L-03 | Como se describe |

**Riesgos**

| Riesgo | Mitigación |
|---|---|
| R-L02-1: el ítem de una holgura repite el aborto de I-73 (lista que se reemplaza en el commit) | Tipo fijo; P-L02-17 con ratón y lista abierta |
| R-L02-2: un pin de un solo ítem vinculado oculta un cableado por propiedad | P-L02-18 y paridad del camino literal |
| R-L02-3: cambiar «tolerancia horizontal» rompe pines no enumerados | El gate enumera los pines de texto antes del RED |
| R-L02-4: la guarda nueva rechaza en la propagación racks que hoy pasan | Es el objetivo (EXP-08); defectos previos excluidos; OV-03 |
| R-L02-5: X-L02-1 deja un camino del clásico sin guarda | Comportamiento vigente; caracterizado; residual |

## 16. Puntos que se piden al Architect

1. ¿`Inputs` en la guarda es la autoridad correcta, o debe ser un dato del descriptor? (La Proposal prefiere la guarda: el descriptor no
   sabe del encaje.)
2. ¿`LinkedOptions` como mapa sustituye bien a `PostPeralteOptions`, o conviene conservar el miembro?
3. X-L02-1.
4. El cambio de texto «tolerancia horizontal» → «holgura horizontal».
5. Cualquier camino de escritura de una holgura en la ventana que la Proposal no nombre.
