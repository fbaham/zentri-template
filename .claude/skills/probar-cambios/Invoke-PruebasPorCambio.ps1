#requires -Version 7.0
<#
.SYNOPSIS
    Ejecuta las pruebas de ZENTRI RAD por niveles: rapido, cambio o completo.

.DESCRIPTION
    rapido   Suites livianas (frontend bUnit) y los guardianes del backend (Contracts, Infrastructure, Common).
    cambio   Lo rapido mas las areas del backend afectadas por los archivos cambiados respecto de la base
             (commits de la rama, cambios sin confirmar y archivos nuevos). Si un cambio toca algo compartido,
             sube a completo.
    completo Todas las suites, igual que CI.

    Las suites que todavia no existen en el repo se omiten con un aviso.

    Las areas se calculan leyendo las pruebas: una carpeta tests/.../Features/<Area> se ejecuta cuando alguno de
    sus archivos nombra el namespace ZentriRad.Application.Features.<Feature> que cambio. Asi la tabla no se
    desactualiza cuando aparecen pruebas nuevas.

.EXAMPLE
    ./.claude/skills/probar-cambios/Invoke-PruebasPorCambio.ps1 -Nivel cambio -SoloListar
#>
[CmdletBinding()]
param(
    [ValidateSet('rapido', 'cambio', 'completo')]
    [string]$Nivel = 'cambio',
    # Por omision: refs/heads/main o, si no existe, refs/heads/master.
    [string]$Base = '',
    [ValidateSet('Debug', 'Release')]
    [string]$Configuracion = 'Debug',
    # Solo muestra que se ejecutaria y por que; no compila ni ejecuta.
    [switch]$SoloListar,
    # Usa la compilación existente (dotnet test --no-build); ahorra unos segundos por suite.
    [switch]$SinCompilar,
    # Agrega areas del backend a mano (nombres de carpeta en tests/.../Features, por ejemplo Orders).
    [string[]]$Areas = @(),
    # Reemplaza el diff por esta lista de rutas relativas a la raiz (para ver que ejecutaria un cambio dado).
    [string[]]$Archivos = @()
)

$ErrorActionPreference = 'Stop'
$root = (git rev-parse --show-toplevel).Trim()
Set-Location $root

$backendTests = 'tests/Backend/ZentriRad.Application.FunctionalTests'
$featureTests = Join-Path $backendTests 'Features'
$guardianes = @('Contracts', 'Infrastructure', 'Common')
# Agrega aqui las suites rapidas a medida que existan (frontend bUnit, herramientas).
$suitesLivianas = @(
    'tests/Frontend/ZentriRad.WebUI.Tests'
)

if (-not $Base)
{
    $Base = 'refs/heads/main'
    git rev-parse --verify --quiet $Base *> $null
    if ($LASTEXITCODE -ne 0) { $Base = 'refs/heads/master' }
}

# Rutas que afectan a todo el backend: cualquier cambio en ellas obliga a la suite completa.
# Infrastructure incluye DbContext, migraciones y la capa anticorrupcion de dcm4chee.
# Si una feature pasa a ser la base de casi todas las pruebas (helpers de Testing que la usan por una
# interfaz de Common, por ejemplo las solicitudes de estudio), agregala aqui.
$compartido = @(
    '^src/Backend/ZentriRad\.Domain/',
    '^src/Backend/ZentriRad\.Infrastructure/',
    '^src/Backend/ZentriRad\.Application/Common/',
    '^src/Backend/ZentriRad\.Application/DependencyInjection\.cs$',
    '^src/Backend/ZentriRad\.Application/[^/]+\.csproj$',
    '^src/Backend/ZentriRad\.Api/(?!Endpoints/)',
    '^tests/Backend/ZentriRad\.Application\.FunctionalTests/[^/]+$',
    '^tests/Backend/ZentriRad\.Application\.FunctionalTests/(Security|Baselines)/',
    '^zentri-rad\.ServiceDefaults/',
    '^(Directory\.(Build|Packages)\.(props|targets)|global\.json|NuGet\.config)$'
)

$areasBackend = [System.Collections.Generic.SortedSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$motivos = [System.Collections.Generic.List[string]]::new()
foreach ($area in $Areas) { [void]$areasBackend.Add($area); $motivos.Add("pedida a mano: $area") }

function Get-AreasQueUsan([string]$feature)
{
    $patron = "ZentriRad\.Application\.Features\.$feature\b"
    if (-not (Test-Path $featureTests)) { return }
    Get-ChildItem $featureTests -Directory | Where-Object {
        $_.Name -ieq $feature -or (Get-ChildItem $_.FullName -Recurse -Filter *.cs | Select-String -Pattern $patron -List | Select-Object -First 1)
    } | ForEach-Object Name
}

if ($Nivel -eq 'cambio')
{
    if ($Archivos)
    {
        $cambiados = $Archivos | ForEach-Object { $_.Replace('\', '/') }
    }
    else
    {
        $mergeBase = (git merge-base $Base HEAD).Trim()
        $cambiados = @(git diff --name-only $mergeBase) + @(git ls-files --others --exclude-standard) |
            Where-Object { $_ } | ForEach-Object { $_.Replace('\', '/') } | Sort-Object -Unique
        if (-not $cambiados) { Write-Host "Sin cambios respecto de $Base ($($mergeBase.Substring(0, 7))): se ejecuta el nivel rapido." }
    }

    foreach ($archivo in $cambiados)
    {
        if ($archivo -match '\.md$') { continue }
        $regla = $compartido | Where-Object { $archivo -match $_ } | Select-Object -First 1
        if ($regla)
        {
            $Nivel = 'completo'
            $motivos.Add("compartido: $archivo")
            break
        }
        if ($archivo -match '^src/Backend/ZentriRad\.Application/Features/([^/]+)/')
        {
            foreach ($a in Get-AreasQueUsan $Matches[1]) { if ($areasBackend.Add($a)) { $motivos.Add("$a <- $archivo") } }
        }
        elseif ($archivo -match '^src/Backend/ZentriRad\.Api/Endpoints/.+\.cs$')
        {
            # El grupo de endpoints se resuelve por los servicios que nombra.
            $features = Select-String -Path $archivo -Pattern 'ZentriRad\.Application\.Features\.([A-Za-z]+)' -AllMatches -ErrorAction SilentlyContinue |
                ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
            if (-not $features)
            {
                $Nivel = 'completo'
                $motivos.Add("endpoint sin feature reconocible: $archivo")
                break
            }
            foreach ($f in $features) { foreach ($a in Get-AreasQueUsan $f) { if ($areasBackend.Add($a)) { $motivos.Add("$a <- $archivo") } } }
        }
        elseif ($archivo -match "^$([regex]::Escape($featureTests.Replace('\', '/')))/([^/]+)/")
        {
            if ($areasBackend.Add($Matches[1])) { $motivos.Add("$($Matches[1]) <- $archivo") }
        }
    }
}

$suites = [System.Collections.Generic.List[object]]::new()
foreach ($s in $suitesLivianas) { $suites.Add([pscustomobject]@{ Proyecto = $s; Filtro = $null }) }
if ($Nivel -eq 'completo')
{
    $suites.Add([pscustomobject]@{ Proyecto = $backendTests; Filtro = $null })
}
else
{
    $namespaces = @($guardianes) + @($areasBackend | ForEach-Object { "Features.$_" })
    $filtro = ($namespaces | ForEach-Object { "FullyQualifiedName~FunctionalTests.$_." }) -join '|'
    $suites.Add([pscustomobject]@{ Proyecto = $backendTests; Filtro = $filtro })
}

# Las suites que aun no existen se omiten: el repo crece por etapas.
$omitidas = @($suites | Where-Object { -not (Test-Path $_.Proyecto) } | ForEach-Object Proyecto)
$suites = @($suites | Where-Object { Test-Path $_.Proyecto })

Write-Host "Nivel: $Nivel"
if ($omitidas) { Write-Host 'Suites omitidas (no existen todavia):'; $omitidas | ForEach-Object { Write-Host "  $_" } }
if ($motivos.Count) { Write-Host 'Motivos:'; $motivos | ForEach-Object { Write-Host "  $_" } }
if ($Nivel -ne 'completo') { Write-Host "Backend: guardianes$(if ($areasBackend.Count) { ' + ' + ($areasBackend -join ', ') })" }
if ($SoloListar)
{
    foreach ($suite in $suites)
    {
        $linea = '  ' + $suite.Proyecto
        if ($suite.Filtro) { $linea += '  --filter "' + $suite.Filtro + '"' }
        Write-Host $linea
    }
    return
}

if (-not $suites) { throw 'No hay suites de pruebas que ejecutar: ninguna de las configuradas existe todavia.' }

if ($suites.Proyecto -contains $backendTests)
{
    docker info --format '{{.ServerVersion}}' *> $null
    if ($LASTEXITCODE -ne 0) { throw 'Docker no responde: las pruebas del backend necesitan un contenedor PostgreSQL (Testcontainers).' }
}

# Los resultados se leen desde TRX: no dependen del idioma de la salida de dotnet test.
$carpeta = Join-Path ([IO.Path]::GetTempPath()) ("zentri-rad-probar-cambios-" + (Get-Date -Format 'yyyyMMddHHmmss'))
$fallas = [System.Collections.Generic.List[string]]::new()
$resultados = foreach ($suite in $suites)
{
    $nombre = Split-Path $suite.Proyecto -Leaf
    Write-Host "=== $nombre" -ForegroundColor Cyan
    $argumentos = @('test', $suite.Proyecto, '-c', $Configuracion, '-p:SkipNSwag=True', '--nologo', '-v', 'q',
        '--logger', "trx;LogFileName=$nombre.trx", '--results-directory', $carpeta)
    if ($suite.Filtro) { $argumentos += @('--filter', $suite.Filtro) }
    if ($SinCompilar) { $argumentos += '--no-build' }
    $reloj = [Diagnostics.Stopwatch]::StartNew()
    $salida = & dotnet @argumentos 2>&1
    $codigo = $LASTEXITCODE
    $reloj.Stop()

    $trx = Join-Path $carpeta "$nombre.trx"
    $total = 0; $fallidas = 0
    if (Test-Path $trx)
    {
        [xml]$xml = Get-Content -LiteralPath $trx -Raw
        $todas = @($xml.TestRun.Results.UnitTestResult)
        $total = @($todas | Where-Object outcome -ne 'NotExecuted').Count
        foreach ($r in $todas | Where-Object outcome -eq 'Failed')
        {
            $fallidas++
            $mensaje = (($r.Output.ErrorInfo.Message -split "`n") | Where-Object { $_.Trim() } | Select-Object -First 4 | ForEach-Object { $_.Trim() }) -join ' | '
            $fallas.Add("[$nombre] $($r.testName)`n      $mensaje")
        }
    }
    elseif ($codigo -ne 0)
    {
        # Sin TRX la falla fue de compilación o de arranque: se muestra la salida tal cual.
        $salida | Select-Object -Last 30 | ForEach-Object { Write-Host "  $_" }
    }
    [pscustomobject]@{
        Suite = $nombre
        Resultado = if ($codigo -eq 0) { 'OK' } else { 'FALLA' }
        Pruebas = $total
        Fallidas = $fallidas
        Segundos = [math]::Round($reloj.Elapsed.TotalSeconds)
    }
}

$resultados | Format-Table -AutoSize | Out-String | Write-Host
if ($fallas.Count)
{
    Write-Host 'Pruebas fallidas:' -ForegroundColor Red
    $fallas | ForEach-Object { Write-Host "  $_" }
}
Write-Host "TRX: $carpeta"
if ($resultados.Resultado -contains 'FALLA') { exit 1 }
