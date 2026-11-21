using System.ComponentModel.DataAnnotations;

namespace AcudeMonitor.Api.Contracts.Surveys;

public sealed class MeasurementRequest
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "O campo 'latitude' é obrigatório.")]
    public double? Latitude { get; set; }

    [Required(ErrorMessage = "O campo 'longitude' é obrigatório.")]
    public double? Longitude { get; set; }

    [Required(ErrorMessage = "O campo 'depthMeters' é obrigatório.")]
    public double? DepthMeters { get; set; }

    public double? TemperatureC { get; set; }

    public double? TurbidityNtu { get; set; }

    [Required(ErrorMessage = "O campo 'measuredAt' é obrigatório.")]
    public DateTimeOffset? MeasuredAt { get; set; }
}