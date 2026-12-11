using Ambulanta.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ambulanta.Infrastructure.Persistence.Configurations;

public sealed class PacijentConfiguration : IEntityTypeConfiguration<Pacijent>
{
    public void Configure(EntityTypeBuilder<Pacijent> b)
    {
        b.ToTable("Pacijenti");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Ime).HasMaxLength(50).IsRequired();
        b.Property(x => x.Prezime).HasMaxLength(50).IsRequired();
        b.Property(x => x.Jmbg).HasMaxLength(13).IsFixedLength().IsRequired();
        b.Property(x => x.Telefon).HasMaxLength(30);
        b.Property(x => x.Email).HasMaxLength(100);
        b.Property(x => x.Adresa).HasMaxLength(200);
        b.HasIndex(x => x.Jmbg).IsUnique();
    }
}

public sealed class LekarConfiguration : IEntityTypeConfiguration<Lekar>
{
    public void Configure(EntityTypeBuilder<Lekar> b)
    {
        b.ToTable("Lekari");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Ime).HasMaxLength(50).IsRequired();
        b.Property(x => x.Prezime).HasMaxLength(50).IsRequired();
        b.Property(x => x.Specijalizacija).HasMaxLength(100).IsRequired();
        b.Property(x => x.KorisnikId).HasMaxLength(450);
        b.HasIndex(x => x.KorisnikId).IsUnique();
    }
}

public sealed class PregledConfiguration : IEntityTypeConfiguration<Pregled>
{
    public void Configure(EntityTypeBuilder<Pregled> b)
    {
        b.ToTable("Pregledi");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Anamneza).HasMaxLength(2000);
        b.Property(x => x.Dijagnoza).HasMaxLength(500);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

        // 1:N Pacijent -> Pregledi. Restrict: pacijent sa pregledima ne sme da se obriše (409).
        b.HasOne(x => x.Pacijent).WithMany(p => p.Pregledi)
            .HasForeignKey(x => x.PacijentId).OnDelete(DeleteBehavior.Restrict);

        // 1:N Lekar -> Pregledi
        b.HasOne(x => x.Lekar).WithMany(l => l.Pregledi)
            .HasForeignKey(x => x.LekarId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.DatumVreme);
    }
}

public sealed class LekConfiguration : IEntityTypeConfiguration<Lek>
{
    public void Configure(EntityTypeBuilder<Lek> b)
    {
        b.ToTable("Lekovi");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Naziv).HasMaxLength(100).IsRequired();
        b.Property(x => x.Jacina).HasMaxLength(50).IsRequired();
    }
}

/// <summary>M:N Pregled–Lek sa dodatnim podacima, kompozitni ključ (PregledId, LekId).</summary>
public sealed class TerapijaConfiguration : IEntityTypeConfiguration<Terapija>
{
    public void Configure(EntityTypeBuilder<Terapija> b)
    {
        b.ToTable("Terapije");
        b.HasKey(x => new { x.PregledId, x.LekId });
        b.Property(x => x.Doza).HasMaxLength(50).IsRequired();
        b.Property(x => x.Napomena).HasMaxLength(300);

        b.HasOne(x => x.Pregled).WithMany(p => p.Terapije)
            .HasForeignKey(x => x.PregledId).OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.Lek).WithMany(l => l.Terapije)
            .HasForeignKey(x => x.LekId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLog");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).UseIdentityColumn();
        b.Property(x => x.KorisnikId).HasMaxLength(450);
        b.Property(x => x.KorisnickoIme).HasMaxLength(256);
        b.Property(x => x.Entitet).HasMaxLength(100);
        b.Property(x => x.Kljuc).HasMaxLength(200);
        b.Property(x => x.Akcija).HasMaxLength(50);
        b.Property(x => x.IzmenjenaPolja).HasMaxLength(1000);
        b.Property(x => x.Izvor).HasMaxLength(20).IsRequired();
        b.Property(x => x.Opis).HasMaxLength(500);
        // StareVrednosti i NoveVrednosti su JSON tekst -> nvarchar(max)

        b.HasIndex(x => new { x.Entitet, x.Kljuc });
        b.HasIndex(x => x.Vreme);
    }
}
