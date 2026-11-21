
using AcudeMonitor.Api.Authentication;
using AcudeMonitor.Api.Contracts.Surveys;
using AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;
using AcudeMonitor.Application.Surveys.Commands.CompleteSurvey;
using AcudeMonitor.Application.Surveys.Commands.StartSurvey;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcudeMonitor.Api.Controllers;

[ApiController]
[Route("api/surveys")]
[Authorize]
public sealed class SurveysController : ControllerBase
{
    private readonly ISender _sender;

    public SurveysController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType<StartSurveyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Start(
        StartSurveyRequest request,
        CancellationToken cancellationToken)
    {
        var command = new StartSurveyCommand(
            request.ReservoirId,
            request.StartedAt,
            request.Equipment,
            request.Observations);

        var response = await _sender.Send(command, cancellationToken);

        return Created(
            $"/api/surveys/{response.Id}",
            response);
    }

    [HttpPost("{id:guid}/measurements")]
    [Authorize(Policy = AuthorizationPolicies.AdminOrDevice)]
    [ProducesResponseType<ReceiveMeasurementsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ReceiveMeasurements(
        Guid id,
        ReceiveMeasurementsRequest request,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<MeasurementInput> measurements =
     request.Measurements!
         .Select(x => new MeasurementInput(
             x!.Id,
             x.Latitude!.Value,
             x.Longitude!.Value,
             x.DepthMeters!.Value,
             x.TemperatureC,
             x.TurbidityNtu,
             x.MeasuredAt!.Value))
         .ToList();

        var command = new ReceiveMeasurementsCommand(id, measurements);

        var response = await _sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType<CompleteSurveyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Complete(
        Guid id,
        CompleteSurveyRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CompleteSurveyCommand(id, request.CompletedAt);

        var response = await _sender.Send(command, cancellationToken);

        return Ok(response);
    }
}
