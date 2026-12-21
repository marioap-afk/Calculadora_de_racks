---
schema: rackcad-initiative/v2
id: I-78-L05
title: Mezzanine modulado — un mezzanine hecho con cabeceras y largueros de rack
type: feature
status: integrated
workflow: V2
conceptual_initiative: I-78
delivery_unit: I-78-L05 (Lote 05)
archetype: PRODUCT FEATURE
materiality: [M-01, M-02, M-03, M-04, M-08]
branch: feature/i78-l05-mezzanine-modulado
base_branch: main
priority:
size: L
depends_on: [I-78]
conflicts_with: [feature/i79-l07-la-torre-por-frente]
hot_files: [docs/ROADMAP.md, docs/HANDOFF.md]
coordination_strategy: rama propia desde main a2be103d0; toca las mismas listas de sistemas que I-79 (torres de picking), y quien integre después las une
context_packs: [architecture-kernel, system-selective, ui-editors, persistence, autocad-plugin]
consumes: [I-78 Lote 1 (larguero de un solo lado, en main), I-75 (larguero trasero y barandal), I-76 (plantillas de dibujo)]
extends: [RackSystemKind; SystemRegistry; RackProjectDocument; ventana RackCad]
introduces: [Sistema «Mezzanine»; líneas de puros postes; piso en los pasillos]
discovery_ref: docs/initiatives/I-78-L05-mezzanine-modulado.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-78-L05-mezzanine-modulado.md §7
decision_refs: [docs/automation/decisions/I-78.md]
evidence_ref: docs/automation/evidence/I-78-L05-evidence.md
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

# I-78-L05 — Mezzanine modulado

Proceso corto (CD-L03-05): **este es el único documento del lote**, con pruebas automáticas, una revisión independiente al final y la validación del
Owner. Órdenes literales: [decisiones](../automation/decisions/I-78.md) §8. Decisión de arquitectura: [ADR-0077](../adr/0077-el-mezzanine-es-racks.md).

## 1. Objetivo

Un mezzanine **modulado** se arma con las piezas de un rack: líneas de cabeceras con largueros de carga, y largueros de piso que sostienen los pisos de
adentro de los racks y de los pasillos. Hoy cada línea se captura a mano como un Selectivo. Este lote añade a la ventana RackCad la página
**«Nuevo › Mezzanine»**, que describe el mezzanine completo, lo dibuja con los bloques de siempre y lo cuenta en el BOM. La página sigue el boceto que
el Owner aprobó el 2026-12-18 («Está excelente ahora, solo la zona de HSS/IPR no la desarrolles»).

## 2. Fuera

- **Las zonas con columnas HSS o vigas IPR** (orden del Owner).
- Cálculo de cargas o de capacidad (ADR-0017) y precios.
- Cabeceras estructurales (poste CPS): el catálogo no tiene largueros de piso, invertido ni con ángulo, para su troquel redondo.
- Variables en los campos del mezzanine (ADR-0068): van en un lote siguiente.
- Bloques de las piezas que la biblioteca no tiene (cubierta, escalera, puerta de tarima, red): se dibujan con líneas, con su
  nombre en el BOM, hasta que el Owner agregue sus bloques.
- El editor clásico (ADR-0052) y «Llevar al almacén» (RACKLAYOUT).

## 3. Cómo funciona

1. **Celdas y líneas.** Las celdas van a lo largo, todas con el mismo paso; cada una puede tener su largo de larguero. Las líneas van una detrás de otra,
   con un pasillo entre cada dos. Una línea es un **rack** (cabeceras) o una **línea de puros postes** (un poste por marco, con largueros entre ellos).
   Cada celda de una línea dice su tipo de frente, o queda vacía: una línea puede empezar en la celda 3 o tener un hueco.
   **Un rack puede tener de 1 a 10 fondos:** cada uno es una línea, con sus niveles y su cabecera, unida a la anterior con separadores. El rack se sube y se repite con todos.
   El piso sigue de un fondo al otro donde los dos lo llevan adentro, sin entrepaños, y entra en la cubierta.
2. **Tipos de frente.** Un tipo da los niveles de carga de cada tramo (debajo del Piso 1, entre pisos y arriba del último): separación, larguero, peralte
   y superficie. Un tipo sin niveles es un paso o una columna. Los niveles se escriben, o se toman de una plantilla de frente del dibujo o de un frente
   de un Selectivo dibujado. Tomados, son de solo lectura hasta elegir «Definidos aquí», y siguen a su origen: se ponen al día al abrir el mezzanine o con
   «Leer el dibujo».
3. **Pisos.** Cada piso tiene su altura, su cubierta (aglomerado, MDF, Resindek, rejilla, losacero o lámina) y el peralte de su larguero, y dice cuántos metros cuadrados tiene. El interior de un rack lleva piso cuando arriba de él no hay niveles
   de carga; un tipo puede decir que sí o que no. El pasillo lleva piso celda por celda y piso por piso.
4. **El larguero de piso de cada cara sale solo** (§3.1) y se puede cambiar en una celda, incluso a «Ninguno».
5. **Cabeceras y postes.** El mezzanine tiene una lista de cabeceras y una de postes sueltos; cada línea usa una, y puede usar otra en algunos postes. Su
   altura se calcula del último piso, o se escribe. Una cabecera escrita o editada que no alcanza para sus largueros se marca en rojo con lo que falta. La
   receta de una cabecera se edita en el editor de cabeceras de siempre.
   Los postes sueltos nacen reforzados en todo su alto; con su refuerzo, una línea de postes ocupa 6" y el pasillo se mide desde ahí.
6. **Pasillos.** Ancho; piso apoyado en entrepaños (§3.3) o en una viga IPR en cada poste; o separadores en vez de pasillo. Los entrepaños van por frente (tantos en
   cada uno) o por distancia (los que hagan falta para no pasar de ella, repartidos parejos). El piso de adentro de los racks lleva los suyos.
7. **Extremos y accesos.** El barandal (§3.2), escaleras, puertas de tarima y red de nylon. El poste de la orilla sube en las caras largas y en los extremos, línea por
   línea. Solo hay barandal donde se camina: no en una celda sin el último piso, ni hacia un rack pegado con separadores cuyo piso continúa.
8. **Dibujo.** «Insertar vista…» pone las vistas marcadas: planta general, planta de un piso, corte por una celda, y de cada línea su frontal (cara de arriba y
   de abajo), su lateral y su planta. Se marcan una por una o por grupos (todos los cortes, o solo los distintos). Se acomodan como una lámina: plantas en un
   renglón, cortes en columna y un renglón por línea. Todas son del mismo mezzanine. «Actualizar» las vuelve a dibujar en su lugar.
9. **Guardado.** Es un rack más del dibujo: sale en la lista, en el BOM total, se abre con «Editar aquí» o RACKEDITAR, y RACKDUPLICAR lo copia.

### 3.1 El larguero de piso

| Piso en el pasillo de esa cara | Piso dentro del rack | Larguero |
|---|---|---|
| sí | sí | Escalón con ángulo |
| sí | no | Escalón invertido |
| no | sí | Escalón normal |
| no | no | Ninguno |

En una línea de puros postes hay un larguero por piso: con ángulo si lleva piso de los dos lados; si lo lleva de uno, el escalón hacia ese piso (normal si queda
abajo de la línea en la planta, invertido si queda arriba); ninguno si de ninguno.
Debajo del Piso 1 lleva además los que la arriostran (§3.2).

### 3.2 El barandal

Dos tipos: **separadores y largueros**, que es el de fábrica, y **solo los postes**. En el primero:

- **Cuántos y a qué altura, por nivel.** Tres de fábrica en cada piso: el primero en el troquel más bajo que libra la cubierta, el último con su orilla de arriba a 48"
  del piso y el otro a la mitad. En cada piso se elige cuántos separadores (0 a 12), cuántos largueros (1 a 12, o ninguno) y la altura del último. Para todo el
  mezzanine: el separador (formado o estructural) y el larguero con su peralte.
- **Para dar estabilidad.** Los largueros de un nivel también pueden ir repartidos hasta el piso de arriba (en el último, hasta la punta de sus postes), los menos que dejen un claro no mayor que el escrito. Así va la
  **planta baja**, con 48" de fábrica: solo en las líneas de puros postes, porque sin ellos nada las arriostra. No lleva separadores. Si un tramo de la línea se queda
  sin ninguno, la página lo avisa.
- **Separadores** de poste a poste en los finales de pasillo que dicen «Barandal» y en las orillas de un hueco, en cada piso. Hace falta un poste en las dos líneas:
  donde falta una, la página lo avisa.
- **Arriba del último piso, entre los dos postes de una cabecera.** Donde suben los dos sigue su celosía, con su mismo claro, hasta 4" debajo de la punta. Donde sube uno,
  lo sostiene una diagonal desde la punta del otro. Con muy poca subida no caben. No va nada donde llega una escalera o una puerta puesta junto a la línea. Vale para los dos tipos de barandal.
- **Qué hay al final de cada pasillo** se elige de cada lado, en todos los pisos o en uno: barandal, entrada, puerta, elevador, otro mezzanine, pared u otro. Lo que no es
  barandal se dibuja en la planta de su piso con su nombre y no se cuenta en el BOM. Si ahí llega una escalera o una puerta de tarima, la página lo avisa y dibuja esa.
  En el último piso, los postes del extremo de una línea no suben donde sus pasillos terminan en pared o en otro mezzanine, salvo
  el que lleva el barandal de una cara larga.
- **Qué hay en cada frente** se elige igual en las caras largas donde puede ir barandal, frente por frente y nivel por nivel, con la planta baja de las líneas de postes.
  Donde dice otra cosa no van largueros. Arriba del último piso, un poste no sube si a sus dos lados hay pared u otro mezzanine.
- **Largueros** en la cara de un frente donde de un lado se camina y del otro no hay nada. Los niveles de carga arriba del piso ya cierran su cara, aunque el tipo
  lleve piso dentro; si quedan más bajos que el barandal y del otro lado no hay nada, la página lo avisa.
- **Escaleras y puertas** dejan abierto el lugar al que llegan: el extremo de su pasillo o, arriba y abajo, la cara donde empieza el piso. Una escalera no puede quedar
  entre dos racks unidos con separadores.
- **En rojo:** si no caben uno sobre otro, si llegan al larguero del piso siguiente o si los postes del último piso no suben lo suficiente para llevarlo.

### 3.3 Los entrepaños

Cada entrepaño cuelga de los dos largueros que se miran: su origen en la X del apoyo del larguero hacia ese lado (`APOYO_ESCALON` o `APOYO_ANGULO`) y en la Y
de su `INICIO_PERFIL`, y su `LONGITUD` de un apoyo al otro. La cubierta va sobre su lámina. A los dos lados de un larguero con ángulo se turnan para que sus ganchos
no se encimen. No van con viga IPR, entre dos fondos ni sobre un larguero sin apoyo hacia ese lado. El detalle, en las [decisiones](../automation/decisions/I-78.md) §8, decisión 26.

## 4. Puntos que toca

Dominio: `Systems/Mezzanine`, `RackSystemKind`. Application: `Systems/Mezzanine` (reglas, acomodo, armado de cada línea como Selectivo ya resuelto, vistas, BOM),
`Persistence` (documento, lugar en el proyecto, envoltura `mezzanine`, nombres), `SystemRegistry`, `VentanaRackCad` (puertas). UI: la página y su tarjeta
en «Nuevo». Plugin: RACKMEZZANINE y las órdenes internas de leer, insertar y actualizar, y el manejador de su clase.

## 5. Coordinación

I-79 (torres de picking, sin integrar) agrega otro sistema en las mismas listas: usa la clase 7; el mezzanine usa la 8. Quien integre después une las listas.

## 6. Pruebas

Las reglas (larguero de piso, piso interior, niveles, alturas, barandal), el armado de una línea contra un Selectivo hecho a mano, las vistas contra el
acomodo, el BOM, el documento (ida y vuelta, versión posterior, datos incompletos), los censos de sistemas, la página y sus gestos. Fuera del repositorio, el
conteo contra un proyecto real del mismo tipo. Suites completas Core y UI, y CI en Release.

## 7. Validación del Owner

La [guía corta](../automation/decisions/I-78.md), en §8.1 de las decisiones, tiene 19 casos. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

**INTEGRADO** el 2026-12-20, por orden del Owner («Listo, funciona bien la versión preliminar, aún le falta mucho pero está usable, integra en main»), con su Owner Validation; antes, **READY FOR OWNER VALIDATION** (2026-12-19; con los entrepaños
del piso, 2026-12-20). La página, el dibujo, el guardado y el BOM están hechos como se describe en §3, sin las zonas HSS/IPR. El
Candidato, su DLL, las pruebas y lo que el proceso corto omite están en la [evidencia](../automation/evidence/I-78-L05-evidence.md); las revisiones
independientes, en las decisiones §8.2. El merge `--no-ff` y su CI están en el tag `integration/I-78-L05`. Lo que el Owner pida después va en otro lote.
