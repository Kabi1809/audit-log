using System.Text.Json;
using Ambulanta.Application.Common.Exceptions;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using FluentValidation;
using MediatR;

namespace Ambulanta.Application.Features.Pacijenti.Commands;

public sealed record CreatePacijentCommand(
    string Ime, string Prezime, string Jmbg, DateOnly DatumRodjenja,
    string? Telefon, string? Email, string? Adresa) : IRequest<PacijentDto>, IPacijentPodaci;

public sealed class CreatePacijentCommandValidator : AbstractValidator<CreatePacijentCommand>
{
    public CreatePacijentCommandValidator() => Include(new PacijentPodaciValidator());
}

public sealed class CreatePacijentCommandHandler(
    IUnitOfWork uow,
    ICurrentUserService korisnik,
    IManualAuditService rucniAudit) : IRequestHandler<CreatePacijentCommand, PacijentDto>
{
    public async Task<PacijentDto> Handle(CreatePacijentCommand r, CancellationToken ct)
    {
        if (await uow.Pacijenti.JmbgPostojiAsync(r.Jmbg, null, ct))
            throw new ConflictException($"Pacijent sa JMBG {r.Jmbg} već postoji.");

        var pacijent = new Pacijent
        {
            // Ključ se generiše u aplikaciji, pa je poznat i pre SaveChanges (bitno za audit).
            Id = Guid.CreateVersion7(),
            Ime = r.Ime.Trim(),
            Prezime = r.Prezime.Trim(),
            Jmbg = r.Jmbg,
            DatumRodjenja = r.DatumRodjenja,
            Telefon = r.Telefon,
            Email = r.Email,
            Adresa = r.Adresa
        };
        uow.Pacijenti.Add(pacijent);

        // ── RUČNI AUDIT (početno stanje) ──────────────────────────────────────
        // Ovaj handler je "dobar primer": upisuje skoro sve. Ali JMBG upisuje otvoreno.
        rucniAudit.Zabelezi(new RucniAuditZapis
        {
            KorisnikId = korisnik.KorisnikId,
            KorisnickoIme = korisnik.KorisnickoIme,
            Vreme = DateTime.UtcNow,
            Entitet = "Pacijent",
            Kljuc = pacijent.Id.ToString(),
            Akcija = "Kreiranje",
            NoveVrednosti = JsonSerializer.Serialize(new { pacijent.Ime, pacijent.Prezime, pacijent.Jmbg, pacijent.Telefon })
        });
        // ──────────────────────────────────────────────────────────────────────

        await uow.SaveChangesAsync(ct);
        return pacijent.ToDto();
    }
}
