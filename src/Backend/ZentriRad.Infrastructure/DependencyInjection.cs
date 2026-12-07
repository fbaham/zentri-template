using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ZentriRad.Infrastructure.Data;
using ZentriRad.Infrastructure.Data.Interceptors;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.Services.Configure<DatabaseInitializationOptions>(
            options =>
            {
                // Lectura manual para no depender del paquete de binding de configuración.
                var value = builder.Configuration[$"{DatabaseInitializationOptions.SectionName}:{nameof(DatabaseInitializationOptions.ApplyMigrations)}"];
                if (bool.TryParse(value, out var applyMigrations))
                {
                    options.ApplyMigrations = applyMigrations;
                }
            });
        builder.Services.AddOptions<DatabaseInitializationOptions>().PostConfigure(options =>
        {
            // Por defecto, solo se migra automáticamente en Development.
            options.ApplyMigrations ??= builder.Environment.IsDevelopment();
        });
        builder.Services.AddScoped<ApplicationDbContextInitialiser>();

        builder.Services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();

        builder.Services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            // Se resuelve de forma diferida: NSwag puede arrancar la API sin Aspire ni base de datos.
            var connectionString = builder.Configuration.GetConnectionString("ZentriRadDb");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "No se encontró la cadena de conexión 'ZentriRadDb'. Inicia la aplicación mediante AppHost o configura ConnectionStrings:ZentriRadDb.");
            }

            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
            options.UseNpgsql(connectionString);
        });

        builder.Services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());
        builder.Services.AddSingleton(TimeProvider.System);
    }
}
