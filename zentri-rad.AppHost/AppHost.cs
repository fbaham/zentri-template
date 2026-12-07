using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var keycloakBaseUrl = builder.Configuration["ExternalServices:Keycloak:BaseUrl"]
    ?? throw new InvalidOperationException(
        "Configura ExternalServices:Keycloak:BaseUrl en la configuración del AppHost.");

var keycloakRealm = builder.Configuration["ExternalServices:Keycloak:Realm"] ?? "zentri-rad";
var keycloakAuthority = $"{keycloakBaseUrl.TrimEnd('/')}/realms/{keycloakRealm}";

var connectionString = builder.Configuration.GetConnectionString("ZentriRadDb")
    ?? throw new InvalidOperationException(
        "Configura ConnectionStrings:ZentriRadDb en los user secrets del AppHost.");

var api = builder.AddDotnetProject("zentrirad-api", "../src/Backend/ZentriRad.Api/ZentriRad.Api.csproj")
    .WithEnvironment("ConnectionStrings__ZentriRadDb", connectionString)
    .WithEnvironment("Keycloak__auth-server-url", keycloakBaseUrl)
    .WithEnvironment("Keycloak__realm", keycloakRealm)
    .WithEnvironment("Keycloak__resource", "zentrirad-api");

var webUi = builder.AddDotnetProject("zentrirad-webui", "../src/Frontend/ZentriRad.WebUI/ZentriRad.WebUI/ZentriRad.WebUI.csproj")
    .WithEnvironment("Client__ApiBaseUrl", api.GetEndpoint("https"))
    .WithEnvironment("Client__Authority", keycloakAuthority)
    .WaitFor(api);

// CORS: la API solo acepta los orígenes del navegador de la WebUI (https y http).
var allowedOrigins = new ReferenceExpressionBuilder();
allowedOrigins.Append($"{webUi.GetEndpoint("https")};{webUi.GetEndpoint("http")}");

api.WithEnvironment("Cors__AllowedOrigins", allowedOrigins.Build());

builder.Build().Run();

