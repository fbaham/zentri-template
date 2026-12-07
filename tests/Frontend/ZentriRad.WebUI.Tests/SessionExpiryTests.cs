using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.DependencyInjection;
using ZentriRad.WebUI.Client.Api;
using ZentriRad.WebUI.Client.Authentication;
using ZentriRad.WebUI.Client.Authorization;

namespace ZentriRad.WebUI.Tests;

public class SessionExpiryTests
{
    [Test]
    public async Task ShouldNotCacheExpiredSessionAsAnEmptyPermissionSet()
    {
        using var context = new BunitContext();
        context.AddAuthorization().SetAuthorized("usuario-prueba");
        var adapter = new RequiredAccessTokenProviderAdapter(new ExpiredTokenProvider(), context.Services.GetRequiredService<NavigationManager>());
        var transport = new TestTransport();
        using var client = new HttpClient(transport) { BaseAddress = new Uri("https://identity.test/") };
        using var permissions = new PermissionState(
            new KeycloakUmaService(client, adapter, "zentri-rad", "zentrirad-api"),
            context.Services.GetRequiredService<AuthenticationStateProvider>());

        await Assert.ThrowsAsync<AccessTokenNotAvailableException>(() => permissions.LoadAsync());

        Assert.That(permissions.IsLoaded, Is.False);
        Assert.That(transport.Paths, Is.Empty);
    }

    [Test]
    public async Task ShouldRecoverOidcWhenServerRejectsAnOtherwiseUnexpiredToken()
    {
        using var context = new BunitContext();
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        using var handler = new ApiAuthorizationMessageHandler(new ValidTokenProvider(), navigation, new PublicClientSettings
        {
            ApiBaseUrl = "https://api.test/", Authority = "https://identity.test/realms/test", ClientId = "web",
            Realm = "test", ApiAudience = "api", Scopes = ["openid"]
        })
        {
            InnerHandler = new TestTransport { Respond = _ => Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.Unauthorized)) }
        };
        using var client = new HttpClient(handler);

        using var response = await client.GetAsync("https://api.test/api/TodoLists");

        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Unauthorized));
        Assert.That(navigation.Uri, Does.Contain("authentication/login"));
    }

    private sealed class ExpiredTokenProvider : IAccessTokenProvider
    {
        public ValueTask<AccessTokenResult> RequestAccessToken() => new(new AccessTokenResult(
            AccessTokenResultStatus.RequiresRedirect, null!, "authentication/login",
            new InteractiveRequestOptions { Interaction = InteractionType.SignIn, ReturnUrl = "https://app.test/" }));
        public ValueTask<AccessTokenResult> RequestAccessToken(AccessTokenRequestOptions options) => RequestAccessToken();
    }

    private sealed class ValidTokenProvider : IAccessTokenProvider
    {
        public ValueTask<AccessTokenResult> RequestAccessToken() => new(new AccessTokenResult(
            AccessTokenResultStatus.Success, new AccessToken { Value = "synthetic", Expires = DateTimeOffset.UtcNow.AddMinutes(5), GrantedScopes = ["openid"] },
            "authentication/login", new InteractiveRequestOptions { Interaction = InteractionType.SignIn, ReturnUrl = "https://app.test/" }));
        public ValueTask<AccessTokenResult> RequestAccessToken(AccessTokenRequestOptions options) => RequestAccessToken();
    }
}
