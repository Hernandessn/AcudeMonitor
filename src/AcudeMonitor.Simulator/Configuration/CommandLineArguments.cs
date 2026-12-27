namespace AcudeMonitor.Simulator.Configuration;

/// <summary>
/// Translates command line arguments into configuration keys, rejecting anything unknown
/// so that a typo never turns into a silently ignored option.
/// </summary>
public static class CommandLineArguments
{
    private const string HeadlessFlag = "--headless";

    private static readonly Dictionary<string, string> Keys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["--api-url"] = nameof(SimulatorOptions.ApiBaseUrl),
        ["--seed"] = nameof(SimulatorOptions.Seed),
        ["--surveys"] = nameof(SimulatorOptions.SurveyCount),
        ["--signal-loss"] = nameof(SimulatorOptions.SignalLossRate),
        ["--time-scale"] = nameof(SimulatorOptions.TimeScale),
        [HeadlessFlag] = nameof(SimulatorOptions.Headless),
    };

    public static IReadOnlyDictionary<string, string?> Parse(IReadOnlyList<string> args)
    {
        var values = new Dictionary<string, string?>();

        for (var index = 0; index < args.Count; index++)
        {
            var parts = args[index].Split('=', 2);
            var name = parts[0];

            if (!Keys.TryGetValue(name, out var property))
            {
                throw new ArgumentException($"Argumento desconhecido: '{name}'.");
            }

            string value;

            if (parts.Length == 2)
            {
                value = parts[1];
            }
            else if (name.Equals(HeadlessFlag, StringComparison.OrdinalIgnoreCase))
            {
                // A flag: the value is optional, so only consume the next argument if it is a boolean.
                var hasBoolean = index + 1 < args.Count && bool.TryParse(args[index + 1], out _);
                value = hasBoolean ? args[++index] : bool.TrueString;
            }
            else if (index + 1 < args.Count && !args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                value = args[++index];
            }
            else
            {
                throw new ArgumentException($"Falta o valor do argumento '{name}'.");
            }

            values[$"{SimulatorOptions.SectionName}:{property}"] = value;
        }

        return values;
    }
}
