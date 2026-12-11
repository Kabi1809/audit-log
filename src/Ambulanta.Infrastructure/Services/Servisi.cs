using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Application.Features.Auth;
using Ambulanta.Infrastructure.Audit;
using Ambulanta.Infrastructure.Identity;
using Ambulanta.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Ambulanta.Infrastructure.Services;

public sealed class AuthService(UserManager<ApplicationUser> korisnici, ITokenService tokeni) : IAuthService
{
    public async Task<LoginOdgovor?> PrijaviAsync(string email, string lozinka, CancellationToken ct)
    {
        var korisnik = await korisnici.FindByEmailAsync(email);
        if (korisnik is null || !await korisnici.CheckPasswordAsync(korisnik, lozinka))
            return null;

        var uloge = await korisnici.GetRolesAsync(korisnik);
        var token = tokeni.Kreiraj(korisnik.Id, korisnik.Email!, korisnik.ImePrezime, uloge);
        return new LoginOdgovor(token.Token, token.IsticeUtc, korisnik.Email!, korisnik.ImePrezime, uloge.ToList());
    }
}

/// <summary>
/// Vraća bazu u početno stanje pre svakog ponavljanja eksperimenta.
/// Namerno koristi ExecuteDelete: brisanje test podataka ne treba da ostavi audit trag.
/// </summary>
public sealed class DevDataService(AppDbContext db, IOptions<AuditOptions> opcije) : IDevDataService
{
    public string AuditRezim => opcije.Value.Mode.ToString();

    public async Task ResetujAsync(CancellationToken ct)
    {
        await db.Terapije.ExecuteDeleteAsync(ct);
        await db.Pregledi.ExecuteDeleteAsync(ct);
        await db.Pacijenti.ExecuteDeleteAsync(ct);
        await db.AuditLogovi.ExecuteDeleteAsync(ct);
    }
}
