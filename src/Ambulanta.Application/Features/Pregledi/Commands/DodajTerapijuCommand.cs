using Ambulanta.Application.Common.Exceptions;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Domain.Entities;
using FluentValidation;
using MediatR;

namespace Ambulanta.Application.Features.Pregledi.Commands;

public sealed record DodajTerapijuCommand(
    Guid PregledId, Guid LekId, string Doza, int DnevnoPuta, int TrajanjeDana, string? Napomena) : IRequest<TerapijaDto>;

public sealed class DodajTerapijuCommandValidator : AbstractValidator<DodajTerapijuCommand>
{
    public DodajTerapijuCommandValidator()
    {
        RuleFor(x => x.PregledId).NotEmpty();
        RuleFor(x => x.LekId).NotEmpty().WithMessage("Lek je obavezan.");
        RuleFor(x => x.Doza).NotEmpty().WithMessage("Doza je obavezna.").MaximumLength(50);
        RuleFor(x => x.DnevnoPuta).InclusiveBetween(1, 10);
        RuleFor(x => x.TrajanjeDana).InclusiveBetween(1, 365);
        RuleFor(x => x.Napomena).MaximumLength(300);
    }
}

public sealed class DodajTerapijuCommandHandler(IUnitOfWork uow) : IRequestHandler<DodajTerapijuCommand, TerapijaDto>
{
    public async Task<TerapijaDto> Handle(DodajTerapijuCommand r, CancellationToken ct)
    {
        _ = await uow.Pregledi.GetByIdAsync(r.PregledId, ct) ?? throw new NotFoundException(nameof(Pregled), r.PregledId);
        var lek = await uow.Lekovi.GetByIdAsync(r.LekId, ct) ?? throw new NotFoundException(nameof(Lek), r.LekId);

        if (await uow.Pregledi.GetTerapijuAsync(r.PregledId, r.LekId, ct) is not null)
            throw new ConflictException("Ovaj lek je već propisan na ovom pregledu.");

        var terapija = new Terapija
        {
            PregledId = r.PregledId,
            LekId = r.LekId,
            Lek = lek,
            Doza = r.Doza,
            DnevnoPuta = r.DnevnoPuta,
            TrajanjeDana = r.TrajanjeDana,
            Napomena = r.Napomena
        };
        uow.Pregledi.DodajTerapiju(terapija);
        await uow.SaveChangesAsync(ct);
        return terapija.ToDto();
    }
}
