using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Common;
using AcudeMonitor.Domain.Entities;
using MediatR;

namespace AcudeMonitor.Application.Surveys.Commands.StartSurvey;

public class StartSurveyCommandHandler
    : IRequestHandler<StartSurveyCommand, StartSurveyResponse>
{
    private readonly IReservoirRepository _reservoirRepository;
    private readonly ISurveyRepository _surveyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public StartSurveyCommandHandler(
        IReservoirRepository reservoirRepository,
        ISurveyRepository surveyRepository,
        IUnitOfWork unitOfWork)
    {
        _reservoirRepository = reservoirRepository;
        _surveyRepository = surveyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<StartSurveyResponse> Handle(
        StartSurveyCommand command,
        CancellationToken cancellationToken)
    {
        var reservoir = await _reservoirRepository.GetByIdAsync(
            command.ReservoirId,
            cancellationToken);

        if (reservoir is null)
        {
            throw new NotFoundException(
                $"Reservoir with ID '{command.ReservoirId}' was not found.");
        }

        var survey = new Survey(
            command.ReservoirId,
            command.StartedAt,
            command.Equipment,
            command.Observations);

        await _surveyRepository.AddAsync(survey, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new StartSurveyResponse(
            survey.Id,
            survey.ReservoirId,
            survey.Status,
            survey.StartedAt);
    }
}