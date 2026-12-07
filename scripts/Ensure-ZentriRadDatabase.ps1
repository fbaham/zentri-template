<#
.SYNOPSIS
    Crea de forma idempotente el rol 'zentrirad' y la base de datos 'zentrirad' en el PostgreSQL compartido de LISApp.

.DESCRIPTION
    Usa 'docker exec -i <contenedor> psql' con el superusuario del servidor (autenticado por el entorno del
    contenedor; no se pasa ninguna contraseña de superusuario). Sin switches solo muestra el plan y no escribe.
    No toca la base 'lisapp' ni el rol 'postgres'.

    La contraseña del rol viene de -RolePassword (SecureString) o de la variable de entorno ZENTRIRAD_DB_PASSWORD.
    Nunca se imprime. Si el rol ya existe, su contraseña NO cambia salvo con -ResetPassword.

.PARAMETER Container
    Contenedor de PostgreSQL. Por defecto 'lisapp-postgres'.

.PARAMETER SuperUser
    Superusuario de PostgreSQL. Por defecto 'postgres'.

.PARAMETER RolePassword
    Contraseña del rol 'zentrirad' (SecureString). Alternativa: variable ZENTRIRAD_DB_PASSWORD.

.PARAMETER Apply
    Ejecuta los cambios. Sin este switch solo se muestra el plan.

.PARAMETER ResetPassword
    Con -Apply, restablece la contraseña del rol aunque ya exista.

.EXAMPLE
    ./scripts/Ensure-ZentriRadDatabase.ps1
    ./scripts/Ensure-ZentriRadDatabase.ps1 -Apply
#>
[CmdletBinding()]
param(
    [string]$Container = 'lisapp-postgres',
    [string]$SuperUser = 'postgres',
    [securestring]$RolePassword,
    [switch]$Apply,
    [switch]$ResetPassword
)

$ErrorActionPreference = 'Stop'
$RoleName = 'zentrirad'
$DatabaseName = 'zentrirad'
$OutputEncoding = New-Object System.Text.UTF8Encoding $false

function Invoke-Psql {
    param([string]$Sql, [string]$Database = 'postgres')
    # El SQL (que puede contener la contraseña) viaja por stdin, nunca por la línea de comandos.
    $result = $Sql | & docker exec -i $Container psql -U $SuperUser -d $Database -v ON_ERROR_STOP=1 -X -q -t -A 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "psql falló (código $LASTEXITCODE) en el contenedor '$Container'."
    }
    return ($result | Out-String).Trim()
}

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw "No se encontró 'docker' en el PATH."
}

$running = (& docker ps --filter "name=^/$Container$" --format '{{.Names}}') 2>&1
if ($LASTEXITCODE -ne 0 -or $running -ne $Container) {
    throw "El contenedor '$Container' no está en ejecución. Levanta el compose de LISApp primero."
}

# Contraseña: parámetro o variable de entorno.
$plainPassword = $null
if ($RolePassword) {
    $plainPassword = [System.Net.NetworkCredential]::new('', $RolePassword).Password
}
elseif ($env:ZENTRIRAD_DB_PASSWORD) {
    $plainPassword = $env:ZENTRIRAD_DB_PASSWORD
}
if ([string]::IsNullOrEmpty($plainPassword)) {
    throw "Falta la contraseña del rol '$RoleName': usa -RolePassword (SecureString) o la variable de entorno ZENTRIRAD_DB_PASSWORD."
}
$passwordLiteral = "'" + $plainPassword.Replace("'", "''") + "'"

# Estado actual (solo lectura).
$roleExists = (Invoke-Psql "SELECT 1 FROM pg_roles WHERE rolname = '$RoleName';") -eq '1'
$dbExists = (Invoke-Psql "SELECT 1 FROM pg_database WHERE datname = '$DatabaseName';") -eq '1'

$plan = @()
if (-not $roleExists) { $plan += "CREAR rol '$RoleName' (LOGIN)" }
elseif ($ResetPassword) { $plan += "RESTABLECER la contraseña del rol '$RoleName'" }
else { $plan += "Rol '$RoleName' ya existe: sin cambios (usa -ResetPassword para cambiar la contraseña)" }
if (-not $dbExists) { $plan += "CREAR base de datos '$DatabaseName' (OWNER $RoleName)" }
else { $plan += "Base de datos '$DatabaseName' ya existe: sin cambios" }

Write-Host "Contenedor: $Container  Superusuario: $SuperUser"
Write-Host 'Plan:'
$plan | ForEach-Object { Write-Host "  - $_" }

if (-not $Apply) {
    Write-Host 'Modo plan: no se escribió nada. Usa -Apply para ejecutar.'
    return
}

$changed = $false
if (-not $roleExists) {
    Invoke-Psql "CREATE ROLE $RoleName LOGIN PASSWORD $passwordLiteral;" | Out-Null
    $changed = $true
    Write-Host "Rol '$RoleName' creado."
}
elseif ($ResetPassword) {
    Invoke-Psql "ALTER ROLE $RoleName WITH LOGIN PASSWORD $passwordLiteral;" | Out-Null
    $changed = $true
    Write-Host "Contraseña del rol '$RoleName' restablecida."
}

if (-not $dbExists) {
    Invoke-Psql "CREATE DATABASE $DatabaseName OWNER $RoleName;" | Out-Null
    $changed = $true
    Write-Host "Base de datos '$DatabaseName' creada."
}

if ($changed) { Write-Host 'Listo.' } else { Write-Host 'Sin cambios (ya estaba aprovisionado).' }
