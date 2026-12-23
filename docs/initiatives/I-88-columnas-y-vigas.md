---
schema: rackcad-initiative/v2
id: I-88
title: Columnas y vigas — un módulo separado de las torres de picking que les da sus columnas y vigas
type: feature
status: integrated
workflow: V2
conceptual_initiative: I-88
delivery_unit: I-88-L03 (la página «Marco rígido», integrada con «Viga» y «Columna» el 2026-12-23)
archetype: NEW ARCHITECTURE
materiality: [M-02, M-06]
branch: feature/i88-l03-marco
base_branch: main
priority:
size:
depends_on: [I-36, I-64]
conflicts_with: [I-79, I-78]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main aa6b06bf0; no cambia el código de la torre (I-79) ni el del mezzanine (I-78); lo que toque en las listas compartidas de la ventana RackCad (tarjetas de «Nuevo», ayuda, censos) va en líneas añadidas, y quien integre después las une
context_packs: []
consumes: [I-36 (catálogo de secciones estructurales AISC y su geometría), I-64 (ventana RackCad y su página «Perfil estructural»)]
extends: []
introduces: [Viga suelta como rack del dibujo, plantilla de viga del dibujo, columna suelta como rack del dibujo, plantilla de columna del dibujo, marco rígido como rack del dibujo, plantilla de marco del dibujo]
discovery_ref: docs/initiatives/I-88-columnas-y-vigas.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: [docs/initiatives/I-88-columnas-y-vigas.md §4.1, docs/initiatives/I-88-columnas-y-vigas.md §4.2, docs/initiatives/I-88-columnas-y-vigas.md §4.3]
ov_assignment_ref: docs/initiatives/I-88-columnas-y-vigas.md §9
decision_refs: [docs/automation/decisions/I-88.md]
evidence_ref: docs/automation/evidence/I-88-L03-evidence.md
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

# I-88 — Columnas y vigas

## 1. Identidad y agrupación

**INTEGRADA** el 2026-12-23, por orden del Owner («Integra las tres»), con sus tres páginas: «Viga», «Columna» y «Marco rígido». El merge `--no-ff` y su CI están en el tag `integration/I-88`; las
pruebas, en la [evidencia](../automation/evidence/I-88-L03-evidence.md) §7. Que la torre y el mezzanine tomen las piezas no está hecho ni ordenado: sería un lote nuevo.

Una sola unidad de entrega: el boceto del módulo para el Owner y, con su respuesta, el primer lote. Se abre por orden directa del Owner (caso (d) de
[WORKFLOW](../WORKFLOW.md) §2), con el proceso corto de los lotes que él pide (CD-L03-05): un documento de decisiones, pruebas automáticas, una revisión
al final y su validación. El arquetipo propuesto es NEW ARCHITECTURE porque el módulo nace para que otros sistemas lo consuman (M-06) y guarda sus datos
en el dibujo (M-02); se confirma cuando el Owner apruebe el boceto.

## 2. Objetivo

Que RackCad tenga columnas y vigas propias, definidas una vez con perfiles del catálogo de secciones estructurales, para que la torre de picking (I-79),
y después probablemente el mezzanine (I-78), las tomen de ahí: por ejemplo, las vigas del túnel central y de los túneles transversales de una torre,
que hoy solo apartan su lugar.

Orden del Owner, literal: «Para poder poner las columnas y vigas, me gustaría hacer un módulo separado de los pickings que alimente esta sección».

## 3. Problema

- La torre de picking guarda la viga de cada túnel solo como un alto (21" la del central y 18" la de los transversales en su ejemplo). No la dibuja ni
  la cuenta: el Owner la dejó para después (I-79, D-58 y D-68).
- El mezzanine de `main` dibuja su viga de pasillo como un rectángulo fijo, «Viga IPR 6×4», sin perfil del catálogo; y las zonas HSS / IPR de su boceto
  quedaron fuera por decisión del Owner.
- RackCad ya tiene el catálogo AISC (W, HSS rectangular, C, L y S, con medidas y peso por longitud) y la página «Nuevo › Perfil estructural», que dibuja
  una sección suelta sin datos de rack ni BOM. Falta una pieza con nombre que un sistema pueda tomar, dibujar y contar.

## 4. Alcance y no-objetivos

- **Fase 1, este paso:** un boceto del módulo para el Owner (qué es, su página, cómo una torre toma una columna o una viga y qué va en el BOM), con las
  preguntas que él debe contestar. Sin código de producto.
- **Fase 2:** el primer lote del módulo, con el alcance que fije la respuesta del Owner. Se escribe aquí, como enmienda, antes de programar.
- **Fuera:** cambiar el código de la torre o del mezzanine. Que la torre tome sus vigas del módulo será un lote posterior de I-79, cuando la torre esté en
  `main`. También quedan fuera el cálculo estructural, los precios y la Owner Validation y la integración, que son del Owner.

### 4.1 Enmienda (2026-12-21): el alcance del primer lote

Lo aprobó el Owner sobre el séptimo boceto: «pasemos a la programación» (decisión D-27).

Las respuestas del Owner a los bocetos ([decisiones](../automation/decisions/I-88.md) §3 a §5) cambian el objetivo: **insertar vigas y columnas solas**, en
módulos distintos, empezando por las vigas. La torre y el mezzanine no se deciden aquí. Donde §2 y §3 hablan de ellos, valen como el origen de la
iniciativa, no como su alcance.

**Este lote hace la viga:**

1. La página «Nuevo › Viga»: un perfil del catálogo AISC (W, S, HSS, C o L), su posición y su largo.
2. En cada extremo, placa de extremo, placa de apoyo, ángulos de conexión en el alma o nada. De las placas: medidas, espesor (calibres, fracciones o personalizado), a qué altura va, corrida a un lado, y
   sus barrenos (diámetro, filas, columnas, paso, gramil y orilla), con vista previa acotada y avisos.
3. Despatinado en cada extremo, que se puede calcular con la viga que la recibe; atiesadores; cartabones, con su placa por el lado inclinado si se pide; y grupos de
   troqueles en el alma y en los patines. Todo con su vista previa acotada y, en los extremos, una vista en 3D.
4. Las vistas frontal, planta y lateral de cada extremo; insertar con un punto o con dos, reabrir, actualizar en su lugar con un solo «U», copiar y guardar
   en la biblioteca. Sale en la lista de racks y en el BOM, sin peso.
5. La plantilla de viga del dibujo: guardar, tomar, actualizar con todas sus vigas, renombrar y eliminar.

**Queda para lotes posteriores:** la página «Columna», los marcos rígidos, los demás accesorios de la investigación (D-21) y conectar la torre y el mezzanine.

**Fuera del alcance:** los perfiles propios de RackCad. El Owner los quitó: con los del catálogo es suficiente (D-28).

**No cambia** el catálogo AISC, la página «Perfil estructural», la torre ni el mezzanine.

### 4.2 Enmienda (2026-12-21): el segundo lote, la columna

El Owner mandó programar la página «Columna» sobre su boceto: «Prográmala» (decisión D-45). Se hace en la rama `feature/i88-l02-columna`, encima de la rama de la viga, que sigue
en espera de su validación.

**Este lote hace la columna:**

1. La página «Nuevo › Columna»: un perfil del catálogo AISC (W, S, HSS, C o L), su posición y su alto, de abajo de la placa base a la punta.
2. La placa base con sus anclas (barreno y rondana según la tabla 14-2 de AISC), el grout y su barreno, que se pueden quitar, igual que el dibujo de las anclas (D-66 a D-68); varios grupos de cartabones, cada uno con su lugar y sus medidas; y la tapa de la
   punta con sus barrenos.
3. Las vigas que recibe, de una plantilla de viga del dibujo o de un perfil del catálogo: a qué lado y a qué altura, con ángulo de asiento, placa de cortante, ménsula, o solo los barrenos
   para la placa o los ángulos de esa viga.
4. Atiesadores a una altura o frente a los patines de una viga, y grupos de troqueles en patines y alma. Todo con su vista previa acotada, sus avisos y su vista en 3D.
5. Las vistas frontal, lateral derecha y planta; insertar, reabrir, actualizar en su lugar con un solo «U», copiar, guardar en la biblioteca y la plantilla de columna del dibujo. Sale en la
   lista de racks y en el BOM, sin peso, sin anclas y sin tornillos.

**Queda para lotes posteriores:** el marco rígido, que ya tiene el suyo (§4.3); lo que puede esperar de la columna (D-42); y conectar la torre y el mezzanine.

**No cambia** la página «Viga», salvo que avisa a la página «Columna» cuando escribe una plantilla; ni el catálogo AISC, la torre o el mezzanine.

### 4.3 Enmienda (2026-12-22): el tercer lote, el marco rígido

El Owner mandó programar el marco sobre su tercer boceto y, al probarlo, no aceptó el enfoque: «la columna y la viga se deben de generar desde el motor que genera las columnas y las vigas, no directamente en marco
rígido». El Candidato `6ba654e2c` no se valida ni se integra. Sobre el cuarto boceto contestó «Sí, prográmalo» ([decisiones](../automation/decisions/I-88.md) §17 y §18), y eso es lo que sigue. Se hace en la rama
`feature/i88-l03-marco`, encima de la rama de la columna, que sigue en espera de su validación.

**Este lote hace el marco rígido, dos columnas y una viga:**

1. La página «Nuevo › Marco rígido»: el claro, de eje a eje o entre caras, y la altura, arriba de la viga o libre. El largo de la viga y el alto de cada columna salen solos, con su cuenta a la vista.
2. Cada columna y la viga entran enteras, como las hacen sus páginas: de una plantilla del dibujo o hechas aquí. Con plantilla sale su resumen y un botón para abrirla; sin plantilla, los mismos campos de su
   página, dentro del marco. Con cualquier perfil de los que toman esas páginas (D-96). Las dos columnas empiezan iguales y se pueden hacer distintas.
3. La pestaña «Uniones» revisa que lo que trae la viga y lo que trae cada columna coincidan, barreno frente a barreno y con los atiesadores donde empuja la viga. Si no, dice qué falta, propone cómo arreglarlo y lo enseña antes y después. Nada cambia
   hasta aplicarlo; el cambio queda solo en el marco, en una plantilla nueva o en la que sigue la pieza.
4. Nueve uniones que puede poner en las dos piezas: placa de extremo; placa de extremo con cartabón; placas en los patines; ángulo de asiento; ménsula; placa de cortante; ángulos en el alma; y la viga
   sobre la columna, por su patín o placa con placa. «Columna» aprende lo que le faltaba para ellas: placas en los patines, cartabones debajo de la tapa y ángulo de arriba de la ménsula.
5. Las vistas frontal, lateral derecha y planta; insertar con un punto o con dos, reabrir, actualizar en su lugar con un solo «U», copiar, guardar en la biblioteca y la plantilla de marco del dibujo.
   Sale en la lista de racks y en el BOM, por columnas y viga, sin peso, sin anclas y sin tornillos.

**Queda para lotes posteriores:** lo que puede esperar (D-61), marcos más complejos, y conectar la torre y el mezzanine.

**No cambia** la página «Viga», salvo que avisa al marco cuando escribe una plantilla; «Columna», aparte de lo del punto 4, tampoco; ni el catálogo AISC, la torre o el mezzanine.

**Paridad de capacidades** (WORKFLOW §4). Lo que un sistema de `main` tiene y el marco no, igual que la viga y la columna: `RACKRENOMBRAR`, `RACKLAYOUT` y `RACKPROYECTAR` no lo toman y lo dicen; el
panel «Insertar vista…» no marca las vistas que ya están en el dibujo ni ofrece «Solo las que faltan» (I-90, V10); las vistas van juntas desde un punto o dos, sin fila manual (V11); no hay variables ni
cotas automáticas en el dibujo. Los `.psv` se actualizan en el commit de cierre.

## 5. Fundaciones y evolución

```text
Consumes: catálogo de secciones estructurales (I-36, ADR-0020 a ADR-0023); ventana RackCad (I-64)
Extends:
Extends (aditivo): registro de plantillas del dibujo (ADR-0061), con las plantillas de viga, de columna y de marco
Introduces: la viga suelta como rack del dibujo (ADR-0085), la columna suelta (ADR-0086) y el marco rígido (ADR-0087)
```

## 6. Discovery, decisiones y Freeze

- Discovery: §3 de este contrato.
- Freeze: no aplica con el proceso corto; el boceto aprobado hace sus veces y se cita en las decisiones.
- Decisiones del Owner: [decisiones de I-88](../automation/decisions/I-88.md).

## 7. Dependencias, archivos calientes y coordinación

- Depende de I-36 (catálogo de secciones) e I-64 (ventana RackCad), las dos en `main`.
- Se estorba con I-79 y con I-78 solo en las listas compartidas de la ventana (tarjetas de «Nuevo», ayuda y censos de pruebas). Las sesiones de las tres
  iniciativas se avisan en su carpeta de notas.

## 8. Gates funcionales

1. Modelo, reglas, vistas y BOM puros, con sus pruebas.
2. Persistencia, plantilla y dibujo en AutoCAD.
3. Página «Viga».
4. Candidato: Core Full y UI Full locales, builds Debug, CI verde y revisión final.

## 9. Owner Validation

- Asignación OV: la guía del lote, en la evidencia.
- Requiere AutoCAD: sí, si el lote dibuja.
- Requiere Owner Validation: sí.

## 10. Evidencia y entrega

- Evidencia por unidad: `docs/automation/evidence/I-88-evidence.md` (la viga), `docs/automation/evidence/I-88-L02-evidence.md` (la columna) y `docs/automation/evidence/I-88-L03-evidence.md` (el marco rígido)
- Tag esperado: `integration/I-88`
