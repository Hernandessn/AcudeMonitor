using AcudeMonitor.Api.Authentication;
using AcudeMonitor.Api.Contracts.Reservoirs;
using AcudeMonitor.Application.Reservoirs.Commands.CreateReservoir;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcudeMonitor.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public sealed class ReservoirsController : ControllerBase
{
    private readonly ISender _sender;

    public ReservoirsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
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

        return Created(
            $"/api/reservoirs/{response.Id}",
            response);
    }
}
