using System.Globalization;
using AcudeMonitor.Simulator.Configuration;
using Microsoft.Extensions.Configuration;

SimulatorOptions options;
CredentialsOptions credentials;

try
{
    // Later sources win: file, then user secrets, then command line.
    var configuration = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false)
        .AddUserSecrets(typeof(SimulatorOptions).Assembly, optional: true)
        .AddInMemoryCollection(CommandLineArguments.Parse(args))
        .Build();

    options = configuration.GetSection(SimulatorOptions.SectionName)
        .Get<SimulatorOptions>(binder => binder.ErrorOnUnknownConfiguration = true) ?? new SimulatorOptions();

    credentials = configuration.GetSection(CredentialsOptions.SectionName)
        .Get<CredentialsOptions>() ?? new CredentialsOptions();
}
catch (ArgumentException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
catch (InvalidOperationException exception)
{
    Console.Error.WriteLine($"Configuração inválida: {exception.Message}");
    return 1;
}

var errors = SimulatorOptionsValidator.Validate(options, credentials);

if (errors.Count > 0)
{
    foreach (var error in errors)
    {
        Console.Error.WriteLine(error);
    }

    return 1;
}

// Invariant culture, so the echoed values use the same decimal separator the arguments expect.
Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
    $"API: {options.ApiBaseUrl} | semente: {options.Seed} | levantamentos: {options.SurveyCount} | " +
    $"perda de sinal: {options.SignalLossRate} | aceleração: {options.TimeScale} | headless: {options.Headless}"));

return 0;
