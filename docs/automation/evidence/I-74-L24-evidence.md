# Evidencia — integración de I-74-L24 (las variables de una plantilla, dentro de su tabla)

Fecha: 2026-12-18. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el lote. Corregida el mismo día: §7.

## 1. Órdenes del Owner

- Owner Validation: «Listo, funciona bien» ([decisiones](../decisions/I-74-L24.md) §8).
- Integración: «Sí, intégralo» ([decisiones](../decisions/I-74-L24.md) §9).

## 2. Qué entra

La rama `feature/i74-l24-variables-en-tabla-de-plantillas`, que salió de `main` `bc4b0e80` (Claim-Id `fdbef42f-d3af-447a-8018-2280c14b0cb8`). `main` no
avanzó mientras tanto, así que no hubo rebase.

## 3. El Candidato

- `FINAL_CANDIDATE_SHA`: `b0ac955da22a14531aa3b1f6821298fdc4c6fb80`.
- **CI de push:** ejecución `50240624139` sobre ese SHA, los cuatro trabajos en verde. Core: 23 252 pruebas = 22 849 correctas, 0 fallos, 403 omitidas. UI:
  4 510 = 4 462 correctas, 0 fallos, 48 omitidas.
- **Core Full en local**, sin filtro, sobre ese SHA con árbol limpio: 23 252 pruebas = 22 849 correctas, 0 fallos, 403
  omitidas (18 min). Se corrió después de la Owner Validation, no antes (§7).
- **UI Full en local: no se corrió.** Es una desviación de AGENTS.md («Pruebas», fila `FINAL_CANDIDATE_SHA`) y de
  WORKFLOW §11.5: la suite roba el foco y el Owner no había dejado libre la computadora. La
  reemplaza la corrida del CI sobre el mismo SHA.
- **Build Debug sobre ese SHA:** el Plugin, que compila también la UI, con 0 errores, en `D:\i74-l24-ov`. Es el DLL que validó el Owner, SHA-256
  `956B98156DA063D4C3C8E83001C6A277D07FEEEFF1C88B8F7B6E80A572AABC3D`.
- **Owner Validation** sobre ese DLL: APROBADA, sin detalle caso por caso. Smoke de la sesión: 6 de 6 ([decisiones](../decisions/I-74-L24.md) §7).

## 4. Del Candidato al cierre

Los commits posteriores al Candidato solo tocan `docs/` (`git diff --name-only b0ac955da..HEAD`).

## 5. Después

El commit de cierre, el merge en `main`, su CI y la cobertura del Candidato se registran en el tag `integration/I-74-L24` (WORKFLOW §11.6), que se crea
después de la limpieza.

## 6. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
| --- | --- |
| Arquetipo inicial / final | FOUNDATION EVOLUTION / FOUNDATION EVOLUTION |
| Rondas de Discovery y EXP | Una, en el contrato §3; sin EXP |
| Rondas Architect y modo | 0. Una revisión independiente al final, sobre `a56006fd2` (proceso corto) |
| Gates totales / verificables | Sin gates intermedios (proceso corto) |
| Full locales | Core: 2, sobre `a56006fd2` y sobre el Candidato. UI: 0 |
| Intentos de Candidato e invalidaciones | 1, sin invalidaciones |
| Intentos de CI y rojos no leídos | 8 corridas de push en la rama, todas verdes; cobertura del Candidato, 2 intentos; 0 rojos no leídos |
| Rondas del Owner | 1 de producto (Owner Validation), sin hallazgos |
| Desviaciones | Las de §7 |
| Invalidaciones de Freeze | No aplica: el lote no tiene Freeze |
| Hallazgos escapados después del merge | 0 de producto; los errores de registro de §7 |
| Duración activa del Owner | UNKNOWN (no declarada) |

## 7. Corrección de este registro (2026-12-18, ronda correctiva 1)

Orden del Owner: «Sí, corrígelos» ([decisiones](../decisions/I-74-L24.md) §10). El código y el DLL no cambian.

1. **Versión del proceso.** Este archivo decía «Workflow V1 (§4.5)». La unidad es V2: lo dicen su reclamo, su contrato y su tag, y su base `bc4b0e80` ya
   contiene el SHA efectivo (WORKFLOW §11.3, T4).
2. **Desviación que el tag no declaró.** El lote no ejecutó READY-01 a READY-09 ni pidió la conformidad de Architect y Coordinator (READY-06), y no tiene
   Freeze. Siguió el proceso corto que aprobó el Owner (CD-L03-05): un documento, pruebas automáticas, una revisión al final y su validación. Esa decisión no
   dice de forma expresa que sustituya a READY. `integration/I-74-L24` solo declara la suite UI en local.
3. **Orden de la evidencia local.** El lote se declaró listo para validar con la suite Core local de `a56006fd2`, anterior a los arreglos de la revisión. La
   del Candidato se corrió después de la validación del Owner. Pasó completa.
4. **Cierre documental.** Sobre `34f8c5dc9` no se corrió ninguna suite en local, solo su CI. Es lo que pide WORKFLOW §4.5, paso 4; la tabla de AGENTS.md
   («Cierre documental de iniciativa») pide también Core Full y UI Full. Las dos reglas no coinciden y esta ronda no lo resuelve.
5. **Faltaba la fila de métricas** (§6), y el contrato enlazaba su evidencia a su propio §8.

El tag publicado no se mueve (WORKFLOW §11.6). Si esta ronda se integra, `integration/I-74-L24-corr1` llevará la corrección.
