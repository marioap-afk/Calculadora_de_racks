# I-94 — Proposal V3: los paquetes de AutoCAD solo en el trabajo autorizado del CI

Frozen: NO

Unidad: `I-94`. Workflow: V2. Arquetipo propuesto: FOUNDATION EVOLUTION (M-04, M-08). Base: `2e47ceec`.
Autoridad: [decisión del Owner](../automation/decisions/I-94.md) y [ADR-0003](../adr/0003-referencias-autocad-para-ci.md).
Discovery y mediciones: [evidencia](../automation/evidence/I-94-evidence.md). Prototipo, **no aplicado al repositorio**:
[parche](../automation/evidence/I-94/prototipo-v3.patch), con la guarda, el arnés y su llamada. Ensayos de laboratorio:
[mutaciones](../automation/evidence/I-94/ensayo-mutaciones-v3.ps1) y [llamada](../automation/evidence/I-94/ensayo-llamada-v3.ps1).

Sustituye a la [V2](I-94-proposal-v2.md), que se conserva sin cambios, igual que la [V1](I-94-proposal-v1.md). Las diferencias y la respuesta a cada
hallazgo están en el [paquete V3](I-94-architect-package-v3.md).

## 1. Resultado

Pedir `UseAutoCADNuGetReferences=true` fuera del trabajo «Build Plugin without AutoCAD» falla con un mensaje propio antes de que NuGet pida ningún
paquete **de AutoCAD**. Tampoco se puede compilar el Plugin con copias que ya estuvieran en la máquina. El modo normal y el trabajo autorizado no
cambian.

La guarda solo responde de los paquetes de AutoCAD. Las solicitudes de otras dependencias, como las de los proyectos de pruebas, no son asunto suyo:
pueden ocurrir antes o después del rechazo y no lo contradicen.

ADR-0003 sigue siendo la autoridad. La guarda la aplica, no la amplía: no toca versiones, origen, aislamiento, metadatos ni las catorce
restricciones.

## 2. Diseño

Tres piezas en `src/RackCad.Plugin/RackCad.Plugin.csproj`:

1. **La referencia no se declara** si falta el contexto autorizado. Hoy basta la propiedad; pasa a exigir las dos cosas.
2. **`RACKCAD0301`.** Un target en `InitialTargets`, que MSBuild ejecuta antes que cualquier otro del proyecto, incluidos los internos de `Restore`.
   Si se pidió la propiedad sin contexto autorizado, falla ahí. Dentro de Actions dice además qué contexto recibió.
3. **`RACKCAD0302`.** Antes de `ResolvePackageAssets`: si `project.assets.json` anota paquetes de AutoCAD y no es el trabajo autorizado, falla. Cubre
   el uso residual: compilar sin restaurar después de una restauración antigua, incluso con la propiedad apagada.

Un arnés nuevo, `eng/ci/test-autocad-package-guard.ps1`, prueba la guarda. `eng/ci/verify-autocad-references.ps1` lo llama justo antes de
`Invoke-PositiveRestore`, sin capturar su error: si un caso falla, el trabajo termina en rojo sin haber pedido los paquetes (INV-08). El arnés tiene que
**lanzar** el error: si terminara en `exit 1`, el script que lo llama con `&` seguiría. **`ci.yml` no cambia.**

### Contexto autorizado

Se exigen todas las condiciones, y el arnés detecta que falte cualquiera de ellas:

| Condición | Qué descarta |
|---|---|
| `GITHUB_ACTIONS` es `true` | una PC o un contenedor corriente |
| `GITHUB_WORKFLOW_REF` es `ci.yml` de este repositorio, en cualquier rama | otro workflow y los forks |
| `GITHUB_JOB` es `build-plugin` | los demás trabajos de `ci.yml` |
| `RUNNER_ENVIRONMENT` es `github-hosted` | runners propios, que ADR-0003 excluye |
| `RUNNER_OS` es `Windows` | un cambio de sistema sin revisión |
| `RestorePackagesPath`, **normalizada**, está dentro de `RUNNER_TEMP` | la carpeta global de paquetes, aunque sea en ese trabajo, y las rutas que salen con `..` |

Las dos propiedades internas de la guarda son locales al proyecto (`TreatAsLocalProperty`): forzarlas por línea de órdenes no sirve.

`GITHUB_JOB` lleva el id `build-plugin`; el nombre visible está en `ci.yml`. El arnés comprueba que siguen siendo el mismo trabajo.

### Mensajes

- `RACKCAD0301`: «ADR-0003: UseAutoCADNuGetReferences=true solo se permite en el trabajo 'Build Plugin without AutoCAD' del CI. No se ha pedido ningun
  paquete de AutoCAD. Quita esa propiedad, o la variable de entorno del mismo nombre: en Windows con AutoCAD 2025 instalado, compila con 'dotnet build
  src/RackCad.Plugin/RackCad.Plugin.csproj -c Debug'. Sin AutoCAD, tambien en la nube, el Plugin lo compila el CI al publicar la rama. No consigas esos
  paquetes por otra via.»
- Solo dentro de Actions, antes de `RACKCAD0301`: «ADR-0003, contexto recibido: workflow='…', GITHUB_JOB='…', RUNNER_ENVIRONMENT='…', RUNNER_OS='…'. Si
  los cuatro son los de build-plugin, falta que RestorePackagesPath este dentro de RUNNER_TEMP.»
- `RACKCAD0302`: «ADR-0003: una restauracion anterior dejo los paquetes de AutoCAD en project.assets.json, y solo se permiten en el CI. Restaura sin
  UseAutoCADNuGetReferences y vuelve a compilar: 'dotnet restore src/RackCad.Plugin/RackCad.Plugin.csproj --force'.»

Van sin acentos para que se lean en cualquier consola de Windows. Ninguno muestra rutas.

## 3. Compatibilidad

| Caso | Efecto |
|---|---|
| Compilar en Windows con AutoCAD 2025 instalado | ninguno |
| `build-plugin` en cualquier rama que incorpore el cambio | ninguno, salvo el tiempo del arnés |
| Restaurar la solución entera con la propiedad activada, fuera del CI | falla toda la restauración: la orden está prohibida |
| `project.assets.json` antiguo que anota los paquetes, aunque AutoCAD esté instalado | `RACKCAD0302` detiene toda orden que resuelva los paquetes sin restaurar antes: `build --no-restore`, `clean`, `publish --no-build` y la evaluación de diseño de Visual Studio. La restauración que indica el mensaje lo arregla; una compilación normal, que restaura primero, no llega a verlo |
| Rama antigua | conserva el CI y **no** tiene la guarda hasta incorporar el cambio |
| Cambiar de nombre el repositorio, su dueño, `ci.yml` o `build-plugin` | el trabajo falla cerrado hasta actualizar la guarda; ese cambio ya exige revisar ADR-0003 |
| CI de un fork | `build-plugin` falla. ADR-0003 limita la excepción al uso interno |

## 4. No-objetivos

Ampliar la excepción; cambiar versiones, origen, runner, cachés o artefactos; tocar `ci.yml`, `RackCad.sln`, los proyectos de pruebas o la lógica del
producto; borrar copias en la PC de trabajo; resolver la cuestión jurídica; corregir registros históricos de otras iniciativas.

## 5. Invariantes y pruebas

«Laboratorio» es el entorno aislado de la [evidencia](../automation/evidence/I-94-evidence.md) §4.1. Las mutaciones `m..` están en su §4.5: cada una
estropea la guarda de una forma, y el arnés tiene que detener a quien lo llama.

**No pedir paquetes no basta.** Si la referencia deja de declararse sin decir nada, tampoco hay solicitudes. Por eso cada orden rechazada tiene que
cumplir dos cosas por separado: terminar con el error propio de la guarda y no haber pedido los paquetes.

| ID | Invariante | Prueba | RED esperado |
|---|---|---|---|
| **INV-01** | Sin contexto autorizado, **dentro y fuera de Actions**, pedir la vía falla con `RACKCAD0301` antes de la primera solicitud de NuGet **por esos paquetes**. Solo dentro de Actions dice además qué contexto recibió | Arnés, órdenes completas. En otro trabajo de Actions: `restore` del proyecto, de la solución y con grafo estático; `build` con y sin restauración. **Sin ningún contexto**, como en una PC o en la nube: `restore` del proyecto y `build` sin restauración | La base intenta restaurarlos (`NU1101`); m01, m03, m04, m26 y m27. **m28: el error condicionado a `GITHUB_ACTIONS`** |
| **INV-02** | La referencia no se declara si falta **cualquiera** de las condiciones de §2, tampoco forzando las propiedades internas | Arnés, solo evaluación: catorce contextos. Incluyen todo menos `GITHUB_ACTIONS`, todo menos `RUNNER_TEMP`, una ruta que sale con `..` y las propiedades internas forzadas | La base la declara en los catorce; m02, m05 a m09 y m15 a m22 |
| **INV-03** | No se compila con paquetes de una restauración anterior, tampoco con la propiedad apagada: `RACKCAD0302`, dentro y fuera de Actions | Arnés: `project.assets.json` sintético, en otro trabajo de Actions y sin ningún contexto | La base no da `RACKCAD0302`; con paquetes sintéticos completos, los resuelve (evidencia §4.3); m10 y m29 |
| **INV-04** | En el trabajo autorizado se declara solo `AutoCAD.NET [25.0.1]`, con `PrivateAssets=all` y `ExcludeAssets=runtime` | Arnés, solo evaluación; y `verify-autocad-references.ps1` completo en el CI real | m11, m23 y m24 |
| **INV-05** | El modo normal declara las tres DLL instaladas y ningún paquete | Arnés, y compilación local en Windows | m12 |
| **INV-06** | Solo el Plugin declara el paquete, y `build-plugin` es «Build Plugin without AutoCAD» | Arnés, sobre los archivos | m13, m14 y m25 |
| **INV-07** | Los controles actuales del script siguen ejecutándose todos, en su orden | Ensayo de la llamada, con el arnés en verde; diff del script: solo se añade la llamada; CI real | Un orden o una lista distintos |
| **INV-08** | **Si el arnés falla, el trabajo falla y `Invoke-PositiveRestore` no llega a ejecutarse** | Ensayo de la llamada, en el laboratorio, sobre el script y el arnés de G1, con las demás funciones simuladas: `Invoke-PositiveRestore` nunca restaura. Dos partes: con el arnés simulado, y con el **arnés real** sobre una guarda rota. Control positivo: con la guarda intacta corren todos los controles | Llamada tardía; error ignorado; llamada ausente; **el arnés termina en `exit 1` sin lanzar el error** |

## 6. Límites

- **Evita accidentes, no a quien quiera saltársela.** Las variables identifican el trabajo, no lo autentican: quien las imite todas a propósito pasa. Una
  comprobación criptográfica necesitaría un secreto o un servicio, y eso ya no es la corrección preventiva mínima que autorizó el Owner.
- La guarda está en el repositorio y una rama puede quitarla. Lo descubren la revisión y, si se conserva la llamada, el arnés.
- **Nada en el CI avisa si más adelante alguien quita o retrasa la llamada al arnés, o cambia su `throw` por `exit 1`.** INV-08 se prueba en el
  laboratorio sobre lo que se entrega; después depende de la revisión del diff y de que en el log los casos del arnés sigan apareciendo antes de la
  restauración.
- No impide bajar el `.nupkg` a mano y apuntar `AutoCADInstallDir` a su contenido. Lo prohíbe la norma.
- Un proyecto nuevo que declare el paquete directamente no pasa por la guarda del Plugin. Lo detecta el arnés en el CI, después de que alguien haya
  podido restaurarlo en su máquina.
- No borra copias existentes: impide usarlas al compilar el Plugin.

## 7. Alternativas descartadas

| Alternativa | Por qué no |
|---|---|
| Error durante `Build`, o `BeforeTargets="Restore"` | Llega tarde, o no cubre la solución ni el grafo estático (medido) |
| Solo quitar la referencia | Evita la descarga, pero el error resultante no explica nada |
| Error al evaluar, con un `Import` inexistente | Mensaje pobre, y rompe las consultas de propiedades del proyecto |
| Variable propia en `ci.yml` | Cambia el workflow sin necesidad y se copia igual de fácil |
| Asignar orígenes por paquete en `NuGet.Config` | No impide usar copias que ya estén en la máquina, y toca un archivo que afecta a todos los proyectos |
| Guarda central en `Directory.Build.targets` | Cubriría también un proyecto nuevo, pero corre en todos los proyectos para un riesgo que hoy no existe |
| Llamar al arnés desde un paso propio de `ci.yml` | Cambia el workflow. Desde el script basta, con INV-08 |
| Mirar `$LASTEXITCODE` después del arnés, en vez de contar con su `throw` | El arnés deja ahí el código de la última orden rechazada también cuando todo pasa (medido): detendría el trabajo bueno |

## 8. Gate y validación

**G1, único gate funcional: la protección y sus normas.** Guarda, arnés, llamada desde el script, `AGENTS.md`, guía de despliegue y nota en ADR-0003.
Se verifica junto, porque la norma y la guarda dicen lo mismo. Cierra con:

1. en el laboratorio, sobre el código de G1: el arnés en verde, su RED sobre la base, las mutaciones y las dos partes del ensayo de la llamada;
2. las cuatro clases de pruebas Core que leen el csproj del Plugin: `ComputedParametersSummaryGuardTests`, `StructuralAnalysisComparisonToolTests`,
   `StructuralAnalysisPluginCommandGuardTests` y `ConsolidatedBomXlsxDetailTests`;
3. el CI del SHA con sus cuatro trabajos obligatorios en `success`. En el log de `build-plugin`, los casos del arnés **antes** de la restauración con
   paquetes, y después los controles de siempre;
4. Core Full, UI Full y Debug de UI y Plugin **en Windows, con AutoCAD 2025 instalado**, sobre ese mismo SHA. No se pueden hacer desde la nube:
   [relevo](../automation/evidence/I-94/relevo-windows.md).

**Dónde corre el arnés:** en `build-plugin` y en el laboratorio. En la PC de trabajo, nunca.

**Owner Validation:** no aplica; no cambia el dibujo, los comandos ni la interfaz, y no se ejecuta AutoCAD. La integración exige la orden expresa del
Owner. La sincronización con `main` se hace por merge, como autorizó ([decisión](../automation/decisions/I-94.md) §1).

**Reversión.** Quitar solo la guarda: revertir el commit de G1; el CI vuelve a comportarse como en la base. Retirar la excepción completa: el
procedimiento de ADR-0003 sigue igual, y en él la guarda sale con el bloque del `PackageReference` y el arnés con el script.

## 9. Textos normativos propuestos

**`AGENTS.md`, §Dependencias, párrafo nuevo al final:**

> **Los paquetes de AutoCAD solo los usa el CI.** Fuera del trabajo `Build Plugin without AutoCAD` esta prohibido usar
> `UseAutoCADNuGetReferences=true` para obtenerlos o para compilar el Plugin, tambien en sesiones en la nube. Fuera de ese trabajo, el Plugin se
> compila en Windows con las DLL de AutoCAD 2025 instaladas (§Comandos canonicos); sin AutoCAD, publica la rama y lo compila el CI. El proyecto
> rechaza esa via antes de pedir o usar ningun paquete de AutoCAD (`RACKCAD0301`, `RACKCAD0302`): no rodees la guarda ni consigas los paquetes de otra
> forma. Todos los contratos y encargos nuevos incluyen expresamente esta prohibicion.

**`docs/guias/despliegue.md`, §1, después del párrafo sobre la excepción del CI:**

> Fuera de ese trabajo del CI está prohibido usar `UseAutoCADNuGetReferences=true`, también en sesiones en la nube. Para compilar el Plugin hace falta
> Windows con AutoCAD 2025 instalado y la orden de §2, sin esa propiedad. Si aparece `RACKCAD0301`, quita la propiedad o la variable de entorno del
> mismo nombre. Si aparece `RACKCAD0302`, quedan restos de una restauración antigua, y también detienen `clean`, `publish --no-build` y Visual Studio:
> restaura otra vez el Plugin sin la propiedad, con `dotnet restore src\RackCad.Plugin\RackCad.Plugin.csproj --force`.

**`docs/guias/despliegue.md`, §2, ejemplo de otra ruta:** hoy apunta a `AutoCAD 2026`, que ADR-0003 y ADR-0004 no admiten. Pasa a
`-p:AutoCADInstallDir="D:\Autodesk\AutoCAD 2025"`.

**ADR-0003, sección nueva al final; el texto anterior no se toca:**

> ## Notas posteriores
>
> - **2026-12-25 — Revision extraordinaria: opcion A, por decision del Owner.** «Revisó R1, sesión independiente de los hechos.» La excepcion se
>   restablece desde esa fecha, aunque los incumplimientos anteriores o los cambios desde el 2026-07-20 la hubieran revocado. Se limita al trabajo `Build
>   Plugin without AutoCAD` de GitHub Actions tal como estaba en `2e47ceeccd203490d5af4d57b7bacbdb2660da67` y a las copias anteriores equivalentes en
>   ramas abiertas, con las mismas versiones y las catorce restricciones. El Owner acepta internamente las corridas anteriores del CI; los usos fuera de
>   ese trabajo quedan registrados como incumplimientos. Medidas: (1) prohibicion expresa de esa via fuera de ese trabajo, en `AGENTS.md`, en la guia de
>   despliegue y en los contratos y encargos nuevos; (2) inventario y retirada selectiva de copias en la PC de trabajo, con confirmacion previa del
>   Owner, que tienen que quedar documentados antes del cierre del lote 1 y que esta nota no da por hechos; (3) una guarda que rechaza la via antes de
>   pedir los paquetes, con su arnes (I-94). La revision cubre esa guarda, su arnes y su llamada desde `verify-autocad-references.ps1`, y ningun otro
>   cambio. Sobre esa proteccion, el Owner decidio: «La excepción sigue vigente al incorporarla.» En el rollback, la guarda sale con el bloque
>   `PackageReference` y el arnes con `verify-autocad-references.ps1`. No resuelve la cuestion juridica ni afirma que Autodesk haya dado autorizacion
>   expresa. Se conserva la revision ordinaria del 2027-07-20. Decision: [I-94](../automation/decisions/I-94.md).

**Aviso para las demás sesiones, incluida I-79** (sin cambios desde la V1):

> Aviso de I-94 (ADR-0003). Fuera del trabajo «Build Plugin without AutoCAD» del CI está prohibido usar `UseAutoCADNuGetReferences=true`, también en la
> nube. En Windows, compila el Plugin con las DLL de AutoCAD 2025 instaladas; sin AutoCAD, publica la rama y deja que lo compile el CI. Pon esta
> prohibición en los contratos y encargos nuevos. La protección técnica está en revisión y todavía no está en `main`: cada rama antigua solo la tendrá
> cuando incorpore el cambio. Hasta entonces solo te protege esta norma.

## 10. Acuerdos de la primera revisión

Aceptados por INF-R1 sobre la V1 y confirmados sobre la V2. La V3 los conserva.

| ID | Acuerdo |
|---|---|
| **P-1** | `RACKCAD0302` se mantiene. Aplica la condición 1 de la [decisión](../automation/decisions/I-94.md), que prohíbe también **compilar** el Plugin por esa vía, y no amplía la excepción |
| **P-2** | El arnés ensaya rechazos completos en el runner del CI: su único origen es una carpeta local vacía, con configuración y carpeta de paquetes propias, y corre dentro del trabajo autorizado |
| **P-3** | El nombre del repositorio queda escrito en la guarda. Si cambia, falla cerrado |
| **P-4** | La comparación de rutas distingue mayúsculas. Si no coincidieran, fallaría cerrado |
| **P-5** | La guarda vive en el Plugin, no en un archivo común |
