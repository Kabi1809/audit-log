using Ambulanta.Application.Common.Exceptions;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using MediatR;

namespace Ambulanta.Application.Features.Pregledi.Commands;

public sealed record UkloniTerapijuCommand(Guid PregledId, Guid LekId) : IRequest;

public sealed class UkloniTerapijuCommandHandler(IUnitOfWork uow) : IRequestHandler<UkloniTerapijuCommand>
{
    public async Task Handle(UkloniTerapijuCommand r, CancellationToken ct)
    {
        var terapija = await uow.Pregledi.GetTerapijuAsync(r.PregledId, r.LekId, ct)
            ?? throw new NotFoundException(nameof(Terapija), $"{r.PregledId}/{r.LekId}");
        uow.Pregledi.UkloniTerapiju(terapija);
        await uow.SaveChangesAsync(ct);
    }
}
