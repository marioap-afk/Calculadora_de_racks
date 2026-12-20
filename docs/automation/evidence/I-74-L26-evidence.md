# Evidencia — integración de I-74-L26 (un solo tipo de variable de número, con unidades)

Fecha: 2026-12-19. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el lote.

- **Unidad / iniciativa:** I-74-L26 / I-74. **Claim-Id:** `34b5e2a0-1b88-48af-a3bf-958bd922e7f4`.
- **Base del reclamo:** `main` `a2be103d0e765eb881f5fb39a0b9e7e08a03fb48`, que ya contiene el SHA efectivo de Workflow V2 (WORKFLOW §11.3, T4).

## 1. Órdenes del Owner

- Un solo DLL para validar los Lotes 25 y 26: «Sí, júntalos».
- Owner Validation: «Listo, funciona todo bien» ([decisiones](../decisions/I-74-L26.md) §9).
- Integración: «Sí, intégralos» ([decisiones](../decisions/I-74-L26.md) §10).

## 2. Qué entra

La rama `feature/i74-l26-variables-numericas-con-unidades`: las variables de longitud y de número son una sola clase, y las unidades van entre corchetes
([ADR-0080](../../adr/0080-un-solo-tipo-de-numero-y-unidades-entre-corchetes.md)). Entra después del Lote 25, cuyo cierre tomó con un merge: chocaron HANDOFF,
ROADMAP y el índice de ADR, y ningún archivo de código. También entra `TemplatePeralteWithUnitsTests`, la prueba que cruza los dos lotes.

## 3. El Candidato

- `FINAL_CANDIDATE_SHA`: `15a638ba4b4eca9f297197d59defcf5f262f768e`. Reemplaza a `8f623bf4d64694cd7a2bae88beb5d0b2eb549b08`, el que se entregó para validar, porque ahora
  contiene el Lote 25.
- **CI de push:** ejecución `50545947458` sobre ese SHA, los cuatro trabajos en verde. Core: 23 342 = 22 939 correctas, 0 fallos, 403 omitidas. UI: 4523 = 4475 correctas, 0 fallos, 48 omitidas.
- **Core Full en local**, sin filtro, sobre ese SHA con árbol limpio: 23 342 = 22 939 correctas, 0 fallos, 403 omitidas. Corrió a la vez que la del cierre del Lote 25, en
  otro worktree.
- **UI Full en local: no se corrió** (§5).
- **Build Debug** del Plugin, que compila también la UI, sobre ese SHA: 0 errores.

## 4. Owner Validation

APROBADA, sin detalle caso por caso, con un DLL que une los Lotes 25 y 26:
- **DLL:** `D:\i74-ov-l25-l26\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, SHA-256
  `156F5AAF31F33E422A75EF48FFE8C87324DB551348989A71FECC88164EE9D5D0`.
- **Commit:** `53fe208fb3eff0b90b14e624a1e547a549bb8329`, en la rama de prueba `experiment/ov-i74-l25-l26`. Fuera de `docs/`, es idéntico al Candidato
  (`git diff --stat 53fe208fb 15a638ba4 -- . ':!docs'`, vacío). CI de push `50467888223`, los cuatro trabajos en verde.
- **Guía:** [trece casos](I-74-L25-L26-ov-guide.md); los del Lote 26 son del 1 al 6, y el 12 cruza los dos lotes.

## 5. Desviaciones

1. **Owner Validation no repetida sobre el Candidato** (WORKFLOW §4.5.3). El commit validado tiene el mismo código, los mismos bloques y las mismas pruebas;
   solo cambian documentos y el SHA que se estampa en el DLL.
2. **UI Full en local**, en el Candidato y en el cierre: la suite abre ventanas y quita el foco de la computadora del Owner. Cuenta la del CI sobre el mismo SHA.
3. **Lo que el proceso corto no hace:** Discovery con DC-01 a DC-09, revisión del Architect, Freeze, y READY-01 a READY-09 con su conformidad.
4. **Merge en vez de rebase** al tomar el Lote 25: la rama estaba publicada y el Owner prohíbe forzar la subida.
5. **El contrato §8 y la Owner Validation de las decisiones copian SHA, corridas y conteos**, que en V2 van aquí (WORKFLOW §11.4). Se dejan como están.

## 6. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
| --- | --- |
| Arquetipo inicial / final y disparadores | FOUNDATION EVOLUTION / FOUNDATION EVOLUTION; M-04 y M-08 |
| Rondas de Discovery y EXP | 0 con el formato DC; el contrato §3 describe el diseño. Sin EXP |
| Rondas Architect y modo | 0. Una revisión independiente sobre `1719de867`, con un hallazgo medio y dos bajos, y su verificación sobre `3a2ae4271` |
| Gates totales / verificables | Sin gates intermedios (proceso corto) |
| Full locales | Core: 1 sobre el Candidato entregado, 1 sobre el de la integración y 1 sobre el cierre (va en el tag). UI: 0 |
| Intentos de Candidato e invalidaciones | 2: `8f623bf4d`, entregado para validar, y `15a638ba4`, que suma el Lote 25 |
| Intentos de CI y rojos no leídos | 6 corridas de push antes del cierre; 0 rojas |
| Rondas del Owner | 1 de producto (Owner Validation), sin hallazgos |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | UNKNOWN al cerrar |
| Duración activa del Owner | UNKNOWN (no declarada) |

## 7. Después

Los commits posteriores al Candidato solo tocan `docs/`. El cierre, su CI y su suite Core en local, el merge en `main`, su CI y la cobertura del Candidato se
registran en el tag `integration/I-74-L26` (WORKFLOW §11.6), que se crea después de la limpieza.
