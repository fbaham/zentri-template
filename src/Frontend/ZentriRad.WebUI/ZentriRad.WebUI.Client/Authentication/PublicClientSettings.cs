namespace ZentriRad.WebUI.Client.Authentication;

/// <summary>
/// Configuración pública del cliente WASM. Es una allowlist: solo estos campos viajan por /client-settings.
/// </summary>
public sealed class PublicClientSettings
{
    public string ApiBaseUrl { get; set; } = "";
    public string Authority { get; set; } = "";
    public string ClientId { get; set; } = "zentrirad-webui";
    public string Realm { get; set; } = "zentri-rad";
    // Sin valores por defecto: el binder de configuración agrega a los arreglos existentes y duplicaría los scopes.
    public string[] Scopes { get; set; } = [];
    public string ApiAudience { get; set; } = "zentrirad-api";

    public void Validate()
    {
        ValidateUrl(ApiBaseUrl, nameof(ApiBaseUrl));
        ValidateUrl(Authority, nameof(Authority));

        if (string.IsNullOrWhiteSpace(ClientId))
        {
            throw new InvalidOperationException("Client:ClientId es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(Realm))
        {
            throw new InvalidOperationException("Client:Realm es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(ApiAudience))
        {
            throw new InvalidOperationException("Client:ApiAudience es obligatorio.");
        }

        if (Scopes is null || !Scopes.Contains("openid", StringComparer.Ordinal))
        {
            throw new InvalidOperationException("Client:Scopes debe incluir 'openid'.");
        }
    }

    private static void ValidateUrl(string value, string name)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException($"Client:{name} debe ser una URL absoluta.");
        }

        if (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
        {
            throw new InvalidOperationException($"Client:{name} debe usar https (http solo en loopback).");
        }
    }
}
