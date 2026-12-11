using Ambulanta.Application.Common.Interfaces;
using MediatR;

namespace Ambulanta.Application.Features.Sifarnici.Queries;

public sealed record GetLekariQuery : IRequest<List<LekarDto>>;

public sealed class GetLekariQueryHandler(IUnitOfWork uow) : IRequestHandler<GetLekariQuery, List<LekarDto>>
{
    public async Task<List<LekarDto>> Handle(GetLekariQuery r, CancellationToken ct) =>
        (await uow.Lekari.GetAllAsync(ct))
            .OrderBy(l => l.Prezime)
            .Select(l => new LekarDto(l.Id, l.Ime, l.Prezime, l.Specijalizacija))
            .ToList();
}
