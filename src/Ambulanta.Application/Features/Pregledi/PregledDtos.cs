using Ambulanta.Domain.Entities;

namespace Ambulanta.Application.Features.Pregledi;

public sealed record TerapijaDto(Guid LekId, string Lek, string Doza, int DnevnoPuta, int TrajanjeDana, string? Napomena);

public sealed record PregledDto(
    Guid Id,
    Guid PacijentId, string Pacijent,
    Guid LekarId, string Lekar,
    DateTime DatumVreme, string? Anamneza, string? Dijagnoza, StatusPregleda Status,
    List<TerapijaDto> Terapije);

internal static class PregledMapiranje
{
    public static TerapijaDto ToDto(this Terapija t) =>
        new(t.LekId, $"{t.Lek.Naziv} {t.Lek.Jacina}", t.Doza, t.DnevnoPuta, t.TrajanjeDana, t.Napomena);

    public static PregledDto ToDto(this Pregled p) =>
        new(p.Id,
            p.PacijentId, $"{p.Pacijent.Ime} {p.Pacijent.Prezime}",
            p.LekarId, $"{p.Lekar.Ime} {p.Lekar.Prezime}",
            p.DatumVreme, p.Anamneza, p.Dijagnoza, p.Status,
            p.Terapije.Select(t => t.ToDto()).ToList());
}
