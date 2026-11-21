namespace AcudeMonitor.Api.Contracts.Surveys;

public sealed class StartSurveyRequest
{
    public Guid ReservoirId { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public string? Equipment { get; set; } 
    public string? Observations { get; set; }
}
