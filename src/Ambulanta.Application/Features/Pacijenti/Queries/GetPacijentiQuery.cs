using Ambulanta.Application.Common.Interfaces;
using MediatR;

namespace Ambulanta.Application.Features.Pacijenti.Queries;

public sealed record GetPacijentiQuery(string? Upit) : IRequest<List<PacijentDto>>;

public sealed class GetPacijentiQueryHandler(IUnitOfWork uow) : IRequestHandler<GetPacijentiQuery, List<PacijentDto>>
{
    public async Task<List<PacijentDto>> Handle(GetPacijentiQuery r, CancellationToken ct)
    {
        var pacijenti = await uow.Pacijenti.PretraziAsync(r.Upit, ct);
        return pacijenti.Select(p => p.ToDto()).ToList();
    }
}
