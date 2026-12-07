using ZentriRad.Application.Features.TodoLists.Dtos;

namespace ZentriRad.Application.Common.Interfaces;

/// <summary>Operaciones sobre las listas de tareas del usuario autenticado.</summary>
public interface ITodoListService
{
    Task<List<TodoListSummaryDto>> GetListsAsync(CancellationToken cancellationToken = default);

    Task<TodoListDto> GetListAsync(int id, CancellationToken cancellationToken = default);

    Task<int> CreateListAsync(CreateTodoListRequest request, CancellationToken cancellationToken = default);

    Task RenameListAsync(int id, RenameTodoListRequest request, CancellationToken cancellationToken = default);

    Task DeleteListAsync(int id, CancellationToken cancellationToken = default);

    Task<int> AddItemAsync(int listId, AddTodoItemRequest request, CancellationToken cancellationToken = default);

    Task SetItemCompletedAsync(int listId, int itemId, SetTodoItemCompletedRequest request, CancellationToken cancellationToken = default);

    Task DeleteItemAsync(int listId, int itemId, CancellationToken cancellationToken = default);
}
