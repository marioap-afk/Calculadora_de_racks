---
schema: rackcad-initiative/v2
id: I-74-L20
title: Ampliación del sistema paramétrico — Lote 20, variables en Cantiléver, la cama suelta y la cabecera suelta
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L20 (Lote 20; los campos de un Cantiléver, de una cama suelta y de una cabecera suelta siguen a una variable o a una fórmula)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: feature/i74-l20-cantilever-y-piezas
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10, I-74-L11, I-74-L12, I-74-L13, I-74-L14, I-74-L15, I-74-L16, I-74-L17, I-74-L18, I-74-L19, I-77]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, architecture/ampliacion-sistema-parametrico-l09, architecture/ampliacion-sistema-parametrico-l10, architecture/ampliacion-sistema-parametrico-l11, architecture/ampliacion-sistema-parametrico-l12, architecture/ampliacion-sistema-parametrico-l13, architecture/ampliacion-sistema-parametrico-l14, architecture/ampliacion-sistema-parametrico-l15, architecture/ampliacion-sistema-parametrico-l16, architecture/ampliacion-sistema-parametrico-l17, architecture/ampliacion-sistema-parametrico-l18, architecture/ampliacion-sistema-parametrico-l19, architecture/bom-calculado, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main 9bddb466, apilada sobre I-77, que lleva los Lotes 02 a 19; se integra después de ellos; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, ui-editors]
consumes: [I-74-L17 (la base de vínculos de los borradores), I-74-L18 (tipo de cabecera), I-77 (partidas del BOM); consumidos desde su rama]
extends: [Project Variables — catálogos de campos por sistema (ADR-0064)]
introduces: ["Catálogos `cantilever.*`, `cama.*` y `cabecera.*`", "Ocho listas: perfil, lado, cuerpo y extremo del brazo, tipo de tensor, tipo de cama, plantilla de cabecera suelta y placa base"]
discovery_ref: docs/initiatives/I-74-L20-cantilever-y-piezas.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L20-cantilever-y-piezas.md §7
decision_refs: [docs/automation/decisions/I-74-L20.md, docs/automation/decisions/I-74-L15.md, docs/adr/0064-variables-en-dinamico-y-push-back.md]
evidence_ref: docs/initiatives/I-74-L20-cantilever-y-piezas.md §8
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

# I-74-L20 — Variables en Cantiléver, la cama suelta y la cabecera suelta (ID22) — Lote 20

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones: [decisiones](../automation/decisions/I-74-L20.md). Forma: [ADR-0064](../adr/0064-variables-en-dinamico-y-push-back.md).

## 1. Objetivo

Es el último lote de I-74. Los campos de un Cantiléver, de una cama suelta y de una cabecera suelta siguen a una variable o a una fórmula, con las mismas
reglas que en el Selectivo, Dinámico y Push Back: la variable manda, y lo que da tiene que valer como si se escribiera a mano.

## 2. Fuera

- **El larguero suelto.** Su página no guarda ni dibuja nada todavía: no hay donde poner un vínculo.
- **Cantiléver:** los tramos de la secuencia «Avanzada» de los paneles, que siguen a mano.
- **Cabecera suelta:** cada panel y cada horizontal, el claro general, la placa de celosía, las descripciones y los puntos de conexión. Las plantillas
  propias del usuario, que son de su computadora. Y el «Inicio de la celosía» en pulgadas de una estructural.
- La cabecera de un poste de un rack: sus vínculos son los del rack.
- Condiciones en las fórmulas. El editor clásico (ADR-0052).

## 3. Cómo funciona

1. **Cantiléver.** Se vinculan las medidas, las cantidades, los Sí/No, los perfiles y las placas de la línea, los campos de su brazo de siempre y los del
   brazo de cada celda. Cada brazo distinto guarda sus vínculos; si la celda desaparece, se van con ella.
2. **Cama suelta.** Se vinculan sus seis campos: tipo, rodillo, profundidad de la cama y de la tarima, paso de rodillos y freno.
3. **Cabecera suelta.** Se vinculan catorce: tipo, plantilla, poste, alto, profundidad, peralte, refuerzo (si lleva, cuál y hasta dónde), placa base y su
   peralte, y tres de la celosía. Una estructural tiene siete: su poste da los peraltes y su celosía no se mide en troqueles.
4. **Los dos postes de una cabecera comparten el vínculo.** Con los postes por separado, los vínculos están en una tercera columna, y lo que da una variable
   se ve sin poder escribirse en cada poste.
5. **Una variable no borra lo hecho a mano en una cabecera.** El alto de una variable ajusta la misma cabecera, con la regla de las plantillas de dibujo
   (I-76), que vuelve a calcular los cierres; si lo hecho a mano no cabe o no volvería igual, se rehúsa. Otra plantilla u otro tipo la generan de nuevo: con cambios a mano, se rehúsan. Siempre lo dice.
6. **Un campo vacío es «automático»**: la altura de columna, los paneles, el paso de rodillos, el freno, los peraltes. Al vincularlo, la variable pone el valor;
   para volver a automático se desvincula y se vacía.
7. **Todo lo demás es lo de siempre:** cambiar la variable redibuja los racks que la usan; «Actualizar todo», reparar y desvincular valen para los tres; un
   borrador nuevo espera las variables y, si cambian antes de insertarlo, ofrece «Volver a abrir».
8. **Biblioteca y plantillas de dibujo.** Un Cantiléver y una cama guardan sus fórmulas en la biblioteca. La ventana no tiene «Guardar en la biblioteca» para una
   cabecera suelta; si un diseño de la biblioteca trae sus fórmulas, se leen.
9. **Versión del diseño.** Un rack con vínculos sube su esquema, para que una versión anterior no los pise. Uno sin vínculos se escribe igual que antes.

## 4. Puntos que toca

`ProjectVariables` (un catálogo y un resolvedor por sistema, los tipos de lista nuevos, el barrido y el plan de cambios), `Persistence` (los documentos de los
tres), `VentanaRackCad` (los tres borradores, sus puertas y las fórmulas de la biblioteca). En `RackCad.UI`, los tres editores y los borradores de «Nuevo». En
el Plugin, las órdenes de las tres puertas, «Actualizar todo», el que redibuja al cambiar una variable y el BOM.

## 5. Coordinación

Se integra después de los Lotes 02 a 19 y de I-77, que esperan la validación del Owner. Corrige de paso un fallo del Lote 17 (decisiones §3.9).

## 6. Pruebas

Cada campo con su variable, guardado, leído y cambiado; lo que no se admite y con qué texto; el cambio de una variable con varios racks; reparar, desvincular,
la biblioteca y «Volver a abrir»; los editores con y sin variables; y que un diseño sin vínculos se escribe igual que antes. Suites Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L20-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

- Revisión independiente, en tres pasadas: en las decisiones, §4 a §6.
- Candidato, pruebas y DLL: en la guía de validación.
- Smoke de la sesión en AutoCAD: en las decisiones, §7. Una fórmula en la cama suelta se guardaba mal; está arreglado en la rama del Lote 21 (decisiones, §8).
- Owner Validation e integración sin autorizar.
