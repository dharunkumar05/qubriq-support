using FluentValidation;
using Qubriq.Application.Auth.Dtos;
using Qubriq.Domain.Common;

namespace Qubriq.Application.Auth.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(100);
        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(r => r != AppRoles.Admin && AppRoles.All.Contains(r))
            .WithMessage("Role must be Dispatcher, BookingCustomer, or ShipmentRecipient.");
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class OAuthLoginRequestValidator : AbstractValidator<OAuthLoginRequest>
{
    public OAuthLoginRequestValidator()
    {
        RuleFor(x => x.IdToken).NotEmpty();
    }
}
