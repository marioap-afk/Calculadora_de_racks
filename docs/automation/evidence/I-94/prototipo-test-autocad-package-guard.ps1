#Requires -Version 7.0
<#
.SYNOPSIS
  Tests of the ADR-0003 guard (I-94): the AutoCAD packages may only be used by the CI job "Build Plugin without AutoCAD".
.DESCRIPTION
  Safe to run anywhere, with or without AutoCAD. Restore only ever sees an EMPTY local folder as its source and its own
  empty package folder, so not even a broken guard can download anything. The authorized context is only EVALUATED here,
  never restored. verify-autocad-references.ps1 runs this before its positive restore.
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
    $downloaded = @(Get-ChildItem -LiteralPath $packages -Recurse -File -Force).Count
    # An NU1100/NU1101 would mean NuGet was already asking for the packages.
    Assert-Case $Name ($result.ExitCode -ne 0 -and $result.Text -match "error $Code\b" -and
        $result.Text -notmatch '(?i)NU11\d\d[^\n]*AutoCAD' -and $downloaded -eq 0) "(exit $($result.ExitCode))`n$($result.Text)"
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

    Write-Host 'Trabajo autorizado, solo evaluado: una referencia, con su version y sus metadatos.'
    $allowed = @((Get-Evaluation (New-Context) @($request, $isolated)).PackageReference)
    Assert-Case 'trabajo autorizado' ($allowed.Count -eq 1 -and $allowed[0].Identity -ceq 'AutoCAD.NET' -and $allowed[0].Version -ceq '[25.0.1]' -and
        $allowed[0].PrivateAssets -ceq 'all' -and $allowed[0].ExcludeAssets -ceq 'runtime')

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
    Assert-Rejected 'restauracion previa con los paquetes, sin la propiedad' $other `
        @('msbuild', $project, '-t:ResolvePackageAssets', "-p:ProjectAssetsFile=$staleAssets", '-p:EnableWindowsTargeting=true', '-v:minimal') 'RACKCAD0302'

    Write-Host 'Archivos del repositorio.'
    $declaring = @(Get-ChildItem -LiteralPath $root -Recurse -File -Include '*.csproj', '*.props', '*.targets' |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj|artifacts|\.claude)[\\/]' -and (Get-Content -LiteralPath $_.FullName -Raw) -match '(?i)Include\s*=\s*"AutoCAD\.NET' } |
        ForEach-Object { [IO.Path]::GetRelativePath($root, $_.FullName) -replace '\\', '/' })
    Assert-Case 'solo el Plugin declara el paquete' (($declaring -join ',') -ceq 'src/RackCad.Plugin/RackCad.Plugin.csproj') ($declaring -join ',')
    $workflow = (Get-Content -LiteralPath (Join-Path $root '.github/workflows/ci.yml') -Raw) -replace "`r", ''
    Assert-Case 'build-plugin es Build Plugin without AutoCAD' ($workflow -match '(?m)^  build-plugin:\n    name: Build Plugin without AutoCAD\n')
} finally {
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
}

if ($failures.Count -ne 0) { throw "ADR-0003 guard: $($failures.Count) caso(s) fallaron: $($failures -join '; ')" }
Write-Host "OK: guarda de ADR-0003 — $passed casos superados."
