
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace AcudeMonitor.Api.Authentication;

public sealed record AuthenticatedIdentity(string Username, string Role);

public sealed class AuthenticationService
{
    private readonly CredentialOptions _credentials;

    private static readonly byte[] DummySecretHash =
        SHA256.HashData(Encoding.UTF8.GetBytes("acudemonitor-dummy-secret"));

    public AuthenticationService(IOptions<CredentialOptions> options)
    {
        _credentials = options.Value;
    }

    public AuthenticatedIdentity? Authenticate(string? username, string? secret)
    {
        IdentityCredentialOptions? identity = null;
        string? role = null;

        if (string.Equals(username, _credentials.Admin.Username,
            StringComparison.OrdinalIgnoreCase))
        {
            identity = _credentials.Admin;
            role = UserRoles.Admin;
        }
        else if (string.Equals(username, _credentials.Device.Username,
            StringComparison.OrdinalIgnoreCase))
        {
            identity = _credentials.Device;
            role = UserRoles.Device;
        }

        byte[] providedSecretHash =
            SHA256.HashData(Encoding.UTF8.GetBytes(secret ?? string.Empty));

        byte[] storedSecretHash = identity is null
            ? DummySecretHash
            : SHA256.HashData(Encoding.UTF8.GetBytes(identity.Secret));

        bool isSecretValid =
            CryptographicOperations.FixedTimeEquals(
                providedSecretHash,
                storedSecretHash);

        if (identity is null || !isSecretValid)
            return null;

        return new AuthenticatedIdentity(identity.Username, role!);
    }
}
