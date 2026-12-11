namespace Ambulanta.Application.Common.Interfaces;

/// <summary>
/// POČETNO STANJE TEME 13: ručni audit koji pojedini handleri pozivaju sami.
/// Svaki handler sam odlučuje šta će upisati, pa su zapisi različitog oblika,
/// a neki handleri ga uopšte ne pozivaju.
///
/// U režimu "Interceptor" registruje se prazna implementacija (NoOp), tako da se
/// isti kod koristi za oba merenja, a audit radi isključivo interceptor.
/// </summary>
public interface IManualAuditService
{
    void Zabelezi(RucniAuditZapis zapis);
}

public sealed class RucniAuditZapis
{
    public string? KorisnikId { get; init; }
    public string? KorisnickoIme { get; init; }
    public DateTime Vreme { get; init; }
    public string? Entitet { get; init; }
    public string? Kljuc { get; init; }
    public string? Akcija { get; init; }
    public string? StareVrednosti { get; init; }
    public string? NoveVrednosti { get; init; }
    public string? Opis { get; init; }
}
