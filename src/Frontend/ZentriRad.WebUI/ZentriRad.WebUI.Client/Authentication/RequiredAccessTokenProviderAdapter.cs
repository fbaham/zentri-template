using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

namespace ZentriRad.WebUI.Client.Authentication;

// An expired session must not be cached as an authenticated user with no permissions.
public sealed class RequiredAccessTokenProviderAdapter(IAccessTokenProvider provider, NavigationManager navigation)
    : IAccessTokenProviderAdapter
{
    public async Task<string?> GetAccessTokenAsync()
    {
        var result = await provider.RequestAccessToken();
        return result.TryGetToken(out var token)
            ? token.Value
            : throw new AccessTokenNotAvailableException(navigation, result, []);
    }
}
