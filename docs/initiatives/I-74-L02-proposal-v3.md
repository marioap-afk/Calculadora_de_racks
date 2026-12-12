# I-74-L02 — Proposal V3 (Lote 02: holguras vinculables en la ventana RackCad, Selectivo)

Estado: **FROZEN** — Consensus Freeze de la V3 (blob `4c7052b3`), Architect AGREED en R7 y Coordinador ACCEPTED en su ronda 6 (decisiones §13).

Arquetipo **FOUNDATION EVOLUTION** (CD-L02-11, CD-L02-20). Base de producto `50bac487` (= `f8ef8d45`, el Candidato del Lote 01; solo cambia
`docs/`). Sustituye completa a la [V2](I-74-L02-proposal-v2.md) (blob `206840b2`), que sustituyó a la [V1](I-74-L02-proposal-v1.md) (blob
`2a8d933b`).
- Fuentes:
  - [contrato](I-74-L02-holguras-y-medidas-vinculables.md) §2 y [decisiones](../automation/decisions/I-74-L02.md) §§4-7 (alcance y las ocho
    condiciones del Coordinador; la condición 8 manda: el alcance sale del contrato y de las decisiones §5, no de las tablas del Discovery);
  - [Discovery delta](I-74-L02-discovery-delta.md), revisión 1;
  - revisiones del Architect [R1](../automation/evidence/I-74-L02-architect-r1.md) (AR-L02-01..08; disposición en §17),
    [R2](../automation/evidence/I-74-L02-architect-r2.md) (AR-L02-09..13; disposición en §18) y
    [R3](../automation/evidence/I-74-L02-architect-r3.md) (AR-L02-14..16; disposición en §19) y
    [R4](../automation/evidence/I-74-L02-architect-r4.md) (AGREED sobre el blob `7c238174`) y
    [R5](../automation/evidence/I-74-L02-architect-r5.md) (AR-L02-17..19; disposición en §20);
  - revisiones del Coordinador, [rondas 3 y 4](../automation/evidence/I-74-L02-coordinator-r1.md) (X-L02-1 ACCEPTED; CD-L02-22..27;
    disposición en §20);
  - el **Freeze del Lote 01**: commit `d598b519`, blob congelado `0a571bb92ef4d1d404c2bdca239a7b4e7676d15d` de la
    [Proposal V5](I-74-proposal-v5.md) (el Architect acordó el blob `69994eb2`). Esta Proposal lo extiende y usa su vocabulario (R0..R3,
    `A₀`, `Opening`, admisión, texto vivo, «Modificado»). Lo que modifica está en el Freeze delta normativo (§11).
- Lo congelable es lo de LIFECYCLE §6. Nombres de helpers y archivos son orientativos, salvo donde una guarda de texto vigente los fija.
- Un punto de decisión, **X-L02-1** (§7), es materia del Coordinador con el Architect (condición 4).

## 1. Alcance y no-objetivos

**Alcance.**
1. Las dos holguras ya registradas, `selective.palletTolerance` («Holgura horizontal») y `selective.verticalClearance` («Holgura
   vertical»), editables en la ventana RackCad como el peralte del Lote 01: literal, referencia `=Variable` o fórmula; se ven la fuente, la
   expresión y el efectivo; se desvinculan. Solo para un rack ya insertado y abierto desde el dibujo (CD-I74-08).
2. La guarda de medios frentes cubre también la holgura horizontal: en el borrador, en R3 (Actualizar, Insertar vista, Actualizar todo) y en
   todo plan que llega a `RegistryCommit` (página Variables, RACKVARIABLESAPLICAR, Actualizar todo, ventana clásica de variables, planes de
   vínculo de solo rack). Corrige EXP-08 del Lote 01.
3. El dominio de cada propiedad vinculable es un dato de su descriptor (ADR-0043 D2; D-L02-01 (a)): `> 0` para el peralte, `>= 0` para las
   dos holguras; siempre finito. Se aplica en todos los sitios que hoy aplican `> 0` a un valor vinculado (§4.4).
4. Una sola tabla de etiquetas por propiedad, que sustituye las tres que hay (corrige que la página Variables llame «Otra propiedad» a un
   vínculo del peralte, §4.5).
5. Las fronteras de la ventana que leen el borrador sin escribir el dibujo («Guardar en biblioteca» y su «Reemplazar», «Restaurar layout»,
   «Editar seguridad») consideran el texto vivo de cualquier ítem vinculable. Hoy ignoran también el del peralte (AR-L02-04).

**No-objetivos.**
- El fondo de tarima y la altura del larguero de piso (Lote 03, decisiones §5).
- Cambios en archivos `RackSelectiveWindow*`, funciones nuevas en el clásico (ADR-0052, CD-I74-01) y la guarda en sus rutas activas
  (X-L02-1).
- Una guarda de alturas para la holgura vertical (D-L02-05, `ideas-futuras.md`).
- Vincular un rack no insertado; refresco automático de borradores; normalizar el mapa vacío `{}`; H-1; R-6.
- Cambios en el Plugin, en el schema, en los DTO persistidos, en `ProjectVariableMutationPreflight` (la regla `Length > 0` al escribir una
  definición no cambia) y en `ProjectVariablesStore`.
- El peralte del larguero, que necesita vínculos por celda (contrato §3).
- Otros sistemas (Dinámico, Push Back), que necesitan su propia familia de descriptor (contrato §3).
- Un motor de expresiones o un registro de variables nuevos (contrato §3).

## 2. Autoridades

| Dato | Autoridad única |
|---|---|
| Identidad y tipo de cada propiedad | El catálogo cerrado `SelectiveLinkedProperties` (sin entradas nuevas) |
| Dominio de cada propiedad | El campo `Domain` de su descriptor, un dato (`Positive` o `NonNegative`). El juicio es una función pura, `LinkedPropertyDomains.Accepts(domain, value)` = finito y (`> 0` o `>= 0`); el descriptor sigue sin reglas |
| Dominio en la edición | Viaja como dato con lo que ya produce la acreditación de una propiedad: sus opciones (`LinkedPropertyOptions.ForProperty`) y su contexto de autoría. La sesión de edición y la autoría lo leen de ahí. Una sesión **sin acreditación** conserva exactamente la conducta de hoy (`Positive` en la autoría, ningún dominio en la lectura): son las del editor clásico abierto sin proyección de variables, que tiene tres entradas de producción: la orden RACKSELECTIVO (`RackSelectivoCommands.cs:35-46` → `RackSelectiveWindow.xaml.cs:479-487`), el diseño nuevo del menú clásico (`EditorModules.OpenForNew`, `EditorModules.cs:35-42`, desde `RackMainMenuWindow.xaml.cs:155`) y la apertura clásica desde la biblioteca (`EditorModules.OpenFromLibrary`, `:44-51`, desde `RackMainMenuWindow.xaml.cs:220`) (AR-L02-09, AR-L02-14) |
| Efectivo | `SelectiveEffectiveDesignResolver` (I-47/I-49), sin cambio |
| Qué propiedades entran en el encaje de los medios frentes | `SelectiveSplitFitGuard.Inputs`, la única lista: `selective.postPeralte` y `selective.palletTolerance`, en ese orden, cada una con la causa que se nombra al rechazar. Es una regla de encaje y la guarda es su autoridad (Architect R1, pregunta 1) |
| Medio frente que cabe | `SelectiveSegmentFit`, a través de `SelectiveSplitFitGuard` (sin cambio; `Broken` tampoco cambia) |
| Aplicabilidad «solo formado» | `SelectiveFormedOnlyBinding`, solo para el peralte (sin cambio) |
| Etiquetas de una propiedad | Una tabla `SelectiveLinkedPropertyLabels` (título, forma con artículo, forma posesiva y orden), que sustituye a `LinkedPropertyReconciler.Label`, `RackCadRackDoor.LinkedLabel`/`Ordered` y `VariablesPageViewModel.PropertyLabel` |
| Campos de la ventana que editan una propiedad del catálogo | Una tabla del ViewModel, `LinkableFields`: clave, unidad, pista y orden en la ventana, por `PropertyId`. El título no es suyo: lo toma de `SelectiveLinkedPropertyLabels` (CD-L02-25) |
| Valor de una propiedad en el borrador | Un solo par `ValueOf(PropertyId)` / `PutValue(PropertyId, double)` del borrador, que sustituye a las ramas por propiedad de Draft:155-157, 199-200, 901-910, 1259-1261 |

Un censo prueba que las tres tablas nuevas cubren exactamente el catálogo y que `Inputs` es un subconjunto suyo (P-L02-18).

## 3. Persistencia

- **Sin schema, DTO, tokens ni campos nuevos.** Las holguras ya persisten su literal y su entrada de `PropertyValues`.
- Vincular desde la ventana promueve la línea como hoy (`ResolveWriteVersion(…, true)`); el carrier aislado, `WithDesign` por descriptor y la
  reconciliación pura del Lote 01 ya recorren el catálogo y no cambian.
- Lo que cambia es cómo se **lee** un documento existente (M-03): una holgura cuyo efectivo da 0 (fórmula, o referencia a una variable
  histórica que vale 0, §4.4) era un vínculo roto (`RepairableDomain`) y pasa a ser sano con efectivo 0. El documento no cambia.

## 4. Comportamiento observable

### 4.1 Ventana, rack existente abierto desde el dibujo

- **Ítems.** «Lo esencial › Larguero y holguras»: «Holgura horizontal» y «Holgura vertical» son editores vinculables, el mismo
  `SelectiveLinkedFieldItem` del peralte, en el sitio y con las claves de hoy (`tolerance`, `clearance`). El tipo de cada campo es fijo
  durante la vida del ViewModel (I-73).
- **Opciones.** Salen de la misma acreditación del registro que hoy da las del peralte: `LinkedPropertyOptions.ForProperty(p, registro)` por
  propiedad, en la misma lectura. `SelectiveDesignRead.PostPeralteOptions` se retira y lo sustituye `LinkedOptions`, un mapa por
  `PropertyId` con las tres entradas (M-05; Architect R1, pregunta 2).
  - Con un registro utilizable las tres son utilizables; con uno inutilizable la ventana no abre el rack, como hoy
    (`RackCadRackDoor.cs:315-339`, sin cambio). Por eso un rack del dibujo siempre tiene los tres ítems, y el campo literal de respaldo
    solo existe para un rack nuevo, «Duplicar» y una plantilla (§4.2).
  - Tras una confirmación vinculada a lo persistido, cada ítem toma las opciones de `Confirmed.LinkedOptions` (`Reset(estado, opciones)`);
    sin ella, conserva las suyas (V5 §6.3, por propiedad).
- **Confirmaciones, Escape, texto vivo, «Modificado», Descartar y cierre**: los de V5 §4, por propiedad. «Modificado» ya compara los estados
  finales de las tres propiedades (`SelectiveEditorViewModel.cs:1860-1878`); lo que se generaliza es el pendiente (hoy solo
  `PeraltePending`).
- **Texto vivo y fronteras.** Con texto vivo en algún ítem:
  - Actualizar, Insertar vista, Actualizar todo y el cambio de tipo de cabecera se bloquean con «<Título>: » + el error de `TryStage` del
    primer ítem pendiente en el orden de la ventana (holgura horizontal, holgura vertical, peralte). Con solo el peralte, el texto de hoy.
  - «Guardar en biblioteca», su «Reemplazar», «Restaurar layout» y «Editar seguridad» se bloquean por `PendingFieldError`, que pasa a
    considerar los ítems vinculables: «<Encabezado de la frontera>: «<Título>» tiene un valor sin confirmar: confírmalo con Enter o cancélalo
    con Escape.» Vale también para el peralte (hoy esas fronteras no lo ven).
  - «Duplicar» del borrador copia lo **comprometido**, como hoy: el texto vivo no viaja, y la copia nace literal con el efectivo de la fuente
    comprometida (V5 §3; ADR-0032 D5, pendiente ≠ comprometido).
- **Admisión** (una vez por confirmación, en `CommitState`), por un método atómico del borrador, `AdmitLinked(p, candidato, efectivo)`:
  1. dominio del descriptor; rechazo «<Título>: debe ser un número mayor que cero.» o «… mayor o igual que cero.» (para el peralte, el
     texto vigente `InvalidAllPostsPeralteText`);
  2. si `p` es el peralte, `SelectiveFormedOnlyBinding` (sin cambio);
  3. si `p` está en `Inputs` y hay diseño y sistema, la guarda sobre una copia con `PutValue`. Para el peralte se mantiene la excepción del
     estructural (su peralte lo da el poste); la holgura horizontal se guarda también en estructural.
- **Escritura**: `SetLinkedSource(p, estado, efectivo)`, atómica como `SetPostPeralteSource` (V5 P-43): fuente, literal, diseño, sistema y
  nombre mostrado de esa propiedad cambian juntos o nada, y las otras propiedades no se tocan. `SetPostPeralteSource` y `AdmitPostPeralte`
  delegan en la forma general, con su comportamiento y textos.
- **Desvincular** materializa el efectivo completo (`TryUnlink`).
- **Escritores literales mientras gobierna una fuente.** El único escritor literal de una holgura en la ventana de un rack del dibujo es su
  ítem. `Recompose` ya falla cerrado si una holgura vinculada diverge (`SelectiveDraftEditor.cs:955-964, 1225-1238`); se conserva (K) y el
  peralte sigue como en V5.
  - Esa comprobación (`CheckHolgura`) se conserva tal cual, con sus rótulos en línea («Tolerancia horizontal», «Holgura vertical») y sus
    textos («… inválida.», «…: La gobierna … en esta ventana es de solo lectura.»), como **defensa de carga y de recomposición**
    (CD-L02-25, AR-L02-18).
    - Su rama de divergencia es inalcanzable por las ediciones admitidas sobre un borrador válido: el ítem es el único escritor y admite
      por dominio, y el campo de respaldo solo existe sin vínculo y ya rechaza `< 0`.
    - Su rama «… inválida.» sigue alcanzable al cargar un diseño con un literal inválido (una plantilla o un rack legible con tolerancia
      negativa: `LoadFrom` → `Recompose`, `SelectiveDraftEditor.cs:894-917, 961-965`), con el texto de hoy.
  - No es una de las tablas de etiquetas que §2 sustituye; su pin (`SelectiveDraftEditorGapTests.cs:537`) sigue verde sin tocarlo
    (P-L02-21).
- **Sintaxis del literal en el ítem**: la de la sesión, punto decimal invariante, con «usa punto decimal» ante una coma, como el peralte del
  Lote 01 y como las holguras del clásico (que ya usan la misma sesión). **Cambio declarado** (M-03, AR-L02-02): hoy el campo de holgura de
  la ventana acepta el formato localizado (`UiSupport.TryNum`). El campo literal de respaldo (§4.2) conserva `UiSupport.TryNum`. La guía lo
  documenta (riesgo R-5 de V5, ahora para los tres campos).
- Textos de la fórmula: «La fórmula no da un peralte válido: debe ser un número mayor que cero.» pasa a «La fórmula no da <un/una> <título>
  válid<o/a>: debe ser un número mayor <o igual> que cero.» según el descriptor; para el peralte, idéntico.
- Nada escribe el DWG hasta Actualizar, Insertar vista o Actualizar todo.

### 4.2 Ventana, rack nuevo, «Duplicar» o plantilla de biblioteca

- Las holguras siguen siendo el campo literal de respaldo (`>= 0`, `UiSupport.TryNum`, guardado por `KeepTheSplits` como hoy,
  `SelectiveEditorViewModel.cs:1939-1945`), y su pista acaba en el `LinkLaterText` del peralte: «Se vincula una vez insertado el rack.» o,
  tras la primera inserción, «Para vincularlo, ciérralo y vuelve a abrirlo.»
- Abrir una plantilla con holguras vinculadas: su literal y el aviso de holguras de hoy, sin cambio. Exportarla a la biblioteca es otra
  ruta (`SelectiveLibraryExport.FromEffective`), sin cambio.

### 4.3 Clásico (RACKEDITAR)

Sus archivos no cambian (`RackSelectiveWindow*`). Su conducta cambia solo en esto, que el Freeze delta (§11) lista:
- **Dominio.** Sus opciones son las de `ForProperty(VerticalClearance)`, compartidas por las dos holguras (`RackSelectivoCommands.cs:90-100`),
  así que las dos reciben `NonNegative`. Una fórmula o una referencia histórica que da 0 deja de estar rota; una referencia a una variable
  histórica negativa se rechaza al elegirla en la lista (hoy la sesión la acepta y el guardado la rechaza con «Tolerancia horizontal
  inválida.», `RackSelectiveWindow.xaml.cs:2855` y `TryEffective`).
- **Textos compartidos.** Un rechazo de la reconciliación que vea al guardar dice «la holgura horizontal» (§4.5). Sus propios rótulos
  («Tolerancia horizontal») no cambian.
- **Guarda.** Sus rutas activas de escritura no pasan por la guarda (X-L02-1, §7). Los cambios de variable posteriores, sí (§8).
- **Clásico sin proyección de variables** (RACKSELECTIVO, diseño nuevo del menú clásico y apertura clásica desde la biblioteca, §2). Sus
  sesiones no tienen acreditación y no cambian nada: literal `0` admitido por forma, como hoy; `=0` rechazado por la autoría (`Domain`),
  como hoy; `TryStage` y `ApplyStaged` sin admisión, como hoy (AR-L02-09, AR-L02-14). Las tres entradas construyen el mismo editor y
  comparten esa conducta; P-L02-16 (c) la protege para todas.

### 4.4 Dominio

- Peralte: `> 0` (sin cambio). Holguras: `>= 0`, igual que su literal en la ventana (`SelectiveEditorViewModel.cs:2954`) y en el clásico
  (`TryEffective`, `value < 0`).
- **Sitios** (AR-L02-01): hoy aplican `> 0` a un valor vinculado y pasan a leer el dominio:
  - la inspección (`BindingInspection.cs:324, 441`, con `:493`);
  - la autoría de expresiones (`LinkedPropertyExpressionAuthoring.cs:153-158` y `:175`), por su contexto y por sus opciones;
  - la sesión de edición: la lectura del efectivo de una referencia comprometida (`LinkedPropertyEditSession.TryGetEffectiveValue`,
    `:260-284`, hoy sin dominio) y la elección de una referencia (`TrySelect`, `:400-423`);
  - la admisión de la ventana (§4.1).
  El gate censa cualquier otro `> 0` aplicado a un efectivo vinculado (kernel, reparación, diagnóstico, resolvedor) y lo lleva al dominio, o
  justifica por qué no es un juicio de dominio.
- **Lo que no cambia.** La lista de opciones no se filtra por el dominio: una variable sigue siendo un operando válido aunque su valor
  aislado no sea admisible para la propiedad (`=X+3` con X = 0 vale para el peralte). `Length > 0` sigue rigiendo al escribir una definición
  (`ProjectVariableMutationPreflight.cs:87`).
- **Alcance del cambio M-03** (AR-L02-01, AR-L02-09). Solo en sesiones acreditadas y en la inspección. El registro histórico admite
  cualquier valor finito (`ProjectVariablesStore.cs:205-209`). Para una holgura:
  - una fórmula que da 0 → sana, efectivo 0;
  - una referencia a una variable histórica que vale 0 → sana, efectivo 0;
  - `=0`, que la autoría clasifica como literal → literal 0, admitido;
  - cualquier efectivo negativo → rechazado, como hoy.
  Para el peralte, nada cambia.

### 4.5 Etiquetas

- La tabla única da «Holgura vertical» / «la holgura vertical» / «su holgura vertical», «Holgura horizontal» / «la holgura horizontal» /
  «su holgura horizontal», «Peralte del poste» / «el peralte del poste» / «su peralte», y el orden de enumeración vigente (vertical,
  horizontal, peralte; después cualquier otra).
- Cambia un texto visible: los rechazos de la reconciliación y de R1/R2 decían «la tolerancia horizontal» y pasan a «la holgura
  horizontal», el nombre del campo en la ventana (Architect R1, pregunta 4). El clásico conserva su rótulo «Tolerancia horizontal»
  (`RackSelectiveWindow.xaml.cs:471, 2855, 3111`).
- Corrige un hueco del Lote 01: la página Variables lista un vínculo del peralte como «Otra propiedad» (`VariablesPageViewModel.cs:1158`,
  usado en `:649`).
- Cambia otro texto visible (CD-L02-24): la página Variables llamaba «Tolerancia horizontal» a un vínculo de la holgura horizontal
  (`VariablesPageViewModel.cs:1159`) y pasa a «Holgura horizontal», porque toma el título de la tabla única.

### 4.6 Propagación

- Un cambio de variable que mueve el peralte **o la holgura horizontal** efectivos de un rack y deja sin caber un medio frente que cabía
  rechaza **toda** la mutación; el diagnóstico nombra el rack, los frentes y lo que cambió. No se escriben ni variables ni vistas. En
  Actualizar todo, «Variables» queda `Failed` y el resto «No aplicado».
- La holgura vertical no entra en el encaje: no dispara nada (D-L02-05).

## 5. Semántica de fallo

Las filas de V5 §5 siguen vigentes, con la del dominio sustituida. Cambian o se añaden:

| Caso | Dónde | Resultado |
|---|---|---|
| Efectivo fuera del dominio del descriptor (`<= 0` peralte; `< 0` holgura), no finito | Inspección, autoría, sesión (lectura y elección de referencia), admisión | Los códigos vigentes (`RepairableDomain`, `Domain`); para las holguras, 0 es válido |
| Holgura horizontal que deja sin caber un medio frente que cabía | Admisión del borrador, R3 y `RegistryCommit.Prepare` | Rechazo total, sin escritura; los defectos previos no cuentan |
| Tramo partido en el candidato que no existía en el anterior y no cabe | `Broken` (sin cambio: cuenta como «no partido antes») | Rechazo. La edición de tramos de la ventana ya lo impide (`KeepTheSplits`), así que en la práctica no llega a R3 (K) |
| Catálogo nulo o vacío con racks en ámbito | `RegistryCommit.Prepare`, antes de medir ningún disparo (`RegistryCommit.cs:374-377`, regla de V5 sin cambio) | `Prepare` da `Blocked` sin documento y cero escrituras; el ejecutor responde `Aborted(texto)` (`ProjectVariableMutationExecutor.cs:285-291`). El ámbito crece con los racks con la entrada de la tolerancia, aunque su efectivo no cambie; el ejecutor siempre pasa el catálogo de producto (AR-L02-11) |
| Texto vivo en un ítem | ViewModel | Bloqueo de las fronteras de §4.1 con su texto |

## 6. Ventana: observación, R3 y confirmación

- R0..R2 y la confirmación vinculada a lo persistido ya recorren el catálogo: sin cambio.
- **R3** (`PlanSelectiveApply`): se dispara si alguna propiedad de `Inputs` es pertinente (fuente no literal en la apertura, en el dibujo
  ahora o en el final) y su efectivo del dibujo releído y el del candidato reconciliado difieren (hoy solo el peralte). La comparación sigue
  siendo entre el dibujo releído y el sistema que se dibujaría (`FitRefusal`, `RackCadRackDoor.cs:465-485`, sin cambio de forma).
  `FitRefusal` nombra lo que cambió; con solo el peralte, el texto de hoy.
- **Una edición literal de la tolerancia** (AR-L02-03, AR-L02-10):
  - en el ítem (rack del dibujo): la admisión la guarda en el borrador al confirmar;
  - en la escritura, R3 solo la excluye si la tolerancia es literal **en la apertura, en el dibujo releído y en el final**. Si en la apertura
    o en el dibujo releído tenía fuente (por ejemplo, se desvinculó y después se editó como literal), es pertinente y R3 mide el cambio;
  - en el campo de respaldo (rack nuevo, copia, plantilla): `KeepTheSplits`, como hoy;
  - en todos los casos el resultado es el mismo: no se admite un valor que deje sin caber un medio frente que cabía.
- `StaleDraftText`: «El borrador no coincide con lo que se dibujaría con <etiquetas de lo que cambió> vigente(s). No se escribió nada.»;
  con solo el peralte, el texto de hoy.
- Los llamadores de `PlanSelectiveApply` (AR-L02-10) ya pasan el catálogo (V5 P-46): Actualizar (`RackCadRackDoorCommands.cs:367`),
  Insertar vista (`:470`) y Actualizar todo, que lo llama dos veces, en la comprobación previa (`RackCadUpdateAllCommands.cs:211`) y al
  aplicar (`:311`). «Nuevo» usa `SelectiveDoorInsertion.PlanNewRack` (`RackCadRackDoorCommands.cs:556`) y no tiene R3. Un rechazo de R3 en
  Actualizar todo rechaza el conjunto.

## 7. Clásico y el punto de decisión X-L02-1

- Se caracterizan (condición 6) los documentos con holguras vinculadas desde el clásico: abrir, guardar sin tocar, editar otra propiedad,
  insertar vista y propagar dan lo mismo que en la base, salvo lo que lista §4.3.
- **X-L02-1 (Coordinador con el Architect), acotado según el Architect R1.** Las rutas activas del clásico, **«Actualizar» e «Insertar» de
  RACKEDITAR** (sus controles confirman y escriben por las mitades compartidas, `RackSelectivoCommands.cs`), no pasan por la guarda: ni la
  edición literal de la holgura horizontal ni su vinculación desde esos controles. El clásico solo avisa al abrir de los medios frentes que
  no caben (`RackSelectiveWindow.xaml.cs:2800-2809`) y no rechaza ninguna edición. Cubrirlo exigiría tocar el clásico o sus mitades. Es el
  comportamiento vigente para la misma holgura literal, no una regresión, y el clásico es legacy (ADR-0052). Queda caracterizado (P-L02-16)
  y como residual en `ideas-futuras.md`.
- **Fuera de la excepción**: todo plan que llega a `RegistryCommit`, incluidos los de vínculo de solo rack (`RegistryMutation.None`,
  `ProjectVariableMutationPreflight.cs:497-514`; la rama `BindingIntent` del clásico no tiene hoy productor en la UI). El ámbito por presencia
  de §8 los alcanza y la guarda rige.

## 8. Propagación y guarda

Sobre V5 §8, cambian cuatro cosas:
- **Ámbito.** Una `RackMutation` está en ámbito si su `AuthoredOutput`, o el authored de alguno de sus destinos, tiene la entrada de alguna
  propiedad de `Inputs` (por presencia). `RequiresReread` usa el mismo predicado. Vale para todo plan (`Kind` cualquiera, incluido `None`).
- **Disparo** (paso 5). Para cada propiedad de `Inputs`, en su orden, se compara el efectivo exacto del anterior acreditado (`A` o `A₀`) con
  el de `C`. Sin ningún cambio, el rack pasa. El paso 6 (`SameFit(E, C)` y `Broken(Fit(A), Fit(E))`) no cambia.
- **Texto.** `PropagationRefusal` nombra lo que cambió: «… con el peralte del poste que le daría» (texto de hoy), «… con la holgura
  horizontal que le daría» o «… con el peralte del poste y la holgura horizontal que le daría», seguido de las causas de `Inputs`
  («porque cada poste intermedio ocupa más con más peralte», «porque el largo del larguero depende de la holgura horizontal»).
- **Recordatorio de reparar** (con `A₀`, AR-L02-03): nombra las **fuentes que la reparación retiraría**, que son las reparables fallidas de
  `SelectiveLinkedPropertyKernel.Assess`, no lo que cambió: «Reparar el rack deja gobernar el valor congelado de <formas posesivas de
  esas fuentes>.» (AR-L02-15). Las formas posesivas son «su holgura vertical», «su holgura horizontal» y «su peralte»; varias se enumeran
  en el orden de la tabla de etiquetas, unidas por «, » y la última por « y »: por ejemplo, «… de su holgura vertical y su peralte.». Si la
  única es el peralte, el texto de hoy («… de su peralte.»). Hoy el texto dice «de su peralte» aunque la fuente
  retirada sea otra (por ejemplo, una holgura vertical rota con un cambio que solo mueve el peralte): esta unidad corrige ese texto, y es
  una excepción declarada a L-06 (§11).

Consecuencias:
- Las dos pruebas que hoy afirman que mover solo la tolerancia no dispara la guarda se invierten (RED sobre la base):
  `RegistryCommitAccreditationTests.UN_CAMBIO_QUE_SOLO_MUEVE_LA_TOLERANCIA_NO_DISPARA_LA_GUARDA` (`:432-448`) y
  `MultiPropertyRealProofTests.MOVER_SOLO_LA_TOLERANCIA_CON_EL_PERALTE_VINCULADO_A_OTRA_VARIABLE_NO_DISPARA_LA_GUARDA` (`:1121-1137`). Se
  conservan los controles de defecto previo.
- Un rack con la entrada de la tolerancia y sin la del peralte entra en ámbito (hoy no). Uno con solo la holgura vertical sigue fuera.
- El ejecutor, los adaptadores del Plugin y las mitades compartidas no cambian.

## 9. Contratos que cambian (M-05) y Consumes / Extends / Introduces

**M-05:**
- `SelectiveLinkedPropertyDescriptor`: miembro `Domain` (parámetro del constructor; las tres entradas lo declaran).
- `LinkedPropertyOption` / `LinkedPropertyOptionsResult` y `LinkedPropertyAuthoringContext`: llevan el dominio de la propiedad acreditada.
- `LinkedPropertyEditSession`: aplica el dominio que traen sus opciones o su contexto al leer el efectivo de una referencia y al elegirla.
  Ninguna firma vigente cambia.
- `SelectiveDesignRead`: `PostPeralteOptions` → `LinkedOptions` (mapa por `PropertyId`); llamadores actualizados.
- `SelectiveDraftEditor`: `AdmitLinked`, `SetLinkedSource`, `ValueOf`/`PutValue`; `AdmitPostPeralte` y `SetPostPeralteSource` delegan.
- `SelectiveSplitFitGuard`: `Inputs`, la forma general del rechazo del borrador y `PropagationRefusal` con lo que cambió y las fuentes que
  la reparación retiraría; con solo el peralte, los textos de hoy.
- `RegistryCommit`: ámbito y disparo por `Inputs`.

**Consumes:** I-74 Lote 01 (V5), I-47/ADR-0034, I-48 (sesión de edición, holguras del clásico), I-49/ADR-0043 (D2), I-64/ADR-0052,
ADR-0049, ADR-0032 D5.

**Extends:**
- Fundación vinculable de I-48: el descriptor gana el dominio como dato (ADR-0043 D2), sin ganar reglas; la sesión lo aplica.
- Campo vinculable de la ventana del Lote 01: de una propiedad a todo el catálogo.
- Guarda de medios frentes del Lote 01: de una entrada a la lista `Inputs`.
- La entrada factual de FOUNDATIONS se actualiza antes de READY-04.

**Introduces:** nada transversal. `LinkedPropertyDomains` y `SelectiveLinkedPropertyLabels` son tablas puras de la fundación vinculable.

## 10. Materialidad y EXP

- **M-01 sí:** el dominio sale del descriptor; las holguras ganan fuente editable en la ventana.
- **M-02 no:** sin persistencia nueva (CD-L02-20).
- **M-03 sí:** holguras editables en la ventana; guarda de la tolerancia; holgura que da 0 pasa a sana (§4.4); sintaxis del literal del ítem
  (§4.1); textos «tolerancia horizontal» → «holgura horizontal»; la página Variables nombra el peralte; las fronteras de biblioteca,
  restaurar y seguridad ven el texto vivo de los ítems.
- **M-04 sí:** los rechazos nuevos (§5).
- **M-05 sí:** §9.
- **M-06 sí:** dominio como dato del descriptor, aplicado por la sesión.
- **M-07 no.**
- **M-08 sí:** el Freeze delta normativo de §11. Se resuelve con ADR-0043 D2 vigente, sin ADR nuevo (Architect R1, AR-L02-08).

**EXP:** EXP-01 A, cerrada por autoridad con D-L02-01 (a) (§4.4); EXP-02 revocada; EXP-03, 04 (condicionada: el efectivo sale del
resolvedor único y la propagación no reescribe el authored), 05 y 07 negativas; EXP-06 y EXP-08 activadas y resueltas por §§6 y 8; EXP-09
cerrada. Sin clase A abierta.

## 11. Freeze delta normativo (condición 7, AR-L02-08)

Lo que esta unidad cambia del Freeze del Lote 01 (`d598b519`, blob `0a571bb92ef4d1d404c2bdca239a7b4e7676d15d`), del acuerdo de I-74 y de
I-64. Lo que esta tabla no nombra sigue vigente.

| Fuente | Texto vigente (resumen) | Pasa a |
|---|---|---|
| V5 §1, no-objetivos | «corregir `PalletTolerance` (EXP-08)»; «holguras editables en la ventana (siguen de solo lectura cuando están vinculadas)» | Retirados para esta unidad: son su alcance |
| V5 §4, sintaxis numérica | Punto decimal invariante para el peralte | También para las dos holguras en su ítem (§4.1) |
| V5 §4, fronteras del pendiente | El texto vivo del peralte bloquea Actualizar, Insertar vista, Actualizar todo y el cambio de tipo de cabecera | Lo mismo para cualquier ítem vinculable, y además «Guardar en biblioteca», «Reemplazar», «Restaurar layout» y «Editar seguridad», **también para el peralte** (§4.1; excepción a L-06) |
| V5 §5, fila del dominio | «Efectivo `<= 0` …» | «Efectivo fuera del dominio del descriptor» (§5) |
| V5 §6.1, R3 | Solo cuando el peralte es pertinente y se mueve | Cualquier propiedad de `Inputs` pertinente que se mueva (§6) |
| V5 §8, ámbito | Racks con la entrada `selective.postPeralte` (por presencia) | Racks con la entrada de alguna propiedad de `Inputs`, en todo plan (§8) |
| V5 §8, paso 5 (disparo) | `A.PostPeralte ≠ C.PostPeralte` («un cambio que solo toca `PalletTolerance` no dispara (EXP-08)») | El efectivo exacto de alguna propiedad de `Inputs` cambia (§8) |
| V5 §8, recordatorio de reparar | «Reparar el rack deja gobernar el valor congelado de su peralte.» | Nombra las fuentes que la reparación retiraría; con solo el peralte retirado, el texto de hoy (§8; excepción a L-06 cuando la retirada es otra) |
| V5 §8, «Vincular desde el clásico sobre una entrada rota de una holgura en un rack cuyo peralte está en ámbito: `A₀` resuelve y el peralte no cambia, así que la guarda no se dispara y el rack pasa» | Vale para las dos holguras | Vale igual para la holgura vertical. Para la horizontal, que ahora es un `Input`: si su efectivo nuevo difiere del literal congelado de `A₀`, la guarda mide (`Broken(Fit(A₀), Fit(E))`); si no difiere, pasa |
| V5 §11, I-05 | «… solo dispara un cambio exacto del peralte efectivo» | L-04 |
| V5 §11, I-07 | «… sesión sin admisión intacta …» | «… sesión sin admisión intacta, salvo el dominio en una sesión **acreditada**: su autoría evalúa con el dominio del descriptor, y su lectura del efectivo de una referencia y su elección de una referencia lo aplican (§4.4). Los gestos (Enter, pérdida de foco, Escape, `TrySelect` de la misma referencia, `TryUnlink`) y el staging del clásico (`TryStage` → `Ready`, `ApplyStaged`) no cambian. Una sesión sin acreditación no cambia nada» |
| V5 §11, I-11 | «Clearance y Tolerance se comportan igual en ventana, clásico y persistencia» | L-05 |
| CD-I74-05 (decisiones de I-74 §3) | La guarda solo para el peralte; EXP-08 como seguimiento | La guarda para `Inputs` (§8) |
| CD-I74-02 / decisión 12 de I-64 | Superada «solo para ese campo» (el peralte): un «=» en la ventana | Superada también para las dos holguras, dentro del alcance aceptado por el Owner (contrato §2, decisiones §5) |
| V5 §8, «Coherencia» | «Ningún documento anterior a I-74 tiene la entrada, así que el comportamiento actual no cambia (sin concurrencia general).» | Los racks con la entrada de la tolerancia, presentes desde I-48, entran en ámbito: relectura, catálogo exigido (`Blocked` sin catálogo) y guarda (§§5 y 8). Los que solo tienen la entrada de la holgura vertical, o ninguna, no cambian. Las escrituras de la ventana las sigue cubriendo R3 (§6) (CD-L02-22) |
| V5, página Variables (Lote 01) | Un vínculo del peralte se lista como «Otra propiedad», y el de la holgura horizontal como «Tolerancia horizontal» | «Peralte del poste» y «Holgura horizontal», de la tabla única (§4.5; la primera es excepción a L-06) (CD-L02-24) |
| Clásico (V5 §7, I-15) | El clásico no cambia de conducta salvo lo de V5 | Cambia además en lo que lista §4.3 (dominio y textos compartidos); X-L02-1 acota la guarda |

## 12. Invariantes

| Inv. | Enunciado |
|---|---|
| L-01 | El catálogo no gana entradas; el descriptor gana solo el dato `Domain`; las tres tablas nuevas cubren exactamente el catálogo |
| L-02 | Un efectivo vinculado se admite si y solo si `LinkedPropertyDomains.Accepts(dominio, valor)`, en inspección, autoría, sesión (lectura y elección) y admisión; el dominio de cada descriptor es el de su literal en la ventana; las opciones no se filtran por dominio |
| L-03 | Cada holgura en la ventana se comporta como el peralte de V5 §4 (confirmaciones, admisión una vez por confirmación, texto vivo, «Modificado», Descartar, desvincular con el efectivo completo, atomicidad por propiedad) |
| L-04 | (sustituye I-05) Medio frente que cabía y deja de caber por un cambio exacto del efectivo de alguna propiedad de `Inputs` ⇒ rechazo total en el borrador (ítem o `KeepTheSplits`), R3 y todo plan de `RegistryCommit`, con cero escrituras; los defectos previos no cuentan. Excepción: X-L02-1 |
| L-05 | (sustituye I-11) Las holguras persisten y se reconcilian igual en ventana y clásico; la ventana las edita; los archivos del clásico no cambian y su conducta cambia solo en lo que lista §4.3 |
| L-06 | Con solo el peralte en juego, los textos y comportamientos del Lote 01 son idénticos, salvo las tres excepciones de §11: las fronteras de biblioteca, restaurar y seguridad ven su texto vivo; el recordatorio de reparar nombra la fuente retirada cuando no es el peralte; y la página Variables nombra un vínculo del peralte «Peralte del poste» en lugar de «Otra propiedad» |
| L-07 | Sin vínculo, ningún rack cambia de dibujo. Su conducta en la ventana cambia solo en lo que declaran §4.1 (en un rack del dibujo, cada holgura es un ítem con la semántica de confirmación de L-03, su sintaxis y las fronteras con texto vivo), §4.2 (la pista del campo de respaldo) y §4.5 (los textos) |
| L-08 | Nada escribe el DWG antes de una escritura explícita; el Plugin no cambia |

I-01..I-04, I-06, I-08..I-10 e I-12..I-17 de V5 siguen vigentes; I-05, I-07 e I-11 los modifica §11.

## 13. Obligaciones de prueba

Leyenda de V5 §12: **C** conductual con RED sobre la base; **C\*** conductual con RED retirando la corrección; **K** caracterización. Cada
recorrido de ventana se prueba para **las dos holguras**.

| P | Inv. | Qué | Clase (nueva *) | Tipo |
|---|---|---|---|---|
| P-L02-01 | L-01, L-02 | Censo del dominio: peralte `Positive`, holguras `NonNegative`; `Accepts` con 0, -0, negativo, NaN y ±∞ | *`LinkedPropertyDomainTests` | C |
| P-L02-02 | L-02 | Inspección: holgura `=X-3` con X = 3 → sana, 0; holgura `=X` con X histórica = 0 → sana; holgura con X histórica = -1 → `RepairableDomain`; peralte con lo mismo → `RepairableDomain`; peralte `=X+3` con X = 0 → sano (operando) | `BindingInspection` (clase vigente o nueva) | C |
| P-L02-03 | L-02 | Autoría, por contexto y por opciones: la misma tabla; `=0` → literal | `LinkedPropertyExpressionAuthoringTests` | C |
| P-L02-04 | L-02 | Sesión: `TrySelect` de una referencia fuera del dominio → rechazo con motivo, sin cambio; `TryGetEffectiveValue` de una referencia comprometida fuera del dominio → false; dentro → el valor; la lista no se filtra | `LinkedPropertyEditSessionTests` | C |
| P-L02-05 | L-02 | `Length = 0` sigue rechazado al escribir una definición | `ProjectVariableMutationPreflightTests` | K |
| P-L02-06 | L-02 | El dominio del descriptor es el del literal de su campo: 0 admitido en las holguras (ítem y respaldo), rechazado en el peralte | UI *`SelectiveHolguraLinkTests` | C |
| P-L02-07 | L-07 | Sintaxis: «2.5» admitido y «2,5» rechazado con «usa punto decimal» en el ítem (C); el campo de respaldo conserva `UiSupport.TryNum` (K) | UI *`SelectiveHolguraLinkTests` | C / K |
| P-L02-08 | L-03 | Literal 2.5 + Enter → documento 2.5; referencia; fórmula; cambio de fuente con el mismo efectivo (literal 3 → `=A` con A = 3) → «Modificado»; desvincular materializa el efectivo completo; guardar y reabrir conservan; Actualizar y una segunda edición de fuente sin falso conflicto (observación y opciones renovadas) | UI *`SelectiveHolguraLinkTests`; Core *`SelectiveLinkedHolguraDraftTests`, `SelectiveRackDoorTests` | C |
| P-L02-09 | L-03 | Texto vivo: bloquea Actualizar, Insertar vista, Actualizar todo y el cambio de cabecera con «Holgura horizontal: …»; con las dos holguras pendientes, el texto nombra la primera en el orden de la ventana; «Modificado»; Escape (también tras reteclear el mismo texto); Descartar; el cierre pregunta | UI *`SelectiveHolguraLinkWindowTests` | C |
| P-L02-10 | L-03 | «Guardar en biblioteca», «Reemplazar», «Restaurar layout» y «Editar seguridad» con un texto que **sigue pendiente al perder el foco** (un cambio de fuente sin confirmar, `=X`, o un texto que no se puede interpretar; un literal válido sobre un literal se confirma al perder el foco, `LinkedPropertyEditSession.cs:376-392`), en una holgura y en el peralte, por el gesto real de la frontera → bloqueo con el texto de §4.1 y nada guardado, restaurado ni abierto (RED: hoy pasan); «Duplicar» con texto vivo → copia lo comprometido (K) | UI `RackCadUtilitiesTests`, `RackCadNewDraftsTests`, clases de Restaurar y Seguridad | C / K |
| P-L02-11 | L-03, L-04 | Admisión: tolerancia que rompe un medio frente → rechazo en el campo, nada cambia; la misma en estructural → rechazo; holgura vertical cualquiera → sin guarda; peralte sin cambio | *`SelectiveLinkedHolguraDraftTests` | C |
| P-L02-12 | L-03 | Atomicidad y sincronización de `SetLinkedSource` por propiedad, con estados vinculados, sin tocar las otras propiedades (P-43 generalizada) | ídem | C |
| P-L02-13 | L-04 | R3 tras superar R0..R2: dibujo literal con F1 que cabe con la tolerancia 2 y no con 1.5; X = 1.5; borrador vinculado a X → `CanWrite` falso, motivo con F1; igual por Insertar vista y por el caso Selectivo de Actualizar todo (rechazo del conjunto). Controles: defecto previo, X = 2, catálogo nulo con disparo → rechaza, solo la holgura vertical se mueve → escribe; tramo nuevo que no cabe → rechaza (K). Desvincular la tolerancia y editarla después como literal que rompe → R3 rechaza (pertinente por la apertura). Actualizar todo: en cada fase, la comprobación previa (`RackCadUpdateAllCommands.cs:211`) y la aplicación (`:311-312`), el rechazo debe provenir de `PlanSelectiveApply` (no de un rechazo inyectado por el arnés, `UpdateAllRunTests.cs:108-133`), de modo que retirar R3 haga fallar el oráculo; las guardas de fuente del cableado del Plugin (`UpdateAllRunTests.cs:699-713`) se mantienen (AR-L02-16) | `SelectiveRackDoorTests`, `SelectiveDoorInsertionTests`, `UpdateAllRunTests` | C\* / K |
| P-L02-14 | L-04 | Propagación: las dos pruebas de la tolerancia invertidas; rack solo con la entrada de la tolerancia → en ámbito y `Blocked`; solo la vertical → fuera; `A₀` con la tolerancia y recordatorio con las fuentes retiradas; plan de vínculo de solo rack (`None`) que vincula la tolerancia a una variable que rompe el encaje → `Blocked` con `PropagationRefusal`, y el mismo plan con una variable que cabe → pasa (control); Actualizar todo `Failed`/«No aplicado»; cero escrituras; peralte y tolerancia a la vez → texto con los dos; catálogo vacío con un rack solo de tolerancia y sin cambio efectivo → `Prepare` `Blocked` con cero escrituras, y el ejecutor `Aborted` | `RegistryCommitAccreditationTests`, `MultiPropertyRealProofTests`, `ProjectVariablesBatchTests`, `UpdateAllRunTests` | C\* |
| P-L02-15 | L-06 | Con solo el peralte, los textos de la guarda, R3 y `StaleDraftText` son los de hoy, y el recordatorio también cuando la fuente retirada es el peralte (sus pines siguen verdes sin tocarlos) | pines de Δ-1 | K |
| P-L02-15b | L-06 | Excepción declarada: cambio que solo mueve el peralte con una holgura vertical rota → el recordatorio dice «… de su holgura vertical.» (RED: hoy «de su peralte»); con dos fuentes retiradas, la forma plural de §8 | `RegistryCommitAccreditationTests` (`:347-348, 368-374, 522-529`), `ProjectVariablesBatchTests` (`:325-344`) | C |
| P-L02-16 | L-05 | Clásico: (a) documento con holguras vinculadas por «Actualizar» e «Insertar»: abrir, guardar sin tocar, editar otra propiedad, insertar vista → igual que la base (K); fórmula o referencia histórica que da 0 → antes rota, ahora sana y dibujada con 0 (C); referencia a una histórica negativa → rechazada al elegirla (C); el contexto compartido aplica `NonNegative` a las dos holguras (C); vincular la tolerancia rompiendo un medio frente → se escribe, como su literal (K, X-L02-1). (b) La propagación posterior sí se guarda (C, en P-L02-14). (c) Clásico sin proyección de variables (el editor que construyen RACKSELECTIVO, el diseño nuevo del menú clásico y la apertura clásica desde la biblioteca), sesiones sin acreditación: literal `0` admitido, `=0` rechazado por la autoría, `TryStage` → `Ready` y `ApplyStaged` como hoy (K) | UI *`SelectiveClassicLinkedHolguraTests`; `G10LegacyEditorCharacterizationTests` | K / C |
| P-L02-17 | L-03 | Ratón en la lista de opciones de cada holgura, con la ventana mostrada y la lista abierta: sin excepción (regla de I-73) | UI | C |
| P-L02-18 | L-01 | Censos: `LinkableFields`, etiquetas y `ValueOf`/`PutValue` cubren el catálogo; el título de cada campo de `LinkableFields` es el de `SelectiveLinkedPropertyLabels`; `Inputs` ⊂ catálogo y es {peralte, tolerancia}; `LinkedOptions` tiene las tres entradas en la lectura y en la confirmación | *`LinkedPropertyTablesCensusTests`; `SelectiveWriteConfirmationTests` | K / C |
| P-L02-19 | L-01, L-06 | Etiquetas: tabla única; reconciliación y R1/R2 dicen «la holgura horizontal»; la página Variables nombra «Peralte del poste» y «Holgura horizontal» (RED: hoy «Otra propiedad» y «Tolerancia horizontal») | `LinkedPropertyReconcilerTests`, `SelectiveRackDoorTests`; UI `RackCadVariablesPageTests` | C |
| P-L02-20 | L-03 | Rack nuevo, Duplicar, plantilla y tras la primera inserción: holguras en el campo de respaldo con `LinkLaterText`; plantilla con holguras vinculadas → literal y aviso de hoy | UI `RackCadNewDraftsTests`, `RackCadSelectiveInsertTests` | C / K |
| P-L02-21 | L-03 | `Recompose` falla cerrado si una holgura vinculada diverge, y rechaza una holgura cargada inválida, con sus textos de hoy (defensa de carga y de recomposición, §4.1; pin `SelectiveDraftEditorGapTests.cs:537` sin tocar) | `SelectiveDraftEditorGapTests` | K |
| P-L02-22 | L-08 | El Plugin no cambia: las guardas de V5 P-23j y P-34g siguen verdes | existentes | K |

**Pines que cambian** (enumerados; el gate añade, antes del RED, cualquier otro que mida):
- los de un solo ítem vinculado: `SelectiveWindowFixtures.cs:156, 161`;
- las dos pruebas de la tolerancia de §8;
- los del recordatorio de reparar con una holgura vertical rota (P-L02-15b): `RegistryCommitAccreditationTests.cs:347-348, 368-374,
  522-529` y `ProjectVariablesBatchTests.cs:325-344`;
- los de etiqueta: `SelectiveRackDoorTests.ARefusalNamesBothHolgurasWhenBothChanged` (`:234-244`, «la tolerancia horizontal» → «la holgura
  horizontal»), y los demás que el gate enumere por búsqueda de «tolerancia horizontal» en `tests/`;
- el contrato de confirmación: `SelectiveWriteConfirmationTests.ALinkedConfirmationIsTheAnswerForSelectiveOpenOfWhatWasPersistedMemberByMember`
  (`:128-150`) compara `LinkedOptions` en lugar de `PostPeralteOptions`;
- los que construyen `SelectiveDesignRead` con `PostPeralteOptions`.

Los fixtures con `linkable: false` no ven el cambio de las holguras: sus pines de solo lectura siguen verdes. El mapa ejecutable método a
método se versiona en la evidencia del gate antes del RED.

## 14. Allowlist propuesta

**Application**

| Carpeta | Archivos |
|---|---|
| `ProjectVariables/` | `SelectiveLinkedProperties.cs`, `BindingInspection.cs`, `LinkedPropertyExpressionAuthoring.cs`, `LinkedPropertyAuthoringContext.cs`, `LinkedPropertyOptions.cs`, `LinkedPropertyEditSession.cs`, `LinkedPropertyReconciler.cs` (solo etiquetas), `RegistryCommit.cs` (ámbito, disparo y textos), y los que el censo del dominio de §4.4 justifique; nuevos `LinkedPropertyDomains.cs` y `SelectiveLinkedPropertyLabels.cs` |
| `VentanaRackCad/` | `SelectiveDraftEditor.cs`, `SelectiveDraftEditor.AllPosts.cs`, `RackCadRackDoor.cs` (`LinkedOptions`, R3, etiquetas, `StaleDraftText`), `SelectiveSplitFitGuard.cs` |

**UI (`VentanaRackCad/`):** `SelectiveEditorViewModel.cs`, `.AllPosts.cs`, `.Insert.cs`, `.Drafts.cs`, `.Restore.cs` (`PendingFieldError`);
`SelectiveLinkedFieldItem.cs`; `VariablesPageViewModel.cs` (etiqueta); `SelectiveEditorView.xaml(.cs)` solo si la plantilla del ítem lo
necesita. Si el gate mide que `RackCadWindowViewModel.UpdateAll.cs` lee el pendiente por un miembro del peralte, se toca solo esa lectura,
con el aviso previo de CD-I74-10. `.Library.cs`, `.Safety.cs` y `RackCadWindowViewModel.Utilities.cs` no cambian: ya preguntan a
`SaveRefusal`/`PendingFieldError`.

**Plugin:** ninguno.

**Pruebas:** las clases de §13 y los pines enumerados.

**Documentación:** los docs de I-74-L02; `docs/guias/variables-y-formulas.md` (holguras en la ventana, dominio `>= 0`, sintaxis, guarda de
la tolerancia); `docs/ideas-futuras.md` (EXP-08 corregido; residual X-L02-1); la entrada de FOUNDATIONS.

**Fuera:** `RackSelectiveWindow*`, `Controls/LinkedPropertyEditor.cs`, `RackCadRackDoorPort*`, `RackCadWindowViewModel.cs`,
`RackCadWindowViewModel.Drafts.cs`, `ProjectVariableMutationPreflight.cs`, `ProjectVariablesStore.cs`, `ProjectVariablesBatch.cs`,
`ProjectVariableMutationExecutor.cs`, `RackSelectivoCommands.cs`, `SelectivePalletDesignStore.cs`, catálogos, CSV y comandos.

## 15. Coordinación con Largueros

Sin intersección de archivos medida (DC-07; CD-L02-18). Si el gate necesitara `RackCadWindowViewModel.UpdateAll.cs` (§14), rige CD-I74-10:
aviso previo al Coordinador de Largueros y revalidación de intersecciones contra su rama vigente.

## 16. Gates, Owner Validation y riesgos

**Gate G1**, una sola corrida funcional, en el orden de V5 §15: mapa ejecutable; RED; implementación Application → sesión → borrador →
ViewModel → vista; GREEN focal; builds Debug de UI y Plugin; commit de cierre con árbol limpio; Core Full y UI Full sobre ese SHA; push y
CI exacto; revisión del Coordinador. Después, READY-01..09, Candidato y su evidencia, y Owner Validation sobre el DLL del Candidato
(InformationalVersion y SHA-256).

**Matriz de Owner Validation** (forma mínima de `docs/guias/validacion-manual-autocad.md` §7.2; todas sobre `FINAL_CANDIDATE_SHA`; responsable
el Owner):

| OV-id | Escenario | Disparador de aplicabilidad | Sistemas | Datos nuevo/legacy | Resultado esperado | Unidad(es) asignada(s) | Hito intermedio adicional |
|---|---|---|---|---|---|---|---|
| OV-01 | Dos Selectivos insertados; variable HOLG = 3 in; vincular la holgura horizontal de ambos a `=HOLG` en la ventana y la vertical de uno por fórmula; HOLG = 3.5 desde Variables | L-03, propagación | Selectivo | Nuevo | Los dos redibujados con 3.5; vistas y BOM coherentes | I-74-L02 | no |
| OV-02 | Holgura vertical `=HOLG-3` con HOLG = 3 | L-02 | Selectivo | Nuevo | Se admite y dibuja con 0; RACKEDITAR la abre sana | I-74-L02 | no |
| OV-03 | Medio frente sensible: (a) bajar HOLG hasta romperlo desde Variables y desde Actualizar todo; (b) la misma edición en el campo de la ventana; (c) un cambio válido aparte y Deshacer | L-04 | Selectivo | Nuevo | (a) rechazo con rack, frente y «holgura horizontal», nada escrito; (b) rechazo en el campo; (c) Deshacer devuelve todo | I-74-L02 | no |
| OV-04 | Sobre un rack recién abierto («Limpio»), en una holgura literal, escribir `=HOLG` sin confirmar (un cambio de fuente sigue pendiente al perder el foco) e intentar Actualizar, «Guardar en biblioteca» y «Restaurar layout»; Escape. Volver a escribir `=HOLG` sin confirmar y pulsar Descartar. Volver a escribir `=HOLG` sin confirmar y pulsar «Cerrar el editor» (cerrar la paleta solo la oculta) | L-03 | Selectivo | Nuevo | Bloqueo con el nombre de la holgura en las tres fronteras; Escape restaura y el borrador vuelve a «Limpio»; Descartar devuelve lo comprometido; el cierre pregunta | I-74-L02 | no |
| OV-05 | Desvincular; guardar y reabrir el DWG; Insertar vista; RACKEDITAR sin tocar | L-03, L-05 | Selectivo | Nuevo | Literal con el efectivo completo; vínculo conservado donde no se desvinculó | I-74-L02 | no |
| OV-06 | Página Variables con un rack que vincula el peralte y las dos holguras | §4.5 | Selectivo | Nuevo | Cada vínculo con su nombre: «Peralte del poste», «Holgura horizontal», «Holgura vertical»; ninguno «Otra propiedad» ni «Tolerancia horizontal» | I-74-L02 | no |
| OV-07 | Rack nuevo: holguras solo literal con «Se vincula una vez insertado el rack.»; insertar, cerrar y reabrir → vinculables; escribir «2,5» en el ítem | L-03, L-07 | Selectivo | Nuevo | Como se describe; «2,5» pide punto decimal | I-74-L02 | no |
| OV-08 | DWG guardado con el DLL de la base (`50bac487`): un Selectivo con un medio frente sensible, la holgura horizontal vinculada desde RACKEDITAR a una variable HT y la vertical por una fórmula que da `> 0` (por ejemplo `=HT+1`). Abrirlo con el DLL del Candidato: (a) en la ventana; (b) bajar HT desde Variables hasta romper el medio frente; (c) RACKEDITAR, guardar sin tocar | §§3, 4.3, 8 y §11 «Coherencia»; L-05 | Selectivo | Legacy | (a) las dos holguras editables y vinculadas, con su fuente y su efectivo; (b) rechazo con rack, frente y «holgura horizontal», nada escrito (en la base ese cambio se aplicaba); (c) abre y guarda sin tocar igual que en la base | I-74-L02 | no |

El 0 histórico (una holgura cuyo vínculo da 0 y que la base trata como rota) no entra en OV, porque no hay una muestra legacy reproducible
(CD-L02-27, AR-L02-17):
- la base no puede producirla: la autoría rechaza una fórmula que dé `<= 0` (`LinkedPropertyExpressionAuthoring.cs:147-157`), una
  variable de longitud no se define con `<= 0` (`ProjectVariableMutationPreflight.cs:87`), y la base rechaza propagar un cambio que deje
  fuera de dominio un vínculo antes sano (`ProjectVariableMutationPreflight.cs:238-246`, `ProjectVariablesBatch.cs:488-494`);
- la sesión no opera AutoCAD para fabricarla;
- solo existe en registros históricos (§4.4).
Lo cubren, con el registro histórico construido en la prueba:
- P-L02-02 (inspección: antes `RepairableDomain`, ahora sana);
- P-L02-16 (a) (clásico: antes rota y sin abrir, ahora sana y dibujada con 0);
- OV-02, con datos nuevos.

**Riesgos**

| Riesgo | Mitigación |
|---|---|
| R-L02-1: el ítem de una holgura repite el aborto de I-73 (lista que se reemplaza en el commit) | Tipo fijo; P-L02-17 con ratón y lista abierta |
| R-L02-2: un pin de un solo ítem vinculado oculta un cableado por propiedad | P-L02-18 y recorridos por las dos holguras |
| R-L02-3: cambiar «tolerancia horizontal» rompe pines no enumerados | El gate los enumera por búsqueda antes del RED |
| R-L02-4: la guarda nueva rechaza en la propagación racks que hoy pasan | Es el objetivo (EXP-08); defectos previos excluidos; OV-03 |
| R-L02-5: X-L02-1 deja las rutas activas del clásico sin guarda | Comportamiento vigente; caracterizado; residual |
| R-L02-6: la sintaxis del ítem de holgura cambia para quien escribe con coma | Declarado (§4.1); mensaje «usa punto decimal»; guía; OV-07 |

## 17. Disposición de la revisión R1 del Architect

| Hallazgo | Disposición en V2 |
|---|---|
| AR-L02-01 (BLOCKER) | §4.4 corregido: el dominio se aplica también en la sesión (lectura del efectivo de una referencia y elección); el M-03 se acota a referencias históricas a 0 y a `=0`; las opciones no se filtran (operandos). Pruebas P-L02-02..05 |
| AR-L02-02 | Cambio de sintaxis declarado (§4.1, M-03, L-07 ajustado, R-L02-6); el respaldo conserva `UiSupport.TryNum`; P-L02-07 |
| AR-L02-03 | §6 fija el resultado de la edición literal de la tolerancia por ítem, respaldo y R3; R3 compara el dibujo releído con el candidato (sin cambio); §5 fija el tramo nuevo y el catálogo ausente (regla de V5); §8 nombra en el recordatorio las fuentes que la reparación retiraría; L-06 |
| AR-L02-04 | §4.1: `PendingFieldError` ve los ítems (biblioteca y «Reemplazar», restaurar, seguridad; también el peralte); «Duplicar» copia lo comprometido; la plantilla al abrir y al exportar sin cambio. P-L02-10, P-L02-20; allowlist ajustada |
| AR-L02-05 | §4.1: con registro inutilizable el editor no abre (sin cambio) y el respaldo es solo para racks nuevos, copias y plantillas; opciones por ítem tras confirmar (V5 §6.3); §4.3: el contexto compartido del clásico aplica `NonNegative`; P-L02-21 es K y la atomicidad nueva (P-L02-12) es C |
| AR-L02-06 | §7: X-L02-1 acotado a «Actualizar» e «Insertar» de RACKEDITAR; todo plan de `RegistryCommit`, incluidos los de solo rack, queda guardado (§8). P-L02-16 separa las dos rutas |
| AR-L02-07 | §13: recorridos por las dos holguras, cambio de fuente con el mismo efectivo, segunda escritura, dos pendientes, Escape tras reteclear, R3 de Actualizar todo tras R0..R2, las dos inversiones de la tolerancia, los pines exactos de etiqueta y el contrato de confirmación del mapa |
| AR-L02-08 | Cabecera con el Freeze `d598b519` y el blob congelado; §11, Freeze delta normativo con I-05, I-07, I-11, CD-I74-05, la decisión 12 de I-64 y la conducta del clásico; L-05 reescrito |
| Preguntas 1, 2 y 4 | Adoptadas: `Inputs` en la guarda; `LinkedOptions` sustituye a `PostPeralteOptions`; «holgura horizontal» en los mensajes compartidos y «Tolerancia horizontal» en el clásico |
| Preguntas 3, 5 y X-L02-1 | §§4.1, 4.3 y 7 |

## 18. Disposición de la revisión R2 del Architect

| Hallazgo | Disposición en V3 |
|---|---|
| AR-L02-09 | §2 y §4.3: una sesión sin acreditación (clásico nuevo, RACKSELECTIVO) conserva la conducta de hoy; el cambio de dominio se limita a sesiones acreditadas y a la inspección (§4.4, I-07 en §11). P-L02-16 (c) caracteriza literal `0`, `=0` y el staging sin admisión |
| AR-L02-10 | §6: R3 excluye la tolerancia solo si es literal en la apertura, en el dibujo releído y en el final; caso de desvincular y editar después (P-L02-13); censo corregido de los llamadores de `PlanSelectiveApply` («Nuevo» usa `PlanNewRack`; Actualizar todo lo llama dos veces) |
| AR-L02-11 | §5 y P-L02-14: `Prepare` da `Blocked` con cero escrituras; `Aborted` es el resultado del ejecutor |
| AR-L02-12 | §13: los pines del recordatorio con una holgura vertical rota se declaran y cambian (P-L02-15b), y el texto se conserva cuando solo se retira el peralte; el caso `None` exige un vínculo que rompe (`Blocked`) y un control que pasa; P-L02-10 usa un texto que sigue pendiente al perder el foco y el gesto real de la frontera |
| AR-L02-13 | §11 explícito: fronteras de V5 §4 (también el peralte), R3 de V5 §6.1, ámbito, disparo, recordatorio y el caso de vincular sobre una holgura rota de V5 §8; I-07 alineado con autoría y sesión acreditadas, con los gestos y el staging intactos; L-06 con sus dos excepciones |
| AR-L02-03, 07 y 08 (reabiertos) | Cerrados por las filas de AR-L02-10, 12 y 13 |

## 19. Disposición de la revisión R3 del Architect (AGREED WITH CHANGES)

| Hallazgo | Disposición |
|---|---|
| AR-L02-14 (MINOR) | §2 y §4.3: censo de las tres entradas de producción del editor clásico sin proyección de variables (RACKSELECTIVO, `EditorModules.OpenForNew` y `EditorModules.OpenFromLibrary`); P-L02-16 (c) protege la conducta compartida por las tres |
| AR-L02-15 (MINOR) | §8: el recordatorio usa la forma posesiva que fija P-L02-15b, con la forma plural; la tabla de etiquetas (§2, §4.5) gana la forma posesiva |
| AR-L02-16 (MINOR) | P-L02-13: en cada fase de Actualizar todo el rechazo debe provenir de `PlanSelectiveApply`, de modo que retirar R3 haga fallar el oráculo; se mantienen las guardas de fuente del cableado |

## 20. Disposición de las revisiones del Coordinador (rondas 3 a 5) y del Architect (R5 y R6)

X-L02-1: ACCEPTED. Los cinco hallazgos de la ronda 3 se incorporan antes del Freeze, como pidió la condición 1 del Coordinador. En la
ronda 4, el Coordinador cerró CD-L02-22, 24, 25 y 26 y abrió CD-L02-27, que también se incorpora antes del Freeze.

| Hallazgo | Disposición |
|---|---|
| CD-L02-22 (MINOR) | §11: fila de V5 §8 «Coherencia» |
| CD-L02-23 (MINOR) | §16: matriz OV con la forma mínima de la guía (sistemas, datos nuevo/legacy, unidad, hito intermedio) y OV-08 legacy; OV-04 usa un cambio de fuente, que sigue pendiente al perder el foco |
| CD-L02-24 (MINOR) | (a) §4.5 declara «Tolerancia horizontal» → «Holgura horizontal» en la página Variables; P-L02-19 y OV-06 lo cubren. (b) L-06 y §11 con la tercera excepción («Peralte del poste»). (c) L-07 remite a §§4.1, 4.2 y 4.5 |
| CD-L02-25 (MINOR) | (a) `LinkableFields` toma el título de `SelectiveLinkedPropertyLabels`; P-L02-18 lo comprueba. (b) §4.1 y P-L02-21: `CheckHolgura` de `Recompose` se conserva con sus textos como defensa inalcanzable (K) |
| CD-L02-26 (MINOR) | §1: los tres no-objetivos del contrato §3 que faltaban |
| CD-L02-27 (MAJOR, ronda 4) | OV-08 rehecho con datos que la base puede producir: la holgura horizontal vinculada desde RACKEDITAR y la vertical por una fórmula `> 0`. El 0 histórico queda en P-L02-02, P-L02-16 (a) y OV-02 |
| AR-L02-17 (MAJOR, Architect R5) | El mismo defecto que CD-L02-27. No hay muestra legacy reproducible con el vínculo roto a 0: la base no puede producirla y la sesión no opera AutoCAD. El texto tras la matriz OV lo explica y remite a P-L02-02 y P-L02-16 (a), donde el control es el de la base (antes rota) y el candidato la abre sana y la dibuja con 0. El rechazo de la propagación que rompe queda en OV-08 (b) con datos legacy producibles y en P-L02-14 |
| AR-L02-18 (MINOR, Architect R5) | §4.1 y P-L02-21: `CheckHolgura` es defensa de carga y de recomposición; solo la divergencia es inalcanzable por ediciones admitidas; textos y pin K |
| AR-L02-19 (MINOR, Architect R5) | OV-04: el texto pendiente se repite antes de Descartar y antes de cerrar |
| AR-L02-20 (MINOR, Architect R6) | OV-04: el último gesto es pulsar «Cerrar el editor» (`SelectiveEditorView.xaml:214-216`), que pregunta; cerrar la paleta solo la oculta |
| CD-L02-28, CD-L02-29 (OPTIONAL, Coordinador ronda 5) | Nota del 0 histórico: cita `ProjectVariableMutationPreflight.cs:238-246` y `ProjectVariablesBatch.cs:488-494`. OV-04 empieza sobre un rack recién abierto («Limpio») |
