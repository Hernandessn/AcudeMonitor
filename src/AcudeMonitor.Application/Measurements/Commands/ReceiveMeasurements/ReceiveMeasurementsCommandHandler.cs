using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Common;
using AcudeMonitor.Application.Exceptions;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.ValueObjects;
using MediatR;

namespace AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;

public class ReceiveMeasurementsCommandHandler
    : IRequestHandler<ReceiveMeasurementsCommand, ReceiveMeasurementsResponse>
{
    // 1 initial attempt + 2 retries
    private const int MaxAttempts = 3;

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
        for (var attempt = 1; ; attempt++)
        {
            var survey = await _surveyRepository.GetByIdAsync(
                command.SurveyId, cancellationToken);

            if (survey is null)
            {
                throw new NotFoundException(
                    $"Survey with ID '{command.SurveyId}' was not found.");
            }

            // Rebuilt on every attempt: after a conflict the unit of work clears
            // the change tracker, so the previous instances must not be reused.
            var measurements = new List<Measurement>();

            foreach (var input in command.Measurements)
            {
                measurements.Add(new Measurement(
                    input.Id,
                    new Coordinate(input.Latitude, input.Longitude),
                    new Depth(input.DepthMeters),
                    input.TemperatureC,
                    input.TurbidityNtu,
                    input.MeasuredAt));
            }

            var result = survey.AddMeasurements(measurements);

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return new ReceiveMeasurementsResponse(
                    result.Accepted,
                    result.AlreadyExisted);
            }
            catch (DuplicateKeyException) when (attempt < MaxAttempts)
            {
                // Another request inserted the same ids first. Loop: reload the
                // survey and decide again. The domain will now report them as
                // AlreadyExisted.
            }
        }
    }
}