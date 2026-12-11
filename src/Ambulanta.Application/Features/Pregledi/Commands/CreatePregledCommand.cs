using System.Text.Json;
using Ambulanta.Application.Common.Exceptions;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using FluentValidation;
using MediatR;

namespace Ambulanta.Application.Features.Pregledi.Commands;

public sealed record CreatePregledCommand(
    Guid PacijentId, Guid LekarId, DateTime DatumVreme, string? Anamneza, string? Dijagnoza) : IRequest<PregledDto>;

public sealed class CreatePregledCommandValidator : AbstractValidator<CreatePregledCommand>
{
    public CreatePregledCommandValidator()
    {
        RuleFor(x => x.PacijentId).NotEmpty().WithMessage("Pacijent je obavezan.");
        RuleFor(x => x.LekarId).NotEmpty().WithMessage("Lekar je obavezan.");
        RuleFor(x => x.DatumVreme).NotEmpty().WithMessage("Datum i vreme pregleda su obavezni.");
        RuleFor(x => x.Anamneza).MaximumLength(2000);
        RuleFor(x => x.Dijagnoza).MaximumLength(500);
    }
}

public sealed class CreatePregledCommandHandler(
    IUnitOfWork uow,
    IManualAuditService rucniAudit) : IRequestHandler<CreatePregledCommand, PregledDto>
{
    public async Task<PregledDto> Handle(CreatePregledCommand r, CancellationToken ct)
    {
        _ = await uow.Pacijenti.GetByIdAsync(r.PacijentId, ct) ?? throw new NotFoundException(nameof(Pacijent), r.PacijentId);
        _ = await uow.Lekari.GetByIdAsync(r.LekarId, ct) ?? throw new NotFoundException(nameof(Lekar), r.LekarId);

        var pregled = new Pregled
        {
            Id = Guid.CreateVersion7(),
            PacijentId = r.PacijentId,
            LekarId = r.LekarId,
            DatumVreme = r.DatumVreme,
            Anamneza = r.Anamneza,
            Dijagnoza = r.Dijagnoza,
            Status = StatusPregleda.Zakazan
        };
        uow.Pregledi.Add(pregled);

        // ── RUČNI AUDIT (početno stanje) ──────────────────────────────────────
        // Treći stil: "INSERT" umesto "Kreiranje", entitet malim slovom, lokalno vreme
        // umesto UTC, a korisnik nije upisan jer handler nema ICurrentUserService.
        rucniAudit.Zabelezi(new RucniAuditZapis
        {
            Vreme = DateTime.Now,
            Entitet = "pregled",
            Kljuc = pregled.Id.ToString(),
            Akcija = "INSERT",
            NoveVrednosti = JsonSerializer.Serialize(new { pregled.PacijentId, pregled.LekarId, pregled.DatumVreme })
        });
        // ──────────────────────────────────────────────────────────────────────

        await uow.SaveChangesAsync(ct);

        var detalji = await uow.Pregledi.GetDetaljeAsync(pregled.Id, ct);
        return detalji!.ToDto();
    }
}
