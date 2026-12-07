namespace ZentriRad.WebUI.Client.Features.TodoLists.Models;

/// <summary>Estado de vista de un ToDo: incluye la marca de llamada en curso.</summary>
public sealed class TodoItemViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public bool IsCompleted { get; set; }
    public bool Busy { get; set; }
}
