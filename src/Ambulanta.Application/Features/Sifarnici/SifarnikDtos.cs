namespace Ambulanta.Application.Features.Sifarnici;

public sealed record LekarDto(Guid Id, string Ime, string Prezime, string Specijalizacija);
public sealed record LekDto(Guid Id, string Naziv, string Jacina);
