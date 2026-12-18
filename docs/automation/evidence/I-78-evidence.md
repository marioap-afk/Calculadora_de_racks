# Evidencia — I-78 (larguero de un solo lado en el Selectivo)

Fecha: 2026-12-18. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el trabajo.

- **Unidad / iniciativa:** I-78 / I-78. **Claim-Id:** `c5a83c5c-1da5-437b-9c6b-e074717ec085`.
- **Base del reclamo:** `main` `bc4b0e80c3240e76308a701911c781ac042239a3`, que ya contiene el SHA efectivo de Workflow V2 (WORKFLOW §11.3, T4).

## 1. Órdenes del Owner

«Quedó bien lo de los largueros, pero, quisiera que eso se integrara a main y apartir de ahí ya trabajamos con el mezzanine»
([decisiones](../decisions/I-78.md) §7).

## 2. Qué entra

La rama `feature/i78-larguero-de-un-lado`: el larguero de un solo lado por celda, «Ninguno» en las dos listas y las dos frontales de cada fondo
([ADR-0071](../../adr/0071-larguero-de-un-solo-lado-por-celda.md)). Los Lotes 2, 3 y 4 de I-78 no entran: el Owner los rechazó.

## 3. El Candidato

- `FINAL_CANDIDATE_SHA`: `207ec33cf10283c9ea6962f658c3840e1571893b`. Es `44162a6cc`, más `main` `97dfa7f69` (I-74-L24) con un merge (`525d21a30`), más el
  arreglo del nombre en las copias ([decisiones](../decisions/I-78.md) §7). El merge tuvo un choque, en `docs/ideas-futuras.md`; ningún archivo de código
  cambió en los dos lados.
- **CI de push:** ejecución `50345262276` sobre ese SHA, los cuatro trabajos en verde. Core: 23 304 pruebas = 22 901 correctas, 0 fallos, 403 omitidas. UI:
  4 514 = 4 466 correctas, 0 fallos, 48 omitidas.
- **Core Full en local**, sin filtro, sobre ese SHA con árbol limpio (`D:\i78-ov4`, SDK 8.0.423): 23 304 pruebas = 22 901 correctas, 0 fallos, 403 omitidas (23 min).
- **UI Full en local: no se corrió** (§5).
- **Build Debug** de la solución sobre ese SHA: 0 errores. DLL `D:\i78-ov4\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, SHA-256
  `562E1F1D25A82D616B0645B01966EA81F043E0070EAC5724244862B50BE3724E`.
- **Sin pantalla, con ese DLL**, en `accoreconsole` aislado: «Actualizar» con cuatro frontales (dos fondos, dos lados), al cambiar el lado de un nivel y al
  quitar un fondo, y la copia de cada lado con su nombre nuevo. 19 de 19 (con el DLL anterior al arreglo, 18 y un fallo).

## 4. Owner Validation

APROBADA sobre el DLL del Candidato anterior, `699fa4b7d` (SHA-256 `354CDC9EE7A048C6D3D54070C80C7ACED9DBB240563FE948B5C670375240B6DB`), sin detalle caso por caso.
Entre ese SHA y el Candidato, en `src/` y `tests/` entran los archivos de I-74-L24, que el Owner validó aparte («Listo, funciona bien», `b0ac955da`), y el
arreglo del nombre en las copias (tres archivos de código y uno de pruebas).

## 5. Desviaciones

1. **Owner Validation no repetida sobre el Candidato** (WORKFLOW §4.5.3). El Owner validó las dos mitades por separado y ordenó integrar (§4); el arreglo
   posterior no lo ha visto.
2. **UI Full en local**, en el Candidato y en el cierre: la suite abre ventanas y quita el foco de la computadora que el Owner está usando. Cuenta la del CI
   sobre el mismo SHA.
3. **Lo que el proceso corto no hace:** Discovery con DC-01 a DC-09, revisión del Architect, Freeze, y READY-01 a READY-09 con su conformidad.
4. **Merge en vez de rebase** al tomar `main`: la rama estaba publicada y el Owner prohíbe forzar la subida.
5. **`main` avanzó después del Candidato** con `b9df86d16` (I-74-L24, ronda correctiva 1), que solo cambia documentos. Se tomó con un merge en el cierre, sin
   repetir la ronda del Candidato (WORKFLOW §11.5, ruta R): entre el Candidato y el cierre solo cambian `docs/` y `AGENTS.md`. El cierre lleva su propio CI
   y su propia suite Core en local.
6. **El contrato §8 copia SHA, corridas y conteos**, que en V2 van aquí. Se deja como está.

## 6. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
| --- | --- |
| Arquetipo inicial / final y disparadores | FEATURE / FEATURE; M-04 y M-08 |
| Rondas de Discovery y EXP | 0 con el formato DC; el contrato §3 describe el diseño. Sin EXP |
| Rondas Architect y modo | 0. Dos revisiones independientes: `e878a333..f8cd9ac1`, seis hallazgos (cinco corregidos, uno anotado), y `3dfa1142..699fa4b7`, cuatro (uno corregido, tres anotados) |
| Gates totales / verificables | Sin gates intermedios (proceso corto) |
| Full locales | Core: 4 completas, sobre `29c4807e4`, `26cb05aa2`, `699fa4b7d` y el Candidato; las de `3d6702546` y `525d21a30` se cortaron al cambiar el código. UI: 0 |
| Intentos de Candidato e invalidaciones | 6: `29c4807e4` y `26cb05aa2` (los cambió el Owner al verlos), `3d6702546` (CI rojo, no se entregó), `699fa4b7d` (validado), `525d21a30` (la revisión halló el nombre de las copias) y `207ec33cf` |
| Intentos de CI y rojos no leídos | 13 corridas de push hasta el Candidato, 3 rojas (`f8cd9ac15`, `1814ce057`, `3d6702546`), todas leídas y corregidas |
| Rondas del Owner | 3 de producto: «Ninguno» en vez de una lista aparte; los dos lados del mismo fondo; aprobación |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | UNKNOWN al cerrar |
| Duración activa del Owner | UNKNOWN (no declarada) |

## 7. Después

La cobertura del Candidato se midió antes del merge: ejecución `50346012083`, `measured_sha` = el Candidato, artifact `17249647845`. Los commits
posteriores al Candidato solo tocan `docs/` y, por el merge de `main`, `AGENTS.md`. El cierre, el merge en `main` y su CI se registran en el tag
`integration/I-78` (WORKFLOW §11.6), que se crea después de la limpieza.
