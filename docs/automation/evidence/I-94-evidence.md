# I-94 — Evidencia

```text
Unit / Initiative: I-94 (una sola unidad)      Workflow: V2
Claim-Id: 488d815a-317e-4aba-9cea-6dd521cb5015
Reclamo: fc36f0314929628b917f5153d88e63709f713e2a, aceptado por el remoto (2026-12-25)
Base: origin/main 2e47ceeccd203490d5af4d57b7bacbdb2660da67
Ronda 1: Proposal V1 en 22e8749a. INF-R1: Discovery ACEPTADO; Architect CHANGES REQUIRED (A-01, A-02, A-03)
Ronda 2: Proposal V2 en 81a24e19. INF-R1: A-01, A-02 y A-03 CERRADOS; CHANGES REQUIRED por A-10 y A-11
Ronda 3: Proposal V3 en a82c091e, blob 041d10b8. INF-R1: AGREED; A-10 y A-11 CERRADOS; A-13 y A-14, OPTIONAL
Freeze: 7df99c2e1fe873098c2c791a278620afd1836a52
        ruta docs/initiatives/I-94-proposal-v3.md, blob 3b632ed20a0d647b974c425677db240b813479d1
G1: d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1
Revisión de G1: INF-R1, sobre ese commit. Diff conforme al Freeze; ningún REQUIRED abierto (§9.5)
Windows con AutoCAD 2025: INF-01B, sesión local, 2026-12-25, sobre ese commit. Freeze §8, punto 4, en verde (§9.6)
Cierre de G1: GATE PASS del Coordinator (INF-R1), con la excepción de orden que aceptó el Owner solo para G1 y ese commit (§9.7)
Conformidad final: INF-R1, CONFORMING como Architect y como Coordinator, sobre ese commit (§9.10)
FINAL_CANDIDATE_SHA: d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1, declarado el 2026-12-26 por orden del Owner (decisions §13, §9.10)
Estado: integrada el 2026-12-26 por orden del Owner (decisions §14, §9.11)
Tag: integration/I-94, con el merge, su CI y la cobertura
```

- Contrato: [I-94](../../initiatives/I-94-proteccion-referencias-autocad-ci.md). Decisión del Owner: [decisions/I-94](../decisions/I-94.md).
- Diseño: [Proposal V3](../../initiatives/I-94-proposal-v3.md); la [V2](../../initiatives/I-94-proposal-v2.md) y la
  [V1](../../initiatives/I-94-proposal-v1.md) se conservan. Paquetes para el revisor: [V3](../../initiatives/I-94-architect-package-v3.md) y [G1](../../initiatives/I-94-g1-review-package.md). Relevo para
  Windows: [relevo](I-94/relevo-windows.md). Acuerdo: [dictamen de INF-R1](I-94/INF-R1-dictamen-v3.md).
- Las mediciones de §4.2 a §4.4 son del prototipo V2, salvo las que dicen «V1». Siguen valiendo: el csproj con la guarda es idéntico en la V3. Las de
  §4.5 a §4.7 son del prototipo V3. Las evidencias de la V1 y la V2 completas están en este mismo archivo, en `22e8749a` y `81a24e19`.
- §1 a §4 describen el Discovery y los prototipos, antes de implementar. Lo que acredita la implementación está en §9.
- Marcas: `MEASURED` lo comprobó esta sesión; `RECONSTRUCTED` sale de registros; `INFERENCE` se deduce; `UNKNOWN` falta.

## 1. Resumen

1. Hoy, con `UseAutoCADNuGetReferences=true`, cualquier orden que restaure el Plugin pide `autocad.net` a NuGet, en cualquier máquina. Las once
   entradas ensayadas lo hacen.
2. Hay dos formas de usar los paquetes **sin pedir nada a la red**, y una comprobación centrada solo en la descarga no las vería: que ya estén en la
   carpeta de paquetes, o que una restauración anterior los dejara anotados en `project.assets.json`. En el segundo caso se usan incluso con la
   propiedad apagada.
3. El prototipo rechaza las once entradas y los dos casos sin red, y no cambia el modo normal. Solo responde de los paquetes de AutoCAD: las
   solicitudes de otras dependencias se cuentan aparte.
4. Falta comprobar en Windows y en el CI real. El prototipo solo se ha probado en un laboratorio Linux, sin red y sin material de Autodesk.

## 2. Discovery Core

| ID | Resultado |
|---|---|
| **DC-01** Comportamiento actual | `MEASURED`. `src/RackCad.Plugin/RackCad.Plugin.csproj` declara `PackageReference AutoCAD.NET [25.0.1]` con la única condición `UseAutoCADNuGetReferences == 'true'`; si no, tres `Reference` con `HintPath` bajo `AutoCADInstallDir`. La referencia entra al **evaluar** el proyecto, antes de cualquier target. NuGet pide los paquetes en `RestoreTask`, después de generar el grafo; los usa en `ResolvePackageAssets`, al compilar. `verify-autocad-references.ps1` solo exige Windows, SDK 8 y que AutoCAD no esté instalado: a mano, en una PC sin AutoCAD, también los descargaría (`INFERENCE`, leído, no ejecutado) |
| **DC-02** Quién gobierna | `MEASURED`. ADR-0003 (decisión I-29) es la autoridad; ADR-0012 fija cero paquetes en el producto. La mecánica está en el csproj, `eng/ci/verify-autocad-references.ps1` y el trabajo `build-plugin` de `ci.yml` |
| **DC-03** Persistencia | No hay DTO ni datos de dibujo. El único estado es de compilación: `obj/project.assets.json`, la carpeta de paquetes y la caché de NuGet |
| **DC-04** Camino | `MEASURED`. Propiedad (línea de órdenes o variable de entorno) → evaluación → `PackageReference` → grafo → `RestoreTask` → carpeta de paquetes y `project.assets.json` → `ResolvePackageAssets` → compilador |
| **DC-05** Consumidores | `MEASURED`. Fuera de documentos históricos, la propiedad solo aparece en el csproj y en el script. El script la activa en cuatro grupos de órdenes, **todos** con `RestorePackagesPath` bajo `RUNNER_TEMP`; el control negativo la pasa en `false`. Ningún otro proyecto declara el paquete. Los encargos y runbooks de I-64 pedían esa vía fuera del CI (`RECONSTRUCTED`): son registros y no se reescriben |
| **DC-06** Pruebas | `MEASURED`. El script comprueba versiones, huellas, origen, metadatos, `CopyLocal` y bundle. **Hueco:** nada comprueba quién puede activar la vía. Pruebas Core que leen el csproj del Plugin: `ComputedParametersSummaryGuardTests`, `StructuralAnalysisComparisonToolTests`, `StructuralAnalysisPluginCommandGuardTests` y `ConsolidatedBomXlsxDetailTests`, que solo admite `AutoCAD.NET` como paquete de los proyectos de `src/` |
| **DC-07** Intersecciones | `MEASURED`. Compartidos: `docs/ROADMAP.md` y `AGENTS.md`. Las ramas recientes (I-79 L12 a L16, I-88, I-91) llevan estos archivos de compilación iguales que `main`; otras, copias más viejas. G01 publicó la suya como I-93: en `9a49e996` solo toca `docs/`, comparte con esta `docs/ROADMAP.md` y se fusiona sin conflicto (`git merge-tree`). Se repite en READY-04 |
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
| **EXP-01** | **Activada.** (a) **Clase A, cerrada por el Owner:** ADR-0003 dice que un incumplimiento revoca la excepción y el CI la seguía usando; el Owner la restableció ([decisión](../decisions/I-94.md) §1). (b) La fila «Solo se publica cobertura de tests» del ADR ya no describe el CI, que también publica diagnósticos de pruebas; y la cabecera de `ci.yml` dice que el Plugin queda fuera, aunque existe `build-plugin`. **Clase B, confirmada por INF-R1 en los dos roles:** ninguno de esos artefactos sale de `build-plugin` y nada de eso decide quién usa los paquetes |
| **EXP-02** | No. La autoridad es ADR-0003 |
| **EXP-03** | No. El estado de compilación está localizado (DC-03) |
| **EXP-04** | No. El consumidor está a un salto: `build-plugin` → script → csproj |
| **EXP-05** | No. Todos los invariantes se pueden probar. En la V1 faltaban pruebas concretas: tres condiciones que se podían quitar sin que el arnés lo notara (A-01) y la llamada al arnés (A-02). La V2 las añade, con otra más que encontró el barrido completo (§4.5, m22). La V3 añade las de A-10 y A-11 |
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
mismo con [el prototipo V2](I-94/prototipo-v2.patch); en §4.5 a §4.7, con [el V3](I-94/prototipo-v3.patch).

**Otras dependencias (C-04).** Fuera de Windows, el SDK no trae `Microsoft.WindowsDesktop.App.Ref` y NuGet lo pide. Para que no ensuciara la cuenta,
esta sesión lo bajó de nuget.org al preparar el laboratorio y lo puso dentro del SDK de pruebas. Sin él, la restauración normal pide **una** cosa,
`microsoft.windowsdesktop.app.ref`, y ninguna de AutoCAD, tanto en la base como con el prototipo: es lo que midió INF-R1.

### 4.2 Entradas con la propiedad activada y sin contexto autorizado

Paquetes distintos solicitados al origen vacío. «Otros» son dependencias de los proyectos de pruebas: `coverlet.collector`,
`documentformat.openxml`, `microsoft.net.test.sdk`, `xunit` y `xunit.runner.visualstudio`.

| Entrada | Antes: AutoCAD / otros | Después: AutoCAD / otros | Resultado después |
|---|---|---|---|
| `restore` del proyecto | 1 / 0 | 0 / 0 | `RACKCAD0301` |
| `restore` de la solución | 1 / 5 | 0 / 0 | `RACKCAD0301` |
| `build` del proyecto (restauración implícita) | 1 / 0 | 0 / 0 | `RACKCAD0301` |
| `build` de la solución | 1 / 5 | 0 / 0 | `RACKCAD0301` |
| `publish` | 1 / 0 | 0 / 0 | `RACKCAD0301` |
| Grafo estático, proyecto | 1 / 0 | 0 / 0 | `RACKCAD0301` |
| Grafo estático, solución | 1 / 5 | 0 / 0 | `RACKCAD0301` |
| Propiedad como variable de entorno | 1 / 0 | 0 / 0 | `RACKCAD0301` |
| `msbuild -t:Restore`, valor `TRUE` | 1 / 0 | 0 / 0 | `RACKCAD0301` |
| `build -graph` | 1 / 0 | 0 / 0 | `RACKCAD0301` |
| Solución con el filtro tolerante de NuGet | 1 / 5 | **0** / 5 | `RACKCAD0301` y `NU1101` de los otros |

La última fila es la razón de decir «ningún paquete **de AutoCAD**»: con ese filtro (`RestoreUseSkipNonexistentTargets=false`) NuGet sigue con los
demás proyectos. Sin el paquete de WindowsDesktop en el SDK son 0 de AutoCAD y 6 de otros, como contó INF-R1 (A-04).

El rechazo se distingue de la falta de red: «antes» el error es `NU1101` de `AutoCAD.NET`, posterior a la solicitud; «después» es `RACKCAD0301`, sin
`NU1101` de AutoCAD y sin solicitud suya en el registro del origen.

### 4.3 Sin red: paquetes que ya estaban

Con una restauración anterior hecha con los paquetes sintéticos y, además, tres DLL sintéticas en una carpeta que hace de instalación de AutoCAD.
Ninguna de estas órdenes hizo solicitudes.

| Situación | Antes | Después |
|---|---|---|
| Paquetes ya en la carpeta de paquetes, propiedad activada | restaura y los usa | `RACKCAD0301` |
| Restauración previa con ellos, propiedad **apagada** | **resuelve las tres DLL del paquete**, sin aviso | `RACKCAD0302` |
| Restauración previa con ellos, propiedad activada | los usa | `RACKCAD0301` |
| `clean` | termina bien | `RACKCAD0302` |
| `Compile` con las propiedades de la evaluación de diseño | termina bien | `RACKCAD0302` |
| `build --no-restore`, sin compilar las dependencias | falla por otra causa: `CS0006`, faltan las DLL de los otros proyectos | `RACKCAD0302` |
| `publish --no-build` | falla por otra causa: `MSB3030`, no había nada compilado | `RACKCAD0302` |
| Restauración forzada sin la propiedad y `clean`, en la misma orden | termina bien | termina bien: el remedio funciona |
| Restauración normal encima de la anterior (V1) | vuelve a las DLL de la carpeta indicada | igual |

La evaluación de diseño se imitó con sus propiedades de MSBuild. Visual Studio no se ha probado (A-05).

### 4.4 Contextos

Medido con la guarda de la V1 en órdenes completas de `restore`. Las condiciones no cambian en la V2, y el arnés (§4.5) las repite evaluadas.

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
después, con el paquete de WindowsDesktop de §4.1. Repetido con la V2.

### 4.5 El arnés detecta los fallos (A-01 y A-10)

El arnés V3 tiene 27 casos: los 24 de la V2 y tres órdenes completas **sin ningún contexto de GitHub**. Con la guarda pasan los 27. Sobre la base
fallan 23; los cuatro que pasan describen algo que la base ya cumple: trabajo autorizado, modo normal, único proyecto y nombre del trabajo.

**A-10, medido fuera de Actions.** Variante: el error `RACKCAD0301` condicionado a `GITHUB_ACTIONS`.

| Orden, sin contexto y con la propiedad activada | Base | Guarda propuesta | Variante |
|---|---|---|---|
| `restore` del proyecto | exit 1, `NU1101`, **1** solicitud de AutoCAD | exit 1, `RACKCAD0301`, 0 | **exit 0, sin error**, 0 |
| `build --no-restore` | exit 1, `NETSDK1004`, 0 | exit 1, `RACKCAD0301`, 0 | exit 1, `NETSDK1004`, **sin `RACKCAD0301`**, 0 |
| Arnés V2 | rojo | verde | **verde: no lo ve** |
| Arnés V3 | rojo | verde | **rojo, 2 casos** |

La variante no pide paquetes de AutoCAD y, aun así, incumple INV-01: 0 solicitudes no equivale a rechazo. Por eso el arnés exige las dos cosas por
separado y, cuando un caso falla, dice cuál faltó. La explicación del contexto solo la exige dentro de Actions.

**Hallazgo propio, m29.** `RACKCAD0302` tenía el mismo hueco: solo se probaba dentro de Actions. El arnés V2 tampoco lo veía. Tiene su caso.

[El ensayo de mutaciones](I-94/ensayo-mutaciones-v3.ps1) estropea la guarda de una forma cada vez, sobre copias, y se niega a correr si ve salida de
red. Llama al arnés con `&`, como el script real, y solo da por detectada la mutación si **el llamador no sigue**. Las 29 quedan detectadas:

| Mutación | Casos que fallan |
|---|---|
| m01 sin `InitialTargets` | 7 |
| m02 la referencia vuelve a depender solo de la propiedad | 14: todos los contextos |
| m03 `BeforeTargets="Restore"` | 4 |
| m04 `BeforeTargets="BeforeBuild"` | 4: todas las restauraciones (5 sin el paquete de WindowsDesktop, §4.7) |
| m05 sin `GITHUB_JOB` | 6 |
| m06 sin comprobar el workflow | 3 |
| m07 sin exigir runner alojado | 1 |
| m08 sin sistema operativo | 1 |
| m09 sin exigir la carpeta dentro del trabajo | 2 |
| m10 sin la comprobación de `project.assets.json` | 2 |
| m11 versión flotante | 1 |
| m12 la referencia se declara siempre | 15, con el modo normal |
| m13 otro proyecto declara el paquete | 1 |
| m14 el trabajo `build-plugin` cambia de nombre visible | 1 |
| m15 sin `GITHUB_ACTIONS` (A-01 a) | 1: «todo menos GITHUB_ACTIONS» |
| m16 sin normalizar la carpeta de paquetes (A-01 b) | 1: «ruta que sale de la carpeta del trabajo con ..» |
| m17 sin `TreatAsLocalProperty` (A-01 c) | 1: «propiedades internas forzadas» |
| m18, m19 `TreatAsLocalProperty` sin una de las dos propiedades | 1 cada una: «propiedades internas forzadas» |
| m20 carpeta del trabajo sin separador final | 1 |
| m21 sin exigir que exista `RestorePackagesPath` | el arnés se detiene: el proyecto no se puede evaluar |
| m22 sin exigir que exista `RUNNER_TEMP` | el arnés se detiene: el proyecto no se puede evaluar |
| m23 sin `PrivateAssets`; m24 sin `ExcludeAssets` | 1 cada una: «trabajo autorizado» |
| m25 otro proyecto declara el paquete con comillas simples (A-07) | 1 |
| m26 la guarda avisa pero no falla | 7 |
| m27 sin el contexto recibido en el mensaje (A-09) | 5: solo los de dentro de Actions |
| **m28 `RACKCAD0301` solo dentro de Actions** (A-10) | 2: «fuera de Actions: restore del proyecto» y «build sin restaurar» |
| **m29 `RACKCAD0302` solo dentro de Actions** | 1: «fuera de Actions: restauracion previa con los paquetes» |

Precisiones: en el arnés, la base falla el caso de `project.assets.json` con un error de NuGet, porque el archivo sintético es mínimo; que la base
usa los paquetes se midió en §4.3. INF-R1 probó otra variante que sobrevive, `GITHUB_JOB` distinto de `tests` en vez de igual a `build-plugin`, y no
la cuenta como hallazgo porque cambia el sentido de la condición. No se ha añadido. El arnés no deja archivos en el árbol.

### 4.6 Un arnés en rojo detiene el trabajo antes de restaurar (A-02 y A-11)

[El ensayo de la llamada](I-94/ensayo-llamada-v3.ps1) ejecuta el `Invoke-AutoCADReferenceVerificationCore` del script propuesto con sus funciones de
trabajo simuladas: solo anotan que las llamaron. `Invoke-PositiveRestore` es siempre una de ellas: **«llega» quiere decir que se la llamó, no que se
restaurara algo.**

**Parte 1, arnés simulado:**

| Variante | Arnés en rojo: ¿falla el trabajo? | ¿Llega a `Invoke-PositiveRestore`? | INV-08 |
|---|---|---|---|
| **El script propuesto** | sí | **no** | **cumple** |
| Llamada tardía, después de restaurar | sí | sí | detectada |
| Error ignorado, con `try/catch` | no | sí | detectada |
| Error ignorado, en un proceso aparte sin mirar su código | no | sí | detectada |
| Llamada ausente | no | sí | detectada |
| **El arnés termina en `exit 1`, sin lanzar el error** | no | sí | detectada |

**Parte 2, arnés real** sobre copias del prototipo V3:

| Copia | El arnés | ¿Falla el trabajo? | ¿Llega a `Invoke-PositiveRestore`? | INV-08 |
|---|---|---|---|---|
| **Guarda intacta** (control positivo) | verde | no | sí, y siguen todos los controles | **cumple** |
| Guarda rota: sin `GITHUB_ACTIONS` | 1 caso en rojo | sí | **no** | **cumple** |
| Guarda rota: sin `InitialTargets` | 7 en rojo | sí | **no** | **cumple** |
| Guarda rota: `RACKCAD0301` solo dentro de Actions | 2 en rojo | sí | **no** | **cumple** |
| El proyecto no se puede evaluar | se detiene | sí | **no** | **cumple** |
| Arnés con un error de sintaxis; arnés borrado | no corre | sí | **no** | **cumple** |
| **Guarda rota y arnés que termina en `exit 1`** | 1 en rojo | **no** | **sí** | detectada |

Con el arnés en verde, simulado o real, el script propuesto hace las doce llamadas en su orden: los once controles de hoy y el arnés (INV-07).

**El ensayo detecta la regresión.** Sobre un prototipo cuyo arnés termina en `exit 1`, el ensayo V2 dice «CUMPLE» y sale con 0: se reproduce A-11. El V3
sale con 1, porque en las tres copias con la guarda rota el trabajo sigue y llega a `Invoke-PositiveRestore`. El ensayo de mutaciones V3 también falla:
«el llamador sigue».

**Por qué no se mira `$LASTEXITCODE`.** Con todos los casos en verde, el arnés deja ahí un 1, el de la última orden que vio rechazada.

### 4.7 Diferencias de entorno con INF-R1

| | Esta sesión | INF-R1 |
|---|---|---|
| SDK y sistema | 8.0.428, Linux | 8.0.428, Linux |
| PowerShell | 7.6.10 | 7.4.22 |
| `Microsoft.WindowsDesktop.App.Ref` en el SDK | sí (§4.1) | no |
| m04 con el arnés V2 | 3 casos | 4 casos |

La diferencia de m04 viene de ese paquete. Sin él, `build` con restauración implícita falla antes de llegar a `BeforeBuild`, y ese caso también se
pone en rojo. Repetido aquí **sin** el paquete: m04 da 4 casos con el arnés V2, como a INF-R1, y 5 con el V3. El arnés V3 da lo mismo en los dos
entornos: 27 de 27 con la guarda y 23 fallos sobre la base.

### 4.8 Corrección: las copias del laboratorio no llevaban `docs/`

Hasta aquí esta evidencia no lo decía, y es un límite. **Todas las copias de §4 eran del código sin `docs/`**, y sin los archivos sueltos de la raíz
(`AGENTS.md`, `CLAUDE.md`, `README.md`, `.editorconfig`, `.gitattributes` y `.gitignore`). Se quitaron para ahorrar espacio y no se anotó.

**Por qué importa.** El caso «solo el Plugin declara el paquete» recorre el árbol entero buscando proyectos, y en `docs/` hay cinco `.csproj` de sondeos
antiguos. Ese caso no se había probado con ellos.

**Qué se midió después** (`MEASURED`, 2026-12-25), con el mismo aislamiento, sobre el árbol completo de `a82c091e` con el prototipo V3 aplicado:

| Ensayo, con `docs/` | Resultado |
|---|---|
| Arnés con la guarda | 27 de 27 |
| Arnés sobre la base | 23 fallos, los mismos |
| m13, m25, m28 y m29 | las cuatro detectadas |

Ninguno de los cinco proyectos declara `AutoCAD.NET`. Las otras 25 mutaciones y el ensayo de la llamada no se repitieron entonces con `docs/`: se repiten
sobre el código de G1. INF-R1 declara un límite parecido: de m18 a m29 las repitió sin `docs/`, por falta de espacio; de m01 a m17 corrieron con el
árbol completo.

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
| `22e8749a` | Proposal V1, solo documentos | [51819442903](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51819442903) | los cuatro obligatorios en `success` |
| `fbacba19` | Proposal V2, documentos y laboratorio | [51831156329](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51831156329) | los cuatro obligatorios en `success` |
| `81a24e19` | paquete V2 corregido, solo documentos | [51831270624](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51831270624) | los cuatro obligatorios en `success` |
| `a82c091e` | Proposal V3, documentos y laboratorio | [51843554191](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51843554191) | los cuatro obligatorios en `success` |
| `7820aa87` | dictamen y Freeze, solo documentos | [51855809821](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51855809821) | los cuatro obligatorios en `success` |
| **`d17a6eea`** | **G1, la implementación** | [51857255347](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51857255347) | **los cuatro obligatorios en `success`, con la guarda** |
| `e337f61f` | evidencia y paquete de G1, solo documentos | [51858110050](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51858110050) | los cuatro obligatorios en `success`, con la guarda |
| `32c2177f` | revisión de G1, A-15 y relevo de Windows, solo documentos | [51861033925](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51861033925) | los cuatro obligatorios en `success`, con la guarda |
| `5db983a9` | evidencia de Windows, solo documentos | [51875952316](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51875952316) | los cuatro obligatorios en `success`, con la guarda |
| `87aa74af` | cierre de G1, solo documentos | [51879190200](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51879190200) | los cuatro obligatorios en `success`, con la guarda |
| `73823b9b` | decisiones sobre la propuesta y el inventario, solo documentos | [51883024430](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51883024430) | los cuatro obligatorios en `success`, con la guarda |
| `b061f2fd` | decisión sobre la línea `Freeze:`, solo documentos | [51884945973](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51884945973) | los cuatro obligatorios en `success`, con la guarda |
| `a92a751f` | por qué no aplica una entrada de FOUNDATIONS, solo documentos | [51889045932](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51889045932) | los cuatro obligatorios en `success`, con la guarda |
| `8c9d8e83` | registro del Candidato, solo documentos | [51903844334](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51903844334) | los cuatro obligatorios en `success`, con la guarda |

Hasta `7820aa87`, `build-plugin` corrió **sin** la guarda: esas corridas acreditan el punto de partida, no el cambio. La que acredita G1 es la de
`d17a6eea`, leída en §9.3; un commit posterior solo se acredita a sí mismo.

## 7. Lo declarado por otros

- R1 (§4.6), revisor independiente de los hechos, declara compilaciones de I-64 con estos paquetes en la PC de trabajo en noviembre, y otras en la
  nube en diciembre cuyo material, según quienes las hicieron, se borró. Esta sesión no lo ha comprobado y no necesita más para diseñar la guarda.
- INF-R1 declara, sobre la guarda de la V1: 16 entradas rechazadas, 12 de ellas no listadas aquí; las cuatro clases Core de DC-06 en verde (155 de
  155) sobre el árbol con la guarda; y las cuatro órdenes tipo del script admitidas al evaluarlas como trabajo autorizado. Esta sesión no las ha
  repetido. Las pruebas Core necesitan paquetes de internet, y los ensayos de esta ronda van sin red.
- INF-R1 declara, sobre el prototipo V2: 27 mutaciones detectadas; las 16 entradas rechazadas, con 0 solicitudes; las cuatro clases Core otra vez en
  verde, 155 de 155; y la unión del script con el arnés real en ocho árboles. Esta sesión ha repetido esa unión con el V3 (§4.6), no lo demás.
- INF-R1 declara, sobre el prototipo V3 ([dictamen](I-94/INF-R1-dictamen-v3.md) §7): 27 de 27 con la guarda y 23 fallos sobre la base; las 29
  mutaciones detectadas, con el límite de §4.8; el ensayo de la llamada, repetido también con arneses que terminan en `exit 1` y en `return`; y cuatro
  mutaciones suyas, de las que el arnés no ve una: es A-13.

## 8. Pendiente

| Qué | Quién |
|---|---|
| Inventario de los tres paquetes en la PC de trabajo, a cargo de INF-02. La retirada, solo con confirmación previa del Owner. Aquí no se da nada por hecho | INF-02 y Owner |
| Merge, CI de `main` con cobertura, cobertura del Candidato y tag: van después de este cierre y quedan en el tag (§9.11) | sesión de integración |
| Borrar la rama y los worktrees | Owner, con orden aparte |

## 9. G1: la implementación

Commit `d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1`. Todo lo de esta sección es de ese SHA.

### 9.1 Qué se aplicó, frente a lo acordado

`MEASURED`, comparando archivos:

| Archivo | Frente al Freeze |
|---|---|
| `src/RackCad.Plugin/RackCad.Plugin.csproj` | idéntico, byte a byte, al prototipo V3 que revisó INF-R1 |
| `eng/ci/verify-autocad-references.ps1` | idéntico, byte a byte, al prototipo V3 |
| `eng/ci/test-autocad-package-guard.ps1` | el del prototipo V3 con **un cambio, A-13**: en los casos de fuera de Actions no puede aparecer «contexto recibido». Siguen siendo 27 casos |
| `AGENTS.md`, `docs/guias/despliegue.md` y ADR-0003 | los textos de la Proposal §9, a la letra. En la guía, además, el ejemplo de ruta pasa de 2026 a 2025, como dice §9. El texto anterior del ADR queda intacto |

Sin cambios: `.github/`, `RackCad.sln`, `tests/`, `NuGet.Config`, `Directory.Build.*` y `global.json`.

### 9.2 Laboratorio sobre ese SHA, con el árbol completo

`MEASURED`. Copias sacadas del commit con `git archive`, **con `docs/`** y todos los archivos de la raíz. Aislamiento comprobado al empezar: solo la
interfaz *loopback*, sin salida ni DNS, sin variables de GitHub ni proxy, y carpetas de NuGet nuevas y vacías. SDK 8.0.428 y PowerShell 7.6.10.
Espacio: 40 GB libres al empezar y 26 al terminar las mutaciones; ninguna copia falló.

| Ensayo | Resultado |
|---|---|
| Arnés | 27 de 27; no deja archivos en el árbol |
| El mismo arnés sobre la base | 23 fallos y 4 aciertos, como en §4.5 |
| [Mutaciones](I-94/ensayo-mutaciones-g1.ps1) | **30 de 30 detectadas**. De m01 a m29, los mismos recuentos que en §4.5 |
| **m30: el contexto recibido, también fuera de Actions** (A-13) | 2 casos en rojo. El arnés del prototipo V3, sobre esa misma copia, da 27 de 27: no la veía |
| [Ensayo de la llamada](I-94/ensayo-llamada-v3.ps1), dos partes | igual que §4.6: el script cumple INV-08 y las copias defectuosas quedan detectadas |

`Invoke-PositiveRestore` estuvo siempre simulada. El contexto autorizado solo se evaluó.

**Las cuatro clases Core que leen el csproj:** 155 de 155 (2, 13, 28 y 112 pruebas). Con red para xUnit, en una copia aparte, sin la propiedad y con 0
paquetes de AutoCAD en la carpeta y en la caché.

### 9.3 El CI de ese SHA

[Corrida 51857255347](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51857255347), evento `push`, sobre `d17a6eea`. Los cuatro trabajos
obligatorios, en `success`. Core: 24237 pasan, 403 omitidas, 0 fallan. UI: 254 y 4184 pasan, 1 y 33 omitidas, 0 fallan. Son los mismos recuentos que en la corrida del Freeze, `7820aa87`.

**Log de `build-plugin`, leído** ([trabajo 160324242554](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51857255347/job/160324242554)):

| Hora UTC | Qué |
|---|---|
| 22:29:08.287 | control negativo de siempre: sin AutoCAD ni paquetes, el compilador falla |
| 22:29:08.338 a 22:29:28.983 | **el arnés: 27 casos en verde** |
| 22:29:32.003 | la restauración con paquetes, dos veces, con el grafo fijado sin cambios |
| 22:29:34 a 22:30:23 | los controles de siempre |

**Que nadie pidió los paquetes antes de esa restauración no lo prueba el log** (corrección de A-15, §9.5). El script y el arnés guardan la salida de
`dotnet` y solo la enseñan cuando algo falla, así que su silencio no dice nada; la versión anterior de esta sección lo daba como prueba. Lo sostienen dos
comprobaciones del código, que detienen el trabajo si fallan. Las dos primeras filas de la tabla se escriben después de pasarlas:

- **Control negativo** (`Assert-NegativeControl`). Restaura y compila con la propiedad apagada y nuget.org como origen, y exige que la carpeta de
  paquetes del trabajo siga con 0 archivos.
- **Arnés** (`Assert-Rejected`). En sus nueve órdenes completas exige el error propio de la guarda, ningún `NU11xx` sobre AutoCAD y 0 archivos en su
  carpeta de paquetes. El único origen de las que restauran es una carpeta local vacía. Los otros 18 casos no restauran: evalúan el proyecto o leen
  archivos.

El CI no cuenta las solicitudes de red. Ese recuento solo se hizo en el laboratorio (§4.2), con este mismo csproj.

- **El arnés tarda 20,6 s** en el runner de Windows.
- Los resultados de los controles de siempre son los mismos, línea por línea, que en la corrida sin guarda `7820aa87`: 13 referencias, ninguna copiada a la
  salida, bundle con 170 comprobaciones, su arnés con 14 casos y ninguna DLL de Autodesk en las salidas.
- Los artefactos de la corrida son los cuatro diagnósticos de pruebas de siempre. Ninguno sale de `build-plugin`.

### 9.4 Qué acredita y qué no

| Acreditado sobre `d17a6eea` | Sin acreditar |
|---|---|
| La guarda rechaza la vía en el laboratorio y en el runner de Windows, con órdenes completas y un origen vacío | Que rechace en una PC de trabajo: ahí no se prueba, por decisión del diseño |
| El trabajo autorizado sigue verde, con la guarda y el arnés antes de restaurar | Un arnés en rojo en el CI real: solo se ha ensayado en el laboratorio, con la restauración simulada |
| El modo normal no declara paquetes, y compila con AutoCAD 2025 instalado (§9.6) | Visual Studio; el Freeze no lo pide |
| Core y UI en verde en el CI. En Windows, Core Full, UI Full y Debug de UI y Plugin (§9.6) | Lo mismo sobre cualquier otro commit |

G1 se cerró después, con lo que recoge §9.7. La conformidad final y el Candidato están en §9.10; la integración, en §9.11.

### 9.5 Revisión de G1 por INF-R1

**Declarado por INF-R1**, la misma sesión que acordó el diseño, y trasladado el 2026-12-25 por el orquestador, que dice haberlo verificado en la sesión
de INF-R1. Aquí se registra el veredicto. Esta sesión no ha recibido el informe completo y no se atribuye las comprobaciones de nadie.

Objeto: `d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1`, contra el Freeze `7df99c2e1fe873098c2c791a278620afd1836a52`, blob
`3b632ed20a0d647b974c425677db240b813479d1`. Paquete: [G1](../../initiatives/I-94-g1-review-package.md) en
`e337f61f34b8f667433d95becee687354cf8ca2d`, blob `d0b37fee5dbbd849b0b7d68f6e64666f7229504d`.

| Rol | Veredicto |
|---|---|
| Coordinator | El diff es conforme al Freeze. A-13 en el arnés es una diferencia `NON-MATERIAL`, sin enmienda |
| Architect | A-10 y A-11, cerrados en el código real. A-13, cerrado. A-14, registrado. Ningún `REQUIRED` abierto |

**Nuevo, A-15, `OPTIONAL`, documental:** «En la evidencia §9.3, el silencio del log no prueba que no se pidieran los paquetes, porque el script y el
arnés capturan la salida de dotnet. Apóyalo en el control negativo y en la comprobación del arnés.» Atendido en §9.3, después de comprobar en el código
de `d17a6eea` las dos capturas y las dos comprobaciones. No cambia código ni diseño.

**Lo que no es:** ni la conformidad final (READY-06) ni el cierre del gate. INF-R1 deja pendientes, con orden aparte del Owner, Core Full, UI Full y
Debug de UI y Plugin en Windows con AutoCAD 2025 sobre `d17a6eea`. Se hicieron después: §9.6.

### 9.6 Windows con AutoCAD 2025: Freeze §8, punto 4

**Ejecutado por INF-01B**, sesión local en Windows, el 2026-12-25, con autorización del Owner de ese día ([decisión](../decisions/I-94.md) §9) y según el
[relevo, parte B](I-94/relevo-windows.md). Lo trasladó el orquestador en resumen. **La sesión en la nube no ejecutó nada de esto** ni ha visto los
registros, que se conservan privados.

| Qué | Declarado por INF-01B |
|---|---|
| Objeto | HEAD separado en `d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1`, árbol `6eb165ea4ca1afc87a77c5387e08cb3ba27cd0f4`, blob del Freeze `3b632ed20a0d647b974c425677db240b813479d1` |
| Entorno | Windows 11 Pro 10.0.26300. SDK 8.0.423, ya instalado y seleccionado solo en los procesos de prueba; runtime 8.0.29 x64 |
| Aislamiento | Copia aparte, tres carpetas de NuGet propias y ninguna variable vetada |
| Debug de UI y de Plugin | 0 errores y 0 avisos en los dos |
| Referencias | Solo `AcCoreMgd.dll`, `AcDbMgd.dll` y `AcMgd.dll`, de la instalación local de AutoCAD 2025, en su ubicación predeterminada |
| Versión del DLL | `1.0.0+d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1` |
| **Core Full** | 24640 seleccionadas: 24237 pasan, **0 fallan**, 403 omitidas |
| **UI Full** | 4472 seleccionadas: 4438 pasan, **0 fallan**, 34 omitidas |
| Avisos al compilar las pruebas | De analizadores xUnit: 92 en Core y 21 en UI |
| Al terminar | Sin paquetes ni DLL de Autodesk en la copia (`False`, `0`, `0`), mismo SHA y árbol limpio. Sin `RACKCAD0301` ni `RACKCAD0302` |
| No ejecutado, por alcance | AutoCAD, NETLOAD, Excel, inventario, arnés y script de referencias, ensayos de I-94 y pruebas Legacy. No publicó nada |

**Contrastado por el orquestador**, según declara: identificadores, los dos informes de resultados prueba por prueba, referencias, DLL y ausencia de
paquetes y binarios indebidos. De las omitidas comparó los totales, no los nombres.

**Contrastado por esta sesión**, desde la nube y sobre el commit y su CI (`MEASURED`):

- Commit, árbol y blob son los del repositorio, y la devolución trae todo lo que pide el relevo, B.6.
- Los totales de Core y de UI son los mismos que en el CI de ese commit (§9.3).
- **Omitidas: entre los resultados de Windows y los del CI solo se han comparado las cantidades**, 403 y 34, no los nombres. Aparte, esta sesión contó
  en el código de ese commit los atributos `Skip` fijos: 403 en Core y 48 en UI, de las que 14 son Legacy y quedan fuera; dan 403 y 34. Que sean las
  mismas pruebas se deduce de ahí (`INFERENCE`): nadie lo ha cotejado. La versión anterior de este punto lo daba por hecho.
- Los 92 y 21 avisos xUnit son los que da también el CI de ese commit. G1 no toca `tests/`.
- El SDK cumple `global.json`. No es el del CI, 8.0.428: son evidencias de clases distintas y ninguna sustituye a la otra.

**Qué acredita.** El punto 4 del Freeze §8 y la parte de INV-05 que faltaba, la compilación local: con AutoCAD 2025 instalado, el modo normal compila con
sus tres DLL, sin paquetes y sin que la guarda estorbe. Solo sobre `d17a6eea`. No prueba el rechazo en una PC, que por diseño no se ensaya ahí, ni el
comportamiento dentro de AutoCAD.

### 9.7 Cierre de G1

**Veredicto del Coordinator (INF-R1): `GATE PASS`**, sobre `d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1`. Lo trasladó el orquestador, que dice haber
comprobado el dictamen en la sesión de INF-R1. Se dio con tres condiciones: registrar la aceptación del Owner, que no haya cambios fuera de `docs/` desde
ese código y que no haya `REQUIRED` nuevos. Cumplidas las tres, no pide otra ronda.

| Condición del [lifecycle](../../INITIATIVE_LIFECYCLE.md) §7 | INF-R1 | Comprobado por esta sesión en el repositorio y el CI |
|---|---|---|
| 1. Resultado observado | cumplida | §9.2, §9.3; Windows, declarado por INF-01B (§9.6) |
| 2. RED→GREEN y selección mayor que cero | cumplida | 23 fallos sobre la base y 27 casos en verde; 30 mutaciones detectadas (§9.2) |
| 3. Pruebas y evidencia en verde | cumplida | §9.2 y §9.3; Windows, declarado (§9.6) |
| 4. CI propio del commit, leído y en verde | cumplida | Corrida 51857255347: `push`, esta rama, ese commit, los cuatro obligatorios en `success` |
| 5. Diff revisado contra el Freeze | cumplida | Veredicto registrado en §9.5. Freeze con el mismo blob y ninguna enmienda |
| **6. Orden: commit, árbol limpio, evidencia local, push y CI** | **no se cumple en su literal** | Windows fue posterior al push y al CI: el relevo con su orden aún pendiente se publicó cuando el CI ya había terminado |
| 7. Evidencia nueva tras cada rebase | no aplica | Ningún rebase ni merge desde la base |

**La condición 6 se cierra por excepción, no por cumplimiento.** INF-R1 la ve compatible con el Freeze §8 y su relevo, sin enmienda, pero pidió la aceptación
expresa del Owner. El Owner la dio el 2026-12-25, solo para G1 y ese commit ([decisión](../decisions/I-94.md) §10). No es una regla general ni vale para el
Candidato.

**Las tres condiciones del veredicto**, comprobadas al registrarlo: la aceptación queda en ese §10; `git diff --name-only d17a6eea` hasta este registro no
lista nada fuera de `docs/`; e INF-R1 no deja ningún `REQUIRED`. READY-06 no está concedido.

### 9.8 READY-01 a READY-05

El Owner decidió proponer `d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1`, con condiciones, y que el inventario no frena la revisión final
([decisión](../decisions/I-94.md) §11). READY se satisface en orden. Lectura de esta sesión:

| Requisito | Estado | Base |
|---|---|---|
| READY-01, alcance completo | se cumple | Un solo gate, cerrado. Nada diferido y ninguna enmienda |
| READY-02, gates cerrados; decisiones y documentos versionados | se cumple con este registro | Documentos de producto, en `d17a6eea`. Las decisiones posteriores están en la rama, como aceptó el Owner. Entrada de FOUNDATIONS: no aplica, con su razón en el [contrato](../../initiatives/I-94-proteccion-referencias-autocad-ci.md) §5 |
| READY-03, sin `REQUIRED` ni decisión pendiente | se cumple con este registro | Ningún `REQUIRED` abierto. El tráiler del Freeze, resuelto por el Owner ([decisión](../decisions/I-94.md) §12) |
| READY-04, sincronizar con `main` | después de publicar este registro | Dato previo: `origin/main` sigue en `2e47ceec`, la base, y es ancestro de `d17a6eea`. No haría falta fusionar |
| READY-05, pruebas focales y CI propio | después de READY-04 | Dato previo: CI de `push` en verde (§9.3) y laboratorio sobre ese mismo commit (§9.2) |

**El tráiler que falta, aceptado por el Owner.** El commit de Freeze, `7df99c2e1fe873098c2c791a278620afd1836a52`, tenía que llevar la línea
`Freeze: I-94 docs/initiatives/I-94-proposal-v3.md`, y no la lleva. Fue un descuido de esta sesión al congelar, y lo detectó al preparar READY.

- **Qué lo exige.** El [lifecycle](../../INITIATIVE_LIFECYCLE.md) §6 manda verificar «la identidad y trailers exactos» en READY-09, y la
  [Proposal V4 de I-56](../../initiatives/I-56-proposal-v4.md), P-09, cuenta su ausencia como fallo de READY-09.
- **No se puede arreglar en `d17a6eea`.** Habría que reescribir historia publicada, y está prohibido. Añadirlo en un commit nuevo no lo haría alcanzable
  desde `d17a6eea`.
- **Lo que sí identifica el Freeze**, comprobado: acuerdo sobre `a82c091ed65608d63267ad3e98216475f0249b7e`, blob
  `041d10b851fbdaaf6b43e7848ef55e63e67bff36`; congelado, blob `3b632ed20a0d647b974c425677db240b813479d1`. Entre los dos cambian solo las líneas 3 y 5, las del
  acuerdo. Ese commit no toca nada más y nadie ha tocado el archivo después.
- **Quién lo resolvió.** El Owner, solo para I-94 y solo esta omisión ([decisión](../decisions/I-94.md) §12). La de I-81, por el mismo motivo, no servía
  de precedente ([decisión](../decisions/I-81.md) §21).
- **Qué sigue en pie.** READY-09 se comprueba en su turno, con todo lo demás: acuerdo, diff permitido, unicidad e inmutabilidad.

**Desde READY-04 no hay commits intermedios.** Sus resultados, los de READY-05 y la conformidad van en el informe, y pasan a este archivo en el cierre
(Proposal V4 de I-56, P-12). Una decisión nueva obliga a otro commit y a volver a READY-02: se perdería `d17a6eea` y habría que repetir Windows. Siguen
READY-06 a READY-09, la declaración del Candidato con su bloque ([guía manual](../../guias/validacion-manual-autocad.md) §7.1), su cobertura, el cierre
documental, el merge, el CI posterior y el tag. Nada de eso está autorizado.

*Después de escribir esto:* READY terminó y el Owner ordenó declarar el Candidato y registrarlo ya, sin esperar al cierre. Está en §9.10.

**Primera ronda de READY, conservada.** El 2026-12-26, sobre la punta `b061f2fd`: READY-04 a las 02:36:51 UTC, con `origin/main` en la base y nada que fusionar,
y READY-05 a las 02:36:53. INF-R1 se detuvo antes de READY-06, sin veredicto y sin `REQUIRED` nuevo, según traslada el orquestador. Pidió la entrada de
FOUNDATIONS o la razón de que no aplique, y el detalle de READY-04 y READY-05. Atender lo primero crea este commit, así que READY vuelve a READY-02. El
objeto sigue siendo `d17a6eea`.

**Cruces con otras ramas**, el 2026-12-26: ninguna rama remota sin integrar toca el csproj del Plugin, `eng/ci`, `.github`, `AGENTS.md`, ADR-0003, la
guía de despliegue ni la configuración de compilación. Solo coinciden en `docs/ROADMAP.md`, que se resuelve al integrar. Si otra se integra antes, `main`
avanza y `d17a6eea` deja de valer.

### 9.9 Si la evidencia de Windows sirve para el Candidato

Contra `AGENTS.md`, «Reutilización de evidencia», y las condiciones del Owner. No es una excepción a esas reglas.

| Requisito | Resultado |
|---|---|
| Mismo SHA exacto | Sí: `d17a6eea`, y la versión del DLL lo lleva |
| Misma clase | Sí: Core Full y UI Full locales, y Debug de UI y de Plugin |
| Mismo alcance | Sí: las dos suites completas, `Category!=Legacy`, que es la definición de Full |
| Mismo propósito | Lo cubre el Owner. INF-01B la limitó al punto 4 del Freeze §8, y la decisión §11 acepta reutilizarla |
| Orden: commit, árbol limpio, ejecución, registro | Sí. Para el Candidato no se pide que sea antes del push, así que **la excepción de G1 ni hace falta ni se extiende aquí** |
| Árbol limpio | Sí, al empezar y al terminar, declarado. Lo del principio lo acredita el registro previo a las pruebas, que leyó el orquestador |
| Mismo SDK resuelto | Sí, declarado: 8.0.423 antes de las pruebas y otra vez el 2026-12-25 a las 20:33, hora local |

**Comprobado por el orquestador** en la copia de Windows de INF-01B, según declara; esta sesión no ha visto esos registros. El previo a las pruebas da SDK
8.0.423, HEAD `d17a6eea` y árbol limpio. En la segunda lectura, con el ejecutable de usuario, siguen el mismo SDK, el mismo HEAD, el árbol
`6eb165ea4ca1afc87a77c5387e08cb3ba27cd0f4` y ninguna diferencia. No fue otra ejecución de las suites.

**Al declarar el Candidato hay que volver a leerlo.** `AGENTS.md` no fija el momento, pero la condición se juzga al reutilizar, y el Owner la
aceptó en esos términos: «si la revisión, el entorno y el alcance siguen coincidiendo». Basta leer el SDK, el HEAD y el estado del árbol en esa copia. Si el SDK cambió,
hay que repetir las pruebas locales. Se volvió a leer el 2026-12-26, sin cambios: §9.10.

Los commits posteriores a `d17a6eea` tocan solo `docs/`, y cada uno tiene su propio CI en verde (§6). Eso los acredita a ellos: no añade evidencia a
`d17a6eea`.

### 9.10 READY-02 a READY-09 y declaración del Candidato

**`FINAL_CANDIDATE_SHA = d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1`**, declarado el 2026-12-26 por orden expresa del Owner y sin integrar
([decisión](../decisions/I-94.md) §13).

**Segunda ronda de READY**, con los documentos en `a92a751f0ce8a375b7a9a7bdf5835908247b227a`. READY-01 no cambia respecto de §9.8. Horas UTC del 2026-12-26.

| Requisito | Hora | Resultado | Quién lo acredita y con qué |
|---|---|---|---|
| READY-02 y READY-03 | 03:21:18 | se cumplen | Esta sesión, `MEASURED`. Decisiones y razón de FOUNDATIONS versionadas; ningún `REQUIRED` abierto |
| READY-04 | 03:21:18 | se cumple | Esta sesión, `MEASURED`. `origin/main` en `2e47ceec`, ancestro de `d17a6eea`: nada que fusionar |
| READY-05 | 03:21:19 | se cumple | Esta sesión, `MEASURED`. CI de `push` de ese commit (§9.3) y laboratorio (§9.2) |
| READY-06 | 04:42:59, al publicarse | `CONFORMING` en las dos funciones | Declarado por INF-R1 en un [comentario público](https://github.com/marioap-afk/Calculadora_de_racks/issues/4#issuecomment-8084777944). Una misma sesión ejerce de Architect y de Coordinator, y no es la que implementó. Que lo emitió INF-R1 lo confirma el orquestador; esta sesión no ha recibido el informe completo |
| READY-07 | 05:24:46 a 05:24:50 | se cumple | Observado por el supervisor de INF-01B en la copia de Windows, en solo lectura: HEAD separado en `d17a6eea`, árbol `6eb165ea4ca1afc87a77c5387e08cb3ba27cd0f4`, índice idéntico al árbol y ningún cambio, archivo sin seguir, conflicto ni operación pendiente. Esta sesión comprobó que ese árbol es el del commit publicado |
| READY-08 | 05:26 | se cumple | Esta sesión, `MEASURED`. El [Freeze](../../initiatives/I-94-proposal-v3.md) §8 dice que Owner Validation no aplica, y el diff lo confirma: fuera de `docs/` cambian `AGENTS.md`, dos scripts de `eng/ci` y el csproj del Plugin, sin C#, XAML, bloques ni catálogos. Ningún escenario retirado |
| READY-09 | 05:26 | se cumple, con la decisión §12 | Esta sesión, `MEASURED`. Acuerdo y Freeze solo difieren en las líneas 3 y 5; mismo blob en `d17a6eea` y en `a92a751f`; ninguna enmienda ni fuente V1 congelada que consumir. La línea `Freeze:` sigue faltando: lo cubre la [decisión](../decisions/I-94.md) §12, solo para I-94 |

**Bloque del Candidato** ([guía manual](../../guias/validacion-manual-autocad.md) §7.1):

```text
Candidate SHA:        d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1
Arbol limpio:         SI
SDK resuelto:         8.0.423
Core Full local:      PASS
UI Full local:        PASS
Debug UI build:       PASS
Debug Plugin build:   PASS
CI exact SHA:         GREEN (run 51857255347, job ui-tests success)
Owner validation:     not required
```

**De dónde sale cada línea:**

| Línea | Procedencia |
|---|---|
| Árbol limpio, Core Full, UI Full y los dos Debug | Ejecutado y declarado por INF-01B en Windows, con AutoCAD 2025, el 2026-12-25 (§9.6). **No se repitieron** ni los ha ejecutado esta sesión |
| SDK resuelto | 8.0.423 en aquella ejecución. El supervisor de INF-01B lo volvió a leer en la misma copia el 2026-12-26 a las 05:30:17 UTC, con `dotnet --version`: el mismo |
| CI | `MEASURED`: `push`, esta rama, ese `head_sha`, primer intento, los cuatro trabajos obligatorios en `success` |
| Owner validation | READY-08 |

**Reutilización de las pruebas de Windows.** Se cumple lo que pide §9.9: mismo SHA, misma clase y alcance, propósito aceptado por el Owner (decisión §11), árbol
limpio al producirlas y mismo SDK resuelto al declarar. No consta ningún invalidador de `AGENTS.md`. Las lecturas de la copia son del supervisor: esta sesión no
tiene acceso a ella.

**Comprobado por esta sesión al declarar**, a las 05:34 UTC, `MEASURED`: `origin/main` sigue en `2e47ceec` y la rama en `a92a751f`; la base es ancestro de
`d17a6eea`; el Freeze conserva su blob; los commits posteriores a `d17a6eea` solo tocan `docs/`; y el CI y el comentario de INF-R1 no han cambiado.

**Qué es el commit de este registro.** Solo documentos, posterior al Candidato. No lo cambia, no lo sustituye ni hereda su evidencia: se acredita con su propio CI.
Tampoco es el cierre documental: no toca `docs/HANDOFF.md` ni el estado de la iniciativa en `docs/ROADMAP.md`.

**Qué falta.** La orden expresa del Owner para integrar. Con ella, según [WORKFLOW](../../WORKFLOW.md) §4.5 y §11.5: cierre documental con su CI, `fetch` antes del
merge, merge, CI de `main` con cobertura, comprobación de la cobertura del Candidato y tag. La cobertura del Candidato no se ha pedido. Si `main` avanza
antes, `d17a6eea` deja de valer y se repiten READY, la conformidad y las pruebas sobre el SHA nuevo. *Después de escribir esto* llegó la orden: §9.11.

### 9.11 Cierre e integración

- **Orden:** «Integra», el 2026-12-26 ([decisión](../decisions/I-94.md) §14).
- **Candidato que se integra:** `d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1`. Al preparar el cierre, a las 05:56 UTC, `origin/main` seguía en `2e47ceec`, su base:
  no hubo nada que incorporar y ninguna evidencia quedó invalidada.
- **Cierre documental:** este commit. Frente al Candidato solo toca `docs/` y se acredita con su propia CI ([ADR-0083](../../adr/0083-el-cierre-documental-se-acredita-con-su-ci.md)).
- **Merge, CI de `main` con cobertura y cobertura del Candidato:** en el tag anotado `integration/I-94`, que se crea después de comprobarlas.
- **Inventario de la PC de trabajo:** sigue abierto. Esta integración no lo cierra ni lo da por hecho.

**Desviaciones declaradas:**

- la evidencia local de G1 se hizo después del push y del CI; la aceptó el Owner, solo para ese gate (decisión §10);
- el commit de Freeze no lleva su línea `Freeze:`; la aceptó el Owner, solo para I-94 (decisión §12);
- el Candidato se registró antes del cierre, por orden del Owner (decisión §13);
- la integración se hace desde una sesión en la nube y no en la PC del Owner, como prevé [WORKFLOW](../../WORKFLOW.md) §4.5. La razón de esa regla es la compilación del
  Plugin con AutoCAD 2025, que INF-01B ya hizo sobre este mismo SHA (§9.6). El Owner dio la orden en esta sesión; esta diferencia no se le preguntó aparte.

## 10. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
|---|---|
| Arquetipo inicial / final y disparadores | FOUNDATION EVOLUTION / FOUNDATION EVOLUTION; M-04 y M-08 |
| Rondas de Discovery y EXP | 1, aceptada en la primera revisión. EXP-01 (b), en clase B |
| Rondas Architect y modo | 3 sobre el diseño: dos CHANGES REQUIRED y AGREED. Otra sesión, la misma en todas, que ejerció también de Coordinator |
| Gates totales / verificables | 1 / 1 |
| Full locales | 1 de Core y 1 de UI, sobre el Candidato, en Windows. Ninguna repetida |
| Intentos de Candidato e invalidaciones | 1 / 0. READY se recorrió dos veces: la primera se detuvo antes de READY-06 |
| Intentos de CI y rojos no leídos | 16 corridas de `push`, del reclamo al registro del Candidato, todas en verde y al primer intento |
| Rondas del Owner | De producto, ninguna: no aplica. De política, las de [decisions/I-94](../decisions/I-94.md) |
| Desviaciones | Las de §9.11 |
| Invalidaciones de Freeze | 0; ninguna enmienda |
| Hallazgos escapados después del merge | No aplica todavía |
| Duración activa del Owner | UNKNOWN (no declarada) |
