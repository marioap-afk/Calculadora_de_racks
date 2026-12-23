# I-92 · Evidencia del candidato

## Identidad y alcance

- Unidad I-92, Workflow V2, rama `codex/i92-cortes-equivalentes`. Claim-Id `5e03f8cf-0ba6-454b-927f-49c2aef3d7cc`.
- Base `main` `136e9edda`. Arranque `e4a9bdc7f`.
- FINAL_CANDIDATE_SHA `94cf37a8c42f0b43fa0acdfac679e497737aca86`.
- Commits: `2bef3dd76` (implementación y pruebas), `223658db3` (revisión independiente) y `94cf37a8c` (guarda de I-72 A-9 que sigue la
  composición del corte hasta Application).
- [Contrato, implementación y guía de validación (§6 y §7)](../../initiatives/I-92-cortes-equivalentes.md).
- [Decisiones y supuestos](../decisions/I-92.md).
- Estado: **candidato listo para la validación del Owner en AutoCAD. Sin integrar.** V06 no se marca entregada ni la iniciativa se cierra
  hasta que se autorice la integración.

## Comprobaciones del candidato

Todas se hicieron sobre `94cf37a8c` con el árbol limpio y con el candado de pruebas pesadas, sin detener procesos ajenos.

| Comprobación | Resultado |
|---|---|
| Core sin Legacy | 23 798 aprobadas, 0 fallidas, 403 omitidas |
| UI sin Legacy | 4 222 aprobadas, 0 fallidas, 34 omitidas |
| Debug de UI y de Plugin | 0 errores |
| CI de rama (push del SHA exacto) | [51233234617](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51233234617), seis trabajos aprobados |
| Revisión independiente (Claude) | Dos hallazgos medios y seis bajos. M2, B1, B4, B5 y B6 corregidos en `223658db3`. B3, M1 y B2 quedan documentados como S-2, S-5 y S-6 en las decisiones |

La CI de `223658db3` ([51228703810](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51228703810)) falló en una sola
prueba, `TheCutOfARackIsPlannedByTheBuilderOfTheSystemsAndDrawnByTheSharedWriter`. Esa guarda buscaba la composición del corte en el
servicio de dibujo, de donde I-92 la había movido. La Core Full local de ese SHA dio el mismo y único fallo, y su UI Full pasó
(4 222 aprobadas). `94cf37a8c` corrige la guarda sin aflojarla. Se comprobó en verde (20 de 20) y en rojo, cambiando `BuildForSystem` por
`Build` en la composición compartida.

## Pruebas propias y sensibilidad

- Core:
  - `I92CutEquivalenceTests`, 21 pruebas. Cada sistema se contrasta con un oráculo independiente: las instancias aplanadas o las curvas
    del plan.
  - Una prueba nueva en `RackCadPushBackEditorTests` (Push Back de uno y dos sentidos).
  - Una prueba nueva en `RackCadCantileverWindowTests` (estaciones iguales).
- UI: `I92InsertPanelTests`, 8 pruebas (modelo de vista, vista WPF a 340 px y conexión con Selectivo y Dinámico).
- Ocho mutaciones (M1 a M8), cada una revertida y recompilada después. Todas hicieron fallar las pruebas esperadas:
  - sin grupos;
  - firma sin texto;
  - sin descartar repetidos;
  - «Solo las que faltan» ignorado;
  - editores de Selectivo, Push Back y Cantilever sin firmas;
  - firma de Cantilever sin puntos.

## Cruces

Se calculó `git merge-tree` del candidato con cada rama:

| Rama | Resultado |
|---|---|
| `main` | Limpio |
| `feature/i91-cotas-mezzanine` | Limpio |
| `feature/i79-l15-refuerzo-frente-y-seleccion` | Limpio |
| `feature/i88-l03-marco` | Limpio |
| `feature/i88-l02-columna` | Limpio |
| `feature/i88-columnas-y-vigas` | Limpio |
| `feature/i79-torres-de-picking` | Con conflictos. Ya los tiene contra `main` sin I-92 |

El único archivo que I-92 comparte con esas ramas es `docs/ROADMAP.md`, y lo trae cada una desde su propia base. I-92 no lo modifica, ni
modifica `docs/paridad/A.psv`.

## Límites y pendientes

- **D-1 (decisión del Owner).** Con «Numerar frentes», cada corte del Selectivo dibuja su número de poste y no se agrupa. Esa opción está
  apagada por defecto. El candidato mantiene este criterio estricto.
- **S-5.** El panel compara el borrador del editor. La puerta de AutoCAD reconcilia las variables y vuelve a leer el catálogo, de modo que
  un cambio externo del catálogo con el editor abierto podría separar lo comparado de lo dibujado. Lo cubre el paso 11 de la guía.
- Mezzanine, Picking, Viga, Cabecera y Cama siguen fuera del alcance: I-91, I-79 e I-88, o vistas sin cortes indexados.
- La validación en AutoCAD con la guía del §7 queda pendiente del Owner. Hasta entonces no se atribuye ningún resultado en AutoCAD.
