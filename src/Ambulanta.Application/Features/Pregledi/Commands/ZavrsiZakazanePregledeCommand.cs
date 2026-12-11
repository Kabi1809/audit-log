using Ambulanta.Application.Common.Interfaces;
using MediatR;

namespace Ambulanta.Application.Features.Pregledi.Commands;

public sealed record ZavrsiZakazanePregledeCommand(DateTime Pre) : IRequest<int>;

public sealed class ZavrsiZakazanePregledeCommandHandler(IUnitOfWork uow) : IRequestHandler<ZavrsiZakazanePregledeCommand, int>
{
    public Task<int> Handle(ZavrsiZakazanePregledeCommand r, CancellationToken ct) =>
        uow.Pregledi.ZavrsiZakazanePreAsync(r.Pre, ct);
}
