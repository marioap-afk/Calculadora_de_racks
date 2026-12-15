---
schema: rackcad-initiative/v2
id: I-74-L05
title: Ampliación del sistema paramétrico — Lote 05, plantillas de la biblioteca con vínculos (Selectivo)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L05 (Lote 05; la «U3» de CD-L03-26)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l05
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, feature/selectivo-mezzanine, feature/plantillas-cabecera]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main, apilada sobre la rama del Lote 04 (merge 521b68db); se integra después de los Lotes 02, 03 y 04; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence]
consumes: [I-74-L04 (READY FOR OWNER VALIDATION, Candidato 958ca010; consumido desde su rama)]
extends: [Linked Properties — extension de I-74 Lote 04 (vínculos por elemento)]
introduces: [Sección de vínculos de una plantilla de la biblioteca]
discovery_ref: docs/initiatives/I-74-L05-plantillas-con-vinculos.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L05-plantillas-con-vinculos.md §7
decision_refs: [docs/automation/decisions/I-74-L05.md]
evidence_ref: docs/initiatives/I-74-L05-plantillas-con-vinculos.md §8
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

# I-74-L05 — Plantillas de la biblioteca con vínculos (ID22) — Lote 05

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L05.md). Decisión de arquitectura:
[ADR-0057](../adr/0057-plantillas-de-la-biblioteca-con-vinculos.md), **aceptado** por el Owner el 2026-12-13.

## 1. Objetivo

Hoy una plantilla del Selectivo guarda solo números (ADR-0043 D11, P24.9). El Owner decidió que guarde sus variables y fórmulas, con un ADR
nuevo, y que en un dibujo sin la variable entre con el número y avise (CD-L03-25). Este lote lo hace en la ventana RackCad, para todas las
medidas vinculables del Selectivo: las del rack, las de las familias de seguridad y las de cada elemento (Lotes 02 a 04).

## 2. Fuera

Otros sistemas (no tienen medidas vinculables); el editor clásico, que sigue guardando y abriendo solo números (ADR-0052); crear en el dibujo
la variable que falta (opción descartada por el Owner, CD-L03-03); las plantillas de cabecera (I-76); cambiar cómo se duplica o se inserta un
rack nuevo (Lote 03, CD-L03-O1).

## 3. Cómo funciona

1. **Guardar.** «Guardar en biblioteca…» del Selectivo escribe el diseño con los números en vigor, como hoy, y añade una sección de vínculos:
   cada medida vinculada con su fórmula escrita como se teclea, con los nombres de las variables (`=CLA * 3.5`). El archivo sigue en la línea `1.0`.
2. **Abrir.** Una plantilla del Selectivo abre como un rack nuevo: espera las variables del dibujo y sus medidas se pueden vincular desde el
   borrador. Cada fórmula guardada se vuelve a teclear en ese dibujo, con las mismas reglas que a mano:
   - si vale, la medida queda vinculada y toma el valor del dibujo; si cambia, lo dice («pasó de 42 a 44 in»);
   - si no vale (falta una variable, o su valor no cabe en la medida), queda con el número de la plantilla y dice cuál y por qué;
   - si con los valores del dibujo el rack incumple una regla (medio frente, parrillas), abre con todos sus números y dice por qué;
   - los vínculos entran como cambios sobre los números de la plantilla, como los de una copia: el borrador nace «Modificado» si trae alguno,
     «Duplicar» los conserva y «Descartar» vuelve a los números.
3. **Nada de la sección pasa al dibujo**: el rack insertado guarda sus vínculos en su sitio de siempre.
4. **Compatibilidad.** Una versión anterior y el editor clásico abren los números. Una plantilla antigua abre como hoy, sin vínculos.

## 4. Puntos que toca

`Systems/Selective/SelectiveLibraryExport` y `Persistence/SelectivePalletDesignDocument` (la sección), `VentanaRackCad/SelectiveDoorInsertion`
(abrir una plantilla con los vínculos de este dibujo), y en `RackCad.UI` el guardado y la apertura de la biblioteca y la semilla de los
borradores. El editor clásico no cambia.

## 5. Coordinación

`feature/selectivo-mezzanine` (I-75) toca `SelectivePalletDesignDocument`; `feature/plantillas-cabecera` (I-76) toca ese documento y la
apertura de los borradores: la unidad que integre después resuelve los cruces. Se integra después de los Lotes 02, 03 y 04, que esperan la
validación del Owner.

## 6. Pruebas

Ida y vuelta de la sección (referencia, fórmula, medida por elemento, sin vínculos); abrir en un dibujo con todas, con alguna y sin ninguna de
las variables, con otro valor y con una regla que deja de cumplirse; que nada de la sección llega al dibujo; que una versión que no la conoce
abre los números; plantillas antiguas; el guardado de la ventana y el clásico. Suites completas Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L05-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

**READY FOR OWNER VALIDATION** (2026-12-13). `FINAL_CANDIDATE_SHA` = `a1e4a08af281f3d78e4b2690a75830618d194d7e`. ADR-0057 **aceptado**
por el Owner el 2026-12-13 ([decisiones §5](../automation/decisions/I-74-L05.md)).

- **Entregado:** el §1 y el §3. «Guardar en biblioteca…» del Selectivo guarda cada vínculo con su fórmula escrita con nombres; al abrir la
  plantilla en la ventana, cada fórmula se vuelve a teclear en el dibujo, y lo que no vale entra con su número y se dice por qué. Nada de la
  sección llega al dibujo; el archivo sigue en la línea `1.0`.
- **Comprobado sobre ese SHA:** Core Full local 21.717 superadas, 0 fallos, 403 omitidas; CI 49168770969 correcto en sus cuatro trabajos (Core
  21.717 y UI Full 3.891 superadas, 0 fallos); en una copia limpia (`D:\i74-l05-ov`), solución en Release y Plugin en Debug sin advertencias CS,
  MSB, NU ni NETSDK (las 101 que quedan son de estilo de xUnit en pruebas anteriores al lote).
- **Pruebas del lote:** 21 de núcleo (`SelectiveTemplateFormulasTests`) y 7 de la ventana (`RackCadTemplateLinksTests`), una de ellas con los
  casos y los textos exactos de la guía; además, las pruebas de espera de borradores y de «Guardar en biblioteca…» cambian a lo nuevo.
- **Sensibilidad:** al quitar la captura y la apertura, las 5 pruebas de la ventana de entonces fallan; al quitar las correcciones 1 y 3 de la
  revisión, fallan sus dos pruebas.
- **Revisión única:** un revisor independiente sobre `df0a725d` encontró seis problemas, entre ellos una regresión; todos corregidos en
  `a5f78dcd`. Detalle en [decisiones §4](../automation/decisions/I-74-L05.md). CI detectó después que partir `PlanCopy` en dos ocultaba el
  aviso al guardián de código; `a1e4a08a` lo deja en un método.
- **Cambio de uso:** una plantilla con vínculos nace «Modificado», como una copia, y todo borrador del Selectivo que sale de la biblioteca espera
  a leer las variables del dibujo antes de abrirse.
- **Sin hacer:** nadie ha recorrido el lote en AutoCAD. La guía sale del código y de una prueba de la ventana con sus mismos textos.
- **Fuera de este lote:** la Owner Validation de los Lotes 02 a 05, y la integración, que va en ese orden.

### 8.1 Smoke de la sesión (2026-12-15)

Con los lotes siguientes parados en decisiones del Owner, la sesión recorrió la guía en su propio AutoCAD (sin otro AutoCAD abierto), con
el DLL del Lote 13 (`23359fa9`), que contiene este Candidato, en tres dibujos nuevos en pulgadas. **No es la Owner Validation.**

- **Los seis casos, bien.** El rack `P` con «Ancho» en `=TAR` y «Holgura horizontal» en `=HOL / 2` se guarda como «Plantilla L05» sin
  tocar el dibujo. Con `TAR` = 44 la plantilla abre como borrador nuevo y dice que «Ancho de tarima (8 celdas)» pasó de 42 a 44 in, con
  los dos vínculos. Insertada como `Q`, `TAR` = 46 redibuja las dos vistas y el BOM cuenta 12 largueros de 104 in. En otro dibujo con
  `TAR` = 40 se une a esa variable por su nombre; en uno sin `TAR` entra con 42 como número, lo dice, y «Ancho» se vincula a mano. Una
  plantilla del Selectivo guardada antes del lote abre como siempre y su holgura se vincula; el editor clásico abre «Plantilla L05» con
  42 y 4, sin vínculos.
- La plantilla de prueba se borró de la biblioteca al terminar. La guía no cambia.

El Candidato de este lote no cambia. La Owner Validation y la integración siguen sin autorizar.
