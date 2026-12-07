namespace ZentriRad.WebUI.Client.Authentication;
public interface IAccessTokenProviderAdapter
{
    Task<string?> GetAccessTokenAsync();
}
