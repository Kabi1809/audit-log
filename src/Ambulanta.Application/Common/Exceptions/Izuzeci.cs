namespace Ambulanta.Application.Common.Exceptions;

/// <summary>404 Not Found</summary>
public sealed class NotFoundException(string entitet, object kljuc)
    : Exception($"{entitet} sa ključem '{kljuc}' ne postoji.");

/// <summary>409 Conflict</summary>
public sealed class ConflictException(string poruka) : Exception(poruka);

/// <summary>401 Unauthorized</summary>
public sealed class UnauthorizedException(string poruka) : Exception(poruka);
