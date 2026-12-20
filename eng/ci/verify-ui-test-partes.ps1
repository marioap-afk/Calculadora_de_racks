#Requires -Version 7.0

# La suite de ventanas corre repartida en varias maquinas (ci.yml, `ui-tests-partes`). Este script comprueba que
# entre todas hicieron la suite ENTERA y una sola vez: junta los TRX de las partes y los compara con la lista completa
# que el propio ensamblado declara, sin las Legacy (ADR-0084) y sin repartir. Un filtro que deja de coincidir pasaria en verde sin correr nada
# (AGENTS.md, «Una seleccion de pruebas que no selecciona nada es un FALLO»); aqui se vuelve rojo.
#
# Se compara por METODO (clase.metodo) y no por caso: una teoria con datos que no se serializan se declara una vez y
# se expande al correr, asi que el numero de casos solo existe en el TRX.

[CmdletBinding()]
param(
    # Carpeta con ui-parte-1.trx ... ui-parte-N.trx y lista-completa.txt.
    [Parameter(Mandatory)]
    [string]$ResultsDirectory,

    [Parameter(Mandatory)]
    [ValidateRange(1, 16)]
    [int]$Parts
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function New-NameSet {
    return , [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
}

function Format-Names {
    param([Parameter(Mandatory)][AllowEmptyCollection()][string[]]$Names)

    $shown = @($Names | Sort-Object | Select-Object -First 20)
    $rest = $Names.Count - $shown.Count
    return ($shown -join "`n  ") + $(if ($rest -gt 0) { "`n  ... y $rest mas" } else { "" })
}

$listPath = Join-Path $ResultsDirectory "lista-completa.txt"
if (-not (Test-Path -LiteralPath $listPath -PathType Leaf)) {
    throw "Falta la lista completa de la suite: $listPath"
}

$declared = New-NameSet
foreach ($line in [IO.File]::ReadAllLines($listPath)) {
    if ($line.Trim().Length -gt 0) { [void]$declared.Add($line.Trim()) }
}
if ($declared.Count -eq 0) {
    throw "La lista completa de la suite esta vacia: $listPath"
}

$problems = [System.Collections.Generic.List[string]]::new()
$union = New-NameSet
$totalResults = 0

foreach ($part in 1..$Parts) {
    $trxPath = Join-Path $ResultsDirectory "ui-parte-$part.trx"
    if (-not (Test-Path -LiteralPath $trxPath -PathType Leaf)) {
        throw "Falta el TRX de la parte ${part}: $trxPath"
    }

    $trx = [System.Xml.XmlDocument]::new()
    $trx.Load($trxPath)
    $ns = [System.Xml.XmlNamespaceManager]::new($trx.NameTable)
    $ns.AddNamespace("t", "http://microsoft.com/schemas/VisualStudio/TeamTest/2010")

    $results = $trx.SelectNodes("//t:UnitTestResult", $ns).Count
    $passed = $trx.SelectNodes("//t:UnitTestResult[@outcome='Passed']", $ns).Count
    $notExecuted = $trx.SelectNodes("//t:UnitTestResult[@outcome='NotExecuted']", $ns).Count
    $methods = New-NameSet
    foreach ($node in $trx.SelectNodes("//t:UnitTest/t:TestMethod", $ns)) {
        [void]$methods.Add($node.GetAttribute("className") + "." + $node.GetAttribute("name"))
    }

    Write-Host "Parte ${part}: $($methods.Count) metodos, $results resultados ($passed pasaron, $notExecuted omitidos)."
    $totalResults += $results

    if ($results -eq 0 -or $methods.Count -eq 0) {
        $problems.Add("La parte $part no corrio ninguna prueba.")
    }

    $repeated = @($methods | Where-Object { $union.Contains($_) })
    if ($repeated.Count -gt 0) {
        $problems.Add("$($repeated.Count) metodos de la parte $part ya corrieron en otra parte:`n  $(Format-Names $repeated)")
    }
    $union.UnionWith($methods)
}

Write-Host "Entre las $Parts partes: $($union.Count) metodos, $totalResults resultados. La suite declara $($declared.Count) metodos."

$missing = @($declared | Where-Object { -not $union.Contains($_) })
if ($missing.Count -gt 0) {
    $problems.Add("$($missing.Count) metodos de la suite no corrieron en ninguna parte:`n  $(Format-Names $missing)")
}

$unknown = @($union | Where-Object { -not $declared.Contains($_) })
if ($unknown.Count -gt 0) {
    $problems.Add("$($unknown.Count) metodos corrieron y no estan en la lista completa:`n  $(Format-Names $unknown)")
}

if ($problems.Count -gt 0) {
    throw "Las partes no hacen la suite entera.`n" + ($problems -join "`n")
}

Write-Host "Las $Parts partes hacen la suite entera, sin repetir ninguna prueba."
