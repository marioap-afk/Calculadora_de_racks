# I-93 — Discovery: qué hay hoy en el motor de secciones y qué necesita el lote 1

Unit: `I-93`. Workflow: V2. Discovery completo de unidad única (DC-01..DC-09 y EXP). Base comprobada: `2e47ceeccd203490d5af4d57b7bacbdb2660da67`, la punta de
`origin/main` al reclamar y al cerrar este documento. Contrato: [I-93](I-93-referencia-y-visor.md). Decisiones: [decisions/I-93.md](../automation/decisions/I-93.md).
Revisión: [I-93-coordinator-review.md](I-93-coordinator-review.md).

> **Para la sesión que escriba la tabla:** no uses este documento. Tus fuentes son las del diseño §5.2.

**Actualizado el 2026-12-25,** tras el dictamen de MG-R1 sobre la primera redacción del diseño. Cambian EXP-01, EXP-08, el tipo en DC-09 y la primera pregunta abierta. Lo demás no se volvió a investigar. Ese mismo día, con el
acuerdo de MG-R1 sobre la segunda, se cierra EXP-01.

Cada afirmación lleva su clase. `MEASURED`: observado ejecutando el código de la base sin modificarlo, o leyendo el código o el remoto en esta sesión.
`RECONSTRUCTED`: deducido de documentos, o declarado por otra sesión. `INFERENCE`: conclusión razonada. `UNKNOWN`: no se sabe.

**Cómo se midió.** Programas desechables en Linux que llaman a `RackCad.Application` compilada desde la base, y cuentas aparte en Python que solo parten de
las medidas de las piezas. Nada de eso está en el repositorio ni es la tabla del lote. Un cálculo de otra sesión (MG-R1) se cita como suyo.

## DC-01 — Comportamiento observable actual

| Hecho | Clase | Evidencia |
|---|---|---|
| El motor recibe una sección, un nivel de detalle, un largo, un giro, un espejo y una colocación, y devuelve una lista de curvas con papel, puntos y marca de cierre | MEASURED | `StructuralSectionPlanBuilder.cs:45`; `StructuralSectionRepresentationPlan.cs:74-107`, `:173-239` |
| Orden de las operaciones: espejo `x → −x`, giro antihorario, posición a lo largo, colocación y proyección | MEASURED | `PrismaticSectionInstance.cs:91`; `StructuralSectionPlanBuilder.cs:317`; `Spatial3D.cs:219-224`; `SectionViewpoint.cs:103` |
| Cuatro vistas fijas y una libre, siempre en proyección ortográfica y sin ocultar líneas | MEASURED | `SectionViewpoint.cs:57-86`; ADR-0022 §13 y §14 |
| Los seis casos de la propuesta, con el caso 6 en el origen (8, 16, 32), dan 147 trazos en 24 dibujos: 11 en Sección, 35 en Longitudinal X, 37 en Longitudinal Y y 64 en Isométrica. Coinciden con las cuentas hechas desde las medidas, con la regla de comparación de MG-R1 y sin ninguna excepción | MEASURED | Programa desechable. Diferencia máxima en extremos de recta, 7.6e-15 in |
| Con el caso 6 en el origen anterior, (10, 20, 30), la isométrica entrega 8 trazos donde hay 7, con 9.3897 in de largo repetido | MEASURED | El mismo programa. Las otras tres vistas salen bien |
| En detalle `Simplified`, el ángulo son seis esquinas vivas, sin arcos y sin el aviso `SG_TOE_ROUNDING_NOT_PUBLISHED` | MEASURED | Salida del motor en los casos 3, 5 y 6; `AngleSectionGeometryBuilder.cs:85-108` y `:149-161` |
| La ventana de secciones de RackCad pide por defecto `Tabulated`, así que allí el ángulo sale con curvas | MEASURED | `StructuralSectionInspectorState.cs:141` |
| La mayor separación entre un tramo recto y su arco es 0.00095 in, menor que la tolerancia de 0.001 | MEASURED | Programa desechable; `StructuralSectionPlanBuilder.cs:19` |

Avisos que da el motor en los seis casos (`MEASURED`): ninguno en el 1; `SG_TOE_ROUNDING_NOT_PUBLISHED`, `SG_CHANNEL_FLANGE_TAPER_NOT_MODELLED` y
`SG_CENTRED_WITH_TABULATED_CENTROID` en el 2; `SG_CENTRED_WITH_TABULATED_CENTROID` en 3, 5 y 6; `SG_HSS_CONTOUR_USES_NOMINAL_THICKNESS` en el 4.

### El caso 6 en su nuevo origen

MG-R1 propuso (8, 16, 32) a partir de cuentas propias que imitan el motor. Aquí se reprodujo **en el motor**, y se midió qué tan firme es:

| Comprobación | Clase | Resultado |
|---|---|---|
| Esquinas en el mundo | MEASURED | En `X = 8` y `X = 20`: (Y, Z) = (18, 33), (18, 29), (17.5, 29), (17.5, 32.5), (12, 32.5) y (12, 33). Iguales a la cuenta a mano |
| Tamaño y número de trazos por vista | MEASURED | Sección 12 × 6 y 5; Longitudinal X 4 × 6 y 1; Longitudinal Y 4 × 12 y 5; Isométrica 12.7279 × 10.6145 y 7. No cambian con el origen |
| Por qué aquí no se repite la línea | MEASURED | En la isométrica solo E1 y E4 comparten recta. Con este origen las dos salen iguales hasta el último decimal. Con el anterior difieren en él y el motor las separa |
| Sensibilidad al último decimal | MEASURED | El giro de 90° es la única trigonometría del caso. Movido hasta 14 pasos del último decimal en cada sentido, las cuatro vistas siguen bien. A 15 y 16 pasos, en un sentido, reaparece la línea repetida |
| Otros orígenes con los mismos ejes | MEASURED | De 1 728 combinaciones, 807 repiten línea. MG-R1 obtuvo 52 de 64 con otra selección |
| Resultado en Windows | UNKNOWN | Se sabrá al ejecutar las pruebas allí. Las demás cuentas del caso son sumas, productos, divisiones y raíces, iguales en las dos plataformas (INFERENCE) |

Conclusión (`INFERENCE`): el origen nuevo sirve y tiene margen, pero ningún origen lo garantiza por diseño. Si la línea reaparece, la comparación tiene que fallar.

## DC-02 — Quién manda en cada regla

| Regla o valor | Dueño en el código | Norma |
|---|---|---|
| Contorno de cada familia | `WSectionGeometryBuilder`, `ChannelSectionGeometryBuilder`, `AngleSectionGeometryBuilder`, `HssRectangularSectionGeometryBuilder`, `SSectionGeometryBuilder`, a través de `StructuralSectionGeometryFactory.Build` (`:67`) | ADR-0022 §2, §8 a §12; ADR-0023 para la familia S |
| Largo, giro, espejo y colocación | `PrismaticSectionInstance` (`:53`, `:91`) y `LocalFrame3D` (`Spatial3D.cs:117`) | ADR-0022 §4 |
| Cámara y proyección | `SectionViewpoint` | ADR-0022 §13 |
| Plan del dibujo, papeles y arcos en tramos | `StructuralSectionPlanBuilder` y `StructuralSectionRepresentationPlan` | ADR-0022 §7, §14, §14.b y §15 |
| Unión de líneas de la misma recta | `SectionProjectionCanonicalizer` (`:185-211`, tolerancia 1e-7) | ADR-0022 §15.b |
| Tolerancias | `GeometryTolerance` (`Vector2D.cs:90-93`) y `DefaultChordTolerance` | ADR-0022 §15 |
| Que no nazca otro inspector dentro de RackCad | — | ADR-0023 §6 y decisión 23 de [I-36D](../automation/decisions/I-36D.md) |
| Permiso del visor aparte | — | [Decisión de I-93](../automation/decisions/I-93.md) §1, conforme a esas normas |

ADR-0003, 0005, 0006, 0012, 0020, 0022, 0023 y 0024 están aceptados en la base (`MEASURED`). La regla vigente es **un solo plan**: ni el visor ni la tabla la cambian.

## DC-03 — Datos guardados

- `MEASURED`: el plan, el contorno y la instancia no se guardan en ningún documento. Los diseños guardan identificadores y medidas, y el dibujo se vuelve a calcular.
- El lote no lee ni escribe documentos de RackCad, Xrecord ni proyectos. No hay formato antiguo que respetar ni campos desconocidos que conservar.
- Lo único que aparece en disco es la tabla, que es un dato de prueba versionado, y la página, que se genera y no se versiona. Ninguna promete compatibilidad.

## DC-04 — Camino de la entrada al dibujo

`MEASURED`, hoy en RackCad: sección del catálogo → `StructuralSectionGeometryFactory.Get` → `PrismaticSectionInstance.Create` → `StructuralSectionPlanBuilder.Build` →
vista previa en `StructuralSectionPreview` o entidades en `StructuralSectionMaterializer`.

El visor usa el mismo tramo central, con piezas inventadas en lugar del catálogo: definición de la pieza → `StructuralSectionGeometryFactory.Build`, que no guarda
copias → `Create` → `Build` → página. No pasa por la interfaz ni por el Plugin.

## DC-05 — Quién usa el motor

Búsqueda por nombre de los seis tipos centrales en todo `src/`, `tests/` y `tools/` (`MEASURED`): 6 archivos en su propia carpeta, 19 más en Application, 9 en la
interfaz, 6 en el Plugin, 37 de pruebas Core y ninguno en `tools/`. La interfaz también se prueba, a través de su ventana.

| Consumidor | Qué pide | ¿Coloca piezas? | ¿Isométrica? |
|---|---|---|---|
| Ventana y página de secciones, y `RACKSECCION` | Las cuatro vistas fijas, con giro y espejo | No: colocación nula (`StructuralSectionInspectorState.cs:169-178`) | Sí |
| Cantilever | Vistas a lo largo de los ejes y un corte (`CantileverViewPlanBuilder.cs:211-219`, `:571`, `:882`) | **Sí** | No |
| Viga de acero de I-88 | Solo el contorno `Tabulated` (`SteelBeamSection.cs:162`) | No | No |

**Hueco de la búsqueda:** se buscó por nombre de tipo; un uso solo a través de un tipo intermedio no aparece. No afecta al lote, que no cambia ningún contrato.
**UNKNOWN:** si Cantilever repite alguna línea por el mismo defecto. Coloca piezas y tiene brazos y riostras inclinados. El lote no lo necesita, y queda anotado.

## DC-06 — Pruebas y guardas de hoy, y lo que no cubren

| Qué protege | Prueba | Qué deja fuera |
|---|---|---|
| Que ninguna arista se dibuje dos veces | `StructuralSectionWireframeIntegrityTests.NoEdgeIsDrawnTwice` (`:210`) | Solo piezas sin colocar y vistas longitudinales, y solo aristas iguales de punta a punta. No ve un solape parcial, ni la isométrica, ni una pieza colocada |
| Tamaño y número de líneas en las vistas | `StructuralSectionProjectionTests` | Comprueba cajas y recuentos, no dónde cae cada esquina |
| Contornos del catálogo | `StructuralSectionGeometryTests`, `StructuralSectionGeometrySentinelTests`, `StructuralSectionSFamilyTests` | No pasan por espejo, giro y colocación a la vez |
| Cuatro DLL y ningún material de Autodesk en el paquete | `eng/ci/verify-autocad-references.ps1` y `deploy/verify-bundle.ps1` | — |
| Que una herramienta de `tools/` quede fuera del producto | `StructuralAnalysisComparisonToolTests.cs:440-464`, para RamTool | Es específica de RamTool. El visor necesita la suya |

`RECONSTRUCTED`, declarado por la sesión MG-03: provocó quince errores en copias desechables del motor y las pruebas de hoy dejaron pasar siete. No se repitió aquí.
El lote añade justo lo que falta: posición de cada esquina, papel, cierre, y líneas repetidas, partidas o con huecos.

**La lista completa de MG-03.** MG-R1 pidió contrastarla. Su registro, leído en esta sesión, la conserva entera (`MEASURED`): espejo ignorado; espejo en otro eje; giro antes que
espejo; falta una línea interior; faltan todas las interiores; isométrica, Longitudinal X y **Longitudinal Y** un 1 % mayores; Sección y Longitudinal X reflejadas; isométrica
desde otro lado; pared de diseño en el tubo; líneas largas corridas en la isométrica; arcos por cuerdas; y una línea de más. El que faltaba por identificar es el de la
**Longitudinal Y**. Los quince están en la lista propia del [diseño](I-93-freeze.md) §7.

## DC-07 — Archivos compartidos y ramas activas

`MEASURED` el 2026-12-25 a las 17:22 UTC, con las ramas del remoto comparadas contra la base:

| Archivo del lote | ¿Lo cambia otra rama? |
|---|---|
| `docs/ROADMAP.md` | Sí, casi todas. Aquí solo se añade una fila |
| `RackCad.sln`, `tests/RackCad.Tests/RackCad.Tests.csproj`, `docs/ideas-futuras.md`, `tools/` | Ninguna |
| Carpetas del motor (`StructuralSections/Geometry` y `Geometry`), ADR-0020 a 0024 | Ninguna, y este lote tampoco |

- **I-94** (`fix/proteccion-referencias-autocad-ci`) trabaja en la protección de ADR-0003: normas, guarda y `docs/ROADMAP.md`. No comparte ningún otro archivo con este lote.
- **I-79** está en curso y no toca el motor. **T6-LG** y la rama de **I-66** no tienen commits nuevos desde noviembre y octubre, y están muy por detrás de `main`. Importan para el lote 2, no para este.

## DC-08 — Fundaciones

[FOUNDATIONS](../FOUNDATIONS.md) no tiene entrada para la geometría de secciones (`MEASURED`). Se comprobó directamente contra ADR-0022, ADR-0023, el código y las pruebas:
está integrada, tiene ADR aceptado y otro sistema la usa (Cantilever). Se **consume** tal como está; no se amplía ni se crea ninguna.

Hay dos desacuerdos entre ADR y código. Se tratan en EXP-01.

## DC-09 — Materialidad y tipo de iniciativa

| ID | Estado | Por qué |
|---|---|---|
| M-01 | No activado | El motor sigue siendo la única autoridad. La tabla es un dato de prueba que nada de `src/` lee, y una guarda lo vigila |
| M-02 | No activado | Ningún formato guardado cambia |
| M-03 | No activado | RackCad dibuja igual. El visor no está en el producto |
| M-04 | No activado | Ningún fallo del producto cambia |
| M-05 | No activado | Ningún contrato usado por otros cambia |
| M-06 | No activado | No hay puntos de extensión nuevos |
| M-07 | No activado | Es una herramienta con un fin, no un mecanismo general |
| M-08 | No activado | Un visor aparte rozaba ADR-0023 §6 y la decisión 23 de I-36D. El permiso escrito del Owner lo resuelve sin cambiar ningún ADR. La punta del ángulo queda fuera |

**Tipo: EXTENSION,** ratificado por MG-R1 el 2026-12-25. Consume una fundación integrada y no activa ningún disparador. Si el diseño necesitara cambiar `src/`, habría que volver a decidir.

## Expansiones

| ID | Resultado | Motivo |
|---|---|---|
| **EXP-01** | **Abierta y cerrada.** C-1 y C-2, clase B | Dos contradicciones entre ADR y código. Detalle abajo |
| EXP-02 | No se activa | Cada regla tiene un dueño (DC-02) |
| EXP-03 | No se activa | No hay datos guardados que localizar (DC-03) |
| EXP-04 | No se activa | Hay consumidores a más de un salto (Cantilever), pero el lote no cambia ningún contrato |
| EXP-05 | No se activa | La unión de líneas en piezas colocadas no tiene hoy prueba, pero se sabe cómo probarla: es la comparación de este lote |
| EXP-06 | No se activa | El lote no cambia fallos del producto. Los de la herramienta los fija el [diseño](I-93-freeze.md) §4 |
| EXP-07 | No se activa | Ninguna rama activa toca el motor (DC-07) |
| **EXP-08** | **Abierta y cerrada** | El visor hace visible un defecto que ya existía: la línea repetida |
| **EXP-09** | **Abierta y cerrada** | M-08 era dudoso hasta tener el permiso del visor y sacar la punta del ángulo. Hoy no se activa |

### EXP-01 — Contradicciones

**C-1. Punta del ángulo.** Pregunta: ¿usa el lote la regla que contradice los ADR?

- ADR-0022 §11 prohíbe inventar el radio de la punta, y ADR-0023 §4 dice que cada punto del ángulo sale de un dato publicado o de una regla de ADR-0022. El código, en
  `Tabulated`, redondea la punta con un radio que no es ninguna de las dos cosas (`AngleSectionGeometryBuilder.cs:105-108` y `:181`). `MEASURED`.
- Los tres ángulos del lote piden `Simplified`. Con ese nivel el filete vale 0 y se usa `BuildSharp`; `ToeRadius` no se llama. `MEASURED`: seis esquinas y sin aviso de punta.
- El catálogo queda fuera, así que ninguna otra pieza del lote pasa por esa regla.
- **Clase B.** La confirmó la coordinadora y la ratificó MG-R1 el 2026-12-25.

**C-2. Línea repetida.** Pregunta: con el caso 6 movido, ¿depende algo del lote de la línea que el motor repite?

- ADR-0022 §15.b dice que el motor une dos líneas de la misma recta, también en la isométrica. El código ordena las rectas por su valor exacto y solo compara cada una con la primera del
  grupo en curso (`SectionProjectionCanonicalizer.cs:185-211`). Si dos rectas iguales difieren en el último decimal, otra puede quedar en medio y no se unen. `MEASURED`.
- **En los 24 dibujos con tabla no aparece.** `MEASURED`. Si aparece en uno, la regla da rojo y el trabajo se detiene.
- **En los 312 sin tabla sí aparece,** en unos pocos del caso 6 (EXP-08). `MEASURED`.
- **La primera redacción decía aquí que ningún resultado del lote dependía de ella, y no era cierto.** INV-14 pedía que el paso de 45° fuera igual a la isométrica, y el motor repite la línea en uno y no
  en el otro según cómo se escriba la dirección. Lo señaló MG-R1 (F-01 y F-02).
- **En la segunda redacción, ninguna prueba ni veredicto depende de qué dibujos la tienen** (`INFERENCE`, del texto del [diseño](I-93-freeze.md)). INV-14 compara los ejes de cámara, no los trazos. INV-18 comprueba el
  aviso contra el largo repetido de cada dibujo, sin lista ni número fijo. La línea repetida solo se ve como información.
- **Clase B, con condiciones.** MG-R1 no la ratificó sobre la primera redacción y sí sobre la segunda, el 2026-12-25 ([dictamen](I-93-architect-review-v2.md) §1.3). Vale solo con el caso 6 en (8, 16, 32) y sin excepciones en la
  comparación. Si la línea aparece en uno de los 24 dibujos con tabla, en Linux o en Windows, deja de valer y el lote se detiene.

### EXP-08 — Dónde se ve la línea repetida en el visor

Área: los dibujos que la página puede enseñar. Criterio de salida: saber en qué piezas aparece y decidir cómo se dice.

`MEASURED`, en el motor y en Linux: de 1 344 dibujos (seis casos, cuatro giros, espejo sí o no, cuatro vistas y 24 pasos de cámara) solo repite líneas el caso 6, en 15. La página enseña 336 de ellos, con la vuelta de
cámara solo en la posición declarada. **Cuántos de esos 336 repiten depende de cómo se escriba la misma dirección de cámara,** aunque los ejes solo cambien en el último decimal:

| Cómo se escribe la dirección del paso | De quién es | Dibujos con línea repetida |
|---|---|---|
| Como la fija el [diseño](I-93-freeze.md) §3 | Motor, `MEASURED` | **Tres:** la isométrica sin espejo a 0° y a 180°, y el paso de 135°. 9.3897 in cada uno |
| Con la inclinación sacada de un arcotangente | Motor, `MEASURED` | **Cuatro:** las dos isométricas, y los pasos de 45° (9.3897 in) y 180° (4.0705 in) |
| Cálculo de MG-R1 que imita el motor | Declarado por MG-R1, `RECONSTRUCTED` | **Tres,** los mismos de la primera fila |

La primera redacción decía «cuatro de 336». Era una medida del motor, pero con la segunda forma, que no es la que el diseño escribe. Ninguno de estos dibujos tiene tabla. En Windows no se ha medido.

El dibujo se ve igual, porque la línea cae encima de sí misma. La página enseña el largo repetido y, si pasa de 1e-7 in, dice que es un defecto conocido del motor. No se tapa ni se limpia.

## Preguntas abiertas

| Pregunta | Clase | Quién la cierra |
|---|---|---|
| ¿Salen los mismos trazos en Windows? | UNKNOWN | Las 24 comparaciones en Windows, antes de cerrar G3, y la suite Core al cerrar el lote |
| ¿Repite Cantilever alguna línea? | UNKNOWN | Fuera del lote. Anotado en [ideas futuras](../ideas-futuras.md) |
| ¿Dan rojo los errores de la lista dentro del motor? | UNKNOWN | Después del Freeze, en una copia desechable. Hoy la diferencia está calculada, no provocada |

Ninguna impide diseñar.
