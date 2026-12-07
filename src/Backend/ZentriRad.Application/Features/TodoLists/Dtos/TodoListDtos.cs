namespace ZentriRad.Application.Features.TodoLists.Dtos;

public class TodoListSummaryDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public int TotalItems { get; set; }

    public int CompletedItems { get; set; }
}

public class TodoListDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public List<TodoItemDto> Items { get; set; } = [];
}

public class TodoItemDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool IsCompleted { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }
}

public class CreateTodoListRequest
{
    public string Title { get; set; } = string.Empty;
}

public class RenameTodoListRequest
{
    public string Title { get; set; } = string.Empty;
}

public class AddTodoItemRequest
{
    public string Title { get; set; } = string.Empty;
}

public class SetTodoItemCompletedRequest
{
    public bool IsCompleted { get; set; }
}
