namespace ZentriRad.Api.Infrastructure;

/// <summary>
/// Base de los grupos de endpoints. La ruta del grupo sale del nombre de la clase
/// (ver <see cref="WebApplicationExtensions.MapGroup(WebApplication, EndpointGroupBase)"/>).
/// </summary>
public abstract class EndpointGroupBase
{
    public abstract void Map(WebApplication app);
}
