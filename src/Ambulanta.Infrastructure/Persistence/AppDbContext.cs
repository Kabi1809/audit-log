using Ambulanta.Domain.Entities;
using Ambulanta.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Ambulanta.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Pacijent> Pacijenti => Set<Pacijent>();
    public DbSet<Lekar> Lekari => Set<Lekar>();
    public DbSet<Pregled> Pregledi => Set<Pregled>();
    public DbSet<Lek> Lekovi => Set<Lek>();
    public DbSet<Terapija> Terapije => Set<Terapija>();
    public DbSet<AuditLog> AuditLogovi => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
