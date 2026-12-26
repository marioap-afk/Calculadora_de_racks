#Requires -Version 7.0
<#
.SYNOPSIS
  Tests of the ADR-0003 guard (I-94): the AutoCAD packages may only be used by the CI job "Build Plugin without AutoCAD".
.DESCRIPTION
  verify-autocad-references.ps1 runs this in the CI job, before its positive restore: a failure here stops the job
  before any AutoCAD package is requested. Anywhere else, run it only in a disposable environment with no network and no
  AutoCAD packages, never on a work PC. Its only source is an EMPTY local folder, with its own empty package folder, so
  not even a broken guard can reach a real source. The authorized context is only EVALUATED here, never restored.
#>
[CmdletBinding()]
param([string]$RepositoryRoot = (Join-Path $PSScriptRoot '../..'))

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = [IO.Path]::GetFullPath($RepositoryRoot)
$project = Join-Path $root 'src/RackCad.Plugin/RackCad.Plugin.csproj'
$solution = Join-Path $root 'RackCad.sln'
$work = Join-Path ([IO.Path]::GetTempPath()) "rackcad-guard-$([Guid]::NewGuid().ToString('N'))"
$emptyFeed = Join-Path $work 'feed'
$packages = Join-Path $work 'job-temp/nuget-packages'
$config = Join-Path $work 'NuGet.Config'
$staleAssets = Join-Path $work 'project.assets.json'
$request = '-p:UseAutoCADNuGetReferences=true'
$isolated = "-p:RestorePackagesPath=$packages"
$failures = [Collections.Generic.List[string]]::new()
$passed = 0

# What the runner sets in the authorized job. Every negative context changes ONE of these.
$authorized = [ordered]@{
    CI = 'true'
    GITHUB_ACTIONS = 'true'
    GITHUB_WORKFLOW_REF = 'marioap-afk/Calculadora_de_racks/.github/workflows/ci.yml@refs/heads/x'
    GITHUB_JOB = 'build-plugin'
    RUNNER_ENVIRONMENT = 'github-hosted'
    RUNNER_OS = 'Windows'
    RUNNER_TEMP = (Join-Path $work 'job-temp')
}

function Invoke-DotNetIn {
    param([Parameter(Mandatory)][Collections.IDictionary]$Context, [Parameter(Mandatory)][string[]]$Arguments)

    $saved = @{}
    foreach ($name in $authorized.Keys) {
        $saved[$name] = [Environment]::GetEnvironmentVariable($name)
        [Environment]::SetEnvironmentVariable($name, $(if ($Context.Contains($name)) { [string]$Context[$name] } else { $null }))
    }
    try {
        $output = @(& dotnet @Arguments 2>&1 | ForEach-Object { [string]$_ })
        return [pscustomobject]@{ ExitCode = $LASTEXITCODE; Text = $output -join "`n" }
    } finally {
        foreach ($name in $authorized.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) }
    }
}

function Assert-Case {
    param([Parameter(Mandatory)][string]$Name, [Parameter(Mandatory)][bool]$Condition, [string]$Detail = '')

    if ($Condition) {
        $script:passed++
        Write-Host "  OK  $Name"
    } else {
        $script:failures.Add($Name)
        Write-Host "  FALLA  $Name $Detail"
    }
}

function Get-Evaluation {
    param([Parameter(Mandatory)][Collections.IDictionary]$Context, [string[]]$Properties = @())

    $result = Invoke-DotNetIn $Context (@('msbuild', $project) + $Properties + '-getItem:PackageReference,Reference')
    if ($result.ExitCode -ne 0) { throw "Evaluation failed: $($result.Text)" }
    return ($result.Text.Substring($result.Text.IndexOf('{')) | ConvertFrom-Json).Items
}

function New-Context {
    param([Collections.IDictionary]$Change = @{})

    $context = [ordered]@{}
    foreach ($name in $authorized.Keys) { $context[$name] = $authorized[$name] }
    foreach ($name in $Change.Keys) { $context[$name] = $Change[$name] }
    return $context
}

function Assert-Rejected {
    param([string]$Name, [Collections.IDictionary]$Context, [string[]]$Arguments, [string]$Code = 'RACKCAD0301')

    $result = Invoke-DotNetIn $Context $Arguments
    # Nothing requested is not enough: the reference may just be missing. The order must fail with the guard's OWN error.
    $rejected = $result.ExitCode -ne 0 -and $result.Text -match "error $Code\b"
    # An NU1100/NU1101 would mean NuGet was already asking for the packages.
    $quiet = $result.Text -notmatch '(?i)NU11\d\d[^\n]*AutoCAD' -and
        @(Get-ChildItem -LiteralPath $packages -Recurse -File -Force).Count -eq 0
    # Only inside Actions, RACKCAD0301 also says which context it saw. Outside, that line must not appear.
    $explained = if ($Context['GITHUB_ACTIONS'] -ne 'true') {
        $result.Text -notmatch 'contexto recibido'
    } else {
        $Code -ne 'RACKCAD0301' -or $result.Text -match "contexto recibido: .*GITHUB_JOB='$($Context['GITHUB_JOB'])'"
    }
    Assert-Case $Name ($rejected -and $quiet -and $explained) `
        "(exit $($result.ExitCode); con ${Code}: $rejected; sin pedir los paquetes: $quiet; contexto: $explained)`n$($result.Text)"
}

try {
    New-Item -ItemType Directory -Force -Path $emptyFeed, $packages | Out-Null
    '<configuration><packageSources><clear /><add key="empty" value="' + $emptyFeed + '" /></packageSources></configuration>' |
        Set-Content -LiteralPath $config -Encoding utf8
    '{ "version": 3, "libraries": { "AutoCAD.NET/25.0.1": { "type": "package" } } }' | Set-Content -LiteralPath $staleAssets -Encoding utf8
    $restore = @("-p:RestoreConfigFile=$config", "-p:RestoreSources=$emptyFeed", '-p:EnableWindowsTargeting=true', '-v:minimal')

    Write-Host 'Contextos sin permiso: la referencia no se declara.'
    $denied = [ordered]@{
        'sin contexto' = @{}
        'CI generica' = @{ CI = 'true' }
        'Actions generica' = @{ CI = 'true'; GITHUB_ACTIONS = 'true' }
        'todo menos GITHUB_ACTIONS' = (New-Context @{ GITHUB_ACTIONS = $null })
        'todo menos RUNNER_TEMP' = (New-Context @{ RUNNER_TEMP = $null })
        'otro trabajo (tests)' = (New-Context @{ GITHUB_JOB = 'tests' })
        'otro workflow' = (New-Context @{ GITHUB_WORKFLOW_REF = 'marioap-afk/Calculadora_de_racks/.github/workflows/otro.yml@refs/heads/x' })
        'un fork' = (New-Context @{ GITHUB_WORKFLOW_REF = 'otro/Calculadora_de_racks/.github/workflows/ci.yml@refs/heads/x' })
        'runner propio' = (New-Context @{ RUNNER_ENVIRONMENT = 'self-hosted' })
        'otro sistema operativo' = (New-Context @{ RUNNER_OS = 'Linux' })
        'carpeta de paquetes fuera del trabajo' = (New-Context @{ RUNNER_TEMP = (Join-Path $work 'job') })
    }
    foreach ($name in $denied.Keys) {
        Assert-Case $name (@((Get-Evaluation $denied[$name] @($request, $isolated)).PackageReference).Count -eq 0)
    }
    Assert-Case 'sin carpeta de paquetes aislada' (@((Get-Evaluation (New-Context) @($request)).PackageReference).Count -eq 0)
    # Starts like the job folder, but .. takes it out.
    $escaping = "-p:RestorePackagesPath=$(Join-Path $work 'job-temp/../fuera/nuget-packages')"
    Assert-Case 'ruta que sale de la carpeta del trabajo con ..' (@((Get-Evaluation (New-Context) @($request, $escaping)).PackageReference).Count -eq 0)
    # In another workflow, so that forcing either internal property would be enough to get in.
    $forced = '-p:_RackCadAutoCADPackagesJob=true', "-p:_RackCadWorkflowFile=$($authorized.GITHUB_WORKFLOW_REF.Split('@')[0])"
    Assert-Case 'propiedades internas forzadas' (@((Get-Evaluation $denied['otro workflow'] (@($request, $isolated) + $forced)).PackageReference).Count -eq 0)

    Write-Host 'Trabajo autorizado, solo evaluado: una referencia, con su version y sus metadatos.'
    $allowed = @((Get-Evaluation (New-Context) @($request, $isolated)).PackageReference)
    $declared = $allowed | Select-Object Identity, Version, PrivateAssets, ExcludeAssets | ConvertTo-Json -Compress
    Assert-Case 'trabajo autorizado' ($declared -ceq '{"Identity":"AutoCAD.NET","Version":"[25.0.1]","PrivateAssets":"all","ExcludeAssets":"runtime"}') $declared

    Write-Host 'Modo normal: las DLL instaladas y ningun paquete.'
    $normal = Get-Evaluation @{}
    $references = @($normal.Reference | Where-Object { $_.HintPath -match 'AutoCAD 2025' } | ForEach-Object Identity | Sort-Object) -join ','
    Assert-Case 'modo normal' (@($normal.PackageReference).Count -eq 0 -and $references -eq 'AcCoreMgd,AcDbMgd,AcMgd')

    Write-Host 'Ordenes completas en otro trabajo de Actions: rechazo antes de que NuGet pida nada.'
    $other = New-Context @{ GITHUB_JOB = 'tests' }
    Assert-Rejected 'restore del proyecto' $other (@('restore', $project, $request, $isolated) + $restore)
    Assert-Rejected 'restore de la solucion' $other (@('restore', $solution, $request, $isolated) + $restore)
    Assert-Rejected 'restore con grafo estatico' $other (@('restore', $solution, $request, $isolated, '-p:RestoreUseStaticGraphEvaluation=true') + $restore)
    Assert-Rejected 'build con restauracion implicita' $other (@('build', $project, $request, $isolated) + $restore)
    Assert-Rejected 'build sin restaurar' $other (@('build', $project, '--no-restore', $request, $isolated) + $restore)
    $stale = @('msbuild', $project, '-t:ResolvePackageAssets', "-p:ProjectAssetsFile=$staleAssets", '-p:EnableWindowsTargeting=true', '-v:minimal')
    Assert-Rejected 'restauracion previa con los paquetes, sin la propiedad' $other $stale 'RACKCAD0302'

    Write-Host 'Ordenes completas fuera de Actions, como en una PC o en la nube: el mismo rechazo.'
    Assert-Rejected 'fuera de Actions: restore del proyecto' @{} (@('restore', $project, $request, $isolated) + $restore)
    Assert-Rejected 'fuera de Actions: build sin restaurar' @{} (@('build', $project, '--no-restore', $request, $isolated) + $restore)
    Assert-Rejected 'fuera de Actions: restauracion previa con los paquetes' @{} $stale 'RACKCAD0302'

    Write-Host 'Archivos del repositorio.'
    $declaring = @(Get-ChildItem -LiteralPath $root -Recurse -File -Include '*.csproj', '*.props', '*.targets' |
        Where-Object { (Get-Content -LiteralPath $_.FullName -Raw) -match '(?i)\bInclude\s*=\s*["''][^"'']*\bAutoCAD\.NET' } |
        ForEach-Object { [IO.Path]::GetRelativePath($root, $_.FullName) -replace '\\', '/' } |
        Where-Object { $_ -notmatch '(^|/)(bin|obj|artifacts|\.claude)/' })
    Assert-Case 'solo el Plugin declara el paquete' (($declaring -join ',') -ceq 'src/RackCad.Plugin/RackCad.Plugin.csproj') ($declaring -join ',')
    $workflow = (Get-Content -LiteralPath (Join-Path $root '.github/workflows/ci.yml') -Raw) -replace "`r", ''
    Assert-Case 'build-plugin es Build Plugin without AutoCAD' ($workflow -match '(?m)^  build-plugin:\n    name: Build Plugin without AutoCAD\n')
} finally {
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
}

# It must THROW: the caller uses &, and a script that ends with exit 1 does not stop whoever called it with &.
if ($failures.Count -ne 0) { throw "ADR-0003 guard: $($failures.Count) caso(s) fallaron: $($failures -join '; ')" }
Write-Host "OK: guarda de ADR-0003 — $passed casos superados."
