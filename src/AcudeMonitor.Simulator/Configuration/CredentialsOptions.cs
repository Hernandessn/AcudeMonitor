namespace AcudeMonitor.Simulator.Configuration;

public sealed class CredentialsOptions
{
    public const string SectionName = "Credentials";

    public IdentityCredentials Admin { get; set; } = new();

    public IdentityCredentials Device { get; set; } = new();
}

public sealed class IdentityCredentials
{
    public string Username { get; set; } = string.Empty;

    public string Secret { get; set; } = string.Empty;
}
