<#
.SYNOPSIS
    Crea y mantiene, de forma idempotente, el realm zentri-rad y su autorización en el Keycloak compartido.
.DESCRIPTION
    Estado deseado (el realm LISApp y sus clientes NO se tocan; este script solo opera sobre -Realm):
    1. Realm zentri-rad: habilitado, sslRequired external, sin registro público.
    2. Rol de realm zentrirad-user (y los demás perfiles de ZentriRadProfiles.json).
    3. Client scope zentrirad-api con un mapper de audiencia hacia el cliente zentrirad-api (necesario para UMA).
    4. Cliente público zentrirad-webui: código + PKCE S256, sin flujo implícito, sin concesión directa ni cuenta de
       servicio; redirección <origen>/authentication/login-callback y cierre de sesión <origen>/authentication/logout-callback.
    5. Cliente zentrirad-api con authorization services (ENFORCING, UNANIMOUS): un recurso por cada recurso de la matriz
       con sus scopes, una política de rol por perfil y un permiso por par recurso:scope. El secreto del cliente no se
       imprime ni se guarda.
    6. Opcional: un usuario de desarrollo (solo con -Apply, -DevelopmentUser y -DevelopmentPassword).

    ZentriRadProfiles.json es la única fuente de permisos: no los edites en la consola de Keycloak ni en un realm exportado.
    Sin switches muestra el plan y no escribe nada. Con -Verify termina con código 1 si hay diferencias. Con -Apply
    aplica. Compatible con Windows PowerShell 5.1. La contraseña administrativa se lee de KEYCLOAK_ADMIN_PASSWORD;
    si no está definida se pide sin eco.
.EXAMPLE
    ./src/Tools/Keycloak/Config-ZentriRad.ps1
.EXAMPLE
    ./src/Tools/Keycloak/Config-ZentriRad.ps1 -Apply
.EXAMPLE
    ./src/Tools/Keycloak/Config-ZentriRad.ps1 -Apply -DevelopmentUser dev -DevelopmentPassword (Read-Host -AsSecureString)
.EXAMPLE
    ./src/Tools/Keycloak/Config-ZentriRad.ps1 -Verify
#>
param(
    [string]$ServerUrl = 'http://localhost:8081',
    [string]$Realm = 'zentri-rad',
    # Usuario administrador de Keycloak (KEYCLOAK_ADMIN_USERNAME de Docker Compose).
    [string]$AdminUser = $(if ($env:KEYCLOAK_ADMIN_USERNAME) { $env:KEYCLOAK_ADMIN_USERNAME } else { 'admin' }),
    # Origen del front (ZentriRad.WebUI, perfil https de launchSettings.json). Define las redirecciones permitidas.
    [string[]]$WebUiUrl = @('https://localhost:7121'),
    # Matriz de permisos (única fuente).
    [string]$ProfilesPath = (Join-Path $PSScriptRoot 'ZentriRadProfiles.json'),
    # Usuario de desarrollo con el rol zentrirad-user. Solo se crea con -Apply; requiere ambos parámetros.
    [string]$DevelopmentUser,
    [System.Security.SecureString]$DevelopmentPassword,
    # Termina con código 1 si hay diferencias con el estado deseado.
    [switch]$Verify,
    # Aplica los cambios.
    [switch]$Apply
)
$ErrorActionPreference = 'Stop'
if ($Apply -and $Verify) { throw 'Usa -Apply o -Verify, no ambos.' }
if ($Realm -ceq 'LISApp') { throw 'Este script no opera sobre el realm LISApp.' }
if (($DevelopmentPassword -and -not $DevelopmentUser) -or ($DevelopmentUser -and $Apply -and -not $DevelopmentPassword)) {
    throw 'Para el usuario de desarrollo indica -DevelopmentUser y -DevelopmentPassword junto con -Apply.'
}
$server = [Uri]$ServerUrl
if ($server.Scheme -ne 'https' -and -not ($server.Scheme -eq 'http' -and $server.IsLoopback)) { throw 'Usa HTTPS fuera de loopback.' }
$origins = @($WebUiUrl | ForEach-Object { $_.TrimEnd('/') })
foreach ($origin in $origins) {
    $uri = [Uri]$origin
    if ($uri.AbsolutePath -ne '/' -or $uri.Query -or ($uri.Scheme -ne 'https' -and -not ($uri.Scheme -eq 'http' -and $uri.IsLoopback))) {
        throw "WebUiUrl debe ser un origen (sin ruta) con HTTPS fuera de loopback: $origin"
    }
}

$webUiClientId = 'zentrirad-webui'
$apiClientId = 'zentrirad-api'
$audienceScope = 'zentrirad-api'
$audienceMapper = 'zentrirad-api-audience'
$builtInScopes = @('acr', 'basic', 'email', 'profile', 'roles', 'web-origins')
$defaultScopes = @($builtInScopes + $audienceScope)
$defaultAuthzNames = @('Default Resource', 'Default Policy', 'Default Permission')

# ---------------------------------------------------------------------------------------------------------------
# Matriz de permisos -> estado deseado de la autorización de la API
# ---------------------------------------------------------------------------------------------------------------
function Get-DesiredAuthz([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { throw "No existe la matriz de permisos: $Path" }
    $matrix = Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json
    if (-not $matrix.roles) { throw 'La matriz no tiene la sección roles.' }
    $roles = [ordered]@{}
    $pairs = @()
    foreach ($property in $matrix.roles.PSObject.Properties) {
        $role = $property.Value
        if ($role.kind -ne 'profile') { throw "Tipo de rol no soportado en $($property.Name): $($role.kind). Solo se admite profile." }
        $grants = @($role.grants)
        if ($grants.Count -eq 0) { throw "El rol $($property.Name) no tiene grants." }
        foreach ($pair in $grants) {
            if ($pair -notmatch '^[a-z0-9]+(-[a-z0-9]+)*:[a-z0-9]+(-[a-z0-9]+)*$') { throw "Par recurso:scope inválido en $($property.Name): $pair" }
        }
        $roles[$property.Name] = $grants
        $pairs += $grants
    }
    $unassigned = @($matrix.unassigned | Where-Object { $_ })
    foreach ($pair in $unassigned) {
        if ($pair -notmatch '^[a-z0-9]+(-[a-z0-9]+)*:[a-z0-9]+(-[a-z0-9]+)*$') { throw "Par recurso:scope inválido en unassigned: $pair" }
        if ($pairs -contains $pair) { throw "El par $pair está a la vez en unassigned y en un rol." }
    }
    $all = @($pairs + $unassigned | Sort-Object -Unique)
    $state = @{ Roles = @($roles.Keys); Resources = @{}; Policies = @{}; Permissions = @{} }
    $grantedBy = @{}
    foreach ($pair in $all) {
        $resource, $scope = $pair.Split(':')
        if (-not $state.Resources.ContainsKey($resource)) { $state.Resources[$resource] = @() }
        $state.Resources[$resource] += $scope
        $grantedBy[$pair] = @()
    }
    foreach ($name in $roles.Keys) {
        $state.Policies["zentrirad-role-$name"] = @($name)
        foreach ($pair in $roles[$name]) { $grantedBy[$pair] += "zentrirad-role-$name" }
    }
    foreach ($pair in $all) {
        if (@($grantedBy[$pair]).Count -eq 0) { continue } # par sin rol: el recurso existe y nadie lo obtiene
        $resource, $scope = $pair.Split(':')
        $state.Permissions["zentrirad-perm-$resource.$scope"] = @{ Resources = @($resource); Scopes = @($scope); Policies = @($grantedBy[$pair]) }
    }
    return $state
}

$wanted = Get-DesiredAuthz $ProfilesPath

# ---------------------------------------------------------------------------------------------------------------
# Utilidades
# ---------------------------------------------------------------------------------------------------------------
$script:Changes = New-Object System.Collections.Generic.List[string]
function Add-Change([string]$Text) { $script:Changes.Add($Text); if ($Apply) { Write-Host "Aplicado: $Text" } }
function Format-Set($Values) { return ((@($Values) | Where-Object { $_ } | Sort-Object -Unique) -join ',') }
function Test-Same($Current, $Desired) {
    if ($Desired -is [array]) { return (Format-Set $Current) -eq (Format-Set $Desired) }
    return "$Current" -eq "$Desired"
}
# Devuelve $null si el recurso no existe (404).
function Get-AdminOrNull([string]$Path) {
    try { return @(Get-Admin $Path) }
    catch { if (Test-KeycloakNotFound $_) { return $null } throw }
}
function Set-Properties($Target, $Values) {
    foreach ($key in $Values.Keys) { $Target | Add-Member -NotePropertyName $key -NotePropertyValue $Values[$key] -Force }
}
function Compare-Properties($Current, $Values) {
    $different = @()
    foreach ($key in $Values.Keys) {
        if ($key -eq 'attributes') {
            foreach ($attribute in $Values.attributes.Keys) {
                $value = $null
                if ($Current.attributes) { $value = $Current.attributes.$attribute }
                if (-not (Test-Same $value $Values.attributes[$attribute])) { $different += "attributes.$attribute" }
            }
        }
        elseif (-not (Test-Same $Current.$key $Values[$key])) { $different += $key }
    }
    return $different
}
function Merge-Properties($Current, $Values) {
    foreach ($key in $Values.Keys) {
        if ($key -eq 'attributes') {
            if (-not $Current.attributes) { $Current | Add-Member -NotePropertyName attributes -NotePropertyValue ([pscustomobject]@{}) -Force }
            Set-Properties $Current.attributes $Values.attributes
        }
        else { $Current | Add-Member -NotePropertyName $key -NotePropertyValue $Values[$key] -Force }
    }
}

# ---------------------------------------------------------------------------------------------------------------
# Conexión
# ---------------------------------------------------------------------------------------------------------------
Import-Module (Join-Path $PSScriptRoot 'KeycloakAdmin.psm1') -Force
Connect-KeycloakAdmin -ServerUrl $ServerUrl -Realm $Realm -AdminUser $AdminUser

# ---------------------------------------------------------------------------------------------------------------
# 1. Realm
# ---------------------------------------------------------------------------------------------------------------
$realmDesired = [ordered]@{ realm = $Realm; enabled = $true; sslRequired = 'external'; registrationAllowed = $false }
$realmReady = $false
$current = Get-AdminOrNull ''
if (-not $current) {
    Add-Change "crear el realm $Realm (sslRequired external, sin registro público)"
    if ($Apply) { Add-Admin '/' $realmDesired; $realmReady = $true }
}
else {
    $realmReady = $true
    $different = Compare-Properties $current[0] $realmDesired
    if ($different.Count -gt 0) {
        Add-Change "ajustar el realm ${Realm}: $($different -join ', ')"
        if ($Apply) { Merge-Properties $current[0] $realmDesired; Set-Admin '' $current[0] }
    }
}

# Sin realm (plan) todo lo demás es "crear": no hay nada que consultar.
function Find-First($Items, [string]$Field, [string]$Value) { return @($Items | Where-Object { $_.$Field -ceq $Value })[0] }

$scopes = @()
if ($realmReady) {
    $scopes = @(Get-Admin 'client-scopes')
    $missing = @($builtInScopes | Where-Object { $scopes.name -notcontains $_ })
    if ($missing.Count -gt 0) { throw "Faltan scopes estándar en el realm $Realm ($($missing -join ', '))." }
}

# ---------------------------------------------------------------------------------------------------------------
# 2. Roles de realm
# ---------------------------------------------------------------------------------------------------------------
$roleReps = @{}
foreach ($roleName in $wanted.Roles) {
    $rep = $null
    if ($realmReady) { $found = Get-AdminOrNull "roles/$([Uri]::EscapeDataString($roleName))"; if ($found) { $rep = $found[0] } }
    if (-not $rep) {
        Add-Change "crear el rol de realm $roleName"
        if ($Apply) {
            Add-Admin 'roles' @{ name = $roleName; description = 'Perfil de ZENTRI RAD (permisos en ZentriRadProfiles.json)' }
            $rep = (Get-AdminOrNull "roles/$([Uri]::EscapeDataString($roleName))")[0]
        }
    }
    $roleReps[$roleName] = $rep
}

# ---------------------------------------------------------------------------------------------------------------
# 3. Client scope de audiencia (UMA exige que el token del front lleve la audiencia zentrirad-api)
# ---------------------------------------------------------------------------------------------------------------
$mapperConfig = [ordered]@{
    'included.client.audience' = $apiClientId; 'access.token.claim' = 'true'; 'id.token.claim' = 'false'
    'introspection.token.claim' = 'true'; 'userinfo.token.claim' = 'false'; 'lightweight.claim' = 'false'
}
$mapperRep = [ordered]@{ name = $audienceMapper; protocol = 'openid-connect'; protocolMapper = 'oidc-audience-mapper'; consentRequired = $false; config = $mapperConfig }
$scopeRep = Find-First $scopes 'name' $audienceScope
if (-not $scopeRep) {
    Add-Change "crear el client scope $audienceScope con el mapper de audiencia hacia $apiClientId"
    if ($Apply) {
        Add-Admin 'client-scopes' ([ordered]@{
            name = $audienceScope; protocol = 'openid-connect'; description = 'Audiencia de la API de ZENTRI RAD'
            attributes = [ordered]@{ 'include.in.token.scope' = 'false'; 'display.on.consent.screen' = 'false' }
            protocolMappers = @($mapperRep)
        })
        $scopes = @(Get-Admin 'client-scopes'); $scopeRep = Find-First $scopes 'name' $audienceScope
    }
}
else {
    $detail = (Get-Admin "client-scopes/$($scopeRep.id)")
    $mapper = Find-First @($detail.protocolMappers) 'name' $audienceMapper
    if (-not $mapper) {
        Add-Change "agregar el mapper $audienceMapper al client scope $audienceScope"
        if ($Apply) { Add-Admin "client-scopes/$($scopeRep.id)/protocol-mappers/models" $mapperRep }
    }
    else {
        $different = @($mapperConfig.Keys | Where-Object { "$($mapper.config.$_)" -ne "$($mapperConfig[$_])" })
        if ($different.Count -gt 0) {
            Add-Change "ajustar el mapper ${audienceMapper}: $($different -join ', ')"
            if ($Apply) {
                $mapper | Add-Member -NotePropertyName config -NotePropertyValue ([pscustomobject]$mapperConfig) -Force
                Set-Admin "client-scopes/$($scopeRep.id)/protocol-mappers/models/$($mapper.id)" $mapper
            }
        }
    }
}

# ---------------------------------------------------------------------------------------------------------------
# 4 y 5. Clientes
# ---------------------------------------------------------------------------------------------------------------
function Sync-Client([string]$ClientId, $Desired, [string[]]$DefaultScopeNames) {
    $client = $null
    if ($realmReady) {
        $found = @(Get-Admin "clients?clientId=$ClientId" | Where-Object { $_.clientId -ceq $ClientId })
        if ($found.Count -gt 1) { throw "Hay más de un cliente $ClientId." }
        if ($found.Count -eq 1) { $client = Get-Admin "clients/$($found[0].id)" }
    }
    if (-not $client) {
        Add-Change "crear el cliente $ClientId"
        if ($Apply) {
            $body = [ordered]@{}
            foreach ($key in $Desired.Keys) { $body[$key] = $Desired[$key] }
            if ($DefaultScopeNames) { $body.defaultClientScopes = $DefaultScopeNames }
            Add-Admin 'clients' $body
            $client = Get-Admin "clients/$(@(Get-Admin "clients?clientId=$ClientId" | Where-Object { $_.clientId -ceq $ClientId })[0].id)"
        }
        return $client
    }
    $different = Compare-Properties $client $Desired
    if ($different.Count -gt 0) {
        Add-Change "ajustar el cliente ${ClientId}: $($different -join ', ')"
        if ($Apply) { Merge-Properties $client $Desired; Set-Admin "clients/$($client.id)" $client }
    }
    if ($DefaultScopeNames) {
        $assigned = @(Get-Admin "clients/$($client.id)/default-client-scopes" | ForEach-Object { $_.name })
        $missing = @($DefaultScopeNames | Where-Object { $assigned -notcontains $_ })
        if ($missing.Count -gt 0) {
            Add-Change "agregar al cliente $ClientId los scopes por defecto $($missing -join ', ')"
            if ($Apply) {
                foreach ($name in $missing) { Set-Admin "clients/$($client.id)/default-client-scopes/$((Find-First $scopes 'name' $name).id)" @{} }
            }
        }
    }
    return $client
}

$webUiDesired = [ordered]@{
    clientId = $webUiClientId; name = 'ZENTRI RAD WebUI'; protocol = 'openid-connect'; enabled = $true
    publicClient = $true; bearerOnly = $false; standardFlowEnabled = $true; implicitFlowEnabled = $false
    directAccessGrantsEnabled = $false; serviceAccountsEnabled = $false; consentRequired = $false
    redirectUris = @($origins | ForEach-Object { "$_/authentication/login-callback" })
    webOrigins = $origins; rootUrl = $origins[0]; baseUrl = "$($origins[0])/"
    attributes = [ordered]@{
        'pkce.code.challenge.method' = 'S256'
        'post.logout.redirect.uris' = (@($origins | ForEach-Object { "$_/authentication/logout-callback" }) -join '##')
    }
}
$null = Sync-Client $webUiClientId $webUiDesired $defaultScopes

# Authorization services exige un cliente confidencial; Keycloak activa su cuenta de servicio. El secreto no se lee ni se imprime.
$apiDesired = [ordered]@{
    clientId = $apiClientId; name = 'ZENTRI RAD API'; protocol = 'openid-connect'; enabled = $true
    publicClient = $false; bearerOnly = $false; standardFlowEnabled = $false; implicitFlowEnabled = $false
    directAccessGrantsEnabled = $false; serviceAccountsEnabled = $true; authorizationServicesEnabled = $true; consentRequired = $false
}
$apiClient = Sync-Client $apiClientId $apiDesired $null

# ---------------------------------------------------------------------------------------------------------------
# 5b. Autorización del cliente de la API: recursos, políticas de rol y permisos
# ---------------------------------------------------------------------------------------------------------------
$base = $null
if ($apiClient) { $base = "clients/$($apiClient.id)/authz/resource-server" }

if ($base) {
    $settings = Get-Admin $base
    $settingsDesired = [ordered]@{ policyEnforcementMode = 'ENFORCING'; decisionStrategy = 'UNANIMOUS' }
    $different = Compare-Properties $settings $settingsDesired
    if ($different.Count -gt 0) {
        Add-Change "ajustar la autorización de ${apiClientId}: $($different -join ', ')"
        if ($Apply) { Merge-Properties $settings $settingsDesired; Set-Admin $base $settings }
    }
}

# Estado actual (vacío si el cliente aún no existe).
$curResources = @(); $curPolicies = @()
if ($base) {
    $curResources = @(Get-Admin "$base/resource?max=1000&deep=true")
    $curPolicies = @(Get-Admin "$base/policy?max=1000")
}

# Recursos y scopes
foreach ($name in ($wanted.Resources.Keys | Sort-Object)) {
    $scopeNames = @($wanted.Resources[$name])
    $resource = Find-First $curResources 'name' $name
    if (-not $resource) {
        Add-Change "crear el recurso $name [$(Format-Set $scopeNames)]"
        if ($Apply) { Add-Admin "$base/resource" ([ordered]@{ name = $name; displayName = $name; scopes = @($scopeNames | ForEach-Object { @{ name = $_ } }) }) }
    }
    elseif ((Format-Set @($resource.scopes | ForEach-Object { $_.name })) -ne (Format-Set $scopeNames)) {
        Add-Change "ajustar los scopes del recurso $name [$(Format-Set @($resource.scopes | ForEach-Object { $_.name }))] -> [$(Format-Set $scopeNames)]"
        if ($Apply) {
            $resource | Add-Member -NotePropertyName scopes -NotePropertyValue @($scopeNames | ForEach-Object { @{ name = $_ } }) -Force
            Set-Admin "$base/resource/$($resource._id)" $resource
        }
    }
}
if ($Apply) {
    $curResources = @(Get-Admin "$base/resource?max=1000&deep=true")
    $authzScopes = @(Get-Admin "$base/scope?max=1000")
}

# Políticas de rol
$curRolePolicies = @($curPolicies | Where-Object { $_.type -eq 'role' })
foreach ($name in ($wanted.Policies.Keys | Sort-Object)) {
    $roleName = $wanted.Policies[$name][0]
    $policy = Find-First $curRolePolicies 'name' $name
    $roleId = $null; if ($roleReps[$roleName]) { $roleId = $roleReps[$roleName].id }
    if (-not $policy) {
        Add-Change "crear la política de rol $name (rol $roleName)"
        if ($Apply) {
            Add-Admin "$base/policy/role" ([ordered]@{
                name = $name; type = 'role'; logic = 'POSITIVE'; decisionStrategy = 'UNANIMOUS'
                roles = @(@{ id = $roleId; required = $false })
            })
        }
    }
    else {
        $detail = Get-Admin "$base/policy/role/$($policy.id)"
        $actualRoles = @($detail.roles | ForEach-Object { $_.id })
        if ((Format-Set $actualRoles) -ne (Format-Set @($roleId))) {
            Add-Change "ajustar la política $name para que apunte al rol $roleName"
            if ($Apply) {
                $detail | Add-Member -NotePropertyName roles -NotePropertyValue @(@{ id = $roleId; required = $false }) -Force
                Set-Admin "$base/policy/role/$($policy.id)" $detail
            }
        }
    }
}
if ($Apply) { $curPolicies = @(Get-Admin "$base/policy?max=1000") }

# Permisos de scope: un permiso por par recurso:scope, que concede el scope a las políticas de los roles que lo reciben.
$curPermissions = @($curPolicies | Where-Object { $_.type -eq 'scope' })
$policyIds = @{}; foreach ($p in $curPolicies) { $policyIds[$p.name] = $p.id }
foreach ($name in ($wanted.Permissions.Keys | Sort-Object)) {
    $permission = $wanted.Permissions[$name]
    $resourceName = $permission.Resources[0]; $scopeName = $permission.Scopes[0]
    $text = "$resourceName#$scopeName <- $(Format-Set $permission.Policies)"
    $current = Find-First $curPermissions 'name' $name
    $body = $null
    if ($Apply) {
        $resourceId = (Find-First $curResources 'name' $resourceName)._id
        $scopeId = (Find-First $authzScopes 'name' $scopeName).id
        $body = [ordered]@{
            name = $name; type = 'scope'; logic = 'POSITIVE'; decisionStrategy = 'AFFIRMATIVE'
            resources = @($resourceId); scopes = @($scopeId); policies = @($permission.Policies | ForEach-Object { $policyIds[$_] })
        }
    }
    if (-not $current) {
        Add-Change "crear el permiso $name ($text)"
        if ($Apply) { Add-Admin "$base/policy/scope" $body }
        continue
    }
    $actualResources = @(Get-Admin "$base/policy/$($current.id)/resources" | ForEach-Object { $_.name })
    $actualScopes = @(Get-Admin "$base/policy/$($current.id)/scopes" | ForEach-Object { $_.name })
    $actualPolicies = @(Get-Admin "$base/policy/$($current.id)/associatedPolicies" | ForEach-Object { $_.name })
    if ((Format-Set $actualResources) -ne (Format-Set $permission.Resources) -or (Format-Set $actualScopes) -ne (Format-Set $permission.Scopes) `
            -or (Format-Set $actualPolicies) -ne (Format-Set $permission.Policies) -or $current.decisionStrategy -ne 'AFFIRMATIVE') {
        Add-Change "ajustar el permiso $name ($text)"
        if ($Apply) { $body.id = $current.id; Set-Admin "$base/policy/scope/$($current.id)" $body }
    }
}

# Sobrantes (la matriz es la única fuente): permisos, políticas y recursos que no están declarados, incluidos los
# "Default ..." que Keycloak crea con el resource server. Primero permisos, luego políticas y al final recursos.
foreach ($stale in @($curPermissions | Where-Object { -not $wanted.Permissions.ContainsKey($_.name) })) {
    Add-Change "quitar el permiso $($stale.name)"
    if ($Apply) { Remove-Admin "$base/policy/$($stale.id)" }
}
foreach ($stale in @($curPolicies | Where-Object { $_.type -eq 'resource' })) {
    Add-Change "quitar el permiso $($stale.name)"
    if ($Apply) { Remove-Admin "$base/policy/$($stale.id)" }
}
foreach ($stale in @($curPolicies | Where-Object { $_.type -ne 'scope' -and $_.type -ne 'resource' -and -not $wanted.Policies.ContainsKey($_.name) })) {
    Add-Change "quitar la política $($stale.name)"
    if ($Apply) { Remove-Admin "$base/policy/$($stale.id)" }
}
foreach ($stale in @($curResources | Where-Object { -not $wanted.Resources.ContainsKey($_.name) })) {
    Add-Change "quitar el recurso $($stale.name)"
    if ($Apply) { Remove-Admin "$base/resource/$($stale._id)" }
}

# ---------------------------------------------------------------------------------------------------------------
# 6. Usuario de desarrollo (opcional)
# ---------------------------------------------------------------------------------------------------------------
if ($DevelopmentUser) {
    $roleName = 'zentrirad-user'
    $user = $null
    if ($realmReady) { $user = @(Get-Admin "users?username=$([Uri]::EscapeDataString($DevelopmentUser))&exact=true")[0] }
    if (-not $user) {
        Add-Change "crear el usuario de desarrollo $DevelopmentUser con el rol $roleName"
        if ($Apply) {
            $plain = (New-Object System.Management.Automation.PSCredential 'x', $DevelopmentPassword).GetNetworkCredential().Password
            Add-Admin 'users' ([ordered]@{
                username = $DevelopmentUser; enabled = $true; emailVerified = $true
                firstName = 'Desarrollo'; lastName = 'ZENTRI RAD'; email = "$DevelopmentUser@zentrirad.test"
                credentials = @(@{ type = 'password'; value = $plain; temporary = $false })
            })
            $plain = $null
            $user = @(Get-Admin "users?username=$([Uri]::EscapeDataString($DevelopmentUser))&exact=true")[0]
            Add-Admin "users/$($user.id)/role-mappings/realm" @($roleReps[$roleName])
        }
    }
    else {
        $mapped = @(Get-Admin "users/$($user.id)/role-mappings/realm" | ForEach-Object { $_.name })
        if ($mapped -notcontains $roleName) {
            Add-Change "asignar el rol $roleName al usuario $DevelopmentUser"
            if ($Apply) { Add-Admin "users/$($user.id)/role-mappings/realm" @($roleReps[$roleName]) }
        }
    }
}

# ---------------------------------------------------------------------------------------------------------------
if ($script:Changes.Count -eq 0) { Write-Output "El realm $Realm coincide con el estado deseado."; exit 0 }
if ($Apply) { Write-Output 'Realm actualizado. Las cuentas deben iniciar sesión nuevamente para refrescar sus permisos UMA.'; exit 0 }
Write-Output "Diferencias en el realm ${Realm}:"
$script:Changes | ForEach-Object { Write-Output "  - $_" }
if ($Verify) { exit 1 }
Write-Output 'Ejecuta con -Apply para aplicarlas.'
