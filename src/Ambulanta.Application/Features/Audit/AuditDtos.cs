namespace Ambulanta.Application.Features.Audit;

/// <summary>
/// Jedan red audit loga za prikaz.
/// Vreme    = vreme po beogradskoj zoni (za čitanje),
/// VremeUtc = vrednost kako je zapisana u bazi (UTC).
/// </summary>
public sealed record AuditLogDto(
    long Id, string? KorisnikId, string? KorisnickoIme,
    DateTime Vreme, DateTime VremeUtc,
    string? Entitet, string? Kljuc, string? Akcija,
    string? StareVrednosti, string? NoveVrednosti, string? IzmenjenaPolja,
    string Izvor, string? Opis);


/// <summary>
/// Pretvara UTC vreme iz baze u vreme po Beogradu (sa letnjim računanjem vremena).
/// U bazi se namerno čuva UTC; pretvaranje se radi samo pri prikazu.
/// </summary>
public static class LokalnoVreme
{
    private static readonly TimeZoneInfo Zona = NadjiZonu();

    public static DateTime IzUtc(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zona);

    private static TimeZoneInfo NadjiZonu()
    {
        // "Europe/Belgrade" je naziv na Linux-u i novijim Windows-ima,
        // "Central Europe Standard Time" je ista zona pod Windows nazivom.
        foreach (var id in new[] { "Europe/Belgrade", "Central Europe Standard Time" })
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zona))
                return zona;
        return TimeZoneInfo.Local;
    }
}
