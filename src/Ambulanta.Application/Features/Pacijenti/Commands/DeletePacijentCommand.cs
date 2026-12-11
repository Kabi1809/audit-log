using Ambulanta.Application.Common.Exceptions;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using FluentValidation;
using MediatR;

namespace Ambulanta.Application.Features.Pacijenti.Commands;

public sealed record DeletePacijentCommand(Guid Id) : IRequest;

public sealed class DeletePacijentCommandValidator : AbstractValidator<DeletePacijentCommand>
{
    public DeletePacijentCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

public sealed class DeletePacijentCommandHandler(IUnitOfWork uow) : IRequestHandler<DeletePacijentCommand>
{
    public async Task Handle(DeletePacijentCommand r, CancellationToken ct)
    {
        var pacijent = await uow.Pacijenti.GetByIdAsync(r.Id, ct)
            ?? throw new NotFoundException(nameof(Pacijent), r.Id);

        if (await uow.Pacijenti.ImaPregledeAsync(r.Id, ct))
            throw new ConflictException("Pacijent ima evidentirane preglede i ne može da se obriše.");

        uow.Pacijenti.Remove(pacijent);

        // ── RUČNI AUDIT (početno stanje) ──────────────────────────────────────
        // Ovde je audit ZABORAVLJEN. Brisanje pacijenta ne ostavlja nikakav trag.
        // ──────────────────────────────────────────────────────────────────────

        await uow.SaveChangesAsync(ct);
    }
}
