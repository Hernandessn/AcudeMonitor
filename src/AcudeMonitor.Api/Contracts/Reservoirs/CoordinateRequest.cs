using System.ComponentModel.DataAnnotations;

namespace AcudeMonitor.Api.Contracts.Reservoirs;

public sealed class CoordinateRequest
{
    [Required(ErrorMessage = "O campo 'latitude' é obrigatório.")]
    public double? Latitude { get; set; }

    [Required(ErrorMessage = "O campo 'longitude' é obrigatório.")]
    public double? Longitude { get; set; }
}