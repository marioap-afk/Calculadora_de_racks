# I-94 — Relevo para una sesión local en Windows

Para la PC de trabajo, con AutoCAD 2025 instalado. Nada de esto se ha ejecutado: la sesión en la nube no puede darlo por hecho.
La parte A se puede hacer ya. La parte B espera a que la guarda esté implementada y publicada.

**Límites.** No abras ni ejecutes AutoCAD. No uses `UseAutoCADNuGetReferences=true`, ni siquiera para probar el rechazo: ese ensayo corre en el CI. No
ejecutes ahí `test-autocad-package-guard.ps1` ni `verify-autocad-references.ps1`. No toques el checkout del Owner ni otros worktrees. No publiques
nombres de usuario ni rutas privadas.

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

## B. Validación local del cambio

Sobre el SHA que indique la entrega, en un worktree propio y limpio.

1. `git status` vacío y `git rev-parse HEAD` igual al SHA indicado. Anota la versión de `dotnet --version`.
2. Compila sin la propiedad; 0 errores, sin contar los `MSB3277` conocidos.

   ```powershell
   dotnet build src/RackCad.UI/RackCad.UI.csproj -c Debug
   ```

   ```powershell
   dotnet build src/RackCad.Plugin/RackCad.Plugin.csproj -c Debug
   ```

3. Las tres referencias salen de la instalación y no hay paquetes. La primera orden solo debe listar rutas de AutoCAD 2025; la segunda, `False`.

   ```powershell
   (dotnet msbuild src/RackCad.Plugin/RackCad.Plugin.csproj -t:ResolveReferences -p:Configuration=Debug -getItem:ReferencePath | ConvertFrom-Json).Items.ReferencePath.Identity | Select-String 'Ac(CoreMgd|DbMgd|Mgd)\.dll'
   ```

   ```powershell
   Select-String -Path src/RackCad.Plugin/obj/project.assets.json -Pattern 'AutoCAD\.NET' -Quiet
   ```

4. Suites completas, una detrás de otra:

   ```powershell
   dotnet test tests/RackCad.Tests/RackCad.Tests.csproj --filter "Category!=Legacy"
   ```

   ```powershell
   dotnet test tests/RackCad.UI.Tests/RackCad.UI.Tests.csproj --filter "Category!=Legacy"
   ```

5. Repite el inventario de la parte A: no debe aparecer ninguna copia nueva.
6. Informa del SHA, los conteos, las rutas de las tres referencias sin datos personales y cualquier diferencia. No corrijas nada: lo hace la sesión de
   I-94.
