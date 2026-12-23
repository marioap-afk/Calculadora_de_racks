---
schema: rackcad-initiative/v2
id: I-91
title: Cotas configurables del mezzanine
type: feature
status: integrated
workflow: V2
conceptual_initiative: I-91
delivery_unit: I-91 (una unidad funcional)
archetype: FOUNDATION EVOLUTION
materiality: [M-02]
branch: feature/i91-cotas-mezzanine
base_branch: main
priority:
size: M
depends_on: [I-78-L05, I-89, I-90]
conflicts_with: [I-92]
hot_files: [docs/ROADMAP.md, docs/FEATURE-PARITY.md, docs/paridad/A.psv, docs/paridad/C.psv]
coordination_strategy: rama propia desde main 136e9edda. Solo archivos del mezzanine y sus pruebas; no toca el panel común, Picking, Viga, Marco ni el editor clásico. Con I-92 (Codex) comparte ROADMAP y la matriz de paridad; I-91 escribe las filas C (A.psv) y M10 (C.psv) del Mezzanine, e I-92 la fila V06. La fila de ROADMAP va junto a I-78-L05, lejos de la de I-92. La matriz se regenera desde los .psv al cierre. Antes de publicar el Candidato, comprobar con merge-tree contra la rama de I-92.
context_packs: [system-selective, ui-editors, persistence, autocad-plugin, delivery-validation]
consumes: [DimensionDetail, DimensionViewVisibility, DimensionViewPolicy (I-50, ADR-0035)]
extends: [MezzanineRack, MezzanineDocument, MezzanineViews, página Mezzanine de la ventana RackCad]
introduces: []
discovery_ref: docs/initiatives/I-91-cotas-mezzanine.md §3
freeze_ref: docs/initiatives/I-91-cotas-mezzanine.md §4
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-91-cotas-mezzanine.md §6
decision_refs: []
evidence_ref: docs/automation/evidence/I-91-evidence.md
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

# I-91 — Cotas configurables del mezzanine

## 1. Identidad

**INTEGRADO** el 2026-12-22, por orden del Owner («Sí, intégrala»), después de su Owner Validation («Funciona bien»). Candidato `3189ed3f8`; el merge `--no-ff` y su
CI están en el tag `integration/I-91`. Las pruebas, la CI, el DLL y la guía de validación están en la
[evidencia](../automation/evidence/I-91-evidence.md).

El Owner la ordenó el 2026-12-22, caso (d) de [WORKFLOW](../WORKFLOW.md) §2: «El Owner autoriza iniciar I-91, cotas configurables de
Mezzanine, hasta dejar un candidato listo para validar en AutoCAD. No integres en main.»

Es una iniciativa con una sola unidad, en el editor soportado, la ventana RackCad. El editor clásico no cambia (ADR-0052).

Proceso corto, como en I-78-L05: este documento hace de Discovery y de Freeze. Lleva pruebas automáticas, una revisión independiente al final
y la validación del Owner. Lo que el proceso corto omite se declara en la evidencia.

## 2. Objetivo

Que el usuario cambie las cotas del mezzanine desde su página, con los mismos niveles, palabras y controles de los sistemas que ya lo
permiten:

- nivel: Ninguna, Mínimo, Estándar y Detallado;
- casillas por familia de vista: frontal, cortes y laterales, y planta.

Estándar reproduce exactamente las cotas que el mezzanine dibuja hoy. Es el valor por defecto de un mezzanine nuevo y de uno guardado antes
de I-91.

## 3. Discovery

Fuentes:

- [paridad, frente A](../paridad/A.md): filas C01 a C12 y hallazgo B-3;
- [matriz](../FEATURE-PARITY.md): fila M10.

**Lo que hay en `main` 136e9edda.**

- Todas las cotas del mezzanine salen de `MezzanineViews` (`Sheet.Measure`). Las líneas se arman con los constructores del Selectivo con
  `Dimensions = None`, así que no ponen cotas propias.
- El juego es fijo, por vista:

  | Vista | Familia | Cotas de hoy |
  |---|---|---|
  | Planta general y planta de cada piso | Planta | fondo de cada rack y pasillo entre líneas, a la derecha; cada celda, el largo total; el ancho total, a la izquierda |
  | Planta de la línea | Planta | cada celda, el largo total y el fondo |
  | Corte por la celda | Lateral | fondo de cada rack y pasillo entre líneas, el ancho total; altura de cada piso sobre el anterior y la altura total |
  | Lateral de la línea | Lateral | el fondo; altura de cada piso sobre el anterior y la altura total |
  | Frontal de la línea, cada cara | Frontal | cada celda, el largo total; altura de cada piso sobre el anterior y la altura total |

- El escritor (`MezzanineWriter`) redibuja cada vista en su bloque y purga, después del commit, los bloques anónimos de las cotas anteriores.
  «Actualizar» reescribe todas las vistas con el mismo GUID.
- `MezzanineDocument` conserva los campos que no conoce del nivel superior (`ExtensionData`).
- El BOM (`MezzanineBom`) sale del diseño, no de las vistas (M10).
- El mezzanine no tiene variables: los campos de cotas no llevan vínculo (ADR-0068 queda fuera).

**Lo que se reutiliza.**

- `DimensionDetail`, `DimensionViewVisibility` y `DimensionViewPolicy` (`EffectiveDetail`, `Shows`, `With`).
- Las palabras de `SelectiveChoiceOffers.DimensionLevels`: Ninguna, Mínimo, Estándar, Detallado.
- Picking (I-79 L15, `501d7b359`, sin integrar) solo como referencia de interfaz: lista «Cotas» con una ayuda, y «Mostrar cotas en» por
  familia. No se depende de su rama.

## 4. Freeze

1. **Autoridad.** `MezzanineRack.Dimensions` (`DimensionDetail`, Estándar por defecto) y `MezzanineRack.DimensionViews`
   (`DimensionViewVisibility?`; `null` = todas las familias). Cada vista dibuja con
   `DimensionViewPolicy.EffectiveDetail(Dimensions, DimensionViews, familia)`. Familias:
   - Frontal: la frontal de cada cara de una línea;
   - Lateral: el corte por una celda y el lateral de una línea;
   - Planta: la planta general, la de cada piso y la de una línea.
2. **Persistencia.** Dos campos nuevos de `MezzanineDocument`, como en Picking:
   - `Dimensions`, el número de `DimensionDetail`, escrito solo si no es Estándar;
   - `DimensionViews`, el número tal cual, escrito solo si no es `null`.

   Al leer:
   - sin `Dimensions` es Estándar;
   - un valor que esta versión no conoce deja el documento sin leer, como el resto del documento;
   - `DimensionViews` se lee tal cual, sin máscara.

   Un mezzanine en Estándar y con todas las familias se guarda igual que antes de I-91, también si se desmarcó una casilla y se volvió
   a marcar: con las tres marcadas, `DimensionViews` vuelve a `null`. La versión sigue en 5.0: un build anterior conserva los
   campos como desconocidos y dibuja Estándar.
3. **Niveles.** Cada nivel incluye al anterior.

   | Nivel | Plantas | Cortes y laterales | Frontales |
   |---|---|---|---|
   | Ninguna | ninguna | ninguna | ninguna |
   | Mínimo | largo y ancho totales (planta de línea: largo total y fondo) | ancho total y altura total (lateral: fondo y altura total) | largo total y altura total |
   | Estándar | las de hoy, sin cambio | las de hoy | las de hoy |
   | Detallado | igual que Estándar | además, la elevación de cada piso desde el suelo, desde el Piso 2 | igual que en los cortes |

   - **Mínimo** pone las totales en la línea más cercana al dibujo, como el Selectivo.
   - **Detallado.** La elevación del Piso 1 ya es el primer tramo de la cadena, así que no se repite. Cada elevación va en su propia
     columna, más afuera que la altura total. Los textos «Piso N» se corren lo mismo.
4. **Dudas de diseño, sin implementar.** Quedan para el Owner, y Detallado no las agrega:
   - la elevación de los niveles de carga de los racks: cambia con el tipo de frente de cada celda en una frontal y de cada línea en un corte;
   - medidas de accesos, escaleras y aberturas;
   - separadores;
   - altura del barandal;
   - qué más acotar en las plantas en Detallado.
5. **Interfaz.** En la pestaña «Mezzanine», un bloque «Cotas»:
   - la lista «Cotas», con Ninguna, Mínimo, Estándar y Detallado, y su ayuda;
   - «Mostrar cotas en:», con tres casillas: Frontales, Cortes y laterales, y Plantas.

   Cambian la página como cualquier campo:
   - «Deshacer» los revierte;
   - «Actualizar» redibuja en su sitio todas las vistas del mezzanine;
   - «Insertar vista…» usa lo mismo en las vistas nuevas.

   La selección de vistas, «Solo las que faltan», «Todas las plantas» y los cortes iguales de I-90 no cambian.
6. **Invariantes y su prueba.**
   - Estándar reproduce exactamente la referencia escrita antes de cambiar código (`Golden/mezzanine-cotas-antes-de-I-91.txt`).
   - Ninguna no dibuja cotas. Mínimo es parte de Estándar, y Estándar de Detallado.
   - Una familia apagada no dibuja cotas, y las otras no cambian.
   - Pasar de Detallado a Ninguna y a Estándar da lo mismo que Estándar.
   - Un documento sin los campos se lee en Estándar y con todas las familias.
   - Las piezas, las figuras y el BOM, con su peso, no cambian con el nivel ni con las casillas.
7. **Owner Validation.** Ver §6.

## 5. Alcance y no-objetivos

**Dentro.**

- Las cotas que el mezzanine ya dibuja, repartidas por nivel y por familia.
- Su configuración guardada con el mezzanine.
- Su efecto en las vistas que ya están en el dibujo y en las que se inserten después.

**Fuera.**

- El panel común de vistas y los cortes equivalentes (I-92).
- Picking, Viga, Marco y el editor clásico.
- Medidas de ingeniería nuevas.
- Variables para estos campos (ADR-0068): el mezzanine aún no tiene variables.

## 6. Owner Validation

Requiere AutoCAD, porque solo se juzga el dibujo (C09). El Owner la hace con el DLL del Candidato y la guía de la evidencia.

| Clave | Qué se comprueba en AutoCAD |
|---|---|
| C01, C12 | Un mezzanine nuevo y uno dibujado antes de I-91 abren en Estándar con las tres casillas marcadas, y sus cotas no cambian. |
| C02 a C04 | Estándar → Ninguna → Detallado → Estándar con «Actualizar»: sin cotas sobrantes ni repetidas, y las mismas de antes al volver. |
| C05 a C07 | Cada casilla apaga solo su familia: frontales, cortes y laterales, o plantas. |
| C08 | El nivel es de todo el mezzanine; las casillas, por familia; no hay control por vista. |
| C09 | Textos y solapes en Detallado con dos o más pisos. |
| C10 | Una vista ya colocada cambia en su sitio, y una insertada después sale con el ajuste. |
| C11 | Guardar, cerrar, reabrir y `RACKDUPLICAR` conservan el ajuste; `U` y `REDO` lo deshacen y rehacen. |
| M10 | El BOM no cambia con las cotas. |

## 7. Evidencia

- [Evidencia](../automation/evidence/I-91-evidence.md) del Candidato `3189ed3f8`.
- Tag esperado: `integration/I-91`.
