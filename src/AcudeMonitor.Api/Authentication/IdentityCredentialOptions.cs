namespace AcudeMonitor.Api.Authentication;

public sealed class IdentityCredentialOptions
{
    public string Username { get; set; } = string.Empty;
    public string Secret { get; set; } = string.Empty;
}
