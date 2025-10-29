using FluentValidation;
using Orbitra.MinimalApiSample.Commands;

namespace Orbitra.MinimalApiSample.Validators;

internal sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.UserName)
            .NotNull()
            .WithMessage("Username must be entered")
            .NotEmpty()
            .WithMessage("Username can't be empty");
    }
}
