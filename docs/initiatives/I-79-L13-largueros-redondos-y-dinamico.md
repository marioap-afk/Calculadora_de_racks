---
schema: rackcad-initiative/v2
id: I-79-L13
title: Torres de picking — Lote 13, los largueros de troquel redondo del Owner y el dinámico de lado a lado
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L13 (Lote 13; las filas de los tres largueros de troquel redondo del Owner en el catálogo y «Cama corrida» como «Dinámico de lado a lado»)
archetype: EXTENSION
materiality: [ui]
branch: feature/i79-l13-largueros-redondos-y-dinamico
base_branch: feature/i79-l12-entrepanos-del-piso
priority:
size:
depends_on: [I-79, I-79-L12]
conflicts_with: []
hot_files: [assets/catalogs/secciones.csv, assets/catalogs/blocks.csv, assets/catalogs/connection-layout.csv]
coordination_strategy: rama propia sobre la punta del Lote 12; las filas del catálogo se agregan al final, sin cambiar las que ya estaban
context_packs: [autocad-plugin]
consumes: [I-79-L12 (los entrepaños del piso de los pasillos), las tablas que llenó el Owner en D:\Bloques RackCad\Largueros de troquel redondo]
extends: [I-79 Lote 12 — los entrepaños del piso de los pasillos]
introduces: ["los largueros escalón con ángulo, escalón invertido calibre 14 y escalón invertido con ángulo de troquel redondo en el catálogo"]
discovery_ref: docs/automation/decisions/I-79.md §17
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-L13-largueros-redondos-y-dinamico.md §4
decision_refs: [docs/automation/decisions/I-79.md]
evidence_ref: docs/initiatives/I-79-L13-largueros-redondos-y-dinamico.md §5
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

# I-79 Lote 13 — Los largueros de troquel redondo del Owner y el dinámico de lado a lado

Proceso corto (CD-L03-05). El Owner subió sus piezas y pidió dos cosas más ([decisiones](../automation/decisions/I-79.md) §17, con sus palabras). No hay cambio
de arquitectura: el programa ya elegía el larguero con ángulo por el troquel del poste ([ADR-0082](../adr/0082-el-troquel-del-poste-elige-el-larguero-de-los-pisos-de-pasillo.md)).

## 1. Qué hace

| Qué pidió el Owner | Cómo queda |
|---|---|
| «En esas partes también van entrepaños, ahí es donde va el larguero con ángulo, ya subí las piezas» | Las filas de sus tres largueros de troquel redondo entran al catálogo del programa tal como las llenó (D-142). En una torre de troquel redondo, «Automático» pone el escalón con ángulo en los postes de en medio, los entrepaños van en todos los claros y el aviso de los claros sin entrepaños ya no sale |
| «La cama corrida no es una cama corrida, es un dinámico» | Se llama «Dinámico de lado a lado» en todo lo que se lee de la torre (D-143). Lo guardado no cambia |
| Dividir el BOM en Estructura, Push Back de N de fondo, Dinámico de N de fondo… | **No se hizo**: se le pregunta al Owner cómo verlo (D-144) |

## 2. Fuera

- **El BOM dividido en partes**, hasta que el Owner diga cómo lo quiere ver.
- **El poste omega y el tubo de troquel redondo**: todavía no tienen bloque.
- Lo que el Lote 12 dejó fuera sigue fuera: las camas con el troquel del poste, la regla del troquel en los demás racks, las vigas de los túneles y RACKRENOMBRAR
  para la torre.

## 3. Puntos que toca

| Proyecto | Archivos |
|---|---|
| Catálogo | `assets/catalogs/secciones.csv` (3 filas), `blocks.csv` (9) y `connection-layout.csv` (25), al final |
| Application | `Systems/PickTower/PickTowerViews.cs` y `PickTowerRules.cs` (textos); `ProjectVariables/PickTowerLinkedProperties.cs` (el nombre de una variable); `BomItems/RackItemMetrics.cs` (la ayuda de «Camas») |
| UI | `VentanaRackCad/`: la opción, la leyenda, el texto de la celda, «Sentido de lado a lado» y los textos de la guía de entrada, también la nota de la torre en el panel de seguridad |
| Pruebas | Core: la torre con los largueros del Owner, la torre sin el de ángulo en una copia del catálogo, los censos del catálogo y los textos; UI: la página de la torre y la de los largueros |
| Documentación | [decisiones](../automation/decisions/I-79.md) §17, la [guía de las piezas de troquel redondo](../guias/piezas-troquel-redondo.md) |

El esquema guardado sigue en 2.0, sin datos nuevos.

## 4. Pruebas y validación

- **Core y UI**: las de la torre, en local; las dos suites completas en la CI.
- **Dibujo real**: AutoCAD en modo consola, con una copia de la biblioteca de bloques del Owner, que ya tiene sus nueve bloques.
- **Owner Validation**: con el DLL Debug del Candidato y una guía que reemplaza la del Lote 12.

## 5. Resultado

**READY FOR OWNER VALIDATION.** La Owner Validation y la integración en main son del Owner y siguen pendientes. Reemplaza al Lote 12 para esa validación: el
Lote 12 no cambia y su DLL sigue en `D:\i79-l12-ov`.

- **Candidato:** `088536005382a856ffe46f7b5ad04bbe41511a51`, el código tras la revisión independiente, la sensibilidad y la CI.
- **DLL Debug:** `D:\i79-l13-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, con SHA-256
  `120177B6A6888ABBD835A5C16BBF237BA1FD5FC7AEA149B047F536746648F807`. Está en un worktree separado, detached en el Candidato. Los DLL de los Lotes 7 a 12 y
  los del mezzanine no se tocaron.
- **Guía:** [I-79-L13-ov-guide.md](../automation/evidence/I-79-L13-ov-guide.md), veinticinco casos: los veinticuatro del Lote 12, con los números nuevos de
  los pisos, y uno nuevo, el 8, del dinámico de lado a lado. Reemplaza a la del Lote 12.
- **La carpeta del Owner:** `D:\Bloques RackCad\Largueros de troquel redondo`, fuera del repositorio. Su LEEME dice ahora que sus filas ya están en el programa.
- **Decisiones:** D-142 a D-146 ([decisiones](../automation/decisions/I-79.md) §17), aceptadas por delegación. El BOM dividido en partes se le pregunta (D-144).

| Prueba | Resultado |
|---|---|
| Core de la torre, el troquel y el catálogo, en local | Correctas: 256 de 256 |
| Páginas de la torre y paneles de seguridad, en local | Correctas: 293 de 293; con los últimos cambios a la prueba de la vista, 116 de 116 de la página de la torre |
| CI del Candidato (ejecución 50754449757) | Correcta: Core completa, 23,849 correctas, 0 fallos y 403 omitidas; ventanas, en dos partes, 4,263 correctas, 0 fallos y 34 omitidas |
| CI anterior (ejecución 50752069353, sobre `8838cb02a`) | Un fallo: la búsqueda «ESCALON INVERTIDO» de la página de largueros encontraba también los dos invertidos de troquel redondo. El Candidato corrige lo que espera la prueba |
| Core completa en local, sin las Legacy | Correcta sobre `f5c93d8f7`: 23,849 correctas, 0 fallos y 403 omitidas. Después solo cambiaron la interfaz y pruebas; la CI del Candidato corrió la Core completa otra vez |
| Compilación Debug del DLL que se entrega | 0 errores y 0 advertencias |
| Dibujo real: AutoCAD en modo consola, con una copia de la biblioteca de bloques del Owner y el DLL que se entrega | Correcto. La copia ya tiene sus nueve bloques. Dos torres con pisos, una estructural y una formada, insertan sus 15 vistas sin que falte ningún bloque y sin leer la biblioteca original. En el corte del frente 7, las dos llevan 45 escalones con ángulo y 48 entrepaños, uno en cada claro; en la estructural son los de troquel redondo del Owner (en el Lote 12 eran 24 entrepaños). En la planta del nivel 1, 96 entrepaños en las dos; en cada frontal, 18 en la formada y 15 en la estructural, a la que la prueba le quita un piso. «Actualizar» redibuja las 15 vistas en su lugar, sin aviso, y la torre abre igual a como se guardó. Insertar tardó 14.0 y 18.9 segundos, y actualizar, 13.8, con la computadora compartida por otras pruebas |
| Sensibilidad | En un worktree aparte, uno a la vez. Primera pasada, 24 errores: se detectan 18. De los seis que no, uno es equivalente: el apoyo del larguero con ángulo a otra altura, porque el tope del entrepaño sale del inicio del perfil, no del apoyo. Los otros cinco eran textos sin prueba (la ayuda de «Camas», la nota y el resumen de la guía de entrada, el sentido y la leyenda). Segunda pasada, sobre el Candidato con sus pruebas nuevas, 7 errores: esos cinco, el inicio del perfil del larguero con ángulo a otra altura y la nota de la torre en el panel de seguridad. Se detectan los 7. Con el código restaurado y compilado otra vez, las pruebas pasan |
| Revisión independiente | Una lectura de un revisor que no escribió el código, sobre `1e073dd8f..f5c93d8f7`: un bloqueante (los conteos de la página de largueros), un mayor (la nota de la guía en el panel de seguridad) y un menor, resueltos o explicados en D-146 |

**Lo que el proceso corto omite:** las pruebas que abren ventanas corrieron completas solo en la CI, porque varias sesiones comparten esta computadora; aquí
corrieron solo las de la página de la torre y los paneles de seguridad. La revisión fue una sola lectura.

**Sin prueba de humo en la pantalla.** El dibujo se comprobó en AutoCAD sin ventana, y la página, con sus pruebas. La Owner Validation es la primera vez que
alguien usa estos controles dentro de AutoCAD.
