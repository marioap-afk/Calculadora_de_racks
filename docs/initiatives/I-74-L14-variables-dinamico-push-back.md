---
schema: rackcad-initiative/v2
id: I-74-L14
title: Ampliación del sistema paramétrico — Lote 14, propuesta de variables para Dinámico y Push Back
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L14 (Lote 14; inventario y ADR-0064 propuesto; sin código hasta la decisión del Owner)
archetype: FOUNDATION EVOLUTION
materiality: [M-02, M-03, M-04, M-08]
branch: architecture/ampliacion-sistema-parametrico-l14
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02, I-74-L03, I-74-L04, I-74-L05, I-74-L06, I-74-L07, I-74-L08, I-74-L09, I-74-L10, I-74-L11, I-74-L12, I-74-L13]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/ampliacion-sistema-parametrico-l03, architecture/ampliacion-sistema-parametrico-l04, architecture/ampliacion-sistema-parametrico-l05, architecture/ampliacion-sistema-parametrico-l06, architecture/ampliacion-sistema-parametrico-l07, architecture/ampliacion-sistema-parametrico-l08, architecture/ampliacion-sistema-parametrico-l09, architecture/ampliacion-sistema-parametrico-l10, architecture/ampliacion-sistema-parametrico-l11, architecture/ampliacion-sistema-parametrico-l12, architecture/ampliacion-sistema-parametrico-l13, fix/push-back-dos-de-fondo]
hot_files: [docs/ROADMAP.md, docs/adr/README.md]
coordination_strategy: rama propia desde main 9bddb466 (con I-75 e I-76), apilada sobre la punta del Lote 13 (merge a0b707a1); solo documentos; el código, si el Owner acepta ADR-0064, en los lotes siguientes
context_packs: [architecture-kernel, system-dynamic-flowbed, ui-editors, persistence]
consumes: [I-74-L13 (READY FOR OWNER VALIDATION, Candidato 70e214b0; consumido desde su rama)]
extends: [Linked Properties — extensión de I-74 a Dinámico y Push Back (propuesta)]
introduces: [ADR-0064]
discovery_ref: docs/initiatives/I-74-L14-variables-dinamico-push-back.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref:
decision_refs: [docs/automation/decisions/I-74-L14.md, docs/adr/0064-variables-en-dinamico-y-push-back.md]
evidence_ref:
automation_state_path:
requires_ci: true
requires_plugin_build: false
requires_autocad: false
requires_owner_decision: true
requires_owner_validation: false
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-74-L14 — Propuesta de variables para Dinámico y Push Back (ID22) — Lote 14

Proceso corto (CD-L03-05): **este es el único documento del lote**. Decisiones y literal de la orden:
[decisiones](../automation/decisions/I-74-L14.md). La propuesta es el [ADR-0064](../adr/0064-variables-en-dinamico-y-push-back.md),
**aceptado** por el Owner el 2026-12-15. Este lote no tiene código.

## 1. Objetivo

El Owner ordenó terminar todos los sistemas «si es posible». Lo que queda del Selectivo pide decisiones del Owner (decisiones del Lote 13,
§6). Dinámico y Push Back no tienen ningún campo vinculable, y darles variables es arquitectura nueva. Este lote deja escrito qué campos
tienen, qué falta para vincularlos y cómo se haría, para que el Owner decida.

## 2. Fuera

- Código: va en los lotes siguientes.
- Cantiléver: también está en la ventana RackCad (una versión anterior de este documento decía que no). El Owner lo puso al final, con las piezas
  sueltas ([decisiones del Lote 15](../automation/decisions/I-74-L15.md) §5).
- El editor clásico (ADR-0052).

## 3. Inventario (sobre la punta del Lote 13, `2a930997`)

### 3.1 Campos de Dinámico en la ventana RackCad

| Grupo | Campos | Tipo de variable que pediría |
|---|---|---|
| Rack | Tipo de cabecera, Poste, Plantilla de cabecera | lista |
| «Lo esencial» (11) | Profundidad, ancho y alto de tarima; peso; frentes; carriles, niveles y posiciones de fondo; inicio del 1er larguero; claro libre; peralte de poste | longitud, número y conteo |
| Poste y anotaciones (8) | Escala de texto; estilo de cota; numerar frentes y niveles; nombre del rack; cotas en frontal, lateral y planta | número, lista y Sí/No |
| Celda (7) | Ancho, alto, peso y claro; peralte IN/OUT e intermedio (los del catálogo); guía de entrada | longitud, número y Sí/No |
| Frente (7) | Carriles, niveles, posiciones de fondo, inicio en fondo; inicio del 1er larguero; largo manual IN/OUT; frente vacío | conteo, longitud y Sí/No |
| Avanzado (5) | Altura manual de cabecera; separadores, separación y longitud del refuerzo; reforzar poste derivado | longitud, conteo y Sí/No |
| Cama y pendiente, por frente (4) | Rodillo, paso, freno cada N rodillos, pendiente | lista, longitud, conteo y número |
| Seguridad | Guía, bota, lateral, desviador y defensa: variantes, lados, longitudes y por poste | lista, longitud y Sí/No |

### 3.2 Campos de Push Back

Lo mismo que Dinámico en rack, «Lo esencial» (sin peralte, con tolerancia), frente y avanzado, más lo suyo:

| Grupo | Campos | Tipo |
|---|---|---|
| Dos sentidos (3) | Rack de dos sentidos, separador central, hueco entre lados | Sí/No y longitud |
| Poste y anotaciones (10) | Peralte, escala, estilo de cota, unidad del peso; las anotaciones y las vistas de cota | longitud, número, lista y Sí/No |
| Celda, por lado A o B (14) | Ancho, alto, peso, claro; posiciones de fondo de la celda; dibujar tarima; tope posterior; camas de la celda; cinco largueros (el último, peralte posterior); largo manual | longitud, número, conteo, lista y Sí/No |
| Seguridad | Por lado: tipo y saque del tope; bota, lateral, desviador y defensa | lista, longitud y Sí/No |

### 3.3 Lo que hay y lo que falta

- **Diseño y guardado.** Dinámico: `DynamicRackDesign`, guardado en `DynamicRackSystemDocument`, **sin** `[JsonExtensionData]`. Push Back:
  `PushBackDesign`, cuya `Structure` es un diseño de Dinámico, guardado en `PushBackDesignDocument`, con versión de esquema y
  `[JsonExtensionData]`. Los dos van en el mismo Xrecord del bloque que el Selectivo.
- **Sin resolvedor.** El editor escribe el diseño directo; `DynamicRackSystemResolver` solo lo pasa a geometría, y `PushBackResolver` lo
  reutiliza. Los manejadores de los dos sistemas ignoran el registro de variables a propósito.
- **Lo común, reutilizable.** `PropertyId`, los tipos de variable, el registro, la sesión y el estado de un vínculo, el control
  `LinkedPropertyEditor` y la forma del valor guardado.
- **Lo que cada sistema necesita propio.** Catálogo de filas y lugares; lectura y escritura de valores con sus ofertas de lista; resolvedor,
  inspección de vínculos, reconciliación y barrido; `PropertyValues` y subida de esquema en su documento; estado de vínculos en su borrador,
  en sus puertas y en su ventana; y una plantilla de campo vinculado en su XAML, que hoy no lo pintaría.
- **Lo que hoy rechaza otros sistemas.** El barrido de variables (`ProjectVariableScanProjection`), el descubrimiento de consumidores, la
  puerta del rack de la ventana, el ejecutor de cambios del Plugin y las sesiones de proyección por sistema.

## 4. Propuesta

La del [ADR-0064](../adr/0064-variables-en-dinamico-y-push-back.md): un catálogo de campos por sistema sobre las piezas comunes, cada
elemento su vínculo, los mismos tipos de variable, un resolvedor por sistema y guardado seguro.

## 5. Plan si el Owner acepta

| Lote | Qué | Por qué en ese orden |
|---|---|---|
| Base de Dinámico | Catálogo, resolvedor, guardado con subida de esquema, puertas, barrido y la plantilla del campo vinculado; con «Lo esencial» | Sin la base no se vincula nada; «Lo esencial» la prueba con medidas y conteos |
| Dinámico: frentes y celdas | Los campos por frente y por celda, con los peraltes del catálogo | Mismas reglas que los Lotes 04 y 13 del Selectivo |
| Dinámico: cama, avanzado y anotaciones | Rodillo, paso, freno, pendiente; avanzado; anotaciones y cotas | Listas y Sí/No |
| Dinámico: seguridad | Variantes, lados y por poste | Como los Lotes 09 a 11 |
| Push Back: base | Reutiliza las filas de Dinámico sobre `Structure`; dos sentidos y lados | Su estructura es la de Dinámico |
| Push Back: celdas por lado y seguridad | Lo suyo | Al final |

Cada lote con su CI, sus pruebas de sensibilidad, una revisión independiente y su guía de validación, como los del Selectivo.

## 6. Pruebas

Lote de documentos: la CI comprueba que la rama compila y pasa las pruebas; no hay código nuevo que probar.

## 7. Estado

**ADR-0064 aceptado por el Owner el 2026-12-15, con Q-1 a Q-5 contestadas.** El código empieza en el Lote 15.
