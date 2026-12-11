using Ambulanta.Application.Common.Exceptions;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using FluentValidation;
using MediatR;

namespace Ambulanta.Application.Features.Pregledi.Commands;

public sealed record DeletePregledCommand(Guid Id) : IRequest;

public sealed class DeletePregledCommandValidator : AbstractValidator<DeletePregledCommand>
{
    public DeletePregledCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

public sealed class DeletePregledCommandHandler(
    IUnitOfWork uow,
    ICurrentUserService korisnik,
    IManualAuditService rucniAudit) : IRequestHandler<DeletePregledCommand>
{
    public async Task Handle(DeletePregledCommand r, CancellationToken ct)
    {
        // Učitavamo i terapije: EF ih tada briše kroz ChangeTracker (cascade),
        // pa ih interceptor vidi i beleži. Da su obrisane samo kaskadom u bazi, ne bi ih video.
        var pregled = await uow.Pregledi.GetDetaljeAsync(r.Id, ct)
            ?? throw new NotFoundException(nameof(Pregled), r.Id);

        uow.Pregledi.Remove(pregled);

        // ── RUČNI AUDIT (početno stanje) ──────────────────────────────────────
        // Samo tekstualni opis – nema ključa ni obrisanih vrednosti, vreme je lokalno.
        rucniAudit.Zabelezi(new RucniAuditZapis
        {
            KorisnickoIme = korisnik.KorisnickoIme,
            Vreme = DateTime.Now,
            Entitet = "Pregled",
            Akcija = "Brisanje",
            Opis = $"Obrisan pregled od {pregled.DatumVreme:dd.MM.yyyy HH:mm}"
        });
        // ──────────────────────────────────────────────────────────────────────

        await uow.SaveChangesAsync(ct);
    }
}
