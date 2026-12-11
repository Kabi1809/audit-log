using Ambulanta.Application.Common;
using Ambulanta.Application.Features.Pacijenti;
using Ambulanta.Application.Features.Pacijenti.Commands;
using Ambulanta.Application.Features.Pacijenti.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ambulanta.Api.Controllers;

[ApiController]
[Route("api/pacijenti")]
[Authorize]
public sealed class PacijentiController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<PacijentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PacijentDto>>> GetAll([FromQuery] string? q, CancellationToken ct) =>
        Ok(await mediator.Send(new GetPacijentiQuery(q), ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<PacijentDetaljiDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PacijentDetaljiDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await mediator.Send(new GetPacijentByIdQuery(id), ct));

    [HttpPost]
    [ProducesResponseType<PacijentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PacijentDto>> Create(CreatePacijentCommand command, CancellationToken ct)
    {
        var dto = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, UpdatePacijentCommand command, CancellationToken ct)
    {
        await mediator.Send(command with { Id = id }, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = Uloge.Admin + "," + Uloge.Lekar)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await mediator.Send(new DeletePacijentCommand(id), ct);
        return NoContent();
    }
}
