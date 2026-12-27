namespace AcudeMonitor.Simulator.Configuration;

public static class SimulatorOptionsValidator
{
    public static IReadOnlyList<string> Validate(SimulatorOptions options, CredentialsOptions credentials)
    {
        var errors = new List<string>();

        if (!Uri.TryCreate(options.ApiBaseUrl, UriKind.Absolute, out var url)
            || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
        {
            errors.Add("ApiBaseUrl deve ser uma URL http ou https completa.");
        }

        if (options.SurveyCount < 1)
        {
            errors.Add("SurveyCount deve ser pelo menos 1.");
        }

        // Written as a negated range check so that NaN is rejected too.
        if (!(options.SignalLossRate >= 0 && options.SignalLossRate < 1))
        {
            errors.Add("SignalLossRate deve ser maior ou igual a 0 e menor que 1.");
        }

        if (!(options.TimeScale > 0 && double.IsFinite(options.TimeScale)))
        {
            errors.Add("TimeScale deve ser um número maior que 0.");
        }

        ValidateIdentity("Admin", credentials.Admin, errors);
        ValidateIdentity("Device", credentials.Device, errors);

        return errors;
    }

    private static void ValidateIdentity(string name, IdentityCredentials identity, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(identity.Username) || string.IsNullOrWhiteSpace(identity.Secret))
        {
            errors.Add($"Credenciais ausentes: defina Credentials:{name}:Username e Credentials:{name}:Secret nos User Secrets.");
        }
    }
}
