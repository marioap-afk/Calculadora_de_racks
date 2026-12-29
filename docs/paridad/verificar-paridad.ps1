<#
.SYNOPSIS
Valida los datos de la matriz de paridad funcional y regenera sus tablas desde los .psv.

.DESCRIPTION
Fuentes de verdad, todas bajo docs/:
  NEW-SYSTEM-CHECKLIST.md   texto y orden de cada criterio (lineas "- [ ] C01 <raya U+2014> texto").
                            Toda linea con casilla ("- [ ]", "* [x]", "1. [ ]"...) debe tener esa forma exacta, o es un
                            error. Tambien lo es una linea que parece un criterio sin casilla: un ID seguido de raya,
                            semiraya, guion, "|" o ":" al principio de una vineta, una lista numerada, un titulo, una
                            cita o una linea suelta ("1. C01 <raya> texto", "- C01 | texto"). El ID cuenta igual con formato
                            (negrita, codigo, enlace), con cifras de mas ("C0099") o seguido de punto o parentesis.
                            Sin separador ("- C99 texto") solo es un error si el checklist no define ya ese ID: asi se
                            distingue de la prosa ("- C01 y C02 se prueban juntos"). Las filas de tabla
                            ("| C01 | ...") y los rangos ("C01-C04") no son criterios y se aceptan. Tampoco se revisa
                            lo que hay dentro de un bloque de codigo delimitado por ``` o ~~~; un bloque sin cerrar es
                            un error y no oculta las lineas que lo siguen.
                            Limite conocido: las cifras de mas o la minuscula solo se detectan sin casilla con raya,
                            semiraya o barra. "- C0099. texto", "- C0099: texto" y "- c99. texto" se aceptan como prosa.

Un error no arrastra otros: si una linea, una fila o un grupo ya fallo, sus consecuencias (criterio sin fila,
fila sin criterio, grupo ausente) no se vuelven a contar. Si sistemas.psv pierde una clave (fila descartada,
clave o nombre invalidos) no se revisan las filas, porque todas sus cabeceras fallarian por la misma causa; se
avisa con una linea AVISO. Si ningun archivo de datos cuadra con sistemas.psv, los que tienen la misma cabecera
comparten un solo error que los nombra. Sin casilla, un ID con guion, dos puntos, punto, parentesis o sin separador
solo cuenta si es de un grupo conocido.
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
$Avisos = New-Object 'System.Collections.Generic.List[string]'
# Identificadores de lineas ya rechazadas, por tipo: 'grupo' (grupos.psv), 'sistema' (sistemas.psv), 'criterio'
# (checklist) y 'fila' (A/B/C.psv). Sirven para no informar en cascada de lo que se sigue de ese mismo error, sin
# ocultar errores de otro tipo.
$Rechazados = New-Object 'System.Collections.Generic.HashSet[string]'
# Filas descartadas por tipo, aunque su primer campo este vacio.
$Descartadas = @{}

function Add-ParityError([string]$Codigo, [string]$Mensaje) {
    $Errores.Add("[$Codigo] $Mensaje")
}

function Add-ParityRejected([string]$Tipo, [string]$Id) {
    if ($Id.Trim() -ne '') { [void]$Rechazados.Add($Tipo + ':' + $Id.Trim().ToUpperInvariant()) }
}

function Test-ParityRejected([string]$Tipo, [string]$Id) {
    return $Rechazados.Contains($Tipo + ':' + $Id.Trim().ToUpperInvariant())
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

# Lee un .psv con cabecera fija. Devuelve filas { Linea; Campos } o $null si la cabecera no coincide. Con
# $Diferidas, una cabecera distinta se anota ahi en vez de dar el error, para que quien llama agrupe las iguales.
function Read-ParityTable([string]$Ruta, [string[]]$Cabecera, [string]$CodigoCabecera, [string]$TipoId,
    [System.Collections.Generic.List[object]]$Diferidas = $null) {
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
        if ($null -ne $Diferidas) { $Diferidas.Add([pscustomobject]@{ Nombre = $nombre; Leida = $lineas[0]; Detalle = $detalle }) }
        else { Add-ParityError $CodigoCabecera "Cabecera de $nombre no coincide ($detalle)" }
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
            Add-ParityRejected $TipoId $campos[0]
            $script:Descartadas[$TipoId] = 1 + $(if ($script:Descartadas.ContainsKey($TipoId)) { $script:Descartadas[$TipoId] } else { 0 })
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
$tabla = Read-ParityTable (Join-Path $Paridad 'grupos.psv') @('Prefijo', 'Tipo', 'Datos', 'Titulo') 'FORMATO' 'grupo'
# Sin grupos legibles cada criterio fallaria por la misma causa: solo se revisa la forma del checklist.
$GruposLegibles = ($null -ne $tabla)
if ($GruposLegibles) {
    foreach ($f in $tabla) {
        $p, $t, $d, $ti = $f.Campos
        $donde = "grupos.psv linea $($f.Linea)"
        if ($p -cnotmatch '^[A-Z]$') { Add-ParityRejected 'grupo' $p; Add-ParityError 'FORMATO' "${donde}: prefijo '$p' no es una letra mayuscula"; continue }
        if ($Grupos.Contains($p)) { Add-ParityError 'DUPLICADO' "${donde}: prefijo $p repetido"; continue }
        if ($Tipos -cnotcontains $t) { Add-ParityRejected 'grupo' $p; Add-ParityError 'FORMATO' "${donde}: tipo '$t' no es funcional, cierre ni control"; continue }
        if ($t -ceq 'funcional' -and ($d -cnotmatch '^[A-Z]$' -or $ti.Trim() -eq '')) {
            Add-ParityRejected 'grupo' $p
            Add-ParityError 'FORMATO' "${donde}: un grupo funcional necesita archivo de datos (una letra) y titulo"; continue
        }
        if ($t -cne 'funcional' -and $d -ne '') {
            Add-ParityRejected 'grupo' $p
            Add-ParityError 'FORMATO' "${donde}: el grupo $p ($t) no entra en la matriz y no lleva archivo de datos"; continue
        }
        $Grupos[$p] = [pscustomobject]@{ Prefijo = $p; Tipo = $t; Datos = $d; Titulo = $ti }
    }
}

# 2. Sistemas (columnas de la matriz).
$Sistemas = New-Object 'System.Collections.Generic.List[object]'
$erroresAntes = $Errores.Count
$clavesPerdidas = 0
$tabla = Read-ParityTable (Join-Path $Paridad 'sistemas.psv') @('Clave', 'Sistema', 'Corte auditado') 'FORMATO' 'sistema'
if ($null -ne $tabla) {
    foreach ($f in $tabla) {
        $clave, $nombre, $corte = $f.Campos
        $donde = "sistemas.psv linea $($f.Linea)"
        if ($clave -cnotmatch '^[A-Z][A-Z0-9]{1,3}$') { $clavesPerdidas++; Add-ParityError 'FORMATO' "${donde}: clave '$clave' no valida"; continue }
        if (@($Sistemas | Where-Object { $_.Clave -ceq $clave }).Count -gt 0) { Add-ParityError 'DUPLICADO' "${donde}: sistema $clave repetido"; continue }
        if ($nombre.Trim() -eq '' -or $corte.Trim() -eq '') { $clavesPerdidas++; Add-ParityError 'FORMATO' "${donde}: falta el nombre o el corte auditado de $clave"; continue }
        $Sistemas.Add([pscustomobject]@{ Clave = $clave; Nombre = $nombre; Corte = $corte })
    }
}
$Claves = [string[]]@($Sistemas | ForEach-Object { $_.Clave })
if ($Errores.Count -eq $erroresAntes -and $Sistemas.Count -eq 0) { Add-ParityError 'FORMATO' 'sistemas.psv no tiene ningun sistema' }
# Si se perdio una clave (tabla ilegible, fila descartada, clave o nombre invalidos), las cabeceras de todos los
# .psv de datos fallarian por la misma causa y no se revisan. Una linea vacia o un sistema repetido no cambian
# las claves: las filas se siguen revisando.
if ($Descartadas.ContainsKey('sistema')) { $clavesPerdidas += $Descartadas['sistema'] }
$SistemasValidos = ($null -ne $tabla) -and ($clavesPerdidas -eq 0) -and ($Sistemas.Count -gt 0)

# 3. Criterios del checklist.
$Criterios = New-Object 'System.Collections.Generic.List[object]'
$PorId = @{}
$Semiraya = [string][char]0x2013
$FormaValida = "'- [ ] C01 $Raya texto' (guion y espacio al principio de la linea, casilla, una letra mayuscula y dos cifras, un espacio, raya U+2014, un espacio, texto)"
$patron = '^- \[[ xX]\] ([A-Z][0-9]{2}) ' + $Raya + ' (.+)$'
# Cualquier linea con casilla tras un marcador de lista (vineta, numero, cita, sangria).
$patronCasilla = '^\s*(?:>\s*)*(?:[-*+]|[0-9]+[.)])\s*\[[^\]]?\]'
# Lo que parece un criterio: marcador opcional, casilla opcional, un ID y un separador. No empieza por '|', asi
# que una fila de tabla nunca encaja. El ID puede llevar formato alrededor (**C01**, `C01`, [C01](x)), y el
# separador puede quedar dentro de el (**C01:** texto). Sin separador, <sep> queda vacio.
$patronCasi = '^(?<pre>\s*(?:>\s*)*(?:#{1,6}\s+|[-+]\s*|\*\s+|\*(?=\[[^\]]?\])|[0-9]+[.)]\s*)?)(?<caja>\[[^\]]?\]\s*)?' +
    '(?<abre>[*_`~\[]*)(?<id>[A-Za-z][0-9]{2,})(?![0-9A-Za-z])(?<cierra>(?:[*_`~]|\](?:\([^)]*\))?)*)' +
    '(?:(?<a>\s*)(?<sep>' + $Raya + '|' + $Semiraya + '|-|\||:|\.|\))(?:[*_`~]+(?=\s|$))?(?<b>\s*)|(?<a>\s+)(?<sep>)(?<b>)(?=\S))' +
    '(?<texto>.*)$'
# IDs con una linea valida en el checklist: una vineta que los nombra sin separador es prosa, no un criterio.
$Definidos = New-Object 'System.Collections.Generic.HashSet[string]'

# Tabuladores a espacios, con paradas cada cuatro columnas, como Markdown.
function Expand-ParityTabs([string]$Linea) {
    while (($p = $Linea.IndexOf("`t")) -ge 0) { $Linea = $Linea.Remove($p, 1).Insert($p, ' ' * (4 - $p % 4)) }
    return $Linea
}

# Quita de una linea los contenedores abiertos (cada uno, el ancho de sangria de un elemento de lista, o 0 si es una
# cita). Devuelve cuantos siguen abiertos y el resto de la linea.
function Split-ParityContainers([string]$Linea, [int[]]$Contenedores) {
    $n = 0
    foreach ($ancho in $Contenedores) {
        if ($ancho -eq 0) {
            $m = [regex]::Match($Linea, '^ {0,3}> ?')
            if (-not $m.Success) { break }
            $Linea = $Linea.Substring($m.Length)
        }
        elseif ($Linea.Trim() -eq '') { $Linea = '' }
        elseif ($Linea.Length - $Linea.TrimStart(' ').Length -ge $ancho) { $Linea = $Linea.Substring($ancho) }
        else { break }
        $n++
    }
    return [pscustomobject]@{ Abiertos = $n; Resto = $Linea }
}

# Marca las lineas que pertenecen a un bloque de codigo delimitado (``` o ~~~), que son ejemplos y no criterios.
# Sigue las reglas de Markdown: la apertura y el cierre admiten de 0 a 3 espacios cada uno, sin tener que coincidir, y
# el bloque termina con su cierre (mismo signo, igual de largo o mas, nada detras) o donde acaba la cita o el elemento
# de lista que lo contiene. La sangria de la apertura no lo corta por si sola: si lo hiciera, el cierre real pasaria
# por una apertura y taparia los criterios siguientes. Un bloque sin cerrar es un error y no marca nada. Tambien se da
# por no cerrado si dentro aparece otra apertura igual con lenguaje; un ejemplo que la contenga usa una marca mas larga.
function Get-ParityFencedLines([string[]]$Lineas) {
    $dentro = New-Object 'bool[]' $Lineas.Length
    $abiertos = New-Object 'System.Collections.Generic.List[int]'
    # La linea anterior es texto de un parrafo: la siguiente puede continuarlo aunque tenga menos sangria.
    $parrafo = $false
    $separador = '^ {0,3}(?:(?:- *){3,}|(?:\* *){3,}|(?:_ *){3,})$'
    for ($i = 0; $i -lt $Lineas.Length; $i++) {
        $p = Split-ParityContainers (Expand-ParityTabs $Lineas[$i]) $abiertos.ToArray()
        $resto = $p.Resto
        $todos = $p.Abiertos -eq $abiertos.Count
        $nuevos = New-Object 'System.Collections.Generic.List[int]'
        while ($true) {
            $m = [regex]::Match($resto, '^ {0,3}> ?')
            if ($m.Success) { $nuevos.Add(0); $resto = $resto.Substring($m.Length); continue }
            $m = [regex]::Match($resto, '^ {0,3}(?:[-*+]|(?<n>[0-9]{1,9})[.)])(?<esp> +|$)')
            if (-not $m.Success -or $resto -match $separador) { break }
            $vacio = $m.Length -eq $resto.Length
            # Dentro de un parrafo, "2. texto" o una vineta vacia no abren una lista.
            $n = $m.Groups['n'].Value
            if ($parrafo -and $todos -and $nuevos.Count -eq 0 -and ($vacio -or ($n -ne '' -and [int]$n -ne 1))) { break }
            $ancho = $m.Length
            if ($vacio -or $m.Groups['esp'].Length -gt 4) { $ancho = $m.Groups['esp'].Index + 1 }
            $nuevos.Add($ancho)
            $resto = if ($vacio) { '' } else { $resto.Substring($ancho) }
        }
        $apertura = [regex]::Match($resto, '^ {0,3}(?<marca>`{3,}(?=[^`]*$)|~{3,})')
        $corta = $resto.Trim() -eq '' -or $apertura.Success -or $resto -match '^ {0,3}#{1,6}(?: |$)' -or $resto -match $separador
        if ($nuevos.Count -eq 0 -and $parrafo -and -not $corta) { continue }
        $abiertos.RemoveRange($p.Abiertos, $abiertos.Count - $p.Abiertos)
        $abiertos.AddRange($nuevos)
        $parrafo = -not $corta -and $resto -notmatch '^ {4}'
        if (-not $apertura.Success) { continue }
        $marca = $apertura.Groups['marca'].Value
        $igual = '^ {0,3}' + [regex]::Escape($marca.Substring(0, 1)) + '{' + $marca.Length + ',}'
        $fin = -1
        for ($j = $i + 1; $j -lt $Lineas.Length; $j++) {
            $p = Split-ParityContainers (Expand-ParityTabs $Lineas[$j]) $abiertos.ToArray()
            if ($p.Abiertos -lt $abiertos.Count) { $fin = $j - 1; break }
            if ($p.Resto -match ($igual + ' *$')) { $fin = $j; break }
            if ($p.Resto -match ($igual + ' *[A-Za-z][^`]*$')) { break }
        }
        if ($fin -lt 0) {
            $detalle = if ($j -lt $Lineas.Length) { "sin cerrar antes de la apertura de la linea $($j + 1)" } else { 'sin cerrar' }
            Add-ParityError 'FORMATO' "NEW-SYSTEM-CHECKLIST.md linea $($i + 1): bloque de codigo '$marca' $detalle"
            continue
        }
        for ($j = $i; $j -le $fin; $j++) { $dentro[$j] = $true }
        $i = $fin
    }
    return , $dentro
}

# Explica por que una linea que no tiene la forma valida parece un criterio. Devuelve $null si no lo parece.
function Get-NearCriterion([string]$Linea) {
    $m = [regex]::Match($Linea, $patronCasi)
    if ($m.Success -and $m.Groups['caja'].Value -eq '') {
        $sepLibre = $m.Groups['sep'].Value
        $pegado = ($m.Groups['a'].Value -eq '' -and $m.Groups['b'].Value -eq '' -and $m.Groups['texto'].Value -ne '')
        # Sin casilla no es un criterio:
        # - una palabra compuesta pegada a ambos lados ("A10:B", "C01-a"), salvo con la raya;
        # - un rango, con o sin espacios ("C01-C04", "C01 - C04", "C01<raya>C04");
        # - con guion o dos puntos, un ID que no tiene la forma de un criterio de un grupo conocido
        #   ("H226 - nota", "- L15: revision", "- x86: soporte"). Igual con punto, parentesis o sin separador;
        # - sin separador, un ID que el checklist ya define ("- C01 y C02 se prueban juntos"). Con punto o parentesis,
        #   lo mismo si no hay texto detras ("- C01.") o si es una linea suelta sin formato, que puede ser la
        #   continuacion de un parrafo;
        # - con raya, semiraya o barra, un ID de mas de tres cifras que no es de un grupo conocido ("H1234 <raya> nota").
        $idLibre = $m.Groups['id'].Value
        $conocido = $Grupos.Contains($idLibre.Substring(0, 1))
        $punto = $sepLibre -ceq '.' -or $sepLibre -ceq ')'
        $rango = $sepLibre -ne '' -and -not $punto -and $m.Groups['texto'].Value -match '^[*_`~\[]*[A-Za-z][0-9]{2,3}(?![0-9A-Za-z])'
        if ($sepLibre -ceq '-' -or $sepLibre -ceq ':' -or $sepLibre -eq '' -or $punto) {
            $debil = $idLibre -cnotmatch '^[A-Z][0-9]{2}$' -or -not $conocido
            if (-not $debil -and $Definidos.Contains($idLibre)) {
                $suelta = $m.Groups['pre'].Value.Trim(' ', "`t", '>') -eq '' -and $m.Groups['abre'].Value -eq ''
                $debil = $sepLibre -eq '' -or ($punto -and ($suelta -or $m.Groups['texto'].Value.Trim() -eq ''))
            }
        }
        else { $debil = $idLibre.Length -gt 4 -and -not $conocido }
        if (($pegado -and $sepLibre -cne $Raya) -or $rango -or $debil) { $m = [System.Text.RegularExpressions.Match]::Empty }
    }
    $conCasilla = $Linea -match $patronCasilla
    if (-not $m.Success -and -not $conCasilla) { return $null }
    $problemas = New-Object 'System.Collections.Generic.List[string]'
    if (-not $m.Success) {
        $problemas.Add("casilla sin un ID de criterio seguido de raya U+2014")
        return [pscustomobject]@{ Id = ''; Problemas = $problemas.ToArray() }
    }
    $id = $m.Groups['id'].Value
    $pre = $m.Groups['pre'].Value
    $caja = $m.Groups['caja'].Value
    $sep = $m.Groups['sep'].Value
    if ($caja -eq '') {
        $lugar = if ($pre -match '[0-9]+[.)]') { 'en una lista numerada' }
            elseif ($pre -match '#') { 'en un titulo' }
            elseif ($pre -match '[-*+]') { 'en una vineta sin casilla' }
            elseif ($pre -match '>') { 'en una cita' }
            else { 'en una linea suelta' }
        $problemas.Add("$id parece un criterio sin casilla $lugar")
    }
    else {
        if ($pre -match '[0-9]+[.)]') { $problemas.Add('casilla en una lista numerada') }
        elseif ($pre -match '>') { $problemas.Add('casilla dentro de una cita') }
        elseif ($pre -match '^\s+') { $problemas.Add('casilla sangrada') }
        elseif ($pre.Trim() -eq '') { $problemas.Add('casilla sin guion delante') }
        elseif ($pre.Trim() -cne '-') { $problemas.Add("marcador '$($pre.Trim())' en vez de '-'") }
        elseif ($pre -ceq '-') { $problemas.Add('falta un espacio entre el guion y la casilla') }
        elseif ($pre -cne '- ') { $problemas.Add('se espera un solo espacio entre el guion y la casilla') }
        $marca = $caja.TrimEnd()
        if ($marca -cnotmatch '^\[[ xX]\]$') { $problemas.Add("casilla '$marca' en vez de '[ ]' o '[x]'") }
        elseif ($caja -cne "$marca ") { $problemas.Add('se espera un solo espacio tras la casilla') }
    }
    if ($id -cnotmatch '^[A-Z][0-9]{2}$') { $problemas.Add("ID '$id' en vez de una letra mayuscula y dos cifras") }
    if ($m.Groups['abre'].Value -ne '' -or $m.Groups['cierra'].Value -ne '') { $problemas.Add('ID con formato (negrita, codigo o enlace) en vez de texto simple') }
    if ($sep -ceq '|') { $problemas.Add("separador vertical '|' en vez de raya U+2014") }
    elseif ($sep -ceq $Semiraya) { $problemas.Add('semiraya U+2013 en vez de raya U+2014') }
    elseif ($sep -ceq '-') { $problemas.Add("guion '-' en vez de raya U+2014") }
    elseif ($sep -ceq ':') { $problemas.Add("dos puntos en vez de raya U+2014") }
    elseif ($sep -ceq '.') { $problemas.Add('punto en vez de raya U+2014') }
    elseif ($sep -ceq ')') { $problemas.Add('parentesis en vez de raya U+2014') }
    elseif ($sep -eq '') { $problemas.Add('falta la raya U+2014 tras el ID') }
    if (@('', '.', ')') -cnotcontains $sep -and $m.Groups['a'].Value -cne ' ') { $problemas.Add('se espera un solo espacio entre el ID y el separador') }
    if ($sep -ne '' -and $m.Groups['b'].Value -cne ' ' -and $m.Groups['texto'].Value -ne '') { $problemas.Add('se espera un solo espacio tras el separador') }
    if ($m.Groups['texto'].Value.Trim() -eq '') { $problemas.Add('sin texto') }
    if ($problemas.Count -eq 0) { $problemas.Add('forma no reconocida') }
    return [pscustomobject]@{ Id = $id; Problemas = $problemas.ToArray() }
}

$RutaChecklist = Join-Path $Docs 'NEW-SYSTEM-CHECKLIST.md'
$ChecklistLegible = Test-Path -LiteralPath $RutaChecklist -PathType Leaf
$lineas = Read-ParityLines $RutaChecklist
$erroresAntes = $Errores.Count
$EnBloque = Get-ParityFencedLines $lineas
for ($i = 0; $i -lt $lineas.Length; $i++) {
    if (-not $EnBloque[$i] -and $lineas[$i] -cmatch $patron -and $Matches[2].Trim() -ne '') { [void]$Definidos.Add($Matches[1]) }
}
for ($i = 0; $i -lt $lineas.Length; $i++) {
    if ($EnBloque[$i]) { continue }
    $donde = "NEW-SYSTEM-CHECKLIST.md linea $($i + 1)"
    if ($lineas[$i] -cnotmatch $patron) {
        # Una casilla con forma casi correcta, o un criterio sin casilla, seria un criterio ignorado en silencio.
        $casi = Get-NearCriterion $lineas[$i]
        if ($null -ne $casi) {
            Add-ParityRejected 'criterio' $casi.Id
            Add-ParityError 'FORMATO' "${donde}: $($casi.Problemas -join '; '). Forma valida: $FormaValida"
        }
        continue
    }
    $id = $Matches[1]
    $texto = $Matches[2]
    if ($texto.Trim() -eq '') { Add-ParityRejected 'criterio' $id; Add-ParityError 'FORMATO' "${donde}: $id sin texto. Forma valida: $FormaValida"; continue }
    if ($PorId.ContainsKey($id)) { Add-ParityError 'DUPLICADO' "${donde}: criterio $id repetido"; continue }
    if (-not $GruposLegibles) { continue }
    $g = $id.Substring(0, 1)
    if (-not $Grupos.Contains($g)) {
        Add-ParityRejected 'criterio' $id
        # Si el grupo existe pero su linea fallo, ese error ya lo explica.
        if (-not (Test-ParityRejected 'grupo' $g)) {
            Add-ParityError 'CRITERIO' "${donde}: $id no tiene grupo en grupos.psv (criterio nuevo sin clasificar)"
        }
        continue
    }
    if ($Grupos[$g].Tipo -ceq 'funcional' -and $texto.Contains('|')) {
        Add-ParityRejected 'criterio' $id
        Add-ParityError 'FORMATO' ("${donde}: el texto de $id contiene el separador vertical '|', que romperia la tabla generada " +
            "(la raya U+2014 si se admite dentro del texto)")
        continue
    }
    $c = [pscustomobject]@{ Id = $id; Texto = $texto; Grupo = $Grupos[$g] }
    $PorId[$id] = $c
    $Criterios.Add($c)
}
# Si el checklist no existe ya hay un error; si los grupos no se leyeron, los criterios no se clasifican.
$ChecklistValido = $ChecklistLegible -and $GruposLegibles
if ($ChecklistValido -and $Criterios.Count -eq 0 -and $Errores.Count -eq $erroresAntes) {
    Add-ParityError 'FORMATO' ("NEW-SYSTEM-CHECKLIST.md no tiene criterios con la forma '- [ ] C01 $Raya texto'")
}

# 4. Filas de la matriz.
$Filas = @{}
$ArchivosIlegibles = New-Object 'System.Collections.Generic.List[string]'
$cabecera = [string[]](@('ID') + $Claves + @('Nota', 'Evidencia'))
$archivos = @($Grupos.Values | Where-Object { $_.Tipo -ceq 'funcional' } | ForEach-Object { $_.Datos } | Select-Object -Unique)
if (-not $SistemasValidos -and $archivos.Count -gt 0) {
    $Avisos.Add("No se revisan $(@($archivos | ForEach-Object { "$_.psv" }) -join ', ') hasta corregir sistemas.psv: sus cabeceras dependen de el.")
}
$CabecerasMalas = New-Object 'System.Collections.Generic.List[object]'
foreach ($a in $archivos) {
    if (-not $SistemasValidos) { $ArchivosIlegibles.Add($a); continue }
    $tabla = Read-ParityTable (Join-Path $Paridad "$a.psv") $cabecera 'SISTEMA' 'fila' $CabecerasMalas
    if ($null -eq $tabla) { $ArchivosIlegibles.Add($a); continue }
    foreach ($f in $tabla) {
        $c = $f.Campos
        $id = $c[0]
        $donde = "$a.psv linea $($f.Linea)"
        if ($id -cnotmatch '^[A-Z][0-9]{2}$') { Add-ParityRejected 'fila' $id; Add-ParityError 'FORMATO' "${donde}: ID '$id' no valido"; continue }
        $g = $id.Substring(0, 1)
        if (-not $Grupos.Contains($g)) {
            Add-ParityRejected 'fila' $id
            if (-not (Test-ParityRejected 'grupo' $g)) { Add-ParityError 'CRITERIO' "${donde}: $id no tiene grupo en grupos.psv" }
            continue
        }
        $grupo = $Grupos[$g]
        if ($grupo.Tipo -cne 'funcional') {
            Add-ParityError 'FUERA' "${donde}: $id es de $($grupo.Tipo); no entra en la matriz funcional ni en sus totales"; continue
        }
        # El duplicado va antes que el archivo: una fila copiada en otro archivo es un solo error.
        if ($Filas.ContainsKey($id)) { Add-ParityError 'DUPLICADO' "${donde}: $id ya tiene fila en $($Filas[$id].Donde)"; continue }
        if ($grupo.Datos -cne $a) { Add-ParityError 'FORMATO' "${donde}: $id pertenece a $($grupo.Datos).psv" }
        # Si la linea del criterio en el checklist ya fallo, ese error lo explica.
        if ($ChecklistValido -and -not $PorId.ContainsKey($id) -and -not (Test-ParityRejected 'criterio' $id)) {
            Add-ParityError 'CRITERIO' "${donde}: $id no existe en NEW-SYSTEM-CHECKLIST.md"
        }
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

# Si ningun archivo cuadra con sistemas.psv, las cabeceras identicas fallan por la misma causa (un sistema de mas, de
# menos o renombrado) y dan un solo error. Si alguno cuadra, sistemas.psv no es la causa: un error por archivo. Una
# cabecera distinta de las demas tiene su propio defecto y siempre conserva su error.
$CausaComun = $CabecerasMalas.Count -gt 1 -and $CabecerasMalas.Count -eq $archivos.Count
while ($CabecerasMalas.Count -gt 0) {
    $primera = $CabecerasMalas[0]
    $iguales = @($CabecerasMalas | Where-Object { $_ -eq $primera -or ($CausaComun -and $_.Leida -ceq $primera.Leida) })
    $nombres = @($iguales | ForEach-Object { $_.Nombre }) -join ', '
    if ($iguales.Count -gt 1) { Add-ParityError 'SISTEMA' "Las cabeceras de $nombres no coinciden con sistemas.psv ($($primera.Detalle))" }
    else { Add-ParityError 'SISTEMA' "Cabecera de $nombres no coincide ($($primera.Detalle))" }
    $Avisos.Add("No se revisan las filas de $nombres hasta corregir su cabecera o sistemas.psv.")
    foreach ($x in $iguales) { [void]$CabecerasMalas.Remove($x) }
}

# 5. Todo criterio funcional tiene fila y ninguna fila queda sin criterio.
foreach ($c in $Criterios) {
    if ($c.Grupo.Tipo -cne 'funcional') { continue }
    if ($ArchivosIlegibles -ccontains $c.Grupo.Datos) { continue }
    # Una fila rechazada por su forma ya tiene su error.
    if (Test-ParityRejected 'fila' $c.Id) { continue }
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
if ($Errores.Count -eq 0 -and -not (Test-Path -LiteralPath $RutaMatriz -PathType Leaf)) {
    Add-ParityError 'FORMATO' "No existe $RutaMatriz"
}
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
    foreach ($a in $Avisos) { Write-Output "AVISO $a" }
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
