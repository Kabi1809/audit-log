using Ambulanta.Application.Common.Exceptions;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using FluentValidation;
using MediatR;

namespace Ambulanta.Application.Features.Pacijenti.Commands;

public sealed record UpdatePacijentCommand(
    Guid Id, string Ime, string Prezime, string Jmbg, DateOnly DatumRodjenja,
    string? Telefon, string? Email, string? Adresa) : IRequest, IPacijentPodaci;

public sealed class UpdatePacijentCommandValidator : AbstractValidator<UpdatePacijentCommand>
{
    public UpdatePacijentCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        Include(new PacijentPodaciValidator());
    }
}

public sealed class UpdatePacijentCommandHandler(
    IUnitOfWork uow,
    ICurrentUserService korisnik,
    IManualAuditService rucniAudit) : IRequestHandler<UpdatePacijentCommand>
{
    public async Task Handle(UpdatePacijentCommand r, CancellationToken ct)
    {
        var pacijent = await uow.Pacijenti.GetByIdAsync(r.Id, ct)
            ?? throw new NotFoundException(nameof(Pacijent), r.Id);

        if (await uow.Pacijenti.JmbgPostojiAsync(r.Jmbg, r.Id, ct))
            throw new ConflictException($"Pacijent sa JMBG {r.Jmbg} već postoji.");

        pacijent.Ime = r.Ime.Trim();
        pacijent.Prezime = r.Prezime.Trim();
        pacijent.Jmbg = r.Jmbg;
        pacijent.DatumRodjenja = r.DatumRodjenja;
        pacijent.Telefon = r.Telefon;
        pacijent.Email = r.Email;
        pacijent.Adresa = r.Adresa;

        // ── RUČNI AUDIT (početno stanje) ──────────────────────────────────────
        // Drugi programer, drugi stil: samo opis, bez ključa, bez starih/novih vrednosti,
        // bez ID-ja korisnika. Ne zna se ŠTA je promenjeno.
        rucniAudit.Zabelezi(new RucniAuditZapis
        {
            KorisnickoIme = korisnik.KorisnickoIme,
            Vreme = DateTime.UtcNow,
            Entitet = "Pacijent",
            Akcija = "Izmena",
            Opis = $"Izmenjen pacijent {pacijent.Ime} {pacijent.Prezime}"
        });
        // ──────────────────────────────────────────────────────────────────────

        await uow.SaveChangesAsync(ct);
    }
}
