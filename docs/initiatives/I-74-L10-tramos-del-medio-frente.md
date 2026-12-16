---
schema: rackcad-initiative/v2
id: I-74-L10
title: Ampliación del sistema paramétrico — Lote 10, los tramos del medio frente del Selectivo (longitud y «Con largueros» de cada tramo)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L10 (Lote 10; los tramos del medio frente del Selectivo)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l10
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, architecture/ampliacion-sistema-parametrico-l09, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main 9bddb466 (con I-75 e I-76), apilada sobre la rama del Lote 09 (merge d5b60d82); se integra después de los Lotes 02 a 09; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence]
consumes: [I-74-L09 (READY FOR OWNER VALIDATION, Candidato a07cba24; consumido desde su rama, punta 404fb89f)]
extends: [Linked Properties — extensión de I-74 Lotes 04 a 09]
introduces: [Lugar del tramo del medio frente (fondo, frente y tramo)]
discovery_ref: docs/initiatives/I-74-L10-tramos-del-medio-frente.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L10-tramos-del-medio-frente.md §7
decision_refs: [docs/automation/decisions/I-74-L10.md]
evidence_ref: docs/initiatives/I-74-L10-tramos-del-medio-frente.md §8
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

# I-74-L10 — Los tramos del medio frente del Selectivo (ID22) — Lote 10

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L10.md). Sin ADR nuevo: el tramo es otro lugar de un
elemento, como los de ADR-0056.

## 1. Objetivo

El Owner ordenó que nada quede sin variable y seguir lote tras lote. Este lote vincula los tramos del medio frente del Selectivo en la
ventana RackCad:

| # | Campo | Dónde vive | Qué admite |
|---|---|---|---|
| 1 | Longitud de un tramo («Tramos» › Longitud) | el tramo de un frente de un fondo | una variable de longitud o una fórmula; no el tramo calculado |
| 2 | Con largueros de un tramo («Tramos» › Con largueros) | el mismo tramo | Sí o No |

Además, un arreglo del Lote 07: el campo «Variable» del larguero de la celda vuelve a mostrarse junto al larguero (decisiones §3.7).

## 2. Fuera

«Se calcula», que dice cuál tramo se lleva el resto (decisiones §3.5). El desviador por poste y nivel, cuyos postes numera la geometría
(decisiones §3.6). Las elecciones que quedan, los textos, condiciones, otros sistemas y el editor clásico (ADR-0052).

## 3. Cómo funciona

1. **El lugar.** Cada tramo de un frente partido, en su fondo: «F3 · tramo 2 del fondo 1». Un frente entero (menos de dos tramos) no tiene
   tramos.
2. **En la ventana.** Debajo de la tabla de tramos aparece «Variables de los tramos», con dos campos por tramo aplicado: «Tramo 1 ·
   longitud» y «Tramo 1 · con largueros: Variable Sí/No». El tramo calculado no tiene campo de longitud. Con varios fondos a la vista, cada
   campo vincula el tramo en todos ellos, cada uno con su vínculo, y dice «Varía» si no tienen lo mismo.
3. **La variable manda.** La longitud entra en el ajuste de los medios frentes: si una variable hace que los tramos ya no quepan, el cambio
   se rehúsa como el de cualquier medida que entra en ese ajuste.
4. **«Aplicar tramos» no cambia un tramo vinculado**: rehúsa y dice qué lo gobierna y cómo salir. Cambiar los demás tramos sí se puede.
5. **Lo que se quita se lleva sus vínculos.** Un frente que se va, por un conteo o a mano, se lleva los vínculos de sus tramos.
6. **Compatibilidad.** El formato del rack no cambia: una versión anterior rechaza, sin dañarlo, un rack con uno de estos campos vinculado. El
   registro de variables no cambia. El editor clásico no vincula estos campos.

## 4. Puntos que toca

`ProjectVariables/SelectiveLinkedProperties` y `SelectivePlace` (las filas y el lugar); `VentanaRackCad/SelectiveDraftEditor` (leer y
escribir el tramo, los rechazos). En `RackCad.UI`, el editor del Selectivo («Variables de los tramos» y el grupo del larguero de la celda).

## 5. Coordinación

Base: `main` `9bddb466`. La rama apila el Lote 09 sin conflictos. Se integra después de los Lotes 02 a 09, que esperan la validación del
Owner. El arreglo del Push Back (`fix/push-back-dos-de-fondo`) no está en esta rama.

## 6. Pruebas

Cada campo del §1 vinculado, cambiado por la variable y desvinculado, desde el borrador y desde un rack dibujado; el tramo calculado que no
se vincula; «Aplicar tramos» con un tramo vinculado; un frente que se va con sus tramos; la ventana. Suites completas Core y UI, y CI en
Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L10-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

### 8.1 Programado (2026-12-14)

Los dos campos del §1 se vinculan en la ventana RackCad, como dice el §3:

- **La longitud y «Con largueros» de cada tramo** tienen su campo en «Variables de los tramos», debajo de la tabla de tramos. El tramo
  calculado no tiene campo de longitud, y el borrador rehúsa vincularla.
- **La variable manda**: la tabla de tramos muestra lo que pone la variable, y una longitud que deja sin sitio al tramo calculado se rehúsa,
  en la ventana y al cambiar la variable.
- **«Aplicar tramos» no cambia un tramo vinculado** y dice cómo salir. «Restaurar layout…» suelta los vínculos de los tramos del medio
  frente que quita, y lo dice en su lista.
- **El campo «Variable de lista» del larguero de la celda** vuelve a verse junto al larguero.

Lo que se decidió al programar y al probar está en las secciones 4 y 5 de las [decisiones](../automation/decisions/I-74-L10.md).

Pruebas en la rama, antes de la revisión independiente:

| Batería | Resultado |
|---|---|
| Núcleo completo (sin Legacy) | 22025 correctas, 0 fallos, 403 omitidas |
| Ventana completa, desde su proyecto | 3987 correctas, 0 fallos, 48 omitidas |
| Solución en Release, sin avisos del compilador | 0 avisos, 0 errores |

### 8.2 Revisión independiente (2026-12-14)

La revisión del cambio, antes del commit, encontró dos fallos: «Restaurar layout…» no quitaba un medio frente con un tramo vinculado, y
«Aplicar tramos» se rehusaba con una longitud vinculada de más de tres decimales. Los dos están corregidos y probados. Un tercer caso posible
(quitar un tramo de en medio igual al siguiente) se acepta así: el resultado es el mismo. El detalle, en la sección 5 de las
[decisiones](../automation/decisions/I-74-L10.md).

### 8.3 Candidato (2026-12-15)

**READY FOR OWNER VALIDATION.** Candidato `ffbb31b335da2ff8a8f2405db9b438ad165f9dad`.

| Comprobación sobre el Candidato | Resultado |
|---|---|
| Núcleo completo (sin Legacy) | 22028 correctas, 0 fallos, 403 omitidas |
| Ventana completa, desde su proyecto | 3987 correctas, 0 fallos, 48 omitidas |
| Solución en Release, sin avisos del compilador | 0 avisos, 0 errores |
| CI del Candidato | run 49476110841, correcta en los 4 trabajos |

Copia limpia para la validación: `D:\i74-l10-ov` (el Candidato, sin cambios), con su DLL Debug de SHA-256
`9C3D8FD8262B9536FE20B52E85DA583BE24BBE0A96392BF36431F543117810DB`. Guía: [I-74-L10-ov-guide.md](../automation/evidence/I-74-L10-ov-guide.md).
La sesión no recorrió la guía en AutoCAD. La Owner Validation y la integración siguen sin autorizar.

### 8.4 Smoke de la sesión (2026-12-15)

Con los lotes siguientes parados en decisiones del Owner, la sesión recorrió la guía en su propio AutoCAD (sin otro AutoCAD abierto), con
el DLL del Lote 13 (`af2ec5e4`), que contiene este Candidato, en un dibujo nuevo en pulgadas. **No es la Owner Validation.**

- **Los seis casos, bien.** Partido F2 y vinculados el tramo 1 a `TRAMO` (40) y «Con largueros» del tramo 2 a `CARGA` (No), la frontal
  lleva los largueros de 40 in en el tramo 1 y ninguno en el tramo 2; `TRAMO` = 34 acorta los largueros y mueve el poste intermedio; los
  tres cambios a mano de OV-04 se rehúsan con «No se aplicaron los tramos:» y el campo que gobierna una variable; `TRAMO` = 300 se rehúsa
  porque el medio frente dejaría de caber; y la celda muestra «Variable de lista» bajo «Larguero».
- **Guía precisada en OV-05.** Tras el rechazo, la página sigue mostrando 300 como cambio sin escribir hasta «Descartar». La guía lo dice
  ahora así.
- **Un hallazgo, de antes de este lote.** Con ese borrador, «Comprobar» en «Variables» dice «Comprobado: sin errores. «Actualizar»
  escribirá 1 cambio y redibujará 1 rack.», y «Actualizar» lo rehúsa. Que el medio frente quepa se mide solo al escribir (Lote 02), y
  «Comprobar» no lo mide. No es de este lote; queda anotado para el Owner.
- **Lo que no es un fallo.** El tramo 2 sin largueros es el final del rack, y ningún larguero llega al marco del final: ese marco no se
  dibuja (la regla de los marcos sin larguero, de I-72), y el rack acaba en el poste intermedio.

El Candidato de este lote no cambia. La Owner Validation y la integración siguen sin autorizar.
