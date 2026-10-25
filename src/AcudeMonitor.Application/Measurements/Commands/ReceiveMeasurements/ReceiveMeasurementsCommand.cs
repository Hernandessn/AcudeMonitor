
using MediatR;

namespace AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;

public record ReceiveMeasurementsCommand(
    Guid SurveyId,
    IReadOnlyList<MeasurementInput> Measurements
) : IRequest<ReceiveMeasurementsResponse>;
