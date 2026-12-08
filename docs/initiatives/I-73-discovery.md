# I-73 — Discovery: tope del Selectivo con cualquier número de fondos

Unit `I-73`. Workflow V2. Rama `feature/tope-doble-profundidad`, base `origin/main` `a0e12832`; hasta aquí la rama solo añade
documentos. Orden: [decisiones](../automation/decisions/I-73.md) §6. Modelo del Owner: decisiones §4; prototipo aprobado: §5; decisiones
tomadas durante este Discovery: §7. Hechos medidos: [evidencia](../automation/evidence/I-73-evidence.md).

Cada afirmación es `MEASURED` salvo que diga `RECONSTRUCTED`, `INFERENCE` o `UNKNOWN` (LIFECYCLE §4). Las rutas son de `src/` y `tests/`
y los números de línea, de la base.

## 1. Método y límites

- Código leído en la base. No se modificó código ni pruebas.
- Corrida de referencia en el worktree (código de producto = `a0e12832`), SDK 8.0.423, el 2026-12-07: `dotnet test` de Core con el
  filtro `SelectiveTope|SelectivePerFondoTests|SelectiveMedioFrenteTests|SafetySelectionDocumentsTests|AuthoredRawReaderSafetyCensusTests`
  (por `FullyQualifiedName~`): **186 correctas, 0 con error**. No se corrió la suite de UI ni se abrió AutoCAD (decisiones §6).
- Las posiciones citadas en pulgadas son las de `SelectiveTopeMultiFondoCharacterizationTests`, que están entre esas 186: tarima de 48 in,
  cabecera de 42 in, fondos a 54 in; postes del fondo 1 en [0, 42], del fondo 2 en [54, 96], del fondo 3 en [108, 150]; el punto del tope
  queda 0.875 in hacia dentro de cada poste.
- Izquierda y derecha se leen como RackCad dibuja la lateral y la planta: el eje propio de fondo del rack pone el poste más delantero en 0
  (`SelectiveDepthLayout.Offsets`), y el fondo 1 queda a la izquierda (decisiones §4).

## 2. DC-01 — Comportamiento actual del tope

- **Regla de posición:** `SelectiveSafetyPlacement.TopeSpots(selection, fondoCount)` (`SelectiveSafetyPlacement.cs:84-128`). Cada
  posición es (fondo, `AtFront`, `Mirror`):
  - `Side = None` → ninguna posición («Ninguno»).
  - `c` = `TopeFondo` si está en rango; si no, `CentralFondo(n) = (n − 1) / 2` (`:58`).
  - Si hay un fondo después de `c`, el tramo es el **hueco** entre `c` y `c + 1`: LOW = poste trasero de `c`, HIGH = poste delantero de
    `c + 1` (espejado). Si `c` es el último fondo, el tramo es el propio fondo: LOW = su poste delantero (espejado), HIGH = su trasero.
  - `TopeShared` con hueco → solo LOW. `Left` → LOW, `Right` → HIGH, `Both` → los dos.
- **Posiciones medidas** (caracterización, `:84-192`), 2 fondos: «Fondo» automático o 1 con «Izquierda» = 41.125, «Derecha» = 54.875,
  «Ambos» = las dos; «Fondo 2» con «Izquierda» = 54.875, «Derecha» = 95.125, «Ambos» = 54.875 y 95.125. 3 fondos: automático = hueco
  2|3 (95.125 / 108.875); «Fondo 3» con «Derecha» = 149.125. Compartido con hueco = una pieza en LOW, el lado no cuenta (41.125 con 2
  fondos, 95.125 con 3).
- **Consecuencias para el modelo nuevo:**
  - Con 2 o más fondos **ninguna combinación pone el tope en la cara izquierda** (poste delantero del fondo 1, 0.875): las posiciones con
    `AtFront` son siempre de un fondo ≥ 2. Es el hueco que pidió el Owner (decisiones §1).
  - La cara derecha solo se alcanza con «Fondo n» + «Derecha» (o «Ambos»), escondida en el campo «Fondo».
  - «Fondo n» + «Ambos» con n ≥ 2 dibuja el hueco (n−1)|n contra el fondo n **y** la cara derecha: el modelo nuevo no tiene esa opción.
  - «Uno compartido» se dibuja y se cuenta igual que «contra el fondo de la izquierda» del mismo hueco (lo dice ya la ayuda del prototipo,
    decisiones §5).
- **Por omisión** (`RackCadSafetyEdit.Fresh`, `RackCadSafetyEdit.cs:120-140`): `Side = Both`, compartido, fondo automático. Con 1 fondo
  son las dos caras; con 2 o más, uno compartido en el hueco del centro (3 fondos: 2|3; 4 fondos: 2|3).
- **Frontal:** `SelectiveTopePlan.BuildFrontal` (`SelectiveTopePlan.cs:217-282`) recibe la vista de **un** fondo (cuenta 1) y solo pide que
  `TopeSpots` no esté vacío (`:230`); con cuenta 1 eso equivale a `Side ≠ None`. No elige fondo: cada fondo que dibuja su frontal dibuja
  el tope si «Dibujar también en la frontal» está marcado. La posición elegida no cuenta ahí.
- **Panel de la ventana** (`RackCadSafetyPanel.cs:670-720`): «Saque»; con 2 o más fondos «Cuántos» («Uno central, compartido entre
  fondos» / «Uno por fondo, según el lado») y «Fondo» («Central (automático)» / «Fondo N»); «Lado» con tres ayudas distintas según el caso
  y «Ninguno (no se dibuja)» solo si el rack leído lo tiene (SG-07); «Dibujar también en la frontal». La tarjeta y el inspector resumen con
  `TopeConfig` (`:708-720`), p. ej. «Saque 3 in · uno central, compartido entre fondos · en la frontal: no.». La línea de piezas dice
  «En el dibujo: N topes, en X de Y celdas con larguero.» (`:624`), contada del plan.
- **Editor clásico** (legacy, ADR-0052): `SelectiveSafetyWindow` guarda en su fila `TopeShared`, `TopeSide`, `TopeSaque`, `TopeFrontal` y
  `TopeFondo` tal como los lee (`SelectiveSafetyWindow.cs:123-127`, `:359-363`) y en «Aceptar» **reconstruye** la selección con esos
  campos y nada más (`:950`). Su subdiálogo del tope (`SafetyTopeGridWindow.cs:129-136`, `:233`) muestra «Central (auto)» para un fondo
  fuera de rango y devuelve −1.
- **«Editar seguridad…» de la ventana** ya no existe en el Selectivo: `WireSelective` no le da `SafetyEditor`
  (`RackCadWindowViewModel.Selective.cs:66-75`, SG-01) y `RackCadSafetyPanelTests.cs:1148` fija que el botón no está. El diálogo clásico
  solo se abre desde RACKEDITAR.

## 3. DC-02 — Dueños

| Regla o valor | Dueño | Gobierna |
|---|---|---|
| Dónde va cada tope | `SelectiveSafetyPlacement.TopeSpots` | regla de I-46 (ID12), comentada en el código y fijada por `SelectiveTopeSideMultiFondoContractTests` |
| Piezas físicas (lateral, planta, BOM) | `SelectiveTopePlan.Build` | I-22 (E6): un plan, tres proyecciones |
| Frontal | `SelectiveTopePlan.BuildFrontal` | I-22 (E6) |
| Lo guardado | `SelectiveTopeConfig` (`SelectiveSafetyConfig.cs:16-42`) | ADR-0014: copia en `DeepCopy`, mapeo explícito, round-trip |
| Lectura de AUTH-13 | `AuthoredRawReader.Shapes`, `AuthoredCanonical`, `AuthoredTypedValues` | lista cerrada de miembros (I-64, cuarta tanda) |
| Campos y textos del panel | `RackCadSafetyPanelViewModel.BuildTope` / `TopeConfig` | ADR-0052: la ventana es el editor soportado |
| Editor clásico | `SelectiveSafetyWindow`, `SafetyTopeGridWindow` | ADR-0052: sin funciones nuevas ni arreglos |

## 4. DC-03 — Persistencia

- DTO de la familia: `TopeSelectionDocument` (`SafetySelectionDocuments.cs:45-92`), que se aplana en los campos `TopeShared`,
  `TopeSaque`, `TopeFrontal`, `TopeFondo`, `TopeOffCells` de `SafetySelectionDocument` (`SelectivePalletDesignDocument.cs:531-535`).
  Respaldo legacy al leer: compartido, saque 3, frontal no, fondo −1, lado `Both` (`ToSafetySide`, `:35-41`).
- El mismo `SafetySelectionDocument` lo usan Dinámico y Push Back (registro plano compartido, `:608-612`).
- Precedente de campo nuevo sin subir el esquema: `DesviadorCellsByPost` (`:605-606`), `bool?` con
  `[JsonIgnore(Condition = WhenWritingNull)]`, escrito solo cuando es verdadero; ausente = la lectura histórica. Esquema del documento
  Selectivo: actual "1.0", promovido "2.0".
- Preservación de desconocidos: `SelectivePalletDesignDocument` tiene `[JsonExtensionData]` en su raíz (`:150`); `SafetySelectionDocument`
  no. `INFERENCE`: un build anterior a I-73 que abra y vuelva a guardar un rack con el campo nuevo lo pierde y dibuja con los campos de hoy.

## 5. DC-04 — Camino entrada → estado → persistencia → dibujo

Panel (`BuildTope`, campos «shared», «fondo», «side») → `_host.WriteSafety(copy => …)` sobre la selección del borrador →
`SelectiveSafetySelection.Tope` → `SafetySelectionDocument.From` / `TopeSelectionDocument.WriteInto` → Xrecord del rack →
`ToDomain` al leer → `SelectiveTopePlan.Build` → `TopeSpots` → lateral (`SelectiveLateralBuilder.cs:346-372`), planta
(`SelectivePlantaBuilder.cs:472-497`) y BOM; frontal por `BuildFrontal`. La lateral y la planta calculan el poste y el punto del tope
solo con (fondo, `AtFront`, `Mirror`): `postX = AtFront ? delantero : trasero`, `mateX = AtFront ? postX + troquel : postX − troquel`
(`:356-357`, `:482`, `:494`). Una posición (fondo 1, delantero, espejado) con 2 o más fondos se dibuja con el mismo código que ya la dibuja
con 1 fondo («Izquierda»): no hace falta geometría nueva.

## 6. DC-05 — Consumidores e inventario

- `TopeSpots`: `SelectiveTopePlan.cs:103` y `:230`. Nada más en `src/`.
- Lectores de `TopeFondo` / `TopeShared` en `src/`: `SafetySelectionDocuments.cs`, `SelectivePalletDesignDocument.cs`,
  `SelectiveSafetyPlacement.cs`, `SelectiveTopePlan.cs`, `AuthoredCanonical.cs`, `AuthoredTypedValues.cs`, `SelectivePalletDesign.cs`
  (accesores planos), `SelectiveSafetyWindow.cs` (clásico) y `RackCadSafetyPanel.cs`.
- `TopeConfig` del panel: también la tarjeta de la pestaña de seguridad (`SelectiveEditorViewModel.Safety.cs:539`, `:546`).
- Censos que enumeran campos y fallan con uno nuevo sin clasificar: `AuthoredRawReaderSafetyCensusTests` (reflexión sobre
  `SafetySelectionDocument`, para Dinámico y Push Back), `WorkspaceDraftPilotStateTests` (tabla `:352-361`, prueba `:611-620`),
  `PushBackEditableStateCopyTests` (`:399-416`), `PushBackFullDraftLoadTests` (`:494-510`). Comparadores escritos a mano:
  `I58F1DomainOracle` (patrón de `CellsByPost`, `:527`, `:543`).
- El tope de Push Back es otra pieza (`PushBackRearTope`) y no usa `TopeSpots`; Dinámico no tiene tope de Selectivo.
- Huecos de búsqueda: se buscó por nombre de símbolo en `src/` y `tests/`; no se buscó en los `.lsp` ni en los CSV (no guardan la
  selección de seguridad).

## 7. DC-06 — Pruebas que protegen y huecos

- Core: `SelectiveTopeMultiFondoCharacterizationTests`, `SelectiveTopeSideMultiFondoContractTests`, `SelectiveTopeSideTests`,
  `SelectiveTopePlacementTests`, `SelectiveTopePlanFrontalTests`, `SelectiveTopeSidePersistenceTests`,
  `SelectiveTopeFamilyIsolationGuardTests`, `SelectivePerFondoTests`, `SelectiveMedioFrenteTests`, `SafetySelectionDocumentsTests`,
  `SelectiveSafetyConfigTests`, `SelectiveSafetyGridTests`, `SelectiveSafetyEquivalenceTests` (golden) y los censos de §6. Las del filtro
  de §1 pasan.
- UI (no corridas en este Discovery): `RackCadSafetyPanelTests.cs:396-421` fija los campos «shared», «fondo», «side», sus opciones y
  ayudas; `SelectiveSafetyTabTests.cs:227` fija el texto de la tarjeta. Las dos cambian con el modelo nuevo, como se pidió. Del clásico:
  `ClassicSafetyAcceptTests`, `SelectiveTopeSideEditorFlowTests`, `SelectiveTopeSideEditTopeChainTests`, `SelectiveTopeSideOptionsTests`.
- Huecos: no hay prueba de la cara izquierda con 2 o más fondos (no existe); no hay prueba que mida qué deja el «Aceptar» del clásico en un
  tope; no hay prueba del tope al cambiar el número de fondos.

## 8. DC-07 — Archivos calientes e intersecciones

Medido el 2026-12-07 tras `git fetch`, sobre las ramas remotas no integradas, para los archivos que I-73 tocaría
(`SelectiveSafetyConfig.cs`, `SafetySelectionDocuments.cs`, `SelectivePalletDesignDocument.cs`, `AuthoredRawReader.Shapes.cs`,
`AuthoredCanonical.cs`, `AuthoredTypedValues.cs`, `SelectiveSafetyPlacement.cs`, `RackCadSafetyPanel.cs`) y dos vecinos
(`SelectivePalletDesign.cs`, `SelectiveTopePlan.cs`): **solo I-72** (`feature/cabecera-estructural-atornillada`) los toca, ocho de los
diez. Sus cambios ahí son de la bota (A-12), de campos nuevos de la cabecera y de `SelectiveTopePlan.Available` (A-11: sin tope en
cabeceras estructurales); ninguno cambia `TopeSpots` ni los campos del tope. La coordinación ya está escrita (I-72 decisiones §44): la
segunda en integrarse reconcilia. I-73 no necesita tocar `SelectiveTopePlan.cs` ni `SelectivePalletDesign.cs`.

## 9. DC-08 — Fundaciones

- **ADR-0014** (copia y persistencia de la seguridad): vigente; `SelectiveTopeConfig.DeepCopy` copia campo por campo (`:36-41`) y
  `SafetySelectionDocumentsTests` cubre el round-trip. Un campo nuevo entra por ahí.
- **ADR-0052** (clásico legacy): vigente; el clásico sigue reconstruyendo la selección en «Aceptar».
- **Regla del tope de I-46 (ID12)**: vigente y fijada por la caracterización y el contrato; el modelo nuevo no la cambia para lo guardado.
- **AUTH-13**: lista cerrada de miembros; el censo de I-64 obliga a declarar todo miembro escrito.
- **SG-07** («Ninguno» solo si se lee): vigente en el panel.

## 10. DC-09 — Materialidad y arquetipo

| ID | Estado | Evidencia |
|---|---|---|
| M-01 | no | `TopeSpots` sigue siendo el único dueño de la posición; el panel solo traduce |
| M-02 | **activado** | campo nuevo en `SafetySelectionDocument` y en `SelectiveTopeConfig`, con respaldo legacy |
| M-03 | no | lo observable que cambia es lo pedido (campos y textos del tope); lo guardado se dibuja igual; el cambio del número de fondos en la ventana conserva las caras que el panel muestra, como pidió el Owner (decisiones §7; adenda §14) |
| M-04 | **activado** | un valor nuevo que AUTH-13 rechaza fuera de rango y un respaldo nuevo al leer |
| M-05 | **activado** | el DTO es compartido con Dinámico y Push Back |
| M-06 | no | sin punto de extensión |
| M-07 | no | sin mecanismo transversal |
| M-08 | **activado** (adenda §14) | el «Aceptar» del clásico pierde el campo nuevo, y ADR-0014 dice que eso «rompe en silencio y no está permitido»: excepción acotada aceptada por el Owner (decisiones §7 y §8). ADR-0052 se cumple |

Arquetipo propuesto: **FOUNDATION EVOLUTION** (M-02, M-04, M-05 y, tras la adenda §14, M-08). Una revisión adversarial del Architect.

## 11. Expansiones

- **EXP-01 — activada, clase A, cerrada por el Owner.** ADR-0014 dice que la UI consume la copia central y que omitir un campo «rompe en
  silencio y no está permitido»; el código del clásico (`SelectiveSafetyWindow.cs:950`) reconstruye la selección campo por campo, y
  ADR-0052 deja el clásico sin arreglos. Afecta al campo nuevo, que se consume: clase A, STOP. El Owner decidió «Aceptar la limitación»
  (decisiones §7). Con los campos de hoy guardados junto al nuevo (§12), solo cambia de lugar «Cara izquierda» con 2 o más fondos, que
  pasa a «Entre fondo 1 y fondo 2, contra el fondo 1»; una prueba lo mide.
- **EXP-02 — no.** Un solo dueño por regla (§3).
- **EXP-03 — no.** El camino legacy (RACKEDITAR → `SelectiveSafetyWindow`) se localizó.
- **EXP-04 — activada y cerrada.** El DTO se usa en Dinámico y Push Back. Ninguno escribe el campo nuevo; con `WhenWritingNull` sus
  documentos no cambian; el lector de AUTH-13 debe conocer el miembro para los dos (censo de §6).
- **EXP-05 — no.** Todo invariante se puede probar en Core o en UI; el dibujo en AutoCAD queda para la Owner Validation.
- **EXP-06 — activada y cerrada.** Fallos posibles y su semántica: el clásico (EXP-01); un build anterior pierde el campo al volver a
  guardar y dibuja con los campos de hoy (§4, `INFERENCE`); un valor fuera de rango se lee como «sin cara» en el dominio y AUTH-13 lo
  rechaza, como `BotaPlacement` (`AuthoredCanonical.cs:109`).
- **EXP-07 — activada y cerrada.** I-72 toca los mismos archivos (§8); coordinación en I-72 decisiones §44.
- **EXP-08 — activada y cerrada.** La reconstrucción del clásico es deuda previa que el campo nuevo haría visible: se trata en EXP-01.
- **EXP-09 — no.** Ningún M queda `UNKNOWN`.

## 12. Resolución técnica que pasa a la propuesta

- Campo nuevo `SelectiveTopeConfig.Face` (enum `SelectiveTopeFace`: `None`, `Left`, `Right`, `Both`; por omisión `None`) y
  `int? TopeFace` en el DTO, omitido cuando es `None`. `None` = la lectura de hoy, sin cambio para ningún rack guardado.
- `TopeSpots`: con cara `Left` el poste delantero del fondo 1 (espejado); con `Right` el trasero del último fondo; `Both` solo con 1 fondo.
  Con más fondos `Both` no cuenta y manda lo guardado (decisiones §7).
- Junto a la cara se escriben los campos de hoy con la posición más cercana que el modelo de hoy dibuja («Cara derecha» = último fondo +
  «Derecha»; con 1 fondo, el lado). Eso sostiene el clásico y un build anterior en todos los casos salvo «Cara izquierda» con 2 o más
  fondos.
- Frontal sin cambio (DC-01).
- El panel lee y escribe con una regla pura en Application, probada en Core.

## 13. Revisión del Coordinator (`SAME-SESSION ROLE`)

La hace esta sesión, como declaran las decisiones §6.

- DC-01..09 completos y con evidencia. Los números de posición vienen de pruebas corridas; lo demás, de código leído en la base.
- ¿Qué expansión debió activarse y no se activó? Se revisó EXP-03 (el clásico vive en `RackCad.UI`, fuera de Core: se localizó por
  búsqueda) y EXP-05 (el dibujo real solo se ve en AutoCAD: queda para la Owner Validation, y la lateral y la planta se prueban por sus
  instancias en Core). Ninguna debió activarse.
- EXP-01 clase A cerrada por decisión del Owner (decisiones §7), no por analogía.
- Agrupación: una unidad. Materialidad y arquetipo confirmados: FOUNDATION EVOLUTION.

## 14. Adenda tras la revisión del Architect sobre la Proposal V1 (2026-12-07)

El Architect revisó la Proposal V1 y devolvió `BLOCKED — OWNER DECISION` (decisiones §8). Esta adenda recoge lo que cambia del
Discovery; el resto sigue vigente.

- **M-08 activado (AR-07).** EXP-01 (§11) registra que el «Aceptar» del diálogo de seguridad clásico rehace las selecciones y omite el
  campo nuevo. ADR-0014 dice que omitir un campo en la copia «rompe en silencio y no está permitido». Aceptarlo por decisión del Owner
  reinterpreta un ADR aceptado: M-08. El arquetipo no cambia. La excepción se registra como nota posterior en ADR-0014 durante G1.
- **Alcance exacto de la limitación (AR-02).** Lo decidió el Owner en decisiones §8, sobre la V2: «Cara izquierda» con 2 o más fondos
  tras el «Aceptar» del clásico, y «Cara derecha» solo si además se cambió el número de fondos en el clásico. Sustituye la frase «solo
  cambia de lugar un caso» de la lectura de decisiones §7 y la frase equivalente de §11 de este Discovery, que eran inexactas.
- **Cambio del número de fondos en la ventana (AR-02, AR-03). MEASURED, código leído en la base.**
  - `SelectiveDraftEditor.SetFondoCount` (`SelectiveDraftEditor.cs:537-559`) es la única edición que cambia el número de fondos en la
    ventana: las demás escrituras de `FondoMatrices` son el constructor (`:177-178`, un fondo) y la carga de un diseño (`:974-986`), y el
    diseño toma `DepthCount` de `FondoMatrices.Count` (`:1074`). La llama «Número de fondos» (`SelectiveEditorViewModel.cs:2173`).
  - `SetFondoCount` no toca la seguridad. Si la recomposición falla, `RestoreLastValid` (`:914`) recarga el último diseño válido con
    `LoadState`, que rehace la seguridad (`ReplaceSafety`, `:1042`).
  - La selección de tope se identifica con `SelectiveSafetyFamilies.SelectedOfType(…, SelectiveSafetyDefaults.TopeType)`, como
    `SelectiveTopePlan.Build`.
  - El panel muestra como cara estados de antes de I-73 sin el campo nuevo (1 fondo con «Izquierda» o «Derecha»; «Fondo n» + «Derecha»
    con n ≥ 2), que hoy pasan a un hueco al cambiar el número de fondos. La V2 los fija como cara en ese cambio, que es lo que el panel
    muestra y lo que pidió el Owner (decisiones §7); por eso M-03 sigue en «no».
- **Intersección (DC-07). MEASURED tras `git fetch`, rama de I-72 en `bf2df7e3`.** Entre las ramas remotas no integradas, solo I-72
  toca `SelectiveDraftEditor.cs`, en otras regiones (sus bloques empiezan en las líneas 205, 253, 690-734 y de la 785 en adelante,
  ninguno en `SetFondoCount`), y `RackCadSafetyPanelTests.cs`. Ninguna toca ADR-0014.
- **Build anterior (AR-14).** Que un build anterior pierda la cara al volver a guardar es RECONSTRUCTED: el DTO anidado de la selección
  no tiene `[JsonExtensionData]` (§4). La V2 mide el mecanismo con este build.
