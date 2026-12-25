# I-94 — Evidencia

```text
Unit / Initiative: I-94 (una sola unidad)      Workflow: V2
Claim-Id: 488d815a-317e-4aba-9cea-6dd521cb5015
Reclamo: fc36f0314929628b917f5153d88e63709f713e2a, aceptado por el remoto (2026-12-25)
Base: origin/main 2e47ceeccd203490d5af4d57b7bacbdb2660da67
Estado: Discovery medido y Proposal V1 lista para revisión. Sin Freeze. La compilación del repositorio NO se ha modificado.
```

- Contrato: [I-94](../../initiatives/I-94-proteccion-referencias-autocad-ci.md). Decisión del Owner: [decisions/I-94](../decisions/I-94.md).
- Diseño: [Proposal V1](../../initiatives/I-94-proposal-v1.md). Paquete para el revisor:
  [Architect V1](../../initiatives/I-94-architect-package-v1.md). Relevo para Windows: [relevo](I-94/relevo-windows.md).
- Marcas: `MEASURED` lo comprobó esta sesión; `RECONSTRUCTED` sale de registros; `INFERENCE` se deduce; `UNKNOWN` falta.

## 1. Resumen

1. Hoy, con `UseAutoCADNuGetReferences=true`, cualquier orden que restaure el Plugin pide `autocad.net` a NuGet, en cualquier máquina. Las once
   entradas ensayadas lo hacen.
2. Hay dos formas de usar los paquetes **sin pedir nada a la red**, y una comprobación centrada solo en la descarga no las vería: que ya estén en la
   carpeta de paquetes, o que una restauración anterior los dejara anotados en `project.assets.json`. En el segundo caso se usan incluso con la
   propiedad apagada.
3. El prototipo rechaza las once entradas y los dos casos sin red, y no cambia el modo normal.
4. Falta comprobar en Windows y en el CI real. El prototipo solo se ha probado en un laboratorio Linux, sin red y sin material de Autodesk.

## 2. Discovery Core

| ID | Resultado |
|---|---|
| **DC-01** Comportamiento actual | `MEASURED`. `src/RackCad.Plugin/RackCad.Plugin.csproj` declara `PackageReference AutoCAD.NET [25.0.1]` con la única condición `UseAutoCADNuGetReferences == 'true'`; si no, tres `Reference` con `HintPath` bajo `AutoCADInstallDir`. La referencia entra al **evaluar** el proyecto, antes de cualquier target. NuGet pide los paquetes en `RestoreTask`, después de generar el grafo; los usa en `ResolvePackageAssets`, al compilar. `verify-autocad-references.ps1` solo exige Windows, SDK 8 y que AutoCAD no esté instalado: a mano, en una PC sin AutoCAD, también los descargaría (`INFERENCE`, leído, no ejecutado) |
| **DC-02** Quién gobierna | `MEASURED`. ADR-0003 (decisión I-29) es la autoridad; ADR-0012 fija cero paquetes en el producto. La mecánica está en el csproj, `eng/ci/verify-autocad-references.ps1` y el trabajo `build-plugin` de `ci.yml` |
| **DC-03** Persistencia | No hay DTO ni datos de dibujo. El único estado es de compilación: `obj/project.assets.json`, la carpeta de paquetes y la caché de NuGet |
| **DC-04** Camino | `MEASURED`. Propiedad (línea de órdenes o variable de entorno) → evaluación → `PackageReference` → grafo → `RestoreTask` → carpeta de paquetes y `project.assets.json` → `ResolvePackageAssets` → compilador |
| **DC-05** Consumidores | `MEASURED`. Fuera de documentos históricos, la propiedad solo aparece en el csproj y en el script. El script la activa en cuatro grupos de órdenes, **todos** con `RestorePackagesPath` bajo `RUNNER_TEMP`; el control negativo la pasa en `false`. Ningún otro proyecto declara el paquete. Los encargos y runbooks de I-64 pedían esa vía fuera del CI (`RECONSTRUCTED`): son registros y no se reescriben |
| **DC-06** Pruebas | `MEASURED`. El script comprueba versiones, huellas, origen, metadatos, `CopyLocal` y bundle. **Hueco:** nada comprueba quién puede activar la vía. Pruebas Core que leen el csproj del Plugin: `ComputedParametersSummaryGuardTests`, `StructuralAnalysisComparisonToolTests` y `StructuralAnalysisPluginCommandGuard` |
| **DC-07** Intersecciones | `MEASURED`. Compartidos: `docs/ROADMAP.md` y `AGENTS.md`. Las ramas recientes (I-79 L12 a L16, I-88, I-91) llevan estos archivos de compilación iguales que `main`; otras, copias más viejas. G01 no había publicado su rama en el último `fetch` |
| **DC-08** Fundaciones | `MEASURED`. ADR-0003, ADR-0012 y la verificación de I-13 existen en la base y coinciden con el código, salvo lo de EXP-01 |
| **DC-09** Materialidad | **M-04 activado:** algo que hoy funciona pasa a fallar, y de forma explícita. **M-08 activado:** añade una nota y una medida a un ADR aceptado. No activados: M-01 (ADR-0003 sigue siendo la autoridad; la guarda la aplica), M-02 (sin datos persistidos), M-03 (el modo normal no cambia), M-05 (el único consumidor vigente es el trabajo autorizado, que sigue igual), M-06 y M-07 (ni punto de extensión ni mecanismo general). **Arquetipo propuesto: FOUNDATION EVOLUTION**; lo decide el Coordinator |

### Cuándo se podría actuar

| Momento | ¿Sirve? |
|---|---|
| Al evaluar, quitar la referencia | Evita la descarga, pero en silencio: después falla el compilador con un error que no explica nada |
| **Al empezar cualquier target del proyecto (`InitialTargets`)** | **Sí.** Se ejecuta antes que los targets internos de `Restore`, también al restaurar la solución y con el grafo estático |
| `BeforeTargets="Restore"` | No basta: la solución y el grafo estático llaman a targets internos y se lo saltan (mutación m03) |
| Durante `Build` | Tarde: la restauración ya pidió los paquetes (mutación m04) |

## 3. Expansiones

| ID | Evaluación |
|---|---|
| **EXP-01** | **Activada.** (a) ADR-0003 dice que un incumplimiento revoca la excepción y el CI la seguía usando: lo resolvió el Owner al restablecerla ([decisión](../decisions/I-94.md) §1). (b) La fila «Solo se publica cobertura de tests» del ADR ya no describe el CI, que también publica diagnósticos de pruebas; y la cabecera de `ci.yml` dice que el Plugin queda fuera, aunque existe `build-plugin`. **Clase B propuesta:** ninguno de esos artefactos sale de `build-plugin` y nada de eso decide quién usa los paquetes. Falta la confirmación de Coordinator y Architect |
| **EXP-02** | No. La autoridad es ADR-0003 |
| **EXP-03** | No. El estado de compilación está localizado (DC-03) |
| **EXP-04** | No. El consumidor está a un salto: `build-plugin` → script → csproj |
| **EXP-05** | No. Cada invariante propuesto tiene prueba y mutación |
| **EXP-06** | **Activada y cerrada con el ensayo §4.3.** El uso a través de `project.assets.json` es silencioso: resuelve las DLL del paquete con la propiedad apagada |
| **EXP-07** | No. Ninguna rama publicada cambia la autoridad ni los archivos de compilación |
| **EXP-08** | **Activada.** Las copias que ya existan en una PC permiten usar los paquetes sin red. La guarda lo rechaza; retirarlas corresponde a la condición 2 del Owner |
| **EXP-09** | No. No queda ningún disparador en UNKNOWN |

## 4. Ensayos

### 4.1 Aislamiento

`MEASURED` en cada corrida: espacio de red propio con solo *loopback* (una conexión exterior de prueba falló), `HOME`, carpeta de paquetes y cachés
nuevos y vacíos, y un origen NuGet local y vacío que anota cada solicitud. Los paquetes de §4.3 son sintéticos: los hizo esta sesión con tres DLL
vacías y no contienen nada de Autodesk. **No se ejecutó la vía real ni se simuló el trabajo autorizado para restaurar**: el contexto autorizado solo
se evaluó.

SDK 8.0.428, el mismo que el CI, y PowerShell 7.6.10, sobre Linux con `EnableWindowsTargeting=true`. «Antes» es el árbol de la base y «después», el
mismo con [el prototipo](I-94/prototipo-guarda.patch).

### 4.2 Entradas con la propiedad activada y sin contexto autorizado

| Entrada | Antes | Después |
|---|---|---|
| `restore` del proyecto | pide `autocad.net` | `RACKCAD0301`, 0 solicitudes |
| `restore` de la solución | pide `autocad.net` | `RACKCAD0301`, 0 solicitudes |
| `build` del proyecto (restauración implícita) | pide `autocad.net` | `RACKCAD0301`, 0 solicitudes |
| `build` de la solución | pide `autocad.net` | `RACKCAD0301`, 0 solicitudes |
| `publish` | pide `autocad.net` | `RACKCAD0301`, 0 solicitudes |
| Grafo estático, proyecto | pide `autocad.net` | `RACKCAD0301`, 0 solicitudes |
| Grafo estático, solución | pide `autocad.net` | `RACKCAD0301`, 0 solicitudes |
| Propiedad como variable de entorno | pide `autocad.net` | `RACKCAD0301`, 0 solicitudes |
| `msbuild -t:Restore`, valor `TRUE` | pide `autocad.net` | `RACKCAD0301`, 0 solicitudes |
| `build -graph` | pide `autocad.net` | `RACKCAD0301`, 0 solicitudes |
| Solución con el filtro tolerante de NuGet | pide `autocad.net` | `RACKCAD0301`; 5 solicitudes de otros proyectos, **ninguna** de AutoCAD |

El rechazo se distingue de la falta de red: «antes» el error es `NU1101`, posterior a la solicitud; «después» es `RACKCAD0301`, sin `NU1101` de
AutoCAD y sin solicitud en el registro del origen.

### 4.3 Sin red: paquetes que ya estaban

| Situación | Antes | Después |
|---|---|---|
| Paquetes ya en la carpeta de paquetes, propiedad activada | restaura y los usa, 0 solicitudes | `RACKCAD0301` |
| Restauración previa con ellos, sin restaurar, propiedad **apagada** | **resuelve las tres DLL del paquete** | `RACKCAD0302` |
| Restauración previa con ellos, propiedad activada | los usa | `RACKCAD0301` |
| Restauración normal encima de la anterior | vuelve a las DLL de la carpeta indicada | igual |

### 4.4 Contextos

| Contexto, siempre con la propiedad activada | Resultado con el prototipo |
|---|---|
| Ninguno; solo `CI`; `CI` y `GITHUB_ACTIONS` | rechazado |
| Trabajos `tests` y `build-ui` del mismo workflow | rechazado |
| Otro workflow; un fork; runner propio; otro sistema operativo | rechazado |
| Sin carpeta aislada; carpeta fuera de `RUNNER_TEMP`; prefijo parecido; ruta con `..` | rechazado |
| Propiedad interna de la guarda forzada por línea de órdenes | rechazado |
| Todas las variables del trabajo autorizado, **solo evaluado** | declara únicamente `AutoCAD.NET [25.0.1]`, `PrivateAssets=all`, `ExcludeAssets=runtime` |

Los catorce rechazos dieron `RACKCAD0301` y 0 solicitudes.

**Modo normal:** sin la propiedad, tres referencias a la carpeta de AutoCAD 2025 y ningún paquete; `restore` termina bien y sin solicitudes, antes y
después.

### 4.5 El arnés detecta los fallos

[El arnés](I-94/prototipo-test-autocad-package-guard.ps1) tiene 20 casos. Con el prototipo pasan los 20. Sobre la base fallan 16. Cada mutación de la
guarda hace fallar al menos uno:

| Mutación | Casos que fallan |
|---|---|
| m01 sin `InitialTargets` | 5 |
| m02 la referencia vuelve a depender solo de la propiedad | 10 |
| m03 `BeforeTargets="Restore"` | 3: solución, grafo estático y compilar sin restaurar |
| m04 `BeforeTargets` en la compilación | 3: todas las restauraciones |
| m05 sin `GITHUB_JOB` | 6 |
| m06 sin comprobar el workflow | 2 |
| m07 sin exigir runner alojado | 1 |
| m08 sin sistema operativo | 1 |
| m09 sin exigir la carpeta dentro del trabajo | 1 |
| m10 sin la comprobación de `project.assets.json` | 1 |
| m11 versión flotante | 1 |
| m12 la referencia se declara siempre | 11, con el modo normal |
| m13 otro proyecto declara el paquete | 1 |
| m14 el trabajo `build-plugin` cambia de nombre visible | 1 |

El arnés no deja archivos en el árbol. Después de m01 a m11 cambió una frase del mensaje de `RACKCAD0301`: se repitieron los 20 casos,
en verde, pero no esas once mutaciones.

## 5. Variables de GitHub

`MEASURED` el 2026-12-25 en la [página de variables](https://github.com/github/docs/blob/main/content/actions/reference/workflows-and-actions/variables.md) de la documentación de GitHub:
`GITHUB_ACTIONS`, `GITHUB_JOB`, `GITHUB_WORKFLOW_REF`, `RUNNER_ENVIRONMENT`, `RUNNER_OS` y `RUNNER_TEMP` son variables predeterminadas, y GitHub
ignora el intento de reasignar una predeterminada al definir variables en un workflow. Eso no impide que un proceso ponga las suyas: **identifican el
trabajo, no lo autentican**.

## 6. CI

| SHA | Qué es | Corrida | Resultado |
|---|---|---|---|
| `2e47ceec` | base, `main` | [51381612536](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51381612536) | todos los trabajos en `success` |
| `5a3a1797f` | bootstrap, solo documentos | [51817353731](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51817353731) | los cuatro obligatorios en `success` |

En las dos, `build-plugin` corrió **sin** la guarda: acreditan el punto de partida, no el cambio.

## 7. Lo declarado por otros

R1 (§4.6), revisor independiente de los hechos, declara compilaciones de I-64 con estos paquetes en la PC de trabajo en noviembre, y otras en la
nube en diciembre cuyo material, según quienes las hicieron, se borró. Esta sesión no lo ha comprobado y no necesita más para diseñar la guarda.

## 8. Pendiente

| Qué | Quién |
|---|---|
| Revisión del Discovery, materialidad y arquetipo (Coordinator) y revisión adversarial de la Proposal (Architect) | otra sesión |
| Freeze, implementación y CI real de su SHA, con `build-plugin` pasando por la guarda | esta iniciativa, después |
| Duración del arnés en el runner Windows (unos 10 s en el laboratorio) | CI |
| Core Full, UI Full y Debug del Plugin con AutoCAD 2025 instalado | sesión local en Windows |
| Inventario y retirada selectiva de los tres paquetes en la PC de trabajo | sesión local, con confirmación previa del Owner |
| Conformidad, Candidato, orden de integración y tag | después |
