# I-94 — Relevo para una sesión local en Windows

Para la PC de trabajo, con AutoCAD 2025 instalado. La sesión en la nube no puede hacer nada de esto ni darlo por hecho.

**Este documento no autoriza nada: cada parte necesita su propia orden del Owner.** La A, el inventario, va aparte, a cargo de INF-02. La B, la
validación de G1, **ya se ejecutó** el 2026-12-25, con orden del Owner: [resultado](../I-94-evidence.md) §9.6. Repetirla pide una orden nueva.

**Límites de las dos partes.** No abras ni ejecutes AutoCAD. No uses `UseAutoCADNuGetReferences=true`, ni siquiera para probar el
rechazo: ese ensayo corre en el CI. No ejecutes ahí `test-autocad-package-guard.ps1` ni `verify-autocad-references.ps1`. No toques el checkout del Owner
ni otros worktrees. No publiques nombres de usuario ni rutas privadas.

## A. Inventario de los tres paquetes

Decisión del Owner, [condición 2](../../decisions/I-94.md): inventariar, avisar, borrar solo lo que confirme y documentar. Tiene que estar hecho antes
del cierre del lote 1.

1. Pregunta al Owner qué otras carpetas o unidades han usado las sesiones para compilar, además de las de NuGet.
2. Ejecuta [`inventario-paquetes-autocad.ps1`](inventario-paquetes-autocad.ps1) desde PowerShell 7. Solo lee.

   ```powershell
   .\inventario-paquetes-autocad.ps1 -Carpetas '<carpeta de worktrees>', '<carpeta de descargas>'
   ```

3. Lee «SIN REVISAR». Una carpeta que no se pudo leer no cuenta como limpia.
4. Entrega al Owner la lista completa, por clase: paquetes extraídos, `.nupkg` sueltos, caché de descargas, DLL de Autodesk fuera de la instalación y
   restauraciones que los usan. **Para ahí y espera su confirmación.**
5. Con la confirmación, borra únicamente las rutas confirmadas, una por una, con Visual Studio y las compilaciones cerrados. No uses
   `dotnet nuget locals all --clear` ni borres carpetas enteras: se llevarían los demás paquetes. La instalación de AutoCAD no se toca.
6. Un `project.assets.json` que los cite no se borra: se repara al restaurar ese worktree sin la propiedad. Si no es tuyo, solo se anota.
7. Repite el inventario y entrega el resultado por escrito: fecha, recuento por clase antes y después, qué confirmó el Owner y qué quedó sin revisar.
   La sesión de I-94 lo versiona en su evidencia.

El script se probó en Linux con carpetas ficticias: encontró las diez copias puestas a propósito, ignoró las parecidas y la instalación simulada, y no
cambió ningún archivo. En Windows no se ha probado.

## B. Validación local de G1

### B.1 Orden y objeto

| Qué | Valor |
|---|---|
| **Orden del Owner** | **Dada y ejecutada** el 2026-12-25 por INF-01B ([decisión](../../decisions/I-94.md) §9). Para repetirla hace falta otra |
| Repositorio y rama | `marioap-afk/Calculadora_de_racks`, público; `fix/proteccion-referencias-autocad-ci` |
| **Commit que se valida** | `d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1`, árbol `6eb165ea4ca1afc87a77c5387e08cb3ba27cd0f4` |
| Freeze | `7df99c2e1fe873098c2c791a278620afd1836a52`, `docs/initiatives/I-94-proposal-v3.md`, blob `3b632ed20a0d647b974c425677db240b813479d1` |
| CI de ese commit | [51857255347](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51857255347), los cuatro trabajos obligatorios en `success` |
| Revisión de ese commit | INF-R1: diff conforme al Freeze, ningún `REQUIRED` abierto ([evidencia](../I-94-evidence.md) §9.5) |
| Qué comprueba | El punto 4 del Freeze §8: Core Full, UI Full y Debug de UI y Plugin en Windows, con AutoCAD 2025 instalado |

Se valida ese commit, no la punta de la rama: los posteriores solo cambian documentos. Dentro de `d17a6eea` hay una versión anterior de este relevo; vale
esta.

La orden del Owner tiene que decir **quién** lo hace, **en qué carpeta nueva** y si permite **descargar de nuget.org las dependencias de las pruebas**
(xUnit y similares). Esta parte no incluye el inventario, retirar nada, ejecutar AutoCAD ni
integrar.

### B.2 Prohibido

- `UseAutoCADNuGetReferences=true`, como propiedad, variable de entorno o archivo, ni siquiera para ver el rechazo. Está prohibido fuera del trabajo
  «Build Plugin without AutoCAD» del CI, también en esta PC. Tampoco conseguir esos paquetes por otra vía.
- Fijar variables de GitHub Actions para imitar ese trabajo.
- Ejecutar aquí `test-autocad-package-guard.ps1`, `verify-autocad-references.ps1` o los ensayos de `docs/automation/evidence/I-94/`.
- Abrir AutoCAD o cargar el DLL con NETLOAD. Si el Owner lo tiene abierto, no lo cierres: no bloquea esta copia.
- Tocar el checkout del Owner, otros worktrees o las carpetas de NuGet del equipo.
- Borrar o limpiar: ni `dotnet nuget locals --clear`, ni `git clean`, ni la carpeta de esta validación. Qué se hace con ella lo decide el Owner.
- Cambiar código, hacer commits o push, fusionar, hacer rebase, etiquetar o integrar. Tampoco tocar `main`, I-79 ni I-93.
- Publicar nombres de usuario o de equipo, rutas privadas o el inventario. Los `.trx` llevan esos datos: se quedan en la PC.

### B.3 Copia aislada

Un clon nuevo, con sus propias carpetas de NuGet: así no usa ni cambia los paquetes que ya tenga el equipo. Usa PowerShell 7 y **la misma ventana hasta
el final**: las variables solo viven en ella. La carpeta tiene que ser nueva, corta y estar fuera de cualquier repositorio; el árbol tiene rutas de hasta
156 caracteres.

```powershell
$base = '<carpeta nueva>'
$sha = 'd17a6eeae154c99d1b9ecceae5efc59f3bdd78b1'
$vetadas = '^(UseAutoCADNuGetReferences|RestorePackagesPath|SourceRevisionId|GITHUB_(ACTIONS|JOB|SHA|WORKFLOW_REF)|RUNNER_.+)$'
$ajenas = @(Get-ChildItem Env: | Where-Object Name -Match $vetadas | ForEach-Object Name)
if ($ajenas.Count) { throw "Variables que no deben estar: $($ajenas -join ', ')" }
if (Test-Path -LiteralPath $base) { throw 'Esa carpeta ya existe. Elige otra; no la vacíes.' }
foreach ($c in 'nuget', 'http', 'temp', 'resultados') { New-Item -ItemType Directory -Path (Join-Path $base $c) | Out-Null }
$env:NUGET_PACKAGES = Join-Path $base 'nuget'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $base 'http'
$env:NUGET_SCRATCH = Join-Path $base 'temp'
$env:MSBUILDDISABLENODEREUSE = '1'
git clone --no-checkout --single-branch --branch fix/proteccion-referencias-autocad-ci https://github.com/marioap-afk/Calculadora_de_racks.git (Join-Path $base 'repo')
Set-Location (Join-Path $base 'repo')
git checkout --quiet --detach $sha
```

Comprueba, y anota la versión del SDK:

```powershell
git rev-parse HEAD 'HEAD^{tree}' 'HEAD:docs/initiatives/I-94-proposal-v3.md'
git status --porcelain
dotnet --version
dotnet nuget locals all --list
```

Los tres identificadores son los de B.1, el estado sale vacío, el SDK es 8.0.x y `global-packages`, `http-cache` y `temp` están dentro de `$base`.

### B.4 Comandos

Si AutoCAD 2025 no está en `C:\Program Files\Autodesk\AutoCAD 2025`, añade `-p:AutoCADInstallDir="<carpeta de AutoCAD 2025>"` a los dos comandos
que nombran el proyecto del Plugin, y anótalo.

1. **Debug de UI y de Plugin.** 0 errores en los dos. Los avisos `MSB3277` del Plugin son conocidos.

   ```powershell
   dotnet build src/RackCad.UI/RackCad.UI.csproj -c Debug
   ```

   ```powershell
   dotnet build src/RackCad.Plugin/RackCad.Plugin.csproj -c Debug
   ```

2. **Las referencias salen de la instalación.** Tienen que aparecer exactamente tres rutas, `AcCoreMgd.dll`, `AcDbMgd.dll` y `AcMgd.dll`, las tres en la
   carpeta de AutoCAD 2025. Si no sale ninguna, es un fallo, aunque el comando no dé error.

   ```powershell
   $r = dotnet msbuild src/RackCad.Plugin/RackCad.Plugin.csproj -t:ResolveReferences -p:Configuration=Debug -getItem:ReferencePath
   ($r | ConvertFrom-Json).Items.ReferencePath.Identity -match '[\\/]Ac(CoreMgd|DbMgd|Mgd)\.dll$'
   ```

3. **El DLL es de ese commit.** La versión termina en `+d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1`.

   ```powershell
   (Get-Item src/RackCad.Plugin/bin/Debug/net8.0-windows/RackCad.Plugin.dll).VersionInfo.ProductVersion
   ```

4. **Core Full y UI Full,** una detrás de otra. La de UI necesita una sesión de Windows abierta.

   ```powershell
   dotnet test tests/RackCad.Tests/RackCad.Tests.csproj --filter "Category!=Legacy" --logger "trx;LogFileName=core.trx" --results-directory (Join-Path $base 'resultados')
   ```

   ```powershell
   dotnet test tests/RackCad.UI.Tests/RackCad.UI.Tests.csproj --filter "Category!=Legacy" --logger "trx;LogFileName=ui.trx" --results-directory (Join-Path $base 'resultados')
   ```

   0 fallos en las dos, y más de 0 pruebas seleccionadas. Para comparar, el CI de ese commit seleccionó 24640 en Core (24237 pasan y 403 omitidas) y
   4472 en UI (4438 pasan y 34 omitidas). En Windows puede cambiar cuáles se omiten: anota la diferencia, no la corrijas.

5. **Ningún paquete ni DLL de Autodesk en la copia, y el árbol sigue limpio.** Lo esperado: `False`, `0`, `0`, el mismo SHA y nada más.

   ```powershell
   Select-String -Path src/RackCad.Plugin/obj/project.assets.json -Pattern 'AutoCAD\.NET' -Quiet
   @(Get-ChildItem -LiteralPath $env:NUGET_PACKAGES, $env:NUGET_HTTP_CACHE_PATH -Recurse -Force | Where-Object Name -Match 'autocad\.net').Count
   @(Get-ChildItem -Path src, tests -Recurse -File -Include 'AcCoreMgd.dll', 'AcDbMgd.dll', 'AcMgd.dll').Count
   git rev-parse HEAD
   git status --porcelain
   ```

Estos comandos se ensayaron en la nube, en Linux y sin la propiedad, con tres DLL vacías en lugar de las de AutoCAD: B.3, el Debug de UI, los puntos 2
y 5, el 3 sobre el DLL de UI y las opciones del 4 con una sola clase de pruebas. En Windows los ejecutó INF-01B.

### B.5 Cuándo parar

Para y avisa, sin arreglarlo ni buscar otra vía, si algún identificador no coincide, si falta AutoCAD 2025 o si aparece `RACKCAD0301`, `RACKCAD0302` o
cualquier paquete de AutoCAD. Si una prueba falla, conserva el primer resultado: repetirla hasta que pase no lo sustituye. Lo corrige la sesión de I-94.

### B.6 Qué devolver

Por escrito a la sesión de I-94, que lo versiona en su evidencia:

- la orden del Owner con la que se hizo, y la fecha;
- commit, versión del SDK y de Windows, y si hizo falta otra carpeta de AutoCAD;
- errores y avisos de los dos Debug; origen de las tres referencias, sin datos personales; versión del DLL;
- en Core y en UI: total, pasan, fallan y omitidas, con el nombre de cada fallo;
- resultado del punto 5, qué no se ejecutó y por qué, y dónde quedó la carpeta (esto último, solo al Owner).

Un resultado verde cumple el punto 4 del Freeze §8 sobre `d17a6eea`. No es la conformidad final ni una orden de integración. Si el Candidato es otro
commit, `AGENTS.md` pide repetir estas clases sobre él.
