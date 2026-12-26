#Requires -Version 7.0
<#
.SYNOPSIS
  Inventario de SOLO LECTURA de autocad.net, autocad.net.core y autocad.net.model en una PC (decisión de I-94, condición 2).
.DESCRIPTION
  No borra, mueve ni modifica nada, y no usa la red. Mira la carpeta global de paquetes y la caché de descargas de NuGet, más
  las carpetas que se le pasen con -Carpetas (worktrees, Descargas, otra unidad). La instalación de AutoCAD no cuenta como copia.
  Cambia la carpeta del usuario por %USERPROFILE% para no publicar rutas privadas; revisa igual el resto de las rutas.
#>
[CmdletBinding()]
param([string[]]$Carpetas = @())

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ids = 'autocad.net', 'autocad.net.core', 'autocad.net.model'
$id = 'autocad\.net(?:\.core|\.model)?'
$perfil = [Environment]::GetFolderPath('UserProfile')
$sinRevisar = [Collections.Generic.List[string]]::new()

function Add-Hallazgo([string]$Clase, [IO.FileSystemInfo]$Elemento) {
    $archivos = if ($Elemento.PSIsContainer) { Get-ChildItem -LiteralPath $Elemento.FullName -Recurse -File -Force } else { $Elemento }
    $bytes = 0L
    foreach ($archivo in $archivos) { $bytes += $archivo.Length }
    [pscustomobject]@{
        Clase = $Clase
        Ruta = $Elemento.FullName.Replace($perfil, '%USERPROFILE%', [StringComparison]::OrdinalIgnoreCase)
        MB = [Math]::Round($bytes / 1MB, 2)
        Modificado = $Elemento.LastWriteTime.ToString('yyyy-MM-dd')
    }
}

# Carpetas de NuGet: las vigentes, las habituales y las que fijen las variables de usuario o de equipo.
$nuget = @(& dotnet nuget locals all --list | ForEach-Object { if ($_ -match '^\s*(?:info\s*:\s*)?[\w-]+:\s*(.+?)\s*$') { $Matches[1] } })
$nuget += Join-Path $perfil '.nuget/packages'
if ($env:LOCALAPPDATA) { $nuget += Join-Path $env:LOCALAPPDATA 'NuGet' }
foreach ($ambito in 'Process', 'User', 'Machine') {
    foreach ($variable in 'NUGET_PACKAGES', 'NUGET_HTTP_CACHE_PATH', 'NUGET_SCRATCH') {
        $nuget += [Environment]::GetEnvironmentVariable($variable, $ambito)
    }
}
$raices = @(@($nuget) + $Carpetas | Where-Object { $_ } | ForEach-Object { [IO.Path]::GetFullPath($_).TrimEnd('\', '/') } | Sort-Object -Unique)

$hallazgos = foreach ($raiz in $raices) {
    if (-not (Test-Path -LiteralPath $raiz -PathType Container)) { $sinRevisar.Add("$raiz (no existe)"); continue }
    $errores = @()
    foreach ($e in Get-ChildItem -LiteralPath $raiz -Recurse -Force -ErrorAction SilentlyContinue -ErrorVariable errores) {
        if ($e.FullName -match '[\\/]Program Files[\\/]Autodesk[\\/]') { continue }
        if ($e.PSIsContainer) {
            if ($e.Name -in $ids) { Add-Hallazgo 'paquete extraído' $e }
        } elseif ($e.Name -match "^$id\.\d.*\.nupkg$") {
            if ($e.Directory.Parent.Name -notin $ids) { Add-Hallazgo 'archivo .nupkg suelto' $e }
        } elseif ($e.Name -match "^(?:nupkg|nuspec|list)_$id(?:\.\d.*|_.*)?\.dat$") {
            Add-Hallazgo 'caché de descargas' $e
        } elseif ($e.Name -match '^(?:Ac|Ad)(?:CoreMgd|DbMgd|Mgd|MgdBrep|Cui|Dx|Mr|Seamless|TcMgd|Windows|UIMgd|UiPalettes)\.dll$' -or $e.Name -eq 'acdbmgdbrep.dll') {
            if ($e.FullName -notmatch "[\\/]$id[\\/]") { Add-Hallazgo 'DLL de Autodesk fuera de la instalación' $e }
        } elseif ($e.Name -eq 'project.assets.json' -and (Select-String -LiteralPath $e.FullName -Pattern "`"$id/" -Quiet)) {
            Add-Hallazgo 'restauración que los usa' $e
        }
    }
    foreach ($fallo in $errores) { $sinRevisar.Add([string]$fallo.TargetObject) }
}

$hallazgos = @($hallazgos | Sort-Object Ruta -Unique)
"Carpetas revisadas: $($raices.Count). Hallazgos: $($hallazgos.Count)."
$hallazgos | ForEach-Object { '  {0} | {1} MB | {2} | {3}' -f $_.Clase, $_.MB, $_.Modificado, $_.Ruta }
if ($sinRevisar.Count) { 'SIN REVISAR:'; $sinRevisar | ForEach-Object { '  ' + $_.Replace($perfil, '%USERPROFILE%', [StringComparison]::OrdinalIgnoreCase) } }
'No se ha borrado nada.'
