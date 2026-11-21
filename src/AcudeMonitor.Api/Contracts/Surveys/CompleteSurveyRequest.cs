namespace AcudeMonitor.Api.Contracts.Surveys;

public sealed class CompleteSurveyRequest
{
    public DateTimeOffset CompletedAt { get; set; }
}
