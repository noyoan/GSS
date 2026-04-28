using FluentValidation;
using GSS.Application.DTOs;

namespace GSS.Application.Validators;
public class StartSessionRequestValidator : AbstractValidator<StartSessionRequest>
{
    public StartSessionRequestValidator()
    {
        RuleFor(x => x.PlayerId)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.GameId)
            .NotEmpty()
            .MaximumLength(50);
    }
}