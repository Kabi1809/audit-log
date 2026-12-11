using Ambulanta.Application.Features.Auth;
using Ambulanta.Domain.Entities;

namespace Ambulanta.Application.Common.Interfaces;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<T>> GetAllAsync(CancellationToken ct = default);
    void Add(T entity);
    void Remove(T entity);
}

public interface IPacijentRepository : IRepository<Pacijent>
{
    Task<List<Pacijent>> PretraziAsync(string? upit, CancellationToken ct);
    Task<Pacijent?> GetSaPregledimaAsync(Guid id, CancellationToken ct);
    Task<bool> JmbgPostojiAsync(string jmbg, Guid? osimId, CancellationToken ct);
    Task<bool> ImaPregledeAsync(Guid id, CancellationToken ct);
}

public interface IPregledRepository : IRepository<Pregled>
{
    Task<List<Pregled>> GetListuAsync(Guid? pacijentId, CancellationToken ct);
    Task<Pregled?> GetDetaljeAsync(Guid id, CancellationToken ct);
    Task<Terapija?> GetTerapijuAsync(Guid pregledId, Guid lekId, CancellationToken ct);
    void DodajTerapiju(Terapija terapija);
    void UkloniTerapiju(Terapija terapija);

    /// <summary>
    /// Masovna izmena preko ExecuteUpdate – ide direktno u bazu, mimo ChangeTracker-a,
    /// pa je audit interceptor NE VIDI (demonstracija ograničenja teme 13).
    /// </summary>
    Task<int> ZavrsiZakazanePreAsync(DateTime granica, CancellationToken ct);
}

public interface ILekarRepository : IRepository<Lekar>;

public interface ILekRepository : IRepository<Lek>;

public interface IAuditLogRepository
{
    Task<List<AuditLog>> PretraziAsync(string? entitet, string? kljuc, long? posleId, int take, CancellationToken ct);
}

public interface IUnitOfWork
{
    IPacijentRepository Pacijenti { get; }
    IPregledRepository Pregledi { get; }
    ILekarRepository Lekari { get; }
    ILekRepository Lekovi { get; }
    IAuditLogRepository AuditLog { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>Ko je trenutno prijavljen (čita se iz JWT claim-ova).</summary>
public interface ICurrentUserService
{
    string? KorisnikId { get; }
    string? KorisnickoIme { get; }
}

public sealed record TokenRezultat(string Token, DateTime IsticeUtc);

public interface ITokenService
{
    TokenRezultat Kreiraj(string korisnikId, string email, string? imePrezime, IEnumerable<string> uloge);
}

public interface IAuthService
{
    Task<LoginOdgovor?> PrijaviAsync(string email, string lozinka, CancellationToken ct);
}

/// <summary>Pomoćne operacije za eksperiment (samo Development okruženje).</summary>
public interface IDevDataService
{
    string AuditRezim { get; }
    Task ResetujAsync(CancellationToken ct);
}
