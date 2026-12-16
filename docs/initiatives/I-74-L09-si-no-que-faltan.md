---
schema: rackcad-initiative/v2
id: I-74-L09
title: Ampliación del sistema paramétrico — Lote 09, los sí/no que le faltan al Selectivo (cotas por vista, tope y parrilla de cada celda)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L09 (Lote 09; los sí/no que quedan del Selectivo y el lugar de la rejilla de seguridad)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l09
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main 9bddb466 (con I-75 e I-76), apilada sobre la rama del Lote 08 (merge 1f163c7a); se integra después de los Lotes 02 a 08; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence]
consumes: [I-74-L08 (READY FOR OWNER VALIDATION, Candidato 3e3d123e; consumido desde su rama, punta 53a10ace)]
extends: [Linked Properties — extensión de I-74 Lotes 04 a 08]
introduces: [Lugar de la rejilla de seguridad (frente y larguero, común a los fondos) para los vínculos de una familia]
discovery_ref: docs/initiatives/I-74-L09-si-no-que-faltan.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L09-si-no-que-faltan.md §7
decision_refs: [docs/automation/decisions/I-74-L09.md]
evidence_ref: docs/initiatives/I-74-L09-si-no-que-faltan.md §8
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

# I-74-L09 — Los sí/no que le faltan al Selectivo (ID22) — Lote 09

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L09.md). Decisión de arquitectura:
[ADR-0062](../adr/0062-vinculos-en-la-rejilla-de-seguridad.md), **propuesto**.

## 1. Objetivo

El Owner ordenó que nada quede sin variable. Este lote vincula a una variable Sí/No los sí/no del Selectivo que aún no se pueden vincular en
la ventana RackCad, salvo los de los tramos y el desviador (§2):

| # | Campo | Dónde vive | Qué admite |
|---|---|---|---|
| 1 | Mostrar cotas en: Frontal | rack | Sí o No |
| 2 | Mostrar cotas en: Lateral | rack | Sí o No |
| 3 | Mostrar cotas en: Planta | rack | Sí o No |
| 4 | Tope de una celda («Seguridad de la celda» › Tope) | casilla de la rejilla de seguridad: un frente y un larguero, en todos los fondos | Sí o No |
| 5 | Parrilla de una celda («Seguridad de la celda» › Parrilla) | la misma casilla | Sí o No |

## 2. Fuera

Los tramos del medio frente (su longitud, «Con largueros» y «Se calcula») y el desviador por poste y nivel: sus lugares dependen de los
postes intermedios que da la geometría, y van juntos en el lote siguiente. Las elecciones que los Lotes 06 y 07 dejaron fuera (el tipo de
cabecera, el peralte del larguero, el estilo de cota, los lados, «Dónde va el tope» y «Contra qué fondo»), en otro lote. Los textos (el nombre
del rack y «Propiedades»), al final y con una pregunta al Owner. «Todos los postes: Peralte», que no guarda un valor (Lote 08). Condiciones.
Otros sistemas. El editor clásico (ADR-0052).

## 3. Cómo funciona

1. **Las cotas por vista.** Junto a cada casilla de «Mostrar cotas en» (Frontal, Lateral, Planta) aparece el campo «Variable Sí/No», como
   junto a «Dibujar placa base». Vinculada, la casilla sigue a su variable y no se cambia a mano. Un rack que nunca eligió vistas (dibuja
   cotas en todas) no guarda nada nuevo mientras sus casillas digan lo de siempre.
2. **El tope y la parrilla de una celda.** Hoy se guardan por frente y larguero, iguales en todos los fondos («Van por frente y nivel en
   todo el rack, no por fondo»). Ese es el lugar de su vínculo: la **casilla** «F3 · larguero 2», el segundo larguero desde abajo del frente
   3, en todos los fondos. En «Matriz», junto a las casillas «Tope» y «Parrilla» de «Seguridad de la celda» aparece un campo para vincular
   las casillas de las celdas elegidas; cada una guarda su propio vínculo (ADR-0056 §6) y el campo dice «Varía» cuando no tienen lo mismo.
3. **Mientras una casilla esté vinculada**, «Tope» y «Parrilla» de la celda, y «En todas las celdas» y «En ninguna» de su tarjeta, no la
   cambian: lo rehúsan y dicen qué celda gobierna una variable.
4. **Solo con la familia elegida.** Un rack sin tope (o sin parrilla) no tiene esas casillas: su vínculo no tiene a qué aplicarse y lo dice,
   como el de una medida de la familia. Una celda en el piso, sin larguero, no tiene casilla.
5. **Lo que se quita se lleva sus vínculos.** Bajar frentes o niveles, o quitar el larguero a piso, deja un frente con menos largueros: los
   vínculos de las casillas que ya no existen se van, como los de las celdas (Lote 08).
6. **Compatibilidad.** El formato del rack no cambia: una versión anterior rechaza, sin dañarlo, un rack con uno de estos campos vinculado. El
   registro de variables no cambia. El editor clásico no vincula estos campos.

## 4. Puntos que toca

`ProjectVariables/SelectiveLinkedProperties`, `SelectiveLinkedValues` y `SelectivePlace` (las filas nuevas y el lugar de la rejilla);
`Systems/Shared/DimensionViewPolicy` (leer y poner una vista); `VentanaRackCad/SelectiveDraftEditor` y `SelectiveSafetyView` (las casillas
como filas y elementos, y los rechazos). En `RackCad.UI`, el editor del Selectivo («Poste y anotaciones» y «Seguridad de la celda»).

## 5. Coordinación

Base: `main` `9bddb466`, que ya tiene I-75 e I-76. La rama apila el Lote 08 con los choques del editor Selectivo resueltos como en la copia
combinada que validó el Owner (decisiones §2). Se integra después de los Lotes 02 a 08, que esperan la validación del Owner. El arreglo del
Push Back (`fix/push-back-dos-de-fondo`) no está en esta rama.

## 6. Pruebas

Cada campo del §1 vinculado, cambiado por la variable y desvinculado, desde el borrador y desde un rack dibujado; un rack sin vistas elegidas
que no cambia; las casillas de tope y parrilla en dos fondos con distinto larguero a piso; los rechazos de las casillas y las tarjetas; un
rack sin la familia; lo que se quita se lleva sus vínculos; plantillas; el clásico. Suites completas Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L09-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

### 8.1 Programado (2026-12-14)

Los cinco campos del §1 se vinculan a una variable Sí/No en la ventana RackCad, como dice el §3:

- **Las tres vistas de las cotas** son tres sí/no del rack. Cada casilla de «Mostrar cotas en» tiene su campo «Variable Sí/No»; vinculada,
  la casilla se apaga y sigue a su variable. Un rack que nunca eligió vistas no guarda nada mientras las tres digan Sí.
- **El tope y la parrilla de una celda** se vinculan por su casilla de la rejilla, «F3 · larguero 2». En «Matriz», junto a «Tope» y
  «Parrilla» de «Seguridad de la celda», un campo vincula las casillas de las celdas elegidas. Mientras una casilla esté vinculada, la
  casilla de la celda se apaga, y «En todas las celdas», «En ninguna» y «Editar seguridad…» rehúsan cambiarla y dicen cuál es.
- **Sin la familia no hay casilla**: el campo no aparece y un rack guardado con ese vínculo dice que no tiene a qué aplicarse. Quitar la
  familia, bajar frentes o niveles o quitar el larguero a piso se lleva los vínculos de las casillas que dejan de existir.
- **Las plantillas de frente y de nivel** (I-76) no contradicen una casilla vinculada: si piden otra cosa, el editor lo dice y no recompone.

Lo que se decidió al programar y al probar está en las secciones 5 y 6 de las [decisiones](../automation/decisions/I-74-L09.md).

Pruebas en la rama, antes de la revisión independiente:

| Batería | Resultado |
|---|---|
| Núcleo completo (sin Legacy) | 22012 correctas, 0 fallos, 403 omitidas |
| Ventana completa, desde su proyecto | 3979 correctas, 4 fallos, 48 omitidas: cuatro listas fijas que no tenían las tres vistas; corregidas |
| Las de la ventana que fallaban y las del lote | 107 correctas, 0 fallos |

### 8.2 Revisión independiente (2026-12-14)

La revisión de `6743f4d4` encontró un fallo medio (cambiar por variable el «Larguero a piso» rehusaba el cambio en vez de llevarse el
vínculo de la casilla que desaparece) y tres menores. Los cuatro están corregidos y probados; el detalle, en la sección 7 de las
[decisiones](../automation/decisions/I-74-L09.md). Al escribir la guía se corrigieron dos textos más (sección 8): dónde se desvincula una
casilla, y que la pregunta de quitar una familia nombra los vínculos de sus casillas.

### 8.3 Candidato (2026-12-14)

**READY FOR OWNER VALIDATION.** Candidato `a07cba240ee54d104ec8a4ab88bffbc89057db2f`.

| Comprobación sobre el Candidato | Resultado |
|---|---|
| Núcleo completo (sin Legacy) | 22016 correctas, 0 fallos, 403 omitidas |
| Ventana completa, desde su proyecto | 3984 correctas, 0 fallos, 48 omitidas |
| Solución en Release, sin avisos del compilador | 0 avisos, 0 errores |
| CI (los cuatro trabajos) | correcta |
| Copia limpia `D:\i74-l09-ov` | DLL Debug compilado sin errores; SHA-256 de `RackCad.Plugin.dll`: `4A5734A6A391C91FD50F71503C95DD63FF5338B20E046FDB3ED7DD5A103C83E8` |

La guía de la validación es [I-74-L09-ov-guide.md](../automation/evidence/I-74-L09-ov-guide.md): siete casos. No hay smoke en AutoCAD. El
Owner tiene pendiente aceptar el ADR-0062 y la Owner Validation de los Lotes 02 a 09. **OWNER VALIDATION AND INTEGRATION REMAIN
UNAUTHORIZED.**

### 8.4 Smoke de la sesión (2026-12-15)

Con los lotes siguientes parados en decisiones del Owner, la sesión recorrió la guía en su propio AutoCAD (sin otro AutoCAD abierto), con
el DLL del Lote 13 (`af2ec5e4`), que contiene este Candidato, en un dibujo nuevo en pulgadas. **No es la Owner Validation.**

- **Los siete casos, bien.** «Cotas en la frontal» vinculada a `COTA` (No) apaga su casilla y la frontal sale sin cotas mientras la
  planta las lleva; `COTA` = Sí las pone solo en la frontal. El tope de F2 · N3 vinculado a `TOPE` (No) apaga su casilla; F2 · N1 no
  tiene tope (piso sin larguero) y F1 · N3 se cambia a mano; la frontal sale sin el tope de N3 de F2. «Topes en todas las celdas» se
  rehúsa con el motivo; `TOPE` = Sí pone el tope; y «¿Quitar topes?» nombra el vínculo, que «Descartar» recupera.
- **Guía precisada en OV-02.** Un rack nuevo nace con «Cotas» en «Ninguna» (el valor de fábrica del Selectivo), y con «Ninguna» no
  salen las casillas de «Mostrar cotas en». La guía decía «Estándar»; ahora pide elegirlo.

El Candidato de este lote no cambia. La Owner Validation y la integración siguen sin autorizar.
