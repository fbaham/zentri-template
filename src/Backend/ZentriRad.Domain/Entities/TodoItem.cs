using ZentriRad.Domain.Common;

namespace ZentriRad.Domain.Entities;

/// <summary>Tarea individual dentro de una lista.</summary>
public class TodoItem : BaseAuditableEntity
{
    public int TodoListId { get; set; }

    public TodoList? TodoList { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool IsCompleted { get; set; }

    /// <summary>Fecha en que se completó la tarea; nula si sigue pendiente.</summary>
    public DateTimeOffset? CompletedAt { get; set; }
}
