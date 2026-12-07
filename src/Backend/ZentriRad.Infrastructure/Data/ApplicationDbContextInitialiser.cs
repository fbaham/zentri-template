using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ZentriRad.Infrastructure.Data;

public static class InitialiserExtensions
{
    /// <summary>
    /// Inicializa la base de datos (aplica migraciones) según <see cref="DatabaseInitializationOptions"/>.
    /// </summary>
    public static async Task InitialiseDatabaseAsync(this IHost app)
    {
        using var scope = app.Services.CreateScope();

        var initialiser = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitialiser>();
        await initialiser.InitialiseAsync();
    }
}

public class ApplicationDbContextInitialiser
{
    private readonly ILogger<ApplicationDbContextInitialiser> _logger;
    private readonly ApplicationDbContext _context;
    private readonly DatabaseInitializationOptions _options;

    public ApplicationDbContextInitialiser(
        ILogger<ApplicationDbContextInitialiser> logger,
        ApplicationDbContext context,
        IOptions<DatabaseInitializationOptions> options)
    {
        _logger = logger;
        _context = context;
        _options = options.Value;
    }

    public async Task InitialiseAsync(CancellationToken cancellationToken = default)
    {
        if (_options.ApplyMigrations != true)
        {
            _logger.LogInformation("Migraciones automáticas deshabilitadas ({Section}:ApplyMigrations).",
                DatabaseInitializationOptions.SectionName);
            return;
        }

        try
        {
            await _context.Database.MigrateAsync(cancellationToken);
            _logger.LogInformation("Migraciones de la base de datos aplicadas.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ocurrió un error al aplicar las migraciones de la base de datos.");
            throw;
        }
    }
}
