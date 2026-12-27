namespace AcudeMonitor.Simulator.Configuration;

public sealed class SimulatorOptions
{
    public const string SectionName = "Simulator";

    public string ApiBaseUrl { get; set; } = "http://localhost:5260";

    public int Seed { get; set; } = 42;

    public int SurveyCount { get; set; } = 3;

    /// <summary>Probability of losing the signal, from 0 (never) up to, but not including, 1.</summary>
    public double SignalLossRate { get; set; } = 0.05;

    /// <summary>Simulated seconds per real second.</summary>
    public double TimeScale { get; set; } = 60;

    public bool Headless { get; set; }
}
