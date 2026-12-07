using System.Net;
using Microsoft.AspNetCore.Components.Authorization;

namespace ZentriRad.WebUI.Client.Authorization;

// Memory only: permissions never survive logout or get reused for another identity.
public sealed class PermissionState : IDisposable
{
    private readonly KeycloakUmaService _uma;
    private readonly AuthenticationStateProvider _authentication;
    private readonly SemaphoreSlim _gate = new(1);
    private IReadOnlyList<KeycloakPermission> _permissions = [];
    private DateTimeOffset _expires;
    private int _generation;
    public bool IsLoaded { get; private set; }
    public int IdentityVersion => _generation;
    public event Action? IdentityChanged;
    public event Action? Changed;

    public PermissionState(KeycloakUmaService uma, AuthenticationStateProvider authentication)
    {
        _uma = uma;
        _authentication = authentication;
        _authentication.AuthenticationStateChanged += AuthenticationChanged;
    }

    public bool HasScope(string resource, string scope) => IsLoaded && _permissions.Any(permission =>
        permission.ResourceName.Equals(resource, StringComparison.OrdinalIgnoreCase) &&
        permission.Scopes.Contains(scope, StringComparer.OrdinalIgnoreCase));

    public async Task LoadAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (IsLoaded && DateTimeOffset.UtcNow < _expires) return;
            var generation = _generation;
            var state = await _authentication.GetAuthenticationStateAsync();
            IReadOnlyList<KeycloakPermission> permissions = [];
            if (state.User.Identity?.IsAuthenticated == true)
            {
                try { permissions = await _uma.GetPermissionsAsync(); }
                catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Forbidden)
                { permissions = []; }
            }
            if (generation != _generation) return;
            _permissions = permissions;
            IsLoaded = true;
            _expires = DateTimeOffset.UtcNow.AddMinutes(5);
            Changed?.Invoke();
        }
        finally { _gate.Release(); }
    }

    private void AuthenticationChanged(Task<AuthenticationState> state)
    {
        _generation++;
        _permissions = [];
        IsLoaded = false;
        _expires = default;
        IdentityChanged?.Invoke();
        Changed?.Invoke();
    }

    public void Dispose() => _authentication.AuthenticationStateChanged -= AuthenticationChanged;
}
