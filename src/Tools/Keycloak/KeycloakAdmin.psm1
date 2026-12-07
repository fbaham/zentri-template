# Acceso común al API de administración de Keycloak para Config-ZentriRad.ps1 y scripts afines.
# Compatible con Windows PowerShell 5.1: sin operadores ?? ni ?. y con el archivo guardado en UTF-8 con BOM.
# La contraseña administrativa se lee solo de KEYCLOAK_ADMIN_PASSWORD; si no existe se pide sin eco.
# Nunca se recibe como parámetro, nunca se escribe en disco y nunca aparece en mensajes de error.
$ErrorActionPreference = 'Stop' # el módulo no hereda la preferencia del script que lo importa
$script:Session = $null

function Read-KeycloakAdminPassword {
    if ($env:KEYCLOAK_ADMIN_PASSWORD) { return $env:KEYCLOAK_ADMIN_PASSWORD }
    $message = 'Falta la contraseña del administrador de Keycloak: define la variable de entorno KEYCLOAK_ADMIN_PASSWORD (fuera del repositorio).'
    try { $secure = Read-Host 'Contraseña del administrador de Keycloak' -AsSecureString }
    catch { throw $message }
    $credential = New-Object System.Management.Automation.PSCredential 'admin', $secure
    $plain = $credential.GetNetworkCredential().Password
    if (-not $plain) { throw $message }
    return $plain
}

function Connect-KeycloakAdmin {
    param(
        [Parameter(Mandatory)][string]$ServerUrl,
        [Parameter(Mandatory)][string]$Realm,
        [Parameter(Mandatory)][string]$AdminUser
    )
    $ServerUrl = $ServerUrl.TrimEnd('/')
    $server = [Uri]$ServerUrl
    if ($server.Scheme -ne 'https' -and -not ($server.Scheme -eq 'http' -and $server.IsLoopback)) { throw 'Usa HTTPS fuera de loopback.' }
    $script:Session = @{
        ServerUrl = $ServerUrl
        AdminUser = $AdminUser
        Password = (Read-KeycloakAdminPassword)
        Root = "$ServerUrl/admin/realms/$([Uri]::EscapeDataString($Realm))"
        Headers = $null
    }
    Update-KeycloakAdminToken
}

function Update-KeycloakAdminToken {
    try {
        $token = Invoke-RestMethod -Method Post -Uri "$($script:Session.ServerUrl)/realms/master/protocol/openid-connect/token" -Body @{
            grant_type = 'password'; client_id = 'admin-cli'; username = $script:Session.AdminUser; password = $script:Session.Password
        }
    }
    catch {
        # No se reenvía el mensaje original: podría incluir datos de la solicitud.
        throw "No se pudo obtener el token de administración de Keycloak en $($script:Session.ServerUrl): revisa la URL, el usuario y la contraseña."
    }
    $script:Session.Headers = @{ Authorization = 'Bearer ' + $token.access_token }
}

function Get-KeycloakErrorDetail($ErrorRecord) {
    # Windows PowerShell 5.1 deja el cuerpo en el stream de la respuesta; PowerShell 7 en ErrorDetails.
    $detail = $null
    if ($ErrorRecord.ErrorDetails -and $ErrorRecord.ErrorDetails.Message) { $detail = $ErrorRecord.ErrorDetails.Message }
    elseif ($ErrorRecord.Exception.Response -and $ErrorRecord.Exception.Response.GetResponseStream) {
        try { $detail = (New-Object System.IO.StreamReader($ErrorRecord.Exception.Response.GetResponseStream())).ReadToEnd() } catch { $detail = $null }
    }
    if (-not $detail) { return $ErrorRecord.Exception.Message }
    try {
        $parsed = $detail | ConvertFrom-Json
        if ($parsed.errorMessage) { return [string]$parsed.errorMessage }
        if ($parsed.error_description) { return [string]$parsed.error_description }
        if ($parsed.error) { return [string]$parsed.error }
    }
    catch { }
    return $detail
}

function Invoke-KeycloakAdmin([string]$Method, [string]$Path, $Value) {
    if (-not $script:Session) { throw 'Llama primero a Connect-KeycloakAdmin.' }
    $uri = $script:Session.Root
    # Ruta que empieza con "~/": relativa a /admin (p. ej. ~/serverinfo).
    # Ruta que empieza con "/": relativa a /admin/realms (lista y creación de realms).
    if ($Path -and $Path.StartsWith('~/')) { $uri = "$($script:Session.ServerUrl)/admin/$($Path.Substring(2))" }
    elseif ($Path -and $Path.StartsWith('/')) { $uri = "$($script:Session.ServerUrl)/admin/realms$($Path.TrimEnd('/'))" }
    elseif ($Path) { $uri = "$uri/$Path" } # ruta vacía: el propio realm
    $request = @{ Method = $Method; Uri = $uri }
    if ($PSBoundParameters.ContainsKey('Value')) {
        # -InputObject conserva los arreglos de un solo elemento y los bytes UTF-8 evitan que
        # Windows PowerShell 5.1 envíe los acentos en ISO-8859-1.
        $request.ContentType = 'application/json; charset=utf-8'
        $request.Body = [Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $Value -Depth 15 -Compress))
    }
    try { Invoke-RestMethod @request -Headers $script:Session.Headers }
    catch {
        $failure = $_
        $status = 0
        if ($failure.Exception.Response) { $status = [int]$failure.Exception.Response.StatusCode }
        if ($status -eq 401) {
            # El token administrativo vence pronto. Un 401 significa que Keycloak no procesó la solicitud,
            # así que se renueva el token una sola vez y se repite la misma solicitud.
            Update-KeycloakAdminToken
            try { return Invoke-RestMethod @request -Headers $script:Session.Headers }
            catch { $failure = $_; if ($failure.Exception.Response) { $status = [int]$failure.Exception.Response.StatusCode } }
        }
        # El mensaje no incluye el cuerpo enviado (puede contener contraseñas de usuarios de desarrollo).
        $apiError = New-Object System.Exception ("Keycloak respondió $status a $Method /$($Path.TrimStart('/','~')): $(Get-KeycloakErrorDetail $failure)")
        $apiError.Data['StatusCode'] = $status
        throw $apiError
    }
}

function Test-KeycloakNotFound($ErrorRecord) {
    return ($ErrorRecord.Exception.Data -and $ErrorRecord.Exception.Data['StatusCode'] -eq 404)
}

function Get-Admin([string]$Path) {
    $response = Invoke-KeycloakAdmin Get $Path
    foreach ($entry in $response) { Write-Output $entry }
}

function Add-Admin([string]$Path, $Value) {
    $null = Invoke-KeycloakAdmin Post $Path $Value
}

function Set-Admin([string]$Path, $Value) {
    $null = Invoke-KeycloakAdmin Put $Path $Value
}

function Remove-Admin([string]$Path, $Value) {
    if ($PSBoundParameters.ContainsKey('Value')) { $null = Invoke-KeycloakAdmin Delete $Path $Value }
    else { $null = Invoke-KeycloakAdmin Delete $Path }
}

Export-ModuleMember -Function Connect-KeycloakAdmin, Get-Admin, Add-Admin, Set-Admin, Remove-Admin, Test-KeycloakNotFound
