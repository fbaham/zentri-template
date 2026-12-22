using System.Net;
using System.Net.Http.Json;
using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;
using ZentriRad.WebUI.Client;
using ZentriRad.WebUI.Client.Authentication;
using ZentriRad.WebUI.Client.Authorization;

namespace ZentriRad.WebUI.Tests;

internal sealed class TestToken : IAccessTokenProviderAdapter
{
    public Task<string?> GetAccessTokenAsync() => Task.FromResult<string?>("test-token");
}

/// <summary>Transporte HTTP falso: registra las rutas pedidas y responde con el delegado configurado.</summary>
internal sealed class TestTransport : HttpMessageHandler
{
    public List<string> Paths { get; } = [];
    public Func<HttpRequestMessage, Task<HttpResponseMessage>> Respond { get; set; } = _ => Task.FromResult(Json(new { }));

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Paths.Add(request.RequestUri!.AbsolutePath);
        return Respond(request);
    }

    public static HttpResponseMessage Json<T>(T value, HttpStatusCode status = HttpStatusCode.OK)
        => new(status) { Content = JsonContent.Create(value) };
}

/// <summary>Doble manual en memoria de <see cref="IZentriRadApiClient"/>; registra cada llamada.</summary>
internal sealed class FakeApiClient : IZentriRadApiClient
{
    private int _nextId = 100;

    public List<TodoListDto> Lists { get; } = [];
    public List<string> Calls { get; } = [];
    public List<(int ListId, int ItemId, bool IsCompleted)> CompletedCalls { get; } = [];
    public Func<Task>? OnSetCompleted { get; set; }
    public Func<int, Task<TodoListDto>>? OnGetList { get; set; }

    public Task<ICollection<TodoListSummaryDto>> GetTodoListsAsync(CancellationToken cancellationToken = default)
    {
        Calls.Add(nameof(GetTodoListsAsync));
        ICollection<TodoListSummaryDto> result = Lists.Select(list => new TodoListSummaryDto
        {
            Id = list.Id,
            Title = list.Title,
            TotalItems = list.Items.Count,
            CompletedItems = list.Items.Count(item => item.IsCompleted)
        }).ToList();
        return Task.FromResult(result);
    }

    public Task<int> CreateTodoListAsync(CreateTodoListRequest request, CancellationToken cancellationToken = default)
    {
        Calls.Add(nameof(CreateTodoListAsync));
        var id = _nextId++;
        Lists.Add(new TodoListDto { Id = id, Title = request.Title, Items = [] });
        return Task.FromResult(id);
    }

    public Task<TodoListDto> GetTodoListAsync(int id, CancellationToken cancellationToken = default)
    {
        Calls.Add(nameof(GetTodoListAsync));
        if (OnGetList is not null) return OnGetList(id);
        return Task.FromResult(Lists.Single(list => list.Id == id));
    }

    public Task RenameTodoListAsync(int id, RenameTodoListRequest request, CancellationToken cancellationToken = default)
    {
        Calls.Add(nameof(RenameTodoListAsync));
        Lists.Single(list => list.Id == id).Title = request.Title;
        return Task.CompletedTask;
    }

    public Task DeleteTodoListAsync(int id, CancellationToken cancellationToken = default)
    {
        Calls.Add(nameof(DeleteTodoListAsync));
        Lists.RemoveAll(list => list.Id == id);
        return Task.CompletedTask;
    }

    public Task<int> AddTodoItemAsync(int id, AddTodoItemRequest request, CancellationToken cancellationToken = default)
    {
        Calls.Add(nameof(AddTodoItemAsync));
        var itemId = _nextId++;
        Lists.Single(list => list.Id == id).Items.Add(new TodoItemDto { Id = itemId, Title = request.Title });
        return Task.FromResult(itemId);
    }

    public async Task SetTodoItemCompletedAsync(int id, int itemId, SetTodoItemCompletedRequest request, CancellationToken cancellationToken = default)
    {
        Calls.Add(nameof(SetTodoItemCompletedAsync));
        CompletedCalls.Add((id, itemId, request.IsCompleted));
        if (OnSetCompleted is not null) await OnSetCompleted();
        Lists.Single(list => list.Id == id).Items.Single(item => item.Id == itemId).IsCompleted = request.IsCompleted;
    }

    public Task DeleteTodoItemAsync(int id, int itemId, CancellationToken cancellationToken = default)
    {
        Calls.Add(nameof(DeleteTodoItemAsync));
        Lists.Single(list => list.Id == id).Items.Remove(Lists.Single(list => list.Id == id).Items.Single(item => item.Id == itemId));
        return Task.CompletedTask;
    }
}

/// <summary>
/// Fixture bUnit compartido: usuario autenticado, UMA falso con permisos configurables sobre
/// <c>todo-lists</c> y cliente de API en memoria.
/// </summary>
internal sealed class UiFixture : IDisposable
{
    public BunitContext Context { get; } = new();
    public TestTransport Uma { get; } = new();
    public FakeApiClient Api { get; } = new();
    public PermissionState Permissions { get; }

    /// <param name="scopes">Scopes de <c>todo-lists</c> separados por coma: "read", "read,write" o "" (ninguno).</param>
    public UiFixture(string scopes = "read,write")
    {
        Context.AddAuthorization().SetAuthorized("usuario-prueba");
        Context.JSInterop.Mode = JSRuntimeMode.Loose;
        Context.Services.AddFluentUIComponents();
        Uma.Respond = _ => Task.FromResult(TestTransport.Json(
            new[] { new { rsname = "todo-lists", scopes = scopes.Split(',', StringSplitOptions.RemoveEmptyEntries) } }));

        var umaClient = new HttpClient(Uma) { BaseAddress = new Uri("https://identity.test") };
        var uma = new KeycloakUmaService(umaClient, new TestToken(), "zentri-rad", "zentrirad-api");
        Context.Services.AddSingleton(uma);
        Context.Services.AddSingleton(sp => new PermissionState(uma, sp.GetRequiredService<AuthenticationStateProvider>()));
        Context.Services.AddSingleton<IZentriRadApiClient>(Api);
        Permissions = Context.Services.GetRequiredService<PermissionState>();
    }

    public static TodoListDto List(int id, string title, params (int Id, string Title, bool Done)[] items) => new()
    {
        Id = id,
        Title = title,
        Items = items.Select(item => new TodoItemDto { Id = item.Id, Title = item.Title, IsCompleted = item.Done }).ToList()
    };

    public void Dispose()
    {
        Permissions.Dispose();
        Context.Dispose();
    }
}
