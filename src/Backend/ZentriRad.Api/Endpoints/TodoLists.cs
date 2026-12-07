using ZentriRad.Application.Common.Interfaces;
using ZentriRad.Application.Features.TodoLists.Dtos;

namespace ZentriRad.Api.Endpoints;

public class TodoLists : EndpointGroupBase
{
    public override void Map(WebApplication app)
    {
        var group = app.MapGroup(this);

        group.MapGet(GetTodoListsAsync).RequireProtectedResource("todo-lists", "read");
        group.MapGet(GetTodoListAsync, "{id}").RequireProtectedResource("todo-lists", "read");
        group.MapPost(CreateTodoListAsync).RequireProtectedResource("todo-lists", "write");
        group.MapPut(RenameTodoListAsync, "{id}").RequireProtectedResource("todo-lists", "write");
        group.MapDelete(DeleteTodoListAsync, "{id}").RequireProtectedResource("todo-lists", "write");
        group.MapPost(AddTodoItemAsync, "{id}/items").RequireProtectedResource("todo-lists", "write");
        group.MapPut(SetTodoItemCompletedAsync, "{id}/items/{itemId}/completed").RequireProtectedResource("todo-lists", "write");
        group.MapDelete(DeleteTodoItemAsync, "{id}/items/{itemId}").RequireProtectedResource("todo-lists", "write");
    }

    /// <summary>Lista los listados de tareas del usuario actual.</summary>
    /// <remarks>Devuelve solo los listados propios, con el total de ítems y cuántos están completados. Permiso requerido: `todo-lists:read`.</remarks>
    private static Task<List<TodoListSummaryDto>> GetTodoListsAsync(ITodoListService service, CancellationToken cancellationToken) => service.GetListsAsync(cancellationToken);

    /// <summary>Obtiene un listado de tareas con sus ítems.</summary>
    /// <remarks>Responde 404 si el listado no existe o pertenece a otro usuario. Permiso requerido: `todo-lists:read`.</remarks>
    private static Task<TodoListDto> GetTodoListAsync(int id, ITodoListService service, CancellationToken cancellationToken) => service.GetListAsync(id, cancellationToken);

    /// <summary>Crea un listado de tareas.</summary>
    /// <remarks>El listado queda a nombre del usuario actual y devuelve su id. El título es obligatorio y tiene un máximo de 200 caracteres; si no se cumple responde 400. Permiso requerido: `todo-lists:write`.</remarks>
    private static Task<int> CreateTodoListAsync(CreateTodoListRequest request, ITodoListService service, CancellationToken cancellationToken) => service.CreateListAsync(request, cancellationToken);

    /// <summary>Renombra un listado de tareas.</summary>
    /// <remarks>El título es obligatorio y tiene un máximo de 200 caracteres; si no se cumple responde 400. Responde 404 si el listado no existe o pertenece a otro usuario. Permiso requerido: `todo-lists:write`.</remarks>
    private static Task RenameTodoListAsync(int id, RenameTodoListRequest request, ITodoListService service, CancellationToken cancellationToken) => service.RenameListAsync(id, request, cancellationToken);

    /// <summary>Elimina un listado de tareas.</summary>
    /// <remarks>Elimina también todos sus ítems. Responde 404 si el listado no existe o pertenece a otro usuario. Permiso requerido: `todo-lists:write`.</remarks>
    private static Task DeleteTodoListAsync(int id, ITodoListService service, CancellationToken cancellationToken) => service.DeleteListAsync(id, cancellationToken);

    /// <summary>Agrega un ítem a un listado de tareas.</summary>
    /// <remarks>El ítem se crea pendiente y se devuelve su id. El título es obligatorio y tiene un máximo de 300 caracteres; si no se cumple responde 400. Responde 404 si el listado no existe o pertenece a otro usuario. Permiso requerido: `todo-lists:write`.</remarks>
    private static Task<int> AddTodoItemAsync(int id, AddTodoItemRequest request, ITodoListService service, CancellationToken cancellationToken) => service.AddItemAsync(id, request, cancellationToken);

    /// <summary>Marca un ítem como completado o pendiente.</summary>
    /// <remarks>Con `isCompleted` verdadero registra la fecha de término; con falso la limpia. Responde 404 si el listado o el ítem no existen, o si el listado pertenece a otro usuario. Permiso requerido: `todo-lists:write`.</remarks>
    private static Task SetTodoItemCompletedAsync(int id, int itemId, SetTodoItemCompletedRequest request, ITodoListService service, CancellationToken cancellationToken) => service.SetItemCompletedAsync(id, itemId, request, cancellationToken);

    /// <summary>Elimina un ítem de un listado de tareas.</summary>
    /// <remarks>Responde 404 si el listado o el ítem no existen, o si el listado pertenece a otro usuario. Permiso requerido: `todo-lists:write`.</remarks>
    private static Task DeleteTodoItemAsync(int id, int itemId, ITodoListService service, CancellationToken cancellationToken) => service.DeleteItemAsync(id, itemId, cancellationToken);
}
