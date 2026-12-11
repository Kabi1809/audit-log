namespace Ambulanta.Experiment;

public static class Statusi
{
    public const string Ok = "OK";
    public const string Nepotpun = "NEPOTPUN";
    public const string NemaTraga = "NEMA TRAGA";
}

public sealed record RezultatOperacije(
    int Br, string Opis, string Korisnik, int BrojRedova, string Status, string Problemi, double Ms, string? Izvor);

public sealed record BonusRezultat(int IzmenjenoRedova, int AuditZapisa);

/// <summary>
/// Pravila "ispravnog oblika" traga – definisana unapred, ista za oba režima:
///  1. upisan ID korisnika i korisničko ime, i to baš onog ko je uradio operaciju,
///  2. vreme u UTC,
///  3. naziv entiteta tačno kao u modelu ("Pacijent", "Pregled"),
///  4. ključ zapisa,
///  5. standardna akcija: Kreiranje / Izmena / Brisanje,
///  6. vrednosti: Kreiranje -> nove; Izmena -> stare i nove; Brisanje -> stare.
/// </summary>
public static class Ocenjivac
{
    public static RezultatOperacije Oceni(Operacija op, List<AuditRed> noviRedovi, double ms)
    {
        var kljuc = op.Kljuc().ToString();

        // Glavni red: isti entitet i ključ; ako ga nema, bilo koji red za taj entitet; pa bilo koji.
        var red = noviRedovi.FirstOrDefault(r => Jednako(r.Entitet, op.Entitet) && Jednako(r.Kljuc, kljuc))
                  ?? noviRedovi.FirstOrDefault(r => Jednako(r.Entitet, op.Entitet))
                  ?? noviRedovi.FirstOrDefault();

        if (red is null)
            return new(op.Br, op.Opis, op.Korisnik.Oznaka, 0, Statusi.NemaTraga, "", ms, null);

        var problemi = new List<string>();

        if (string.IsNullOrEmpty(red.KorisnikId)) problemi.Add("nema ID korisnika");
        if (string.IsNullOrEmpty(red.KorisnickoIme)) problemi.Add("nema korisnika");
        else if (!Jednako(red.KorisnickoIme, op.Korisnik.Email)) problemi.Add($"pogrešan korisnik '{red.KorisnickoIme}'");

        if (Math.Abs((red.VremeUtc - DateTime.UtcNow).TotalMinutes) > 5) problemi.Add("vreme nije UTC");

        if (red.Entitet != op.Entitet) problemi.Add($"entitet '{red.Entitet ?? "-"}'");

        if (string.IsNullOrEmpty(red.Kljuc)) problemi.Add("nema ključa");
        else if (!Jednako(red.Kljuc, kljuc)) problemi.Add("pogrešan ključ");

        if (red.Akcija != op.Akcija) problemi.Add($"akcija '{red.Akcija ?? "-"}'");

        var imaStare = !string.IsNullOrEmpty(red.StareVrednosti);
        var imaNove = !string.IsNullOrEmpty(red.NoveVrednosti);
        switch (op.Akcija)
        {
            case "Kreiranje" when !imaNove: problemi.Add("nema novih vrednosti"); break;
            case "Izmena" when !imaStare || !imaNove: problemi.Add("nema starih/novih vrednosti"); break;
            case "Brisanje" when !imaStare: problemi.Add("nema obrisanih vrednosti"); break;
        }

        return new(op.Br, op.Opis, op.Korisnik.Oznaka, noviRedovi.Count,
            problemi.Count == 0 ? Statusi.Ok : Statusi.Nepotpun,
            string.Join("; ", problemi), ms, red.Izvor);
    }

    private static bool Jednako(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
