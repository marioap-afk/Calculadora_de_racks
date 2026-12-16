---
schema: rackcad-initiative/v2
id: I-74-L13
title: Ampliación del sistema paramétrico — Lote 13, el peralte del larguero de cada celda del Selectivo
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L13 (Lote 13; el peralte del larguero de la celda del Selectivo)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l13
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10, I-74-L11, I-74-L12]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, architecture/ampliacion-sistema-parametrico-l09, architecture/ampliacion-sistema-parametrico-l10, architecture/ampliacion-sistema-parametrico-l11, architecture/ampliacion-sistema-parametrico-l12, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main 9bddb466 (con I-75 e I-76), apilada sobre la rama del Lote 12 (merges c5e999b9 y c43d1093); se integra después de los Lotes 02 a 12; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence]
consumes: [I-74-L12 (READY FOR OWNER VALIDATION, Candidato 96156425; consumido desde su rama)]
extends: [Linked Properties — extensión de I-74 Lotes 04 a 12]
introduces: [Fila del peralte del larguero de la celda, de longitud]
discovery_ref: docs/initiatives/I-74-L13-peralte-del-larguero.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L13-peralte-del-larguero.md §7
decision_refs: [docs/automation/decisions/I-74-L13.md]
evidence_ref: docs/initiatives/I-74-L13-peralte-del-larguero.md §8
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

# I-74-L13 — El peralte del larguero de la celda del Selectivo (ID22) — Lote 13

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L13.md). Sin ADR nuevo: es otra medida de un elemento
(ADR-0055, ADR-0056), en el lugar de la celda, con la regla de la lista a mano (ADR-0059).

## 1. Objetivo

El Owner ordenó que nada quede sin variable y seguir lote tras lote. Este lote vincula el peralte del larguero de cada celda en la ventana
RackCad:

| # | Campo | Dónde vive | Qué admite |
|---|---|---|---|
| 1 | Peralte del larguero de una celda («Celda» › «Peralte del larguero» › «Variable del peralte») | la celda (fondo, frente y nivel) | una variable de longitud |
| 2 | Peralte del larguero de todo el rack («Rack» › «Peralte del larguero» › «Variable del peralte») | todas las celdas con larguero | una variable de longitud |

## 2. Fuera

El tipo de cabecera, el estilo de cota, los lados, «Dónde va el tope», «Contra qué fondo», el desviador, las botas y el protector lateral
por poste, los textos, condiciones, otros sistemas y el editor clásico (ADR-0052).

## 3. Cómo funciona

1. **La variable.** Una variable de longitud, en pulgadas. Su valor es el peralte del larguero de esa celda.
2. **En la ventana.** Debajo de la lista «Peralte del larguero» sale su campo «Variable del peralte», en la celda y en el rack. Mientras la
   variable lo gobierna, la lista dice lo que dice la variable y no se cambia a mano. En N1 sobre el piso no hay larguero, ni variable.
3. **Tiene que casar, como a mano.** El larguero de la celda tiene que admitir ese peralte en el catálogo, y su larguero trasero propio
   también. Lo que no casa se rehúsa, con el motivo: al vincularlo, al cambiar su variable, y al cambiar el larguero de la celda, a mano o
   por su variable en la ventana.
4. **La lista «Larguero» lo respeta.** Mientras una variable gobierna el peralte, la lista del larguero solo cambia a uno que lo admite, y
   el peralte se queda.
5. **Lo que se quita se lleva sus vínculos.** Una celda que se va, porque su frente pierde niveles, se lleva el vínculo de su peralte.
6. **Compatibilidad.** El formato del rack no cambia: una versión anterior rechaza, sin dañarlo, un rack con este campo vinculado. El
   registro de variables no cambia. El editor clásico no vincula este campo.

## 4. Puntos que toca

`ProjectVariables/SelectiveLinkedProperties` y `SelectiveLinkedValues` (la fila y la regla de casar); `Systems/Selective/SelectiveEffectiveDesignResolver`
(la regla, con todos los valores dentro); `VentanaRackCad/SelectiveDraftEditor` (leer y escribir, las listas a mano). En `RackCad.UI`, el
grupo del larguero de la celda y del rack.

## 5. Coordinación

Base: `main` `9bddb466`. La rama apila el Lote 12 sin conflictos. Se integra después de los Lotes 02 a 12, que esperan la validación del
Owner. El arreglo del Push Back (`fix/push-back-dos-de-fondo`) no está en esta rama.

## 6. Pruebas

El campo vinculado, cambiado por la variable y desvinculado, desde el borrador y desde un rack dibujado; uno que el larguero no admite,
por la variable y en la ventana; uno que el trasero no admite; un larguero de otra variable juzgado con el peralte; la lista «Larguero» a
mano con el peralte vinculado; la lista del peralte bloqueada; una celda que se va con su vínculo; la reparación de un vínculo roto; el
tipo de cabecera con un peralte vinculado; un trasero sin la ménsula del delantero; la ventana. Suites completas Core y UI, y CI en
Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L13-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

### 8.1 Programado (2026-12-15)

Los dos campos del §1 se vinculan en la ventana RackCad, como dice el §3:

- **El peralte del larguero de cada celda, y el de todo el rack**, se vincula debajo de su lista «Peralte del larguero», con una variable
  de longitud. En N1 sobre el piso no hay campo.
- **La variable manda**: la lista dice lo que dice la variable y no se cambia a mano.
- **Tiene que casar, como a mano**: el larguero de la celda y su trasero propio tienen que admitirlo en el catálogo; lo que no casa se
  rehúsa con el motivo, al vincularlo, al cambiar su variable y al cambiar el larguero, a mano o por su variable en la ventana.
- **Lo que se quita se lleva sus vínculos**: una celda que se va se lleva el vínculo de su peralte.

Lo que se decidió al programar y al probar está en las secciones 4 y 5 de las [decisiones](../automation/decisions/I-74-L13.md); lo que
queda del Selectivo sin variable, y por qué pide una decisión del Owner, en su sección 6.

### 8.2 Revisión independiente (2026-12-15)

La revisión del cambio, antes del commit, encontró cuatro puntos: la reparación de un vínculo roto no miraba el peralte; el peralte
culpaba al trasero por la ménsula; el tipo de cabecera podía cambiar un peralte vinculado con otro catálogo; y un aviso nombraba un peralte
que nadie eligió. Están corregidos y probados; queda una limitación al reparar, como en los Lotes 07 y 12. El detalle, en la sección 5 de
las [decisiones](../automation/decisions/I-74-L13.md).

### 8.3 Candidato (2026-12-15)

**READY FOR OWNER VALIDATION.** Candidato `70e214b032fa16eb896bf73cf705e95cf0fd8d72`.

| Comprobación sobre el Candidato | Resultado |
|---|---|
| Núcleo completo (sin Legacy) | 22060 correctas, 0 fallos, 403 omitidas |
| Ventana completa, desde su proyecto | 3997 correctas, 0 fallos, 48 omitidas |
| Solución en Release, sin avisos del compilador | 0 avisos, 0 errores |
| CI del Candidato | run 49503913555, correcta en los 4 trabajos |

Las tres corrieron sobre el código del Candidato, con los arreglos de la revisión. La CI corrió sobre el Candidato exacto.

Copia limpia para la validación: `D:\i74-l13-ov` (el Candidato, sin cambios), con su DLL Debug de SHA-256
`CBD72FAA94B72BFE9B392AF7298E792FF3BFF6383335BB17C7A560012234CB42`. Guía: [I-74-L13-ov-guide.md](../automation/evidence/I-74-L13-ov-guide.md).
La sesión no recorrió la guía en AutoCAD. La Owner Validation y la integración siguen sin autorizar.

### 8.4 Smoke de la sesión y Candidato nuevo (2026-12-15)

Con los lotes siguientes parados en decisiones del Owner, la sesión recorrió la guía en su propio AutoCAD (sin otro AutoCAD abierto), con el
DLL de `70e214b0`, en un dibujo nuevo en pulgadas. **No es la Owner Validation.**

- **Siete casos bien.** El peralte vinculado se dibuja solo en su celda (5.5 in y, al poner `PERALTE` = 6, 6 in); su lista queda en gris;
  los peraltes y los largueros que no casan se rehúsan con el motivo.
- **Un fallo de pantalla en OV-05.** Al elegir en «Larguero» uno que no admite el peralte vinculado, el aviso salía bien y no se aplicaba
  nada, pero la lista seguía mostrando el larguero rehusado hasta volver a elegir la celda. Causa: un cambio rehusado no reconstruye los
  campos, y la lista no volvía a su valor. **Corregido en `af2ec5e4`**: una lista que rehúsa la elección vuelve al valor que mostraba, con
  el motivo; vale para todas las listas del editor Selectivo. Prueba nueva en `SelectiveBeamPeralteLinksTests`, con sensibilidad (sin el
  arreglo falla; con la fuente repuesta y recompilada, 4/4). Comprobado después en AutoCAD con el DLL nuevo.
- **Guía precisada.** OV-02: tras «Insertar» el editor se cierra solo. OV-05: la lista vuelve al de antes. OV-07: un cambio de variable
  que no casa apaga «Actualizar» con «Hay 1 valor no válido.», y el motivo sale con «Comprobar».
- **Observación, no corregida:** los avisos nombran el larguero por su id del catálogo («LARGUERO_TUBO_1_9_3_REMACHES»), no por el nombre
  de la lista.

**Candidato nuevo: `af2ec5e441e7406e17d50ede4e24ef7c340a7117`** (sustituye a `70e214b0`).

| Comprobación sobre el Candidato nuevo | Resultado |
|---|---|
| Ventana completa, desde su proyecto | 3998 correctas, 0 fallos, 48 omitidas |
| Solución en Release | 0 errores |
| CI del Candidato | run 49511648370, correcta en los 4 trabajos |

El cambio es solo de la ventana; el núcleo lo corrió la CI. Copia limpia `D:\i74-l13-ov`, ahora en `af2ec5e4`, con su DLL Debug de
SHA-256 `DD42D4F3B4CC4DC527F893C1AB770FD84AFBACD58528E67BE765AEC314D1DDED`. La guía lleva el Candidato y el SHA-256 nuevos. La Owner
Validation y la integración siguen sin autorizar.

### 8.5 Smoke de los Lotes 06, 07 y 09 a 11, y Candidato nuevo (2026-12-15)

La sesión recorrió en su AutoCAD las guías de los Lotes 11, 10 y 09 con el DLL de `af2ec5e4`, y las de los Lotes 06 y 07 con el de
`0fd4880e` (contratos de esos lotes, §8). Salieron tres fallos de la ventana, de antes de este lote, y se corrigieron aquí:

- **«Comprobar» no veía lo que «Actualizar» rehúsa** (smoke del Lote 10, OV-05). En «Variables», con `TRAMO` = 300, «Actualizar»
  rehusaba el cambio porque el medio frente de F2 dejaría de caber, y «Comprobar» decía «Comprobado: sin errores. «Actualizar» escribirá
  1 cambio y redibujará 1 rack.». La medida de los racks en alcance (medios frentes y ancho de la parrilla, del Lote 02 y siguientes) solo
  corría al escribir. **Corregido en `0fd4880e`**: «Comprobar» hace la misma pregunta que el plugin antes de escribir, sobre lo último
  leído, y da el motivo: «Comprobado: «Actualizar» no lo escribiría. El rack … no admite el cambio de variables: …». No escribe nada;
  «Actualizar» sigue encendido y el plugin vuelve a preguntar sobre su relectura. Prueba nueva en `SelectiveSegmentLinksTests`.
- **«Poste» no tenía su campo de variable en la ventana** (smoke del Lote 07, OV-05). Con una variable de postes en el dibujo, debajo de
  «Poste» no salía el campo. El campo existía (la prueba del Lote 07 lo busca en la lista de «Lo esencial»), pero los grupos de la ventana
  tomaban solo el primer elemento de cada clave, y el campo del poste lleva la de su lista. **Corregido en `d43bb05f`**: cada clave toma
  todos sus elementos, en su orden. De paso, los campos de la variable del larguero de todo el rack (Lote 07) y de su peralte (este lote)
  van en «Larguero y holguras», junto a su lista, y no en «Otras medidas». Prueba nueva en `SelectiveChoiceLinksTests`. Una prueba de la
  ventana que contaba 4 campos vinculables en «Lo esencial» cuenta 5: el quinto es el del poste (la CI de `d43bb05f`, run 49529301970,
  falló solo en ella; corregida en el commit siguiente).
- **El tipo de una variable no salía** (smoke del Lote 07, OV-01). El ADR-0059 dice que la ventana llama al tipo «Lista: Cotas», «Lista:
  Larguero»…; ninguna parte de «Variables» lo enseñaba. **Corregido en `23359fa9`**: el panel de la variable elegida dice su tipo bajo el
  nombre («Longitud», «Número», «Sí/No» o «Lista: …»).

Las pruebas nuevas de los dos primeros fallan sin su arreglo y pasan con la fuente repuesta y recompilada. Con el DLL de `23359fa9`, en un
AutoCAD nuevo de la sesión: «Poste» sale con su campo, `=POS` pone gris la lista y «Estructural» se rehúsa con «… Desvincula primero el
poste.»; «Variables» dice «Lista: Poste»; y con `TRAMO` = 300 «Comprobar» dice «Comprobado: «Actualizar» no lo escribiría. …» y
«Actualizar» rehúsa con el mismo motivo, sin cambiar el dibujo.

**Candidato nuevo: `23359fa9adf114ed809b100c0887cc421f59afd9`** (sustituye a `af2ec5e4`; `0fd4880e` y `d43bb05f` fueron pasos
intermedios).

| Comprobación sobre el Candidato nuevo | Resultado |
|---|---|
| Ventana completa, desde su proyecto | 4.000 superadas, 0 fallos, 48 omitidas |
| Solución en Release | 0 errores; solo los avisos del analizador de xUnit de siempre |
| CI del Candidato | run 49531678329, correcta |
| AutoCAD de la sesión, con su DLL | los tres arreglos, bien |

El cambio es solo de la ventana; el núcleo lo corre la CI. Copia limpia `D:\i74-l13-ov`, ahora en `23359fa9`, con su DLL Debug de
SHA-256 `14F0D6AF8AB5C48C21FB4B9B791768C0C73A5FA310350AB91E1BC9218347F855`. La guía lleva el Candidato y el SHA-256 nuevos. La Owner
Validation y la integración siguen sin autorizar.

### 8.6 Cruce con las plantillas de I-76, y Candidato nuevo (2026-12-15)

El Owner preguntó si los lotes contemplaban los cambios de I-76, ya en `main`. La rama los tiene desde el merge del Lote 09 y no se perdió
código. Pero ninguna prueba usaba a la vez una plantilla de frente o de nivel y un campo vinculado, y al hacerlo salieron fallos que la
CI verde no veía. Corregidos aquí:

| Fallo | Ahora |
|---|---|
| Un campo del editor, a mano o vinculado, cambiaba lo que da una plantilla, y el frente la perdía sin aviso | Esas celdas y frentes se quedan fuera y la ventana lo dice, como en las demás ediciones de la matriz; si no queda ninguno, se rehúsa |
| Un cambio de variable hacía lo mismo al actualizar | Se rehúsa y nombra el rack, el frente o la celda y la plantilla; «Comprobar» también lo dice |
| Una variable que decía otra cosa que la plantilla sobre un tope o una parrilla dejaba escrito un rack que el editor ya no abría | Se rehúsa (ADR-0062 §5: conviven mientras dicen lo mismo) |
| Una variable de «Larguero a piso» podía llevar al mismo larguero dos plantillas de nivel, de fondos distintos, con topes contrarios; el rack tampoco abría | Se rehúsa. Un rack que ya estaba así puede volver atrás con su variable |
| Al mover una variable el larguero a piso de un frente, el tope y la parrilla de sus plantillas se quedaban donde estaban | Van con sus largueros |
| Desvincular o reparar ese «Larguero a piso» cambiaba los topes del dibujo y del BOM | Queda escrito lo que dan las plantillas de ese frente |

Las copias y los diseños de la biblioteca siguen la misma regla. La regla vive en `SelectiveTemplateLinkGuard`. Cada fallo se confirmó
con una prueba antes de corregirlo. El cuarto y el sexto los encontró una revisión independiente de `de79fcfd`. Las pruebas son 25, en
`SelectiveTemplateAndLinkTests`.

**Queda como estaba**, también a mano y en `main`: al quitar o poner el larguero a piso de un frente, una marca «sin tope» que ya estaba
guardada se queda en su larguero aunque el nivel de la plantilla sea otro.

**Candidato nuevo: `cf0a333c97dc6720b8a469992172fe60df7d7300`** (sustituye a `23359fa9`; `de79fcfd` fue un paso intermedio).

| Comprobación | Resultado |
|---|---|
| CI del Candidato (núcleo y ventana completos, ventana y plugin compilados) | run 49642888202, correcta |
| Núcleo completo en local, sobre `de79fcfd` | 22.079 superadas, 0 fallos, 403 omitidas |
| AutoCAD | sin recorrer: el Owner pidió el DLL sin smoke |

Copia limpia `D:\i74-l13-ov`, ahora en `cf0a333c`, con su DLL Debug de SHA-256
`964489121DDD8CF70A5992B5713B85AB807BF9F5E21F946B1264E596B020BFB9`. El Owner recibió un DLL combinado, local, con este
Candidato y la rama `fix/push-back-dos-de-fondo`. La Owner Validation y la integración siguen sin autorizar.
