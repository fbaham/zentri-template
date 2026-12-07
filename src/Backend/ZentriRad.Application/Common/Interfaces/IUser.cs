namespace ZentriRad.Application.Common.Interfaces;

public interface IUser
{
    /// <summary>Identificador del usuario autenticado (claim sub del token).</summary>
    string? Id { get; }
}
