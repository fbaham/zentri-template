using ZentriRad.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddApplication();
builder.AddInfrastructure();
builder.AddApi();
builder.Services.AddKeycloakSecurity(builder.Configuration);

var app = builder.Build();

// Migraciones según la sección DatabaseInitialization. La generación de OpenAPI arranca el host sin base de datos.
if (!app.Configuration.GetValue<bool>("NSwag:GenerateDocument"))
{
    await app.InitialiseDatabaseAsync();
}

app.UseCors(ApiConstants.CorsPolicyName);
app.MapDefaultEndpoints();
app.UseHttpsRedirection();

app.UseExceptionHandler(options => { });
app.UseSwaggerUi(settings =>
{
    settings.Path = "/api";
    settings.DocumentPath = "/api/specification.json";
});
app.Map("/", () => Results.Redirect("/api"));

app.UseAuthentication();
app.UseAuthorization();

app.MapEndpoints();

app.Run();

public partial class Program { }
