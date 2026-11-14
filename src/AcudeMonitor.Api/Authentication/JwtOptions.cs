namespace AcudeMonitor.Api.Authentication;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int ExpirationInMinutes { get; set; }
    public byte[] SigningKey => Convert.FromBase64String(Key);

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer))
        {
            throw new InvalidOperationException("O issuer não pode ser nulo ou vazio.");
        }
        if (string.IsNullOrWhiteSpace(Audience))
        {
            throw new InvalidOperationException("O audience não pode ser nulo ou vazio.");
        }
        if(ExpirationInMinutes <= 0)
        {
            throw new InvalidOperationException("A expiração deve ser maior que zero.");
        }
        if(string.IsNullOrWhiteSpace(Key))
        {
            throw new InvalidOperationException("A chave JWT não pode ser nula ou vazia.");
        }
        byte[] decodedKey;
        try
        {
            decodedKey = SigningKey;
        }
        catch(FormatException ex)
        {
            throw new InvalidOperationException(
                "A chave JWT precisa estar em um formato Base64 válido.", ex);
        }
        if(decodedKey.Length < 32)
        {
            throw new InvalidOperationException(
                "A chave JWT deve conter pelo menos 32 bytes.");
        }
    }

}
