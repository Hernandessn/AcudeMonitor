using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Common;
using MediatR;

namespace AcudeMonitor.Application.Surveys.Commands.CompleteSurvey;

public class CompleteSurveyCommandHandler
    : IRequestHandler<CompleteSurveyCommand, CompleteSurveyResponse>
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CompleteSurveyCommandHandler(
        ISurveyRepository surveyRepository,
        IUnitOfWork unitOfWork)
    {
        _surveyRepository = surveyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<CompleteSurveyResponse> Handle(
        CompleteSurveyCommand command,
        CancellationToken cancellationToken)
    {
        var survey = await _surveyRepository.GetByIdAsync(
            command.SurveyId,
            cancellationToken);

        if (survey is null)
        {
            throw new NotFoundException(
                $"Survey with ID '{command.SurveyId}' was not found.");
        }

        survey.Complete(command.CompletedAt);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CompleteSurveyResponse(
            survey.Id,
            survey.Status,
            survey.CompletedAt!.Value);
    }
}