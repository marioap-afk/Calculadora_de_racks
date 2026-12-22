<#
.SYNOPSIS
Prueba positiva y negativa de verificar-paridad.ps1 sobre copias temporales de los datos.

.DESCRIPTION
Copia FEATURE-PARITY.md, NEW-SYSTEM-CHECKLIST.md y paridad/*.psv a una carpeta temporal, aplica una
alteracion por caso y comprueba el codigo de salida y la etiqueta del error. Nunca escribe en el
repositorio. Borra la carpeta temporal al terminar. Sale con 0 si pasan todos los casos.

.EXAMPLE
pwsh -NoProfile -File docs/paridad/probar-verificar-paridad.ps1
#>
[CmdletBinding()]
param()

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$Utf8 = New-Object System.Text.UTF8Encoding($false)
$Raya = [string][char]0x2014
$Fuente = Split-Path -Parent $PSScriptRoot
$Verificador = Join-Path $PSScriptRoot 'verificar-paridad.ps1'
$Motor = (Get-Process -Id $PID).Path
$Raiz = Join-Path ([IO.Path]::GetTempPath()) ('rackcad-paridad-' + [guid]::NewGuid().ToString('N'))
$Fallos = New-Object 'System.Collections.Generic.List[string]'
$Total = 0
$UltimaCopia = ''

function New-ParityCopy([string]$Nombre) {
    $docs = Join-Path $Raiz $Nombre
    $null = New-Item -ItemType Directory -Path (Join-Path $docs 'paridad')
    Copy-Item -LiteralPath (Join-Path $Fuente 'FEATURE-PARITY.md') -Destination $docs
    Copy-Item -LiteralPath (Join-Path $Fuente 'NEW-SYSTEM-CHECKLIST.md') -Destination $docs
    Get-ChildItem -LiteralPath (Join-Path $Fuente 'paridad') -Filter '*.psv' |
        ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $docs 'paridad') }
    return $docs
}

function Edit-ParityText([string]$Docs, [string]$Relativa, [scriptblock]$Cambio) {
    $ruta = Join-Path $Docs $Relativa
    $antes = [IO.File]::ReadAllText($ruta, $Utf8)
    $despues = [string](& $Cambio $antes)
    if ($despues -ceq $antes) { throw "La alteracion de $Relativa no cambio nada: el caso no prueba lo que dice." }
    [IO.File]::WriteAllText($ruta, $despues, $Utf8)
}

function Edit-ParityLine([string]$Docs, [string]$Relativa, [string]$Prefijo, [scriptblock]$Cambio) {
    Edit-ParityText $Docs $Relativa {
        param($t)
        $lineas = $t.Replace("`r`n", "`n").Split("`n")
        $hecho = $false
        $nuevas = foreach ($l in $lineas) {
            if (-not $hecho -and $l.StartsWith($Prefijo)) { $hecho = $true; & $Cambio $l } else { $l }
        }
        if (-not $hecho) { throw "No hay linea que empiece por '$Prefijo' en $Relativa" }
        (@($nuevas) -join "`r`n")
    }.GetNewClosure()
}

function Invoke-ParityVerifier([string]$Docs, [switch]$Escribir) {
    $argumentos = @('-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', $Verificador, '-Docs', $Docs)
    if ($Escribir) { $argumentos += '-Escribir' }
    $salida = & $Motor @argumentos 2>&1 | Out-String
    return [pscustomobject]@{ Codigo = $LASTEXITCODE; Salida = $salida }
}

function Test-ParityCase([string]$Nombre, [int]$Codigo, [string]$Etiqueta, [scriptblock]$Preparar, [switch]$Escribir) {
    $script:Total++
    $docs = New-ParityCopy $Nombre
    try {
        if ($null -ne $Preparar) { & $Preparar $docs }
        $r = Invoke-ParityVerifier $docs -Escribir:$Escribir
        $ok = ($r.Codigo -eq $Codigo) -and ($Etiqueta -eq '' -or $r.Salida.Contains($Etiqueta))
    }
    catch {
        $ok = $false
        $r = [pscustomobject]@{ Codigo = 'excepcion'; Salida = $_.Exception.Message }
    }
    if ($ok) { Write-Output "PASS $Nombre" }
    else {
        Write-Output "FAIL $Nombre (codigo $($r.Codigo), se esperaba $Codigo con '$Etiqueta')"
        Write-Output ($r.Salida.TrimEnd() -split "`n" | ForEach-Object { "     $_" })
        $Fallos.Add($Nombre)
    }
    $script:UltimaCopia = $docs
}

try {
    $null = New-Item -ItemType Directory -Path $Raiz

    # Lo que los casos necesitan saber de los datos se deduce de ellos, no se fija aqui: la prueba sigue valiendo
    # cuando una iniciativa actualiza la matriz o anade un sistema.
    $lineasSistemas = @((Get-Content -LiteralPath (Join-Path $Fuente 'paridad/sistemas.psv') -Encoding UTF8) | Where-Object { $_ -ne '' })
    $PrimerSistema = $lineasSistemas[1].Split('|')[0]
    $PrimerNombre = $lineasSistemas[1].Split('|')[1]
    $UltimoSistema = $lineasSistemas[$lineasSistemas.Length - 1].Split('|')[0]
    $filaA = @((Get-Content -LiteralPath (Join-Path $Fuente 'paridad/A.psv') -Encoding UTF8) | Where-Object { $_.StartsWith('C01|') })[0]
    $EstadoNuevo = if ($filaA.Split('|')[1] -ceq 'F') { 'P' } else { 'F' }
    $EtiquetaNueva = @{ F = 'Falta'; P = 'Parcial' }[$EstadoNuevo]

    # Positivos.
    Test-ParityCase 'positivo-datos-del-repositorio' 0 'Paridad OK' $null
    Test-ParityCase 'positivo-escribir-es-idempotente' 0 'ya estaba al dia' $null -Escribir
    $docs = $script:UltimaCopia
    $original = [IO.File]::ReadAllBytes((Join-Path $Fuente 'FEATURE-PARITY.md'))
    $regenerado = [IO.File]::ReadAllBytes((Join-Path $docs 'FEATURE-PARITY.md'))
    $Total++
    if ([Convert]::ToBase64String($original) -ceq [Convert]::ToBase64String($regenerado)) { Write-Output 'PASS positivo-escribir-no-cambia-bytes' }
    else { Write-Output 'FAIL positivo-escribir-no-cambia-bytes'; $Fallos.Add('positivo-escribir-no-cambia-bytes') }

    # Omision y criterio nuevo sin clasificar.
    Test-ParityCase 'omision-fila-borrada' 1 '[OMISION] C05' {
        param($d) Edit-ParityLine $d 'paridad/A.psv' 'C05|' { param($l) $null }
    }
    Test-ParityCase 'criterio-nuevo-sin-fila' 1 '[OMISION] C99' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) $l; "- [ ] C99 $Raya Criterio de prueba." }
    }
    Test-ParityCase 'criterio-con-prefijo-sin-grupo' 1 '[CRITERIO]' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] T10 $Raya" { param($l) $l; "- [ ] Z01 $Raya Grupo que no existe." }
    }
    Test-ParityCase 'fila-sin-criterio-en-checklist' 1 'C99 no existe en NEW-SYSTEM-CHECKLIST.md' {
        param($d) Edit-ParityLine $d 'paridad/A.psv' 'C01|' { param($l) $l; ('C99' + $l.Substring(3)) }
    }
    # Casillas con forma casi correcta: antes se ignoraban en silencio.
    $casillas = [ordered]@{
        'casilla-con-guion'      = '- [ ] C99 - Criterio con guion.'
        'casilla-en-minuscula'   = "- [ ] c99 $Raya Criterio en minuscula."
        'casilla-con-asterisco'  = "* [ ] C99 $Raya Criterio con otro marcador."
        'casilla-con-tres-cifras' = "- [ ] C100 $Raya Criterio de tres cifras."
        'casilla-con-dos-espacios' = "- [ ] C99  $Raya Criterio con dos espacios."
    }
    foreach ($nombre in $casillas.Keys) {
        $script:LineaCasilla = $casillas[$nombre]
        Test-ParityCase $nombre 1 '[FORMATO] NEW-SYSTEM-CHECKLIST.md' {
            param($d) $linea = $script:LineaCasilla
            Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) $l; $linea }.GetNewClosure()
        }
    }
    Test-ParityCase 'barra-en-el-texto-del-criterio' 1 "contiene '|'" {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) $l + ' | otra columna' }
    }

    # Duplicados.
    Test-ParityCase 'duplicado-en-el-mismo-archivo' 1 '[DUPLICADO]' {
        param($d) Edit-ParityLine $d 'paridad/B.psv' 'U01|' { param($l) $l; $l }
    }
    Test-ParityCase 'duplicado-en-otro-archivo' 1 '[DUPLICADO] C.psv' {
        param($d) $fila = @((Get-Content -LiteralPath (Join-Path $d 'paridad/A.psv') -Encoding UTF8) | Where-Object { $_.StartsWith('V01|') })[0]
        Edit-ParityLine $d 'paridad/C.psv' 'M01|' { param($l) $l; $fila }.GetNewClosure()
    }
    Test-ParityCase 'duplicado-en-checklist' 1 '[DUPLICADO]' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] P01 $Raya" { param($l) $l; $l }
    }
    Test-ParityCase 'sistema-duplicado' 1 '[DUPLICADO] sistemas.psv' {
        param($d) Edit-ParityLine $d 'paridad/sistemas.psv' "$PrimerSistema|" { param($l) $l; $l }
    }

    # Estados invalidos.
    Test-ParityCase 'estado-desconocido' 1 '[ESTADO] C.psv' {
        param($d) Edit-ParityLine $d 'paridad/C.psv' 'T03|' { param($l) 'T03|D' + $l.Substring(5) }
    }
    Test-ParityCase 'estado-en-minuscula' 1 '[ESTADO]' {
        param($d) Edit-ParityLine $d 'paridad/A.psv' 'V01|' { param($l) 'V01|s' + $l.Substring(5) }
    }
    Test-ParityCase 'estado-vacio' 1 '[ESTADO]' {
        param($d) Edit-ParityLine $d 'paridad/B.psv' 'P05|' { param($l) 'P05|' + $l.Substring(5) }
    }

    # Sistemas sin clasificar.
    Test-ParityCase 'sistema-nuevo-sin-columna' 1 '[SISTEMA]' {
        param($d) Edit-ParityText $d 'paridad/sistemas.psv' { param($t) $t.TrimEnd() + "`r`nZZ9|Sistema de prueba|rama de prueba`r`n" }
    }
    Test-ParityCase 'columna-sin-sistema' 1 '[SISTEMA]' {
        param($d) Edit-ParityLine $d 'paridad/sistemas.psv' "$UltimoSistema|" { param($l) $null }
    }

    # Cierre y controles fuera de la matriz.
    Test-ParityCase 'control-x-en-la-matriz' 1 'X01 es de control' {
        param($d) Edit-ParityLine $d 'paridad/C.psv' 'T10|' { param($l) $l; ('X01' + $l.Substring(3)) }
    }
    Test-ParityCase 'cierre-q-en-la-matriz' 1 'Q01 es de cierre' {
        param($d) Edit-ParityLine $d 'paridad/A.psv' 'C01|' { param($l) $l; ('Q01' + $l.Substring(3)) }
    }

    # Formato.
    Test-ParityCase 'fila-en-archivo-equivocado' 1 '[FORMATO]' {
        param($d) $fila = @((Get-Content -LiteralPath (Join-Path $d 'paridad/A.psv') -Encoding UTF8) | Where-Object { $_.StartsWith('C01|') })[0]
        Edit-ParityLine $d 'paridad/A.psv' 'C01|' { param($l) $null }
        Edit-ParityLine $d 'paridad/B.psv' 'U01|' { param($l) $l; $fila }.GetNewClosure()
    }
    Test-ParityCase 'campo-de-menos' 1 '[FORMATO]' {
        param($d) Edit-ParityLine $d 'paridad/C.psv' 'M04|' { param($l) $l.Substring(0, $l.LastIndexOf('|')) }
    }
    Test-ParityCase 'nota-vacia' 1 '[FORMATO]' {
        param($d) Edit-ParityLine $d 'paridad/A.psv' 'C02|' { param($l) $p = $l.Split('|'); $p[$p.Length - 2] = ' '; $p -join '|' }
    }
    Test-ParityCase 'psv-vacio' 1 '[FORMATO] B.psv' {
        param($d) Edit-ParityText $d 'paridad/B.psv' { param($t) '' }
    }
    Test-ParityCase 'marca-ausente' 1 '[FORMATO]' {
        param($d) Edit-ParityLine $d 'FEATURE-PARITY.md' '<!-- paridad:fin resumen -->' { param($l) $null }
    }

    # Matriz desincronizada, regeneracion y negativa de escritura.
    Test-ParityCase 'matriz-editada-a-mano' 1 '[DESINCRONIZADA]' {
        param($d) Edit-ParityText $d 'FEATURE-PARITY.md' { param($t) $t.Replace("<!-- paridad:inicio resumen -->`r`n| Clave |", "<!-- paridad:inicio resumen -->`r`n| Clave  |").Replace("<!-- paridad:inicio resumen -->`n| Clave |", "<!-- paridad:inicio resumen -->`n| Clave  |") }
    }
    Test-ParityCase 'dato-cambiado-sin-regenerar' 1 "[DESINCRONIZADA] FEATURE-PARITY.md, seccion 'resumen'" {
        param($d) Edit-ParityLine $d 'paridad/A.psv' 'C01|' { param($l) 'C01|' + $EstadoNuevo + $l.Substring(5) }
    }
    Test-ParityCase 'dato-cambiado-y-regenerado' 0 'regenerado' {
        param($d) Edit-ParityLine $d 'paridad/A.psv' 'C01|' { param($l) 'C01|' + $EstadoNuevo + $l.Substring(5) }
    } -Escribir
    $docs = $script:UltimaCopia
    $Total++
    $texto = [IO.File]::ReadAllText((Join-Path $docs 'FEATURE-PARITY.md'), $Utf8)
    $comprobado = Invoke-ParityVerifier $docs
    $antes = [IO.File]::ReadAllText((Join-Path $Fuente 'FEATURE-PARITY.md'), $Utf8).Replace("`r`n", "`n").Split("`n")
    $despues = $texto.Replace("`r`n", "`n").Split("`n")
    $filaC01 = @($despues | Where-Object { $_.StartsWith('| C01 | ') -and $_.Split('|').Length -gt 4 })[0]
    $resumenAntes = @($antes | Where-Object { $_.StartsWith("| $PrimerSistema | ") })[0]
    $resumenDespues = @($despues | Where-Object { $_.StartsWith("| $PrimerSistema | ") })[0]
    $inicioBloque = [Array]::IndexOf($despues, "### $PrimerNombre")
    $lista = @($despues[($inicioBloque + 1)..($inicioBloque + 5)] | Where-Object { $_.StartsWith("- **$EtiquetaNueva**. ") })
    if ($comprobado.Codigo -eq 0 -and $filaC01.Split('|')[3].Trim() -ceq $EstadoNuevo -and $resumenAntes -cne $resumenDespues -and
        $lista.Count -eq 1 -and $lista[0] -match '\bC01\b') {
        Write-Output 'PASS regenerado-cuadra-en-las-tres-secciones'
    }
    else { Write-Output 'FAIL regenerado-cuadra-en-las-tres-secciones'; $Fallos.Add('regenerado-cuadra-en-las-tres-secciones') }

    Test-ParityCase 'escribir-con-datos-invalidos-no-escribe' 1 '[ESTADO]' {
        param($d) Edit-ParityLine $d 'paridad/A.psv' 'C01|' { param($l) 'C01|D' + $l.Substring(5) }
    } -Escribir
    $docs = $script:UltimaCopia
    $Total++
    $intacto = [IO.File]::ReadAllBytes((Join-Path $docs 'FEATURE-PARITY.md'))
    if ([Convert]::ToBase64String($original) -ceq [Convert]::ToBase64String($intacto)) { Write-Output 'PASS escribir-con-datos-invalidos-deja-el-archivo' }
    else { Write-Output 'FAIL escribir-con-datos-invalidos-deja-el-archivo'; $Fallos.Add('escribir-con-datos-invalidos-deja-el-archivo') }
}
finally {
    if (Test-Path -LiteralPath $Raiz) { Remove-Item -LiteralPath $Raiz -Recurse -Force }
}

Write-Output "Casos: $Total, fallidos: $($Fallos.Count)."
if ($Fallos.Count -gt 0) { exit 1 }
exit 0
