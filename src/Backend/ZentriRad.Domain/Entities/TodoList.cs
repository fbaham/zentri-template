using ZentriRad.Domain.Common;

namespace ZentriRad.Domain.Entities;

/// <summary>Lista de tareas perteneciente a un usuario.</summary>
public class TodoList : BaseAuditableEntity
{
    public string Title { get; set; } = string.Empty;

    /// <summary>Identificador del usuario propietario (claim sub de Keycloak).</summary>
    public string OwnerId { get; set; } = string.Empty;

    public List<TodoItem> Items { get; set; } = [];
}
