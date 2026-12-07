using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using ZentriRad.Application.Features.TodoLists.Services;
using ZentriRad.Application.Features.TodoLists.Validation;
using ZentriRad.Infrastructure.Data;
using ZentriRad.Infrastructure.Data.Interceptors;

namespace ZentriRad.Application.FunctionalTests;

[SetUpFixture]
public class Testing
{
    public const string UserA = "user-a";
    public const string UserB = "user-b";

    private static PostgresTestDatabase _database = null!;
    private static ServiceProvider _provider = null!;

    /// <summary>Reloj que usan los servicios; cada prueba lo reinicia en <see cref="ResetState"/>.</summary>
    public static ManualTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));

    [OneTimeSetUp]
    public async Task RunBeforeAnyTests()
    {
        _database = new PostgresTestDatabase();
        await _database.InitialiseAsync();

        var services = new ServiceCollection();
        services.AddValidatorsFromAssemblyContaining<CreateTodoListRequestValidator>();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddScoped<TestUser>();
        services.AddScoped<IUser>(sp => sp.GetRequiredService<TestUser>());
        services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();
        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
            options.UseNpgsql(_database.ConnectionString);
        });
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<ITodoListService, TodoListService>();
        _provider = services.BuildServiceProvider();
    }

    [OneTimeTearDown]
    public async Task RunAfterAnyTests()
    {
        await _provider.DisposeAsync();
        await _database.DisposeAsync();
    }

    public static Task ResetState()
    {
        Clock.Now = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
        return _database.ResetAsync();
    }

    /// <summary>Ejecuta la acción con ITodoListService en un scope propio, como el usuario indicado (null o vacío = sin id).</summary>
    public static async Task<TResult> AsUserAsync<TResult>(string? userId, Func<ITodoListService, Task<TResult>> action)
    {
        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<TestUser>().Id = userId;
        return await action(scope.ServiceProvider.GetRequiredService<ITodoListService>());
    }

    public static async Task AsUserAsync(string? userId, Func<ITodoListService, Task> action)
    {
        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<TestUser>().Id = userId;
        await action(scope.ServiceProvider.GetRequiredService<ITodoListService>());
    }

    public static Task<TResult> AsUserAAsync<TResult>(Func<ITodoListService, Task<TResult>> action) => AsUserAsync(UserA, action);

    public static Task AsUserAAsync(Func<ITodoListService, Task> action) => AsUserAsync(UserA, action);

    public static Task<TResult> AsUserBAsync<TResult>(Func<ITodoListService, Task<TResult>> action) => AsUserAsync(UserB, action);

    public static Task AsUserBAsync(Func<ITodoListService, Task> action) => AsUserAsync(UserB, action);

    /// <summary>Cuenta filas de una entidad sin pasar por el servicio (verifica la cascada).</summary>
    public static async Task<int> CountAsync<TEntity>() where TEntity : class
    {
        using var scope = _provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Set<TEntity>().CountAsync();
    }

    private sealed class TestUser : IUser
    {
        public string? Id { get; set; }
    }
}
