// ════════════════════════════════════════════════════════════════════════════
// Eksperiment za temu 13 (audit log)
//
// Pokreće istih 10 operacija (kreiranje, izmena, brisanje nad Pacijentom i Pregledom,
// deo kao drugi korisnik) i za svaku proverava:
//   • da li je ostavila trag u AuditLog-u,
//   • da li je trag ispravnog i istog oblika (korisnik, vreme UTC, entitet, ključ,
//     standardna akcija, stare/nove vrednosti).
// Svako ponavljanje počinje od iste (resetovane) baze. Rezultat ide u ./rezultati.
//
// Upotreba:
//   dotnet run --project tools/Ambulanta.Experiment -- [http://localhost:5080] [--ponavljanja=3] [--izlaz=rezultati]
// API mora već da radi (u režimu Manual ili Interceptor).
// ════════════════════════════════════════════════════════════════════════════

using System.Text.Json;
using System.Text.Json.Serialization;
using Ambulanta.Experiment;

var baseUrl = args.FirstOrDefault(a => a.StartsWith("http", StringComparison.OrdinalIgnoreCase)) ?? "http://localhost:5080";
var ponavljanja = int.TryParse(Arg("--ponavljanja="), out var n) && n > 0 ? n : 3;
var izlaz = Path.GetFullPath(Arg("--izlaz=") ?? "rezultati");

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
using var http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(30) };
var api = new Api(http, json);

Console.WriteLine($"API: {baseUrl}");
var admin = await api.Login(Korisnici.Admin, Korisnici.AdminLozinka);
var info = await api.Get<DevInfo>("api/dev/info", admin);
Console.WriteLine($"Audit režim: {info.AuditRezim}   Ponavljanja: {ponavljanja}");
Console.WriteLine();

var lekar1 = await api.Login(Korisnici.Petar, Korisnici.LekarLozinka);
var lekar2 = await api.Login(Korisnici.Jelena, Korisnici.LekarLozinka);
var lekari = await api.Get<List<LekarDto>>("api/lekari", admin);
var lekarPetar = lekari.Single(l => l.Ime == "Petar").Id;
var lekarJelena = lekari.Single(l => l.Ime == "Jelena").Id;

var svaPonavljanja = new List<List<RezultatOperacije>>();
var bonus = new List<BonusRezultat>();

for (var i = 1; i <= ponavljanja; i++)
{
    await api.Send(HttpMethod.Post, "api/dev/reset", admin, null);

    var scenario = new Scenario(api, admin, lekar1, lekar2, lekarPetar, lekarJelena);
    var rezultati = await scenario.Izvrsi();
    svaPonavljanja.Add(rezultati);
    bonus.Add(await scenario.BonusExecuteUpdate());

    Console.WriteLine($"── Ponavljanje {i} ─────────────────────────────────────────────");
    foreach (var r in rezultati)
        Console.WriteLine($"{r.Br,2}. {r.Opis,-32} {r.Korisnik,-8} redova={r.BrojRedova}  {r.Status,-11} {r.Ms,7:F1} ms  {r.Problemi}");
    Console.WriteLine($"   Trag: {rezultati.Count(r => r.BrojRedova > 0)}/10   Ispravan oblik: {rezultati.Count(r => r.Status == Statusi.Ok)}/10");
    Console.WriteLine();
}

// Sadržaj audit loga posle poslednjeg ponavljanja: isto što admin vidi na GET /api/audit-log.
var auditLog = (await api.Get<List<AuditRed>>("api/audit-log?take=1000", admin)).OrderBy(r => r.Id).ToList();

Console.WriteLine($"── Audit log na kraju (ponavljanje {ponavljanja}, {auditLog.Count} redova) ─────────────");
var rb = 0;
foreach (var r in auditLog)
{
    rb++;
    var korisnik = r.KorisnickoIme?.Split('@')[0] ?? "(nema)";
    var detalj = r.IzmenjenaPolja ?? r.Opis ?? "";
    Console.WriteLine($"{rb,2}. {r.Vreme:HH:mm:ss}  {korisnik,-18} {r.Entitet ?? "-",-9} {r.Akcija ?? "-",-10} {detalj}");
}
Console.WriteLine();

var fajlovi = Izvestaj.Sacuvaj(izlaz, info.AuditRezim, baseUrl, svaPonavljanja, bonus, auditLog);
Console.WriteLine("Izveštaj sačuvan:");
foreach (var f in fajlovi) Console.WriteLine($"  {f}");

string? Arg(string prefiks) =>
    args.FirstOrDefault(a => a.StartsWith(prefiks, StringComparison.OrdinalIgnoreCase))?[prefiks.Length..];
