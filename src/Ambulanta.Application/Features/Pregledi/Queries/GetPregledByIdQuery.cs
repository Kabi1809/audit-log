using Ambulanta.Application.Common.Exceptions;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using MediatR;

namespace Ambulanta.Application.Features.Pregledi.Queries;

public sealed record GetPregledByIdQuery(Guid Id) : IRequest<PregledDto>;

public sealed class GetPregledByIdQueryHandler(IUnitOfWork uow) : IRequestHandler<GetPregledByIdQuery, PregledDto>
{
    public async Task<PregledDto> Handle(GetPregledByIdQuery r, CancellationToken ct)
    {
        var pregled = await uow.Pregledi.GetDetaljeAsync(r.Id, ct)
            ?? throw new NotFoundException(nameof(Pregled), r.Id);
        return pregled.ToDto();
    }
}
