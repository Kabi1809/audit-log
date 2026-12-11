using Ambulanta.Application.Common;
using Ambulanta.Domain.Entities;
using Ambulanta.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ambulanta.Infrastructure.Persistence.Seed;

/// <summary>
/// Primenjuje migracije i ubacuje početne podatke: uloge, korisnike, lekare i lekove.
/// Lozinke su samo za lokalni razvoj.
/// </summary>
public static class DbSeeder
{
    public const string AdminEmail = "admin@ambulanta.local";

    private static readonly (string Email, string Lozinka, string ImePrezime, string Uloga, string? Specijalizacija)[] Korisnici =
    [
        (AdminEmail, "Admin123!", "Administrator Sistema", Uloge.Admin, null),
        ("petar.petrovic@ambulanta.local", "Lekar123!", "Petar Petrović", Uloge.Lekar, "Interna medicina"),
        ("jelena.jovanovic@ambulanta.local", "Lekar123!", "Jelena Jovanović", Uloge.Lekar, "Opšta medicina"),
        ("marija.markovic@ambulanta.local", "Sestra123!", "Marija Marković", Uloge.Sestra, null)
    ];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync(ct);

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var uloga in Uloge.Sve)
            if (!await roleManager.RoleExistsAsync(uloga))
                await roleManager.CreateAsync(new IdentityRole(uloga));

        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var k in Korisnici)
        {
            var korisnik = await userManager.FindByEmailAsync(k.Email);
            if (korisnik is null)
            {
                korisnik = new ApplicationUser
                {
                    UserName = k.Email,
                    Email = k.Email,
                    EmailConfirmed = true,
                    ImePrezime = k.ImePrezime
                };
                var rezultat = await userManager.CreateAsync(korisnik, k.Lozinka);
                if (!rezultat.Succeeded)
                    throw new InvalidOperationException(string.Join("; ", rezultat.Errors.Select(e => e.Description)));
                await userManager.AddToRoleAsync(korisnik, k.Uloga);
            }

            if (k.Specijalizacija is not null && !await db.Lekari.AnyAsync(l => l.KorisnikId == korisnik.Id, ct))
            {
                var delovi = k.ImePrezime.Split(' ', 2);
                db.Lekari.Add(new Lekar
                {
                    Id = Guid.CreateVersion7(),
                    Ime = delovi[0],
                    Prezime = delovi[1],
                    Specijalizacija = k.Specijalizacija,
                    KorisnikId = korisnik.Id
                });
            }
        }

        if (!await db.Lekovi.AnyAsync(ct))
        {
            db.Lekovi.AddRange(
                new Lek { Id = Guid.CreateVersion7(), Naziv = "Paracetamol", Jacina = "500 mg" },
                new Lek { Id = Guid.CreateVersion7(), Naziv = "Ibuprofen", Jacina = "400 mg" },
                new Lek { Id = Guid.CreateVersion7(), Naziv = "Amoksicilin", Jacina = "500 mg" },
                new Lek { Id = Guid.CreateVersion7(), Naziv = "Pantoprazol", Jacina = "40 mg" },
                new Lek { Id = Guid.CreateVersion7(), Naziv = "Bisoprolol", Jacina = "5 mg" });
        }

        await db.SaveChangesAsync(ct);
    }
}
