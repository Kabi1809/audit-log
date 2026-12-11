using Ambulanta.Application.Common.Exceptions;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using MediatR;

namespace Ambulanta.Application.Features.Pacijenti.Queries;

public sealed record GetPacijentByIdQuery(Guid Id) : IRequest<PacijentDetaljiDto>;

public sealed class GetPacijentByIdQueryHandler(IUnitOfWork uow) : IRequestHandler<GetPacijentByIdQuery, PacijentDetaljiDto>
{
    public async Task<PacijentDetaljiDto> Handle(GetPacijentByIdQuery r, CancellationToken ct)
    {
        var pacijent = await uow.Pacijenti.GetSaPregledimaAsync(r.Id, ct)
            ?? throw new NotFoundException(nameof(Pacijent), r.Id);
        return pacijent.ToDetaljiDto();
    }
}
