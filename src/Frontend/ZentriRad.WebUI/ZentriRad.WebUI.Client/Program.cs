using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.FluentUI.AspNetCore.Components;
using ZentriRad.WebUI.Client;
using ZentriRad.WebUI.Client.Api;
using ZentriRad.WebUI.Client.Authentication;
using ZentriRad.WebUI.Client.Authorization;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

using var configurationClient = new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
var settings = await configurationClient.GetFromJsonAsync<PublicClientSettings>("client-settings")
    ?? throw new InvalidOperationException("No se encontró la configuración pública del sitio.");
settings.Validate();

builder.Services.AddSingleton(settings);
builder.Services.AddFluentUIComponents();
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddOidcAuthentication(options =>
{
    options.ProviderOptions.Authority = settings.Authority;
    options.ProviderOptions.ClientId = settings.ClientId;
    options.ProviderOptions.ResponseType = "code";
    options.ProviderOptions.DefaultScopes.Clear();
    foreach (var scope in settings.Scopes.Distinct(StringComparer.Ordinal))
    {
        options.ProviderOptions.DefaultScopes.Add(scope);
    }

    options.UserOptions.NameClaim = "preferred_username";
    options.UserOptions.RoleClaim = "roles";
});

builder.Services.AddScoped<ApiAuthorizationMessageHandler>();
builder.Services.AddHttpClient("zentrirad-api", client =>
{
    client.BaseAddress = new Uri(settings.ApiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
}).AddHttpMessageHandler<ApiAuthorizationMessageHandler>();
builder.Services.AddScoped<IZentriRadApiClient>(services => new ZentriRadApiClient(settings.ApiBaseUrl,
    services.GetRequiredService<IHttpClientFactory>().CreateClient("zentrirad-api")));

builder.Services.AddHttpClient("keycloak", client => client.BaseAddress = new Uri(settings.Authority));
builder.Services.AddScoped<IAccessTokenProviderAdapter, RequiredAccessTokenProviderAdapter>();
builder.Services.AddScoped(services => new KeycloakUmaService(
    services.GetRequiredService<IHttpClientFactory>().CreateClient("keycloak"),
    services.GetRequiredService<IAccessTokenProviderAdapter>(), settings.Realm, settings.ApiAudience));
builder.Services.AddScoped<PermissionState>();

await builder.Build().RunAsync();
