---
schema: rackcad-initiative/v2
id: I-82
title: Rendimiento del dibujo, analizar y aligerar
type: feature
status: integrated
workflow: V2
conceptual_initiative: I-82
delivery_unit: I-82 (una sola unidad funcional; ID85 y primera entrega de ID82 del Excel del Owner)
archetype: EXTENSION
materiality: []
branch: codex/i82-rendimiento-dwg
base_branch: main
priority:
size:
depends_on: [I-64]
conflicts_with: []
hot_files: [docs/ROADMAP.md, src/RackCad.UI/VentanaRackCad/RackCadWindowView.xaml, src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.cs]
coordination_strategy: rama propia desde main 659ca8e61 en el worktree precreado; código nuevo en archivos nuevos; en los archivos compartidos con I-79 solo líneas añadidas, lejos de las suyas
context_packs: [autocad-plugin, ui-editors, delivery-validation]
consumes: []
extends: []
introduces: []
discovery_ref:
freeze_ref: docs/initiatives/I-82-rendimiento-del-dibujo.md §7
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-82-rendimiento-del-dibujo.md §9
decision_refs: []
evidence_ref: docs/automation/evidence/I-82-evidence.md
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

# I-82 — Rendimiento del dibujo, analizar y aligerar

## 1. Identidad y agrupación

Una iniciativa y una sola unidad de entrega. Es el ID85 del Excel del Owner y la primera entrega de su ID82. Abierta por orden del Owner (caso (d) de
[WORKFLOW](../WORKFLOW.md) §2), en el encargo nocturno del 2026-12-20 al 21: candidato listo para validar, **sin integrar**.

## 2. Objetivo

Que el usuario vea, sin conocer órdenes, qué tiene un dibujo y qué lo hace pesado, y que pueda borrar lo que sin duda sobra, con un solo Deshacer.

## 3. Alcance

- Botón «Rendimiento» en la cabecera de la ventana RackCad, que abre su página: se alcanza con la lista oculta y en la ventana más estrecha (300).
  Los botones de la cabecera pasan a otra fila en vez de recortarse, así que «Mostrar la lista» tampoco se pierde (H189).
- «Analizar» (`RACKRENDIMIENTO`): solo lee. Tamaño del archivo guardado (si lo hay) y si hay cambios sin guardar; entidades por espacio; referencias
  colocadas y anidadas; inventario de definiciones de bloque, con su contenido contado una vez, aparte de las referencias; cuáles no usa nada y, de
  ellas, cuáles se borrarían sin duda y cuáles se protegen, con su motivo; capas, tipos de línea, estilos y RegApps sin uso, solo contados; los límites.
- «Aligerar…»: analiza otra vez y deja elegir, sin nada elegido de inicio, con una confirmación expresa que se borra al cambiar la elección.
  `RACKALIGERAR` comprueba la elección otra vez, dentro de la misma transacción, contra el dibujo como está: todas o ninguna. Borra solo esas
  definiciones de bloque. Un solo `U`. La página enseña antes y después, con números reales. Escrita a mano, `RACKALIGERAR` analiza, lista lo que se puede borrar y pregunta una vez, `[Todas/Ninguna] <Ninguna>`: solo «Todas», escrito, borra las listadas, por el mismo camino. Una petición
  de la página que AutoCAD no llegó a ejecutar caduca a los 30 segundos.

## 4. No-objetivos

ID83 (perfiles), ID84, ID86 e ID87. PURGE global, OVERKILL, AUDIT con reparación, borrar geometría, capas, tipos de línea, estilos, RegApps o
diccionarios, explotar, consolidar, guardar el dibujo o una copia, cambiar preferencias, estimar el ahorro de tamaño. El editor clásico.

## 5. Qué se protege (no se ofrece para borrar)

Una definición sin referencias se ofrece solo si nada de esto aplica; si no, se lista con el primer motivo que aplique:
referencia externa o dependiente; anónima; dinámica; nombre que empieza con «_»; con datos (diccionario de extensión o XData, de RackCad o de otra
aplicación); con atributos; nombre de un bloque del catálogo o de la biblioteca de bloques; nombre que aparece entero en los datos RackCad del dibujo
(diccionarios `RACK*` del dibujo, de las definiciones y de las referencias colocadas; los trozos de cada registro se unen y los escapes
`\uXXXX` del JSON se decodifican); contenido que no es geometría o texto simple de AutoCAD (una tabla, una inserción múltiple o un proxy cuentan como desconocidos);
contenido con datos. Si no se pudo leer el catálogo o la biblioteca de bloques, no se ofrece **nada**.

## 6. Dependencias y coordinación

Consume la ventana RackCad y su puerta con AutoCAD (I-64). En los archivos compartidos con I-79 solo hay líneas añadidas: un valor del enum de
páginas, una línea de cableado, una notificación de página y, en `RackCadWindowView.xaml`, el botón, la página y la fila de botones de la
cabecera, que ahora pasa a otra fila (I-79 no toca la cabecera). La ayuda de órdenes no cambia en este
lote, porque I-79 cambia la misma lista; ver §10.

## 7. Invariantes (Freeze ligero de esta unidad)

- N-1 Analizar no abre nada para escribir, no confirma ninguna transacción y no deja marca de Deshacer.
- N-2 Solo se ofrece lo que §5 deja; cada protegida dice su motivo.
- N-3 El contenido de una definición se cuenta una vez, aparte de sus referencias; un espacio no es una definición.
- N-4 Nada se borra sin elección y confirmación; cambiar la elección borra la confirmación.
- N-5 La elección se comprueba otra vez dentro de la transacción que borra; una sola que ya no sea candidata, o que cambió de nombre, detiene todas.
- N-6 Una petición de otro dibujo, o hecha sobre un análisis que ya no es el último, no se usa.
- N-7 Solo se borran definiciones de bloque, en una transacción, con un solo `U`; un fallo la descarta entera.
- N-8 Nada guarda, purga en global, audita, ejecuta OVERKILL ni cambia preferencias.
- N-9 A 300 y a 269 de ancho, con la lista oculta, ningún control de la cabecera se recorta: «Mostrar la lista», «Rendimiento», «Ayuda»,
  «Actualizar todo» y «Posición y tamaño».
- N-10 Un nombre que RackCad guarda escapado o partido entre trozos sigue protegiendo su definición.
- N-11 `RACKALIGERAR` escrita a mano no borra nada salvo que se responda «Todas».

## 8. Gate funcional

Uno solo: N-1 a N-9 con sus pruebas, Core Full y UI Full sobre el Candidato, build Debug de UI y Plugin y CI de la rama. Lo que solo se puede ver en
AutoCAD va a la Owner Validation.

## 9. Owner Validation (guía corta)

Con el DLL del Candidato, en una **copia** de un dibujo:

1. «Rendimiento» en la cabecera, con la lista oculta y la ventana estrecha. «Analizar»: el dibujo no cambia (`DBMOD` igual).
2. Insertar un bloque de prueba y borrar su referencia: sale como candidato. Un bloque con atributos, uno dinámico y uno de la biblioteca salen
   protegidos con su motivo.
3. «Aligerar…», elegir, confirmar, «Borrar las elegidas»: la página dice antes y después. `U` lo devuelve todo.
4. Rehacer, guardar la copia, cerrarla y abrirla: los bloques siguen borrados; los racks se abren, se actualizan y su BOM no cambia.
5. Lo mismo en un dibujo sin racks.

## 10. Preguntas para el Owner

- ¿Se añaden `RACKRENDIMIENTO` y `RACKALIGERAR` a «Órdenes y atajos» (`RACKAYUDA`)? Se dejó fuera para no chocar con I-79, que cambia esa lista.
- ¿Algún día se borran también capas, tipos de línea o estilos sin uso? Hoy solo se cuentan.
- Sin la biblioteca de bloques en su ruta no se ofrece nada: ¿conservarlo así?
- Un nombre solo se busca en los datos `RACK*` del dibujo: si otra aplicación usa un bloque por su nombre sin insertarlo, se ofrece. ¿Basta con
  el aviso de los límites?
- La página guarda el último análisis aunque se cambie de dibujo (dice de cuál es). ¿Se limpia al cambiar de dibujo?

## 11. Evidencia y entrega

Evidencia en `docs/automation/evidence/I-82-evidence.md`. La integración a `main` es solo por orden del Owner.

## Cierre conjunto del 2026-12-21

Rendimiento del dibujo, análisis y limpieza selectiva. Incluye H189, «Mostrar la lista» a ancho reducido. [Validación y alcance final](../automation/evidence/I-82-I-87-conjunta.md).
