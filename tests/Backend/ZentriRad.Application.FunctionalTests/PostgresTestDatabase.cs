using Npgsql;
using Respawn;
using Testcontainers.PostgreSql;
using ZentriRad.Infrastructure.Data;

namespace ZentriRad.Application.FunctionalTests;

/// <summary>PostgreSQL desechable en Testcontainers; nunca las bases de desarrollo.</summary>
public sealed class PostgresTestDatabase
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17.4")
        .WithDatabase("zentrirad_tests")
        .WithAutoRemove(true)
        .Build();

    private NpgsqlConnection _connection = null!;
    private Respawner _respawner = null!;

    public string ConnectionString { get; private set; } = null!;

    public async Task InitialiseAsync()
    {
        await _container.StartAsync();
        ConnectionString = _container.GetConnectionString();
        _connection = new NpgsqlConnection(ConnectionString);
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(ConnectionString).Options;
        await using (var context = new ApplicationDbContext(options))
        {
            await context.Database.MigrateAsync();
        }

        _respawner = await Respawner.CreateAsync(_connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"],
            TablesToIgnore = ["__EFMigrationsHistory"]
        });
    }

    public Task ResetAsync() => _respawner.ResetAsync(_connection);

    public async Task DisposeAsync()
    {
        await _connection.DisposeAsync();
        await _container.DisposeAsync();
    }
}
