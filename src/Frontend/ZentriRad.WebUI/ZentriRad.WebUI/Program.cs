using ZentriRad.WebUI.Client.Authentication;
using ZentriRad.WebUI.Components;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddAuthorization();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();
app.UseAuthorization();

app.MapStaticAssets();

// Allowlist: solo PublicClientSettings llega al WASM; nunca se serializa IConfiguration.
app.MapGet("/client-settings", (IConfiguration configuration, HttpContext context) =>
{
    var settings = configuration.GetSection("Client").Get<PublicClientSettings>() ?? new PublicClientSettings();

    try
    {
        settings.Validate();
    }
    catch (InvalidOperationException ex)
    {
        context.Response.Headers.CacheControl = "no-store";
        return Results.Problem(
            title: "Configuración pública del cliente inválida.",
            detail: ex.Message,
            statusCode: StatusCodes.Status500InternalServerError);
    }

    context.Response.Headers.CacheControl = "no-store";
    return Results.Json(new PublicClientSettings
    {
        ApiBaseUrl = settings.ApiBaseUrl,
        Authority = settings.Authority,
        ClientId = settings.ClientId,
        Realm = settings.Realm,
        Scopes = settings.Scopes,
        ApiAudience = settings.ApiAudience
    });
}).AllowAnonymous();

app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(ZentriRad.WebUI.Client._Imports).Assembly)
    .AllowAnonymous();

app.Run();
