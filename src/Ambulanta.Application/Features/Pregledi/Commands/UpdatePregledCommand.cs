using Ambulanta.Application.Common.Exceptions;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using FluentValidation;
using MediatR;

namespace Ambulanta.Application.Features.Pregledi.Commands;

public sealed record UpdatePregledCommand(
    Guid Id, DateTime DatumVreme, string? Anamneza, string? Dijagnoza, StatusPregleda Status) : IRequest;

public sealed class UpdatePregledCommandValidator : AbstractValidator<UpdatePregledCommand>
{
    public UpdatePregledCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.DatumVreme).NotEmpty();
        RuleFor(x => x.Anamneza).MaximumLength(2000);
        RuleFor(x => x.Dijagnoza).MaximumLength(500);
        RuleFor(x => x.Status).IsInEnum();
    }
}

public sealed class UpdatePregledCommandHandler(IUnitOfWork uow) : IRequestHandler<UpdatePregledCommand>
{
    public async Task Handle(UpdatePregledCommand r, CancellationToken ct)
    {
        var pregled = await uow.Pregledi.GetByIdAsync(r.Id, ct)
            ?? throw new NotFoundException(nameof(Pregled), r.Id);

        pregled.DatumVreme = r.DatumVreme;
        pregled.Anamneza = r.Anamneza;
        pregled.Dijagnoza = r.Dijagnoza;
        pregled.Status = r.Status;

        // ── RUČNI AUDIT (početno stanje) ──────────────────────────────────────
        // ZABORAVLJEN. Izmena dijagnoze ne ostavlja trag.
        // ──────────────────────────────────────────────────────────────────────

        await uow.SaveChangesAsync(ct);
    }
}
