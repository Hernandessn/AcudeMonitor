namespace AcudeMonitor.Api.Authentication;

public sealed class CredentialOptions
{
    public IdentityCredentialOptions Admin { get; set; } = new();
    public IdentityCredentialOptions Device { get; set; } = new();
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Admin.Username))
            throw new InvalidOperationException(
                "O username do administrador não pode ser nulo ou vazio.");

        if (string.IsNullOrWhiteSpace(Device.Username))
            throw new InvalidOperationException(
                "O username do dispositivo não pode ser nulo ou vazio.");

        if (string.Equals(
            Admin.Username,
            Device.Username,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "O username do administrador e do dispositivo não podem ser iguais.");
        }

        if (string.IsNullOrWhiteSpace(Admin.Secret))
            throw new InvalidOperationException(
                "O secret do administrador não pode ser nulo ou vazio.");

        if (System.Text.Encoding.UTF8.GetByteCount(Admin.Secret) < 32)
            throw new InvalidOperationException(
                "O secret do administrador deve conter pelo menos 32 bytes.");

        if (string.IsNullOrWhiteSpace(Device.Secret))
            throw new InvalidOperationException(
                "O secret do dispositivo não pode ser nulo ou vazio.");

        if (System.Text.Encoding.UTF8.GetByteCount(Device.Secret) < 32)
            throw new InvalidOperationException(
                "O secret do dispositivo deve conter pelo menos 32 bytes.");
    }
}
