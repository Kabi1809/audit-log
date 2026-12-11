using Ambulanta.Application.Common.Interfaces;
using MediatR;

namespace Ambulanta.Application.Features.Pregledi.Queries;

public sealed record GetPreglediQuery(Guid? PacijentId) : IRequest<List<PregledDto>>;

public sealed class GetPreglediQueryHandler(IUnitOfWork uow) : IRequestHandler<GetPreglediQuery, List<PregledDto>>
{
    public async Task<List<PregledDto>> Handle(GetPreglediQuery r, CancellationToken ct)
    {
        var pregledi = await uow.Pregledi.GetListuAsync(r.PacijentId, ct);
        return pregledi.Select(p => p.ToDto()).ToList();
    }
}
