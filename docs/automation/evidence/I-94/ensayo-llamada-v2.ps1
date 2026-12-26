#Requires -Version 7.4
<#
.SYNOPSIS
  I-94, ensayo de laboratorio de INV-08: si el arnés falla, Invoke-PositiveRestore no llega a ejecutarse y el trabajo falla.
.DESCRIPTION
  Usa el verify-autocad-references.ps1 de -Arbol con TODAS sus funciones de trabajo simuladas: solo anotan que las llamaron.
  Lo único real es Invoke-AutoCADReferenceVerificationCore y la llamada al arnés; el arnés es un sustituto que pasa o falla.
  No restaura, no compila y no usa dotnet: se detiene si lo encuentra. Prueba el script tal como viene y cuatro copias
  defectuosas, que tienen que quedar detectadas.
#>
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Arbol, [Parameter(Mandatory)][string]$Salida)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (Get-Command dotnet -ErrorAction SilentlyContinue) { throw 'Este ensayo corre sin dotnet en el PATH.' }

$pwsh = (Get-Process -Id $PID).Path
$original = [IO.File]::ReadAllText((Join-Path $Arbol 'eng/ci/verify-autocad-references.ps1')) -replace "`r", ''
$llamada = "        Assert-PackageGuard`n"
$restaurar = "        `$lock = Invoke-PositiveRestore`n"
$cuerpo = '    & (Join-Path $PSScriptRoot "test-autocad-package-guard.ps1") -RepositoryRoot $RepositoryRoot' + "`n"
foreach ($trozo in ($llamada + $restaurar), $cuerpo) {
    if ($original.Split($trozo).Count -ne 2) { throw "El script no contiene exactamente una vez: $trozo" }
}

$variantes = [ordered]@{
    'el script propuesto' = $original
    'llamada tardía' = $original.Replace($llamada + $restaurar, $restaurar + $llamada)
    'error ignorado con try/catch' = $original.Replace($llamada, "        try { Assert-PackageGuard } catch { Write-Host `$_ }`n")
    'error ignorado: proceso aparte sin mirar su código' = $original.Replace($cuerpo, '    & "' + $pwsh + '" -NoProfile -File (Join-Path $PSScriptRoot "test-autocad-package-guard.ps1") -RepositoryRoot $RepositoryRoot' + "`n")
    'llamada ausente' = $original.Replace($llamada, '')
}
$orden = 'Assert-TransientPaths', 'Assert-EmptyPackageCache', 'Assert-NuGetConfiguration', 'Assert-NegativeControl', 'arnés',
    'Invoke-PositiveRestore', 'Assert-RestoreAssets', 'Get-PackageInventory', 'Assert-ResolvedReferences', 'Invoke-ReleaseBuilds',
    'Assert-NoAutodeskOutputs', 'Assert-BundleContract'

# Como el paso del CI: un proceso de pwsh que se detiene con el primer error y cuyo código de salida decide el trabajo.
$conductor = @'
param($Script, $Registro)
$ErrorActionPreference = 'Stop'
. $Script -RepositoryRoot (Split-Path $Script) -NuGetPackages x -EmptyAutoCADDir x -NuGetConfig x -LockFile x
foreach ($funcion in 'Assert-TransientPaths', 'Assert-EmptyPackageCache', 'Assert-NuGetConfiguration', 'Assert-NegativeControl',
    'Invoke-PositiveRestore', 'Assert-RestoreAssets', 'Assert-ResolvedReferences', 'Invoke-ReleaseBuilds', 'Assert-NoAutodeskOutputs',
    'Assert-BundleContract') {
    Set-Item "function:$funcion" ([scriptblock]::Create("Add-Content -LiteralPath '$Registro' -Value '$funcion'"))
}
function Get-PackageInventory { Add-Content -LiteralPath $Registro -Value 'Get-PackageInventory'; [pscustomobject]@{ AssemblyOwners = @{} } }
function Invoke-DotNet { throw 'El ensayo no puede llamar a dotnet.' }
Invoke-AutoCADReferenceVerificationCore
'@

function Invoke-Variante([string]$Nombre, [string]$Texto, [bool]$ArnesFalla) {
    $carpeta = Join-Path $Salida ([Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $carpeta | Out-Null
    $script = Join-Path $carpeta 'verify-autocad-references.ps1'
    $registro = Join-Path $carpeta 'llamadas.txt'
    [IO.File]::WriteAllText($script, $Texto)
    [IO.File]::WriteAllText((Join-Path $carpeta 'conductor.ps1'), $conductor)
    $fin = if ($ArnesFalla) { "throw 'ADR-0003 guard: 1 caso(s) fallaron (simulado)'" } else { "Write-Host 'OK simulado'" }
    [IO.File]::WriteAllText((Join-Path $carpeta 'test-autocad-package-guard.ps1'),
        "param(`$RepositoryRoot)`n`$ErrorActionPreference = 'Stop'`nAdd-Content -LiteralPath '$registro' -Value 'arnés'`n$fin`n")
    $texto = @(& $pwsh -NoProfile -File (Join-Path $carpeta 'conductor.ps1') $script $registro 2>&1)
    $codigo = $LASTEXITCODE
    $texto | Set-Content -LiteralPath (Join-Path $carpeta 'salida.txt')
    return [pscustomobject]@{ Codigo = $codigo; Llamadas = @(Get-Content -LiteralPath $registro) }
}

$errores = 0
foreach ($nombre in $variantes.Keys) {
    if ($nombre -ne 'el script propuesto' -and $variantes[$nombre] -ceq $original) { throw "La variante '$nombre' no cambia nada." }
    $rojo = Invoke-Variante $nombre $variantes[$nombre] $true
    $verde = Invoke-Variante $nombre $variantes[$nombre] $false
    # INV-08: con el arnés en rojo, el trabajo falla y no se restauró. INV-07: con el arnés en verde, corren todos los controles, en orden.
    $restauro = $rojo.Llamadas -contains 'Invoke-PositiveRestore'
    $cumple = $rojo.Codigo -ne 0 -and -not $restauro -and $verde.Codigo -eq 0 -and ($verde.Llamadas -join ',') -ceq ($orden -join ',')
    $esperado = $nombre -eq 'el script propuesto'
    if ($cumple -ne $esperado) { $errores++ }
    Write-Host ('{0} | arnés en rojo: exit {1}, restauró: {2} | arnés en verde: exit {3}, controles {4} | {5}' -f $nombre, $rojo.Codigo,
        $(if ($restauro) { 'SÍ' } else { 'no' }), $verde.Codigo, $verde.Llamadas.Count, $(if ($cumple) { 'CUMPLE' } else { 'NO CUMPLE, detectada' }))
}
if ($errores) { throw "INV-08: $errores variante(s) sin el resultado esperado." }
Write-Host 'OK: el script propuesto cumple INV-08 y las cuatro copias defectuosas quedan detectadas.'
