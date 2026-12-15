# ADR-0063: Partidas calculadas del BOM: cantidades con fórmula sobre las métricas del rack

- **Estado:** propuesto (2026-12-15). Lo decide el Owner; hasta entonces no se programa.
- **Fecha:** 2026-12-15
- **Decisores:** Owner del repositorio. Redactado por la sesión de I-77 (Claude).
- **Iniciativa relacionada:** I-77 — `architecture/bom-calculado` ([contrato](../initiatives/I-77-bom-calculado.md),
  [decisiones](../automation/decisions/I-77.md)).
- **Extiende a:** [ADR-0038](0038-motor-expresiones-parametricas-y-edicion-formula-aware.md) (núcleo de expresiones, D1 y D24) y
  [ADR-0049](0049-parametros-calculados-namespace-rack-y-resumen-de-proyecto.md) (métricas `Rack.*`, D5, D9 y D24). No reemplaza a ningún
  ADR.

## En pocas palabras

- **Hoy** el BOM cuenta lo que el rack dibuja. Lo que no se dibuja (anclas, tornillería, guías, flete…) no sale, o sale con una cantidad
  escrita a mano que no cambia cuando cambia el rack.
- **Con esta decisión** cada rack puede llevar **partidas calculadas**: una pieza y una fórmula para su cantidad, por ejemplo
  `Rack.Frentes * 2`. La fórmula se recalcula cada vez que se pide el BOM, con el rack como está.
- **Lo que notará quien usa RackCad:**
  - En la ventana RackCad, en el rack, una lista «Partidas del BOM» donde se añade una pieza y se escribe su cantidad como fórmula, con
    las métricas del rack (`Rack.Frentes`…) y las variables del proyecto.
  - El BOM del rack y el BOM total la incluyen, con la cantidad que da la fórmula, siempre entera.
  - Una fórmula que no se puede calcular no se cuenta en silencio como cero: el BOM lo dice.

## Contexto

- El Owner pidió «los campos calculados de BOM» (ID23). Su ejemplo: la cantidad de guías = `Rack.Frentes * 2`.
- **El motor ya existe.** ADR-0038 dejó un núcleo de expresiones que no depende de las variables del proyecto, pensado para que ID23 lo
  reutilice (D1, D24), y difirió `ROUND`, `CEILING` y `FLOOR` porque «su consumidor natural es ID23».
- **Las métricas ya existen, solo en memoria.** ADR-0049 hizo productivas `Rack.Frentes` y `Rack.FrentesVacios` en un contexto de rack
  (`RackComputedExpressionContext`, «la vía de ID23»), pero no persistibles: escribir una fórmula con `Rack.*` es un error de programación,
  y una versión que lee `"Namespace":"rack"` la trata como ilegible (D5, D9). Hoy solo el Selectivo las calcula; Dinámico, Push Back y
  Cantiléver las declaran no soportadas.
- **El BOM cuenta con enteros.** Cada línea tiene una cantidad entera (`BomLine.Quantity`). En el Selectivo, un elemento de seguridad sin
  regla de dibujo ya se cuenta con una cantidad escrita a mano (`SelectiveSafetySelection.Quantity`).
- El documento del rack conserva en su raíz los campos que no conoce (I-11): una versión anterior no borra una lista nueva al reescribirlo.

## Decisión propuesta

1. **Una partida calculada es del rack.** El documento del rack guarda una lista de partidas; cada una tiene su identidad (un GUID), su
   pieza y la fórmula de su cantidad. Viaja con el rack: al copiarlo, al duplicarlo y en una plantilla (ADR-0061; y en la biblioteca con
   vínculos de ADR-0057, que está en la rama del Lote 05 de I-74, sin integrar).
2. **La pieza** es una del catálogo (perfil, sección, elemento de seguridad), por su id. Si el Owner lo pide (P-2), también un texto libre
   con su categoría.
3. **La fórmula** usa el mismo motor y la misma gramática que las variables (ADR-0038): números, `+ - * /`, paréntesis, `MIN`, `MAX`,
   `ABS`, las variables del proyecto y las métricas `Rack.*` del rack de la partida. Se escribe en el mismo editor de fórmulas
   (`LinkedPropertyEditor`).
4. **`rack` pasa a ser persistible solo dentro de una partida.** El registro de variables y los vínculos de las propiedades no cambian: una
   variable sigue sin poder leer `Rack.*` (ADR-0049 D6). Una versión anterior que lee una partida con `Rack.*` no la entiende, y la
   conserva sin tocarla.
5. **La cantidad es entera.** El resultado se redondea hacia arriba (P-3); uno negativo, o que no se puede calcular (una métrica que el
   sistema no soporta, una variable rota), es un error visible en el BOM y en la ventana, nunca un cero.
6. **El BOM** del rack y el total suman cada partida como un componente más, con su pieza; las iguales se consolidan como las demás.
7. **Métricas.** Se amplía el catálogo de métricas del rack (I-63 D-05, «ampliarlo exige una enmienda o una iniciativa») con las que el
   Owner elija (P-4), cada una con su definición escrita. Primero solo el Selectivo.
8. **Lo que no cambia.** El editor clásico no gana partidas (ADR-0052). Los otros sistemas, después, cuando tengan sus métricas.

## Preguntas al Owner

| # | Pregunta | Recomendación |
|---|---|---|
| P-1 | ¿Las partidas son de cada rack, o reglas del proyecto que se aplican a todos los racks de un sistema («2 anclas por placa base» en todo el dibujo)? | De cada rack; para repetirlas, una plantilla. Las reglas del proyecto, después, si hacen falta. |
| P-2 | ¿Una partida puede ser un texto libre (por ejemplo «Flete»), o solo una pieza del catálogo? | Del catálogo, para que el BOM consolide por id; el texto libre, si lo necesitas. |
| P-3 | ¿Redondeo siempre hacia arriba, o elegible por partida? | Siempre hacia arriba: nunca falta una pieza. |
| P-4 | ¿Qué métricas del rack necesitas primero? | Frentes (ya está), fondos, niveles, postes, placas base, largueros y posiciones de tarima. |
| P-5 | ¿La cantidad a mano de un elemento de seguridad sin regla de dibujo puede ser también una fórmula? | Sí, en un segundo paso. |
| P-6 | ¿El BOM y el Excel marcan qué cantidades son calculadas? | Sí, en una columna. |

## Consecuencias

- Una versión anterior abre y dibuja el rack igual, y no cuenta sus partidas en el BOM.
- Cada métrica nueva es una definición que hay que escribir y probar (qué cuenta, por fondo o del rack, con o sin vacíos).
- El BOM depende de las variables del proyecto: si una variable cambia, cambia la cantidad la próxima vez que se pide el BOM. No se guarda
  el valor calculado (ADR-0038 rechaza cachearlo).

## Alternativas descartadas

- **Guardar la cantidad calculada.** Quedaría vieja al cambiar el rack: dos autoridades (ADR-0038, ALT-7).
- **Un motor de fórmulas propio del BOM.** ADR-0038 ya dejó el núcleo para esto.
- **Dejar que las variables lean `Rack.*`.** ADR-0049 lo descartó: un rack leería un valor que depende de sí mismo.
- **Admitir condiciones** (`IF`, comparadores). Fuera, como en ADR-0038.
