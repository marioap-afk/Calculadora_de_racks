# I-73 — Proposal V2: tope del Selectivo con cualquier número de fondos

Frozen: NO

Unit: `I-73`. Workflow: V2. Arquetipo: FOUNDATION EVOLUTION (M-02, M-04, M-05, M-08). Rama `feature/tope-doble-profundidad`,
base `a0e12832`. Discovery: [I-73-discovery.md](I-73-discovery.md) (con su adenda §14). Contrato:
[I-73-tope-doble-profundidad.md](I-73-tope-doble-profundidad.md). Decisiones del Owner: [decisions/I-73.md](../automation/decisions/I-73.md)
§4 (modelo), §5 (prototipo), §6 (orden), §7 y §8 (clásico y cambio del número de fondos). Sustituye a la
[Proposal V1](I-73-proposal-v1.md), que el Architect dejó en `BLOCKED — OWNER DECISION` (decisiones §8). El delta está en §13 y la
disposición de cada hallazgo en §14.

**IMPLEMENTATION AUTHORIZATION = NO** hasta el Freeze de la versión que el Architect deje en `AGREED` (decisiones §6).

## 1. Problema

Un rack de doble profundidad pegado a una pared se carga por un solo pasillo y su tope va en la cara de la pared. Hoy, con 2 o más
fondos, ninguna opción pone el tope en la cara izquierda, y la cara derecha solo sale con «Fondo n» + «Derecha» (Discovery §2). El Owner
pidió un solo modelo para cualquier número de fondos, con las mismas palabras en el campo, su ayuda y el resumen (decisiones §4).

## 2. Autoridades

- Modelo y palabras: decisiones §4; interfaz: el prototipo aprobado (decisiones §5); límites: decisiones §7 y §8.
- Posición de cada tope: `SelectiveSafetyPlacement.TopeSpots`, único dueño; su regla de hoy (I-46, ID12) queda intacta para todo lo
  guardado sin cara.
- Copia y persistencia: ADR-0014, con la excepción que el Owner aceptó (decisiones §7 y §8; M-08, §4). Editor soportado: la ventana
  RackCad; el clásico no se toca (ADR-0052, decisiones §7).
- «Ninguno» solo cuando se lee (SG-07).

## 3. Comportamiento

### 3.1 Palabras

- **«Dónde va el tope»**, de izquierda a derecha como en la lateral y la planta (el fondo 1 a la izquierda):
  - 1 fondo: «Cara izquierda», «Cara derecha», «Las dos caras».
  - n ≥ 2 fondos: «Cara izquierda», «Entre fondo 1 y fondo 2», …, «Entre fondo n−1 y fondo n», «Cara derecha».
  - Solo cuando el rack leído lo tiene, al final de la lista: con n ≥ 2, la combinación guardada de hoy «Fondo n» + «Ambos», que se
    llama «Entre fondo n−1 y fondo n y cara derecha»; y «Ninguno (no se dibuja)».
- **«Contra qué fondo»**, solo cuando «Dónde va el tope» es «Entre fondo k y fondo k+1»: «Fondo k (el de la izquierda)», «Fondo k+1 (el de
  la derecha)», «Los dos», «Uno compartido».
- **Ayuda de «Dónde va el tope»:** «De izquierda a derecha, como en la lateral y la planta.» y, con 1 fondo, « Con 1 fondo solo hay las
  dos caras.»; con más, « Por omisión, el hueco del centro: entre fondo c+1 y fondo c+2.», con `c = CentralFondo(n)`.
- **Ayuda de «Contra qué fondo»:** con «Uno compartido», «Se dibuja y se cuenta igual que «Fondo k (el de la izquierda)».»; con las demás,
  «Entre dos fondos hay dos postes: elige a cuál se pega el tope.».
- **Nota** cuando «Dónde va el tope» es «Cara izquierda», «Cara derecha» o «Las dos caras»: «Contra qué fondo» no aparece: en una cara hay
  un solo poste. Con «Entre fondo n−1 y fondo n y cara derecha» y con «Ninguno (no se dibuja)» no aparecen ni «Contra qué fondo» ni la
  nota.
- **Resumen** (tarjeta e inspector): «Saque X in · ‹dónde› · en la frontal: sí/no.», con ‹dónde› según la tabla de §3.8.
- **Línea de piezas:** la de hoy, «En el dibujo: N topes, en X de Y celdas con larguero.», seguida, cuando la opción dibuja algo, de la
  línea del prototipo con su salvedad: «P por celda con larguero; en un medio frente, por tramo cargado.», con P = «1 tope» o «2 topes»
  (el número de posiciones de la opción, §3.2). La salvedad sigue a la de la parrilla («En un medio frente, por tramo.»,
  `RackCadSafetyPanel.cs:747`).
- Se quedan como están: «Saque» con su ayuda; «Dibujar también en la frontal» con «En lateral y en planta se dibuja siempre.».

Desviaciones del prototipo, a la vista del Owner antes de la Owner Validation:

- **DP-1:** la ayuda de «Uno compartido» pierde el «Hoy» inicial, que en el prototipo comparaba con el modelo de hoy y en el producto no
  tiene con qué comparar. Las palabras de la opción no cambian.
- **DP-3:** el esquema de la lateral del prototipo (elegir con un clic, con la pared y el pasillo dibujados) no se implementa; la elección
  se hace con los dos campos, con las mismas palabras y en el mismo orden de izquierda a derecha.

La DP-2 de la V1 se retira: la línea por celda del prototipo se conserva con su salvedad.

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
- **Racks guardados:** no tienen cara, así que se dibujan, se cuentan y se leen igual que hoy mientras no se edite su tope ni su número
  de fondos en la ventana.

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

`idx(c) = (c == CentralFondo(n)) ? −1 : c`: el hueco del centro se guarda como hoy, «automático», para que elegirlo deje lo mismo que el
valor por omisión.

- «Cara izquierda» → `Face = Left`, `Side = Left`, `TopeFondo = 0`, no compartido.
- «Cara derecha» → `Face = Right`, `Side = Right`, `TopeFondo = n − 1`, no compartido.
- «Las dos caras» (solo con 1 fondo) → `Face = Both`, `Side = Both`, `TopeFondo = −1`; compartido no cambia, para que con más fondos quede
  lo de hoy (decisiones §7).
- «Entre fondo k y fondo k+1» → se escribe el «Contra qué fondo» heredado con la regla de «Contra qué fondo» de abajo. El heredado es el
  que mostraba el panel si ya era un hueco; si no, compartido → «Uno compartido» y, si no, por `Side`: `Left` → «Fondo k (el de la
  izquierda)», `Right` → «Fondo k+1 (el de la derecha)», `Both` o `None` → «Los dos».
- «Contra qué fondo» sobre el hueco k → `Face = None`, `TopeFondo = idx(k − 1)` y: «Uno compartido» → compartido, con `Side = Both` si era
  `None`; «Fondo k (el de la izquierda)» / «Fondo k+1 (el de la derecha)» / «Los dos» → no compartido, `Side` `Left` / `Right` / `Both`.
- Las opciones que solo se muestran al leer no se escriben. Una opción que no corresponde a n («Las dos caras» con n ≥ 2, un hueco fuera
  de rango) se rechaza con su motivo, sin escribir.
- Ninguna escritura toca el saque, la frontal ni las celdas. Todo pasa por `WriteSafety`, como los demás campos (deshacer, borrador
  modificado).

Con las caras, `Side` y `TopeFondo` quedan con una posición que el modelo de hoy sabe dibujar. Eso no cambia el dibujo con este build (la
cara manda) y es lo que lee quien no conoce la cara (§4).

### 3.6 Cambio del número de fondos en la ventana

En la ventana el número de fondos cambia solo en `SelectiveDraftEditor.SetFondoCount` (MEASURED, Discovery §14). Ahí, antes de cambiar el
número, el tope se lee con el número anterior (§3.4); si se lee «Cara izquierda» o «Cara derecha», tenga o no el campo `Face`, después
del cambio se escribe otra vez esa cara con el número nuevo (§3.5). La regla vive en `SelectiveTopePosition` y `SetFondoCount` solo la
llama para la selección de tope. Así:

- una cara elegida se queda en su cara (decisiones §7), y lo guardado junto a ella corresponde siempre al número de fondos vigente;
- un tope de antes de I-73 que el panel muestra como cara («Izquierda» o «Derecha» con 1 fondo; «Fondo n» + «Derecha» con n ≥ 2) se
  queda en su cara, como el panel lo muestra, y desde ese cambio guarda la cara.

Lo demás no se toca: «Las dos caras», «Ninguno», la combinación de hoy y los huecos dibujan con lo guardado y el número nuevo, la regla
de hoy. Para un hueco:

- el del centro, guardado «automático», sigue al centro;
- uno con fondo guardado que sigue en rango se queda en ese fondo;
- si desaparece solo el fondo de la derecha del hueco (`TopeFondo = n − 1` con el número nuevo), el tramo pasa a ser el último fondo
  (regla de I-46): «Fondo k (el de la izquierda)» va al poste delantero del fondo k y se lee «Entre fondo k−1 y fondo k», «Fondo k (el de
  la derecha)»; «Fondo k+1 (el de la derecha)» va a la cara derecha; «Los dos», y «Uno compartido» con `Side = Both`, dan las dos piezas
  de «Entre fondo n−1 y fondo n y cara derecha»;
- si el fondo guardado queda fuera de rango, va al hueco del centro;
- con 1 fondo, todo hueco pasa a las caras según `Side`.

Si la recomposición del cambio falla, la ventana restaura el último diseño válido, seguridad incluida, como hoy.

### 3.7 Frontal

Sin cambio: cada fondo que dibuja su frontal dibuja el tope si «Dibujar también en la frontal» está marcado y `Side ≠ None`, sea cual
sea la posición elegida (Discovery §2). El contrato §4 se alinea con este texto.

### 3.8 Tabla del resumen

| «Dónde va el tope» | «Contra qué fondo» | ‹dónde› |
|---|---|---|
| «Cara izquierda» | — | «en la cara izquierda» |
| «Cara derecha» | — | «en la cara derecha» |
| «Las dos caras» | — | «en las dos caras» |
| «Entre fondo k y fondo k+1» | «Fondo k (el de la izquierda)» | «entre fondo k y fondo k+1, contra el fondo k» |
| «Entre fondo k y fondo k+1» | «Fondo k+1 (el de la derecha)» | «entre fondo k y fondo k+1, contra el fondo k+1» |
| «Entre fondo k y fondo k+1» | «Los dos» | «entre fondo k y fondo k+1, contra los dos» |
| «Entre fondo k y fondo k+1» | «Uno compartido» | «entre fondo k y fondo k+1, uno compartido» |
| «Entre fondo n−1 y fondo n y cara derecha» | — | «entre fondo n−1 y fondo n, contra el fondo n, y en la cara derecha» |
| «Ninguno (no se dibuja)» | — | «no se dibuja» |

### 3.9 Tope estructural

La regla no mira el tipo de cabecera. Mientras I-72 deje el plan vacío en cabeceras estructurales (`SelectiveTopePlan.Available`, A-11),
la cara guardada se conserva y vuelve a dibujarse cuando el rack vuelva a cabeceras formadas o exista un tope estructural.

## 4. Persistencia y compatibilidad

- `SelectiveTopeConfig.DeepCopy` copia `Face` (ADR-0014). El resolver, la vista por fondo y la ventana principal de `RACKEDITAR` ya copian
  con `DeepCopy`.
- `TopeSelectionDocument.Face` (`int?`) y `SafetySelectionDocument.TopeFace` (`int?`, `[JsonIgnore(Condition = WhenWritingNull)]`):
  se escribe solo si no es `None`. Al leer: ausente, 0 o fuera de 1…3 → `None`. Sin subir el esquema, como `DesviadorCellsByPost`.
- **Selectivo:** la lectura de un `TopeFace` fuera de rango es silenciosa y da `None` (la regla de hoy), como `ToSafetySide` con un lado
  desconocido. La comparación entre vistas hermanas de `SelectiveAuthoredAuthority` es estructural sobre el árbol persistido e incluye
  todo campo por omisión, así que dos vistas que solo difieren en `TopeFace` son divergentes.
- **AUTH-13** (lector de Dinámico y Push Back, que comparten el DTO y nunca escriben la cara): el lector crudo conoce `TopeFace`
  (entero anulable); el canónico rechaza un valor fuera del enum («unaccredited or lossy authored value», como `BotaPlacement`) y pone
  `TopeFace ??= 0`; la comparación tipada compara `TopeFace`. Sus documentos no cambian.
- **Quien no conoce la cara la pierde** y dibuja con `Side` y `TopeFondo`: el diálogo de seguridad del clásico al dar «Aceptar» (rehace
  las selecciones, `SelectiveSafetyWindow.cs:950` y siguientes; MEASURED en el Discovery) y un build anterior a I-73 que vuelva a guardar
  el rack (RECONSTRUCTED: el DTO anidado de la selección no tiene `[JsonExtensionData]`, así que un miembro que el build no conoce se
  pierde al volver a guardar; INV-05 mide ese mecanismo con este build y un miembro que no conoce). Resultado, aceptado por el Owner
  (decisiones §7 y §8):
  - igual: las tres opciones de 1 fondo, todos los huecos y la combinación de hoy;
  - «Cara izquierda»: con 2 o más fondos pasa a «Entre fondo 1 y fondo 2, contra el fondo 1», con cualquier número de fondos; con 1
    fondo, igual;
  - «Cara derecha»: igual, salvo que el número de fondos se haya cambiado en el editor clásico después de elegirla (en la ventana, §3.6
    reescribe lo guardado). Entonces, de n0 a n1 fondos: con n1 > n0 pasa a «Entre fondo n0 y fondo n0+1, contra el fondo n0+1»; con
    2 ≤ n1 < n0, al hueco del centro, contra el fondo de la derecha; con n1 = 1, igual.
- **M-08:** perder el campo en el clásico contradice ADR-0014 («rompe en silencio y no está permitido»). Es una excepción acotada que
  aceptó el Owner (decisiones §7 y §8) y se registra como nota posterior en ADR-0014, que sigue `aceptado`.

## 5. Interfaz

- Panel de seguridad de la ventana, familia Topes. Los campos «Cuántos» (`shared`), «Fondo» (`fondo`) y «Lado» (`side`) se sustituyen por
  «Dónde va el tope» (`donde`) y «Contra qué fondo» (`contra`), en ese orden, después de «Saque» y antes de «Dibujar también en la
  frontal». Valores: `L`, `R`, `LR`, `g1`…`g(n−1)`, `gR`, `N`; y `left`, `right`, `both`, `shared`.
- Sin edición posible (rack bloqueado, borrador no editable): los dos campos se muestran deshabilitados, como hoy los demás.
- La tarjeta de Topes de la pestaña de seguridad usa el mismo resumen.
- Ni la matriz de celdas, ni el BOM, ni el clásico cambian de pantalla.

## 6. Semántica de fallo

- Selectivo: un `TopeFace` fuera de rango se lee en silencio como sin cara (§4). Dos vistas hermanas que difieren en `TopeFace` son
  divergentes y `SelectiveAuthoredAuthority` lo dice, como con cualquier otro campo.
- Dinámico y Push Back: AUTH-13 declara ilegible un `TopeFace` fuera del enum.
- Escritura de una opción que no corresponde: rechazada en el campo con su motivo, sin escribir.
- No se añade ningún otro respaldo silencioso. El del clásico y el del build anterior están escritos en §4.

## 7. No-objetivos

Espejar el dibujo; el editor clásico (decisiones §7 y §8); el tope de Push Back y Dinámico; la pieza del tope estructural (I-72);
bloques, conexiones, medidas o reglas geométricas nuevas; cambiar la frontal; cambiar el valor por omisión; cambiar lo que hace un
hueco al cambiar el número de fondos (§3.6); el esquema de la lateral del prototipo (DP-3); análisis estructural.

## 8. Invariantes y obligaciones de prueba

El RED se mide quitando el cambio de producto que protege cada invariante (sabotaje) y se registra en la evidencia; las guardas pasan
antes y después, y además se ponen en rojo con el sabotaje indicado. Las tablas de §3.2, §3.8 y §4 se escriben a mano en las pruebas,
no se derivan de `SelectiveTopePosition` ni de `TopeSpots`.

| INV | Invariante | Prueba |
|---|---|---|
| INV-01 | Sin cara, `TopeSpots` da exactamente lo de hoy | Core: tabla completa n = 1…5 × compartido × `TopeFondo` (−1…n, uno fuera de rango) × `Side`, contra un oráculo con la regla de hoy copiada en la prueba; la caracterización y el golden siguen verdes. Guarda; sabotaje: `Face = Both` activo con n ≥ 2 |
| INV-02 | Cada cara da su posición con cualquier n; `Both` solo con 1 fondo | Core, n = 1…5. Sabotaje: el mismo de INV-01 |
| INV-03 | La lateral, la planta y el BOM siguen a la cara | Core, con el aparejo de la caracterización: X de la lateral y de la planta, espejo y piezas; cara izquierda = 0.875 con 1, 2 y 3 fondos; cara derecha = 41.125 (1), 95.125 (2) y 149.125 (3); con una celda apagada, esa celda no lleva tope y las demás siguen la cara |
| INV-04 | La frontal no cambia | Core: con frontal marcada, cada fondo dibuja lo mismo con cara que sin ella; nada con «Ninguno». Guarda; sabotaje: frontal condicionada a la cara |
| INV-05 | `Face` se copia y hace round-trip; `None` no se escribe; un miembro desconocido de la selección se pierde al volver a guardar | Core: `DeepCopy`; store del Selectivo y del proyecto; sin la clave `TopeFace` cuando es `None` (sabotaje: quitar `WhenWritingNull`); ausente y fuera de rango → `None`; un miembro que el build no conoce dentro de una selección no sobrevive a leer y volver a guardar |
| INV-06 | AUTH-13 conoce `TopeFace` en Dinámico y Push Back; las vistas Selectivo comparan la cara | Core: censo del lector crudo; canónico rechaza fuera del enum; comparación tipada; dos vistas Selectivo que solo difieren en `TopeFace` son divergentes para `SelectiveAuthoredAuthority` |
| INV-07 | Los censos clasifican el campo | Core: `WorkspaceDraftPilotStateTests`, `PushBackEditableStateCopyTests`, `PushBackFullDraftLoadTests` y `I58F1DomainOracle` |
| INV-08 | Lo que el panel lee es lo que se dibuja | Core: para todo estado guardado de INV-01, y para todo estado con cara, las posiciones de la opción leída (tabla §3.2 escrita en la prueba) = `TopeSpots` |
| INV-09 | Lo que el panel escribe se dibuja y se vuelve a leer igual | Core: n = 1…5; partiendo de todo estado de INV-08 («Ninguno» con y sin compartido, la combinación de hoy, `c = n−1` con `Left`, `Face = Both` con n ≥ 2, las caras y los estados de antes que se leen como cara) × toda opción ofrecida × todo «Contra qué fondo» → `TopeSpots` = tabla §3.2 y la lectura devuelve la opción; nunca queda «Ninguno» tras elegir una opción; «Las dos caras» con n ≥ 2 se rechaza |
| INV-10 | Sin la cara, lo guardado junto a ella dibuja lo de §4 | Core: elegir cada cara con n0 fondos; pasar a n1 por la ventana (`SetFondoCount`) o sin ella (como el clásico), n0 y n1 = 1…5; quitar la cara; comparar `TopeSpots` con la tabla de §4 escrita en la prueba |
| INV-11 | El «Aceptar» del clásico deja lo que dicen §4 y §3.5 | UI, sobre el diálogo clásico sin modificarlo (patrón de `ClassicSafetyAcceptTests`, en su categoría): «Cara derecha» y «Cara izquierda» con 2 fondos; y, para todo tope sin cara, lo que escribe la ventana es lo que deja el «Aceptar» del clásico (la prueba de `RackCadSafetyPanelTests.cs:164-209` se reescribe sobre un hueco con «Los dos», el equivalente del «f» de hoy) |
| INV-12 | El panel muestra los campos, opciones, ayudas, nota, resumen y línea de piezas de §3.1 y §5 | UI: n = 1, 2, 3 y 4; «Ninguno» y la combinación de hoy solo al leer, sin «Contra qué fondo» ni nota; «Contra qué fondo» solo en un hueco; la línea por celda con su salvedad, con 1 y con 2 topes; deshabilitados sin edición. Se actualizan `RackCadSafetyPanelTests.cs:164-209` y `:396-421`, y `SelectiveSafetyTabTests.cs:200` (pasa a «en las dos caras») y `:227` |
| INV-13 | Mismas palabras en campo y resumen | Core: para n = 1…5, el resumen de cada (opción, contra) es el ‹dónde› de la tabla §3.8 escrita en la prueba; para las caras y los huecos, además, el ‹dónde› contiene, sin distinguir mayúsculas, las palabras de la opción |
| INV-14 | Dinámico y Push Back no escriben `TopeFace` | Core: sus documentos ricos no tienen la clave. Guarda; sabotaje: el mismo de INV-05 |
| INV-15 | El cambio del número de fondos en la ventana conserva las caras y no toca lo demás | Core, sobre `SelectiveDraftEditor`: n0 y n1 = 1…5; una cara (con `Face` o un estado de antes que se lee como cara) sigue siendo esa cara y queda con `Face` y lo de §3.5 para n1; «Las dos caras», «Ninguno», la combinación de hoy y todo hueco quedan con lo guardado sin cambio y dibujan la regla de hoy con n1 (§3.6) |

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
| OV-7 | «Cara derecha» y después cambiar el número de fondos: sigue en la cara derecha. Lo mismo con un rack dibujado antes de I-73 con «Fondo 2» + «Derecha» (2 fondos), que el panel muestra como «Cara derecha» |
| OV-8 | Guardar, cerrar y reabrir el DWG; `RACKDUPLICAR`; «Insertar vista»: la cara se conserva |
| OV-9 | «Cara izquierda» con 2 fondos y «Dibujar también en la frontal»: las frontales de los dos fondos dibujan el tope |
| OV-10 | `RACKEDITAR` sobre «Cara izquierda» con 2 fondos y «Aceptar» en su diálogo de seguridad: queda «Entre fondo 1 y fondo 2, contra el fondo 1» (la limitación aceptada) |

## 10. Archivos calientes y ownership

- **Escritura prevista.** Domain: `Systems/Selective/SelectiveSafetyConfig.cs` (enum y campo). Application:
  `Persistence/SafetySelectionDocuments.cs`, `Persistence/SelectivePalletDesignDocument.cs` (solo la propiedad nueva de
  `SafetySelectionDocument`), `Systems/Shared/AuthoredRawReader.Shapes.cs`, `Systems/Shared/AuthoredCanonical.cs`,
  `Systems/Shared/AuthoredTypedValues.cs`, `Systems/Selective/SelectiveSafetyPlacement.cs` (solo `TopeSpots`),
  `VentanaRackCad/SelectiveDraftEditor.cs` (solo `SetFondoCount`) y el archivo nuevo `VentanaRackCad/SelectiveTopePosition.cs`. UI:
  `VentanaRackCad/RackCadSafetyPanel.cs` (`BuildTope`, `TopeConfig` y la línea de piezas del tope). Documentos: la nota posterior de
  `docs/adr/0014-copia-central-seguridad-selectivo.md`, el Discovery (adenda), el contrato y los documentos de I-73. Pruebas de I-73 y
  las existentes nombradas en INV-07, INV-11 e INV-12.
- **No se tocan:** `SelectiveTopePlan.cs`, `SelectivePalletDesign.cs` (sin accesor plano nuevo), el Plugin y, por STOP, el editor clásico
  (`SelectiveSafetyWindow.cs`, `SafetyTopeGridWindow.cs`, `RackSelectiveWindow.xaml.cs`) y `RackCabeceraCommands.Door.cs`.
- **Intersección:** solo I-72 toca archivos de esta lista: siete de producto (los seis del Discovery §8 y `SelectiveDraftEditor.cs`, fuera
  de `SetFondoCount`; Discovery §14) y tres de las pruebas existentes que se actualizan, siempre en otras regiones. La segunda en
  integrarse reconcilia y conserva las dos reglas (I-72 decisiones §44).

## 11. Gates

- **G1 — modelo, dibujo, persistencia, cambio de fondos y panel.** INV-01…INV-15. RED por sabotaje registrado; GREEN; Core Full y UI Full
  sobre el commit con el árbol limpio; build del Plugin; CI leído. Es todo lo que autoriza la orden de decisiones §6.
- Después, con el Owner: Candidato, smoke en AutoCAD y Owner Validation (§9).

## 12. Para el Architect

- AR-02 lo decidió el Owner (decisiones §8) sobre el alcance que queda tras AR-01 y §3.6. AR-03 se resuelve por la opción (a) y AR-10
  conserva la línea del prototipo, así que no queda ninguna decisión del Owner abierta.
- §3.6 es la única escritura nueva fuera del panel. Corre dentro de la misma edición de «Número de fondos», con su deshacer y su
  restauración si la recomposición falla.
- «Las dos caras» no toca compartido para que con más fondos quede exactamente lo de hoy (decisiones §7); las dos caras sí lo fijan, para
  que sin la cara se lea «contra el fondo 1» y no «Uno compartido».

## 13. Delta respecto de la V1

1. §3.5: «Cara izquierda» guarda `TopeFondo = 0` y no compartido; «Cara derecha» guarda `TopeFondo = n − 1` y no compartido (antes
   `idx(0)` e `idx(n − 1)`, sin fijar compartido).
2. §3.5: el «Contra qué fondo» heredado al elegir un hueco se escribe con la regla de «Contra qué fondo».
3. §3.6 nuevo: cambio del número de fondos en la ventana (`SetFondoCount`) y la regla real de los huecos. Sustituye la frase de la V1
   §3.3 «un hueco elegido que deja de existir vuelve al centro», que era falsa.
4. §3.1: se retira la DP-2 y se conserva la línea por celda del prototipo con su salvedad; se declara la DP-3; la combinación de hoy y
   «Ninguno» sin «Contra qué fondo» ni nota; la tabla del resumen pasa a §3.8.
5. §4: alcance exacto de la limitación (decisiones §8); M-08 y la nota posterior en ADR-0014; el build anterior pasa a RECONSTRUCTED con
   una medición del mecanismo; semántica del Selectivo frente a AUTH-13.
6. §6: semántica de fallo reescrita por sistema.
7. §8: INV-03, INV-05, INV-06, INV-09…INV-13 ampliadas; sabotajes de las guardas; INV-15 nueva; tablas escritas en las pruebas.
8. §9: OV-7 con un rack de antes de I-73; OV-9 con una cara.
9. §10: `SelectiveDraftEditor.cs` (solo `SetFondoCount`), la nota de ADR-0014 y las pruebas existentes que cambian.
10. Fuera de la propuesta: M-08 activado en el Discovery (adenda §14) y en el contrato; contrato §4 alineado con la frontal.

## 14. Disposición de los hallazgos del Architect sobre la V1

| ID | Clase | Disposición |
|---|---|---|
| AR-01 | REQUIRED | Aceptado. §3.5: `TopeFondo = 0` literal y no compartido; INV-10 recorre n0 × n1 = 1…5 por los dos caminos; OV-10 e INV-11 esperan «contra el fondo 1», que ahora es lo que se lee |
| AR-02 | REQUIRED (Owner) | Decidido por el Owner: «Aceptarlo también (Recomendado)» (decisiones §8), sobre el alcance que queda con la mitigación de §3.6. §4 escribe ese alcance; INV-10 e INV-11 lo miden |
| AR-03 | REQUIRED | Aceptado, opción (a): §3.6 escribe la cara de un estado de antes que se lee como cara, solo al cambiar el número de fondos en la ventana. INV-09, INV-15 y OV-7 incluyen ese estado |
| AR-04 | REQUIRED | Aceptado. §3.6 escribe la regla real de los huecos; INV-15 la mide contra la regla de hoy con n1 |
| AR-05 | REQUIRED | Aceptado. §3.8 es la tabla explícita; INV-13 la usa como oráculo y la contención solo para caras y huecos |
| AR-06 | REQUIRED | Aceptado. INV-11 e INV-12 nombran `RackCadSafetyPanelTests.cs:164-209` (reescrita sobre un hueco con «Los dos», con el invariante acotado a topes sin cara) y `SelectiveSafetyTabTests.cs:200` |
| AR-07 | REQUIRED | Aceptado. M-08 activado en la propuesta, el Discovery (adenda §14) y el contrato; nota posterior en ADR-0014 citando decisiones §7 y §8 |
| AR-08 | REQUIRED | Aceptado. §3.5 escribe el heredado con la regla de «Contra qué fondo»; INV-09 parte de todo estado de INV-08 |
| AR-09 | REQUIRED | Aceptado. §4 y §6 separan el Selectivo (lectura silenciosa, comparación estructural) de AUTH-13 (Dinámico y Push Back); INV-06 añade la divergencia de dos vistas Selectivo |
| AR-10 | REQUIRED | Aceptado: se conserva la línea del prototipo con la salvedad del medio frente (§3.1); INV-12 la prueba. No hace falta preguntar al Owner |
| AR-11 | OPTIONAL | Aceptado: INV-03 con la X de la planta y una celda apagada |
| AR-12 | OPTIONAL | Aceptado: sabotajes de INV-01, INV-02, INV-04, INV-05 e INV-14 |
| AR-13 | OPTIONAL | Aceptado: §8 dice que las tablas se escriben en las pruebas |
| AR-14 | OPTIONAL | Aceptado: RECONSTRUCTED en §4, con la medición del mecanismo en INV-05 |
| AR-15 | OPTIONAL | Aceptado: DP-3 declarada; la combinación de hoy y «Ninguno» sin «Contra qué fondo» ni nota |
| AR-16 | OPTIONAL | Aceptado: contrato §4 alineado con §3.7; OV-9 con una cara |
