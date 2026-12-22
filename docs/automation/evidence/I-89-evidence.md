# I-89 — Evidencia

## 1. Identidad

| Campo | Valor |
|---|---|
| Unidad / iniciativa | I-89, una sola unidad |
| Workflow | V2, proceso corto (solo documentación y su verificador local) |
| Rama | `codex/i89-capacidades` |
| Reclamo | `18b1a2a71`, `Claim-Id: ec7db564-2e9a-4677-84be-6d59e1a961b0`, base `aa6b06bf0` = `origin/main` en el reclamo |
| Clasificación | T4: posterior a `WORKFLOW_V2_EFFECTIVE_SHA`, base que lo contiene, sin pausa |
| Apertura | Caso (d) de WORKFLOW §2: orden del Owner coordinada por Codex. Bootstrap `3fd6486ef` |

## 2. Discovery (resumen)

- **Fuente.** Commit local de la auditoría `e8ec4f4f09139da8eaa85fe00cc4a8a3df3a0259` (padre `aa6b06bf0`). Se restauraron solo sus
  diez archivos, `CAPABILITIES.md`, `FEATURE-PARITY.md`, `NEW-SYSTEM-CHECKLIST.md` y `docs/paridad/`, en `ce9740e4d`. Los diez
  blobs son idénticos a los de la auditoría (MEASURED).
- **Fidelidad (MEASURED).**
  - Las filas de `A.psv` (28), `B.psv` (20) y `C.psv` (20) suman 68. Cada una tiene 14 campos y coincide celda a celda con las
    tablas de `FEATURE-PARITY.md` en estados, nota y evidencia.
  - Hay 11 columnas de sistema.
  - El checklist tiene 87 criterios: 68 funcionales, 5 de cierre (Q) y 14 controles (X). Los textos de los 68 coinciden con la
    matriz.
  - El generador nuevo reproduce byte a byte las tres secciones de la matriz restaurada.
- **Referencias (MEASURED).**
  - De las 269 rutas de evidencia citadas en los `.psv`, 265 resuelven en su SHA (`aa6b06bf0`, `a3ef02fbe` o `da6f3ca6a`). Las
    otras 4 son comodines o carpetas.
  - Todos los enlaces relativos de los documentos restaurados resuelven.
- **Cortes actuales (MEASURED, 2026-12-21).**
  - `main` = `aa6b06bf0`.
  - I-79 L15 = `a3ef02fbe`, el corte auditado.
  - I-88: Candidato `c868e6a9c`, que contiene `da6f3ca6a` y `2e3346805`. Desde `2e3346805` solo cambian un nombre accesible
    (XAML) y pruebas. La punta de la rama es `ad9242f05`, que solo añade evidencia.
  - I-90 (`codex/i90-vistas`), trabajo en paralelo. La matriz no lo anticipa.
- **Archivos evitados.** Se excluyó la unión de `git diff --name-only aa6b06bf0` contra I-79, I-88 e I-90. Fuera de `src/` y
  `tests/`, solo se comparte `docs/ROADMAP.md`, con una fila propia tras I-61.

## 3. Candidato

`FINAL_CANDIDATE_SHA = e8e90494e5a20a185595ad59197ae4d4fcee18c8`. Ronda anterior: `b9f5b4b03`, sustituida tras la revisión.

`git diff --name-only aa6b06bf0 e8e90494e` solo lista `AGENTS.md` y archivos bajo `docs/`. Ningún cambio en `src/`, `tests/`,
`assets/`, `eng/`, `deploy/` ni `.github/`.

| Evidencia | Resultado |
|---|---|
| `verificar-paridad.ps1` en el repositorio | OK, en pwsh 7.7.0 y Windows PowerShell 5.1: 68 × 11; 87 criterios (68 funcional, 5 cierre, 14 control) |
| `probar-verificar-paridad.ps1` | 35 de 35, en pwsh 7 y en 5.1 |
| Sensibilidad de la prueba | Al anular OMISION y ESTADO en el verificador fallan 7 casos. Al anular el rechazo de casillas casi correctas fallan 5. Después se restaura el verificador |
| Escenarios legítimos, en copias | V06 de SEL cambiado y regenerado, y un sistema nuevo con columna en A, B y C: el verificador da OK y la prueba pasa 35 de 35 |
| Core Full local sobre `e8e90494e`, árbol limpio, SDK 8.0.423, con el bloqueo común | 23731 superadas, 0 con error, 403 omitidas (24134 en total) |
| Core Full local sobre `b9f5b4b03` (ronda anterior) | El mismo resultado |
| UI Full local | En el cierre, sobre el Candidato exacto en copia limpia, 4184 superadas, 0 con error y 34 omitidas (sin Legacy) |
| CI push de `e8e90494e`, corrida 50953694503 | `success` en los seis jobs: Tests, Build UI, UI partes 1 y 2, UI Tests y Build Plugin |
| CI push de `b9f5b4b03`, corrida 50948321334 | `success` en los seis jobs |
| Builds Debug locales de UI y Plugin | En el cierre se compiló Plugin Debug con sus referencias, incluida UI. Cero errores. Los cuatro ensamblados llevan el SHA del Candidato |
| `git merge-tree` contra I-79 `a3ef02fbe`, I-88 `ad9242f05` e I-90 `b4a1fbf10` | Sin conflictos. El único archivo común es `docs/ROADMAP.md`, en filas separadas |

En la preparación del Candidato se siguió el proceso corto. El contrato §4 hizo de Freeze y no hubo una ronda separada de Architect/Coordinator. El cierre añade la comprobación local de UI y del build, y la verificación de integración sigue WORKFLOW §11.

## 4. Revisión independiente

Revisor de solo lectura, en dos rondas.

**Ronda sobre `b9f5b4b03`: CONFORME CON OBSERVACIONES.** Tuvo dos hallazgos importantes:

1. Las casillas con forma casi correcta se ignoraban en silencio.
2. La prueba fijaba datos vivos y se rompía con la primera actualización legítima.

Hubo además diez menores. Todos se corrigieron en `e8e90494e`, salvo uno: esta misma evidencia, que llega en este commit.

**Ronda sobre `b9f5b4b03..e8e90494e`: CONFORME CON OBSERVACIONES.** Los hallazgos quedan resueltos y no aparecen defectos
nuevos. Quedan tres límites menores que no se corrigen:

- Siguen sin detectarse una lista numerada (`1. [ ] C13 — …`) y un criterio sin casilla (`- C13 — …`).
- En una consola que no es UTF-8, la raya del mensaje de error puede verse como guion. El texto dice «raya U+2014».
- Si el texto de un criterio contiene `|`, ese error trae otro en cascada: `[CRITERIO]`, criterio inexistente.

La revisión no concede la conformidad del Owner.

## 5. Owner Validation

El 2026-12-22 el Owner dio la orden explícita de integrar I-89. La aprobación se limita a I-89. No se atribuye al Owner la ejecución de las pruebas. Sin AutoCAD. Guía reproducible sobre `e8e90494e` o un commit posterior que solo toque documentación:

1. `pwsh -NoProfile -File docs/paridad/verificar-paridad.ps1`: debe decir «Paridad OK: 68 criterios funcionales x 11 sistemas…».
2. `pwsh -NoProfile -File docs/paridad/probar-verificar-paridad.ps1`: debe decir «Casos: 35, fallidos: 0».
3. En una copia, cambiar una letra de estado en `docs/paridad/A.psv`. El paso 1 da `[DESINCRONIZADA]`. Con `-Escribir`, la matriz
   cambia en el resumen, en la lista del sistema y en la tabla, y el paso 1 vuelve a dar OK. Descartar la copia.
4. Leer WORKFLOW §4 «Paridad de capacidades», el párrafo de AGENTS y la línea de TEMPLATE §6. Comprobar que dicen lo acordado y
   que la matriz no cambió de contenido, solo ganó marcas, la vigencia y el procedimiento.

## 6. Pendientes y riesgos

- **Orden con I-90.** La matriz y el verificador solo existirán en `main` cuando se integre I-89. Si I-90 se integra antes, actualiza
  las filas V quien integre la matriz. Si se integra después, su cierre regenera la matriz. En cualquiera de los dos casos,
  conflicto en `docs/paridad/*.psv` ⇒ se resuelve el `.psv` y se regenera.
- **Orden con I-79 e I-88.** Entre I-79 e I-88 hay conflicto de código conocido (X04 y los registros), ajeno a I-89. Al integrarlas,
  las columnas PIC y VIG pasan a describir `main` y la vigencia de la matriz debe actualizarse.
- **No implementado.** El resto de las propuestas de CAPABILITIES §8 (X06, X12, el censo de despacho, el número del enum y el anexo
  de 38 ficheros) sigue siendo propuesta.

## 7. Métricas

Duración activa del Owner: UNKNOWN. La duración de la prueba del verificador se mide, no se declara: en esta máquina tardó del
orden de un minuto por intérprete.
