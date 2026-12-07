namespace ZentriRad.WebUI.Client;

public partial class ZentriRadApiClient
{
    partial void Initialize()
    {
        // BrowserHttpReadStream in .NET 10 has no synchronous Read operation.
        // Buffer asynchronously before Newtonsoft parses JSON; keep generated code untouched.
        ReadResponseAsString = true;
    }
}
