using Microsoft.AspNetCore.Identity;

namespace Ambulanta.Infrastructure.Identity;

/// <summary>
/// Korisnički nalog (Identity). NIJE IAuditable: sadrži PasswordHash i SecurityStamp,
/// koji nikada ne smeju da završe u audit logu.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string? ImePrezime { get; set; }
}
