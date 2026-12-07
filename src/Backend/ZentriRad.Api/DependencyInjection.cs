using Keycloak.AuthServices.Authentication;
using NSwag;
using NSwag.Generation.Processors.Security;
using ZentriRad.Api.Infrastructure;
using ZentriRad.Api.Services;
using ZentriRad.Application.Common.Interfaces;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddApi(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<IUser, CurrentUser>();

        builder.Services.AddHttpContextAccessor();

        builder.Services.AddExceptionHandler<CustomExceptionHandler>();
        builder.Services.AddProblemDetails();

        // La validación de modelo la hacen los servicios (FluentValidation), no el filtro de MVC.
        builder.Services.Configure<ApiBehaviorOptions>(options =>
            options.SuppressModelStateInvalidFilter = true);

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddOpenApiDocument((configure, sp) =>
        {
            configure.Title = "ZENTRI RAD API";

            configure.AddSecurity("JWT", Enumerable.Empty<string>(), new OpenApiSecurityScheme
            {
                Type = OpenApiSecuritySchemeType.ApiKey,
                Name = "Authorization",
                In = OpenApiSecurityApiKeyLocation.Header,
                Description = "Escribe en el cuadro: Bearer {tu token de acceso de Keycloak}."
            });

            configure.OperationProcessors.Add(new AspNetCoreOperationSecurityScopeProcessor("JWT"));
        });

        builder.Services.AddCors(options =>
        {
            options.AddPolicy(name: ApiConstants.CorsPolicyName,
                policy =>
                {
                    // Solo los sitios de Cors:AllowedOrigins (separados por ';'). Sin AllowCredentials: la API usa Bearer.
                    // La generación de OpenAPI al compilar arranca el host sin configuración: ningún origen permitido.
                    policy.WithOrigins(builder.Configuration.GetValue<bool>("NSwag:GenerateDocument")
                               ? []
                               : ReadAllowedOrigins(builder.Configuration))
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
        });
    }

    public static IServiceCollection AddKeycloakSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddKeycloakWebApiAuthentication(configuration);

        services
            .AddAuthorization()
            .AddKeycloakAuthorization()
            .AddAuthorizationServer(configuration);

        return services;
    }

    private static string[] ReadAllowedOrigins(IConfiguration configuration)
    {
        var section = configuration.GetSection("Cors:AllowedOrigins");

        // Una variable de entorno entrega una sola cadena separada por ';'; appsettings puede entregar un arreglo.
        var values = section.Value is { } joined
            ? joined.Split(';')
            : section.GetChildren().Select(child => child.Value);

        return values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!.Trim().TrimEnd('/'))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }
}
