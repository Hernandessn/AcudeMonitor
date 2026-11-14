namespace AcudeMonitor.Api.Contracts.Authentication;

public sealed class TokenRequest
{
    public string Username { get; init; } = string.Empty;
    public string Secret { get; init; } = string.Empty;
}
