<#
.SYNOPSIS
Prueba positiva y negativa de verificar-paridad.ps1 sobre copias temporales de los datos.

.DESCRIPTION
Copia FEATURE-PARITY.md, NEW-SYSTEM-CHECKLIST.md y paridad/*.psv a una carpeta temporal, aplica una
alteracion por caso y comprueba el codigo de salida, la etiqueta del error y, si el caso lo fija, cuantos
errores salen (un error no debe arrastrar otros). Nunca escribe en el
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
            # Devolver $null borra la linea; antes dejaba una linea vacia, que era un segundo error.
            if (-not $hecho -and $l.StartsWith($Prefijo)) { $hecho = $true; @(& $Cambio $l) | Where-Object { $null -ne $_ } } else { $l }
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

function Test-ParityCase([string]$Nombre, [int]$Codigo, [string]$Etiqueta, [scriptblock]$Preparar, [switch]$Escribir,
    [int]$Errores = -1) {
    $script:Total++
    $docs = New-ParityCopy $Nombre
    try {
        if ($null -ne $Preparar) { & $Preparar $docs }
        $r = Invoke-ParityVerifier $docs -Escribir:$Escribir
        $ok = ($r.Codigo -eq $Codigo) -and ($Etiqueta -eq '' -or $r.Salida.Contains($Etiqueta))
        # El recuento se mira en las lineas ERROR, no en el resumen: asi tambien falla si el resumen miente.
        $lineasError = @($r.Salida -split "`r?`n" | Where-Object { $_.StartsWith('ERROR [') }).Count
        if ($Errores -ge 0 -and $lineasError -ne $Errores) { $ok = $false }
    }
    catch {
        $ok = $false
        $r = [pscustomobject]@{ Codigo = 'excepcion'; Salida = $_.Exception.Message }
    }
    if ($ok) { Write-Output "PASS $Nombre" }
    else {
        $esperados = if ($Errores -ge 0) { " y $Errores error(es)" } else { '' }
        Write-Output "FAIL $Nombre (codigo $($r.Codigo), se esperaba $Codigo con '$Etiqueta'$esperados)"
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
    } -Errores 1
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
    # Cada linea se anade tras C01 y debe dar un solo error FORMATO con el motivo indicado.
    $Semiraya = [string][char]0x2013
    $casillas = [ordered]@{
        'casilla-con-guion'                 = @('- [ ] C99 - Criterio con guion.', "guion '-' en vez de raya")
        'casilla-en-minuscula'              = @("- [ ] c99 $Raya Criterio en minuscula.", "ID 'c99'")
        'casilla-con-asterisco'             = @("* [ ] C99 $Raya Criterio con otro marcador.", "marcador '*'")
        'casilla-con-tres-cifras'           = @("- [ ] C100 $Raya Criterio de tres cifras.", "ID 'C100'")
        'casilla-con-dos-espacios'          = @("- [ ] C99  $Raya Criterio con dos espacios.", 'un solo espacio entre el ID')
        'casilla-con-separador-vertical'    = @('- [ ] C99 | Criterio con barra.', "separador vertical '|' en vez de raya")
        'casilla-con-barra-y-raya-despues'  = @("- [ ] C99 | Criterio con barra $Raya y raya despues.", "separador vertical '|' en vez de raya")
        'casilla-con-semiraya'              = @("- [ ] C99 $Semiraya Criterio con semiraya.", 'semiraya U+2013')
        'casilla-con-dos-puntos'            = @('- [ ] C99: Criterio con dos puntos.', 'dos puntos en vez de raya')
        'casilla-sin-espacio-tras-raya'     = @("- [ ] C99 ${Raya}Criterio pegado.", 'un solo espacio tras el separador')
        'casilla-sin-texto'                 = @("- [ ] C99 $Raya   ", 'sin texto')
        'casilla-sin-id'                    = @('- [ ] Casilla sin ID de criterio.', 'casilla sin un ID de criterio')
        'casilla-en-lista-numerada'         = @("1. [ ] C99 $Raya Criterio en lista numerada.", 'casilla en una lista numerada')
        'casilla-en-lista-con-parentesis'   = @("2) [x] C99 $Raya Criterio en lista numerada.", 'casilla en una lista numerada')
        'casilla-sangrada'                  = @("  - [ ] C99 $Raya Criterio sangrado.", 'casilla sangrada')
        'casilla-en-cita'                   = @("> - [ ] C99 $Raya Criterio citado.", 'casilla dentro de una cita')
        'casilla-sin-guion'                 = @("[ ] C99 $Raya Criterio sin guion.", 'casilla sin guion delante')
        'casilla-rara'                      = @("- [-] C99 $Raya Casilla con otro signo.", "casilla '[-]'")
        'sin-casilla-en-lista-numerada'     = @("1. C99 $Raya Criterio escondido.", 'C99 parece un criterio sin casilla en una lista numerada')
        'sin-casilla-en-lista-con-barra'    = @('3) C99 | Criterio escondido.', 'C99 parece un criterio sin casilla en una lista numerada')
        'sin-casilla-en-vineta'             = @("- C99 $Raya Criterio escondido.", 'C99 parece un criterio sin casilla en una vineta')
        'sin-casilla-en-linea-suelta'       = @("C99 $Raya Criterio escondido.", 'C99 parece un criterio sin casilla en una linea suelta')
        'sin-casilla-en-titulo'             = @("#### C99 $Raya Criterio escondido.", 'C99 parece un criterio sin casilla en un titulo')
        'sin-casilla-en-cita'               = @("> C99 $Raya Criterio escondido.", 'C99 parece un criterio sin casilla en una cita')
        'sin-casilla-barra-pegada-al-texto' = @('1. C90 |texto oculto.', 'C90 parece un criterio sin casilla en una lista numerada')
        'sin-casilla-semiraya-pegada'       = @("1. C90 ${Semiraya}texto oculto.", 'C90 parece un criterio sin casilla en una lista numerada')
        'sin-casilla-guion-pegado'          = @('- C90 -texto oculto.', 'C90 parece un criterio sin casilla en una vineta')
        'sin-casilla-con-dos-puntos'        = @('- C90: Criterio escondido.', 'C90 parece un criterio sin casilla en una vineta')
        'casilla-pegada-al-id'              = @("- [ ]C90 $Raya Texto.", 'se espera un solo espacio tras la casilla')
        'casilla-pegada-al-guion'           = @("-[ ] C90 $Raya Texto.", 'falta un espacio entre el guion y la casilla')
        # H258: el ID con formato, con cifras de mas o con otro separador tambien se ignoraba en silencio.
        'escondido-en-negrita'              = @("- **C99** $Raya Escondido.", 'C99 parece un criterio sin casilla en una vineta')
        'escondido-en-codigo'               = @(('- `C99` ' + $Raya + ' Escondido.'), 'C99 parece un criterio sin casilla en una vineta')
        'escondido-con-punto'               = @('- C99. Escondido.', 'punto en vez de raya')
        'escondido-sin-separador'           = @('- C99 Escondido.', 'falta la raya U+2014 tras el ID')
        'escondido-con-cuatro-cifras'       = @("- C0099 $Raya Escondido.", "ID 'C0099'")
        'escondido-negrita-con-dos-puntos'  = @('- **C99:** Escondido.', 'C99 parece un criterio sin casilla en una vineta')
        'escondido-negrita-toda-la-linea'   = @("**C99 $Raya Escondido.**", 'C99 parece un criterio sin casilla en una linea suelta')
        'escondido-en-enlace'               = @("- [C99](x.md) $Raya Escondido.", 'ID con formato')
        'escondido-con-parentesis'          = @('- C99) Escondido.', 'parentesis en vez de raya')
        'escondido-con-punto-e-id-repetido' = @('- C01. Escondido.', 'punto en vez de raya')
        'casilla-con-id-en-negrita'         = @("- [ ] **C99** $Raya Con casilla.", 'ID con formato')
    }
    foreach ($nombre in $casillas.Keys) {
        $script:LineaCasilla = $casillas[$nombre][0]
        Test-ParityCase $nombre 1 $casillas[$nombre][1] {
            param($d) $linea = $script:LineaCasilla
            Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) $l; $linea }.GetNewClosure()
        } -Errores 1
    }

    # Un criterio existente mal escrito da un solo error: su fila en A.psv no se cuenta tambien como huerfana.
    Test-ParityCase 'criterio-existente-con-barra-sin-cascada' 1 "separador vertical '|' en vez de raya" {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C05 $Raya" { param($l) $l.Replace(" $Raya ", ' | ') }
    } -Errores 1
    Test-ParityCase 'criterio-existente-en-lista-numerada-sin-cascada' 1 'C05 parece un criterio sin casilla en una lista numerada' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C05 $Raya" { param($l) '1. ' + $l.Substring(6) }
    } -Errores 1
    Test-ParityCase 'criterio-existente-sin-casilla-sin-cascada' 1 'C05 parece un criterio sin casilla en una vineta' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C05 $Raya" { param($l) '- ' + $l.Substring(6) }
    } -Errores 1
    Test-ParityCase 'criterio-existente-en-negrita-sin-cascada' 1 'ID con formato' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C05 $Raya" { param($l) $l.Replace('C05', '**C05**') }
    } -Errores 1
    Test-ParityCase 'criterio-existente-sin-raya-sin-cascada' 1 'falta la raya U+2014 tras el ID' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C05 $Raya" { param($l) '- ' + $l.Substring(6).Replace(" $Raya ", ' ') }
    } -Errores 1
    # Evitar la cascada no oculta errores independientes: una linea mal escrita que nombra C05 no tapa que
    # su fila falte en A.psv, porque el criterio C05 valido sigue en el checklist.
    Test-ParityCase 'mencion-mal-escrita-no-oculta-omision' 1 '[OMISION] C05' {
        param($d)
        Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C05 $Raya" { param($l) $l; "1. C05 $Raya Copia escondida." }
        Edit-ParityLine $d 'paridad/A.psv' 'C05|' { param($l) $null }
    } -Errores 2
    Test-ParityCase 'varios-criterios-escondidos-uno-por-linea' 1 '[FORMATO]' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] T10 $Raya" { param($l) $l; "1. T98 $Raya Uno."; "2. T99 | Dos." }
    } -Errores 2

    # Casos validos que se parecen a un criterio y no deben dar error.
    Test-ParityCase 'positivo-texto-libre-parecido-a-criterio' 0 'Paridad OK' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' '## Registro de resultados' { param($l)
            '1. Abrir el dibujo de prueba.'
            '2) Revisar C01 y C02 juntos.'
            "- C01${Semiraya}C04 se prueban en bloque."
            '- C01-C04 tambien en bloque.'
            '| C05 | Fila de tabla | con barras |'
            "Una frase con raya $Raya y un separador | en prosa."
            '- Marcar [x] solo con evidencia.'
            '- L15: revision estatica.'
            'H226 - nota de cambio.'
            '- x86: soporte.'
            "- C01 $Semiraya C04: pasar de estandar."
            "## C01${Raya}C04 cotas"
            '- C01 y C02 se prueban juntos'
            '- **C01** y `C02` se prueban juntos.'
            '- C01 Selectivo y Dinamico.'
            '- C01.'
            'C01. Frase que continua un parrafo anterior.'
            ('- `C01`-`C04` en bloque.')
            '- C01, C02 y C03 en el mismo dibujo.'
            '- H226. Nota de cambio.'
            '- A325 Tornillo de alta resistencia.'
            "- H1234 $Raya nota de cambio."
            '- C0099. Limite conocido, descrito en la ayuda del verificador.'
            '  | C06 | Fila de tabla sangrada |'
            ''
            $l
        }.GetNewClosure()
    } -Errores 0
    # H260: un bloque de codigo es un ejemplo; lo que hay fuera de el se sigue revisando.
    $bloques = [ordered]@{
        'positivo-bloque-de-codigo'                   = @(0, 'Paridad OK', @('```', "- [ ] C99 $Raya Ejemplo.", '- [ ] Sin ID.', '1. C98 | Ejemplo.', '```'))
        'positivo-bloque-con-virgulillas-y-lenguaje'  = @(0, 'Paridad OK', @('~~~ markdown', '```', "- [ ] C99 $Raya Ejemplo.", '~~~'))
        'positivo-bloque-largo-contiene-uno-corto'    = @(0, 'Paridad OK', @('````md', '```', "- [ ] C99 $Raya Ejemplo.", '```', "- [ ] C98 $Raya Ejemplo.", '````'))
        'positivo-bloque-en-lista-y-en-cita'          = @(0, 'Paridad OK', @('- Ejemplo:', '  ```', "  - [ ] C99 $Raya Ejemplo.", '  ```', '> ```', "> - [ ] C98 $Raya Ejemplo.", '> ```'))
        'escondido-tras-cerrar-el-bloque'             = @(1, 'C98 parece un criterio sin casilla', @('```', "- [ ] C99 $Raya Ejemplo.", '```', '- C98 Escondido.'))
        'criterio-valido-tras-cerrar-el-bloque'       = @(1, '[OMISION] C98', @('```', "- [ ] C99 $Raya Ejemplo.", '```', "- [ ] C98 $Raya Nuevo."))
        'criterio-tras-bloque-de-lista-sin-cerrar'    = @(1, '[OMISION] C98', @('- Ejemplo:', '  ```', '  texto', "- [ ] C98 $Raya Nuevo."))
        # La sangria de la apertura no corta el bloque: el cierre real se tomaba por otra apertura y tapaba C98. El
        # parrafo cierra antes la lista de C01; sin el, "  ```" seria parte de ese elemento.
        'criterio-tras-bloque-con-sangria'            = @(1, '[OMISION] C98', @('', 'Ejemplo:', '  ```', 'ejemplo', '```', "- [ ] C98 $Raya Nuevo.", '```ps1', 'x', '```'))
        'positivo-bloque-con-sangria'                 = @(0, 'Paridad OK', @('', 'Ejemplo:', '  ```', "- [ ] C99 $Raya Ejemplo.", '```', '', '   ~~~ md', "- [ ] C98 $Raya Ejemplo.", '  ~~~'))
        'positivo-bloque-en-lista-con-mas-sangria'    = @(0, 'Paridad OK', @('- Ejemplo:', '    ```', "  - [ ] C99 $Raya Ejemplo.", '  ```'))
        'criterio-tras-lista-con-parrafo-continuado'  = @(1, '[OMISION] C98', @('- Ejemplo', 'continuado:', '  ```', '  x', "- [ ] C98 $Raya Nuevo.", '```ps1', 'x', '```'))
        'criterio-tras-codigo-en-linea'               = @(1, '[OMISION] C98', @('```texto``` en linea.', "- [ ] C98 $Raya Nuevo."))
    }
    foreach ($nombre in $bloques.Keys) {
        $script:LineasBloque = $bloques[$nombre][2]
        Test-ParityCase $nombre $bloques[$nombre][0] $bloques[$nombre][1] {
            param($d) $nuevas = $script:LineasBloque
            Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) $l; $nuevas }.GetNewClosure()
        } -Errores $bloques[$nombre][0]
    }
    Test-ParityCase 'bloque-sin-cerrar-no-oculta-nada' 1 'sin cerrar' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) $l; '```'; '- C98 Escondido.' }
    } -Errores 2
    Test-ParityCase 'bloque-sin-cerrar-antes-de-otro-con-lenguaje' 1 'sin cerrar antes de la apertura' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) $l; '```'; 'x'; '- C98 Escondido.'; '```ps1'; 'x'; '```' }
    } -Errores 2
    # Pegado a un elemento de lista, "  ```" es suyo y acaba con el: C98 es un criterio real y se tiene que ver.
    Test-ParityCase 'bloque-de-lista-cortado-no-oculta-criterio' 1 '[OMISION] C98' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) $l; '  ```'; 'ejemplo'; '```'; "- [ ] C98 $Raya Nuevo."; '```ps1'; 'x'; '```' }
    } -Errores 2
    Test-ParityCase 'positivo-casillas-marcadas' 0 'Paridad OK' {
        param($d)
        Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) '- [x] ' + $l.Substring(6) }
        Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] Q01 $Raya" { param($l) '- [X] ' + $l.Substring(6) }
    } -Errores 0
    Test-ParityCase 'positivo-barra-en-texto-de-control' 0 'Paridad OK' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] X01 $Raya" { param($l) $l + ' | con barra, fuera de la matriz' }
    } -Errores 0
    Test-ParityCase 'positivo-raya-dentro-del-texto' 0 'regenerado' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) $l + " $Raya con una raya interior" }
    } -Escribir -Errores 0
    Test-ParityCase 'barra-en-el-texto-del-criterio' 1 "contiene el separador vertical '|'" {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) $l + ' | otra columna' }
    } -Errores 1

    # Duplicados.
    Test-ParityCase 'duplicado-en-el-mismo-archivo' 1 '[DUPLICADO]' {
        param($d) Edit-ParityLine $d 'paridad/B.psv' 'U01|' { param($l) $l; $l }
    }
    Test-ParityCase 'duplicado-en-otro-archivo' 1 '[DUPLICADO] C.psv' -Errores 1 -Preparar {
        param($d) $fila = @((Get-Content -LiteralPath (Join-Path $d 'paridad/A.psv') -Encoding UTF8) | Where-Object { $_.StartsWith('V01|') })[0]
        Edit-ParityLine $d 'paridad/C.psv' 'M01|' { param($l) $l; $fila }.GetNewClosure()
    }
    Test-ParityCase 'duplicado-en-checklist' 1 '[DUPLICADO]' {
        param($d) Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] P01 $Raya" { param($l) $l; $l }
    }
    Test-ParityCase 'sistema-duplicado' 1 '[DUPLICADO] sistemas.psv' {
        param($d) Edit-ParityLine $d 'paridad/sistemas.psv' "$PrimerSistema|" { param($l) $l; $l }
    } -Errores 1
    Test-ParityCase 'linea-vacia-en-sistemas-no-oculta-filas' 1 '[ESTADO] A.psv' {
        param($d)
        Edit-ParityText $d 'paridad/sistemas.psv' { param($t) $t.TrimEnd() + "`r`n`r`n" }
        Edit-ParityLine $d 'paridad/A.psv' 'C01|' { param($l) 'C01|Z' + $l.Substring(5) }
    } -Errores 2
    Test-ParityCase 'sistema-con-clave-invalida-avisa' 1 'AVISO No se revisan' {
        param($d) Edit-ParityLine $d 'paridad/sistemas.psv' "$UltimoSistema|" { param($l) 'x' + $l }
    } -Errores 1
    Test-ParityCase 'sistemas-sin-filas' 1 'sistemas.psv no tiene ningun sistema' {
        param($d) Edit-ParityText $d 'paridad/sistemas.psv' { param($t) $t.Replace("`r`n", "`n").Split("`n")[0] + "`r`n" }
    } -Errores 1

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
    # H259: una causa comun en sistemas.psv es un solo error, sin tapar el defecto propio de un archivo.
    Test-ParityCase 'causa-comun-en-un-solo-error' 1 'Las cabeceras de A.psv, B.psv, C.psv no coinciden' {
        param($d) Edit-ParityLine $d 'paridad/sistemas.psv' "$UltimoSistema|" { param($l) $null }
    } -Errores 1
    Test-ParityCase 'causa-comun-conserva-cabecera-propia' 1 'Cabecera de B.psv no coincide' {
        param($d)
        Edit-ParityLine $d 'paridad/sistemas.psv' "$UltimoSistema|" { param($l) $null }
        Edit-ParityLine $d 'paridad/B.psv' 'ID|' { param($l) $l.Replace('|Nota|', '|Notas|') }
    } -Errores 2
    Test-ParityCase 'causa-comun-conserva-error-del-checklist' 1 'C98 parece un criterio sin casilla' {
        param($d)
        Edit-ParityLine $d 'paridad/sistemas.psv' "$UltimoSistema|" { param($l) $null }
        Edit-ParityLine $d 'NEW-SYSTEM-CHECKLIST.md' "- [ ] C01 $Raya" { param($l) $l; "- C98 $Raya Escondido." }
    } -Errores 2
    Test-ParityCase 'cabeceras-propias-iguales-no-se-agrupan' 1 'Cabecera de A.psv no coincide' {
        param($d)
        foreach ($a in 'A', 'B') { Edit-ParityLine $d "paridad/$a.psv" 'ID|' { param($l) $l.Replace('|Nota|', '|Notas|') } }
    } -Errores 2
    Test-ParityCase 'cabecera-propia-conserva-estado-de-otro' 1 '[ESTADO] A.psv' {
        param($d)
        Edit-ParityLine $d 'paridad/B.psv' 'ID|' { param($l) $l.Replace('|Nota|', '|Notas|') }
        Edit-ParityLine $d 'paridad/A.psv' 'C01|' { param($l) 'C01|Z' + $l.Substring(5) }
    } -Errores 2
    Test-ParityCase 'linea-vacia-en-psv' 1 'linea vacia' {
        param($d) Edit-ParityLine $d 'paridad/A.psv' 'C05|' { param($l) ''; $l }
    } -Errores 1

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
    } -Errores 1
    Test-ParityCase 'id-de-fila-en-minuscula' 1 "ID 'c05' no valido" {
        param($d) Edit-ParityLine $d 'paridad/A.psv' 'C05|' { param($l) 'c' + $l.Substring(1) }
    } -Errores 1
    Test-ParityCase 'grupo-con-tipo-invalido-sin-cascada' 1 "tipo 'otro'" {
        param($d) Edit-ParityLine $d 'paridad/grupos.psv' 'C|' { param($l) $p = $l.Split('|'); $p[1] = 'otro'; $p -join '|' }
    } -Errores 1
    Test-ParityCase 'grupos-ilegible-sin-cascada' 1 '[FORMATO] grupos.psv' {
        param($d) Edit-ParityText $d 'paridad/grupos.psv' { param($t) '' }
    } -Errores 1
    Test-ParityCase 'checklist-ausente-sin-cascada' 1 '[FORMATO] No existe' {
        param($d) Remove-Item -LiteralPath (Join-Path $d 'NEW-SYSTEM-CHECKLIST.md')
    } -Errores 1
    Test-ParityCase 'matriz-ausente' 1 '[FORMATO] No existe' {
        param($d) Remove-Item -LiteralPath (Join-Path $d 'FEATURE-PARITY.md')
    } -Errores 1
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
