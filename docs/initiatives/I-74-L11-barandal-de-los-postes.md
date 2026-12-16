---
schema: rackcad-initiative/v2
id: I-74-L11
title: Ampliación del sistema paramétrico — Lote 11, el barandal de los postes del Selectivo (adelante y atrás de cada poste)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L11 (Lote 11; el barandal de los postes del Selectivo)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l11
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, architecture/ampliacion-sistema-parametrico-l09, architecture/ampliacion-sistema-parametrico-l10, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main 9bddb466 (con I-75 e I-76), apilada sobre la rama del Lote 10 (merge 3ae92c06); se integra después de los Lotes 02 a 10; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence]
consumes: [I-74-L10 (READY FOR OWNER VALIDATION, Candidato ffbb31b3; consumido desde su rama, punta b393594b)]
extends: [Linked Properties — extensión de I-74 Lotes 04 a 10]
introduces: [Lugares del poste de adelante y del poste de atrás de una línea de postes]
discovery_ref: docs/initiatives/I-74-L11-barandal-de-los-postes.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L11-barandal-de-los-postes.md §7
decision_refs: [docs/automation/decisions/I-74-L11.md]
evidence_ref: docs/initiatives/I-74-L11-barandal-de-los-postes.md §8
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

# I-74-L11 — El barandal de los postes del Selectivo (ID22) — Lote 11

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L11.md). Sin ADR nuevo: los postes de adelante y de atrás
son otros lugares de un elemento, como los de ADR-0056.

## 1. Objetivo

El Owner ordenó que nada quede sin variable y seguir lote tras lote. Este lote vincula el barandal de los postes del Selectivo (I-75) en la
ventana RackCad:

| # | Campo | Dónde vive | Qué admite |
|---|---|---|---|
| 1 | Barandal adelante de un poste («Postes» › «P3: barandal adelante») | el poste de adelante de la línea de postes, en el fondo 1 | una variable de longitud o una fórmula; 0 = sin barandal |
| 2 | Barandal atrás de un poste («Postes» › «P3: barandal atrás») | el poste de atrás, en el último fondo | lo mismo |

## 2. Fuera

El larguero trasero, el peralte del larguero, el tipo de cabecera, el estilo de cota, los lados, «Dónde va el tope», «Contra qué fondo», el
desviador, las botas y el protector lateral por poste, los textos, condiciones, otros sistemas y el editor clásico (ADR-0052).

## 3. Cómo funciona

1. **El lugar.** El poste de adelante (fondo 1) y el de atrás (último fondo) de cada línea de postes: «Barandal adelante de P3». Solo existe
   donde el poste sube: con cabecera formada y donde llega su fondo, las mismas reglas del campo de I-75.
2. **En la ventana.** En la tabla de los postes, los campos «P3: barandal adelante» y «P3: barandal atrás» admiten una variable como los
   demás campos de un elemento. Donde el campo es de solo lectura (cabecera estructural, o un fondo que no llega) no se vincula.
3. **La variable manda.** El valor de la variable es lo que sube el poste; 0 quita el barandal. No entra en el ajuste de los medios frentes.
4. **La cabecera estructural.** Mientras un barandal esté vinculado, el rack no pasa a cabecera estructural: el cambio de tipo se rehúsa y dice
   qué barandal lo gobierna y cómo salir.
5. **Lo que se quita se lleva sus vínculos.** Un poste que se va, porque su fondo pierde frentes, se lleva el vínculo de su barandal.
6. **Compatibilidad.** El formato del rack no cambia: una versión anterior rechaza, sin dañarlo, un rack con uno de estos campos vinculado. El
   registro de variables no cambia. El editor clásico no vincula estos campos.

## 4. Puntos que toca

`ProjectVariables/SelectiveLinkedProperties` y `SelectivePlace` (las filas y los lugares); `VentanaRackCad/SelectiveDraftEditor` (leer y
escribir el barandal, el rechazo del tipo de cabecera). En `RackCad.UI`, la tabla de los postes del editor del Selectivo.

## 5. Coordinación

Base: `main` `9bddb466`. La rama apila el Lote 10 sin conflictos. Se integra después de los Lotes 02 a 10, que esperan la validación del
Owner. El arreglo del Push Back (`fix/push-back-dos-de-fondo`) no está en esta rama.

## 6. Pruebas

Cada campo del §1 vinculado, cambiado por la variable y desvinculado, desde el borrador y desde un rack dibujado; un rack estructural sin
barandal que vincular; el cambio a cabecera estructural con un barandal vinculado; un poste que se va con su barandal; la ventana. Suites
completas Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L11-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

### 8.1 Programado (2026-12-15)

Los dos campos del §1 se vinculan en la ventana RackCad, como dice el §3:

- **El barandal adelante y atrás de cada poste** se vincula en la tabla de postes de «Avanzado», donde el poste sube (cabecera formada y un
  fondo que llega). Donde el campo es de solo lectura no se ofrece la variable.
- **La variable manda**: lo que vale es lo que sube el poste; 0 quita el barandal.
- **La cabecera estructural** se rehúsa mientras un barandal esté vinculado, y el aviso dice cuál y cómo salir.
- **Lo que se quita se lleva sus vínculos**: un poste que se va se lleva el vínculo de su barandal.

Lo que se decidió al programar y al probar está en las secciones 4 y 5 de las [decisiones](../automation/decisions/I-74-L11.md).

### 8.2 Revisión independiente (2026-12-15)

La revisión del cambio, antes del commit, encontró un fallo en la ventana: con los mismos postes, el campo del barandal no cambiaba de
clase al pasar a vinculable o dejar de serlo. Está corregido y probado; el detalle, en la sección 5 de las
[decisiones](../automation/decisions/I-74-L11.md).

### 8.3 Candidato (2026-12-15)

**READY FOR OWNER VALIDATION.** Candidato `d87ef8348f3f181d8040ab6dc5a9c1668c0b8544`.

| Comprobación sobre el Candidato | Resultado |
|---|---|
| Núcleo completo (sin Legacy) | 22035 correctas, 0 fallos, 403 omitidas |
| Ventana completa, desde su proyecto | 3991 correctas, 0 fallos, 48 omitidas |
| Solución en Release, sin avisos del compilador | 0 avisos, 0 errores |
| CI del Candidato | run 49485036375, correcta en los 4 trabajos |

El núcleo corrió antes de mover un comentario del borrador y antes del arreglo de la ventana, que no toca su proyecto; la ventana y Release
corrieron con el arreglo. La CI corrió sobre el Candidato exacto.

Copia limpia para la validación: `D:\i74-l11-ov` (el Candidato, sin cambios), con su DLL Debug de SHA-256
`FF9013CAF7777711D93BCEECBFC5579DE5A13265C9DE6906875BA69726711C9E`. Guía: [I-74-L11-ov-guide.md](../automation/evidence/I-74-L11-ov-guide.md).
La sesión no recorrió la guía en AutoCAD. La Owner Validation y la integración siguen sin autorizar.

### 8.4 Smoke de la sesión (2026-12-15)

Con los lotes siguientes parados en decisiones del Owner, la sesión recorrió la guía en su propio AutoCAD (sin otro AutoCAD abierto), con
el DLL del Lote 13 (`af2ec5e4`), que contiene este Candidato, en un dibujo nuevo en pulgadas. **No es la Owner Validation.**

- **Seis casos, bien.** `BARANDAL` = 36 vinculado al barandal de adelante de P1 sube solo el poste de adelante en la lateral (36 in, y 24
  in al cambiarla); vinculado también el de atrás, suben los dos; «Racks que la usan» nombra «S · Barandal adelante de P1»; el paso a
  cabecera estructural se rehúsa con el motivo y la lista vuelve a «Formada»; desvinculados los dos, el rack pasa a estructural y los
  campos del barandal quedan de solo lectura, con «El poste de barandal solo se dibuja en una cabecera formada.».
- **OV-05 pedía lo que el programa no admite.** La guía ponía `BARANDAL` = 0 para quitar el barandal. Una variable de longitud tiene que
  ser mayor que cero (es la regla de todas las variables de longitud), así que el cambio no se puede escribir: «Actualizar» se apaga con
  «Hay 1 valor no válido.». El 0 que quita el barandal es el que se escribe en el campo, sin variable; las pruebas automáticas daban por
  bueno un registro con 0 armado a mano. La guía se reescribió con lo que hace el programa. Si el Owner quiere que una variable quite el
  barandal, es una decisión suya (decisiones §6).

El Candidato de este lote no cambia. La Owner Validation y la integración siguen sin autorizar.
