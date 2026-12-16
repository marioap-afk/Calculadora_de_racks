---
schema: rackcad-initiative/v2
id: I-74-L17
title: Ampliación del sistema paramétrico — Lote 17, variables en Push Back
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L17 (Lote 17; los campos de Push Back)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l17
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10, I-74-L11, I-74-L12, I-74-L13, I-74-L14, I-74-L15, I-74-L16]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, architecture/ampliacion-sistema-parametrico-l09, architecture/ampliacion-sistema-parametrico-l10, architecture/ampliacion-sistema-parametrico-l11, architecture/ampliacion-sistema-parametrico-l12, architecture/ampliacion-sistema-parametrico-l13, architecture/ampliacion-sistema-parametrico-l14, architecture/ampliacion-sistema-parametrico-l15, architecture/ampliacion-sistema-parametrico-l16, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main 9bddb466, apilada sobre la punta del Lote 16 (merge 05d39f13, puesta al día con cab5eabe y 25359c4c); se integra después de los Lotes 02 a 16; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-dynamic-flowbed, ui-editors, persistence]
consumes: [I-74-L16 (campos, resolvedor y biblioteca de Dinámico; consumidos desde su rama, punta bb5c81f9)]
extends: [Linked Properties — extensión de I-74 a Push Back; Project Variables — consumidores Push Back]
introduces: [Variable de lista «Camas de la celda»; vínculos por lado A y B; vínculos de un Push Back en la biblioteca]
discovery_ref: docs/initiatives/I-74-L14-variables-dinamico-push-back.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L17-push-back.md §7
decision_refs: [docs/automation/decisions/I-74-L17.md, docs/automation/decisions/I-74-L16.md, docs/automation/decisions/I-74-L15.md, docs/adr/0064-variables-en-dinamico-y-push-back.md, docs/adr/0057-plantillas-de-la-biblioteca-con-vinculos.md]
evidence_ref: docs/initiatives/I-74-L17-push-back.md §8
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

# I-74-L17 — Variables en Push Back (ID22) — Lote 17

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-74-L17.md). Decisión de arquitectura:
[ADR-0064](../adr/0064-variables-en-dinamico-y-push-back.md), aceptado.

## 1. Objetivo

Todos los campos de un Push Back que escriben un dato del rack en la ventana RackCad se vinculan a una variable o a una fórmula, también los de cada
lado cuando el rack es de dos sentidos. Son 57 campos.

| Dónde | Campos | Variable |
|---|---|---|
| «Rack», lo esencial | fondo, ancho, alto y peso de tarima, frentes, carriles, niveles, posiciones de fondo, alto del 1er nivel, claro, tolerancia | longitud, número |
| «Rack», dos sentidos | rack de dos sentidos, hueco entre lados, separador central, ajuste manual de la estructura de cada lado | Sí/No, longitud, número |
| «Rack», poste y anotaciones | poste, peralte, tamaño del texto, cotas y sus tres vistas, numerar frentes y niveles, nombre del rack | listas «Poste» y «Cotas», longitud, número, Sí/No |
| «Avanzado» | altura manual, poste derivado (altura, refuerzo y su medida), cantidad y separación de separadores | longitud, número, Sí/No |
| «Matriz», por frente y lado | carriles, niveles, posiciones de fondo, empieza en la posición, alto del 1er nivel, frente en blanco | número, longitud, Sí/No |
| «Matriz», por celda y lado | tarima, peso, claro, posiciones de fondo, dibujar tarima, tope posterior, largueros y sus peraltes, peralte posterior, largo manual | longitud, número, Sí/No, listas de largueros |
| «Matriz», por celda del rack | camas de la celda, posiciones de fondo de una cama corrida | lista «Camas de la celda», número |
| «Extremos y seguridad», por lado | tipo y saque del tope; tipo y ubicación general de las botas | listas «Tope», «Bota» y «Lado de seguridad»; longitud |
| «Extremos y seguridad», por poste | botas y defensa de cada lado, defensa posterior de un rack de un sentido, protector lateral, desviador de cada nivel | lista «Lado de seguridad», longitud, Sí/No |
| «Extremos y seguridad», todo el rack | variante del protector lateral y del desviador; longitud y primer nivel del desviador | listas, longitud |

## 2. Fuera

- **Tipo de cabecera, estilo de cota y los textos de «Propiedades»** (decisiones 4, 7 y 8 del Owner): van para todos los sistemas a la vez, con lo
  que falta del Selectivo.
- El tipo de la defensa (el catálogo trae uno), la unidad del peso y la longitud de cada módulo, que tampoco se vinculan en Dinámico.
- Las plantillas de cabecera, que se eligen de la lista del dibujo. Condiciones. El editor clásico (ADR-0052) y Cantiléver.
- **El piloto F4B** de materializar copias: no admite un Push Back con variables, y lo dice.

## 3. Cómo funciona

1. **Lo de Dinámico vale igual** ([Lote 15](I-74-L15-dinamico-base.md) §3 y [Lote 16](I-74-L16-dinamico-resto.md) §3): un vínculo por elemento, el número guardado
   es el que se dibuja, escribir a mano hace lo de siempre, un cambio que se saltaría un vínculo se rehúsa con el nombre de la variable, y un
   campo que puede estar vacío vuelve a automático al desvincularlo.
2. **Cada lado tiene su vínculo** (ADR-0064, Q-2). El selector de «Matriz» dice en cuál se escribe: Lado A, Lado B o «Ambos lados», que vincula
   los dos. «Lo esencial» gobierna siempre los dos. Escribir a mano en un lado solo quita los vínculos de ese lado.
3. **«Rack de dos sentidos» con variable.** Con Sí, el lado B nace igual que el A; si se quitó en la misma ventana abierta, vuelve como estaba. Con No se quita, y sus
   vínculos se van con él. A mano sigue naciendo en blanco, como hasta ahora.
4. **Un lado B con todos sus frentes en blanco no lleva variables** hasta que tenga un frente: el rack todavía no es de dos sentidos.
5. **Frentes y niveles nuevos** por una variable copian el último que hay en cada lado, con sus camas. A mano, un frente nuevo copia el elegido.
6. **Frente en blanco.** Una variable no deja el rack sin ningún frente con carga, ni quita así el lado B.
7. **Las camas son del rack, no de un lado.** Una cama corrida tiene un solo fondo: su campo sale cuando todas las celdas elegidas son corridas. Si se
   mezclan con otras, el campo es solo de mano. Si la celda deja de ser corrida, ese dato se guarda con su variable y vuelve con ella.
8. **Largueros.** Un peralte que el catálogo no da se rehúsa. Cambiar el larguero por una variable mueve su peralte como al elegirlo a mano.
9. **Un valor que bloquearía la salida del rack se rehúsa** con el motivo: cabeceras que no caben, separador central sin hueco.
10. **Seguridad.** «Automático» en la ubicación de las botas es el pasillo de ese lado; el protector lateral no lo admite. En una defensa, 0 es «sin
    defensa». Poner «Ninguno» en las botas de un lado quita sus vínculos y lo dice; quitar una familia lo dice antes de confirmar.
11. **Biblioteca.** Como en el Selectivo y Dinámico (ADR-0057): los números y, aparte, cada fórmula con los nombres de las variables.
12. **Un Push Back nuevo espera las variables del dibujo** antes de abrirse, como los otros dos.
13. **Compatibilidad.** El primer vínculo sube el esquema del Push Back a 4.0. Un Push Back sin vínculos se guarda igual que antes.

## 4. Puntos que toca

`ProjectVariables` (`PushBackLinkedProperties`, `PushBackSafetyProperties`, `LinkedRackDesign`, `SelectivePlace`, el tipo de lista `ChoiceBeds`, el ejecutor y
el veredicto), `Systems/PushBack` (`PushBackEffectiveDesign`, `PushBackStructureCounts`), `Persistence` y `VentanaRackCad` (`PushBackDraftEditor.Links`,
`LinkedDraftEditor`). En `RackCad.UI`, el editor de Push Back (`Boxes`, `Links`, `Seg`), el panel de seguridad, y `DraftLinkFields`, que ahora
comparten Dinámico y Push Back. En el Plugin, las puertas que abren, insertan y redibujan un Push Back.

Corrige además un fallo que ya estaba en `main`: «Guardar en biblioteca…» de un Push Back no guardaba nunca y decía que el editor se había cerrado.

## 5. Coordinación

`fix/push-back-dos-de-fondo` toca la estructura de Push Back: la unidad que integre después resuelve los cruces. Se integra después de los
Lotes 02 a 16, que esperan la validación del Owner.

## 6. Pruebas

Los 57 campos, uno por uno y en cada lado: vinculados, guardados, leídos, cambiados por su variable y escritos de nuevo sin cambio. Además los que se
vacían, las reglas que rehúsan, el lado B que nace y se va, las camas corridas, la seguridad por lado, por poste y por nivel, la biblioteca, las
plantillas de cabecera, un cambio que redibuja Selectivo, Dinámico y Push Back juntos, y la ventana sin variables, que queda como estaba. Suites Core y
UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L17-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- Revisión independiente: en las decisiones, §4.
- Candidato, pruebas y DLL: en la guía de validación.
- Sin probar en AutoCAD. Owner Validation e integración sin autorizar.
