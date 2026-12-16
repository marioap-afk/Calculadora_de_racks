---
schema: rackcad-initiative/v2
id: I-74-L08
title: Ampliación del sistema paramétrico — Lote 08, variables de número para los números y conteos del Selectivo
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L08 (Lote 08; los numéricos y conteos de CD-L03-02)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l08
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, feature/selectivo-mezzanine, feature/plantillas-cabecera]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main, apilada sobre la rama del Lote 07 (merge c1fb298c); se integra después de los Lotes 02 a 07; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence]
consumes: [I-74-L07 (READY FOR OWNER VALIDATION, Candidato 8d72cc77; consumido desde su rama, punta 870bf658)]
extends: [Linked Properties — extensión de I-74 Lotes 04 a 07; Project Variables — tipo nuevo]
introduces: [Tipo de variable de proyecto de número; conteos vinculables que cambian la estructura del Selectivo]
discovery_ref: docs/initiatives/I-74-L08-numeros-y-conteos.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-74-L08-numeros-y-conteos.md §7
decision_refs: [docs/automation/decisions/I-74-L08.md]
evidence_ref: docs/initiatives/I-74-L08-numeros-y-conteos.md §8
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

# I-74-L08 — Variables de número para los números y conteos del Selectivo (ID22) — Lote 08

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una sola revisión al final y la validación del
Owner. Decisiones y literal de la orden: [decisiones](../automation/decisions/I-74-L08.md). Decisión de arquitectura:
[ADR-0060](../adr/0060-variables-de-numero-y-conteos.md), **aceptado** por el Owner el 2026-12-14.

## 1. Objetivo

El Owner ordenó que nada quede sin variable. Al Selectivo le quedan sus números sin unidad y sus conteos, que hoy no se pueden vincular.
Este lote añade **variables de número** (un número sin unidad, que puede ser una fórmula) y vincula a ellas seis campos del Selectivo en la
ventana RackCad:

| # | Campo | Dónde vive | Qué admite |
|---|---|---|---|
| 1 | Escala de texto | rack | un número mayor que cero |
| 2 | Tarimas por nivel | celda (la pestaña «Rack» escribe todas) | un entero mayor o igual que 1 |
| 3 | Cantidad de parrillas por nivel | familia parrilla | un entero mayor o igual que 1 (vacía = las que quepan, solo a mano) |
| 4 | Fondos | rack | un entero de 1 a 4 |
| 5 | Frentes | fondo («Frentes» de la pestaña «Rack» escribe todos; «Fondo N: frentes», uno) | un entero mayor o igual que 1 |
| 6 | Niveles | frente («Niveles» de la pestaña «Rack» escribe todos; el de la matriz, los elegidos) | un entero mayor o igual que 1 |

Los tres últimos son **conteos**: cambian la forma del rack.

## 2. Fuera

«Todos los postes: Peralte», que no guarda un valor: pone el peralte del rack, que ya se vincula en «Lo esencial». Los tramos del medio
frente (su longitud, «Con largueros» y «Se calcula»), que van con lo que queda de la matriz en el lote siguiente. Las elecciones y los sí/no
que los Lotes 06 y 07 dejaron fuera, «Mostrar cotas en», el tope y la parrilla por celda, el desviador por poste y nivel, y los textos de
«Propiedades». Condiciones. Otros sistemas. El editor clásico (ADR-0052).

## 3. Cómo funciona

1. **Un tipo de variable nuevo, «Número».** En «Variables», «Nueva variable de número» crea una variable cuyo valor es un número mayor que
   cero o una fórmula, como el de una longitud, sin «in». En una fórmula se combinan números y longitudes (`=FRENTES*ANCHO`); un Sí/No y una
   variable de lista siguen fuera de las fórmulas.
2. **Vincular un campo.** Cada campo del §1 gana el «=» de una medida: la misma lista de variables, el mismo «En vigor» y el mismo
   «Desvincular». Solo admite una variable de número, o una fórmula que dé un número. Un campo que escribe varios elementos los vincula todos,
   cada uno con su propio vínculo (ADR-0056 §6), y dice «Varía» cuando no tienen lo mismo.
3. **Lo que pide un entero** (los conteos, las tarimas, las parrillas) rechaza un valor que no lo es, al vincular y al cambiar la variable, y
   dice qué rack lo impide. «Fondos» solo admite de 1 a 4.
4. **Un conteo vinculado cambia el rack como si se escribiera el número en su campo**, desde la ventana o al cambiar la variable: crece por
   el final, y lo nuevo copia el último (un fondo nuevo copia el fondo 1) con los valores que se ven y sin vínculos; encoge por el final, y lo
   que se quita se lleva sus vínculos. Cuando lo hace un cambio de variable, el aviso del cambio dice qué rack cambia de forma y cómo.
5. **Un conteo es la estructura misma**: no guarda un número aparte. Desvincularlo deja el rack como está.
6. **La cantidad de parrillas** vacía sigue siendo «las que quepan» a mano; un vínculo da un entero y, como el campo, rechaza las que no caben.
7. **Compatibilidad.** El formato del rack no cambia: una versión anterior rechaza, sin dañarlo, un rack con uno de estos campos vinculado.
   El registro gana el tipo Número: **una versión anterior no lee las variables de un dibujo que tenga una variable de número**. El editor
   clásico no crea variables de número ni vincula estos campos; las enseña con su valor.

## 4. Puntos que toca

`ProjectVariables/VariableType`, `ProjectVariablesBatch` y `ProjectVariableMutationPreflight` (el tipo Número y sus fórmulas; el rack que
cambia de forma con la variable); `LinkedPropertyDomains` (los enteros); `SelectiveLinkedProperties`, `SelectiveLinkedValues`, `SelectivePlace`
y `Systems/Selective/SelectiveEffectiveDesignResolver` (las filas nuevas y el paso de los conteos); `Persistence/SelectivePalletDesignDocument`
(el documento que sigue la forma); `Systems/Selective/SelectiveChangeReview` (el aviso); `VentanaRackCad/SelectiveDraftEditor` (los campos
como filas y elementos). En `RackCad.UI`, la página «Variables», el editor del Selectivo, el panel de seguridad y la ventana clásica de
variables.

## 5. Coordinación

`feature/selectivo-mezzanine` (I-75) y `feature/plantillas-cabecera` (I-76) tocan el documento del Selectivo y el editor: la unidad que
integre después resuelve los cruces. Se integra después de los Lotes 02 a 07, que esperan la validación del Owner.

## 6. Pruebas

El tipo nuevo (crear, guardar, leer, fórmulas con números y longitudes, que un Sí/No y una lista siguen fuera); cada campo del §1 vinculado,
cambiado por la variable y desvinculado, desde el borrador y desde un rack dibujado; los enteros; los conteos que crecen y encogen, con los
vínculos que se van y los elementos nuevos sin vínculo; el aviso del cambio; plantillas; que una versión que no conoce el tipo no daña el
registro; el clásico. Suites completas Core y UI, y CI en Release.

## 7. Validación del Owner

Guía: `docs/automation/evidence/I-74-L08-ov-guide.md`, se escribe con el candidato. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

**READY FOR OWNER VALIDATION** (2026-12-14). `FINAL_CANDIDATE_SHA` = `19cba5965183e23dfcb0114a613d7d6976ac1c3f` (sustituido por `3e3d123e`, §8.2). ADR-0060
**aceptado** por el Owner el 2026-12-14 ([decisiones §9](../automation/decisions/I-74-L08.md)).

- **Entregado:** el §1 y el §3. «Variables» crea una variable de número con «Nueva variable de número»: sin unidad, con valor o fórmula, y
  en una fórmula se combina con longitudes. Seis campos del Selectivo se vinculan a una variable de número donde están: la escala de texto,
  las tarimas por nivel de cada celda, la cantidad de parrillas por nivel, los fondos, los frentes de cada fondo y los niveles de cada
  frente. Un conteo vinculado hace crecer o encoger el rack como si se escribiera el número: lo nuevo es copia sin vínculos, lo que se
  quita se lleva sus vínculos y sus vistas colocadas, y lo que la ventana rehúsa (la guardia de los tramos) el cambio de variable también.
  El formato del rack no cambia.
- **Comprobado sobre ese SHA:** Core local 21.811 superadas, 0 fallos, 403 omitidas (`Category!=Legacy`); UI Full local 3.924 superadas,
  0 fallos, 48 omitidas; CI 49380521269 correcto en sus cuatro trabajos (Core 21.846 y UI Full 3.924 superadas, 0 fallos). En una copia
  limpia (`D:\i74-l08-ov`), solución en Release y Plugin en Debug sin advertencias CS, MSB, NU ni NETSDK (solo las del analizador de xUnit
  en las pruebas). SHA-256 del DLL: `023578EF667AE6445ACA24C67E20EB26EBE82BD38480BA846732648FDE259C13`.
- **Pruebas del lote:** 31 de núcleo (`LinkedNumberTests`, `LinkedCountTests`), 7 de la ventana (`SelectiveNumberLinksTests`), una de la
  ventana clásica y dos guardias nuevas sobre el código del plugin (el borrado de vistas y «Actualizar todo»). Los censos del catálogo, de la
  seguridad y de la ventana se amplían a las filas nuevas.
- **Sensibilidad:** al quitar el conteo del alcance de la guardia, falla la prueba del rechazo por tramos; al quitar la vuelta del fondo a
  la vista, falla la suya.
- **Revisión única:** un revisor independiente sobre `6c3c1e27` dio NO APTO, con un fallo bloqueante (bajar fondos o frentes desde
  «Variables» se cancelaba si había una vista colocada de lo que se quitaba), uno mayor (un conteo cambiado por variable no pasaba por la
  guardia de los tramos) y cinco menores. Se corrigieron en `959a634d`. Su re-revisión dio los siete por cerrados en el código y encontró
  cuatro menores más (los límites del entero, una prueba que no probaba lo suyo, «Actualizar todo» tras borrar una vista y el texto del
  rechazo), corregidos en `19cba596`. Su verificación dio **APTO**, sin hallazgos nuevos. Detalle en
  [decisiones §5, §6 y §7](../automation/decisions/I-74-L08.md).
- **Cambio de uso:** un cambio de variables puede borrar vistas colocadas (las de un fondo o un poste que su conteo quita), como
  «Actualizar». El editor clásico enseña una variable de número con su valor, pero no la crea ni la cambia.
- **Sin hacer:** por orden del Owner («Avancemos sin smoke»), nadie ha recorrido el lote en AutoCAD; el borrado de vistas vive en el plugin,
  que ninguna suite carga. La guía sale del código y de las pruebas, con sus mismos textos ([guía](../automation/evidence/I-74-L08-ov-guide.md)).
- **Fuera de este lote:** lo del §2; la Owner Validation de los Lotes 02 a 08 y la integración, que va en ese orden.

### 8.1 Recorrido de la sesión en AutoCAD (2026-12-14)

Smoke técnico de los ocho casos de la [guía](../automation/evidence/I-74-L08-ov-guide.md), pedido por el Owner en el chat («Realiza un smoke tú, luego
hago la validación»). **No es la Owner Validation**, que sigue pendiente. El «Sin hacer» del §8 era cierto al escribirlo; esta sección lo añade después.
No cambia el producto ni `FINAL_CANDIDATE_SHA`.

```text
Fecha y zona:       2026-12-14, 14:38-15:03 -06:00
Validador:          sesion Claude (smoke tecnico)
Commit y worktree:  19cba5965183e23dfcb0114a613d7d6976ac1c3f en D:\i74-l08-ov, limpio al terminar
SHA-256 del DLL:    023578EF667AE6445ACA24C67E20EB26EBE82BD38480BA846732648FDE259C13 (los cuatro RackCad*.dll cargados, 1.0.0+19cba596)
AutoCAD:            2025, R25.0.171.0.0, proceso propio de la sesion; dibujo nuevo en pulgadas, cerrado sin guardar
Metodo:             la ventana, por automatizacion de Windows (UI Automation) y teclas enviadas a ella, sin raton; las ordenes y los puntos, por la
                    linea de ordenes; las medidas, por COM (bloques, sus parametros y la altura de los textos). No hubo revision visual
```

| OV | Resultado | Lo medido, en breve |
|---|---|---|
| OV-01 | PASS, guía corregida | `FR` «3» sin «in», `L` «132 in», `X` «6». La página no muestra el tipo: la guía decía «Número» y «Longitud» |
| OV-02 | PASS, guía corregida | `=ESC`: «En vigor: 2»; `=L`, rehusada con su texto. El rack por defecto no lleva textos: con «Numerar frentes», los números miden 12 in |
| OV-03 | PASS | `=TAR` en «Lo esencial» y en las celdas; largueros de 96 a 142 en la frontal y en el BOM |
| OV-04 | PASS, guía completada | 3 frentes de 5 niveles; F3 lleva 3 tarimas escritas, sin vínculo, y «Tarimas por nivel» pasa a «Varía…». Frontal de 440,5 con 12 largueros |
| OV-05 | PASS | `FR` 2: el aviso de 3 a 2 frentes y las dos vistas de 295. `FR` 4: «Lo nuevo es copia…», 586 y 16 largueros |
| OV-06 | PASS, con un hallazgo | Fondo 2 copia del 1; `=X` lo lleva a 8 frentes (frontal de 1168). `FON` 1: el aviso esperado; la vista del fondo 2 se borra, referencia y definición |
| OV-07 | PASS, guía corregida | Sin variante no sale la cantidad: con «Parrilla», 48. `=PAR`: 16. `=TAR*10`: «No caben 30 por nivel …», y Esc vuelve a `=PAR`. Vacía: 48 |
| OV-08 | PASS, guía corregida | Los tres, rehusados con su texto (el de frentes dice «del fondo 1»). Cada Esc cancela solo su campo. La clásica: «Valor evaluado: 4. Es una variable de número…» |

**Fuera de la guía.** `FON` de 1 a 2 desde «Variables»: el aviso «Lo nuevo es copia…» y la planta con dos fondos. Con la frontal del fondo 2 colocada,
`FON` 1 la borra y una «U» lo deshace todo: vuelven la vista y su definición, la planta de dos fondos y `FON` = 2, en «Variables» y en el editor.

**Hallazgo de este lote (menor).** Un cambio de fondos por «Variables» no renombra la frontal: de 2 a 1 fondo se queda «S - frente F1», y de 1 a 2 se
queda «S». El «Actualizar» del editor sí lo hace (`RackBlockRenamer.SyncName`), y el siguiente lo corrige. Es solo el nombre del bloque: el rack se
encuentra por su identidad. Está en la guía como «ya se sabe».

**Observaciones anteriores a este lote.** No se ha tocado el producto.

1. La lista de la ventana clásica de Variables escribe el tipo en inglés: «Number», «Length».
2. «Insertar vista…» de un rack sin cambios dice «AutoCAD redibujó 2 vistas del rack con el borrador e insertó 1 vista nueva».

### 8.2 Nombre de la frontal corregido; nuevo Candidato (2026-12-14)

Orden del Owner en el chat, a la pregunta «¿Corrijo el nombre de la frontal antes de tu validación?»: «Sí, corrígelo». Cambia el producto, así que hay
**nuevo `FINAL_CANDIDATE_SHA` = `3e3d123e51a0da092dc28285be03aa0d668fc3f7`**, que sustituye a `19cba596`. El lote sigue en **READY FOR OWNER VALIDATION**.

- **Qué hace ahora:** un cambio de variables da a cada frontal que redibuja el nombre que le da «Actualizar»: el del rack con un fondo, y «nombre - frente
  F*n*» con más. Se renombra después de escribir, con el mismo renombrador que el editor: si el nombre está ocupado o el renombrado falla, se queda el de antes
  y el cambio de variables no se cancela. Una «U» lo deshace con lo demás.
- **Cambio de uso:** una frontal cuyo nombre no es el de la regla (renombrada a mano, o con una regla antigua) lo pierde también con un cambio de variables,
  como ya lo perdía con «Actualizar».
- **Commits:** `c2a7865d` (el arreglo y su guardia) y `3e3d123e` (los menores de la revisión).
- **Pruebas:** una guardia sobre el código del plugin: la regla del nombre, el renombrado después del Commit y del purge, y que el editor usa la misma
  regla. Sin el renombrado, falla.
- **Comprobado:** Core local sobre `c2a7865d`, 21.812 superadas, 0 fallos, 403 omitidas; `3e3d123e` solo añade comprobaciones a la guardia y un comentario,
  y las 33 pruebas del ejecutor pasan con él. CI 49399533764 correcto en sus cuatro trabajos (Core 21.847 y UI Full 3.924 superadas, 0 fallos). La UI Full
  no se repitió en este equipo: la otra sesión corría sus pruebas de ventana. En la copia limpia, solución en Release y Plugin en Debug sin advertencias
  CS, MSB, NU ni NETSDK (las 101 son del analizador de xUnit).
- **Revisión:** un revisor independiente sobre `c2a7865d`, con el código y no con mis conclusiones: **APTO**, sin bloqueantes ni mayores. Dos de sus tres
  menores se corrigen en `3e3d123e`. El tercero viene de antes: si el diseño de un rack no trae nombre, el editor usa el del sobre y «Variables» no; solo
  deja de renombrar, nunca da un nombre erróneo.
- **DLL para la Owner Validation:** el mismo camino, `D:\i74-l08-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, ahora en `3e3d123e`.
  SHA-256 `015C55834411E7F274A36EBA894549BD8F56FB3AAE029E82B0E6EE0F821B5A56`. La [guía](../automation/evidence/I-74-L08-ov-guide.md) cambia OV-06.
- **Sin recorrer en AutoCAD:** cuando el DLL estuvo listo, el AutoCAD del Owner estaba abierto con su trabajo, y la sesión no abre el suyo a la vez.
  OV-06 lo mira.

### 8.3 El arreglo, en AutoCAD (2026-12-14)

El Owner cerró su AutoCAD («Ya cerré AutoCAD») y la sesión recorrió el arreglo en el suyo, con el DLL de `3e3d123e` (los RackCad*.dll cargados,
`1.0.0+3e3d123e…`), en un dibujo nuevo en pulgadas, cerrado sin guardar. Mismo método que el §8.1. El «Sin recorrer en AutoCAD» del §8.2 era cierto al
escribirlo; esta sección lo añade después.

| Paso | Lo medido |
|---|---|
| `FON` = 2 y un rack `S` con «Fondos» `=FON`; tres vistas | «S - frente F1», «S - frente F2» y «S - planta», con dos fondos |
| `FON` = 1 desde «Variables» | El aviso de 2 a 1 fondo; la frontal pasa a llamarse **«S»**; «S - frente F2» desaparece; la planta queda con un fondo |
| «U» | Todo vuelve: «S - frente F1», «S - frente F2» y la planta de dos fondos |
| `FON` = 1 y después `FON` = 2 | «S», y después **«S - frente F1»**, con el aviso «Lo nuevo es copia…» |

**PASS.** No cambia el producto ni `FINAL_CANDIDATE_SHA`.
