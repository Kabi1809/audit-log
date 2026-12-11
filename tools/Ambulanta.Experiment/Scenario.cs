using System.Diagnostics;

namespace Ambulanta.Experiment;

/// <summary>Jedna operacija scenarija i šta od audita očekujemo posle nje.</summary>
public sealed record Operacija(
    int Br,
    string Opis,
    Sesija Korisnik,
    string Entitet,
    string Akcija,
    Func<Guid> Kljuc,
    Func<Task> Izvrsi);

/// <summary>
/// Unapred definisan scenario: 10 operacija, uvek istim redom, sa istim podacima.
/// Korisnik 1 = dr Petar Petrović, korisnik 2 = dr Jelena Jovanović.
/// </summary>
public sealed class Scenario(Api api, Sesija admin, Sesija k1, Sesija k2, Guid lekar1Id, Guid lekar2Id)
{
    private Guid _pacijentA, _pacijentB, _pregled1, _pregled2;
    private long _poslednjiAuditId;

    // Kind=Unspecified: šalje se bez vremenske zone, isto kao što ga unosi korisnik.
    private static readonly DateTime Sutra = DateTime.SpecifyKind(DateTime.Today.AddDays(1), DateTimeKind.Unspecified);
    private static readonly DateTime Termin1 = Sutra.AddHours(9);
    private static readonly DateTime Termin2 = Sutra.AddHours(10);

    public async Task<List<RezultatOperacije>> Izvrsi()
    {
        _poslednjiAuditId = (await NoviAuditRedovi(0)).Select(r => r.Id).DefaultIfEmpty(0).Max();

        var operacije = new List<Operacija>
        {
            new(1, "Kreiranje pacijenta A", k1, "Pacijent", "Kreiranje", () => _pacijentA,
                async () => _pacijentA = (await api.Send<IdOdgovor>(HttpMethod.Post, "api/pacijenti", k1,
                    Pacijent("Marko", "Marković", "0101990710001", "064 111 1111", "Bulevar oslobođenja 1"))).Id),

            new(2, "Kreiranje pacijenta B", k1, "Pacijent", "Kreiranje", () => _pacijentB,
                async () => _pacijentB = (await api.Send<IdOdgovor>(HttpMethod.Post, "api/pacijenti", k1,
                    Pacijent("Ana", "Anić", "1505985715002", "063 222 2222", "Futoška 5"))).Id),

            new(3, "Izmena pacijenta A", k1, "Pacijent", "Izmena", () => _pacijentA,
                () => api.Send(HttpMethod.Put, $"api/pacijenti/{_pacijentA}", k1,
                    Pacijent("Marko", "Marković", "0101990710001", "065 999 0000", "Narodnog fronta 20"))),

            new(4, "Izmena pacijenta B (drugi korisnik)", k2, "Pacijent", "Izmena", () => _pacijentB,
                () => api.Send(HttpMethod.Put, $"api/pacijenti/{_pacijentB}", k2,
                    Pacijent("Ana", "Anić-Petrović", "1505985715002", "063 222 2222", "Futoška 5"))),

            new(5, "Kreiranje pregleda 1 (pac. A)", k1, "Pregled", "Kreiranje", () => _pregled1,
                async () => _pregled1 = (await api.Send<IdOdgovor>(HttpMethod.Post, "api/pregledi", k1, new
                {
                    pacijentId = _pacijentA, lekarId = lekar1Id, datumVreme = Termin1,
                    anamneza = "Glavobolja tri dana", dijagnoza = (string?)null
                })).Id),

            new(6, "Kreiranje pregleda 2 (drugi korisnik)", k2, "Pregled", "Kreiranje", () => _pregled2,
                async () => _pregled2 = (await api.Send<IdOdgovor>(HttpMethod.Post, "api/pregledi", k2, new
                {
                    pacijentId = _pacijentB, lekarId = lekar2Id, datumVreme = Termin2,
                    anamneza = "Kašalj", dijagnoza = (string?)null
                })).Id),

            new(7, "Izmena dijagnoze pregleda 1", k1, "Pregled", "Izmena", () => _pregled1,
                () => api.Send(HttpMethod.Put, $"api/pregledi/{_pregled1}", k1, new
                {
                    datumVreme = Termin1, anamneza = "Glavobolja tri dana",
                    dijagnoza = "R51 Glavobolja", status = "Zakazan"
                })),

            new(8, "Izmena pregleda 2 (drugi korisnik)", k2, "Pregled", "Izmena", () => _pregled2,
                () => api.Send(HttpMethod.Put, $"api/pregledi/{_pregled2}", k2, new
                {
                    datumVreme = Termin2, anamneza = "Kašalj, temperatura 38",
                    dijagnoza = "J06 Akutna infekcija", status = "Zakazan"
                })),

            new(9, "Brisanje pregleda 2 (drugi korisnik)", k2, "Pregled", "Brisanje", () => _pregled2,
                () => api.Send(HttpMethod.Delete, $"api/pregledi/{_pregled2}", k2, null)),

            new(10, "Brisanje pacijenta B", k1, "Pacijent", "Brisanje", () => _pacijentB,
                () => api.Send(HttpMethod.Delete, $"api/pacijenti/{_pacijentB}", k1, null)),
        };

        var rezultati = new List<RezultatOperacije>();
        foreach (var op in operacije)
        {
            var sw = Stopwatch.StartNew();
            await op.Izvrsi();
            sw.Stop();

            var noviRedovi = await NoviAuditRedovi(_poslednjiAuditId);
            if (noviRedovi.Count > 0) _poslednjiAuditId = noviRedovi.Max(r => r.Id);

            rezultati.Add(Ocenjivac.Oceni(op, noviRedovi, sw.Elapsed.TotalMilliseconds));
        }
        return rezultati;
    }

    /// <summary>
    /// Dodatna provera (ne ulazi u 10 operacija): masovna izmena preko ExecuteUpdate.
    /// Očekivanje: redovi se menjaju, a audit ne nastaje ni u jednom režimu.
    /// </summary>
    public async Task<BonusRezultat> BonusExecuteUpdate()
    {
        var odgovor = await api.Send<ZavrsiOdgovor>(HttpMethod.Post, "api/pregledi/zavrsi-zakazane?pre=2100-01-01", admin, null);
        var noviRedovi = await NoviAuditRedovi(_poslednjiAuditId);
        return new BonusRezultat(odgovor.Izmenjeno, noviRedovi.Count);
    }

    private Task<List<AuditRed>> NoviAuditRedovi(long posleId) =>
        api.Get<List<AuditRed>>($"api/audit-log?posleId={posleId}&take=1000", admin);

    private static object Pacijent(string ime, string prezime, string jmbg, string telefon, string adresa) => new
    {
        ime, prezime, jmbg,
        datumRodjenja = new DateOnly(1990, 1, 1),
        telefon,
        email = (string?)null,
        adresa
    };
}
