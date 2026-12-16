---
schema: rackcad-initiative/v2
id: I-74-L12
title: Ampliación del sistema paramétrico — Lote 12, el larguero trasero de cada celda del Selectivo
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L12 (Lote 12; el larguero trasero de la celda del Selectivo)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l12
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10, I-74-L11]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, architecture/ampliacion-sistema-parametrico-l09, architecture/ampliacion-sistema-parametrico-l10, architecture/ampliacion-sistema-parametrico-l11, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main 9bddb466 (con I-75 e I-76), apilada sobre la rama del Lote 11 (merge 41def7b9); se integra después de los Lotes 02 a 11; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence]
consumes: [I-74-L11 (READY FOR OWNER VALIDATION, Candidato d87ef834; consumido desde su rama, punta 8734f186)]
extends: [Linked Properties — extensión de I-74 Lotes 04 a 11]
introduces: [Fila del larguero trasero de la celda, de la lista «Larguero»]
discovery_ref: docs/initiatives/I-74-L12-larguero-trasero.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L12-larguero-trasero.md §7
decision_refs: [docs/automation/decisions/I-74-L12.md]
evidence_ref: docs/initiatives/I-74-L12-larguero-trasero.md §8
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

# I-74-L12 — El larguero trasero de la celda del Selectivo (ID22) — Lote 12

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L12.md). Sin ADR nuevo: es otra elección de un elemento,
como el larguero de la celda (ADR-0059), en el lugar de la celda (ADR-0056).

## 1. Objetivo

El Owner ordenó que nada quede sin variable y seguir lote tras lote. Este lote vincula el larguero trasero de cada celda (I-75) en la ventana
RackCad:

| # | Campo | Dónde vive | Qué admite |
|---|---|---|---|
| 1 | Larguero trasero de una celda («Celda» › «Larguero trasero» › «Variable de lista») | la celda (fondo, frente y nivel) | una variable de la lista «Larguero» |

## 2. Fuera

El peralte del larguero, el tipo de cabecera, el estilo de cota, los lados, «Dónde va el tope», «Contra qué fondo», el desviador, las botas
y el protector lateral por poste, los textos, condiciones, otros sistemas y el editor clásico (ADR-0052).

## 3. Cómo funciona

1. **La variable.** Una variable de la lista «Larguero», la misma del larguero de la celda (Lote 07). Su valor es el larguero que va en los
   postes de atrás de esa celda; si es el mismo que el de adelante, la celda queda «igual que el delantero».
2. **En la ventana.** Debajo de la lista «Larguero trasero» de la celda sale su campo «Variable de lista». Mientras la variable lo gobierna,
   la lista dice lo que dice la variable y no se cambia a mano. En N1 sobre el piso no hay larguero, ni variable.
3. **Tiene que casar con el delantero.** Como a mano: el larguero trasero tiene la ménsula del delantero y admite el peralte de la celda.
   Lo que no casa se rehúsa, con el motivo: al vincularlo, al cambiar su variable y al cambiar a mano el larguero de adelante. En la
   ventana, tampoco se vincula el larguero de adelante a una variable con la que el trasero de la celda no casa.
4. **Uno de los dos por celda.** El larguero de adelante y el trasero de una misma celda no se vinculan a la vez: el aviso pide desvincular
   uno de los dos.
5. **Lo que se quita se lleva sus vínculos.** Una celda que se va, porque su frente pierde niveles, se lleva el vínculo de su larguero
   trasero.
6. **Compatibilidad.** El formato del rack no cambia: una versión anterior rechaza, sin dañarlo, un rack con este campo vinculado. El
   registro de variables no cambia. El editor clásico no vincula este campo.

## 4. Puntos que toca

`ProjectVariables/SelectiveLinkedProperties` y `SelectiveLinkedValues` (la fila y la regla de casar); `Systems/Selective/SelectiveBackBeam` y
`SelectiveEffectiveDesignResolver` (la regla, con todos los valores dentro); `VentanaRackCad/SelectiveDraftEditor` (leer y escribir, la
lista bloqueada). En `RackCad.UI`, el grupo del larguero de la celda.

## 5. Coordinación

Base: `main` `9bddb466`. La rama apila el Lote 11 sin conflictos. Se integra después de los Lotes 02 a 11, que esperan la validación del
Owner. El arreglo del Push Back (`fix/push-back-dos-de-fondo`) no está en esta rama.

## 6. Pruebas

El campo vinculado, cambiado por la variable y desvinculado, desde el borrador y desde un rack dibujado; uno que no casa, por la variable
del trasero, por la del delantero en la ventana y por el delantero a mano; los dos de una celda a la vez; la lista bloqueada; una celda
que se va con su vínculo; la ventana. Suites completas Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L12-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

### 8.1 Programado (2026-12-15)

El campo del §1 se vincula en la ventana RackCad, como dice el §3:

- **El larguero trasero de cada celda** se vincula debajo de su lista, con una variable de la lista «Larguero». En N1 sobre el piso no hay
  campo.
- **La variable manda**: la lista dice lo que dice la variable y no se cambia a mano; un valor igual al delantero deja la celda «igual que
  el delantero».
- **Tiene que casar con el delantero**: lo que no casa se rehúsa con el motivo, al vincularlo, al cambiar su variable y al cambiar a mano
  el larguero de adelante; en la ventana, también la variable del larguero de adelante.
- **Uno de los dos por celda**: el larguero de adelante y el trasero de una celda no se vinculan a la vez.
- **Lo que se quita se lleva sus vínculos**: una celda que se va se lleva el vínculo de su larguero trasero.

Lo que se decidió al programar y al probar está en las secciones 4 y 5 de las [decisiones](../automation/decisions/I-74-L12.md).

### 8.2 Revisión independiente (2026-12-15)

La revisión del cambio, antes del commit, encontró tres fallos y un detalle: un trasero vinculado que se perdía con el delantero también
vinculado, un rack que ya no se podía abrir, un trasero oculto al desvincular, y la lista del delantero que borraba un trasero vinculado.
Están corregidos y probados; queda una limitación con un cambio de catálogo. El detalle, en la sección 5 de las
[decisiones](../automation/decisions/I-74-L12.md).

### 8.3 Candidato (2026-12-15)

**READY FOR OWNER VALIDATION.** Candidato `961564256d9ae62fec0558afe46c54f468df53ec`.

| Comprobación | Resultado |
|---|---|
| Núcleo completo (sin Legacy), sobre el código de `7b5aa55e` antes de su último ajuste de prueba | 22045 correctas, 1 fallo, 403 omitidas |
| Las clases de ese fallo y del lote, tras el ajuste | 61 correctas, 0 fallos |
| Ventana completa, desde su proyecto, sobre `7b5aa55e` | 3994 correctas, 0 fallos, 48 omitidas |
| Solución en Release, sin avisos del compilador | 0 avisos, 0 errores |
| CI de `7b5aa55e` | run 49494014568: núcleo correcto; la ventana falló en una prueba del foco real (I-73) |
| CI del Candidato `96156425` | run 49495412692, correcta en los 4 trabajos |

El fallo del núcleo era de la prueba genérica de los elementos, que escribía en el larguero trasero cualquier opción de la lista; el trasero
tiene sus propios casos y esa prueba ya no lo recorre. La prueba de la ventana que falló en la CI («Dónde va el tope» con el teclado, de
I-73) pregunta dónde está el foco del teclado; pasa en local, y el Candidato la mueve a la colección del foco real, que corre sin
paralelismo. El producto del Candidato es el de `7b5aa55e`. La CI corrió sobre el Candidato exacto.

Copia limpia para la validación: `D:\i74-l12-ov` (el Candidato, sin cambios), con su DLL Debug de SHA-256
`8EE76A743305DEBD77A4E0CD2033B0E670D57DC1C01FF7B4D7048D273C9C5983`. Guía: [I-74-L12-ov-guide.md](../automation/evidence/I-74-L12-ov-guide.md).
La sesión no recorrió la guía en AutoCAD. La Owner Validation y la integración siguen sin autorizar.

### 8.4 Smoke de la sesión (2026-12-15)

Con los lotes siguientes parados en decisiones del Owner, la sesión recorrió la guía en su propio AutoCAD (sin otro AutoCAD abierto), con
el DLL del Lote 13 (`70e214b0`), que contiene este Candidato, en un dibujo nuevo en pulgadas. **No es la Owner Validation.**

- **Los siete casos, bien.** El trasero vinculado se dibuja en la lateral de P1 solo en su nivel; su lista queda en gris; uno que no casa se
  rehúsa con el motivo; la variable redibuja el rack; y el delantero no se vincula mientras una variable gobierna el trasero.
- **Guía precisada en OV-06.** Un cambio de variable que no casa no sale como aviso al escribirlo: «Actualizar» se apaga con «Hay 1 valor
  no válido.», y el motivo sale con «Comprobar». La guía lo dice ahora así.
- **Lo que salió en el Lote 13 vale aquí.** En una lista del editor Selectivo, una elección rehusada dejaba la lista mostrando lo
  rehusado hasta volver a elegir la celda; se corrigió en el Candidato nuevo del Lote 13 (`af2ec5e4`), que va apilado sobre este.

El Candidato de este lote no cambia. La Owner Validation y la integración siguen sin autorizar.
