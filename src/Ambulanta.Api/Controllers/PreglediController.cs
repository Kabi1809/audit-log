using Ambulanta.Application.Common;
using Ambulanta.Application.Features.Pregledi;
using Ambulanta.Application.Features.Pregledi.Commands;
using Ambulanta.Application.Features.Pregledi.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ambulanta.Api.Controllers;

[ApiController]
[Route("api/pregledi")]
[Authorize]
public sealed class PreglediController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PregledDto>>> GetAll([FromQuery] Guid? pacijentId, CancellationToken ct) =>
        Ok(await mediator.Send(new GetPreglediQuery(pacijentId), ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<PregledDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PregledDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await mediator.Send(new GetPregledByIdQuery(id), ct));

    [HttpPost]
    [Authorize(Roles = Uloge.Admin + "," + Uloge.Lekar)]
    [ProducesResponseType<PregledDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PregledDto>> Create(CreatePregledCommand command, CancellationToken ct)
    {
        var dto = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Uloge.Admin + "," + Uloge.Lekar)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, UpdatePregledCommand command, CancellationToken ct)
    {
        await mediator.Send(command with { Id = id }, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = Uloge.Admin + "," + Uloge.Lekar)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await mediator.Send(new DeletePregledCommand(id), ct);
        return NoContent();
    }

    // ── Terapije: M:N Pregled–Lek sa dodatnim podacima ──────────────────────

    [HttpPost("{id:guid}/terapije")]
    [Authorize(Roles = Uloge.Admin + "," + Uloge.Lekar)]
    [ProducesResponseType<TerapijaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TerapijaDto>> DodajTerapiju(Guid id, DodajTerapijuCommand command, CancellationToken ct)
    {
        var dto = await mediator.Send(command with { PregledId = id }, ct);
        return CreatedAtAction(nameof(GetById), new { id }, dto);
    }

    [HttpDelete("{id:guid}/terapije/{lekId:guid}")]
    [Authorize(Roles = Uloge.Admin + "," + Uloge.Lekar)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UkloniTerapiju(Guid id, Guid lekId, CancellationToken ct)
    {
        await mediator.Send(new UkloniTerapijuCommand(id, lekId), ct);
        return NoContent();
    }

    /// <summary>
    /// Masovno završava zakazane preglede pre zadatog datuma (ExecuteUpdate).
    /// Služi da se pokaže šta audit interceptor NE vidi.
    /// </summary>
    [HttpPost("zavrsi-zakazane")]
    [Authorize(Roles = Uloge.Admin)]
    public async Task<IActionResult> ZavrsiZakazane([FromQuery] DateTime pre, CancellationToken ct)
    {
        var izmenjeno = await mediator.Send(new ZavrsiZakazanePregledeCommand(pre), ct);
        return Ok(new { izmenjeno });
    }
}
