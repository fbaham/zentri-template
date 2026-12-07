using ZentriRad.Application.Common.Exceptions;
using ZentriRad.Application.Common.Validation;
using ZentriRad.Application.Features.TodoLists.Dtos;

namespace ZentriRad.Application.Features.TodoLists.Services;

public partial class TodoListService
{
    public async Task<int> AddItemAsync(int listId, AddTodoItemRequest request, CancellationToken cancellationToken = default)
    {
        await addItemValidator.ValidateRequestAsync(request, cancellationToken);

        var list = await FindListAsync(listId, cancellationToken);
        var item = new TodoItem { TodoListId = list.Id, Title = request.Title.Trim() };
        context.TodoItems.Add(item);
        await context.SaveChangesAsync(cancellationToken);
        return item.Id;
    }

    public async Task SetItemCompletedAsync(int listId, int itemId, SetTodoItemCompletedRequest request, CancellationToken cancellationToken = default)
    {
        var item = await FindItemAsync(listId, itemId, cancellationToken);
        if (request.IsCompleted)
        {
            if (!item.IsCompleted)
            {
                item.IsCompleted = true;
                item.CompletedAt = timeProvider.GetUtcNow();
            }
        }
        else
        {
            item.IsCompleted = false;
            item.CompletedAt = null;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteItemAsync(int listId, int itemId, CancellationToken cancellationToken = default)
    {
        var item = await FindItemAsync(listId, itemId, cancellationToken);
        context.TodoItems.Remove(item);
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<TodoItem> FindItemAsync(int listId, int itemId, CancellationToken cancellationToken)
    {
        var ownerId = OwnerId;
        if (!await OwnedLists(ownerId).AnyAsync(x => x.Id == listId, cancellationToken))
        {
            throw new NotFoundException(nameof(TodoList), listId);
        }

        return await context.TodoItems.FirstOrDefaultAsync(x => x.Id == itemId && x.TodoListId == listId, cancellationToken)
            ?? throw new NotFoundException(nameof(TodoItem), itemId);
    }
}
