using Ambulanta.Domain.Common;

namespace Ambulanta.Domain.Entities;

public enum StatusPregleda
{
    Zakazan,
    Zavrsen,
    Otkazan
}

/// <summary>Pacijent ambulante. Veza 1:N ka Pregledima.</summary>
public class Pacijent : IAuditable
{
    public Guid Id { get; set; }
    public string Ime { get; set; } = string.Empty;
    public string Prezime { get; set; } = string.Empty;

    [AuditMask]
    public string Jmbg { get; set; } = string.Empty;

    public DateOnly DatumRodjenja { get; set; }
    public string? Telefon { get; set; }
    public string? Email { get; set; }
    public string? Adresa { get; set; }

    public ICollection<Pregled> Pregledi { get; set; } = new List<Pregled>();
}

/// <summary>Lekar je povezan sa nalogom (Identity korisnikom) preko KorisnikId. Veza 1:N ka Pregledima.</summary>
public class Lekar : IAuditable
{
    public Guid Id { get; set; }
    public string Ime { get; set; } = string.Empty;
    public string Prezime { get; set; } = string.Empty;
    public string Specijalizacija { get; set; } = string.Empty;
    public string? KorisnikId { get; set; }

    public ICollection<Pregled> Pregledi { get; set; } = new List<Pregled>();
}

public class Pregled : IAuditable
{
    public Guid Id { get; set; }

    public Guid PacijentId { get; set; }
    public Pacijent Pacijent { get; set; } = null!;

    public Guid LekarId { get; set; }
    public Lekar Lekar { get; set; } = null!;

    public DateTime DatumVreme { get; set; }
    public string? Anamneza { get; set; }
    public string? Dijagnoza { get; set; }
    public StatusPregleda Status { get; set; } = StatusPregleda.Zakazan;

    /// <summary>M:N veza Pregled–Lek sa dodatnim podacima (Terapija).</summary>
    public ICollection<Terapija> Terapije { get; set; } = new List<Terapija>();
}

public class Lek : IAuditable
{
    public Guid Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
    public string Jacina { get; set; } = string.Empty;

    public ICollection<Terapija> Terapije { get; set; } = new List<Terapija>();
}

/// <summary>Spojna tabela M:N (Pregled–Lek) sa dodatnim podacima: doza, učestalost, trajanje.</summary>
public class Terapija : IAuditable
{
    public Guid PregledId { get; set; }
    public Pregled Pregled { get; set; } = null!;

    public Guid LekId { get; set; }
    public Lek Lek { get; set; } = null!;

    public string Doza { get; set; } = string.Empty;
    public int DnevnoPuta { get; set; }
    public int TrajanjeDana { get; set; }
    public string? Napomena { get; set; }
}

/// <summary>
/// Jedan red audit loga. Kolone su namerno nullable: u početnoj verziji (ručni audit)
/// handleri popunjavaju različita polja, pa se vidi da trag nije uvek istog oblika.
/// </summary>
public class AuditLog
{
    public long Id { get; set; }
    public string? KorisnikId { get; set; }
    public string? KorisnickoIme { get; set; }
    public DateTime Vreme { get; set; }
    public string? Entitet { get; set; }
    public string? Kljuc { get; set; }
    public string? Akcija { get; set; }
    public string? StareVrednosti { get; set; }
    public string? NoveVrednosti { get; set; }
    public string? IzmenjenaPolja { get; set; }

    /// <summary>"Interceptor" ili "Rucni".</summary>
    public string Izvor { get; set; } = string.Empty;

    /// <summary>Slobodan tekst – koriste ga samo ručni zapisi.</summary>
    public string? Opis { get; set; }
}
