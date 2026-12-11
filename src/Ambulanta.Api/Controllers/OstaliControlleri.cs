using Ambulanta.Application.Common;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Application.Features.Audit;
using Ambulanta.Application.Features.Audit.Queries;
using Ambulanta.Application.Features.Auth;
using Ambulanta.Application.Features.Auth.Commands;
using Ambulanta.Application.Features.Sifarnici;
using Ambulanta.Application.Features.Sifarnici.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ambulanta.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(ISender mediator) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginOdgovor>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginOdgovor>> Login(LoginCommand command, CancellationToken ct) =>
        Ok(await mediator.Send(command, ct));

    [HttpGet("ja")]
    [Authorize]
    public IActionResult Ja() =>
        Ok(User.Claims.Select(c => new { c.Type, c.Value }));
}

[ApiController]
[Route("api")]
[Authorize]
public sealed class SifarniciController(ISender mediator) : ControllerBase
{
    [HttpGet("lekari")]
    public async Task<ActionResult<List<LekarDto>>> Lekari(CancellationToken ct) =>
        Ok(await mediator.Send(new GetLekariQuery(), ct));

    [HttpGet("lekovi")]
    public async Task<ActionResult<List<LekDto>>> Lekovi(CancellationToken ct) =>
        Ok(await mediator.Send(new GetLekoviQuery(), ct));
}

/// <summary>Pregled audit loga – samo za administratora.</summary>
[ApiController]
[Route("api/audit-log")]
[Authorize(Roles = Uloge.Admin)]
public sealed class AuditLogController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<AuditLogDto>>> Get(
        [FromQuery] string? entitet, [FromQuery] string? kljuc, [FromQuery] long? posleId,
        [FromQuery] int take = 200, CancellationToken ct = default) =>
        Ok(await mediator.Send(new GetAuditLogQuery(entitet, kljuc, posleId, take), ct));

    /// <summary>Istorija jednog zapisa, npr. /api/audit-log/Pacijent/{id}</summary>
    [HttpGet("{entitet}/{kljuc}")]
    public async Task<ActionResult<List<AuditLogDto>>> Istorija(string entitet, string kljuc, CancellationToken ct) =>
        Ok(await mediator.Send(new GetAuditLogQuery(entitet, kljuc, 0, 1000), ct));
}

/// <summary>Pomoćni endpointi za eksperiment. Rade samo u Development okruženju.</summary>
[ApiController]
[Route("api/dev")]
[Authorize(Roles = Uloge.Admin)]
public sealed class DevController(IDevDataService dev, IWebHostEnvironment env) : ControllerBase
{
    [HttpGet("info")]
    public IActionResult Info() => Ok(new { auditRezim = dev.AuditRezim, okruzenje = env.EnvironmentName });

    [HttpPost("reset")]
    public async Task<IActionResult> Reset(CancellationToken ct)
    {
        if (!env.IsDevelopment()) return NotFound();
        await dev.ResetujAsync(ct);
        return NoContent();
    }
}
