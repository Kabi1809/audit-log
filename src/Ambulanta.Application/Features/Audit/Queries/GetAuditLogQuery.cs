using Ambulanta.Application.Common.Interfaces;
using FluentValidation;
using MediatR;

namespace Ambulanta.Application.Features.Audit.Queries;

/// <summary>Pregled audit loga. PosleId služi eksperimentu da pokupi samo nove redove.</summary>
public sealed record GetAuditLogQuery(string? Entitet, string? Kljuc, long? PosleId, int Take = 200) : IRequest<List<AuditLogDto>>;

public sealed class GetAuditLogQueryValidator : AbstractValidator<GetAuditLogQuery>
{
    public GetAuditLogQueryValidator() => RuleFor(x => x.Take).InclusiveBetween(1, 5000);
}

public sealed class GetAuditLogQueryHandler(IUnitOfWork uow) : IRequestHandler<GetAuditLogQuery, List<AuditLogDto>>
{
    public async Task<List<AuditLogDto>> Handle(GetAuditLogQuery r, CancellationToken ct)
    {
        var redovi = await uow.AuditLog.PretraziAsync(r.Entitet, r.Kljuc, r.PosleId, r.Take, ct);
        return redovi.Select(a => new AuditLogDto(
            a.Id, a.KorisnikId, a.KorisnickoIme,
            LokalnoVreme.IzUtc(a.Vreme), a.Vreme,
            a.Entitet, a.Kljuc, a.Akcija,
            a.StareVrednosti, a.NoveVrednosti, a.IzmenjenaPolja, a.Izvor, a.Opis)).ToList();
    }
}
