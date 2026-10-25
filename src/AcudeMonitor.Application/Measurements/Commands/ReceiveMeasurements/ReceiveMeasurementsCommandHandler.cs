
using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Common;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.ValueObjects;
using MediatR;

namespace AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;

public class ReceiveMeasurementsCommandHandler
    : IRequestHandler<ReceiveMeasurementsCommand, ReceiveMeasurementsResponse>
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReceiveMeasurementsCommandHandler(
        ISurveyRepository surveyRepository,
        IUnitOfWork unitOfWork)
    {
        _surveyRepository = surveyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ReceiveMeasurementsResponse> Handle(
        ReceiveMeasurementsCommand command,
        CancellationToken cancellationToken)
    {
        var survey = await _surveyRepository.GetByIdAsync(command.SurveyId, cancellationToken);
        if (survey is null)
        {
            throw new NotFoundException(
                $"Survey with ID '{command.SurveyId}' was not found.");
        }

        var measurements = new List<Measurement>();

        foreach (var input in command.Measurements)
        {
            var measurement = new Measurement(
                input.Id,
                new Coordinate(input.Latitude, input.Longitude),
                new Depth(input.DepthMeters),
                input.TemperatureC,
                input.TurbidityNtu,
                input.MeasuredAt);

            measurements.Add(measurement);
        }
        var result = survey.AddMeasurements(measurements);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ReceiveMeasurementsResponse(
            result.Accepted,
            result.AlreadyExisted);
    }
}
