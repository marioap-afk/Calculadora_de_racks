---
schema: rackcad-initiative/v2
id: I-74-L04
title: Ampliación del sistema paramétrico — Lote 04, vínculos por elemento (Selectivo)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L04 (Lote 04; la «U2» de CD-L03-26)
archetype: NEW ARCHITECTURE
materiality: [M-01, M-02, M-03, M-04, M-05, M-06, M-07, M-08]
branch: architecture/ampliacion-sistema-parametrico-l04
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, feature/selectivo-mezzanine, feature/plantillas-cabecera]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main, apilada sobre la rama del Lote 03 (merge 5091df02); se integra después de los Lotes 02 y 03; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence, autocad-plugin]
consumes: [I-74-L03 (READY FOR OWNER VALIDATION, Candidato cd50e3af; consumido desde su rama)]
extends: [Linked Properties — extension de I-74 Lote 03 (catálogo de una fila por medida)]
introduces: [Lugar de un vínculo (SelectivePlace)]
discovery_ref: docs/initiatives/I-74-L04-vinculos-por-elemento.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L04-vinculos-por-elemento.md §7
decision_refs: [docs/automation/decisions/I-74-L04.md]
evidence_ref: docs/initiatives/I-74-L04-vinculos-por-elemento.md §8
automation_state_path:
requires_ci: true
requires_plugin_build: true
requires_autocad: true
requires_owner_decision: true
requires_owner_validation: true
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-74-L04 — Vínculos por elemento (ID22) — Lote 04

Proceso corto (CD-L03-05, confirmado por el Owner: «Hay que terminar el lote 03, luego usamos el proceso corto»): **este es el único documento
del lote**, con pruebas automáticas, una sola revisión al final y la validación del Owner. Riesgo declarado al Owner: un error puede aparecer
más tarde que con rondas intermedias. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L04.md). Decisión de
arquitectura: [ADR-0056](../adr/0056-vinculos-por-elemento-del-selectivo.md), **aceptado** por el Owner el 2026-12-12.

## 1. Objetivo

Hasta el Lote 03 solo se vinculan medidas de todo el rack o de una familia de seguridad (6). Este lote permite que **cada fondo, separación,
frente, celda y poste guarde su propio vínculo**, y activa de una vez las medidas numéricas que viven ahí (10) y el ancho de parrilla (1).

| # | Medida | Dónde vive | Números válidos | Vacío |
|---|---|---|---|---|
| 1 | Ancho de parrilla | familia parrilla | mayor que cero | ancho de la tarima |
| 2 | Profundidad de tarima | fondo | mayor que cero | — |
| 3 | Profundidad de cabecera | fondo | mayor que cero | tarima − 6 in |
| 4 | Separación entre fondos | separación | mayor que cero | — |
| 5 | Elevación del larguero a piso | frente de un fondo | cero o más | — |
| 6 | Altura manual de cabecera | frente de un fondo | mayor que cero | calculada |
| 7 | Ancho de tarima | celda | mayor que cero | — |
| 8 | Alto de tarima | celda | mayor que cero | — |
| 9 | Largo de larguero | celda | mayor que cero | calculado |
| 10 | Claro debajo | celda | mayor que cero | automático |
| 11 | Peralte propio de un poste | poste | mayor que cero | el del rack |

## 2. Fuera

Longitud de los tramos de «Medio frente» (se escriben juntas con «Aplicar tramos» y deben sumar el ancho del frente: piden su propia regla);
medidas de las cabeceras personalizadas; defensas por poste; peralte del larguero (es una elección del catálogo); elecciones, sí/no y conteos
(CD-L03-02); escala de texto (no es una longitud); plantillas de biblioteca con vínculos (U3, con su ADR); otros sistemas; el editor clásico.

## 3. Cómo funciona

1. **Una fila, muchos lugares.** Cada medida sigue siendo una fila del catálogo (ADR-0055). Si vive en un elemento, su vínculo se guarda con el
   lugar: `selective.cell.palletFront@1.3.2` es el ancho de tarima de N2 del frente 3 del fondo 1. Solo se admite la forma canónica; cualquier
   otra es una propiedad desconocida y el rack no se abre, como hoy.
2. **La posición identifica al elemento** porque el Selectivo solo crece y mengua por el final.
3. **El formato guardado no cambia**: mismo mapa de vínculos y misma línea de esquema «2.0». Una versión anterior rechaza el rack con vínculos que
   no conoce, sin dañarlo.
4. **Quitar el elemento quita su vínculo; uno nuevo nace con número** (CD-L03-04), aunque copie las medidas del vecino.
5. **Un campo de la ventana escribe en varios lugares a la vez** (la selección × los fondos de la vista, o todo el rack). Si coinciden, muestra el
   vínculo; si difieren, «Varía». Vincular con varias celdas elegidas da a cada una su propio vínculo. Desvincular deja a cada una con el valor
   que tenía.
6. **Una medida vinculada no cambia por otro camino sin decirlo**: los cambios que la pisarían se rechazan con el motivo. Los dos que quitan la
   medida propia a propósito («Aplicar a todos» del peralte y «Restaurar layout…») quitan también su vínculo, y los dos lo dicen
   antes de hacerlo («con vínculo»).
7. **Las reglas son las mismas que a mano** (CD-L03 «Misma regla que a mano»): la guarda de medio frente se dispara también con las medidas por
   elemento que entran en ella, y el ancho de parrilla lleva su regla de «cuántas caben» al validador común.

## 4. Puntos que toca

`ProjectVariables/` (catálogo, lugares, valores, conciliación, etiquetas), `Systems/Selective/` (resolver, apertura, observación),
`Persistence/SelectivePalletDesignDocument`, `VentanaRackCad/` (borrador, puerta, guarda, inserción) y la ventana en `RackCad.UI`. El editor
clásico solo conserva los vínculos y rechaza el guardado que los pisaría, como en ADR-0055 §7.

## 5. Coordinación

`feature/selectivo-mezzanine` (I-75) y `feature/plantillas-cabecera` (I-76) tocan el documento, el borrador y la ventana: la unidad que integre
después resuelve los cruces. Se integra después de los Lotes 02 y 03, que esperan la validación del Owner.

## 6. Pruebas

Las de contrato del catálogo recorren cada fila nueva en cada lugar: ida y vuelta, resolución, conciliación, borrador, puerta, duplicado y
ventana. Además: forma canónica del lugar, altas y bajas de elementos, campos de varias celdas, vacío = automático, y medio frente. Suites
completas Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: [I-74-L04-ov-guide](../automation/evidence/I-74-L04-ov-guide.md) (se escribe con el candidato). No la ejecuta ni la aprueba la sesión.

## 8. Resultado

**READY FOR OWNER VALIDATION** (2026-12-12). `FINAL_CANDIDATE_SHA` = `922308c35fcac10575f971b19f24e5ac4b73b776`. ADR-0056 **aceptado**
por el Owner el 2026-12-12 ([decisiones §5](../automation/decisions/I-74-L04.md)).

- **Entregado:** las 11 medidas del §1, en la ventana RackCad, desde el borrador y desde un rack ya dibujado. El formato guardado no cambia.
- **Comprobado sobre ese SHA, en una copia limpia:** Core Full 21.685 superadas, 0 fallos, 403 omitidas; UI Full 3.880 superadas, 0 fallos, 48
  omitidas; solución en Release y Plugin en Debug sin advertencias CS, MSB, NU ni NETSDK; CI 49023837937 correcto.
- **Sensibilidad:** nueve sabotajes sobre `1f3fa275`, todos detectados; y las pruebas de las correcciones del Coordinator fallan sin ellas.
- **Tamaño** (medido en `1f3fa275`): en un rack de 480 celdas con 1.923 vínculos, cada gesto tarda como mucho 0,11 s y confirmar, 0,2 s.
- **Revisión única:** Architect APPROVE WITH COMMENTS y Coordinator CHANGES REQUIRED sobre `1f3fa275`; corregido, y el Coordinator da APPROVE
  sobre `92940662`. Después solo cambiaron dos cosas, sin revisión aparte: su comentario menor (`3dd180cd`) y una prueba antigua que suponía que
  la profundidad de tarima no se vincula (`922308c3`). Detalle en [decisiones §4](../automation/decisions/I-74-L04.md).
- **Cambio de uso:** los once campos, cuando se pueden vincular, piden punto decimal, como los demás vinculables; antes admitían también la coma.
- **Sin hacer:** nadie ha recorrido el lote en AutoCAD. La guía sale del código y del catálogo reales, no de una sesión en pantalla.
- **Fuera de este lote:** la Owner Validation de los Lotes 02, 03 y 04, y la integración, que va en ese orden.

### 8.1 Recorrido de la sesión en AutoCAD (2026-12-12)

Smoke técnico de los diez casos de la [guía](../automation/evidence/I-74-L04-ov-guide.md), pedido por el Owner en el chat («Sí, recórrelos»). **No es la Owner
Validation**, que sigue pendiente. El «Sin hacer» del §8 era cierto al escribirlo; esta sección lo añade después. No cambia el producto ni `FINAL_CANDIDATE_SHA`.

```text
Fecha y zona:       2026-12-12, 16:00-18:10 -06:00
Validador:          sesion Claude (smoke tecnico)
Commit y worktree:  922308c35fcac10575f971b19f24e5ac4b73b776 en D:\i74-l04-ov, limpio al terminar
SHA-256 del DLL:    C60C15EFB96D7167A377C874B179A695093F8FB2E4AA6EB91A23A04C87CB8C2D
AutoCAD:            2025, R25.0.171.0.0, proceso propio de la sesion; dibujo nuevo en pulgadas, cerrado sin guardar
settings.json:      SHA-256 9E04B9647F4D33E19EF5661B04DC598AA5421AF9B691504DC3064CABDC28AA4A antes y despues (identico)
Metodo:             la ventana, por automatizacion de Windows (UI Automation) y teclas enviadas a ella, sin raton; las ordenes y los puntos, por la
                    linea de ordenes; las medidas, por COM (parametros y posicion de los bloques de cada vista). No hubo revision visual
```

| OV | Resultado | Lo medido, en breve |
|---|---|---|
| OV-01 | PASS | `TAR` 42 → 44: los 12 largueros pasan de 96 a 100 en las dos vistas y en el BOM. «A · Ancho de tarima (8 celdas)» |
| OV-02 | PASS | `CLA` 80 y 90: N3 y N4 de F1 suben 10 in cada vez; F2 no se mueve |
| OV-03 | PASS, con otro gesto | «Varía…», caja vacía y «Desvincular» con la columna F2 elegida (44, 50, 44 y 44). `TAR` 42: 6 largueros de 96 y 6 de 112. **Ctrl+clic, sin probar** |
| OV-04 | PASS | `FON` 44: cabecera del fondo 2 de 42 a 38; el fondo 1, igual. `SEP` 14: separadores de 10 a 14 y el fondo 2 se aleja 4 in |
| OV-05 | PASS | El fondo vuelve con 48 y 12, sin variable. `FON` y `SEP`: «Ningún rack la usa todavía.» |
| OV-06 | PASS | 315 en P1 y P2, 240 en P3; peralte 4 en P2. «Aplicar a todos» lo quita, «Descartar» lo recupera. `CLA` 80: 280 |
| OV-07 | PASS | Los dos motivos nombran F1, y el segundo, el rack `C`; las seis vistas no cambian |
| OV-08 | PASS | 12 parrillas de 40 a 36. Con 60: «No caben 2 por nivel en F1 · larguero 1 (caben 1), …», y siguen en 36 |
| OV-09 | PASS | Sin tocar nada, el clásico reescribe un dibujo idéntico y los cuatro vínculos siguen. Con 60 no escribe: nombra «F1 · N2 del fondo 1» |
| OV-10 | La guía estaba mal; corregida, PASS | `CLA` entra también por una fórmula (`=CLA * 3.5`), y entonces no se puede eliminar de una vez. Al desvincular antes la altura en los dos racks, se elimina: quedan 80 y 280, y el dibujo es idéntico |

**Observaciones.** Las tres primeras son anteriores a este lote; la cuarta, en parte, es suya. No se ha tocado el producto.

1. **Eliminar una variable usada en una fórmula.** La regla es de I-64 (`ProjectVariablesBatch`, y la misma en el editor clásico). Pero la pregunta ofrece «conservan 80 in»,
   después «Actualizar» se apaga con «Hay 2 valores no válidos.» y el motivo solo sale con «Más…» › «Comprobar».
2. **«Racks que la usan» calla las fórmulas.** `CLA` dice el claro de F1 · N3, no la altura de F1; `TAR` no dice el peralte de P2. Es la observación 1 del
   [smoke del Lote 03](../automation/evidence/I-74-L03-evidence.md). Con vínculos por elemento se nota más.
3. **Motivos con el identificador interno del rack** delante de su nombre, y «No se escribió nada» dos veces (OV-07 y OV-08).
4. **Lectores de pantalla.** Los campos que este lote hizo vinculables tenían nombre accesible y lo han perdido: `SelectiveLinkedFieldControl` lo pone en el
   control y no llega a su caja. A los campos vinculables de los Lotes 01 a 03 ya les pasaba. Aparte, la lista de variantes de seguridad da el nombre interno de cada opción.

### 8.2 Avisos del recorrido corregidos; nuevo Candidato (2026-12-13)

Orden del Owner en el chat, a la pregunta «¿Corrijo estos cuatro avisos antes de que valides el lote 4?»: «Sí, corrígelos». Cambia el producto, así que
hay **nuevo `FINAL_CANDIDATE_SHA` = `958ca0105f33c1b8348027e3adf58c349876b57f`**, que sustituye a `922308c3`. El lote sigue en **READY FOR OWNER VALIDATION**.

| Observación del §8.1 | Qué hace ahora el programa |
|---|---|
| 1. Eliminar una variable usada en una fórmula | La regla de I-64 se **conserva**. Si algún rack usa la variable dentro de una fórmula, «Desvincular todos y eliminar…» no se ofrece, y el texto bajo los botones nombra cada rack y cada campo que hay que desvincular antes, y pide volver a leer la página |
| 2. «Racks que la usan» calla las fórmulas | Nombra también los campos que leen la variable dentro de una fórmula, con «(en una fórmula)» |
| 3. Identificador interno y «No se escribió nada» dos veces | Los motivos de un cambio de variables nombran el rack por su nombre («El rack «C» no admite…»); el identificador, solo si el rack no tiene nombre. «No se escribió nada» sale una vez en «Variables» y en «Actualizar todo» |
| 4. Lectores de pantalla | La caja de cada campo vinculable lleva el nombre de su campo; las opciones de una lista (variantes de seguridad) dicen su etiqueta |

- **Commits:** `d61fbc01` (los cuatro avisos) y `958ca010` (lo que pidió la revisión: el identificador en los motivos anidados, «Actualizar todo» y volver a leer).
- **Pruebas nuevas:** 11 del núcleo (`VariableUseAndReasonTextTests`) y 3 de la ventana (lista de usos y eliminación con una fórmula, nombre accesible de la caja, etiqueta de una opción); además, las pruebas que fijaban el texto antiguo de los motivos ahora fijan el nuevo. Las tres de la ventana fallan sin la corrección y pasan con ella.
- **Comprobado sobre `958ca010`:** Core Full en la copia limpia `D:\i74-l04-ov`, 21.696 superadas, 0 fallos, 403 omitidas; solución en Release y
  Plugin en Debug sin advertencias CS, MSB, NU ni NETSDK; CI 49154741471 correcto en sus cuatro trabajos. La UI Full es el trabajo de ventanas de ese CI:
  3.883 superadas, 0 fallos, 48 omitidas. No se repitió en este equipo porque la otra sesión usaba su AutoCAD y esas pruebas le quitarían el foco.
- **Revisión:** un revisor independiente sobre `d61fbc01`, con el código y no con mis conclusiones: sin hallazgos importantes. Corregidos en `958ca010` sus
  tres huecos de texto; quedan los de abajo.
- **DLL para la Owner Validation:** el mismo camino, `D:\i74-l04-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, ahora en `958ca010`.
  SHA-256 `27DA4F4EBE1BE7E2BF64410447FB48913495E686F3103711942DE1E8A755BC1B`. La [guía](../automation/evidence/I-74-L04-ov-guide.md) cambia OV-07 y OV-10.
- **Sin corregir, declarado:** el editor clásico (LEGACY, ADR-0052) sigue listando solo los vínculos directos; dos avisos de error muy raros (una vista
  que esta versión no sabe leer) aún dan el identificador del rack; Ctrl+clic sigue sin probar en AutoCAD. Estos avisos no se han vuelto a recorrer en AutoCAD:
  la otra sesión de este equipo usaba su AutoCAD, y las pruebas de ventana corren en el CI.

### 8.3 Los avisos, comprobados en AutoCAD (2026-12-13)

El Owner aún no puede validar y pidió seguir («Aún no puedo validar, continuémos»). La sesión comprobó los cuatro avisos en un AutoCAD propio, con el DLL del
Candidato `958ca010`. **No es la Owner Validation.** No cambia el producto ni el Candidato.

```text
Fecha y zona:       2026-12-13, 14:30-14:45 -06:00
Validador:          sesion Claude (smoke tecnico)
Commit y worktree:  958ca0105f33c1b8348027e3adf58c349876b57f en D:\i74-l04-ov, limpio
SHA-256 del DLL:    27DA4F4EBE1BE7E2BF64410447FB48913495E686F3103711942DE1E8A755BC1B (NETLOAD, «Load Once»)
AutoCAD:            2025, proceso propio de la sesion, abierto despues de comprobar que no habia otro; dibujo nuevo en pulgadas, cerrado sin guardar
settings.json:      SHA-256 9E04B9647F4D33E19EF5661B04DC598AA5421AF9B691504DC3064CABDC28AA4A antes y despues (identico); FILEDIA vuelve a 1
Metodo:             el del §8.1 (UI Automation y teclas enviadas a la ventana, sin raton); medidas por COM
```

| Aviso | Resultado | Lo visto |
|---|---|---|
| 1 | PASS | `CLA` en el claro de F1 · N3 y en `=CLA * 3.5`: «Desvincular todos y eliminar…» inactivo, y debajo «… A (altura manual de cabecera de F1 del fondo 1) la usa dentro de una fórmula. Desvincula antes ese campo en su rack y vuelve a leer esta página …». Tras desvincular la altura (queda 280) y volver a leer, el botón se ofrece y dice que conserva su valor |
| 2 | PASS | «A · Claro debajo de F1 · N3 del fondo 1, Altura manual de cabecera de F1 del fondo 1 (en una fórmula)» |
| 3 | PASS | `TAR` 40 con el medio frente de C: «El rack «C» no admite el cambio de variables: … No se escribió nada: ajusta antes sus tramos.», sin identificador y una sola vez; las dos vistas de C, idénticas. «Actualizar todo» con el mismo borrador: «Falló «Variables». El rack «C» …», una sola vez |
| 4 | PASS | Las cajas vinculables se leen por su campo: «Ancho», «Holgura vertical», «Peralte del poste», «Ancho de tarima», «Claro debajo», «Altura manual de cabecera», «P2: peralte propio». La lista de variantes: «Sin variante (no se dibuja)» y «Parrilla» |

**Observación, sin corregir:** después de «Actualizar todo», la nota de la página «Variables» empieza por ««Actualizar todo» no escribió nada…» y el motivo
vuelve a decir «No se escribió nada». Es una repetición de texto que no cambia lo que pasa; no justifica otro Candidato.

