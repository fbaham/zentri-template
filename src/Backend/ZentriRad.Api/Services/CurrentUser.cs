using System.Security.Claims;
using ZentriRad.Application.Common.Interfaces;

namespace ZentriRad.Api.Services;

/// <summary>Usuario autenticado de la solicitud actual, tomado del token de Keycloak.</summary>
public class CurrentUser : IUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    // El handler JWT mapea "sub" a NameIdentifier; se acepta también el claim sin mapear.
    public string? Id
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            return user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? user?.FindFirstValue("sub");
        }
    }
}
