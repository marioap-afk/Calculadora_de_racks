---
schema: rackcad-initiative/v2
id: I-79-L11
title: Torres de picking — Lote 11, la altura de cada cabecera y los pisos de los pasillos
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L11 (Lote 11; altura por cabecera y línea, pisos en los pasillos y el larguero según el troquel del poste)
archetype: EXTENSION
materiality: [persistence, ui]
branch: feature/i79-l11-alturas-y-pisos-de-pasillo
base_branch: feature/i79-l10-variables-de-la-torre
priority:
size:
depends_on: [I-79, I-79-L10]
conflicts_with: []
hot_files: [src/RackCad.Application/ProjectVariables/SelectivePlace.cs, src/RackCad.Application/ProjectVariables/PickTowerLinkedProperties.cs, src/RackCad.Application/BomItems/RackItemMetrics.cs]
coordination_strategy: rama propia apilada sobre la del Lote 10; del mezzanine solo se toman los nombres y las medidas, sin unir su rama
context_packs: [autocad-plugin]
consumes: [I-79-L10 (las variables de la torre), I-78-L05 (los nombres y las reglas de su piso y su barandal)]
extends: [I-79 Lote 7 — la torre por frente]
introduces: ["RackTroqueles: el troquel de un poste y los largueros que van en él, leídos del catálogo", "pisos en los pasillos de una torre", "altura propia de una cabecera"]
discovery_ref: docs/automation/decisions/I-79.md §15
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L11-alturas-y-pisos-de-pasillo.md §4
decision_refs: [docs/automation/decisions/I-79.md, docs/adr/0082-el-troquel-del-poste-elige-el-larguero-de-los-pisos-de-pasillo.md]
evidence_ref: docs/initiatives/I-79-L11-alturas-y-pisos-de-pasillo.md §5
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

# I-79 Lote 11 — La altura de cada cabecera y los pisos de los pasillos

Proceso corto (CD-L03-05). El Owner preguntó si se puede cambiar la altura de cada cabecera en cada línea, pidió largueros para piso en los frentes de pasillo y
explicó los dos troqueles que existen ([decisiones](../automation/decisions/I-79.md) §15, con sus palabras). La decisión de arquitectura está en
[ADR-0082](../adr/0082-el-troquel-del-poste-elige-el-larguero-de-los-pisos-de-pasillo.md).

## 1. Qué hace

| Qué pidió el Owner | Cómo queda |
|---|---|
| Altura de cada cabecera en cada línea | «Avanzado», «Altura por cabecera y línea»: una tabla con una columna por línea de postes y un renglón por cabecera. Se elige una, un rango, una línea o todas las de los pasillos, y se escribe su altura desde el piso |
| Largueros para piso en los frentes de pasillo | «Rack», «Pisos en los pasillos»: un piso por nivel, con largueros en cada poste, cargadores, cubierta y barandal en las dos orillas, y los m² en «Calculado». Se quita de un pasillo o de un nivel en «Matriz» |
| Poste y largueros de troquel redondo, que él va a anexar | El programa lee del catálogo el troquel del poste y la ménsula del larguero, y pone los que van juntos. La [guía](../guias/piezas-troquel-redondo.md) dice qué bloques, filas y medidas agregar; no hay que cambiar el programa |

Las vistas, el BOM, la tabla de estructura, las variables y «Actualizar» ya conocen las dos cosas. Una torre guardada antes abre y se dibuja igual: sin pisos y con
todas sus cabeceras a la misma altura.

## 2. Fuera

- **Los bloques y las filas del poste omega y de los largueros de troquel redondo**: los anexa el Owner.
- **El polín del piso**: lo anexa el Owner. Va encima del larguero y reemplaza a los cargadores, a la vez que en el mezzanine (D-122).
- **La regla del troquel en los demás racks, y en las camas de la torre.** El Selectivo, el Dinámico, el Push Back y la cabecera siguen tratando a todo poste formado como
  de gota de agua, y las camas de la torre son las de esos motores. Hace falta cuando exista el otro, y es de cada iniciativa. Mientras tanto, la torre lo avisa (D-126).
- **Dibujar las vigas de los túneles**: siguen para después, como pidió el Owner.
- El corte de las hojas de la cubierta, los accesos al piso, la cotización y la biblioteca de diseños de la torre.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Domain | `Systems/PickTower/PickTowerRack.cs`: el poste, las alturas propias y los pisos |
| Application | `Catalogs/RackTroqueles.cs` (nuevo, para cualquier rack); `Systems/PickTower/`: `PickTowerFloorPlan` y `PickTowerPosts` (nuevos), la línea de postes con la altura de cada módulo, las vistas, el BOM, las reglas; `Persistence/PickTowerDocument.cs`; las propiedades con variable de la torre |
| UI | `VentanaRackCad/`: la página de la torre en «Rack», «Matriz» y «Avanzado» |
| Plugin | `PickTowerMaterializer`: las dos capas nuevas |
| Pruebas | Core: pisos, alturas, troqueles, catálogo con las piezas que faltan, dato guardado; UI: la página, las variables y los avisos |

El esquema guardado sigue en 2.0, con tres datos opcionales: `PostId`, `HeaderHeights` y `Floors`.

## 4. Pruebas y validación

- **Core y UI**: las de la torre, en local; las dos suites completas en la CI.
- **Dibujo real**: AutoCAD en modo consola, con la biblioteca de bloques de verdad.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta.

## 5. Resultado

**READY FOR OWNER VALIDATION.** La Owner Validation y la integración en main son del Owner y siguen pendientes. Reemplaza al Lote 10 para esa validación.

- **Candidato:** `f50db949243907ec0f335783c34918b1ff183cd3`, el código tras la revisión independiente.
- **DLL Debug:** `D:\i79-l11-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256
  `567A77400D18FA378A55B4FD10A400BBA69590EDF6652F93C9DE6BD23710F37B`. Está en un worktree separado, detached en el Candidato. Los DLL de los Lotes 7 a 10 no se tocaron.
- **Guía:** [I-79-L11-ov-guide.md](../automation/evidence/I-79-L11-ov-guide.md), veintidós casos: cinco de este lote y diecisiete de los anteriores.
- **Para anexar las piezas de troquel redondo:** [piezas-troquel-redondo.md](../guias/piezas-troquel-redondo.md).
- **Decisiones:** D-108 a D-129 ([decisiones](../automation/decisions/I-79.md) §15), aceptadas por delegación.

| Prueba | Resultado |
|---|---|
| Core de la torre, del troquel y de las tablas de variables, en local | Correctas |
| Página de la torre, en local | Correctas |
| CI del Candidato (ejecución 50599919695) | Correcta: Core completa, 23,151 correctas, 0 fallos y 403 omitidas; UI completa, 4,591 correctas, 0 fallos y 48 omitidas |
| Compilación Debug del DLL que se entrega | 0 advertencias y 0 errores |
| Dibujo real: AutoCAD en modo consola, con la biblioteca de bloques de verdad y el DLL que se entrega | Correcto. Dos torres con pisos, una estructural y una formada, insertan sus 15 vistas sin que falte ningún bloque y se abren iguales a como se guardaron. Con las 32 cabeceras de los pasillos a 372, «Actualizar» redibuja las 15 vistas en su lugar. Los largueros quedan en sus postes, y la cubierta y los cargadores, en sus dos capas. Insertar tardó 5 y 7.3 segundos, y actualizar, 10.8, con la computadora compartida |
| Sensibilidad | 72 errores puestos a propósito, uno a la vez: los 72 se detectan. Nueve se escaparon al principio (un larguero colgado de un poste que no baja, caminar sobre los largueros sin cubierta, el corte y el nombre del bloque de otra altura, la planta de un nivel alto, la plantilla con alturas propias, una zona que no existe, los 0 cargadores cuando no se leen las variables y el alto libre medido con el larguero); sus pruebas se agregaron y ya los detectan. La última de ellas solo cambia una prueba, después del Candidato. La primera ronda corrió sobre `5c21e3e8b`; lo que la revisión hizo cambiar se volvió a probar sobre `451af2c31` y `38410dd4b` |
| Revisión independiente | Tres lecturas de una misma persona revisora, que no escribió el código. La primera (`5c21e3e8b`): sin bloqueantes, tres mayores, siete menores y cinco detalles. La segunda (`a5df409ea`): los diez arreglos, bien; dos menores y cuatro detalles nuevos. La tercera (`38410dd4b`): los cuatro puntos, bien, con 3,000 torres al azar y sin excepciones; un menor y dos detalles. Todo está resuelto o explicado en D-124 a D-129. Una torre sin alturas propias tiene los mismos cortes que antes, y las guardadas con el código anterior dan el mismo dato, las mismas vistas y el mismo BOM |

**Lo que el proceso corto omite:** las pruebas que abren ventanas corrieron solo en la CI, porque varias sesiones comparten esta computadora. La suite Core de uso diario (sin las de la pantalla anterior, «Legacy») corrió también aquí, sobre `38410dd4b`: 23,116 correctas, 0 fallos y 403 omitidas. El Candidato solo le agrega cuatro líneas de la página y su prueba, que no se volvieron a leer aparte: las cubren esa prueba, la CI y el dibujo real

**Sin prueba de humo en la pantalla.** El dibujo se comprobó en AutoCAD sin ventana, y la página, con sus pruebas y con imágenes de sus tres pestañas. La
Owner Validation es la primera vez que alguien usa estos controles dentro de AutoCAD.
