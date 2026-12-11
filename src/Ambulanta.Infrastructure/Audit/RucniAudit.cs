using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using Ambulanta.Infrastructure.Persistence;

namespace Ambulanta.Infrastructure.Audit;

public enum AuditRezim
{
    /// <summary>Početno stanje: handleri sami (i nedosledno) pišu audit.</summary>
    Manual,

    /// <summary>Poboljšanje: audit radi isključivo SaveChanges interceptor.</summary>
    Interceptor
}

public sealed class AuditOptions
{
    public const string Sekcija = "Audit";
    public AuditRezim Mode { get; set; } = AuditRezim.Interceptor;
}

/// <summary>Ručni audit: upisuje tačno ono što mu handler prosledi (ni više ni manje).</summary>
public sealed class ManualAuditService(AppDbContext db) : IManualAuditService
{
    public void Zabelezi(RucniAuditZapis z) =>
        db.AuditLogovi.Add(new AuditLog
        {
            KorisnikId = z.KorisnikId,
            KorisnickoIme = z.KorisnickoIme,
            Vreme = z.Vreme,
            Entitet = z.Entitet,
            Kljuc = z.Kljuc,
            Akcija = z.Akcija,
            StareVrednosti = z.StareVrednosti,
            NoveVrednosti = z.NoveVrednosti,
            Opis = z.Opis,
            Izvor = "Rucni"
        });
}

/// <summary>U režimu Interceptor ručni audit ne radi ništa – "uklonjen" je.</summary>
public sealed class NoOpManualAuditService : IManualAuditService
{
    public void Zabelezi(RucniAuditZapis zapis) { }
}
