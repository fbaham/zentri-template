using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using System.Net.Http.Headers;
using System.Text.Json;
using ZentriRad.WebUI.Client.Authentication;

namespace ZentriRad.WebUI.Client.Authorization;
public class KeycloakUmaService
{
    private readonly HttpClient _http;
    private readonly string _keycloakTokenEndpoint;
    private readonly string _audience;
    private readonly IAccessTokenProviderAdapter _tokenProvider;

    /// <summary>
    /// Constructor que recibe un HttpClient y la configuración necesaria
    /// para contactar con Keycloak (URL base, realm, client, etc.)
    /// </summary>
    /// <param name="http">HttpClient configurado con la URL base de Keycloak</param> 
    /// <param name="tokenProvider">TokenProvider configurado para gestionar token de Keycloak</param>
    /// <param name="realm">Nombre del realm en Keycloak</param>
    /// <param name="audience">El ClientID con Authorization Services habilitado</param>
    public KeycloakUmaService(HttpClient http, IAccessTokenProviderAdapter tokenProvider, string realm, string audience)
    {
        _http = http;
        // asumiendo que el http.BaseAddress ya tiene "https://my-keycloak.org"
        // construimos la ruta relativa para /realms/<realm>/protocol/openid-connect/token
        _keycloakTokenEndpoint = $"/realms/{realm}/protocol/openid-connect/token";
        _audience = audience;
        _tokenProvider = tokenProvider;
    }

    /// <summary>
    /// Solicita a Keycloak un RPT (UMA) con el accessToken de tu usuario
    /// y devuelve la lista de permisos (resource + scopes).
    /// </summary>
    public async Task<List<KeycloakPermission>> GetPermissionsAsync()
    {
        var accessToken = await _tokenProvider.GetAccessTokenAsync();
        if (string.IsNullOrEmpty(accessToken))
        {
            
            return new();
        }

        var formData = new Dictionary<string, string>
        {
            { "grant_type", "urn:ietf:params:oauth:grant-type:uma-ticket" },
            { "audience", _audience },
            { "response_mode", "permissions" },
            { "submit_request", "true" }
        };
        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, _keycloakTokenEndpoint)
        {
            Content = new FormUrlEncodedContent(formData)
        };

        // Autorizamos la petición con el Access Token del usuario
        requestMessage.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        // Realizamos la llamada
        var response = await _http.SendAsync(requestMessage);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync();
        var permissions = new List<KeycloakPermission>();

        var doc = JsonDocument.Parse(responseJson);
        var root = doc.RootElement;

        // Si la raíz es un array, es porque response_mode=permissions devolvió los permisos directamente
        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var perm in root.EnumerateArray())
            {
                var resourceName = perm.GetProperty("rsname").GetString();
                var scopesList = new List<string>();

                if (perm.TryGetProperty("scopes", out var scopesProp))
                {
                    foreach (var scopeEl in scopesProp.EnumerateArray())
                    {
                        var scopeStr = scopeEl.GetString();
                        if (!string.IsNullOrEmpty(scopeStr))
                            scopesList.Add(scopeStr);
                    }
                }

                permissions.Add(new KeycloakPermission
                {
                    ResourceName = resourceName ?? string.Empty,
                    Scopes = scopesList
                });
            }
        }
        else if (root.ValueKind == JsonValueKind.Object)
        {
            // compatibilidad con respuesta antigua
            if (root.TryGetProperty("authorization", out var authorizationProp))
            {
                if (authorizationProp.TryGetProperty("permissions", out var permsProp))
                {
                    foreach (var perm in permsProp.EnumerateArray())
                    {
                        var resourceName = perm.GetProperty("rsname").GetString();
                        var scopesList = new List<string>();

                        if (perm.TryGetProperty("scopes", out var scopesProp))
                        {
                            foreach (var scopeEl in scopesProp.EnumerateArray())
                            {
                                var scopeStr = scopeEl.GetString();
                                if (!string.IsNullOrEmpty(scopeStr))
                                    scopesList.Add(scopeStr);
                            }
                        }

                        permissions.Add(new KeycloakPermission
                        {
                            ResourceName = resourceName ?? string.Empty,
                            Scopes = scopesList
                        });
                    }
                }
            }
        }

        return permissions;
    }
}

/// <summary>
/// Un modelo simple para representar los permisos devueltos por Keycloak.
/// </summary>
public class KeycloakPermission
{
    public string ResourceName { get; set; } = string.Empty;
    public List<string> Scopes { get; set; } = new List<string>();
}
