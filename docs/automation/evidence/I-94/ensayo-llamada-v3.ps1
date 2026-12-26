#Requires -Version 7.4
<#
.SYNOPSIS
  I-94, ensayo de laboratorio de INV-08: si el arnés falla, Invoke-PositiveRestore no llega a ejecutarse y el trabajo falla.
.DESCRIPTION
  Usa el verify-autocad-references.ps1 de -Arbol con sus funciones de trabajo simuladas: solo anotan que las llamaron. Lo real es
  Invoke-AutoCADReferenceVerificationCore y la llamada al arnés.
    Parte 1. Arnés simulado, que pasa, lanza un error o termina en exit 1. Prueba el script tal como viene y copias defectuosas.
    Parte 2. Arnés REAL de -Arbol, sobre copias con la guarda intacta y con la guarda rota (A-11).
  Nunca restaura los paquetes: Invoke-PositiveRestore está simulada y el arnés solo evalúa el contexto autorizado.
  Solo para un entorno desechable y sin red, con dotnet. Se detiene si ve salida de red o paquetes de AutoCAD.
#>
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Arbol, [Parameter(Mandatory)][string]$Salida, [int]$Paralelo = 3)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Assert-SinPaquetes {
    if ($env:NUGET_PACKAGES -and @(Get-ChildItem -Path $env:NUGET_PACKAGES -Filter 'autocad.net*' -ErrorAction SilentlyContinue).Count) {
        throw 'Hay paquetes de AutoCAD en la carpeta de paquetes.'
    }
}
foreach ($destino in '1.1.1.1', '140.82.112.3') {
    $cliente = [Net.Sockets.TcpClient]::new()
    try { $abierta = $cliente.ConnectAsync($destino, 443).Wait(2000) } catch { $abierta = $false } finally { $cliente.Dispose() }
    if ($abierta) { throw 'Hay salida de red: este ensayo solo corre aislado.' }
}
Assert-SinPaquetes

$pwsh = (Get-Process -Id $PID).Path
$verificador = 'eng/ci/verify-autocad-references.ps1'
$arnes = 'eng/ci/test-autocad-package-guard.ps1'
$plugin = 'src/RackCad.Plugin/RackCad.Plugin.csproj'
$original = [IO.File]::ReadAllText((Join-Path $Arbol $verificador)) -replace "`r", ''
$llamada = "        Assert-PackageGuard`n"
$restaurar = "        `$lock = Invoke-PositiveRestore`n"
$cuerpo = '    & (Join-Path $PSScriptRoot "test-autocad-package-guard.ps1") -RepositoryRoot $RepositoryRoot' + "`n"
foreach ($trozo in ($llamada + $restaurar), $cuerpo) {
    if ($original.Split($trozo).Count -ne 2) { throw "El script no contiene exactamente una vez: $trozo" }
}
$orden = 'Assert-TransientPaths', 'Assert-EmptyPackageCache', 'Assert-NuGetConfiguration', 'Assert-NegativeControl', 'arnés',
    'Invoke-PositiveRestore', 'Assert-RestoreAssets', 'Get-PackageInventory', 'Assert-ResolvedReferences', 'Invoke-ReleaseBuilds',
    'Assert-NoAutodeskOutputs', 'Assert-BundleContract'

# Como el paso del CI: un proceso de pwsh que se detiene con el primer error y cuyo código de salida decide el trabajo.
$conductor = @'
param($Script, $Raiz)
$ErrorActionPreference = 'Stop'
. $Script -RepositoryRoot $Raiz -NuGetPackages x -EmptyAutoCADDir x -NuGetConfig x -LockFile x
foreach ($funcion in 'Assert-TransientPaths', 'Assert-EmptyPackageCache', 'Assert-NuGetConfiguration', 'Assert-NegativeControl',
    'Invoke-PositiveRestore', 'Assert-RestoreAssets', 'Assert-ResolvedReferences', 'Invoke-ReleaseBuilds', 'Assert-NoAutodeskOutputs',
    'Assert-BundleContract') {
    Set-Item "function:$funcion" ([scriptblock]::Create("Write-Host 'LLAMADA $funcion'"))
}
function Get-PackageInventory { Write-Host 'LLAMADA Get-PackageInventory'; [pscustomobject]@{ AssemblyOwners = @{} } }
function Invoke-DotNet { throw 'El ensayo no puede llamar a dotnet fuera del arnés.' }
Invoke-AutoCADReferenceVerificationCore
'@

# Ejecuta un trabajo simulado. La primera línea del arnés, real o simulado, marca su sitio en el orden.
$ejecutar = {
    param($Pwsh, $Carpeta, $Script, $Raiz)
    $texto = @(& $Pwsh -NoProfile -File (Join-Path $Carpeta 'conductor.ps1') $Script $Raiz 2>&1 | ForEach-Object { [string]$_ })
    $codigo = $LASTEXITCODE
    $texto | Set-Content -LiteralPath (Join-Path $Carpeta 'salida.txt')
    $llamadas = @($texto | ForEach-Object { if ($_ -match '^LLAMADA (.+)$') { $Matches[1] } elseif ($_ -match '^Contextos sin permiso') { 'arnés' } })
    [pscustomobject]@{
        Codigo = $codigo; Llamadas = $llamadas; Restauro = $llamadas -contains 'Invoke-PositiveRestore'
        Rojos = @($texto | Where-Object { $_ -match '^  FALLA  ' }).Count
        Verde = [bool]($texto -match '^OK: guarda de ADR-0003')
    }
}
function Test-Detenido($r) { $r.Codigo -ne 0 -and -not $r.Restauro }
function Test-Completo($r) { $r.Codigo -eq 0 -and ($r.Llamadas -join ',') -ceq ($orden -join ',') }
function Get-Resumen($r) { 'exit {0}, restauró: {1}' -f $r.Codigo, $(if ($r.Restauro) { 'SÍ' } else { 'no' }) }

New-Item -ItemType Directory -Path $Salida | Out-Null
$errores = [Collections.Generic.List[string]]::new()

Write-Host 'PARTE 1. Arnés simulado'
$separado = '    & "' + $pwsh + '" -NoProfile -File (Join-Path $PSScriptRoot "test-autocad-package-guard.ps1") -RepositoryRoot $RepositoryRoot' + "`n"
$lanza = "throw 'ADR-0003 guard: 1 caso(s) fallaron (simulado)'"
# nombre, script, cómo termina el arnés en rojo, si tiene que cumplir
$variantes = @(
    , @('el script propuesto', $original, $lanza, $true)
    , @('llamada tardía', $original.Replace($llamada + $restaurar, $restaurar + $llamada), $lanza, $false)
    , @('error ignorado con try/catch', $original.Replace($llamada, "        try { Assert-PackageGuard } catch { Write-Host `$_ }`n"), $lanza, $false)
    , @('error ignorado: proceso aparte sin mirar su código', $original.Replace($cuerpo, $separado), $lanza, $false)
    , @('llamada ausente', $original.Replace($llamada, ''), $lanza, $false)
    , @('el arnés termina en exit 1, sin lanzar el error', $original, 'exit 1', $false)
)
foreach ($v in $variantes) {
    $nombre, $texto, $rojo, $esperado = $v
    if (-not $esperado -and $texto -ceq $original -and $rojo -ceq $lanza) { throw "La variante '$nombre' no cambia nada." }
    $r = foreach ($fin in $rojo, "Write-Host 'OK simulado'") {
        $carpeta = Join-Path $Salida ([Guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $carpeta | Out-Null
        [IO.File]::WriteAllText((Join-Path $carpeta 'verify.ps1'), $texto)
        [IO.File]::WriteAllText((Join-Path $carpeta 'conductor.ps1'), $conductor)
        [IO.File]::WriteAllText((Join-Path $carpeta 'test-autocad-package-guard.ps1'),
            "param(`$RepositoryRoot)`n`$ErrorActionPreference = 'Stop'`nWrite-Host 'Contextos sin permiso (simulado)'`n$fin`n")
        & $ejecutar $pwsh $carpeta (Join-Path $carpeta 'verify.ps1') $carpeta
    }
    # INV-08: en rojo, el trabajo falla y no restauró. INV-07: en verde, corren todos los controles, en orden.
    $cumple = (Test-Detenido $r[0]) -and (Test-Completo $r[1])
    if ($cumple -ne $esperado) { $errores.Add($nombre) }
    Write-Host "  $nombre | en rojo: $(Get-Resumen $r[0]) | en verde: $(Get-Resumen $r[1]), controles $($r[1].Llamadas.Count) | $(if ($cumple) { 'CUMPLE' } else { 'NO CUMPLE, detectada' })"
}

Write-Host 'PARTE 2. Arnés real, con el script propuesto'
$sinActions = "'\`$\(GITHUB_ACTIONS\)' == 'true'\r?\n\s+and (?='\`$\(_RackCadWorkflowFile)"
$conThrow = '(?m)^if \(\$failures\.Count -ne 0\) \{ throw .*$'
$conExit = 'if ($failures.Count -ne 0) { Write-Host "ADR-0003 guard: $($failures.Count) caso(s) fallaron"; exit 1 }'
# nombre, cambios (archivo, expresión, reemplazo literal), qué dice el arnés (verde, rojo o nada), si tiene que cumplir
$arboles = @(
    , @('guarda intacta', @(), 'verde', $true)
    , @('guarda rota: sin GITHUB_ACTIONS', @(, @($plugin, $sinActions, '')), 'rojo', $true)
    , @('guarda rota: sin InitialTargets', @(, @($plugin, ' InitialTargets="RackCadGuardAutoCADPackages"', '')), 'rojo', $true)
    , @('guarda rota: RACKCAD0301 solo dentro de Actions', @(, @($plugin, '(?<=<Error Condition=")(?=''\$\(UseAutoCADNuGetReferences\)'')', '''$(GITHUB_ACTIONS)'' == ''true'' and ')), 'rojo', $true)
    , @('el proyecto no se puede evaluar', @(, @($plugin, '</Project>\s*$', '<Import Project="no-existe.props" /></Project>')), 'nada', $true)
    , @('arnés con un error de sintaxis', @(, @($arnes, '(?m)^try \{$', 'try { (')), 'nada', $true)
    , @('arnés borrado', @(, @($arnes, 'BORRAR', '')), 'nada', $true)
    , @('guarda rota y arnés que termina en exit 1', @(@($plugin, $sinActions, ''), @($arnes, $conThrow, $conExit)), 'rojo', $false)
)
$n = 0
$trabajos = foreach ($a in $arboles) { [pscustomobject]@{ Id = 'a' + $n++; Nombre = $a[0]; Cambios = $a[1]; Dice = $a[2]; Esperado = $a[3] } }
$texto = $ejecutar.ToString()
$resultados = @($trabajos | ForEach-Object -ThrottleLimit $Paralelo -Parallel {
    $t = $_
    $carpeta = Join-Path $using:Salida $t.Id
    $copia = Join-Path $carpeta 'arbol'
    New-Item -ItemType Directory -Path $carpeta | Out-Null
    Copy-Item -LiteralPath $using:Arbol -Destination $copia -Recurse -Force
    foreach ($c in $t.Cambios) {
        $ruta = Join-Path $copia $c[0]
        if ($c[1] -ceq 'BORRAR') { [IO.File]::Delete($ruta); continue }
        $antes = [IO.File]::ReadAllText($ruta)
        if ([regex]::Matches($antes, $c[1]).Count -ne 1) {
            return [pscustomobject]@{ Trabajo = $t; R = $null; Problema = "no hay exactamente un punto que cambiar en $($c[0])" }
        }
        [IO.File]::WriteAllText($ruta, [regex]::Replace($antes, $c[1], $c[2].Replace('$', '$$')))
    }
    [IO.File]::WriteAllText((Join-Path $carpeta 'conductor.ps1'), $using:conductor)
    $r = & ([scriptblock]::Create($using:texto)) $using:pwsh $carpeta (Join-Path $copia $using:verificador) $copia
    [pscustomobject]@{ Trabajo = $t; R = $r; Problema = $null }
})
foreach ($t in $trabajos) {
    $resultado = $resultados | Where-Object { $_.Trabajo.Id -eq $t.Id }
    if ($resultado.Problema) {
        $errores.Add($t.Nombre)
        Write-Host "  $($t.Nombre) | SIN PREPARAR: $($resultado.Problema)"
        continue
    }
    $r = $resultado.R
    # Con la guarda intacta corre todo. Con cualquier defecto, el trabajo tiene que fallar sin restaurar.
    $cumple = if ($t.Dice -eq 'verde') { Test-Completo $r } else { Test-Detenido $r }
    $dice = if ($r.Verde) { 'verde' } elseif ($r.Rojos) { 'rojo' } else { 'nada' }
    $esperado = $cumple -eq $t.Esperado -and $dice -eq $t.Dice
    if (-not $esperado) { $errores.Add($t.Nombre) }
    Write-Host "  $($t.Nombre) | arnés: $dice, casos en rojo $($r.Rojos) | $(Get-Resumen $r), controles $($r.Llamadas.Count) | $(if ($cumple) { 'CUMPLE' } elseif ($esperado) { 'NO CUMPLE, detectada' } else { 'NO CUMPLE' })$(if (-not $esperado) { ' | INESPERADO' })"
}
Assert-SinPaquetes
if ($errores.Count) { throw "INV-08: sin el resultado esperado: $($errores -join '; ')" }
Write-Host 'OK: el script propuesto cumple INV-08, también con el arnés real, y las copias defectuosas quedan detectadas.'
