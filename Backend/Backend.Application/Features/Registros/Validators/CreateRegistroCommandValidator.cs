using Backend.Application.Features.Registros.Commands;
using FluentValidation;

namespace Backend.Application.Features.Registros.Validators;

public sealed class CreateRegistroCommandValidator : AbstractValidator<CreateRegistroCommand>
{
    public CreateRegistroCommandValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Descripcion).MaximumLength(1000);
    }
}
