---
schema: rackcad-initiative/v2
id: I-90
title: Homologación de la selección e inserción de vistas en la ventana RackCad
type: feature
status: active
workflow: V2
conceptual_initiative: I-90
delivery_unit: I-90 (una unidad funcional; Picking y Viga como parches externos diferidos)
archetype: EXTENSION
materiality: []
branch: codex/i90-vistas
base_branch: main
priority:
size:
depends_on: []
conflicts_with: [I-79, I-88]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde aa6b06bf0; no toca ningún archivo que I-79 (a3ef02fbe) o I-88 (c868e6a9c) cambian respecto de aa6b06bf0, salvo la fila propia de docs/ROADMAP.md, insertada junto a I-64 y lejos de las filas de I-79 e I-88; las adaptaciones de Picking y Viga se preparan fuera del repositorio
context_packs: [delivery-validation]
consumes: []
extends: [I-64, I-55]
introduces: []
discovery_ref: docs/initiatives/I-90-vistas-homologadas.md §3
freeze_ref: docs/initiatives/I-90-vistas-homologadas.md §4
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-90-vistas-homologadas.md §7
decision_refs: []
evidence_ref: docs/initiatives/I-90-vistas-homologadas.md §6
automation_state_path:
requires_ci: true
requires_plugin_build: true
requires_autocad: true
requires_owner_decision: false
requires_owner_validation: true
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-90 — Homologación de la selección e inserción de vistas en la ventana RackCad

## 1. Identidad y agrupación

Encargo del Owner del 2026-12-21, coordinado por Codex (caso (d) de [WORKFLOW](../WORKFLOW.md) §2). Una iniciativa y una unidad de
entrega sobre el editor soportado, la ventana RackCad. El editor clásico no cambia (ADR-0052).

Fuente: la auditoría de paridad del frente A (`e8ec4f4f0:docs/paridad/A.md` y `A.psv`, claves V01 a V16). Ese commit es de I-89 y no se
toca desde aquí.

## 2. Alcance

**Dentro.**

- A-1: la cancelación de un lote en un rack del dibujo (`PLACEMENT_CANCELLED_PARTIAL_BATCH`) frente al texto del panel (`CancelNote`).
- El panel común «Insertar vista…» de Selectivo, Dinámico, Push Back (uno y dos sentidos), Cantilever y Cabecera: selección individual y
  por grupo, todas y ninguna, solo las que faltan cuando la identidad de la vista del dibujo se demuestra, orden, resumen del conjunto antes
  de confirmar, y cancelar sin resultados inesperados.
- El Mezzanine con los mismos controles, conservando la planta por nivel y los cortes.
- Picking (I-79) y Viga (I-88): adaptaciones preparadas como parches externos, fuera del repositorio, para después de su integración.

**Fuera.** Cotas (C01 a C12), lógica de negocio, BOM, el editor clásico, la Cama (una sola vista por diseño, `RackViewExposure`), y todo
archivo que I-79 o I-88 cambian.

## 3. Problema

Ver la auditoría citada en §1. Resumen: el panel promete que una cancelación no coloca ninguna vista nueva, pero el lote deja colocadas las
anteriores (A-1); no hay modo de solo faltantes (B-1); no hay marcado por grupo salvo los cortes; y Mezzanine y Picking tienen controles
propios distintos.

## 4. Freeze

**Implementado en la rama (código real probado).**

1. **A-1, cancelación de un lote.** No hay deshacer del lote: cada vista se coloca en su transacción y Esc después de la primera deja las
   anteriores (`PLACEMENT_CANCELLED_PARTIAL_BATCH`). Se corrige el texto, no el comportamiento:
   - `CancelNote` del panel, con dos o más vistas, dice que las ya colocadas se quedan en el dibujo, enlazadas al rack, y que las demás no
     se insertan. Con una vista conserva el texto anterior, que era cierto.
   - La respuesta de AutoCAD a la ventana añade «Se colocaron N de las M vistas pedidas…» cuando se colocó una parte
     (`RackViewInsertPartial.Tell`). Está en las once respuestas de inserción de Selectivo, Dinámico, Push Back, Cantilever y Cabecera.
2. **Panel común «Insertar vista…».**
   - «Todas» y «Ninguna» para todo el panel.
   - «Todas» y «Ninguna» por grupo (frontales, laterales, planta) cuando el grupo tiene dos o más vistas sin cortes. Los cortes
     conservan sus botones.
   - Un resumen antes de confirmar: cuántas vistas, cuáles, una por punto y en el orden de colocación.
   - La casilla «Solo las que faltan en el dibujo» y la marca «ya en el dibujo» por vista. Solo se encienden cuando la ventana recibe las
     direcciones de las vistas del dibujo, decodificadas sin coerción (`RackExistingViews.Of`). Sin ellas, la casilla queda apagada y dice
     por qué.
3. **Mezzanine.**
   - La lectura informa qué vistas del mezzanine abierto hay en el dibujo: la clave exacta de sus palabras, sin heurística.
   - La página las marca «ya en el dibujo» y ofrece «Solo las que faltan en el dibujo». La puerta salta esas vistas en la misma operación.
     Si no falta ninguna, rechaza la escritura sin tocar el dibujo.
   - Se añade «Todas las plantas», además de los marcadores que ya había, y un resumen con un solo punto.
   - La planta por nivel y los cortes no cambian.

**No cambia.**

- El editor clásico.
- La Cama: una sola vista por diseño.
- Las cotas, el BOM y la lógica de negocio.
- La colocación manual por punto de cada vista del panel, que sigue siendo la conducta por defecto.
- «Insertar» sigue escribiendo el borrador en las vistas existentes (decisión 10 del Dinámico).
- Los archivos de I-79 e I-88.

**Diferido, con su motivo.**

- **V10 conectado en el panel común.**
  - La lógica está hecha y probada (`RackViewInsertChoice.Know`, `RackViewInsertPanelContext.ExistingViews`).
  - Las direcciones solo llegan desde `BrowserRackSummaries` (`ProjectAll`/`ViewOf`, que hoy las decodifica y las tira), desde
    `RackListViewModel` y desde los registros de `RackCadRackDoor.cs`. Esos archivos los cambia I-79 o I-88.
  - Siguiente paso, tras integrar I-79 e I-88:
    1. Conservar en `BrowserRackListEntry` las direcciones no coercidas.
    2. Pasarlas en `InsertPanelContext()` de cada editor (`RackCadWindowViewModel.Ins.cs` para Selectivo y Dinámico; el parcial de Push
       Back, Cantilever y Cabecera para los demás).
- **Colocación automática con punto común en el panel.**
  - Llevar la elección de la ventana al comando pasa por `RackCadRackDoorPort.cs` (`PendingWrite`), que es un archivo protegido.
  - Ofrecerlo como palabra clave del jig es una decisión de UX del Owner.
  - Diseño propuesto: la primera vista con el jig y las demás con `BlockPlacement.AppendReference(P + desplazamiento)`, usando sus
    extensiones y una separación. No se puede comprobar sin AutoCAD.
  - Mezzanine, Picking y Viga ya colocan con un solo punto.
- **Picking y Viga.** Ver §5.

## 5. Cobertura V01-V16 y diferencias por sistema

S = cubierto, P = parcial, F = falta, N = no aplica, A = solo en AutoCAD (no comprobado aquí). PIC y VIG reflejan su rama más el prototipo
externo, sin integrar.

| Clave | Panel común (SEL, DIN, PB1, PB2, CAN, CAB) | MEZ | PIC (prototipo sobre a3ef02fbe) | VIG (ad9242f05) | CAM |
|---|---|---|---|---|---|
| V01 preselección | S (sin cambios) | S (sin cambios) | S | S | N |
| V02 individual y total | S: chips numerados y resumen nuevo | S: resumen nuevo con el total | S: casilla por vista y resumen (prototipo) | P: casillas, sin total | N |
| V03 por grupo, todas y ninguna | S: «Todas» y «Ninguna» globales y por grupo (nuevo) | S: «Todas las plantas» nuevo, más los marcadores que ya había | S: grupos y «todas» (prototipo) | P: cuatro casillas, sin «todas» | N |
| V04 planta de un nivel | N (una planta) | S | S: solo la planta del nivel elegido (prototipo) | N | N |
| V05 un lado o frontal | S | S | S: solo el lado B (prototipo) | S | N |
| V06 un corte de frentes iguales | P (sin cambios) | S | S: un corte por grupo, con el texto «igual a los frentes…» (prototipo) | N | N |
| V07 tablas y estructura opcionales | N | N | S (sin cambios: grupos propios) | N | N |
| V08 CanInsert y selección vacía | S: probado, también con «Ninguna» | S | S: rechazo «Elige al menos una vista» con las vistas sueltas (prototipo) | S | N |
| V09 vista vinculada | S | S | S | S | N |
| V10 solo faltantes | P: lógica probada, sin conectar (§4) | S: nuevo, por clave exacta | S (ya existía; el prototipo lo conserva) | F: la lectura no informa qué vistas hay; ver más abajo | N |
| V11 orden y colocación | P: orden y un punto por vista; el punto común queda diferido (§4) | P: un punto | P: un punto | P: un punto o dos | N |
| V12 cancelar | S en texto y respuesta (A-1); A en AutoCAD | S: punto antes de escribir | S | A | N |
| V13 U y REDO | A | A | A | A | A |
| V14 identidad y BOM tras reabrir | A (GUID sin cambios) | A | A | A | A |
| V15 actualizar en sitio | sin cambios | sin cambios: «Actualizar» redibuja todo | sin cambios | sin cambios | sin cambios |
| V16 nuevo frente a existente | S: texto según rack nuevo o del dibujo | S: resumen distinto al editar | S | S | P |

**Diferencias que se conservan.**

- El panel común coloca una vista por punto. Mezzanine, Picking y Viga reparten todas desde un solo punto, en una transacción.
- En Mezzanine, «Solo las que faltan» se decide en la puerta, con las vistas del dibujo leídas en la misma operación. En el panel común se
  decidiría en la ventana con las direcciones del explorador.
- Picking cuenta un corte como dibujado si lo está cualquier frente de su grupo. Mezzanine compara claves exactas (familia y número).

**Parches externos, fuera del repositorio y sin integrar.**

- **Picking** (prototipo probado en una copia de `a3ef02fbe`):
  - `PickTowerInsertRequest.Keys`: con `null`, la conducta de antes.
  - `PickTowerDoorRules.ChosenKeysOf` y `CanonicalOf`: el corte de un frente es el del primer frente de su grupo.
  - La página `PickTowerPageViewModel.Views.cs` con una casilla por vista dentro de los grupos elegidos y un resumen, y el anfitrión de
    la ventana.
  - El Plugin no cambia: ya dibuja `PickTowerDoorRules.KeysOf(request, shown)`.
  - Se aplica después de integrar I-79; no se publica aquí.
- **Viga** (sin parche):
  - Ya ofrece las cuatro vistas sueltas, CanInsert y un solo punto.
  - Falta V10: `SteelBeamRead` no dice qué vistas de la viga hay en el dibujo, aunque la puerta las conoce en
    `SteelBeamDoorRules.ViewsOf(rackId, drawing)`.
  - Siguiente paso, tras integrar I-88:
    1. Añadir `Drawn` (lista de `SteelBeamViewKind`) a `SteelBeamRead` y `SteelBeamWritten`.
    2. Marcar «ya en el dibujo» en `SteelBeamViewChoice`.
    3. Filtrar `Insert` en el plan con `OnlyMissing`, como en Mezzanine.

## 6. Evidencia

**Candidato: `976d0433d`.** El árbol estaba limpio. Este apartado se escribe en un commit solo de documentos, posterior al Candidato.

- **Core Full local** (`Category!=Legacy`): 23 744 correctas, 403 omitidas, 0 fallos.
- **UI Full local** (`Category!=Legacy`): 4 193 correctas, 34 omitidas, 0 fallos.
- **Bloqueo de pruebas.** Ambas suites corrieron con el bloqueo exclusivo compartido y sin otras pruebas activas.
- **Builds Debug** de UI y Plugin: 0 errores.
- **CI de la rama** sobre `976d0433d`: los seis trabajos en verde.
  - Trabajos: Tests (Domain + Application); UI Tests, partes 1 y 2, y su resumen; Build UI; Build Plugin without AutoCAD.
  - El fallo de la CI del commit del reclamo (`eca59b69b`, árbol igual a `aa6b06bf0`) fue
    `RackCadStructuralSectionPageTests.InAShortWindowTheAnswerOfAutoCadComesIntoViewWithoutMovingTheFocus`. Es una prueba de foco anterior
    a I-90 y no se repitió.
- **RED→GREEN con sensibilidad.** En cada caso, con el arreglo quitado la prueba falla y con el arreglo pasa. El archivo se restauró cada
  vez.
  - A-1 en Core: sin `Tell`, 2 fallos.
  - A-1 en la UI: con el texto anterior, 2 fallos.
  - El filtro «Solo las que faltan» de `PlanUpdate`.
  - El indicador `OnlyMissing` de la página Mezzanine: 1 fallo.
  - El resumen «no falta ninguna» con cortes sin dibujar: 1 fallo.
- **Pruebas nuevas.**
  - `I90ViewInsertTests` (Core).
  - `I90InsertPanelTests`, que incluye el panel a 340 px.
  - `I90MezzanineDrawnTests`.
  - `I90MezzanineViewsTests`.
- **Prueba de existentes actualizada.** `RackViewInsertPanelTests` fijaba el texto falso de A-1 para un rack nuevo con tres vistas. Ahora
  fija el texto nuevo.
- **Cruces.**
  - Contra I-79 (`a3ef02fbe`), I-88 (`9013fbc71`) e I-89 (`7fe90f167`), el único archivo común es `docs/ROADMAP.md`.
  - `git merge-tree` sale limpio con los tres y con `main` (`aa6b06bf0`).
- **Compatibilidad comprobada fuera del repositorio.**
  - El diff de I-90 aplicado sobre una copia de `a3ef02fbe`, más el prototipo de Picking, compila y pasa las pruebas focales: Core 466 y
    UI 146, incluidas las de Picking y las del prototipo.
  - Sobre una copia de I-88 compila la UI. La Core de esa copia no compiló porque no copié todos sus proyectos; no es por I-90.
- **Revisión independiente de solo lectura.**
  - No encontró nada bloqueante.
  - Corregido: el resumen del Mezzanine con cortes sin dibujar, la casilla visible en racks nuevos y el setter.
  - Ya declarado diferido: V10 sin conectar en el panel común.
- **Riesgos que quedan.**
  - Las vistas puestas se cuentan por bloques del rack. Si un sistema genera más de un bloque por vista, un lote parcial podría no
    avisarse.
  - Tras un U, la página del Mezzanine conserva la última lectura del dibujo hasta la siguiente. El texto dice «según la última lectura».
  - La firma de `IMezzaninePageHost.RequestMezzanineWrite` y `RackViewInsertPanelContext` ganan parámetros opcionales. Un doble de
    pruebas de otra rama que implemente la interfaz tendría que añadirlos; en I-79, I-88 e I-89 no hay ninguno.

## 7. Validación del Owner

Pasos en AutoCAD con el DLL Debug de esta rama. Nada de esto se ha hecho; lo hace el Owner.

1. **A-1.**
   - En un Selectivo del dibujo, abrir «Insertar vista…» y marcar tres vistas nuevas.
   - Comprobar que la nota dice que las ya colocadas se quedan.
   - Insertar, colocar la primera y pulsar Esc en la segunda.
   - Esperado: la primera queda en el dibujo, enlazada al rack, y la ventana dice «Se colocaron 1 de las 3 vistas pedidas…».
2. **Panel.**
   - Probar «Todas», «Ninguna» y los botones del grupo.
   - Esperado: el resumen cambia con la selección y con «Ninguna» el botón Insertar se apaga.
   - En un panel estrecho, los textos se ajustan sin cortarse.
3. **Mezzanine.**
   - Abrir un mezzanine del dibujo con alguna planta ya dibujada.
   - Comprobar que esa planta lleva «ya en el dibujo».
   - Marcar «Solo las que faltan», elegir esa planta y la del nivel 2, e insertar.
   - Esperado: solo se añade la del nivel 2. Con solo vistas ya dibujadas, la ventana dice que no falta ninguna y el dibujo no cambia.
4. **U.** Tras cada inserción, U y REDO. Registrar si deshacen la inserción completa (V13).
