---
schema: rackcad-initiative/v2
id: I-74-L07
title: Ampliación del sistema paramétrico — Lote 07, variables de lista para las elecciones de lista (Selectivo)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L07 (Lote 07; las elecciones de CD-L03-02)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l07
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, feature/selectivo-mezzanine, feature/plantillas-cabecera]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main, apilada sobre la rama del Lote 06 (merge fb009202); se integra después de los Lotes 02 a 06; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence]
consumes: [I-74-L06 (READY FOR OWNER VALIDATION, Candidato 137f4ca6; consumido desde su rama, punta 885ed923)]
extends: [Linked Properties — extensión de I-74 Lotes 04 a 06; Project Variables — tipos nuevos]
introduces: [Tipos de variable de proyecto de lista, uno por lista; dominio de lista de una propiedad vinculable]
discovery_ref: docs/initiatives/I-74-L07-elecciones-de-lista.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L07-elecciones-de-lista.md §7
decision_refs: [docs/automation/decisions/I-74-L07.md]
evidence_ref: docs/initiatives/I-74-L07-elecciones-de-lista.md §8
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

# I-74-L07 — Variables de lista para las elecciones de lista (ID22) — Lote 07

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L07.md). Decisión de arquitectura:
[ADR-0059](../adr/0059-variables-de-lista.md), **aceptado** por el Owner el 2026-12-14.

## 1. Objetivo

Hoy una variable de proyecto es una longitud o un Sí/No, y los campos que se eligen de una lista (el larguero, el poste, la variante de una
familia de seguridad…) no se pueden vincular. El Owner pidió seguir con las elecciones de lista. Este lote añade **variables de lista**: cada
una pertenece a una lista (por ejemplo «Larguero») y vale una de sus opciones. Ocho elecciones del Selectivo en la ventana RackCad se vinculan
a una variable de su misma lista por su nombre (`=LARGUERO_A`), sin condiciones, como un sí/no del Lote 06:

| # | Elección | Dónde vive | Lista de la variable |
|---|---|---|---|
| 1 | Larguero | celda (la pestaña «Rack» escribe todas) | Larguero: los largueros del catálogo |
| 2 | Poste | rack | Poste: los postes del catálogo |
| 3 | Cotas | rack | Cotas: Ninguna, Mínimo, Estándar, Detallado |
| 4 | Variante del tope | familia tope | Variante de tope: las del catálogo de seguridad |
| 5 | Variante de la parrilla | familia parrilla | Variante de parrilla |
| 6 | Variante de la bota | familia bota | Variante de bota |
| 7 | Variante del protector lateral | familia protector lateral | Variante de protector lateral |
| 8 | Variante del desviador | familia desviador | Variante de desviador |

## 2. Fuera

Condiciones y fórmulas en una elección. El tipo de cabecera (formada o estructural: cambia el poste, el peralte del poste y puede volver a
proponer los largueros). El peralte del larguero (es un número cuya lista depende del larguero de cada celda: pide una regla propia). El
estilo de cota (su lista es la de cada dibujo, no la del catálogo). Los lados (el general de la bota, el del desviador y los de cada poste:
su sentido depende de los fondos de cada rack). «Dónde va el tope» y «Contra qué fondo» (se guardan como varios campos a la vez), el tramo
que «Se calcula» y las elecciones del editor de una cabecera. Quitar una familia desde una variable: la variable no tiene «Sin variante».
Los conteos, «Mostrar cotas en», los tramos y los demás campos que el Lote 06 dejó fuera. Otros sistemas. El editor clásico (ADR-0052).

## 3. Cómo funciona

1. **Tipos de variable nuevos, uno por lista.** En «Variables», «Nueva variable de lista» pide primero la lista y crea la variable con su
   primera opción; su valor se elige en una lista desplegable con las opciones de esa lista. Una variable de lista no tiene fórmula, no entra
   en la fórmula de una longitud y solo se vincula a una elección de su misma lista. Su lista no cambia después de crearla.
2. **Vincular una elección.** Cada elección del §1 conserva su lista desplegable, que sigue cambiando el valor como hoy, y gana a su lado un
   campo para vincularla a una variable de su lista (`=NOMBRE`), con la misma lista de variables, el mismo «En vigor» y el mismo
   «Desvincular» que una medida. Vinculada, la lista desplegable muestra el valor de la variable y no se cambia a mano. Solo se admite el
   nombre de una variable de la misma lista: cualquier otra fórmula, otro tipo de variable u otra lista se rechaza y dice por qué.
3. **Las mismas reglas que una medida y un sí/no** (ADR-0055 a ADR-0058): se vincula desde el borrador y desde un rack ya dibujado; cada
   celda guarda su propio vínculo de larguero; un campo con elementos distintos dice «Varía»; al cambiar la variable, los racks que la usan
   se vuelven a dibujar; «Variables» dice qué racks la usan; una plantilla de la biblioteca guarda el vínculo por su nombre.
4. **Lo que hace cada valor al escribirse, igual que a mano.** Un larguero cuyo peralte no admite el larguero nuevo pasa al primer peralte
   que admite, como en la lista de la celda. El poste se vincula **solo en un rack de cabecera formada**, como su peralte (ADR-0057): en una
   cabecera estructural del poste sale el peralte, así que su campo queda de solo lectura, pasar a estructural con el poste vinculado se
   rehúsa («Desvincula primero el poste») y un poste que no es de los formados del catálogo no se escribe. Una variante solo cambia la
   variante de una familia que el rack ya tiene, y conserva sus medidas y sus postes; un tope que no va en los postes del rack no se
   escribe. Lo que no se escribe se rehúsa y dice por qué, como una medida fuera de su dominio.
5. **Compatibilidad.** El formato del rack no cambia: una versión anterior rechaza, sin dañarlo, un rack con una elección vinculada, como ya
   rechaza un vínculo que no conoce. El registro de variables gana un tipo por lista y guarda el valor como el texto de la opción: **una
   versión anterior no lee las variables de un dibujo que tenga una variable de lista** (un tipo que no conoce es un error, por diseño). El
   editor clásico no crea variables de lista ni vincula elecciones; las enseña con su valor y no las cambia.

## 4. Puntos que toca

`ProjectVariables/VariableType`, `ProjectVariablesBatch`, `ProjectVariableMutationPreflight`, `MutationPlan`, `UsableProjectVariablesRegistry`
y `Persistence/ProjectVariablesDocument` y `ProjectVariablesStore` (los tipos de lista y su valor de texto); `ProjectVariables/LinkedPropertyDomains`,
`SelectiveLinkedProperties`, `LinkedPropertyEditSession` y `LinkedPropertyExpressionAuthoring` (el dominio de lista y solo referencia);
`VentanaRackCad/SelectiveDraftEditor` (las elecciones como filas). En `RackCad.UI`, la página «Variables», el campo vinculable junto a una
lista desplegable, el editor del Selectivo, el panel de seguridad y la ventana clásica de variables.

## 5. Coordinación

`feature/selectivo-mezzanine` (I-75) y `feature/plantillas-cabecera` (I-76) tocan el documento del Selectivo y el editor: la unidad que
integre después resuelve los cruces. Se integra después de los Lotes 02 a 06, que esperan la validación del Owner.

## 6. Pruebas

Los tipos nuevos (crear, guardar, leer, rechazar un valor que no es de su lista, no entrar en fórmulas de longitudes); cada elección del §1
vinculada, cambiada por la variable y desvinculada, desde el borrador y desde un rack dibujado; lo que hace cada valor al escribirse (§3.4);
elementos que varían; solo referencia y misma lista; plantillas; que una versión que no conoce el tipo no daña el registro; el clásico.
Suites completas Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L07-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

**READY FOR OWNER VALIDATION** (2026-12-14). `FINAL_CANDIDATE_SHA` = `8d72cc7722dd695fb22e111f00ae28bda046a254`. ADR-0059 **aceptado**
por el Owner el 2026-12-14 ([decisiones §8](../automation/decisions/I-74-L07.md)).

- **Entregado:** el §1 y el §3. «Variables» crea una variable de lista con «Nueva variable de lista ▾», que pide la lista; su valor se
  elige entre las opciones de esa lista. Cada una de las ocho elecciones conserva su lista y gana a su lado el campo «Variable de lista»,
  que solo admite `=NOMBRE` de una variable de su lista. Vinculada, la lista muestra la opción de la variable y queda gris. El formato del
  rack no cambia. El registro guarda el texto de la opción, nunca un número.
- **Comprobado sobre ese SHA:** Core Full local 21.813 superadas, 0 fallos, 403 omitidas; UI Full local 3.916 superadas, 0 fallos, 48
  omitidas; CI 49251116358 correcto en sus cuatro trabajos (Core 21.813 y UI Full 3.916 superadas, 0 fallos). En una copia limpia
  (`D:\i74-l07-ov`), solución en Release y Plugin en Debug sin advertencias CS, MSB, NU ni NETSDK.
  SHA-256 del DLL: `999CF60149F1DE433EC09A9B95012CBDAFD9C1751330BB2973EEA5E5DA5DF7B3`.
- **Pruebas del lote:** 51 de núcleo (`LinkedChoiceTests`) y 13 de la ventana (`SelectiveChoiceLinksTests` y una del aviso de reparar de la
  ventana clásica). Los censos del catálogo, de la seguridad y de la ventana se amplían a las ocho filas nuevas.
- **Sensibilidad:** al quitar las correcciones de la revisión 1, 2 y 4, fallan 3 pruebas del núcleo y 1 de la ventana. Al quitar las de la
  re-revisión A, B y D, fallan sus 3 pruebas del núcleo.
- **Revisión única:** un revisor independiente sobre `d2834055` dio NO APTO, con un fallo bloqueante (el peralte de una celda con el
  larguero vinculado se perdía al guardar), uno mayor (cambiar el tipo de cabecera reescribía un larguero gobernado) y cinco menores. Se
  corrigieron en `a76e0aa1`. Su re-revisión cerró los siete y encontró cuatro más: el peralte al desvincular y al reparar, que el BOM total
  juzgaba un rack estructural por el larguero de antes, el número de una opción en el aviso de reparar de la ventana clásica y un motivo
  que no decía cómo salir. Se corrigieron en `47381ff3`. Su verificación dio APTO, con un menor que ya estaba (las opciones de «Cotas»
  se decían en inglés en tres avisos), corregido en `8d72cc77`. Detalle en
  [decisiones §5, §6 y §7](../automation/decisions/I-74-L07.md).
- **Cambio de uso:** la comprobación del BOM total (RACKBOMTOTAL y la página del BOM) juzga un Selectivo con sus variables, como se dibuja.
  El editor clásico enseña una variable de lista con su opción, pero no la crea ni la cambia.
- **Sin hacer:** nadie ha recorrido el lote en AutoCAD. La guía sale del código y de las pruebas, con sus mismos textos
  ([guía](../automation/evidence/I-74-L07-ov-guide.md)).
- **Fuera de este lote:** lo del §2; la Owner Validation de los Lotes 02 a 07 y la integración, que va en ese orden.

### 8.1 Smoke de la sesión (2026-12-15)

Con los lotes siguientes parados en decisiones del Owner, la sesión recorrió la guía en su propio AutoCAD (sin otro AutoCAD abierto), con
el DLL del Lote 13 (`0fd4880e`), que contiene este Candidato, en un dibujo nuevo en pulgadas. **No es la Owner Validation.**

- **Seis casos bien.** `COT` (Detallado) y `LAR` (el larguero con ángulo) se crean, y «=COT + 1» se rehúsa porque una variable de lista
  no entra en una fórmula. «Cotas» vinculada a `COT` se pone gris y el rack sale con las cotas de `COT`; `COT` = Mínimo lo redibuja con
  menos cotas. El larguero de F1 · N2 vinculado a `LAR` se pone gris, solo esa celda lo lleva en la frontal y el BOM lo cuenta (× 2). La
  variante de los topes vinculada a `TOP` (la segunda) se pone gris; la planta dibuja ese tope y el BOM lo cuenta. El campo de «Cotas»
  rehúsa «Mínimo», «=COT + 0» y `=LAR` con los textos de la guía, y Esc lo devuelve. La ventana clásica enseña `COT` sin cambiarla.
- **OV-05 falló: «Poste» no tenía su campo de variable en la ventana.** Con `POS` en el dibujo, debajo de «Poste» no salía el campo. El
  campo existía (la prueba de este lote lo busca en la lista de «Lo esencial»), pero los grupos de la ventana tomaban solo el primer
  elemento de cada clave, y el campo del poste lleva la de su lista. **Corregido en el Lote 13 (`d43bb05f`)**, con una prueba nueva;
  con el DLL del Lote 13 (`23359fa9`) el caso pasa en AutoCAD: el campo sale, `=POS` pone gris la lista y «Estructural» se
  rehúsa con «… Desvincula primero el poste.».
- **El tipo de una variable no salía en la ventana.** El ADR-0059 dice que la ventana llama al tipo «Lista: Cotas», «Lista: Larguero»…;
  ninguna parte de «Variables» lo enseñaba. **Corregido en el Lote 13 (`23359fa9`)**: el panel de la variable elegida dice su tipo.
- **Guía precisada.** OV-01 ya no pide ver el tipo con el DLL de este lote. OV-02: un rack nuevo nace con «Cotas» en «Ninguna», no
  «Estándar». OV-05: con el DLL de este lote el campo no sale; el caso se hace con el del Lote 13. OV-06: el campo de la variante sale al
  elegir una variante en la tarjeta «Topes».
- **Observación, sin arreglo:** en la automatización de la interfaz (lo que lee un lector de pantalla) las opciones de la lista «Opción»
  de una variable de lista se llaman «ChoiceOption { Text = …, Label = … }»; en pantalla se ven bien.

El Candidato de este lote no cambia: los dos arreglos van en el Lote 13, que lo contiene. La Owner Validation y la integración siguen sin
autorizar.
