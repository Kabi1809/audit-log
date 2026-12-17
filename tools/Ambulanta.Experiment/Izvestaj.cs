using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Ambulanta.Experiment;

/// <summary>Markdown i CSV: ocene i vremena. JSON: sadržaj audit loga, isti oblik kao GET /api/audit-log.</summary>
public static class Izvestaj
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // Isti oblik kao odgovor API-ja: camelCase imena, slova č, ć, š, ž, đ bez \u escape-a, uvučeno.
    private static readonly JsonSerializerOptions JsonOpcije = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string[] Sacuvaj(
        string folder, string rezim, string baseUrl,
        List<List<RezultatOperacije>> ponavljanja, List<BonusRezultat> bonus, List<AuditRed> auditLog)
    {
        Directory.CreateDirectory(folder);
        var oznaka = $"{rezim}_{DateTime.Now:yyyyMMdd_HHmmss}";
        var md = Path.Combine(folder, $"rezultati_{oznaka}.md");
        var csv = Path.Combine(folder, $"rezultati_{oznaka}.csv");
        var json = Path.Combine(folder, $"auditlog_{oznaka}.json");

        File.WriteAllText(md, Markdown(rezim, baseUrl, ponavljanja, bonus), new UTF8Encoding(true));
        File.WriteAllText(csv, Csv(rezim, ponavljanja), new UTF8Encoding(true));
        File.WriteAllText(json, JsonSerializer.Serialize(auditLog, JsonOpcije), new UTF8Encoding(false));
        return [md, csv, json];
    }

    private static string Markdown(string rezim, string baseUrl, List<List<RezultatOperacije>> p, List<BonusRezultat> bonus)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Rezultati eksperimenta – tema 13 (audit log), režim **{rezim}**");
        sb.AppendLine();
        sb.AppendLine($"- Vreme: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
        sb.AppendLine($"- API: {baseUrl}");
        sb.AppendLine($"- Ponavljanja: {p.Count} (pre svakog baza je vraćena u početno stanje)");
        sb.AppendLine($"- Računar: {Environment.MachineName}, {Environment.ProcessorCount} logičkih jezgara, {Environment.OSVersion}");
        sb.AppendLine();

        sb.AppendLine("## Sažetak");
        sb.AppendLine();
        sb.AppendLine("| Ponavljanje | Ostavilo trag | Ispravan oblik | Bez traga | Ukupno vreme (ms) |");
        sb.AppendLine("|---|---|---|---|---|");
        for (var i = 0; i < p.Count; i++)
        {
            var r = p[i];
            sb.AppendLine($"| {i + 1} | {r.Count(x => x.BrojRedova > 0)}/{r.Count} | {r.Count(x => x.Status == Statusi.Ok)}/{r.Count} " +
                          $"| {r.Count(x => x.Status == Statusi.NemaTraga)} | {r.Sum(x => x.Ms).ToString("F1", Inv)} |");
        }
        var isti = p.All(r => r.Select(x => x.Status).SequenceEqual(p[0].Select(x => x.Status)));
        sb.AppendLine();
        sb.AppendLine($"Statusi su isti u svim ponavljanjima: **{(isti ? "da" : "ne")}**");
        sb.AppendLine();

        sb.AppendLine("## Matrica scenarija (ponavljanje 1)");
        sb.AppendLine();
        sb.AppendLine("| # | Operacija | Korisnik | Redova u AuditLog | Izvor | Status | Šta nije u redu |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var r in p[0])
            sb.AppendLine($"| {r.Br} | {r.Opis} | {r.Korisnik} | {r.BrojRedova} | {r.Izvor ?? "–"} | {r.Status} | {(r.Problemi.Length == 0 ? "–" : r.Problemi)} |");
        sb.AppendLine();

        sb.AppendLine("## Vreme po operaciji (ms, HTTP zahtev od klijenta do odgovora)");
        sb.AppendLine();
        sb.Append("| # | Operacija |");
        for (var i = 0; i < p.Count; i++) sb.Append($" P{i + 1} |");
        sb.AppendLine(" Prosek |");
        sb.Append("|---|---|");
        for (var i = 0; i < p.Count; i++) sb.Append("---|");
        sb.AppendLine("---|");
        for (var op = 0; op < p[0].Count; op++)
        {
            sb.Append($"| {p[0][op].Br} | {p[0][op].Opis} |");
            foreach (var rep in p) sb.Append($" {rep[op].Ms.ToString("F1", Inv)} |");
            sb.AppendLine($" {p.Average(rep => rep[op].Ms).ToString("F1", Inv)} |");
        }
        sb.AppendLine();
        sb.AppendLine("Napomena: prvo ponavljanje obično je sporije (zagrevanje: JIT, EF model, konekcije).");
        sb.AppendLine();

        sb.AppendLine("## Dodatna provera: ExecuteUpdate (masovna izmena mimo ChangeTracker-a)");
        sb.AppendLine();
        sb.AppendLine("| Ponavljanje | Izmenjeno redova u bazi | Novih audit zapisa |");
        sb.AppendLine("|---|---|---|");
        for (var i = 0; i < bonus.Count; i++)
            sb.AppendLine($"| {i + 1} | {bonus[i].IzmenjenoRedova} | {bonus[i].AuditZapisa} |");

        return sb.ToString();
    }

    private static string Csv(string rezim, List<List<RezultatOperacije>> p)
    {
        var sb = new StringBuilder();
        sb.AppendLine("rezim;ponavljanje;br;operacija;korisnik;redova;izvor;status;problemi;ms");
        for (var i = 0; i < p.Count; i++)
            foreach (var r in p[i])
                sb.AppendLine(string.Join(";", rezim, i + 1, r.Br, r.Opis, r.Korisnik, r.BrojRedova,
                    r.Izvor ?? "", r.Status, r.Problemi, r.Ms.ToString("F2", Inv)));
        return sb.ToString();
    }
}
