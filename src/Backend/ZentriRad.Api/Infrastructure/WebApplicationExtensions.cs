using System.Reflection;

namespace ZentriRad.Api.Infrastructure;

public static class WebApplicationExtensions
{
    /// <summary>Crea el grupo con la ruta <c>/api/{NombreDeLaClase}</c>.</summary>
    public static RouteGroupBuilder MapGroup(this WebApplication app, EndpointGroupBase group)
    {
        var groupName = group.GetType().Name;

        return app
            .MapGroup($"/api/{groupName}")
            .WithGroupName(groupName)
            .WithTags(groupName);
    }

    /// <summary>Descubre por reflexión todos los grupos derivados de <see cref="EndpointGroupBase"/>.</summary>
    public static WebApplication MapEndpoints(this WebApplication app)
    {
        var endpointGroupType = typeof(EndpointGroupBase);

        var endpointGroupTypes = Assembly.GetExecutingAssembly().GetExportedTypes()
            .Where(t => !t.IsAbstract && t.IsSubclassOf(endpointGroupType));

        foreach (var type in endpointGroupTypes)
        {
            if (Activator.CreateInstance(type) is EndpointGroupBase instance)
            {
                instance.Map(app);
            }
        }

        return app;
    }
}
