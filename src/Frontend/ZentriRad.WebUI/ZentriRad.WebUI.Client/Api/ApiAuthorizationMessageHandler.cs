using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using ZentriRad.WebUI.Client.Authentication;

namespace ZentriRad.WebUI.Client.Api;

public sealed class ApiAuthorizationMessageHandler : AuthorizationMessageHandler
{
    private readonly NavigationManager _navigation;
    public ApiAuthorizationMessageHandler(IAccessTokenProvider provider, NavigationManager navigation, PublicClientSettings settings)
        : base(provider, navigation)
    {
        _navigation = navigation;
        ConfigureHandler(authorizedUrls: [settings.ApiBaseUrl], scopes: settings.Scopes);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized &&
            !_navigation.ToBaseRelativePath(_navigation.Uri).StartsWith("authentication/", StringComparison.OrdinalIgnoreCase))
        {
            var options = new InteractiveRequestOptions { Interaction = InteractionType.SignIn, ReturnUrl = _navigation.Uri };
            options.TryAddAdditionalParameter("prompt", "login");
            _navigation.NavigateToLogin("authentication/login", options);
        }
        return response;
    }
}
