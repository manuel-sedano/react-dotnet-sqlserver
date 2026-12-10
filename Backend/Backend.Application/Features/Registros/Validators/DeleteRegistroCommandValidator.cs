using Backend.Application.Features.Registros.Commands;
using FluentValidation;

namespace Backend.Application.Features.Registros.Validators;

public sealed class DeleteRegistroCommandValidator : AbstractValidator<DeleteRegistroCommand>
{
    public DeleteRegistroCommandValidator() => RuleFor(x => x.Id).GreaterThan(0);
}
