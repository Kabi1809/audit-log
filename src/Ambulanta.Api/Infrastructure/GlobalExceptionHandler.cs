using Ambulanta.Application.Common.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Ambulanta.Api.Infrastructure;

/// <summary>Pretvara izuzetke iz Application sloja u odgovarajuće HTTP statusne kodove (ProblemDetails).</summary>
public sealed class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> log)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        var (status, naslov) = ex switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Neispravan zahtev"),
            NotFoundException => (StatusCodes.Status404NotFound, "Nije pronađeno"),
            ConflictException => (StatusCodes.Status409Conflict, "Konflikt"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Neuspešna prijava"),
            _ => (StatusCodes.Status500InternalServerError, "Greška na serveru")
        };

        if (status == StatusCodes.Status500InternalServerError)
            log.LogError(ex, "Neobrađena greška");

        var pd = new ProblemDetails
        {
            Status = status,
            Title = naslov,
            Detail = ex switch
            {
                ValidationException => "Jedno ili više polja nije ispravno.",
                _ when status == StatusCodes.Status500InternalServerError => null,
                _ => ex.Message
            }
        };

        if (ex is ValidationException ve)
        {
            pd.Extensions["errors"] = ve.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        }

        http.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = pd,
            Exception = ex
        });
    }
}
