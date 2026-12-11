namespace Ambulanta.Domain.Common;

/// <summary>
/// Oznaka za entitete čije izmene audit interceptor beleži.
/// Audit je "opt-in": Identity tabele (lozinke, tokeni) i sam AuditLog nisu označeni.
/// </summary>
public interface IAuditable;

/// <summary>Svojstvo se nikada ne upisuje u audit (npr. tajne vrednosti).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AuditIgnoreAttribute : Attribute;

/// <summary>Svojstvo se beleži kao promenjeno, ali se vrednost maskira ("***"), npr. JMBG.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AuditMaskAttribute : Attribute;

/// <summary>Standardni nazivi akcija u audit logu.</summary>
public static class AuditAkcije
{
    public const string Kreiranje = "Kreiranje";
    public const string Izmena = "Izmena";
    public const string Brisanje = "Brisanje";
}
