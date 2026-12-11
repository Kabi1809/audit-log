using Ambulanta.Domain.Entities;
using FluentValidation;

namespace Ambulanta.Application.Features.Pacijenti;

public sealed record PacijentDto(
    Guid Id, string Ime, string Prezime, string Jmbg, DateOnly DatumRodjenja,
    string? Telefon, string? Email, string? Adresa);

public sealed record PregledSazetakDto(Guid Id, DateTime DatumVreme, string Lekar, string? Dijagnoza, string Status);

public sealed record PacijentDetaljiDto(
    Guid Id, string Ime, string Prezime, string Jmbg, DateOnly DatumRodjenja,
    string? Telefon, string? Email, string? Adresa, List<PregledSazetakDto> Pregledi);

/// <summary>Zajednička polja za Create i Update, da validacija bude na jednom mestu.</summary>
public interface IPacijentPodaci
{
    string Ime { get; }
    string Prezime { get; }
    string Jmbg { get; }
    DateOnly DatumRodjenja { get; }
    string? Telefon { get; }
    string? Email { get; }
    string? Adresa { get; }
}

internal sealed class PacijentPodaciValidator : AbstractValidator<IPacijentPodaci>
{
    public PacijentPodaciValidator()
    {
        RuleFor(x => x.Ime).NotEmpty().WithMessage("Ime je obavezno.").MaximumLength(50);
        RuleFor(x => x.Prezime).NotEmpty().WithMessage("Prezime je obavezno.").MaximumLength(50);
        RuleFor(x => x.Jmbg)
            .NotEmpty().WithMessage("JMBG je obavezan.")
            .Matches(@"^\d{13}$").WithMessage("JMBG mora imati tačno 13 cifara.");
        RuleFor(x => x.DatumRodjenja)
            .Must(d => d <= DateOnly.FromDateTime(DateTime.Today)).WithMessage("Datum rođenja ne može biti u budućnosti.")
            .Must(d => d.Year >= 1900).WithMessage("Datum rođenja nije ispravan.");
        RuleFor(x => x.Telefon).MaximumLength(30).Matches(@"^[0-9+ /\-]*$")
            .WithMessage("Telefon sme da sadrži samo cifre, razmak, +, / i -.");
        RuleFor(x => x.Email).EmailAddress().MaximumLength(100).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Adresa).MaximumLength(200);
    }
}

internal static class PacijentMapiranje
{
    public static PacijentDto ToDto(this Pacijent p) =>
        new(p.Id, p.Ime, p.Prezime, p.Jmbg, p.DatumRodjenja, p.Telefon, p.Email, p.Adresa);

    public static PacijentDetaljiDto ToDetaljiDto(this Pacijent p) =>
        new(p.Id, p.Ime, p.Prezime, p.Jmbg, p.DatumRodjenja, p.Telefon, p.Email, p.Adresa,
            p.Pregledi
                .OrderByDescending(x => x.DatumVreme)
                .Select(x => new PregledSazetakDto(x.Id, x.DatumVreme, $"{x.Lekar.Ime} {x.Lekar.Prezime}", x.Dijagnoza, x.Status.ToString()))
                .ToList());
}
