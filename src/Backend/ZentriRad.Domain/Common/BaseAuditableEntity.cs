namespace ZentriRad.Domain.Common;

/// <summary>Entidad base con datos de auditoría de creación y modificación.</summary>
public abstract class BaseAuditableEntity : BaseEntity
{
    public DateTimeOffset Created { get; set; }

    public string? CreatedBy { get; set; }

    public DateTimeOffset LastModified { get; set; }

    public string? LastModifiedBy { get; set; }
}
