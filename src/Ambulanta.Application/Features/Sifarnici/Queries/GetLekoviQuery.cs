using Ambulanta.Application.Common.Interfaces;
using MediatR;

namespace Ambulanta.Application.Features.Sifarnici.Queries;

public sealed record GetLekoviQuery : IRequest<List<LekDto>>;

public sealed class GetLekoviQueryHandler(IUnitOfWork uow) : IRequestHandler<GetLekoviQuery, List<LekDto>>
{
    public async Task<List<LekDto>> Handle(GetLekoviQuery r, CancellationToken ct) =>
        (await uow.Lekovi.GetAllAsync(ct))
            .OrderBy(l => l.Naziv)
            .Select(l => new LekDto(l.Id, l.Naziv, l.Jacina))
            .ToList();
}
