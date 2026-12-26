#Requires -Version 7.4
<#
.SYNOPSIS
  I-94, ensayo de laboratorio: estropea la guarda de una forma cada vez y comprueba que el arnés detiene a quien lo llama.
.DESCRIPTION
  Solo para un entorno desechable y sin red. Se detiene si ve salida de red o paquetes de AutoCAD en la carpeta de paquetes.
  Es el ensayo de la V3 más m30 (A-13), para el código de G1.
  Trabaja sobre copias de -Arbol y no lo modifica. -Arbol es una copia COMPLETA del repositorio, con docs/: el arnés busca proyectos
  en todo el árbol. Cada copia ocupa unos 440 MB y no se borra: comprueba antes el espacio.
  Llama al arnés con &, como verify-autocad-references.ps1. No basta con que el proceso termine en error: detecta la mutación si el
  llamador no sigue (A-11).
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Arbol,
    [Parameter(Mandatory)][string]$Salida,
    [string[]]$Solo = @(),
    [string]$Arnes = 'eng/ci/test-autocad-package-guard.ps1',
    [int]$Paralelo = 4
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

foreach ($destino in '1.1.1.1', '140.82.112.3') {
    $cliente = [Net.Sockets.TcpClient]::new()
    try { $abierta = $cliente.ConnectAsync($destino, 443).Wait(2000) } catch { $abierta = $false } finally { $cliente.Dispose() }
    if ($abierta) { throw 'Hay salida de red: este ensayo solo corre aislado.' }
}
if ($env:NUGET_PACKAGES -and @(Get-ChildItem -Path $env:NUGET_PACKAGES -Filter 'autocad.net*' -ErrorAction SilentlyContinue).Count) {
    throw 'Hay paquetes de AutoCAD en la carpeta de paquetes.'
}

$plugin = 'src/RackCad.Plugin/RackCad.Plugin.csproj'
$ui = 'src/RackCad.UI/RackCad.UI.csproj'
$y = '\r?\n\s+and '
$otroProyecto = '  <ItemGroup Condition="''$(UseAutoCADNuGetReferences)'' == ''true''"><PackageReference Include={0}AutoCAD.NET{0} Version="[25.0.1]" /></ItemGroup>' + "`n</Project>"

# id, qué se quita, archivo, expresión, reemplazo literal
$mutaciones = @(
    , @('m01', 'sin InitialTargets', $plugin, ' InitialTargets="RackCadGuardAutoCADPackages"', '')
    , @('m02', 'la referencia depende solo de la propiedad', $plugin, '(?<=<ItemGroup Condition="''\$\(UseAutoCADNuGetReferences\)'' == ''true'') and ''\$\(_RackCadAutoCADPackagesJob\)'' == ''true''', '')
    , @('m03', 'BeforeTargets="Restore" en vez de InitialTargets', $plugin, '<Target Name="RackCadGuardAutoCADPackages">', '<Target Name="RackCadGuardAutoCADPackages" BeforeTargets="Restore">')
    , @('m04', 'BeforeTargets="BeforeBuild" en vez de InitialTargets', $plugin, '<Target Name="RackCadGuardAutoCADPackages">', '<Target Name="RackCadGuardAutoCADPackages" BeforeTargets="BeforeBuild">')
    , @('m05', 'sin GITHUB_JOB', $plugin, "$y'\`$\(GITHUB_JOB\)' == 'build-plugin'", '')
    , @('m06', 'sin el workflow', $plugin, "$y'\`$\(_RackCadWorkflowFile\)' == '[^']+'", '')
    , @('m07', 'sin exigir runner alojado', $plugin, "$y'\`$\(RUNNER_ENVIRONMENT\)' == 'github-hosted'", '')
    , @('m08', 'sin sistema operativo', $plugin, "$y'\`$\(RUNNER_OS\)' == 'Windows'", '')
    , @('m09', 'sin exigir la carpeta dentro del trabajo', $plugin, "$y\`$\(\[MSBuild\]::NormalizePath\([^\r\n]*\)(?=`">true)", '')
    , @('m10', 'sin la comprobación de project.assets.json', $plugin, '\r?\n\s+BeforeTargets="ResolvePackageAssets"', '')
    , @('m11', 'versión flotante', $plugin, 'Version="\[25\.0\.1\]"', 'Version="25.0.*"')
    , @('m12', 'la referencia se declara siempre', $plugin, '<ItemGroup Condition="''\$\(UseAutoCADNuGetReferences\)'' == ''true'' and [^>]+>', '<ItemGroup>')
    , @('m13', 'otro proyecto declara el paquete', $ui, '</Project>', ($otroProyecto -f '"'))
    , @('m14', 'build-plugin cambia de nombre visible', '.github/workflows/ci.yml', 'name: Build Plugin without AutoCAD', 'name: Otro')
    , @('m15', 'A-01 a: sin GITHUB_ACTIONS', $plugin, "'\`$\(GITHUB_ACTIONS\)' == 'true'$y(?='\`$\(_RackCadWorkflowFile)", '')
    , @('m16', 'A-01 b: sin normalizar la carpeta de paquetes', $plugin, '\[MSBuild\]::NormalizePath\(`\$\(RestorePackagesPath\)`\)(?=\.StartsWith)', 'RestorePackagesPath')
    , @('m17', 'A-01 c: sin TreatAsLocalProperty', $plugin, ' TreatAsLocalProperty="[^"]+"', '')
    , @('m18', 'TreatAsLocalProperty sin la propiedad del trabajo', $plugin, '(?<=TreatAsLocalProperty=")_RackCadAutoCADPackagesJob;', '')
    , @('m19', 'TreatAsLocalProperty sin la propiedad del workflow', $plugin, ';_RackCadWorkflowFile(?=">)', '')
    , @('m20', 'carpeta del trabajo sin separador final', $plugin, 'NormalizeDirectory\(', 'NormalizePath(')
    , @('m21', 'sin exigir que exista RestorePackagesPath', $plugin, "$y'\`$\(RestorePackagesPath\)' != ''", '')
    , @('m22', 'sin exigir que exista RUNNER_TEMP', $plugin, "$y'\`$\(RUNNER_TEMP\)' != ''", '')
    , @('m23', 'sin PrivateAssets', $plugin, '\r?\n\s+PrivateAssets="all"', '')
    , @('m24', 'sin ExcludeAssets', $plugin, '\r?\n\s+ExcludeAssets="runtime"', '')
    , @('m25', 'A-07: otro proyecto, con comillas simples', $ui, '</Project>', ($otroProyecto -f "'"))
    , @('m26', 'la guarda avisa pero no falla', $plugin, '<Error(?= Condition="[^"]+"\s+Code="RACKCAD0301")', '<Warning')
    , @('m27', 'A-09: sin el contexto recibido', $plugin, '(?s)    <Message Condition="''\$\(GITHUB_ACTIONS\).*?/>\r?\n', '')
    , @('m28', 'A-10: RACKCAD0301 solo dentro de Actions', $plugin, '(?<=<Error Condition=")(?=''\$\(UseAutoCADNuGetReferences\)'')', '''$(GITHUB_ACTIONS)'' == ''true'' and ')
    , @('m29', 'RACKCAD0302 solo dentro de Actions', $plugin, '(?<=BeforeTargets="ResolvePackageAssets"\r?\n\s+Condition=")', '''$(GITHUB_ACTIONS)'' == ''true'' and ')
    , @('m30', 'A-13: el contexto recibido, también fuera de Actions', $plugin, '(?<=<Message Condition=")''\$\(GITHUB_ACTIONS\)'' == ''true'' and ', '')
)
$Solo = @($Solo | ForEach-Object { $_ -split ',' })
if (-not (Test-Path -LiteralPath (Join-Path $Arbol 'docs') -PathType Container)) { throw 'La copia no lleva docs/: el resultado no valdría.' }
if ($Solo.Count) { $mutaciones = @($mutaciones | Where-Object { $_[0] -in $Solo }) }
if (-not $mutaciones.Count) { throw 'Ninguna mutación seleccionada.' }
New-Item -ItemType Directory -Force -Path $Salida | Out-Null

$vivas = @($mutaciones | ForEach-Object -ThrottleLimit $Paralelo -Parallel {
    $id, $que, $archivo, $patron, $nuevo = $_
    $copia = Join-Path $using:Salida $id
    if (Test-Path -LiteralPath $copia) { throw "Ya existe $copia" }
    Copy-Item -LiteralPath $using:Arbol -Destination $copia -Recurse -Force
    $ruta = Join-Path $copia $archivo
    $texto = [IO.File]::ReadAllText($ruta)
    # m03 y m04 cambian de sitio la guarda: además de engancharla en otro target, dejan de usar InitialTargets.
    if ($id -in 'm03', 'm04') { $texto = $texto.Replace(' InitialTargets="RackCadGuardAutoCADPackages"', '') }
    if ([regex]::Matches($texto, $patron).Count -ne 1) { throw "$id no encuentra exactamente un punto que mutar en $archivo" }
    [IO.File]::WriteAllText($ruta, [regex]::Replace($texto, $patron, $nuevo.Replace('$', '$$')))
    $orden = "& '$(Join-Path $copia $using:Arnes)' -RepositoryRoot '$copia'; 'EL LLAMADOR SIGUE'"
    $lineas = @(& (Get-Process -Id $PID).Path -NoProfile -Command $orden 2>&1 | ForEach-Object { [string]$_ })
    $sigue = $lineas -contains 'EL LLAMADOR SIGUE'
    $lineas | Set-Content -LiteralPath "$copia.txt"
    $fallos = @($lineas | Where-Object { $_ -match '^  FALLA  ' } | ForEach-Object { ($_ -replace '^  FALLA  ' -replace ' \(exit .*' -replace ' src/.*').Trim() })
    $nota = if (-not $sigue -and -not $fallos.Count) { 'el arnés se detuvo: ' + ([regex]::Match(($lineas -join ' '), 'error MSB\d+|Evaluation failed').Value) } else { $fallos -join '; ' }
    Write-Host "$id | $que | $(if ($sigue) { 'EL LLAMADOR SIGUE' } else { 'se detiene' }) | $($fallos.Count) | $nota"
    if ($sigue) { $id }
})
if ($vivas.Count) { throw "El arnés no detiene a quien lo llama: $($vivas -join ', ')" }
Write-Host "OK: $($mutaciones.Count) mutaciones detectadas."
