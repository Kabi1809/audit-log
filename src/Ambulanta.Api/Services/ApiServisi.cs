using System.Security.Claims;
using System.Text;
using Ambulanta.Application.Common.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Ambulanta.Api.Services;

public sealed class JwtOptions
{
    public const string Sekcija = "Jwt";
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int TrajanjeMinuta { get; set; } = 120;
}

/// <summary>Nazivi claim-ova u JWT-u (MapInboundClaims=false, pa ostaju ovakvi i pri čitanju).</summary>
public static class Claimovi
{
    public const string Sub = "sub";
    public const string Email = "email";
    public const string Name = "name";
    public const string Jti = "jti";
    public const string Role = "role";
}

/// <summary>Čita prijavljenog korisnika iz JWT claim-ova (sub, email). Koristi ga i audit interceptor.</summary>
public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    public string? KorisnikId => accessor.HttpContext?.User.FindFirst(Claimovi.Sub)?.Value;
    public string? KorisnickoIme => accessor.HttpContext?.User.FindFirst(Claimovi.Email)?.Value;
}

public sealed class JwtTokenService(IOptions<JwtOptions> opcije, TimeProvider vreme) : ITokenService
{
    public TokenRezultat Kreiraj(string korisnikId, string email, string? imePrezime, IEnumerable<string> uloge)
    {
        var o = opcije.Value;
        var sada = vreme.GetUtcNow().UtcDateTime;
        var istice = sada.AddMinutes(o.TrajanjeMinuta);

        var claims = new List<Claim>
        {
            new(Claimovi.Sub, korisnikId),
            new(Claimovi.Email, email),
            new(Claimovi.Name, imePrezime ?? email),
            new(Claimovi.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(uloge.Select(u => new Claim(Claimovi.Role, u)));

        var opis = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = o.Issuer,
            Audience = o.Audience,
            IssuedAt = sada,
            NotBefore = sada,
            Expires = istice,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.Key)), SecurityAlgorithms.HmacSha256)
        };

        return new TokenRezultat(new JsonWebTokenHandler().CreateToken(opis), istice);
    }
}
