# I-73 — Proposal V1: tope del Selectivo con cualquier número de fondos

Frozen: NO

Unit: `I-73`. Workflow: V2. Arquetipo propuesto: FOUNDATION EVOLUTION (M-02, M-04, M-05). Rama `feature/tope-doble-profundidad`,
base `a0e12832`. Discovery: [I-73-discovery.md](I-73-discovery.md). Contrato: [I-73-tope-doble-profundidad.md](I-73-tope-doble-profundidad.md).
Decisiones del Owner: [decisions/I-73.md](../automation/decisions/I-73.md) §4 (modelo), §5 (prototipo), §6 (orden), §7 (clásico y
cambio del número de fondos).

**IMPLEMENTATION AUTHORIZATION = NO** hasta el Freeze de la versión que el Architect deje en `AGREED` (decisiones §6).

## 1. Problema

Un rack de doble profundidad pegado a una pared se carga por un solo pasillo y su tope va en la cara de la pared. Hoy, con 2 o más
fondos, ninguna opción pone el tope en la cara izquierda, y la cara derecha solo sale con «Fondo n» + «Derecha» (Discovery §2). El Owner
pidió un solo modelo para cualquier número de fondos, con las mismas palabras en el campo, su ayuda y el resumen (decisiones §4).

## 2. Autoridades

- Modelo y palabras: decisiones §4; interfaz: el prototipo aprobado (decisiones §5); límites: decisiones §7.
- Posición de cada tope: `SelectiveSafetyPlacement.TopeSpots`, único dueño; su regla de hoy (I-46, ID12) queda intacta para todo lo
  guardado sin cara.
- Copia y persistencia: ADR-0014. Editor soportado: la ventana RackCad; el clásico no se toca (ADR-0052, decisiones §7).
- «Ninguno» solo cuando se lee (SG-07).

## 3. Comportamiento

### 3.1 Palabras

- **«Dónde va el tope»**, de izquierda a derecha como en la lateral y la planta (el fondo 1 a la izquierda):
  - 1 fondo: «Cara izquierda», «Cara derecha», «Las dos caras».
  - n ≥ 2 fondos: «Cara izquierda», «Entre fondo 1 y fondo 2», …, «Entre fondo n−1 y fondo n», «Cara derecha».
  - Solo cuando el rack leído lo tiene, al final de la lista: «Ninguno (no se dibuja)» y, con n ≥ 2, la combinación guardada de hoy
    «Fondo n» + «Ambos», que se llama «Entre fondo n−1 y fondo n y cara derecha».
- **«Contra qué fondo»**, solo cuando «Dónde va el tope» es «Entre fondo k y fondo k+1»: «Fondo k (el de la izquierda)», «Fondo k+1 (el de
  la derecha)», «Los dos», «Uno compartido».
- **Ayuda de «Dónde va el tope»:** «De izquierda a derecha, como en la lateral y la planta.» y, con 1 fondo, « Con 1 fondo solo hay las
  dos caras.»; con más, « Por omisión, el hueco del centro: entre fondo c+1 y fondo c+2.», con `c = CentralFondo(n)`.
- **Ayuda de «Contra qué fondo»:** con «Uno compartido», «Se dibuja y se cuenta igual que «Fondo k (el de la izquierda)».»; con las demás,
  «Entre dos fondos hay dos postes: elige a cuál se pega el tope.».
- **Nota** cuando «Dónde va el tope» es una cara o «Las dos caras»: «Contra qué fondo» no aparece: en una cara hay un solo poste.
- **Resumen** (tarjeta e inspector): «Saque X in · ‹dónde› · en la frontal: sí/no.», con ‹dónde›: «en la cara izquierda», «en la cara
  derecha», «en las dos caras», «entre fondo k y fondo k+1, contra el fondo k» / «…, contra el fondo k+1» / «…, contra los dos» /
  «…, uno compartido», «no se dibuja», y para la combinación de hoy «entre fondo n−1 y fondo n, contra el fondo n, y en la cara derecha».
- Se quedan como están: «Saque» con su ayuda; «Dibujar también en la frontal» con «En lateral y en planta se dibuja siempre.»; la línea
  «En el dibujo: N topes, en X de Y celdas con larguero.».

Desviaciones del prototipo, a la vista del Owner: **DP-1**, la ayuda de «Uno compartido» pierde el «Hoy» inicial, que en el prototipo
comparaba con el modelo de hoy y en el producto no tiene con qué comparar; **DP-2**, no se añade la línea «En el dibujo: N tope(s) por
celda con larguero.»: con medio frente una celda lleva un tope por tramo cargado, así que «por celda» no sería cierto, y la línea de
piezas que ya existe cuenta las piezas reales del plan.

### 3.2 Dónde se dibuja cada opción

Posición = (fondo, en su poste delantero o trasero, espejado o no), la misma terna que ya usan la lateral y la planta.

| Opción | Posiciones |
|---|---|
| «Cara izquierda» | poste delantero del fondo 1, espejado |
| «Cara derecha» | poste trasero del fondo n, sin espejar |
| «Las dos caras» (1 fondo) | las dos de arriba |
| «Entre fondo k y fondo k+1», «Fondo k (el de la izquierda)» | poste trasero del fondo k |
| «…», «Fondo k+1 (el de la derecha)» | poste delantero del fondo k+1, espejado |
| «…», «Los dos» | las dos |
| «…», «Uno compartido» | poste trasero del fondo k (una sola pieza) |
| «Ninguno (no se dibuja)» | ninguna |
| «Entre fondo n−1 y fondo n y cara derecha» | poste delantero del fondo n, espejado, y poste trasero del fondo n |

Todas son posiciones que el código de hoy ya dibuja para alguna combinación; la cara izquierda con n ≥ 2 usa el mismo código que hoy
dibuja «Izquierda» con 1 fondo (Discovery §5). No hay geometría, bloque ni medida nueva.

### 3.3 Lo guardado

- **Campo nuevo** `SelectiveTopeConfig.Face`, enum `SelectiveTopeFace { None = 0, Left = 1, Right = 2, Both = 3 }`, por omisión `None`.
- **`TopeSpots`:** primero, como hoy, `Side = None` → ninguna posición. Después, `Face = Left` → la cara izquierda; `Face = Right` → la
  cara derecha; `Face = Both` con 1 fondo → las dos. `Face = None`, o `Both` con 2 o más fondos → la regla de hoy, sin cambiar una línea.
  La rama sin selección (`selection == null`) no cambia.
- **Racks guardados:** no tienen cara, así que se dibujan, se cuentan y se leen igual que hoy.
- **Cambio del número de fondos** (decisiones §7): «Cara izquierda» y «Cara derecha» se quedan en su cara con cualquier número de fondos;
  «Las dos caras» solo vale con 1 fondo, y con más manda lo guardado como hoy. Los huecos siguen la regla de hoy: el hueco del centro
  sigue al centro y un hueco elegido que deja de existir vuelve al centro.

### 3.4 Cómo lee el panel lo guardado

Regla pura en Application (`SelectiveTopePosition`, en `RackCad.Application/VentanaRackCad`), probada en Core, que el panel usa para
leer, escribir y poner palabras. Con n fondos:

1. `Side = None` → «Ninguno (no se dibuja)».
2. `Face = Left` → «Cara izquierda»; `Face = Right` → «Cara derecha»; `Face = Both` con 1 fondo → «Las dos caras».
3. 1 fondo: `Side` `Left` / `Right` / `Both` → «Cara izquierda» / «Cara derecha» / «Las dos caras».
4. n ≥ 2: `c` = `TopeFondo` si está en rango, si no `CentralFondo(n)`.
   - `c < n − 1` → «Entre fondo c+1 y fondo c+2», contra: compartido → «Uno compartido»; si no, `Side` `Left` / `Right` / `Both` →
     «Fondo c+1 (el de la izquierda)» / «Fondo c+2 (el de la derecha)» / «Los dos».
   - `c = n − 1` → `Side` `Left` → «Entre fondo n−1 y fondo n», «Fondo n (el de la derecha)»; `Right` → «Cara derecha»; `Both` →
     «Entre fondo n−1 y fondo n y cara derecha».

Invariante: lo que el panel muestra se dibuja exactamente en las posiciones de la tabla de §3.2 (INV-08).

### 3.5 Cómo escribe el panel

`idx(c) = (c == CentralFondo(n)) ? −1 : c`: el hueco del centro se guarda como hoy, «automático».

- «Cara izquierda» → `Face = Left`, `Side = Left`, `TopeFondo = idx(0)`.
- «Cara derecha» → `Face = Right`, `Side = Right`, `TopeFondo = idx(n − 1)`.
- «Las dos caras» (solo con 1 fondo) → `Face = Both`, `Side = Both`, `TopeFondo = −1`.
- «Entre fondo k y fondo k+1» → `Face = None`, `TopeFondo = idx(k − 1)` y el «Contra qué fondo» que había: el que mostraba el panel si ya
  era un hueco; si no, compartido → «Uno compartido» y si no, por `Side` (`Left` → izquierda, `Right` → derecha, `Both` o `None` → «Los
  dos»).
- «Contra qué fondo» sobre el hueco k que se muestra → `Face = None`, `TopeFondo = idx(k − 1)` y: «Uno compartido» → compartido, con
  `Side` = `Both` si era `None`; «Fondo k (el de la izquierda)» / «Fondo k+1 (el de la derecha)» / «Los dos» → no compartido, `Side`
  `Left` / `Right` / `Both`.
- Las opciones que solo se muestran al leer no se escriben. Una opción que no corresponde a n («Las dos caras» con n ≥ 2, un hueco fuera
  de rango) se rechaza con su motivo, sin escribir.
- Ninguna escritura toca el saque, la frontal ni las celdas. Todo pasa por `WriteSafety`, como los demás campos (deshacer, borrador
  modificado).

Con las caras, `Side` y `TopeFondo` quedan con la posición más cercana que el modelo de hoy sabe dibujar. Eso no cambia el dibujo con
este build (la cara manda) y es lo que leen quien no conoce la cara (§4).

### 3.6 Frontal

Sin cambio: cada fondo que dibuja su frontal dibuja el tope si «Dibujar también en la frontal» está marcado y `Side ≠ None`, sea cual
sea la posición elegida (Discovery §2).

### 3.7 Tope estructural

La regla no mira el tipo de cabecera. Mientras I-72 deje el plan vacío en cabeceras estructurales (`SelectiveTopePlan.Available`, A-11),
la cara guardada se conserva y vuelve a dibujarse cuando el rack vuelva a cabeceras formadas o exista un tope estructural.

## 4. Persistencia y compatibilidad

- `SelectiveTopeConfig.DeepCopy` copia `Face` (ADR-0014). El resolver y la vista por fondo ya copian con `DeepCopy`.
- `TopeSelectionDocument.Face` (`int?`) y `SafetySelectionDocument.TopeFace` (`int?`, `[JsonIgnore(Condition = WhenWritingNull)]`):
  se escribe solo si no es `None`. Al leer: ausente, 0 o fuera de 1…3 → `None`. Sin subir el esquema, como `DesviadorCellsByPost`.
- AUTH-13: el lector crudo conoce `TopeFace` (entero anulable); el canónico rechaza un valor fuera del enum («unaccredited or lossy
  authored value», como `BotaPlacement`) y pone `TopeFace ??= 0`; la comparación tipada compara `TopeFace`.
- Dinámico y Push Back comparten el DTO y nunca escriben la cara: sus documentos no cambian.
- **Quien no conoce la cara la pierde y dibuja con `Side` y `TopeFondo`:** el diálogo de seguridad del clásico al dar «Aceptar»
  (`SelectiveSafetyWindow.cs:950`) y un build anterior a I-73 que vuelva a guardar. Resultado, aceptado por el Owner (decisiones §7):
  - igual: las tres opciones de 1 fondo, todos los huecos y «Cara derecha»;
  - cambia: «Cara izquierda» con 2 o más fondos pasa a «Entre fondo 1 y fondo 2, contra el fondo 1»;
  - precisión que esta propuesta añade: lo guardado junto a la cara corresponde al número de fondos de cuando se eligió. Si después cambió
    el número de fondos, «Cara derecha» también cambia de lugar en esos dos caminos. Ningún otro camino pierde la cara.

## 5. Interfaz

- Panel de seguridad de la ventana, familia Topes. Los campos «Cuántos» (`shared`), «Fondo» (`fondo`) y «Lado» (`side`) se sustituyen por
  «Dónde va el tope» (`donde`) y «Contra qué fondo» (`contra`), en ese orden, después de «Saque» y antes de «Dibujar también en la
  frontal». Valores: `L`, `R`, `LR`, `g1`…`g(n−1)`, `N`, `gR`; y `left`, `right`, `both`, `shared`.
- Sin edición posible (rack bloqueado, borrador no editable): los dos campos se muestran deshabilitados, como hoy los demás.
- La tarjeta de Topes de la pestaña de seguridad usa el mismo resumen.
- Ni la matriz de celdas, ni el BOM, ni el clásico cambian de pantalla.

## 6. Semántica de fallo

- Lectura de un documento con `TopeFace` fuera de rango: el dominio lo lee como sin cara (regla de hoy) y AUTH-13 lo declara ilegible,
  como cualquier valor perdido.
- Escritura de una opción que no corresponde: rechazada en el campo con su motivo, sin escribir.
- No se añade ningún respaldo silencioso más. El del clásico y el del build anterior están escritos en §4.

## 7. No-objetivos

Espejar el dibujo; el editor clásico (decisiones §7); el tope de Push Back y Dinámico; la pieza del tope estructural (I-72); bloques,
conexiones, medidas o reglas geométricas nuevas; cambiar la frontal; cambiar el valor por omisión; análisis estructural.

## 8. Invariantes y obligaciones de prueba

El RED se mide quitando el cambio de producto que protege cada invariante (sabotaje) y se registra en la evidencia; las guardas pasan
antes y después.

| INV | Invariante | Prueba |
|---|---|---|
| INV-01 | Sin cara, `TopeSpots` da exactamente lo de hoy | Core: tabla completa n = 1…5 × compartido × `TopeFondo` (−1…n, uno fuera de rango) × `Side`, contra un oráculo con la regla de hoy copiada en la prueba; la caracterización y el golden siguen verdes. Guarda |
| INV-02 | Cada cara da su posición con cualquier n; `Both` solo con 1 fondo | Core, n = 1…5 |
| INV-03 | La lateral, la planta y el BOM siguen a la cara | Core, con el aparejo de la caracterización: cara izquierda = 0.875 con 2 y 3 fondos; cara derecha = 95.125 (2) y 149.125 (3); piezas = posiciones dibujadas |
| INV-04 | La frontal no cambia | Core: con frontal marcada, cada fondo dibuja lo mismo con cara que sin ella; nada con «Ninguno». Guarda |
| INV-05 | `Face` se copia y hace round-trip; `None` no se escribe | Core: `DeepCopy`; store del Selectivo y del proyecto; sin la clave `TopeFace` cuando es `None`; ausente y fuera de rango → `None` |
| INV-06 | AUTH-13 conoce `TopeFace` y rechaza valores fuera del enum | Core: censo del lector crudo (Dinámico y Push Back); canónico; dos vistas que solo difieren en la cara son distintas |
| INV-07 | Los censos clasifican el campo | Core: `WorkspaceDraftPilotStateTests`, `PushBackEditableStateCopyTests`, `PushBackFullDraftLoadTests` y `I58F1DomainOracle` |
| INV-08 | Lo que el panel lee es lo que se dibuja | Core: para todo estado guardado de INV-01 y con cara, las posiciones de la opción leída (tabla §3.2) = `TopeSpots` |
| INV-09 | Lo que el panel escribe se dibuja y se vuelve a leer igual | Core: n = 1…5, toda opción ofrecida × todo «Contra qué fondo» → `TopeSpots` = tabla §3.2 y la lectura devuelve la opción; las caras se conservan al cambiar n; «Las dos caras» con n ≥ 2 vuelve a la regla de hoy |
| INV-10 | Sin la cara, lo guardado junto a ella dibuja lo de §4 | Core: escribir cada cara, quitar la cara y comparar `TopeSpots` con §4 |
| INV-11 | El «Aceptar» del clásico deja lo que dice §4 | UI, sobre el diálogo clásico sin modificarlo (patrón de `ClassicSafetyAcceptTests`, categoría de esas pruebas): «Cara derecha» y «Cara izquierda» con 2 fondos |
| INV-12 | El panel muestra los campos, opciones, ayudas, nota y resumen de §3.1 y §5 | UI: n = 1, 2, 3 y 4; «Ninguno» y la combinación de hoy solo al leer; «Contra qué fondo» solo en un hueco; deshabilitados sin edición; se actualizan `RackCadSafetyPanelTests.cs:396` y `SelectiveSafetyTabTests.cs:227` |
| INV-13 | Mismas palabras en campo y resumen | Core: para n = 1…5, el resumen de cada opción contiene las palabras de la opción |
| INV-14 | Dinámico y Push Back no escriben `TopeFace` | Core: sus documentos ricos no tienen la clave. Guarda |

## 9. Owner Validation

Sobre el Candidato, con el DLL del worktree. No la autoriza la orden de decisiones §6.

| OV | Escenario |
|---|---|
| OV-1 | 2 fondos, «Cara izquierda»: lateral y planta con el tope en el poste delantero del fondo 1; BOM |
| OV-2 | 2 fondos, «Cara derecha»: en el poste trasero del fondo 2 |
| OV-3 | 3 fondos: por omisión «Entre fondo 2 y fondo 3», «Uno compartido»; después «Los dos»: dos topes en el hueco |
| OV-4 | 4 fondos: por omisión «Entre fondo 2 y fondo 3» |
| OV-5 | 1 fondo: las tres opciones |
| OV-6 | Un rack dibujado antes de I-73 con «Fondo 2» + «Ambos» (2 fondos): el panel lo muestra como «Entre fondo 1 y fondo 2 y cara derecha»; «Actualizar» sin cambios dibuja lo mismo |
| OV-7 | «Cara derecha» y después cambiar el número de fondos: sigue en la cara derecha |
| OV-8 | Guardar, cerrar y reabrir el DWG; `RACKDUPLICAR`; «Insertar vista»: la cara se conserva |
| OV-9 | Frontal con «Dibujar también en la frontal» |
| OV-10 | `RACKEDITAR` sobre «Cara izquierda» con 2 fondos y «Aceptar» en su diálogo de seguridad: queda «Entre fondo 1 y fondo 2, contra el fondo 1» (la limitación aceptada) |

## 10. Archivos calientes y ownership

- **Escritura prevista.** Domain: `Systems/Selective/SelectiveSafetyConfig.cs` (enum y campo). Application:
  `Persistence/SafetySelectionDocuments.cs`, `Persistence/SelectivePalletDesignDocument.cs` (solo la propiedad nueva de
  `SafetySelectionDocument`), `Systems/Shared/AuthoredRawReader.Shapes.cs`, `Systems/Shared/AuthoredCanonical.cs`,
  `Systems/Shared/AuthoredTypedValues.cs`, `Systems/Selective/SelectiveSafetyPlacement.cs` (solo `TopeSpots`) y el archivo nuevo
  `VentanaRackCad/SelectiveTopePosition.cs`. UI: `VentanaRackCad/RackCadSafetyPanel.cs` (`BuildTope`, `TopeConfig`). Pruebas y
  documentos de I-73.
- **No se tocan:** `SelectiveTopePlan.cs`, `SelectivePalletDesign.cs` (sin accesor plano nuevo), el Plugin y, por STOP, el editor clásico
  (`SelectiveSafetyWindow.cs`, `SafetyTopeGridWindow.cs`, `RackSelectiveWindow.xaml.cs`) y `RackCabeceraCommands.Door.cs`.
- **Intersección:** I-72 cambia ocho de estos archivos en otras regiones (Discovery §8). La segunda en integrarse reconcilia y conserva
  las dos reglas (I-72 decisiones §44).

## 11. Gates

- **G1 — modelo, dibujo, persistencia y panel.** INV-01…INV-14. RED por sabotaje registrado; GREEN; Core Full y UI Full sobre el commit
  con el árbol limpio; build del Plugin; CI leído. Es todo lo que autoriza la orden de decisiones §6.
- Después, con el Owner: Candidato, smoke en AutoCAD y Owner Validation (§9).

## 12. Para el Architect

- EXP-01 clase A cerrada por decisión del Owner (decisiones §7); §4 añade una precisión sobre esa misma limitación (cambio del número de
  fondos después de elegir la cara), forzada por la misma decisión de no tocar el clásico.
- DP-1 y DP-2 son desviaciones del prototipo, escritas para que el Owner las vea.
- `idx` guarda el hueco del centro como «automático», como hoy, para que elegir el hueco del centro deje lo mismo que el valor por
  omisión.
- `Face = Both` con 2 o más fondos no cuenta (decisiones §7); no se ofrece como opción de solo lectura porque no se dibuja.
