using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace ZentriRad.Api.Infrastructure;

public static class IEndpointRouteBuilderExtensions
{
    public static RouteHandlerBuilder MapGet(this IEndpointRouteBuilder builder, Delegate handler, [StringSyntax("Route")] string pattern = "")
    {
        return builder.MapGet(pattern, handler)
            .WithName(NameOf(handler));
    }

    public static RouteHandlerBuilder MapPost(this IEndpointRouteBuilder builder, Delegate handler, [StringSyntax("Route")] string pattern = "")
    {
        return builder.MapPost(pattern, handler)
            .WithName(NameOf(handler));
    }

    public static RouteHandlerBuilder MapPut(this IEndpointRouteBuilder builder, Delegate handler, [StringSyntax("Route")] string pattern)
    {
        return builder.MapPut(pattern, handler)
            .WithName(NameOf(handler));
    }

    public static RouteHandlerBuilder MapDelete(this IEndpointRouteBuilder builder, Delegate handler, [StringSyntax("Route")] string pattern)
    {
        return builder.MapDelete(pattern, handler)
            .WithName(NameOf(handler));
    }

    // El nombre del método es el operationId de OpenAPI: una lambda o función local generaría un nombre inestable.
    private static string NameOf(Delegate handler)
    {
        var method = handler.Method;
        if (method.Name.Contains('<') || method.IsDefined(typeof(CompilerGeneratedAttribute), false))
        {
            throw new ArgumentException(
                "El handler debe ser un método con nombre, no una lambda ni una función local.", nameof(handler));
        }

        return method.Name;
    }
}
