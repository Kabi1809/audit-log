using Ambulanta.Application.Common.Exceptions;
using Ambulanta.Application.Common.Interfaces;
using FluentValidation;
using MediatR;

namespace Ambulanta.Application.Features.Auth.Commands;

public sealed record LoginCommand(string Email, string Lozinka) : IRequest<LoginOdgovor>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Lozinka).NotEmpty();
    }
}

public sealed class LoginCommandHandler(IAuthService auth) : IRequestHandler<LoginCommand, LoginOdgovor>
{
    public async Task<LoginOdgovor> Handle(LoginCommand r, CancellationToken ct) =>
        await auth.PrijaviAsync(r.Email, r.Lozinka, ct)
        ?? throw new UnauthorizedException("Pogrešan email ili lozinka.");
}
