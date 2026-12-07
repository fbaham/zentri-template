using Microsoft.EntityFrameworkCore.Design;

namespace ZentriRad.Infrastructure.Data;

/// <summary>
/// Fábrica SOLO de diseño para <c>dotnet ef</c>. No se usa en ejecución.
/// Usa la variable ConnectionStrings__ZentriRadDb si existe; si no, una cadena sin contraseña
/// (suficiente para generar migraciones, que no se conectan a la base de datos).
/// </summary>
public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ZentriRadDb");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Host=localhost;Port=15432;Database=zentrirad;Username=zentrirad";
        }

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }
}
