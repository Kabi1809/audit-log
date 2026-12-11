using FluentValidation;
using MediatR;

namespace Ambulanta.Application.Common.Behaviors;

/// <summary>
/// MediatR pipeline: svaki Command/Query prolazi kroz svoje FluentValidation validatore
/// pre nego što stigne do handlera. Greška -> ValidationException -> 400 Bad Request.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validatori)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (!validatori.Any())
            return await next();

        var kontekst = new ValidationContext<TRequest>(request);
        var rezultati = await Task.WhenAll(validatori.Select(v => v.ValidateAsync(kontekst, cancellationToken)));
        var greske = rezultati.SelectMany(r => r.Errors).Where(g => g is not null).ToList();

        if (greske.Count != 0)
            throw new ValidationException(greske);

        return await next();
    }
}
