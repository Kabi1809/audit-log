namespace Ambulanta.Application.Features.Auth;

public sealed record LoginOdgovor(string Token, DateTime IsticeUtc, string Email, string? ImePrezime, List<string> Uloge);
