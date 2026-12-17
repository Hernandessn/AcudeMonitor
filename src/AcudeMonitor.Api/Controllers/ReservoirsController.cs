using AcudeMonitor.Api.Authentication;
using AcudeMonitor.Api.Contracts.Reservoirs;
using AcudeMonitor.Application.Reservoirs.Commands.CreateReservoir;
using AcudeMonitor.Application.Reservoirs.Queries.Dtos;
using AcudeMonitor.Application.Reservoirs.Queries.GetReservoir;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcudeMonitor.Api.Controllers;

[ApiController]
[Route("api/reservoirs")]
public sealed class ReservoirsController : ControllerBase
{
    private readonly ISender _sender;

    public ReservoirsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType<CreateReservoirResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        CreateReservoirRequest request,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<CoordinateInput> outline = request.Outline!
            .Select(o => new CoordinateInput(
                o!.Latitude!.Value,
                o.Longitude!.Value))
            .ToList();

        var command = new CreateReservoirCommand(request.Name, outline, request.Notes);

        var response = await _sender.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = response.Id },
            response);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType<ReservoirDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetReservoirQuery(id);

        var reservoir = await _sender.Send(query, cancellationToken);

        return Ok(reservoir);
    }
}
