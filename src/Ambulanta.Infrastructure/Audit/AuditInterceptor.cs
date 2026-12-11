using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Common;
using Ambulanta.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ambulanta.Infrastructure.Audit;

/// <summary>
/// ═══ SRŽ TEME 13 ═══
/// EF Core SaveChanges interceptor: pre svakog SaveChanges prolazi kroz ChangeTracker i
/// za svaki dodat, izmenjen ili obrisan IAuditable entitet dodaje red u AuditLog.
///
/// Zašto ovako:
///  • Jedno mesto umesto ručnog koda u svakom handleru – nemoguće je "zaboraviti" audit.
///  • Audit redovi se dodaju u ISTI SaveChanges, dakle u istu transakciju:
///    ili se sačuva i izmena i trag, ili ništa.
///  • Svi redovi su istog oblika: korisnik, vreme (UTC), entitet, ključ, akcija,
///    stare i nove vrednosti (JSON) i spisak izmenjenih polja.
///
/// Ograničenja (za prezentaciju):
///  • Ne vidi ExecuteUpdate/ExecuteDelete, FromSql/ExecuteSql i izmene direktno u bazi.
///  • Ne vidi kaskadno brisanje koje radi baza ako zavisni redovi nisu učitani.
///  • Ključ mora biti poznat pre upisa (zato Guid ključevi generisani u aplikaciji).
/// </summary>
public sealed class AuditInterceptor(ICurrentUserService korisnik, TimeProvider vreme) : SaveChangesInterceptor
{
    public const string NazivIzvora = "Interceptor";
    private const string Maska = "***";

    private static readonly JsonSerializerOptions JsonOpcije = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        DodajAuditZapise(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        DodajAuditZapise(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void DodajAuditZapise(DbContext? context)
    {
        if (context is null) return;

        context.ChangeTracker.DetectChanges();

        var sada = vreme.GetUtcNow().UtcDateTime;
        var korisnikId = korisnik.KorisnikId ?? "system";
        var korisnickoIme = korisnik.KorisnickoIme ?? "system";

        var zapisi = context.ChangeTracker.Entries()
            .Where(e => e.Entity is IAuditable
                        && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => NapraviZapis(e, sada, korisnikId, korisnickoIme))
            .OfType<AuditLog>()
            .ToList(); // ToList pre AddRange: ne menjamo ChangeTracker dok ga čitamo

        if (zapisi.Count > 0)
            context.Set<AuditLog>().AddRange(zapisi);
    }

    private static AuditLog? NapraviZapis(EntityEntry entry, DateTime sada, string korisnikId, string korisnickoIme)
    {
        var stare = new Dictionary<string, object?>();
        var nove = new Dictionary<string, object?>();
        var izmenjena = new List<string>();

        foreach (var prop in entry.Properties)
        {
            var info = prop.Metadata.PropertyInfo;
            if (info is not null && info.IsDefined(typeof(AuditIgnoreAttribute))) continue;

            var maskiraj = info is not null && info.IsDefined(typeof(AuditMaskAttribute));
            var ime = prop.Metadata.Name;

            switch (entry.State)
            {
                case EntityState.Added:
                    nove[ime] = Vrednost(prop.CurrentValue, maskiraj);
                    break;

                case EntityState.Deleted:
                    stare[ime] = Vrednost(prop.OriginalValue, maskiraj);
                    break;

                case EntityState.Modified when prop.IsModified && !Equals(prop.OriginalValue, prop.CurrentValue):
                    stare[ime] = Vrednost(prop.OriginalValue, maskiraj);
                    nove[ime] = Vrednost(prop.CurrentValue, maskiraj);
                    izmenjena.Add(ime);
                    break;
            }
        }

        // PUT koji ništa nije promenio ne pravi prazan audit red.
        if (entry.State == EntityState.Modified && izmenjena.Count == 0)
            return null;

        return new AuditLog
        {
            KorisnikId = korisnikId,
            KorisnickoIme = korisnickoIme,
            Vreme = sada,
            Entitet = entry.Metadata.ClrType.Name,
            Kljuc = Kljuc(entry),
            Akcija = entry.State switch
            {
                EntityState.Added => AuditAkcije.Kreiranje,
                EntityState.Modified => AuditAkcije.Izmena,
                _ => AuditAkcije.Brisanje
            },
            StareVrednosti = stare.Count == 0 ? null : JsonSerializer.Serialize(stare, JsonOpcije),
            NoveVrednosti = nove.Count == 0 ? null : JsonSerializer.Serialize(nove, JsonOpcije),
            IzmenjenaPolja = izmenjena.Count == 0 ? null : string.Join(",", izmenjena),
            Izvor = NazivIzvora
        };
    }

    private static object? Vrednost(object? vrednost, bool maskiraj) =>
        maskiraj && vrednost is not null ? Maska : vrednost;

    /// <summary>Jednostavan ključ -> "vrednost"; kompozitni -> "PregledId=...;LekId=...".</summary>
    private static string Kljuc(EntityEntry entry)
    {
        var pk = entry.Metadata.FindPrimaryKey();
        if (pk is null) return string.Empty;

        if (pk.Properties.Count == 1)
            return entry.Property(pk.Properties[0].Name).CurrentValue?.ToString() ?? string.Empty;

        return string.Join(";", pk.Properties.Select(p => $"{p.Name}={entry.Property(p.Name).CurrentValue}"));
    }
}
