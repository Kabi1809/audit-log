using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Ambulanta.Experiment;

public static class Korisnici
{
    public const string Admin = "admin@ambulanta.local";
    public const string AdminLozinka = "Admin123!";
    public const string Petar = "petar.petrovic@ambulanta.local";
    public const string Jelena = "jelena.jovanovic@ambulanta.local";
    public const string LekarLozinka = "Lekar123!";
}

public sealed record Sesija(string Token, string Email, string Oznaka);

public sealed record DevInfo(string AuditRezim, string Okruzenje);
public sealed record LoginOdgovor(string Token, DateTime IsticeUtc, string Email);
public sealed record LekarDto(Guid Id, string Ime, string Prezime);
public sealed record IdOdgovor(Guid Id);
public sealed record ZavrsiOdgovor(int Izmenjeno);

public sealed record AuditRed(
    long Id, string? KorisnikId, string? KorisnickoIme, DateTime Vreme, DateTime VremeUtc,
    string? Entitet, string? Kljuc, string? Akcija,
    string? StareVrednosti, string? NoveVrednosti, string? IzmenjenaPolja,
    string Izvor, string? Opis);

/// <summary>Tanak HTTP klijent: svaka greška (status != 2xx) prekida eksperiment sa porukom servera.</summary>
public sealed class Api(HttpClient http, JsonSerializerOptions json)
{
    public async Task<Sesija> Login(string email, string lozinka)
    {
        var odgovor = await http.PostAsJsonAsync("api/auth/login", new { email, lozinka }, json);
        await Proveri(odgovor, "POST api/auth/login");
        var login = (await odgovor.Content.ReadFromJsonAsync<LoginOdgovor>(json))!;
        return new Sesija(login.Token, email, email.Split('@')[0].Split('.')[0]);
    }

    public async Task<HttpResponseMessage> Send(HttpMethod metod, string url, Sesija sesija, object? telo)
    {
        using var zahtev = new HttpRequestMessage(metod, url);
        zahtev.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sesija.Token);
        if (telo is not null)
            zahtev.Content = JsonContent.Create(telo, options: json);

        var odgovor = await http.SendAsync(zahtev);
        await Proveri(odgovor, $"{metod} {url}");
        return odgovor;
    }

    public async Task<T> Send<T>(HttpMethod metod, string url, Sesija sesija, object? telo)
    {
        var odgovor = await Send(metod, url, sesija, telo);
        return (await odgovor.Content.ReadFromJsonAsync<T>(json))!;
    }

    public Task<T> Get<T>(string url, Sesija sesija) => Send<T>(HttpMethod.Get, url, sesija, null);

    private static async Task Proveri(HttpResponseMessage odgovor, string opis)
    {
        if (odgovor.IsSuccessStatusCode) return;
        var telo = await odgovor.Content.ReadAsStringAsync();
        throw new InvalidOperationException($"{opis} -> {(int)odgovor.StatusCode} {odgovor.StatusCode}\n{telo}");
    }
}
