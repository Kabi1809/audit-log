using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using Ambulanta.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ambulanta.Infrastructure.Repositories;

public class Repository<T>(AppDbContext db) : IRepository<T> where T : class
{
    protected readonly AppDbContext Db = db;
    protected DbSet<T> Set => Db.Set<T>();

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await Set.FindAsync(new object?[] { id }, ct);

    public Task<List<T>> GetAllAsync(CancellationToken ct = default) =>
        Set.AsNoTracking().ToListAsync(ct);

    public void Add(T entity) => Set.Add(entity);

    public void Remove(T entity) => Set.Remove(entity);
}

public sealed class PacijentRepository(AppDbContext db) : Repository<Pacijent>(db), IPacijentRepository
{
    public Task<List<Pacijent>> PretraziAsync(string? upit, CancellationToken ct)
    {
        var q = Set.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(upit))
        {
            var u = upit.Trim();
            q = q.Where(p => p.Ime.Contains(u) || p.Prezime.Contains(u) || p.Jmbg.StartsWith(u));
        }
        return q.OrderBy(p => p.Prezime).ThenBy(p => p.Ime).ToListAsync(ct);
    }

    public Task<Pacijent?> GetSaPregledimaAsync(Guid id, CancellationToken ct) =>
        Set.AsNoTracking()
            .Include(p => p.Pregledi).ThenInclude(x => x.Lekar)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> JmbgPostojiAsync(string jmbg, Guid? osimId, CancellationToken ct) =>
        Set.AnyAsync(p => p.Jmbg == jmbg && (osimId == null || p.Id != osimId), ct);

    public Task<bool> ImaPregledeAsync(Guid id, CancellationToken ct) =>
        Db.Pregledi.AnyAsync(p => p.PacijentId == id, ct);
}

public sealed class PregledRepository(AppDbContext db) : Repository<Pregled>(db), IPregledRepository
{
    public Task<List<Pregled>> GetListuAsync(Guid? pacijentId, CancellationToken ct)
    {
        var q = Set.AsNoTracking()
            .Include(p => p.Pacijent)
            .Include(p => p.Lekar)
            .Include(p => p.Terapije).ThenInclude(t => t.Lek)
            .AsSplitQuery()
            .AsQueryable();

        if (pacijentId is not null)
            q = q.Where(p => p.PacijentId == pacijentId);

        return q.OrderByDescending(p => p.DatumVreme).ToListAsync(ct);
    }

    /// <summary>Praćeno (tracked) učitavanje – koristi se i za brisanje, da bi EF video i terapije.</summary>
    public Task<Pregled?> GetDetaljeAsync(Guid id, CancellationToken ct) =>
        Set.Include(p => p.Pacijent)
            .Include(p => p.Lekar)
            .Include(p => p.Terapije).ThenInclude(t => t.Lek)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<Terapija?> GetTerapijuAsync(Guid pregledId, Guid lekId, CancellationToken ct) =>
        await Db.Terapije.FindAsync(new object?[] { pregledId, lekId }, ct);

    public void DodajTerapiju(Terapija terapija) => Db.Terapije.Add(terapija);

    public void UkloniTerapiju(Terapija terapija) => Db.Terapije.Remove(terapija);

    public Task<int> ZavrsiZakazanePreAsync(DateTime granica, CancellationToken ct) =>
        Set.Where(p => p.Status == StatusPregleda.Zakazan && p.DatumVreme < granica)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, StatusPregleda.Zavrsen), ct);
}

public sealed class LekarRepository(AppDbContext db) : Repository<Lekar>(db), ILekarRepository;

public sealed class LekRepository(AppDbContext db) : Repository<Lek>(db), ILekRepository;

public sealed class AuditLogRepository(AppDbContext db) : IAuditLogRepository
{
    public Task<List<AuditLog>> PretraziAsync(string? entitet, string? kljuc, long? posleId, int take, CancellationToken ct)
    {
        var q = db.AuditLogovi.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(entitet)) q = q.Where(a => a.Entitet == entitet);
        if (!string.IsNullOrWhiteSpace(kljuc)) q = q.Where(a => a.Kljuc == kljuc);

        if (posleId is not null)
            return q.Where(a => a.Id > posleId).OrderBy(a => a.Id).Take(take).ToListAsync(ct);

        return q.OrderByDescending(a => a.Id).Take(take).ToListAsync(ct);
    }
}

public sealed class UnitOfWork(
    AppDbContext db,
    IPacijentRepository pacijenti,
    IPregledRepository pregledi,
    ILekarRepository lekari,
    ILekRepository lekovi,
    IAuditLogRepository auditLog) : IUnitOfWork
{
    public IPacijentRepository Pacijenti => pacijenti;
    public IPregledRepository Pregledi => pregledi;
    public ILekarRepository Lekari => lekari;
    public ILekRepository Lekovi => lekovi;
    public IAuditLogRepository AuditLog => auditLog;

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
