using ZentriRad.Application.Common.Exceptions;
using ZentriRad.Application.Common.Validation;
using ZentriRad.Application.Features.TodoLists.Dtos;

namespace ZentriRad.Application.Features.TodoLists.Services;

public partial class TodoListService(
    IApplicationDbContext context,
    IUser user,
    TimeProvider timeProvider,
    IValidator<CreateTodoListRequest> createListValidator,
    IValidator<RenameTodoListRequest> renameListValidator,
    IValidator<AddTodoItemRequest> addItemValidator) : ITodoListService
{
    private string OwnerId => string.IsNullOrWhiteSpace(user.Id)
        ? throw new ForbiddenAccessException()
        : user.Id;

    private IQueryable<TodoList> OwnedLists(string ownerId)
        => context.TodoLists.Where(x => x.OwnerId == ownerId);

    private async Task<TodoList> FindListAsync(int id, CancellationToken cancellationToken)
    {
        var ownerId = OwnerId;
        return await OwnedLists(ownerId).FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(TodoList), id);
    }
}
