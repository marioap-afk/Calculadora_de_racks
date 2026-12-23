# I-92 · Evidencia del candidato

## Identidad y alcance

- Unidad I-92, Workflow V2, rama `codex/i92-cortes-equivalentes`. Claim-Id `5e03f8cf-0ba6-454b-927f-49c2aef3d7cc`.
- Base `main` `136e9edda`. Arranque `e4a9bdc7f`. La rama incorpora `main` `bde2fb8fd` (cierre de I-91) con `41b791d66`, un merge `--no-ff`
  limpio que no cambia el contenido de I-91.
- **FINAL_CANDIDATE_SHA `9a2679a13ba55b0eadaee0fe1f0d3f8bc31a5014`**: candidato D-1. Reemplaza a `94cf37a8c`, que sigue más abajo como
  historia.
- Commits de D-1:
  - `23b6fdcad`: la numeración de los frentes no separa los cortes equivalentes.
  - `41b791d66`: main con I-91.
  - `f46fc3093`: D-1 resuelta y guía.
  - `9a2679a13`: revisión independiente.
- [Contrato, implementación y guía de validación (§6 y §7)](../../initiatives/I-92-cortes-equivalentes.md).
- [Decisiones y supuestos](../decisions/I-92.md): D-1 está resuelta en §4.
- Estado: el Owner validó el candidato conjunto OV23, que contiene I-92, y ordenó integrarlo el 2026-12-23 (§ «Integración conjunta OV23»).

## Integración conjunta OV23

- **Rama** `codex/ov23-conjunto`, desde `main` `bde2fb8fd`. Seis merges `--no-ff` sin conflicto, ningún archivo tocado por dos lotes:

  | Lote | Commit | Qué trae |
  |---|---|---|
  | I-92 | `eaeca2ea9` (código `9a2679a13`) | Cortes equivalentes en el panel común, con D-1 |
  | H213 | `12d322ee6` | Variables: avisa y deja resolver el nombre repetido al recuperar una variable eliminada |
  | H200 | `60d965a5e` (sobre `86759d456`) | RACKRENOMBRAR: buscar, «Solo con errores», contadores, «Siguiente error» y «Localizar» |
  | H179/H182 | `97a83f312` | Push Back: el rack nuevo genera el BOM y los dibujos una sola vez |
  | H119 | `e41766826` | Solo una prueba: el tope de 8 in cae en la rejilla del CPS |
  | H181 | `c405aa1be` | Push Back: el comparador del estado editable no reabre la línea base compartida |

- **Corrección del conjunto.** La CI [51325420316](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51325420316) de la
  punta `db6a473e8` falló dos veces en UI parte 2, en `H200RenameWindowTests`: su oyente de errores de binding recogía los de otras clases
  que corrían en el mismo hilo STA. `c3b99f0df` solo pone esa clase en una colección sin paralelismo, como `RealFocusWindowCollection`; la
  aserción y el producto no cambian.
- **FINAL_CANDIDATE_SHA `c3b99f0dfc1d9c70a1d538028f8722fcd7ae6969`.** Árbol limpio, con el candado de pruebas pesadas:

  | Comprobación | Resultado |
  |---|---|
  | Core sin Legacy | 23 863 aprobadas, 0 fallidas, 403 omitidas |
  | UI sin Legacy | 4 252 aprobadas, 0 fallidas, 34 omitidas |
  | Debug de UI y de Plugin | 0 errores. ProductVersion de los cuatro ensamblados `1.0.0+c3b99f0df…` |
  | CI de rama (push del SHA exacto) | [51331060492](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51331060492), seis trabajos aprobados |
  | Revisión independiente de la combinación (Claude, solo lectura) | Sin hallazgos |

- **H226** (`040f5c968`, verificador de paridad y su prueba, solo `docs/paridad/*.ps1`) entra encima en el merge local `6749438cb`.
  CI [51251142082](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51251142082) de `040f5c968`: seis trabajos aprobados.
  No cambia producto, así que no forma parte de lo validado en AutoCAD.
- **Owner Validation.** El Owner probó en AutoCAD el DLL Debug de `c3b99f0df` y lo aprobó en conjunto el 2026-12-23: «Ya lo probé y funciona
  bien todo». No se atribuyen resultados de pasos concretos de la guía.
- **Orden de integración:** «integra el candidato conjunto en main junto con H226» (chat, 2026-12-23).
- **Cierre documental:** este commit. Frente a `c3b99f0df` solo toca `docs/` y se acredita con su propia CI (ADR-0083). Paridad: V06 pasa a
  S en SEL, DIN, PB1, PB2 y CAN; `verificar-paridad.ps1` y `probar-verificar-paridad.ps1` en verde sobre este árbol.
- **Merge, CI de `main` y cobertura del Candidato:** en el tag anotado `integration/I-92`, que se crea después de las dos compuertas.
- **Desviaciones aceptadas:** proceso corto (el contrato hace de Discovery y Freeze, sin conformidad READY aparte); un solo candidato y una
  sola Owner Validation para seis lotes; H200, H213, H179/H182, H119 y H181 no son iniciativas y no tienen contrato ni tag propios.

### Riesgos residuales

- **I-92:** S-5 (cambio externo del catálogo con el editor abierto) y S-7 (el texto del panel no cambia con la numeración), más abajo.
- **H200:** «Localizar» (zoom, resaltado entre transacciones, espacio papel, vista bloqueada y `U`) no tiene prueba automática en AutoCAD
  real. El punto 3 de su revisión (resaltar referencias reasignadas) no se corrigió.
- **H179/H182:** la divergencia entre los dos pases es teórica y el respaldo «no válido y no nulo» no tiene una prueba propia.
- **H181:** una línea base cuyas cabeceras no se pueden copiar (viola D2) antes lanzaba y ahora compara como igual.
- **H119:** la prueba es sintética: la rejilla y el punto están escritos a mano.
- **Builds locales:** el aviso de entorno `missing config value GIT_CONFIG_VALUE_0` no viene del repo ni impide estampar el SHA.

## D-1: la numeración de los frentes

El Owner dio la orden el 2026-12-22: ignorar la numeración de los frentes al determinar los cortes equivalentes.

- **Qué se ignora.** Solo el texto de la etiqueta exacta que crea `SelectiveLateralBuilder.AddCorteAnnotations` para el número del propio
  poste (`SelectiveCorte.FrontNumber`). La firma la encuentra por referencia, nunca por cómo se lee.
- **Qué sigue contando.** El lugar, la altura y la vista de esa etiqueta, así como los números de nivel, el nombre del rack, las cotas y
  todas las piezas.
- **Qué no cambia.** El dibujo, la identidad, la elección individual, «Solo las que faltan» y el BOM. Cada corte, también el representante,
  dibuja su propio número.

## Comprobaciones del candidato `9a2679a13`

Todas se hicieron con el árbol limpio y con el candado de pruebas pesadas, sin detener procesos ajenos.

| Comprobación | Resultado |
|---|---|
| Core sin Legacy | 23 822 aprobadas, 0 fallidas, 403 omitidas |
| UI sin Legacy | 4 224 aprobadas, 0 fallidas, 34 omitidas |
| Debug de UI y de Plugin | 0 errores. El ProductVersion de los cuatro ensamblados es `1.0.0+9a2679a13…` |
| CI de rama (push del SHA exacto) | [51245945890](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51245945890), seis trabajos aprobados |
| CI de `f46fc3093` | [51244203513](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51244203513), seis trabajos aprobados |
| Revisión independiente de D-1 (Claude, solo lectura) | Sin hallazgos altos ni medios. Bajos B-1, B-3 y B-4 corregidos en `9a2679a13`; B-2 es esta evidencia |

Detalle de la revisión:

- **B-1.** El comentario de la firma no decía la excepción D-1.
- **B-2.** La evidencia seguía con el criterio antiguo.
- **B-3.** El Dinámico también numera en la frontal.
- **B-4.** Faltaban dos casos: doble profundidad numerada, y numeración sin nombre del rack ni números de nivel.
- **Comprobado y correcto:** la referencia de la etiqueta no se pierde ni se duplica entre el corte y el plan, y no hay falsas igualdades.
  El dibujo, el Plugin y el BOM tampoco cambian.

Paso no simultáneo: la Full local de `f46fc3093` se detuvo, porque la revisión cambiaba el candidato. Era un proceso propio y no quedaron
procesos residuales. Las Full se repitieron enteras sobre `9a2679a13`.

## Pruebas de D-1 y sensibilidad

- **Core: ocho pruebas `D1…` en `I92CutEquivalenceTests`.**
  - Con y sin numeración, en 30 cortes, salen los mismos tres grupos. El oráculo es independiente: el corte numerado dibuja exactamente
    una línea más, su número.
  - Un corte distinto queda aparte.
  - Un representante elegido a mano (26, 20 y 12) se dibuja con «26».
  - Con «Solo las que faltan», un grupo que ya tiene un corte en el dibujo no añade otro.
  - Solo cuenta como número del corte esa etiqueta: el lugar y la altura cuentan, y los números de nivel también. Una etiqueta que se lee
    igual pero no es esa cuenta entera, y la marca no choca con un «#» real.
  - Una etiqueta ausente o duplicada deja el corte sin firma.
  - Sin numeración, la firma no cambia.
  - Doble profundidad numerada.
  - Numeración sin nombre del rack ni números de nivel.
- **UI.** La conexión del Selectivo da con la numeración activada los mismos grupos que sin ella, y cada corte conserva su número.
- **Rojo.** Siete mutaciones (R1 a R7), cada una revertida; todas hicieron fallar las pruebas esperadas:
  - R1: comparar el número, como antes de D-1.
  - R2: ignorar el texto de toda anotación.
  - R3: quitar la etiqueta entera.
  - R4: buscarla por su texto.
  - R5: no exigir que esté exactamente una vez.
  - R6: el corte no expone su número.
  - R7: el número deja de dibujarse.
  - Las dos pruebas añadidas por la revisión fallan también con R1.

## Cruces de `9a2679a13`

Se calculó `git merge-tree` del candidato con cada rama:

| Rama | Resultado |
|---|---|
| `main` (`bde2fb8fd`) | Limpio |
| `feature/i79-l15-refuerzo-frente-y-seleccion` | Limpio |
| `feature/i88-l03-marco` | Limpio |
| `feature/i88-l02-columna` | Limpio |
| `feature/i88-columnas-y-vigas` | Limpio |
| `feature/i79-torres-de-picking` | Con conflictos. Ya los tiene contra `main` sin I-92 |

Respecto de `main`, I-92 solo añade su propia fila en `docs/ROADMAP.md`, que viene del arranque. No modifica `docs/paridad/A.psv`.

## Límites y pendientes

- **S-5.** El panel compara el borrador del editor. La puerta de AutoCAD reconcilia las variables y vuelve a leer el catálogo, de modo que
  un cambio externo del catálogo con el editor abierto podría separar lo comparado de lo dibujado. Lo cubre el paso 11 de la guía.
- **S-7.** El texto del panel no cambia con la numeración activada.
- Mezzanine, Picking, Viga, Cabecera y Cama siguen fuera del alcance: I-91, I-79 e I-88, o vistas sin cortes indexados.
- La guía del §7 (el paso 7 cubre D-1) se recorrió dentro de la Owner Validation global del candidato conjunto `c3b99f0df`; no se atribuye
  el resultado de ningún paso concreto.

## Historia: candidato `94cf37a8c` (antes de D-1)

- Comprobaciones:
  - Core sin Legacy: 23 798 aprobadas y 0 fallidas.
  - UI sin Legacy: 4 222 aprobadas y 0 fallidas.
  - Debug: 0 errores.
  - CI [51233234617](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51233234617): seis trabajos aprobados.
- Revisión independiente:
  - Dos hallazgos medios y seis bajos.
  - M2, B1, B4, B5 y B6 se corrigieron en `223658db3`.
  - B3, M1 y B2 quedaron documentados como S-2, S-5 y S-6.
- Fallo de CI:
  - La CI de `223658db3` ([51228703810](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51228703810)) falló en la guarda
    `TheCutOfARackIsPlannedByTheBuilderOfTheSystemsAndDrawnByTheSharedWriter`.
  - `94cf37a8c` la corrigió sin aflojarla: pasa en verde y falla con `Build` en lugar de `BuildForSystem`.
- Pruebas y sensibilidad:
  - `I92CutEquivalenceTests` tenía 21 pruebas antes de D-1. `I92InsertPanelTests` tiene 8. Hay una prueba propia en Push Back y otra en
    Cantilever.
  - Ocho mutaciones (M1 a M8) dieron rojo.
- En ese candidato, con «Numerar frentes» activado, los cortes no se agrupaban. D-1 lo cambia.
