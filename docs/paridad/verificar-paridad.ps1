<#
.SYNOPSIS
Valida los datos de la matriz de paridad funcional y regenera sus tablas desde los .psv.

.DESCRIPTION
Fuentes de verdad, todas bajo docs/:
  NEW-SYSTEM-CHECKLIST.md   texto y orden de cada criterio (lineas "- [ ] C01 <raya U+2014> texto").
                            Toda linea con casilla ("- [ ]", "* [x]"...) debe tener esa forma exacta, o es un error.
  paridad/grupos.psv        prefijo del criterio -> tipo (funcional, cierre, control), archivo de datos y titulo.
  paridad/sistemas.psv      columnas de la matriz, en orden.
  paridad/A.psv B.psv C.psv un estado por sistema, nota y evidencia de cada criterio funcional.

Solo los criterios de tipo "funcional" tienen fila en la matriz y cuentan en los totales. Los de cierre (Q)
y los controles (X) viven solo en el checklist.

FEATURE-PARITY.md se genera entre las marcas <!-- paridad:inicio NOMBRE --> y <!-- paridad:fin NOMBRE -->.
Todo lo que esta fuera de las marcas se edita a mano.

Sin -Escribir solo comprueba y no modifica nada. Con -Escribir regenera las secciones, solo si los datos
son validos. Sale con 0 si todo cuadra y con 1 si hay algun error. No necesita nada fuera de PowerShell
(Windows PowerShell 5.1 o PowerShell 7).

.PARAMETER Docs
Carpeta docs/ que se valida. Por defecto, la que contiene a esta carpeta.

.PARAMETER Escribir
Regenera las secciones de FEATURE-PARITY.md a partir de los datos.

.EXAMPLE
pwsh -NoProfile -File docs/paridad/verificar-paridad.ps1

.EXAMPLE
pwsh -NoProfile -File docs/paridad/verificar-paridad.ps1 -Escribir
#>
[CmdletBinding()]
param(
    [string]$Docs = '',
    [switch]$Escribir
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'
# Windows PowerShell 5.1 no conoce $PSScriptRoot en los valores por defecto de param().
if ($Docs -eq '') { $Docs = Split-Path -Parent $PSScriptRoot }

# El codigo es ASCII a proposito: Windows PowerShell 5.1 lee un .ps1 sin BOM como ANSI. Los datos se leen
# siempre como UTF-8; los pocos caracteres no ASCII que se generan se escriben por su codigo.
$Utf8 = New-Object System.Text.UTF8Encoding($false)
$Raya = [string][char]0x2014
$Errores = New-Object 'System.Collections.Generic.List[string]'
$CodigosEstado = @('F', 'P', 'V', 'S', 'N')
$NombresEstado = @{ F = 'Falta'; P = 'Parcial'; V = 'Por verificar'; S = 'Soporte'; N = 'No aplica' }
$Tipos = @('funcional', 'cierre', 'control')

function Add-ParityError([string]$Codigo, [string]$Mensaje) {
    $Errores.Add("[$Codigo] $Mensaje")
}

function Read-ParityLines([string]$Ruta) {
    if (-not (Test-Path -LiteralPath $Ruta -PathType Leaf)) {
        Add-ParityError 'FORMATO' "No existe $Ruta"
        return , ([string[]]@())
    }
    $texto = [IO.File]::ReadAllText($Ruta, $Utf8).TrimStart([char]0xFEFF)
    $lineas = [string[]]$texto.Replace("`r`n", "`n").Split("`n")
    if ($lineas.Length -gt 0 -and $lineas[$lineas.Length - 1] -eq '') {
        $lineas = [string[]]@($lineas | Select-Object -First ($lineas.Length - 1))
    }
    return , $lineas
}

# Lee un .psv con cabecera fija. Devuelve filas { Linea; Campos } o $null si la cabecera no coincide.
function Read-ParityTable([string]$Ruta, [string[]]$Cabecera, [string]$CodigoCabecera) {
    $nombre = Split-Path -Leaf $Ruta
    $lineas = Read-ParityLines $Ruta
    $filas = New-Object 'System.Collections.Generic.List[object]'
    if ($lineas.Length -eq 0) {
        Add-ParityError 'FORMATO' "$nombre esta vacio o no existe"
        return $null
    }
    $esperada = $Cabecera -join '|'
    if ($lineas[0] -cne $esperada) {
        $leidas = $lineas[0].Split('|')
        $faltan = @($Cabecera | Where-Object { $leidas -cnotcontains $_ })
        $sobran = @($leidas | Where-Object { $Cabecera -cnotcontains $_ })
        $detalle = "esperada '$esperada', leida '$($lineas[0])'"
        if ($faltan.Count -gt 0) { $detalle += "; faltan: $($faltan -join ', ')" }
        if ($sobran.Count -gt 0) { $detalle += "; sobran: $($sobran -join ', ')" }
        Add-ParityError $CodigoCabecera "Cabecera de $nombre no coincide ($detalle)"
        return $null
    }
    for ($i = 1; $i -lt $lineas.Length; $i++) {
        $n = $i + 1
        if ($lineas[$i].Trim() -eq '') {
            Add-ParityError 'FORMATO' "$nombre linea ${n}: linea vacia"
            continue
        }
        $campos = $lineas[$i].Split('|')
        if ($campos.Length -ne $Cabecera.Length) {
            Add-ParityError 'FORMATO' "$nombre linea ${n}: $($campos.Length) campos, se esperaban $($Cabecera.Length)"
            continue
        }
        $filas.Add([pscustomobject]@{ Linea = $n; Campos = $campos })
    }
    return , $filas
}

$Paridad = Join-Path $Docs 'paridad'

# 1. Grupos de criterios.
$Grupos = [ordered]@{}
$tabla = Read-ParityTable (Join-Path $Paridad 'grupos.psv') @('Prefijo', 'Tipo', 'Datos', 'Titulo') 'FORMATO'
if ($null -ne $tabla) {
    foreach ($f in $tabla) {
        $p, $t, $d, $ti = $f.Campos
        $donde = "grupos.psv linea $($f.Linea)"
        if ($p -cnotmatch '^[A-Z]$') { Add-ParityError 'FORMATO' "${donde}: prefijo '$p' no es una letra mayuscula"; continue }
        if ($Grupos.Contains($p)) { Add-ParityError 'DUPLICADO' "${donde}: prefijo $p repetido"; continue }
        if ($Tipos -cnotcontains $t) { Add-ParityError 'FORMATO' "${donde}: tipo '$t' no es funcional, cierre ni control"; continue }
        if ($t -ceq 'funcional' -and ($d -cnotmatch '^[A-Z]$' -or $ti.Trim() -eq '')) {
            Add-ParityError 'FORMATO' "${donde}: un grupo funcional necesita archivo de datos (una letra) y titulo"; continue
        }
        if ($t -cne 'funcional' -and $d -ne '') {
            Add-ParityError 'FORMATO' "${donde}: el grupo $p ($t) no entra en la matriz y no lleva archivo de datos"; continue
        }
        $Grupos[$p] = [pscustomobject]@{ Prefijo = $p; Tipo = $t; Datos = $d; Titulo = $ti }
    }
}

# 2. Sistemas (columnas de la matriz).
$Sistemas = New-Object 'System.Collections.Generic.List[object]'
$tabla = Read-ParityTable (Join-Path $Paridad 'sistemas.psv') @('Clave', 'Sistema', 'Corte auditado') 'FORMATO'
if ($null -ne $tabla) {
    foreach ($f in $tabla) {
        $clave, $nombre, $corte = $f.Campos
        $donde = "sistemas.psv linea $($f.Linea)"
        if ($clave -cnotmatch '^[A-Z][A-Z0-9]{1,3}$') { Add-ParityError 'FORMATO' "${donde}: clave '$clave' no valida"; continue }
        if (@($Sistemas | Where-Object { $_.Clave -ceq $clave }).Count -gt 0) { Add-ParityError 'DUPLICADO' "${donde}: sistema $clave repetido"; continue }
        if ($nombre.Trim() -eq '' -or $corte.Trim() -eq '') { Add-ParityError 'FORMATO' "${donde}: falta el nombre o el corte auditado de $clave"; continue }
        $Sistemas.Add([pscustomobject]@{ Clave = $clave; Nombre = $nombre; Corte = $corte })
    }
}
$Claves = [string[]]@($Sistemas | ForEach-Object { $_.Clave })

# 3. Criterios del checklist.
$Criterios = New-Object 'System.Collections.Generic.List[object]'
$PorId = @{}
$patron = '^- \[[ xX]\] ([A-Z][0-9]{2}) ' + $Raya + ' (.+)$'
$lineas = Read-ParityLines (Join-Path $Docs 'NEW-SYSTEM-CHECKLIST.md')
for ($i = 0; $i -lt $lineas.Length; $i++) {
    if ($lineas[$i] -cnotmatch $patron) {
        # Una casilla con forma casi correcta (guion en vez de raya, minuscula, otro marcador, ID de tres cifras)
        # seria un criterio ignorado en silencio: se rechaza.
        if ($lineas[$i] -match '^\s*[-*+]\s*\[[ xX]\]') {
            Add-ParityError 'FORMATO' ("NEW-SYSTEM-CHECKLIST.md linea $($i + 1): casilla sin la forma '- [ ] C01 $Raya texto' " +
                "(una letra mayuscula, dos cifras, un espacio, raya U+2014, un espacio)")
        }
        continue
    }
    $id = $Matches[1]
    $texto = $Matches[2]
    $donde = "NEW-SYSTEM-CHECKLIST.md linea $($i + 1)"
    if ($PorId.ContainsKey($id)) { Add-ParityError 'DUPLICADO' "${donde}: criterio $id repetido"; continue }
    $g = $id.Substring(0, 1)
    if (-not $Grupos.Contains($g)) {
        Add-ParityError 'CRITERIO' "${donde}: $id no tiene grupo en grupos.psv (criterio nuevo sin clasificar)"; continue
    }
    if ($Grupos[$g].Tipo -ceq 'funcional' -and $texto.Contains('|')) {
        Add-ParityError 'FORMATO' "${donde}: el texto de $id contiene '|', que romperia la tabla generada"; continue
    }
    $c = [pscustomobject]@{ Id = $id; Texto = $texto; Grupo = $Grupos[$g] }
    $PorId[$id] = $c
    $Criterios.Add($c)
}
if ($Criterios.Count -eq 0) { Add-ParityError 'FORMATO' ("NEW-SYSTEM-CHECKLIST.md no tiene criterios con la forma '- [ ] C01 $Raya texto'") }

# 4. Filas de la matriz.
$Filas = @{}
$ArchivosIlegibles = New-Object 'System.Collections.Generic.List[string]'
$cabecera = [string[]](@('ID') + $Claves + @('Nota', 'Evidencia'))
$archivos = @($Grupos.Values | Where-Object { $_.Tipo -ceq 'funcional' } | ForEach-Object { $_.Datos } | Select-Object -Unique)
foreach ($a in $archivos) {
    $tabla = Read-ParityTable (Join-Path $Paridad "$a.psv") $cabecera 'SISTEMA'
    if ($null -eq $tabla) { $ArchivosIlegibles.Add($a); continue }
    foreach ($f in $tabla) {
        $c = $f.Campos
        $id = $c[0]
        $donde = "$a.psv linea $($f.Linea)"
        if ($id -cnotmatch '^[A-Z][0-9]{2}$') { Add-ParityError 'FORMATO' "${donde}: ID '$id' no valido"; continue }
        $g = $id.Substring(0, 1)
        if (-not $Grupos.Contains($g)) { Add-ParityError 'CRITERIO' "${donde}: $id no tiene grupo en grupos.psv"; continue }
        $grupo = $Grupos[$g]
        if ($grupo.Tipo -cne 'funcional') {
            Add-ParityError 'FUERA' "${donde}: $id es de $($grupo.Tipo); no entra en la matriz funcional ni en sus totales"; continue
        }
        if ($grupo.Datos -cne $a) { Add-ParityError 'FORMATO' "${donde}: $id pertenece a $($grupo.Datos).psv" }
        if ($Filas.ContainsKey($id)) { Add-ParityError 'DUPLICADO' "${donde}: $id ya tiene fila en $($Filas[$id].Donde)"; continue }
        if (-not $PorId.ContainsKey($id)) { Add-ParityError 'CRITERIO' "${donde}: $id no existe en NEW-SYSTEM-CHECKLIST.md" }
        $estados = @{}
        for ($k = 0; $k -lt $Claves.Length; $k++) {
            $v = $c[$k + 1]
            if ($CodigosEstado -cnotcontains $v) {
                Add-ParityError 'ESTADO' "${donde}: $id/$($Claves[$k]) = '$v'; se espera F, P, V, S o N"
            }
            $estados[$Claves[$k]] = $v
        }
        $nota = $c[$c.Length - 2]
        $evidencia = $c[$c.Length - 1]
        if ($nota.Trim() -eq '') { Add-ParityError 'FORMATO' "${donde}: $id sin nota que justifique los estados" }
        if ($evidencia.Trim() -eq '') { Add-ParityError 'FORMATO' "${donde}: $id sin evidencia" }
        $Filas[$id] = [pscustomobject]@{ Donde = $donde; Estados = $estados; Nota = $nota; Evidencia = $evidencia }
    }
}

# 5. Todo criterio funcional tiene fila y ninguna fila queda sin criterio.
foreach ($c in $Criterios) {
    if ($c.Grupo.Tipo -cne 'funcional') { continue }
    if ($ArchivosIlegibles -ccontains $c.Grupo.Datos) { continue }
    if (-not $Filas.ContainsKey($c.Id)) {
        Add-ParityError 'OMISION' "$($c.Id) esta en el checklist pero no tiene fila en $($c.Grupo.Datos).psv (sin clasificar)"
    }
}

function Get-FunctionalCriteria {
    return , @($Criterios | Where-Object { $_.Grupo.Tipo -ceq 'funcional' -and $Filas.ContainsKey($_.Id) })
}

# 6. Secciones generadas.
function New-SummarySection {
    $r = New-Object 'System.Collections.Generic.List[string]'
    $r.Add('| Clave | Sistema | Falta | Parcial | Por verificar | Soporte | No aplica |')
    $r.Add('|---|---|---:|---:|---:|---:|---:|')
    $funcionales = Get-FunctionalCriteria
    foreach ($s in $Sistemas) {
        $cuentas = foreach ($e in $CodigosEstado) {
            @($funcionales | Where-Object { $Filas[$_.Id].Estados[$s.Clave] -ceq $e }).Count
        }
        $r.Add("| $($s.Clave) | $($s.Nombre) | $($cuentas -join ' | ') |")
    }
    return , $r.ToArray()
}

function New-BySystemSection {
    $r = New-Object 'System.Collections.Generic.List[string]'
    $funcionales = Get-FunctionalCriteria
    $primero = $true
    foreach ($s in $Sistemas) {
        if (-not $primero) { $r.Add('') }
        $primero = $false
        $r.Add("### $($s.Nombre)")
        $r.Add('')
        foreach ($e in @('F', 'P', 'V')) {
            $ids = @($funcionales | Where-Object { $Filas[$_.Id].Estados[$s.Clave] -ceq $e } | ForEach-Object { $_.Id })
            if ($ids.Count -gt 0) { $r.Add("- **$($NombresEstado[$e])**. $($ids -join ', ').") }
        }
    }
    return , $r.ToArray()
}

function New-CriteriaSection {
    $r = New-Object 'System.Collections.Generic.List[string]'
    $funcionales = Get-FunctionalCriteria
    $evidencia = 'Evidencia de c' + [char]0xF3 + 'digo'
    $primero = $true
    foreach ($g in @($Grupos.Values | Where-Object { $_.Tipo -ceq 'funcional' })) {
        $delGrupo = @($funcionales | Where-Object { $_.Grupo.Prefijo -ceq $g.Prefijo })
        if ($delGrupo.Count -eq 0) { continue }
        if (-not $primero) { $r.Add('') }
        $primero = $false
        $r.Add("### $($g.Titulo)")
        $r.Add('')
        $r.Add("| Clave | Criterio | $($Claves -join ' | ') |")
        $r.Add('|---|---|' + ('---|' * $Claves.Length))
        foreach ($c in $delGrupo) {
            $estados = foreach ($k in $Claves) { $Filas[$c.Id].Estados[$k] }
            $r.Add("| $($c.Id) | $($c.Texto) | $($estados -join ' | ') |")
        }
        $r.Add('')
        $r.Add("| Clave | Diferencias y alcance | $evidencia |")
        $r.Add('|---|---|---|')
        foreach ($c in $delGrupo) {
            $r.Add("| $($c.Id) | $($Filas[$c.Id].Nota) | $($Filas[$c.Id].Evidencia) |")
        }
    }
    return , $r.ToArray()
}

$RutaMatriz = Join-Path $Docs 'FEATURE-PARITY.md'
$Cambiada = $false
if ($Errores.Count -eq 0) {
    $bruto = [IO.File]::ReadAllText($RutaMatriz, $Utf8)
    $salto = if ($bruto.Contains("`r`n")) { "`r`n" } else { "`n" }
    $matriz = New-Object 'System.Collections.Generic.List[string]'
    $matriz.AddRange((Read-ParityLines $RutaMatriz))
    $secciones = [ordered]@{
        'resumen'     = (New-SummarySection)
        'por-sistema' = (New-BySystemSection)
        'criterios'   = (New-CriteriaSection)
    }
    foreach ($nombre in $secciones.Keys) {
        $inicio = "<!-- paridad:inicio $nombre -->"
        $fin = "<!-- paridad:fin $nombre -->"
        $i = @(for ($k = 0; $k -lt $matriz.Count; $k++) { if ($matriz[$k] -ceq $inicio) { $k } })
        $j = @(for ($k = 0; $k -lt $matriz.Count; $k++) { if ($matriz[$k] -ceq $fin) { $k } })
        if ($i.Count -ne 1 -or $j.Count -ne 1 -or $i[0] -ge $j[0]) {
            Add-ParityError 'FORMATO' "FEATURE-PARITY.md necesita una sola marca '$inicio' seguida de una sola '$fin'"
            continue
        }
        $nuevas = [string[]]$secciones[$nombre]
        $actuales = [string[]]@(if ($j[0] - $i[0] -gt 1) { $matriz.GetRange($i[0] + 1, $j[0] - $i[0] - 1) })
        $distinta = -1
        $largo = [Math]::Max($nuevas.Length, $actuales.Length)
        for ($k = 0; $k -lt $largo; $k++) {
            if ($k -ge $nuevas.Length -or $k -ge $actuales.Length -or $nuevas[$k] -cne $actuales[$k]) { $distinta = $k; break }
        }
        if ($distinta -lt 0) { continue }
        if ($Escribir) {
            $matriz.RemoveRange($i[0] + 1, $j[0] - $i[0] - 1)
            $matriz.InsertRange($i[0] + 1, $nuevas)
            $Cambiada = $true
        }
        else {
            Add-ParityError 'DESINCRONIZADA' ("FEATURE-PARITY.md, seccion '$nombre', linea $($i[0] + 2 + $distinta) no coincide con los datos. " +
                'Ejecuta verificar-paridad.ps1 -Escribir y revisa el diff.')
        }
    }
    if ($Escribir -and $Cambiada -and $Errores.Count -eq 0) {
        [IO.File]::WriteAllText($RutaMatriz, (($matriz.ToArray() -join $salto) + $salto), $Utf8)
    }
}

if ($Errores.Count -gt 0) {
    foreach ($e in $Errores) { Write-Output "ERROR $e" }
    Write-Output "Paridad: $($Errores.Count) error(es). No se escribio nada."
    exit 1
}

$funcionales = Get-FunctionalCriteria
$porTipo = foreach ($t in $Tipos) { "$(@($Criterios | Where-Object { $_.Grupo.Tipo -ceq $t }).Count) $t" }
Write-Output ("Paridad OK: $($funcionales.Count) criterios funcionales x $($Sistemas.Count) sistemas. " +
    "Checklist: $($Criterios.Count) criterios ($($porTipo -join ', ')); cierre y control quedan fuera de los totales.")
if ($Escribir) {
    if ($Cambiada) { Write-Output 'FEATURE-PARITY.md regenerado. Revisa el diff antes de hacer commit.' }
    else { Write-Output 'FEATURE-PARITY.md ya estaba al dia.' }
}
exit 0
