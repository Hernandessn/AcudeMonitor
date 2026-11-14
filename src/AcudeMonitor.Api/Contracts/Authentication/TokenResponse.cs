namespace AcudeMonitor.Api.Contracts.Authentication;

public sealed class TokenResponse
{
    public string Token { get; init; } = string.Empty;
    public string TokenType { get; init; } = "Bearer";
    public int ExpirationInSeconds { get; init; }

}
