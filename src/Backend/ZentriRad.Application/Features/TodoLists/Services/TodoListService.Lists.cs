using ZentriRad.Application.Common.Exceptions;
using ZentriRad.Application.Common.Validation;
using ZentriRad.Application.Features.TodoLists.Dtos;

namespace ZentriRad.Application.Features.TodoLists.Services;

public partial class TodoListService
{
    public async Task<List<TodoListSummaryDto>> GetListsAsync(CancellationToken cancellationToken = default)
    {
        var ownerId = OwnerId;
        return await OwnedLists(ownerId)
            .AsNoTracking()
            .OrderBy(x => x.Title)
            .ThenBy(x => x.Id)
            .Select(x => new TodoListSummaryDto
            {
                Id = x.Id,
                Title = x.Title,
                TotalItems = x.Items.Count,
                CompletedItems = x.Items.Count(i => i.IsCompleted),
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<TodoListDto> GetListAsync(int id, CancellationToken cancellationToken = default)
    {
        var ownerId = OwnerId;
        return await OwnedLists(ownerId)
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new TodoListDto
            {
                Id = x.Id,
                Title = x.Title,
                Items = x.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new TodoItemDto
                    {
                        Id = i.Id,
                        Title = i.Title,
                        IsCompleted = i.IsCompleted,
                        CompletedAt = i.CompletedAt,
                    })
                    .ToList(),
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(TodoList), id);
    }

    public async Task<int> CreateListAsync(CreateTodoListRequest request, CancellationToken cancellationToken = default)
    {
        var ownerId = OwnerId;
        await createListValidator.ValidateRequestAsync(request, cancellationToken);

        var entity = new TodoList { Title = request.Title.Trim(), OwnerId = ownerId };
        context.TodoLists.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task RenameListAsync(int id, RenameTodoListRequest request, CancellationToken cancellationToken = default)
    {
        await renameListValidator.ValidateRequestAsync(request, cancellationToken);

        var entity = await FindListAsync(id, cancellationToken);
        entity.Title = request.Title.Trim();
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteListAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await FindListAsync(id, cancellationToken);
        context.TodoLists.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }
}
